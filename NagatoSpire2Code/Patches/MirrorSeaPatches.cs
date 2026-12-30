using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Events;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class MirrorSeaMapPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map";
    public static string Description => "Create the heart-shaped circular ring map for the Mirror Sea extra act";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(ActModel), nameof(ActModel.CreateMap), [typeof(RunState), typeof(bool)])];

    [HarmonyPrefix]
    public static bool Prefix(ActModel __instance, ref ActMap __result)
    {
        if (__instance is not MirrorSea)
            return true;
        __result = new MirrorSeaMap();
        return false;
    }
}

public sealed class MirrorSeaFloorCountPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_floor_count";
    public static string Description => "Report exact ring room and floor counts for the Mirror Sea act";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(ActModel), nameof(ActModel.GetNumberOfRooms), [typeof(bool)]),
        new(typeof(ActModel), nameof(ActModel.GetNumberOfFloors), [typeof(bool)])
    ];

    [HarmonyPrefix]
    public static bool Prefix(ActModel __instance, MethodBase __originalMethod, ref int __result)
    {
        if (__instance is not MirrorSea)
            return true;
        __result = __originalMethod.Name == nameof(ActModel.GetNumberOfFloors)
            ? MirrorSeaMap.TotalFloorCount
            : MirrorSeaMap.RingNodeCount;
        return false;
    }
}

public sealed class MirrorSeaMapRestorePatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_restore";
    public static string Description => "Keep all Mirror Sea heart-ring map nodes immutable across save/load";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(Hook), nameof(Hook.ModifyGeneratedMapLate), [typeof(IRunState), typeof(ActMap), typeof(int)])];

    [HarmonyPrefix]
    public static void Prefix(IRunState runState, ActMap map, int actIndex)
    {
        if (actIndex < 0 || actIndex >= runState.Acts.Count || runState.Acts[actIndex] is not MirrorSea)
            return;

        map.StartingMapPoint.CanBeModified = false;
        map.BossMapPoint.CanBeModified = false;
        foreach (MapPoint point in map.GetAllMapPoints())
            point.CanBeModified = false;
    }
}

public sealed class MirrorSeaMapTravelPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_map_travel";
    public static string Description => "Enforce bidirectional ring start, no backtracking, and full-loop Boss unlock in Mirror Sea";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(MapTravel), nameof(MapTravel.GetTravelablePointsFrom), [typeof(IRunState), typeof(MapPoint)])];

    [HarmonyPrefix]
    public static bool Prefix(IRunState runState, MapPoint currentPoint, ref IEnumerable<MapPoint> __result)
    {
        if (runState.Act is not MirrorSea)
            return true;

        __result = MirrorSeaMap.GetTravelablePoints(runState, currentPoint);
        return false;
    }
}

public sealed class MirrorSeaWingedBootsTravelPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_winged_boots_travel";
    public static string Description => "Disable free travel from Winged Boots in the Mirror Sea";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(WingedBoots), nameof(WingedBoots.ShouldAllowFreeTravel), [])];

    [HarmonyPrefix]
    public static bool Prefix(WingedBoots __instance, ref bool __result)
    {
        if (__instance is not { IsMutable: true, Owner.RunState.Act: MirrorSea })
            return true;

        __result = false;
        return false;
    }
}

public sealed class MirrorSeaWingedBootsRoomPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_winged_boots_room";
    public static string Description => "Preserve Winged Boots charges on entering Mirror Sea rooms";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(WingedBoots), nameof(WingedBoots.AfterRoomEntered), [typeof(AbstractRoom)])];

    [HarmonyPrefix]
    public static bool Prefix(WingedBoots __instance, ref Task __result)
    {
        if (__instance is not { IsMutable: true, Owner.RunState.Act: MirrorSea })
            return true;

        __result = Task.CompletedTask;
        return false;
    }
}

public sealed class MirrorSeaActFloorPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_act_floor";
    public static string Description => "Advance Mirror Sea act floor by visited count regardless of clockwise or counter-clockwise direction";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(RunManager), nameof(RunManager.EnterMapPointInternal),
            [typeof(int), typeof(MapPointType), typeof(AbstractRoom), typeof(bool)])];

    [HarmonyPrefix]
    public static void Prefix(RunManager __instance, ref int actFloor)
    {
        RunState? state = __instance.DebugOnlyGetState();
        if (state?.Act is MirrorSea)
            actFloor = Math.Max(1, state.VisitedMapCoords.Count);
    }
}

public sealed class MirrorSeaHistoryEntryPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_history_entry";
    public static string Description => "Resolve Mirror Sea map point history by visit order instead of row index";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(RunState), nameof(RunState.GetHistoryEntryFor), [typeof(MapLocation)])];

    [HarmonyPrefix]
    public static bool Prefix(RunState __instance, MapLocation location, ref MapPointHistoryEntry? __result)
    {
        if (location.actIndex < 0
            || location.actIndex >= __instance.Acts.Count
            || __instance.Acts[location.actIndex] is not MirrorSea
            || location.actIndex != __instance.CurrentActIndex
            || !location.coord.HasValue)
        {
            return true;
        }

        if (location.actIndex >= __instance.MapPointHistory.Count)
        {
            __result = null;
            return false;
        }

        IReadOnlyList<MapCoord> visited = __instance.VisitedMapCoords;
        int visitIndex = -1;
        for (int i = 0; i < visited.Count; i++)
        {
            if (visited[i] == location.coord.Value)
            {
                visitIndex = i;
                break;
            }
        }

        IReadOnlyList<MapPointHistoryEntry> history = __instance.MapPointHistory[location.actIndex];
        __result = visitIndex >= 0 && visitIndex < history.Count ? history[visitIndex] : null;
        return false;
    }
}

public sealed class MirrorSeaUnknownRoomTypesPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_unknown_room_types";
    public static string Description => "Restrict '?' room types to Event inside Mirror Sea and on Act 2's first post-treasure pre-boss '?' room (matching LanternKey)";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(Hook), nameof(Hook.ModifyUnknownMapPointRoomTypes), [typeof(IRunState), typeof(IReadOnlySet<RoomType>)])];

    [HarmonyPostfix]
    public static void Postfix(IRunState runState, ref IReadOnlySet<RoomType> __result)
    {
        if (runState.Act is MirrorSea || MirrorSeaRun.ShouldTriggerRiftEvent(runState, MapPointType.Unknown))
            __result = new HashSet<RoomType> { RoomType.Event };
    }
}

public sealed class MirrorSeaRoomTypeRollPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_room_type_roll";
    public static string Description => "Resolve fixed event nodes in Nagato's acts and the first-run rift";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(RunManager), "RollRoomTypeFor", [typeof(MapPointType), typeof(IEnumerable<RoomType>)])];

    [HarmonyPrefix]
    public static bool Prefix(RunManager __instance, MapPointType pointType, ref RoomType __result)
    {
        RunState? state = __instance.DebugOnlyGetState();
        if (state == null || pointType != MapPointType.Unknown)
            return true;

        if (state.Act is InkStainedSteelSakura || state.UnlockState.NumberOfRuns == 0
            && (state.Act is MirrorSea || MirrorSeaRun.ShouldTriggerRiftEvent(state, pointType)))
        {
            __result = RoomType.Event;
            return false;
        }

        return true;
    }
}

public sealed class MirrorSeaNextEventPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_next_event";
    public static string Description => "Keep the workshop and mirror rift on their designated event nodes";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(Hook), nameof(Hook.ModifyNextEvent), [typeof(IRunState), typeof(EventModel)])];

    [HarmonyPostfix]
    public static void Postfix(IRunState runState, EventModel __1, ref EventModel __result)
    {
        if (runState.Act is MirrorSea)
        {
            var pool = MirrorSea.PoolEvents.ToArray();
            __result = pool.FirstOrDefault(e => e.Id == __1.Id)
                ?? pool.FirstOrDefault(e => runState is not RunState state || !state.VisitedEventIds.Contains(e.Id))
                ?? pool[0];
        }
        else if (runState.Act is InkStainedSteelSakura)
            __result = InkStainedSteelSakura.OpeningEvent;
        else if (MirrorSeaRun.ShouldTriggerRiftEvent(runState))
            __result = ModelDb.Event<MirrorSeaRiftEvent>();
    }
}

public sealed class MirrorSeaLanternKeyRoomTypesPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_lantern_key_room_types";
    public static string Description => "Keep LanternKey unknown-room override bound to Act 3 (Glory) when Mirror Sea is inserted";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(MegaCrit.Sts2.Core.Models.Cards.LanternKey), nameof(MegaCrit.Sts2.Core.Models.Cards.LanternKey.ModifyUnknownMapPointRoomTypes), [typeof(IReadOnlySet<RoomType>)])];

    [HarmonyPrefix]
    public static bool Prefix(MegaCrit.Sts2.Core.Models.Cards.LanternKey __instance, IReadOnlySet<RoomType> roomTypes, ref IReadOnlySet<RoomType> __result)
    {
        IRunState? runState = __instance.Owner?.RunState;
        if (runState == null || !MirrorSeaRun.HasMirrorSea(runState))
            return true;

        __result = runState.Act.Index == 2 ? new HashSet<RoomType> { RoomType.Event } : roomTypes;
        return false;
    }
}

