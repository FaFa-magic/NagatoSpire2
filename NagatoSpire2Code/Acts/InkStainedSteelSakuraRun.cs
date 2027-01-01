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
    public ulong? RequiredNagatoPlayerId { get; set; }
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
                Data.Lobby.Set(evt.Lobby, ReadSettings(evt.Lobby.NetService.NetId));
        });
        RitsuLibFramework.SubscribeLifecycle<RunSavedDataPreparingEvent>(PrepareRun);
    }

    private static NagatoFourthActRunData ReadSettings(ulong hostId) => new()
    {
        Enabled = NagatoConfigPage.FourthActBinding.Read(),
        NagatoEvents = NagatoConfigPage.NagatoEventsBinding.Read(),
        RequiredNagatoPlayerId = NagatoConfigPage.NagatoOnlyBinding.Read() ? hostId : null
    };

    private static void PrepareRun(RunSavedDataPreparingEvent evt)
    {
        var run = evt.RunState;
        if (!Data.TryGet(run, out var settings))
        {
            if (evt.IsMultiplayer)
                return;
            settings = ReadSettings(run.Players[0].NetId);
        }

        // Random characters resolve after lobby commit. Save the resulting route once for all peers.
        if (settings.RequiredNagatoPlayerId is { } hostId)
        {
            if (!run.Players.Any(player => player.NetId == hostId && player.Character is NagatoCharacter))
            {
                settings.Enabled = false;
                settings.NagatoEvents = false;
            }
            settings.RequiredNagatoPlayerId = null;
        }
        Data.Set(run, settings);
    }

    public static void EnsureAct(RunState? runState)
    {
        if (runState == null || IsBlitz(runState.GameMode)
            || HasFourthAct(runState) || runState.Acts.Count < 3
            || runState.CurrentRoom?.IsVictoryRoom == true
            || !Data.TryGet(runState, out var data) || !data.Enabled)
            return;

        if (!runState.Acts.Any(act => act.Index == 2))
            return;

        SetActs(runState, [.. runState.Acts, InkStainedSteelSakura.CreateForRun()]);
    }

    internal static bool IsBlitz(GameMode mode) => GameApi.Current.IsBlitz(mode);

    public static bool HasFourthAct(IRunState runState) =>
        runState.Acts.Count > 0 && runState.Acts[^1] is InkStainedSteelSakura;
}
