using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
#if STS2_111
using MegaCrit.Sts2.Core.Models.Singleton;
#endif
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using MegaCrit.Sts2.Core.Timeline;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Configs;
using NagatoSpire2.NagatoSpire2Code.Encounters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class InkStainedSteelSakuraRunPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_run";
    public static string Description => "Append the saved fourth-act route after native third-act room generation";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(RunManager), nameof(RunManager.GenerateRooms))];

    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    public static void Postfix(RunManager __instance) => InkStainedSteelSakuraRun.EnsureAct(__instance.DebugOnlyGetState());
}

public sealed class InkStainedSteelSakuraUnlockEpochPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_unlock_epoch";
    public static string Description => "Skip the nonexistent fourth-act character unlock while preserving native victory progress";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(ProgressSaveManager), "ObtainCharUnlockEpoch", [typeof(Player), typeof(int)])];

    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static bool Prefix(Player localPlayer, ref int act)
    {
        ActModel currentAct = localPlayer.RunState.Act;
        if (currentAct is InkStainedSteelSakura or MirrorSea)
            return false;

        if (currentAct.Index is >= 0 and < 3)
            act = currentAct.Index;

        if (act is < 0 or >= 3)
            return false;

        // Guard modded characters (e.g. Nagato and her skin variants) that do not register vanilla "{CHAR}{act+2}_EPOCH" entries.
        string epochId = $"{localPlayer.Character.Id.Entry.ToUpperInvariant()}{act + 2}_EPOCH";
        return EpochModel.IsValid(epochId);
    }
}

public sealed class InkStainedSteelSakuraMapPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_map";
    public static string Description => "Create the fixed seven-node fourth-act route";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(ActModel), nameof(ActModel.CreateMap), [typeof(RunState), typeof(bool)])];

    [HarmonyPrefix]
    public static bool Prefix(ActModel __instance, ref ActMap __result)
    {
        if (__instance is not InkStainedSteelSakura)
            return true;
        __result = new InkStainedSteelSakuraMap();
        return false;
    }
}

public sealed class InkStainedSteelSakuraFloorCountPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_floor_count";
    public static string Description => "Keep the fourth act at seven floors in singleplayer and multiplayer";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(ActModel), nameof(ActModel.GetNumberOfRooms), [typeof(bool)]),
        new(typeof(ActModel), nameof(ActModel.GetNumberOfFloors), [typeof(bool)])
    ];

    [HarmonyPrefix]
    public static bool Prefix(ActModel __instance, MethodBase __originalMethod, ref int __result)
    {
        if (__instance is not InkStainedSteelSakura)
            return true;
        __result = __originalMethod.Name == nameof(ActModel.GetNumberOfFloors)
            ? InkStainedSteelSakuraMap.RoomCount : InkStainedSteelSakuraMap.RoomCount - 1;
        return false;
    }
}

public sealed class InkStainedSteelSakuraMapRestorePatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_map_restore";
    public static string Description => "Restore fixed node flags on loaded fourth-act maps";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(Hook), nameof(Hook.ModifyGeneratedMapLate), [typeof(IRunState), typeof(ActMap), typeof(int)])];

    [HarmonyPrefix]
    public static void Prefix(IRunState runState, ActMap map, int actIndex)
    {
        if (actIndex < 0 || actIndex >= runState.Acts.Count || runState.Acts[actIndex] is not InkStainedSteelSakura)
            return;
        map.StartingMapPoint.CanBeModified = false;
        map.BossMapPoint.CanBeModified = false;
        foreach (MapPoint point in map.GetAllMapPoints())
            point.CanBeModified = false;
    }
}

public sealed class InkStainedSteelSakuraBossSavePatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_boss_save";
    public static string Description => "Migrate fourth-act placeholder encounters before native load and host canonicalization";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(RunState), nameof(RunState.FromSerializable), [typeof(SerializableRun)]),
        new(typeof(RunManager), nameof(RunManager.CanonicalizeSave), [typeof(SerializableRun), typeof(ulong)])
    ];

    [HarmonyPrefix]
    public static void Prefix(SerializableRun save) => InkStainedSteelSakuraSave.NormalizeRun(save);
}

public sealed class InkStainedSteelSakuraMultiplayerScalingPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_multiplayer_scaling";
    public static string Description => "Use native third-act multiplayer scaling for Nagato's fourth act";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.GetMultiplayerScaling), [typeof(EncounterModel), typeof(int)])];

    [HarmonyPrefix]
    public static void Prefix(EncounterModel? encounter, ref int actIndex)
    {
        ActModel? currentAct = RunManager.Instance.DebugOnlyGetState()?.Act;
        if (encounter is MirrorSeaBossEncounter || currentAct is MirrorSea)
        {
            actIndex = 1;
            return;
        }

        if (actIndex >= 3)
            actIndex = 2;
    }
}

public sealed class InkStainedSteelSakuraActLoadPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_load";
    public static string Description => "Restore omitted fourth-act room collections before native save loading";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(ActModel), nameof(ActModel.FromSave), [typeof(SerializableActModel)])];

    [HarmonyPrefix]
    public static void Prefix(SerializableActModel save) => InkStainedSteelSakuraSave.NormalizeRoomLists(save);
}

