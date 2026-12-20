using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class StellarMirror() : StellarMirrorModel(MirrorForm.Original) { }

public sealed class BrokenStellarMirror() : StellarMirrorModel(MirrorForm.Broken) { }

public sealed class PerfectStellarMirror() : StellarMirrorModel(MirrorForm.Perfect) { }

public abstract class StellarMirrorModel(MirrorForm form) : CelestialMirror(CardType.Skill, form)
{
	protected override RelicModel BrokenMirror => ModelDb.Relic<BrokenStellarMirror>();
	protected override bool IncludeEnergyHoverTip => HasCost;
	protected override IEnumerable<DynamicVar> CanonicalVars => HasCost ? [new EnergyVar(1)] : [];

	public override decimal ModifyMaxEnergy(Player player, decimal amount) =>
		HasCost && player == Owner && player.PlayerCombatState?.TurnNumber is >= 1 and <= 2
			? amount - DynamicVars.Energy.IntValue
			: amount;
}
