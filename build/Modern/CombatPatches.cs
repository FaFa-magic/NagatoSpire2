using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Powers;
using NagatoSpire2.NagatoSpire2Code.Relics;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.ModernPatches;

public sealed class ToriiDamagePatch : IPatchMethod
{
    public static string PatchId => "nagato_torii_damage";
    public static string Description => "Apply Torii to incoming attack damage";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(AbstractModel), nameof(AbstractModel.ModifyHpLostBeforeOsty))];

    [HarmonyPrefix]
    public static bool Prefix(AbstractModel __instance, Creature target, decimal amount, ValueProp props, ref decimal __result)
    {
        if (__instance is not Torii torii)
            return true;

        __result = torii.LimitDamage(target, amount, props);
        return false;
    }
}

public sealed class LunarCycleDamagePatch : IPatchMethod
{
    public static string PatchId => "nagato_lunar_cycle_damage";
    public static string Description => "Convert unblocked card attack damage for Lunar Cycle";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(AbstractModel), nameof(AbstractModel.ModifyHpLostAfterOstyLate))];

    [HarmonyPrefix]
    public static bool Prefix(AbstractModel __instance, Creature target, decimal amount, ValueProp props,
        CardModel? cardSource, ref decimal __result)
    {
        if (__instance is not LunarCyclePower lunar)
            return true;

        __result = lunar.ConvertDamage(target, amount, props, cardSource);
        return false;
    }
}

public sealed class ShrineDeathPatch : IPatchMethod
{
    public static string PatchId => "nagato_shrine_death";
    public static string Description => "Resolve Nagato's phase change, pillar collapse and Sisterly Bond";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(AbstractModel), nameof(AbstractModel.AfterDeath))];

    [HarmonyPrefix]
    public static bool Prefix(AbstractModel __instance, PlayerChoiceContext choiceContext, Creature creature,
        bool wasRemovalPrevented, ref Task __result)
    {
        switch (__instance)
        {
            case NagatoBoss boss:
                __result = boss.ResolveDeath(creature, wasRemovalPrevented);
                return false;
            case ShrinePillar pillar:
                __result = pillar.ResolveDeath(creature, wasRemovalPrevented);
                return false;
            case SisterlyBondPower bond:
                __result = bond.ResolveDeath(choiceContext, creature, wasRemovalPrevented);
                return false;
            default:
                return true;
        }
    }
}
