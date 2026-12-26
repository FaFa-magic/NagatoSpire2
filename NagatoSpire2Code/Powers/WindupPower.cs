using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class WindupPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool UsesPackedIcon => true;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		cardPlay.Player.Creature == Owner && cardPlay.Card.Type == CardType.Attack
			? Trigger(choiceContext, 1)
			: Task.CompletedTask;

	internal static Task Trigger(PlayerChoiceContext choiceContext, Creature creature, int count = 1) =>
		creature.GetPower<WindupPower>()?.Trigger(choiceContext, count) ?? Task.CompletedTask;

	private async Task Trigger(PlayerChoiceContext choiceContext, int count)
	{
		if (count <= 0 || CombatManager.Instance.IsOverOrEnding || Owner.IsDead || Amount <= 0 || Owner.CombatState is not { } combat)
			return;
		int repeats = NavyHolidayPower.GetTriggerCount(Owner, Amount, count);
		for (int i = 0; i < repeats && CanTrigger(); i++)
		{
			Flash();
			await PowerCmd.Apply<VigorPower>(choiceContext, Owner, Amount, Owner, null);
			if (!CanTrigger())
				break;
			await PowerCmd.ModifyAmount(choiceContext, this, -1m, null, null);
		}

		bool CanTrigger() => !CombatManager.Instance.IsOverOrEnding && !Owner.IsDead && Owner.CombatState == combat &&
			Amount > 0 && Owner.Powers.Contains(this);
	}
}
