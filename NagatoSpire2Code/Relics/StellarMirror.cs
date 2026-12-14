using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class StellarMirror() : StellarMirrorModel(MirrorForm.Original) { }

public sealed class BrokenStellarMirror() : StellarMirrorModel(MirrorForm.Broken) { }

public sealed class PerfectStellarMirror() : StellarMirrorModel(MirrorForm.Perfect) { }

public abstract class StellarMirrorModel(MirrorForm form) : CelestialMirror(CardType.Skill, form)
{
	public override decimal ModifyMaxEnergy(Player player, decimal amount) =>
		HasCost && player == Owner && player.PlayerCombatState?.TurnNumber is >= 1 and <= 3
			? amount - DynamicVars.Energy.IntValue
			: amount;
}
