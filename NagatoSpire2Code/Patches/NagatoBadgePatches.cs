using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Badges;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Badges;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoBadgeOrderPatch : IPatchMethod
{
    public static string PatchId => "nagato_badge_order";
    public static string Description => "Show the two Nagato victories last in encounter order";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(ScoreUtility), nameof(ScoreUtility.GetBadges))];

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(List<Badge> __result)
    {
        MoveToEnd(__result, MirrorSeaVictoryBadge.BadgeId);
        MoveToEnd(__result, NagatoKamuiVictoryBadge.BadgeId);
    }

    private static void MoveToEnd(List<Badge> badges, string id)
    {
        int index = badges.FindIndex(badge => badge.Id == id);
        if (index < 0 || index == badges.Count - 1)
            return;

        var badge = badges[index];
        badges.RemoveAt(index);
        badges.Add(badge);
    }
}

public sealed class NagatoBadgeFramePatch : IPatchMethod
{
    public static string PatchId => "nagato_badge_frame";
    public static string Description => "Use the engraved Nagato frames on the results and run history screens";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NBadge), nameof(NBadge._Ready))];

    [HarmonyPostfix]
    public static void Postfix(NBadge __instance)
    {
        if (__instance.GetNode<TextureRect>("%Icon").Texture?.ResourcePath
            is MirrorSeaVictoryBadge.IconPath or NagatoKamuiVictoryBadge.IconPath)
            __instance.GetNode<TextureRect>("%BadgeHolder").Texture = null;
    }
}
