using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards;

public abstract class NagatoSalvageCardModel(
	int energyCost,
	CardType type,
	CardRarity rarity,
	TargetType targetType,
	int initialSalvage)
	: NagatoCardModel(energyCost, type, rarity, targetType), INagatoSalvageCard
{
	private int _salvageCount = initialSalvage;

	protected virtual bool ShouldExtendSalvage => false;

	[SavedProperty]
	public int SalvageCount
	{
		get => _salvageCount;
		set
		{
			AssertMutable();
			_salvageCount = Math.Clamp(value, 0, 999999999);
			DynamicVars["Salvage"].BaseValue = _salvageCount;
		}
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Salvage];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("Salvage", SalvageCount)];

	public override Task AfterCombatEnd(CombatRoom room) =>
		NagatoSalvageCmd.AfterCombat(this, this, ShouldExtendSalvage);
}
