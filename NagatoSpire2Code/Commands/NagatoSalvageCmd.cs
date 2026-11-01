using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Combat;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

public static class NagatoSalvageCmd
{
	public static async Task AfterCombat(CardModel card, INagatoSalvageCard salvage, bool extend = false)
	{
		if (card.Pile?.Type != PileType.Deck || card.HasBeenRemovedFromState)
			return;
		if (extend)
			salvage.SalvageCount++;
		salvage.SalvageCount--;
		if (salvage.SalvageCount == 0)
			await CardPileCmd.RemoveFromDeck(card);
	}

	public static void Upgrade(CardModel card, INagatoSalvageCard salvage)
	{
		if (card.Pile?.IsCombatPile == true || card.CombatState != null)
			return;
		card.DynamicVars["Salvage"].UpgradeValueBy(1m);
		salvage.SalvageCount++;
	}
}
