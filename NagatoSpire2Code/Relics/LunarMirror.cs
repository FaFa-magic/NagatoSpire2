using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class LunarMirror() : LunarMirrorModel(MirrorForm.Original) { }

public sealed class BrokenLunarMirror() : LunarMirrorModel(MirrorForm.Broken) { }

public sealed class PerfectLunarMirror() : LunarMirrorModel(MirrorForm.Perfect) { }

public abstract class LunarMirrorModel(MirrorForm form) : CelestialMirror(CardType.Power, form)
{
	public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
	{
		modifiedCost = originalCost;
		if (!HasCost || card.Owner != Owner || card.Type != CardType.Power)
			return false;

		modifiedCost += DynamicVars.Energy.IntValue;
		return true;
	}
}
