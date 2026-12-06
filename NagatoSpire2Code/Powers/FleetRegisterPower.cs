using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class FleetRegisterPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool UsesPackedIcon => true;

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Player is not { PlayerCombatState: not null } player || cardPlay.Player != player ||
			Amount <= 0 || Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		var first = CombatManager.Instance.History.CardPlaysStarted.FirstOrDefault(entry =>
			entry.CardPlay.Player == player && entry.CardPlay.Card.Id == cardPlay.Card.Id);
		if (first?.CardPlay != cardPlay)
			return;

		Flash();
		await CardPileCmd.Draw(choiceContext, Amount, player);
	}
}
