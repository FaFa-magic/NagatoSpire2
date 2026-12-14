using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class SolarMirror() : SolarMirrorModel(MirrorForm.Original) { }

public sealed class BrokenSolarMirror() : SolarMirrorModel(MirrorForm.Broken) { }

public sealed class PerfectSolarMirror() : SolarMirrorModel(MirrorForm.Perfect) { }

public abstract class SolarMirrorModel(MirrorForm form) : CelestialMirror(CardType.Attack, form)
{
	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
		Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
		HasCost && target?.Side != CombatSide.Player && props.IsPoweredAttack() &&
		cardSource is { Type: CardType.Attack } && cardSource.Owner == Owner &&
		(dealer == Owner.Creature || dealer?.PetOwner == Owner) ? 0.7m : 1m;
}
