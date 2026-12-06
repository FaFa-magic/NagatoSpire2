using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Combat;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class AfterglowPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	protected override bool UsesPackedIcon => true;

	public override async Task AfterSideTurnEndLate(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player
			|| !participants.Contains(Owner)
			|| Owner.IsDead
			|| CombatManager.Instance.IsOverOrEnding
			|| Owner.CombatState is not { } combat
			|| Owner.Player is not { PlayerCombatState: { } state } player)
			return;

		Flash();
		await PowerCmd.Remove(this);

		if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState != state)
			return;

		var existing = state.AllCards
			.Concat(NagatoLoadingPile.GetCards(player))
			.Where(card => !card.HasBeenRemovedFromState)
			.Distinct()
			.ToArray();

		if (existing.Length > 0)
			await CardPileCmd.RemoveFromCombat(existing, skipVisuals: true);

		if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState != state)
			return;

		var recreated = new List<CardModel>();
		foreach (var deckCard in player.Deck.Cards.ToArray())
		{
			if (deckCard.HasBeenRemovedFromState || deckCard.Type == CardType.Power)
				continue;

			var clone = combat.CloneCard(deckCard);
			clone.DeckVersion = deckCard;
			recreated.Add(clone);
		}

		if (recreated.Count > 0)
			await CardPileCmd.Add(recreated, state.DrawPile, CardPilePosition.Random, skipVisuals: true);
	}
}