public sealed class MirrorSeaLanternKeyNextEventPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_lantern_key_next_event";
    public static string Description => "Keep LanternKey next-event override bound to Act 3 (Glory) when Mirror Sea is inserted";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(MegaCrit.Sts2.Core.Models.Cards.LanternKey), nameof(MegaCrit.Sts2.Core.Models.Cards.LanternKey.ModifyNextEvent), [typeof(EventModel)])];

    [HarmonyPrefix]
    public static bool Prefix(MegaCrit.Sts2.Core.Models.Cards.LanternKey __instance, EventModel currentEvent, ref EventModel __result)
    {
        IRunState? runState = __instance.Owner?.RunState;
        if (runState == null || !MirrorSeaRun.HasMirrorSea(runState))
            return true;

        __result = runState.Act.Index == 2
            ? ModelDb.Event<MegaCrit.Sts2.Core.Models.Events.WarHistorianRepy>()
            : currentEvent;
        return false;
    }
}

public sealed class MirrorSeaSaveNormalizePatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_save_normalize";
    public static string Description => "Normalize Mirror Sea save data before run load and multiplayer canonicalization";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(RunState), nameof(RunState.FromSerializable), [typeof(SerializableRun)]),
        new(typeof(RunManager), nameof(RunManager.CanonicalizeSave), [typeof(SerializableRun), typeof(ulong)])
    ];

    [HarmonyPrefix]
    public static void Prefix(SerializableRun save) => MirrorSeaSave.NormalizeRun(save);
}

public sealed class MirrorSeaActLoadPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_act_load";
    public static string Description => "Restore omitted Mirror Sea room pools before save deserialization";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(ActModel), nameof(ActModel.FromSave), [typeof(SerializableActModel)])];

    [HarmonyPrefix]
    public static void Prefix(SerializableActModel save) => MirrorSeaSave.NormalizeRoomLists(save);
}

public sealed class MirrorSeaActSerializePatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_act_serialize";
    public static string Description => "Normalize Mirror Sea room pools before multiplayer serialization";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(SerializableActModel), nameof(SerializableActModel.Serialize), [typeof(PacketWriter)])];

    [HarmonyPrefix]
    public static void Prefix(SerializableActModel __instance) => MirrorSeaSave.NormalizeRoomLists(__instance);
}

public sealed class MirrorSeaActBannerPatch : IPatchMethod
{
    private static readonly AccessTools.FieldRef<NActBanner, ActModel> ActRef =
        AccessTools.FieldRefAccess<NActBanner, ActModel>("_act");
    private static readonly AccessTools.FieldRef<NActBanner, int> ActIndexRef =
        AccessTools.FieldRefAccess<NActBanner, int>("_actIndex");
    private static readonly AccessTools.FieldRef<NActBanner, MegaLabel> ActNumberRef =
        AccessTools.FieldRefAccess<NActBanner, MegaLabel>("_actNumber");

    public static string PatchId => "nagato_mirror_sea_act_banner";
    public static string Description => "Show Act -1 on Mirror Sea banner and preserve native act numbers for subsequent acts";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NActBanner), nameof(NActBanner._Ready))];

    [HarmonyPostfix]
    public static void Postfix(NActBanner __instance)
    {
        ActModel? act = ActRef(__instance);
        if (act == null)
            return;

        if (act is MirrorSea)
        {
            ActNumberRef(__instance).SetTextAutoSize(
                new LocString("acts", MirrorSea.ActBannerNumberKey).GetFormattedText());
            return;
        }

        RunState? runState = RunManager.Instance.DebugOnlyGetState();
        if (runState == null || !MirrorSeaRun.HasMirrorSea(runState))
            return;

        int displayAct = MirrorSeaRun.GetDisplayActNumber(act, ActIndexRef(__instance), runState);
        LocString locString = new("gameplay_ui", "ACT_NUMBER");
        locString.Add("actNumber", displayAct);
        ActNumberRef(__instance).SetTextAutoSize(locString.GetFormattedText());
    }
}
