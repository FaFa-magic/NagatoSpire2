using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class TemporaryVigorPower : NagatoTempPowerModel<VigorPower, VigorPower>
{
	private sealed class Data
	{
		public int DeferredAmount;
	}

	private int _internalChanges;

	public override PowerAssetProfile AssetProfile => new(
		IconPath: "res://NagatoSpire2/images/powers/packed/TemporaryVigorPower.png",
		BigIconPath: "res://NagatoSpire2/images/powers/big/TemporaryVigorPower.png"
	);

	public override LocString Title => new("powers", Id.Entry + ".title");

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

	protected override object InitInternalData() => new Data();

	internal static async Task ApplyDeferred(
		PlayerChoiceContext choiceContext,
		Creature target,
		decimal amount,
		Creature? applier,
		CardModel? cardSource)
	{
		var power = await PowerCmd.Apply<TemporaryVigorPower>(choiceContext, target, amount, applier, cardSource);
		if (power != null && target.Powers.Contains(power))
			power.DeferForNextTurn((int)amount);
	}

	private void DeferForNextTurn(int amount)
	{
		if (amount <= 0)
			return;
		var data = GetInternalData<Data>();
		data.DeferredAmount = Math.Min(Amount, data.DeferredAmount + amount);
	}

	public override async Task AfterPowerAmountChanged(
		PlayerChoiceContext choiceContext,
		PowerModel power,
		decimal amount,
		Creature? applier,
		CardModel? cardSource)
	{
		if (power.Owner != Owner)
			return;
		if (power is VigorPower && amount < 0 && _internalChanges == 0)
		{
			await Consume(choiceContext, (int)-amount);
			return;
		}
		if (power != this)
			return;

		_internalChanges++;
		try
		{
			await base.AfterPowerAmountChanged(choiceContext, power, amount, applier, cardSource);
		}
		finally
		{
			_internalChanges--;
		}
	}

	internal Task Consume(PlayerChoiceContext choiceContext, int amount)
	{
		if (amount <= 0 || Amount <= 0 || !Owner.Powers.Contains(this))
			return Task.CompletedTask;

		int deducted = Math.Min(amount, Amount);
		var data = GetInternalData<Data>();
		int remaining = Amount - deducted;
		if (data.DeferredAmount > remaining)
			data.DeferredAmount = remaining;

		IgnoreNextInstance();
		return PowerCmd.ModifyAmount(choiceContext, this, -deducted, null, null, true);
	}

	public override async Task AfterSideTurnEnd(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IEnumerable<Creature> participants)
	{
		if (!participants.Contains(Owner) || !Owner.Powers.Contains(this))
			return;

		var data = GetInternalData<Data>();
		int deferred = Math.Min(data.DeferredAmount, Amount);
		int expiring = Amount - deferred;
		data.DeferredAmount = 0;

		if (expiring <= 0)
			return;

		Flash();
		if (expiring >= Amount)
		{
			await PowerCmd.Remove(this);
			return;
		}

		await Consume(choiceContext, expiring);
		if (Owner.GetPower<VigorPower>() is { Amount: > 0 } vigor)
		{
			_internalChanges++;
			try
			{
				await PowerCmd.ModifyAmount(choiceContext, vigor, -Math.Min(expiring, vigor.Amount), null, null);
			}
			finally
			{
				_internalChanges--;
			}
		}
	}

	public override async Task AfterRemoved(Creature oldOwner)
	{
		if (Amount > 0 && oldOwner.GetPower<VigorPower>() is { Amount: > 0 } vigor)
			await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), vigor, -Math.Min(Amount, vigor.Amount), null, null);
	}
}
