using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Rewards;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Event;

[RegisterCard(typeof(EventCardPool))]
public sealed class BloomElsewhere() : NagatoCardModel(0, CardType.Skill, CardRarity.Event, TargetType.Self)
{
	public override CardPoolModel VisualCardPool => ModelDb.CardPool<NagatoCardPool>();

	public override int MaxUpgradeLevel => 0;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.RunState.CurrentRoom is CombatRoom room)
			room.AddExtraReward(Owner, new CardUpgradeReward(Owner));

		if (DeckVersion is { HasBeenRemovedFromState: false, Pile.Type: PileType.Deck } deckCard)
			await CardPileCmd.RemoveFromDeck(deckCard);
	}
}
