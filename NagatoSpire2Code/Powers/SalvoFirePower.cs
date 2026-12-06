using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using NagatoSpire2.NagatoSpire2Code.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SalvoFirePower : NagatoPowerModel
{
	private sealed class Data
	{
		public bool TriggeredThisTurn;
	}

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool UsesPackedIcon => true;

	protected override object InitInternalData() => new Data();

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [NagatoHoverTips.Loading];

	public override Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState)
	{
		if (side == CombatSide.Player && participants.Contains(Owner))
			GetInternalData<Data>().TriggeredThisTurn = false;

		return Task.CompletedTask;
	}

	internal async Task AfterLoad(PlayerChoiceContext choiceContext)
	{
		if (Owner.Player is not { PlayerCombatState: not null } player
			|| Owner.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Amount <= 0)
			return;

		var data = GetInternalData<Data>();
		if (data.TriggeredThisTurn)
			return;

		data.TriggeredThisTurn = true;
		Flash();
		await CardPileCmd.Draw(choiceContext, Amount, player);
	}
}
