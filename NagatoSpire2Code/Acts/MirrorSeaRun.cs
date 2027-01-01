using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using NagatoSpire2.NagatoSpire2Code.Events;

namespace NagatoSpire2.NagatoSpire2Code.Acts;

public static class MirrorSeaRun
{
    private static readonly Action<RunState, IReadOnlyList<ActModel>> SetActs =
        AccessTools.PropertySetter(typeof(RunState), nameof(RunState.Acts))
            .CreateDelegate<Action<RunState, IReadOnlyList<ActModel>>>();

    private static readonly ConditionalWeakTable<RunState, HashSet<ulong>> RiftReadyPlayers = new();

    private static bool _isEnteringMirrorSea;

    public static bool HasMirrorSea(IRunState? runState) =>
        runState?.Acts.Any(act => act is MirrorSea) == true;

    private static bool CanEncounterRift(IRunState runState)
    {
        if (InkStainedSteelSakuraRun.IsBlitz(runState.GameMode)
            || runState.Act.Index != 1
            || HasMirrorSea(runState))
            return false;

        ModelId riftId = ModelDb.GetId<MirrorSeaRiftEvent>();
        if (runState is RunState concreteState &&
            (concreteState.VisitedEventIds.Contains(riftId) ||
             InkStainedSteelSakuraRun.Data.TryGet(concreteState, out var settings) && !settings.NagatoEvents))
            return false;
        return !runState.MapPointHistory.SelectMany(act => act).SelectMany(e => e.Rooms).Any(r => r.ModelId == riftId);
    }

    public static HashSet<MapCoord> GetRiftMarkers(IRunState runState)
    {
        HashSet<MapCoord> markers = [];
        if (!CanEncounterRift(runState) || runState.Map is not { } map)
            return markers;

        int treasureRow = GetMidTreasureRow(map);
        if (treasureRow < 0)
            return markers;

        var pending = new Stack<MapPoint>(map.GetPointsInRow(treasureRow).SelectMany(point => point.Children));
        HashSet<MapCoord> seen = [];
        while (pending.TryPop(out var point))
        {
            if (point.coord.row >= map.BossMapPoint.coord.row || !seen.Add(point.coord))
                continue;
            if (point.PointType == MapPointType.Unknown)
            {
                markers.Add(point.coord);
                continue;
            }
            foreach (var child in point.Children)
                pending.Push(child);
        }
        return markers;
    }

    public static bool ShouldTriggerRiftEvent(IRunState? runState, MapPointType? explicitPointType = null)
    {
        if (runState == null || !CanEncounterRift(runState))
            return false;

        MapPoint? currentPoint = runState.CurrentMapPoint;
        MapPointType pointType = explicitPointType ?? currentPoint?.PointType ?? MapPointType.Unassigned;
        if (pointType != MapPointType.Unknown)
            return false;

        if (currentPoint != null && currentPoint.coord.row >= runState.Map.BossMapPoint.coord.row)
            return false;

        return IsInAct2PostTreasureWindow(runState, currentPoint);
    }

    private static bool IsInAct2PostTreasureWindow(IRunState runState, MapPoint? currentPoint)
    {
        // 1. Direct history check: player has already visited an Act 2 Treasure map point.
        if (runState.CurrentActIndex >= 0
            && runState.CurrentActIndex < runState.MapPointHistory.Count
            && runState.MapPointHistory[runState.CurrentActIndex].Any(entry => entry.MapPointType == MapPointType.Treasure))
        {
            return true;
        }

        // 2. Map-row window check (Act 2 mid-map Treasure row < current row < Act 2 Boss row),
        //    so the first '?' between Act 2's Treasure row and Boss still triggers even when chests are replaced by elites.
        if (currentPoint == null || runState.Map == null)
            return false;

        int treasureRow = GetMidTreasureRow(runState.Map);
        return treasureRow >= 0
            && currentPoint.coord.row > treasureRow
            && currentPoint.coord.row < runState.Map.BossMapPoint.coord.row;
    }

