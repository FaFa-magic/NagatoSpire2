using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class FleetRegroupPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterSideTurnEnd(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IEnumerable<Creature> participants)
	{
		if (!participants.Contains(Owner) || Owner.IsDead || CombatManager.Instance.IsOverOrEnding ||
			Owner.Player is not { PlayerCombatState: { } state } player || Amount <= 0)
			return;

		bool CanResolve() =>
			player.PlayerCombatState == state && !Owner.IsDead && !CombatManager.Instance.IsOverOrEnding;

		Flash();
		int count = Amount;
		CardPile discard = state.DiscardPile;
		if (!discard.IsEmpty)
		{
			var selected = await CardSelectCmd.FromCombatPile(
				choiceContext,
				discard,
				player,
				new CardSelectorPrefs(SelectionScreenPrompt, 0, Math.Min(count, discard.Cards.Count)));
			if (!CanResolve())
				return;

			var cards = selected
				.Where(card => card.Owner == player && card.Pile == discard)
				.Distinct()
				.Reverse()
				.ToArray();
			if (cards.Length > 0)
				await CardPileCmd.Add(cards, state.DrawPile, CardPilePosition.Top);
		}

		if (CanResolve())
			await CardPileCmd.Draw(choiceContext, count, player);
	}
}
