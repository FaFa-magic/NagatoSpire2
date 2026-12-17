using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class VanishingTideTargetPatch : IPatchMethod
{
    public static string PatchId => "nagato_vanishing_tide_target";
    public static string Description => "Check Nagato META's distance from the acting player";
    public static bool IsCritical => true;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(CardModel), nameof(CardModel.IsValidTarget), [typeof(Creature)]),
        new(typeof(PotionModel), nameof(PotionModel.IsValidTarget), [typeof(Creature)])
    ];

    [HarmonyPostfix]
    public static void Postfix(AbstractModel __instance, Creature? target, ref bool __result)
    {
        if (!__result || target?.Monster is not NagatoMeta)
            return;

        var player = __instance is CardModel card ? card.Owner : ((PotionModel)__instance).Owner;
        if (VanishingTidePower.For(target, player.Creature)?.Offscreen == true)
            __result = false;
    }
}
