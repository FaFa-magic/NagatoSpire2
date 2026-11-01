using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ForgeKaguraPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("PendingBonus", 0)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	[SavedProperty]
	public int PendingBonus
	{
		get => DynamicVars["PendingBonus"].IntValue;
		set
		{
			AssertMutable();
			DynamicVars["PendingBonus"].BaseValue = Math.Clamp(value, 0, 999999999);
			InvokeDisplayAmountChanged();
		}
	}

	public void AfterPlatingTriggered()
	{
		Flash();
		PendingBonus = (int)Math.Min(999999999L, PendingBonus + (long)Math.Max(Amount, 0));
	}

	public override bool TryModifyPowerAmountReceived(PowerModel canonicalPower, Creature target, decimal amount,
		Creature? applier, out decimal modifiedAmount)
	{
		modifiedAmount = amount;
		if (target != Owner || amount <= 0m || PendingBonus <= 0 ||
			canonicalPower is not (PlatingPower or TemporaryPlatingPower))
			return false;
		modifiedAmount += PendingBonus;
		return true;
	}

	public override Task AfterModifyingPowerAmountReceived(PowerModel power)
	{
		if (power.Owner == Owner && power is PlatingPower)
			ConsumePendingBonus();
		return Task.CompletedTask;
	}

	internal void ConsumePendingBonus() => PendingBonus = 0;
}
