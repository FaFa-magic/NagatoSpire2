using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class DrillManual : NagatoRelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromKeyword(NagatoKeywords.Readiness)];

	public override Task AfterCardEnteredCombat(CardModel card)
	{
		if (card.Owner == Owner)
			ApplyReadiness(card);
		return Task.CompletedTask;
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		if (room is CombatRoom && Owner.PlayerCombatState is { } state)
			foreach (var card in state.AllCards)
				ApplyReadiness(card);
		return Task.CompletedTask;
	}

	private static void ApplyReadiness(CardModel card)
	{
		if (card.Rarity == CardRarity.Basic && (card.Tags.Contains(CardTag.Strike) || card.Tags.Contains(CardTag.Defend)) &&
			!card.GetKeywordsWithSources(KeywordSources.Local).Contains(NagatoKeywords.Readiness))
			CardCmd.ApplyKeyword(card, NagatoKeywords.Readiness);
	}
}