    private static int GetMidTreasureRow(ActMap map)
    {
        int foundRow = -1;
        foreach (MapPoint point in map.GetAllMapPoints())
        {
            if (point.PointType == MapPointType.Treasure && point.coord.row > 0)
                foundRow = foundRow < 0 ? point.coord.row : Math.Min(foundRow, point.coord.row);
        }

        if (foundRow >= 0)
            return foundRow;

        int rowCount = map.GetRowCount();
        return rowCount >= 8 ? rowCount - 7 : -1;
    }

    public static int GetDisplayActNumber(ActModel act, int actIndex, IRunState? runState)
    {
        if (act is MirrorSea)
            return -1;

        if (runState == null)
            return actIndex + 1;

        int mirrorBefore = 0;
        int limit = Math.Min(actIndex, runState.Acts.Count);
        for (int i = 0; i < limit; i++)
        {
            if (runState.Acts[i] is MirrorSea)
                mirrorBefore++;
        }

        return actIndex + 1 - mirrorBefore;
    }

    /// <summary>
    /// Inserts Mirror Sea directly before Act 3 (Glory) so defeating Mirror Sea's Boss
    /// transitions into Act 3 via native ActChangeSynchronizer / RunManager.EnterNextAct.
    /// Returns the inserted act index, or the existing Mirror Sea index if already inserted.
    /// </summary>
    public static int InsertMirrorSeaAct(RunState? runState)
    {
        if (runState == null || InkStainedSteelSakuraRun.IsBlitz(runState.GameMode))
            return -1;

        for (int i = 0; i < runState.Acts.Count; i++)
        {
            if (runState.Acts[i] is MirrorSea)
                return i;
        }

        List<ActModel> acts = runState.Acts.ToList();
        int insertIndex = Math.Clamp(runState.CurrentActIndex + 1, 0, acts.Count);
        acts.Insert(insertIndex, MirrorSea.CreateForRun(runState));

        // Ensure Act 3 (Glory) always follows Mirror Sea even in non-standard/debug setups.
        if (insertIndex + 1 >= acts.Count)
        {
            ActModel glory = ModelDb.Act<Glory>().ToMutable();
#if STS2_111
            glory.GenerateRooms(runState.Rng.UpFront, runState.UnlockState, runState.Players.Count > 1);
#else
            glory.GenerateRooms(runState);
#endif
            acts.Add(glory);
        }

        SetActs(runState, acts);
        return insertIndex;
    }

    /// <summary>
    /// Called once per player's MirrorSeaRiftEvent instance when the "Enter Rift" option executes.
    /// Mirrors EventCombatSynchronizer's barrier so every peer waits for its local BeforeSharedOptionChosen
    /// animation (split-vote roulette + confirmation flash) before inserting Mirror Sea and signaling
    /// ActChangeSynchronizer to enter Mirror Sea in multiplayer lockstep.
    /// </summary>
    public static void ReadyToEnterFromRift(RunState? runState, Player? player)
    {
        if (runState == null || player == null || HasMirrorSea(runState))
            return;

        HashSet<ulong> ready = RiftReadyPlayers.GetOrCreateValue(runState);
        ready.Add(player.NetId);
        if (ready.Count < runState.Players.Count)
            return;

        ready.Clear();
        int mirrorSeaIndex = InsertMirrorSeaAct(runState);
        if (mirrorSeaIndex < 0)
            return;

        // Defer outside EventOption execution so EventRoom.Exit's AwaitPendingOptionTasks never deadlocks,
        // and synchronize the actual act transition across all peers through native ActChangeSynchronizer.
        Callable.From(() =>
        {
            if (RunManager.Instance.DebugOnlyGetState() == runState && runState.Act is not MirrorSea)
                RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady();
        }).CallDeferred();
    }

    public static async Task EnterMirrorSeaAsync(RunState? runState)
    {
        if (runState == null || _isEnteringMirrorSea || HasMirrorSea(runState))
            return;

        _isEnteringMirrorSea = true;
        try
        {
            int insertIndex = InsertMirrorSeaAct(runState);
            if (insertIndex >= 0)
                await RunManager.Instance.EnterAct(insertIndex);
        }
        finally
        {
            _isEnteringMirrorSea = false;
        }
    }
}
