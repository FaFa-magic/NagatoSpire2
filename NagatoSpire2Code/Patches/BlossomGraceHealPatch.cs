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

public sealed class BlossomGraceHealPatch : IPatchMethod
{
    public static string PatchId => "nagato_blossom_grace_heal";
    public static string Description => "Convert healing to blockable damage for players affected by Blossom Grace";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(CreatureCmd), nameof(CreatureCmd.Heal))];

    [HarmonyPrefix]
    public static bool Prefix(Creature creature, decimal amount, ref Task __result)
    {
        if (amount <= 0 || !creature.IsPlayer || creature.IsDead || creature.CombatState is not { } combat ||
            CombatManager.Instance.IsOverOrEnding ||
            !combat.Enemies.Any(enemy => enemy.GetPower<BlossomGracePower>()?.Affects(creature) == true))
            return true;

#if STS2_111
        __result = BlossomGraceDamagePatch.Deal(creature, amount);
#else
        __result = CreatureCmd.Damage(new BlockingPlayerChoiceContext(), [creature], amount,
            ValueProp.Unpowered, null, null, null, ModifyDamageHookType.None);
#endif
        return false;
    }
}

#if STS2_111
public sealed class BlossomGraceDamagePatch : IPatchMethod
{
    [ThreadStatic]
    private static Creature? _target;

    public static string PatchId => "nagato_blossom_grace_damage";
    public static string Description => "Keep damage from converted healing equal to the original heal";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(Hook), nameof(Hook.ModifyDamage))];

    internal static Task Deal(Creature target, decimal amount)
    {
        var previous = _target;
        _target = target;
        try
        {
            return CreatureCmd.Damage(new BlockingPlayerChoiceContext(), [target], amount,
                ValueProp.Unpowered, null, null, null);
        }
        finally
        {
            _target = previous;
        }
    }

    [HarmonyPrefix]
    public static void Prefix(Creature? target, ref ModifyDamageHookType modifyDamageHookType)
    {
        if (_target == null || !ReferenceEquals(_target, target))
            return;

        _target = null;
        modifyDamageHookType = ModifyDamageHookType.None;
    }
}
#endif
