using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public enum MirrorForm
{
	Original,
	Broken,
	Perfect
}

public abstract class CelestialMirror(CardType cardType, MirrorForm form) : NagatoRelicModel
{
	public override RelicRarity Rarity => form == MirrorForm.Original ? RelicRarity.Ancient : RelicRarity.Event;

	protected bool HasCost => form != MirrorForm.Perfect;
	private bool HasEnergyCost => HasCost && cardType is CardType.Power or CardType.Skill;

	protected override bool IncludeEnergyHoverTip => HasEnergyCost;
	protected override IEnumerable<DynamicVar> CanonicalVars => HasEnergyCost ? [new EnergyVar(1)] : [];

	public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
		form != MirrorForm.Broken && card.Owner == Owner && card.Type == cardType ? playCount + 1 : playCount;

	public override Task AfterModifyingCardPlayCount(CardModel card)
	{
		Flash();
		return Task.CompletedTask;
	}
}