public sealed class InkStainedSteelSakuraActSerializePatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_serialize";
    public static string Description => "Normalize fourth-act room collections before native network serialization";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(SerializableActModel), nameof(SerializableActModel.Serialize), [typeof(PacketWriter)])];

    [HarmonyPrefix]
    public static void Prefix(SerializableActModel __instance) => InkStainedSteelSakuraSave.NormalizeRoomLists(__instance);
}

public sealed class InkStainedSteelSakuraTreasureRoomPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_treasure";
    public static string Description => "Reuse the native Glory treasure room in the fourth act";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(RunManager), "CreateRoom", [typeof(RoomType), typeof(MapPointType), typeof(AbstractModel)])];

    [HarmonyPrefix]
    public static bool Prefix(RunManager __instance, RoomType roomType, ref AbstractRoom __result)
    {
        if (roomType != RoomType.Treasure)
            return true;

        RunState? state = __instance.DebugOnlyGetState();
        if (state == null)
            return true;

        if (state.Act is MirrorSea)
        {
            __result = new TreasureRoom(1);
            return false;
        }

        if (state.Act is InkStainedSteelSakura || state.CurrentActIndex >= 3)
        {
            __result = new TreasureRoom(2);
            return false;
        }

        return true;
    }
}

public sealed class InkStainedSteelSakuraRestSiteActIndexPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_rest_site_index";
    public static string Description => "Select a native campfire animation for the current rest character";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(RunState), nameof(RunState.CurrentActIndex), null, MethodType.Getter)];

    [HarmonyPostfix]
    public static void Postfix(RunState __instance, ref int __result)
    {
        if (!ReferenceEquals(InkStainedSteelSakuraRestSiteReadyPatch.ActiveRun, __instance)
            || (uint)__result >= (uint)__instance.Acts.Count)
            return;

        __result = __instance.Acts[__result] switch
        {
            MirrorSea => 2,
            InkStainedSteelSakura => 0,
            _ => Math.Min(__result, 2)
        };
    }
}

public sealed class InkStainedSteelSakuraRestSiteReadyPatch : IPatchMethod
{
    [ThreadStatic]
    internal static IRunState? ActiveRun;

    public static string PatchId => "nagato_fourth_act_rest_site_ready";
    public static string Description => "Keep native rest characters compatible with the fourth act in mixed parties";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))];

    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    public static void Prefix(NRestSiteCharacter __instance, out IRunState? __state)
    {
        __state = ActiveRun;
        ActiveRun = __instance.Player.RunState;
    }

    [HarmonyFinalizer]
    public static void Finalizer(IRunState? __state) => ActiveRun = __state;
}

public sealed class InkStainedSteelSakuraRestSiteLayoutPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NRestSiteRoom, IRunState> RunState =
        AccessTools.FieldRefAccess<NRestSiteRoom, IRunState>("_runState");
    private static readonly Vector2[] SakuraPositions =
    [
        new(570f, 735f),
        new(1310f, 735f),
        new(680f, 590f),
        new(1200f, 590f)
    ];
    private static readonly Vector2[] MirrorSeaPositions =
    [
        new(560f, 742f),
        new(1318f, 742f),
        new(675f, 622f),
        new(1203f, 622f)
    ];

    public static string PatchId => "nagato_fourth_act_rest_site_layout";
    public static string Description => "Place native multiplayer resting characters around custom act hearths";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NRestSiteRoom), nameof(NRestSiteRoom._Ready))];

    [HarmonyPostfix]
    public static void Postfix(NRestSiteRoom __instance)
    {
        var act = RunState(__instance)?.Act;
        if (act?.GetType().Assembly == typeof(ActModel).Assembly && NagatoConfigPage.BackyardRestSiteBinding.Read())
        {
            NNagatoBackyardRoom.ReplaceRestSite(__instance.GetNode<Control>("BgContainer"));
            return;
        }
        Vector2[]? positions = act switch
        {
            InkStainedSteelSakura => SakuraPositions,
            MirrorSea => MirrorSeaPositions,
            _ => null
        };
        if (positions == null)
            return;

        Control container = __instance.GetNode<Control>("BgContainer");
        for (int index = 0; index < positions.Length; index++)
            container.GetNode<Control>($"Character_{index + 1}").Position = positions[index];
    }
}

public sealed class InkStainedSteelSakuraBossRewardsPatch : IPatchMethod
{
    public static string PatchId => "nagato_fourth_act_third_act_rewards";
    public static string Description => "Keep native boss continuation screens without third-act rewards on the fourth-act route";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(RewardsCmd), nameof(RewardsCmd.GenerateForRoomEnd), [typeof(Player), typeof(AbstractRoom)])];

    [HarmonyPrefix]
    public static bool Prefix(Player player, AbstractRoom room, ref Task<RewardsSet> __result)
    {
        if (room is not CombatRoom { RoomType: RoomType.Boss }
            || player.RunState.Act.Index != 2
            || !InkStainedSteelSakuraRun.HasFourthAct(player.RunState))
            return true;
        __result = GenerateEmptyRewards(player, room);
        return false;
    }

    private static async Task<RewardsSet> GenerateEmptyRewards(Player player, AbstractRoom room)
    {
        RewardsSet rewards = new RewardsSet(player).EmptyForRoom(room);
        await rewards.GenerateWithoutOffering();
        rewards.Rewards.Clear();
        return rewards;
    }
}
