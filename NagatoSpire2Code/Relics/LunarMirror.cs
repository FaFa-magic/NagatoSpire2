using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class LunarMirror() : LunarMirrorModel(MirrorForm.Original) { }

public sealed class BrokenLunarMirror() : LunarMirrorModel(MirrorForm.Broken) { }

public sealed class PerfectLunarMirror() : LunarMirrorModel(MirrorForm.Perfect) { }

public abstract class LunarMirrorModel(MirrorForm form) : CelestialMirror(CardType.Power, form)
{
	protected override RelicModel BrokenMirror => ModelDb.Relic<BrokenLunarMirror>();
	protected override IEnumerable<DynamicVar> CanonicalVars => HasCost ? [new DamageVar(5m, ValueProp.Unpowered)] : [];

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (!HasCost || side != CombatSide.Player || Owner.Creature.IsDead || !participants.Contains(Owner.Creature))
			return;

		Flash();
		await CreatureCmd.Damage(choiceContext, Owner.Creature, DynamicVars.Damage, null, null, null);
	}
}
