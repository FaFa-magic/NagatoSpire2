using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Cards;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class DawnWatch : NagatoRelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromKeyword(NagatoKeywords.Ambush)];

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		if (room is CombatRoom && Owner.PlayerCombatState is { } state)
		{
			var cards = state.AllCards.OfType<NagatoAmbushCardModel>().ToArray();
			if (cards.Length > 0)
				Flash();
			foreach (var card in cards)
				card.AmbushCount++;
		}
		return Task.CompletedTask;
	}
}
