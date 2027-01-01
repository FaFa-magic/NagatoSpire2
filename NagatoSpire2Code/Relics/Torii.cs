using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class Torii : NagatoRelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("DamageThreshold", 5)];

	public override decimal ModifyHpLostBeforeOsty(Creature target, decimal amount, ValueProp props,
		Creature? dealer, CardModel? cardSource) => LimitDamage(target, amount, props);

	internal decimal LimitDamage(Creature target, decimal amount, ValueProp props) =>
		target == Owner.Creature && props.IsPoweredAttack() && amount > 1m && amount <= DynamicVars["DamageThreshold"].BaseValue
			? 1m
			: amount;

	public override Task AfterModifyingHpLostBeforeOsty()
	{
		Flash();
		return Task.CompletedTask;
	}
}
