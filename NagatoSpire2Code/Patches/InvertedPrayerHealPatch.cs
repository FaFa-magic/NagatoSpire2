using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class InvertedPrayerHealPatch : IPatchMethod
{
    public static string PatchId => "nagato_inverted_prayer_heal";
    public static string Description => "Convert player healing to blockable damage while Inverted Prayer is active";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(CreatureCmd), nameof(CreatureCmd.Heal))];

    [HarmonyPrefix]
    public static bool Prefix(Creature creature, decimal amount, ref Task __result)
    {
        if (amount <= 0 || !creature.IsPlayer || creature.IsDead || creature.CombatState is not { } combat ||
            CombatManager.Instance.IsOverOrEnding ||
            !combat.Enemies.Any(enemy => enemy.IsAlive && enemy.HasPower<InvertedPrayerPower>()))
            return true;

        __result = CreatureCmd.Damage(new BlockingPlayerChoiceContext(), [creature], amount,
            ValueProp.Unpowered, null, null, null, ModifyDamageHookType.None);
        return false;
    }
}
