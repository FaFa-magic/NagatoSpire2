using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using NagatoSpire2.NagatoSpire2Code.Events;

namespace NagatoSpire2.NagatoSpire2Code.Acts;

public static class MirrorSeaRun
{
    private static readonly Action<RunState, IReadOnlyList<ActModel>> SetActs =
        AccessTools.PropertySetter(typeof(RunState), nameof(RunState.Acts))
            .CreateDelegate<Action<RunState, IReadOnlyList<ActModel>>>();

    private static bool _isEnteringMirrorSea;

    public static bool HasMirrorSea(IRunState? runState) =>
        runState?.Acts.Any(act => act is MirrorSea) == true;

    public static bool ShouldTriggerRiftEvent(RunState? runState, MapPointType pointType)
    {
        if (runState == null
            || pointType != MapPointType.Unknown
            || runState.CurrentActIndex != 1
            || runState.Act.Index != 1
            || HasMirrorSea(runState))
        {
            return false;
        }

        ModelId riftId = ModelDb.GetId<MirrorSeaRiftEvent>();
        if (runState.VisitedEventIds.Contains(riftId))
            return false;

        // Must have already visited Act 2's mid-map Treasure chest.
        if (runState.MapPointHistory.Count <= 1)
            return false;

        IReadOnlyList<MapPointHistoryEntry> act2History = runState.MapPointHistory[1];
        return act2History.Any(entry => entry.MapPointType == MapPointType.Treasure);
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

    public static async Task EnterMirrorSeaAsync(RunState? runState)
    {
        if (runState == null || _isEnteringMirrorSea || HasMirrorSea(runState))
            return;

        _isEnteringMirrorSea = true;
        try
        {
            List<ActModel> acts = runState.Acts.ToList();
            int insertIndex = Math.Clamp(runState.CurrentActIndex + 1, 0, acts.Count);
            acts.Insert(insertIndex, MirrorSea.CreateForRun(runState));
            SetActs(runState, acts);

            await RunManager.Instance.EnterAct(insertIndex);
        }
        finally
        {
            _isEnteringMirrorSea = false;
        }
    }
}
