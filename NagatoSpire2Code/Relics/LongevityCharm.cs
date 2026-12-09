using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class LongevityCharm : NagatoRelicModel
{
	private int _cursesRemoved;

	public override RelicRarity Rarity => RelicRarity.Rare;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new MaxHpVar(3m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Eternal)];

	public override bool ShowCounter => true;
	public override int DisplayAmount => 2 - CursesRemoved;

	[SavedProperty]
	public int CursesRemoved
	{
		get => _cursesRemoved;
		set
		{
			AssertMutable();
			_cursesRemoved = Math.Clamp(value, 0, 2);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterCardChangedPilesLate(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		if (DisplayAmount == 0 || card.Owner != Owner || card.Pile?.Type != PileType.Deck ||
			oldPileType == PileType.Deck || card.Type != CardType.Curse || !card.IsRemovable)
			return;
		CursesRemoved++;
		await CardPileCmd.RemoveFromDeck(card);
	}

	internal async Task AfterDeckRemoval()
	{
		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
	}
}
