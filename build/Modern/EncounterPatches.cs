using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Dread;
using NagatoSpire2.NagatoSpire2Code.Dread;
using NagatoSpire2.NagatoSpire2Code.Encounters;
using NagatoSpire2.NagatoSpire2Code.Events;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.ModernPatches;

public sealed class NagatoDominionPatch : IPatchMethod
{
    public static string PatchId => "nagato_boss_dominion";
    public static string Description => "Assign Nagato dominions to their encounters";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(EncounterModel), nameof(EncounterModel.GetDominion))];

    [HarmonyPrefix]
    public static bool Prefix(EncounterModel __instance, ref DominionModel __result)
    {
        if (__instance is NagatoBossEncounter)
            __result = ModelDb.Dominion<NagatoDominion>();
        else if (__instance is MirrorSeaBossEncounter)
            __result = ModelDb.Dominion<NagatoMetaDominion>();
        else
            return true;
        return false;
    }
}

public sealed class NagatoAncientPronounPatch : IPatchMethod
{
    public static string PatchId => "nagato_ancient_pronoun";
    public static string Description => "Use feminine pronouns for Nagato META";
    public static ModPatchTarget[] GetTargets() => [new(typeof(EventModel), "get_" + nameof(EventModel.FoolPronounGuess))];

    [HarmonyPostfix]
    public static void Postfix(EventModel __instance, ref FoolPronounGuess __result)
    {
        if (__instance is NagatoMetaAncient)
            __result = FoolPronounGuess.Feminine;
    }
}
