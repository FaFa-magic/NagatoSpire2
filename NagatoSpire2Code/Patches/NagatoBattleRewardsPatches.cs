using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoBattleRewardsShownPatch : IPatchMethod
{
    public static string PatchId => "nagato_battle_rewards_shown";
    public static string Description => "Animate the Nagato battle results artwork";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NRewardsScreen), nameof(NRewardsScreen.AfterOverlayShown))];
    [HarmonyPrefix]
    public static void Prefix(NRewardsScreen __instance) => NNagatoBattleRewards.Find(__instance)?.ShowPresentation();
    [HarmonyPostfix]
    public static void Postfix(NRewardsScreen __instance, ref Tween? ____fadeTween) =>
        NNagatoBattleRewards.Find(__instance)?.AnimatePresentation(ref ____fadeTween);
}

public sealed class NagatoBattleRewardsHiddenPatch : IPatchMethod
{
    public static string PatchId => "nagato_battle_rewards_hidden";
    public static string Description => "Hide the Nagato artwork below other overlays";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NRewardsScreen), nameof(NRewardsScreen.AfterOverlayHidden))];
    [HarmonyPostfix]
    public static void Postfix(NRewardsScreen __instance) => NNagatoBattleRewards.Find(__instance)?.HidePresentation();
}

public sealed class NagatoBattleRewardsProceedPatch : IPatchMethod
{
    public static string PatchId => "nagato_battle_rewards_proceed";
    public static string Description => "Keep the native proceed button in the Nagato results layout";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NProceedButton), "get_ShowPos"), new(typeof(NProceedButton), "get_HidePos")];
    [HarmonyPrefix]
    public static bool Prefix(NProceedButton __instance, System.Reflection.MethodBase __originalMethod, ref Vector2 __result)
    {
        if (__instance.GetParent() is not NRewardsScreen screen ||
            NNagatoBattleRewards.Find(screen) is not { } presentation) return true;
        __result = presentation.ProceedPosition(__originalMethod.Name == "get_HidePos");
        return false;
    }
}
