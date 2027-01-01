using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Configs;
using STS2RitsuLib;
using STS2RitsuLib.RunData;

namespace NagatoSpire2.NagatoSpire2Code.Acts;

public sealed class NagatoFourthActRunData
{
    public bool Enabled { get; set; }
    public bool NagatoEvents { get; set; } = true;
}

public static class InkStainedSteelSakuraRun
{
    private static readonly Action<RunState, IReadOnlyList<ActModel>> SetActs =
        AccessTools.PropertySetter(typeof(RunState), nameof(RunState.Acts))
            .CreateDelegate<Action<RunState, IReadOnlyList<ActModel>>>();

    public static RunSavedData<NagatoFourthActRunData> Data { get; private set; } = null!;

    public static void Register()
    {
        Data = RitsuLibFramework.GetRunSavedDataStore(MainFile.ModId).Register(
            "fourth-act", static () => new NagatoFourthActRunData());
        RitsuLibFramework.SubscribeLifecycle<RunSavedDataLobbyStagingEvent>(evt =>
        {
            if (evt.IsHost && evt.Reason == RunSavedDataLobbyStagingReason.Committing)
                Data.Lobby.Set(evt.Lobby, ReadSettings());
        });
        RitsuLibFramework.SubscribeLifecycle<RunSavedDataPreparingEvent>(evt =>
        {
            if (!evt.IsMultiplayer && !Data.TryGet(evt.RunState, out _))
                Data.Set(evt.RunState, ReadSettings());
        });
    }

    private static NagatoFourthActRunData ReadSettings() => new()
    {
        Enabled = NagatoConfigPage.FourthActBinding.Read(),
        NagatoEvents = NagatoConfigPage.NagatoEventsBinding.Read()
    };

    public static void EnsureAct(RunState? runState)
    {
        if (runState == null || IsBlitz(runState.GameMode)
            || HasFourthAct(runState) || runState.Acts.Count < 3
            || runState.CurrentRoom?.IsVictoryRoom == true
            || !runState.Players.Any(player => player.Character is NagatoCharacter)
            || !Data.TryGet(runState, out var data) || !data.Enabled)
            return;

        if (!runState.Acts.Any(act => act.Index == 2))
            return;

        SetActs(runState, [.. runState.Acts, InkStainedSteelSakura.CreateForRun()]);
    }

    internal static bool IsBlitz(GameMode mode) =>
#if STS2_111
        false;
#else
        mode == GameMode.Blitz;
#endif

    public static bool HasFourthAct(IRunState runState) =>
        runState.Acts.Count > 0 && runState.Acts[^1] is InkStainedSteelSakura;
}
