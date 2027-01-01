using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Singleton;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using NagatoSpire2.NagatoSpire2Code.Patches;

namespace NagatoSpire2.NagatoSpire2Code;

internal partial class GameApi
{
    internal static GameApi Current { get; private set; } = new();
    internal virtual bool IsModern => false;

    internal static void Initialize()
    {
        var game = ReleaseInfoManager.Instance.SemVer;
        Current = game switch
        {
            { Major: 0, Minor: 111 } => new GameApi(),
            { Major: 0, Minor: 115 } => GetModernApi(),
            _ => throw new NotSupportedException($"[{MainFile.ModId}] Expected 0.111.x or 0.115.x, found {game}.")
        };
        Log.Info($"[{MainFile.ModId}] Game {game}, using {Current.GetType().Name}.");
    }

    private static GameApi GetModernApi()
    {
        const string name = MainFile.ModId + ".Modern";
        var assembly = ModManager.Mods.Where(m => m.manifest?.id == MainFile.ModId)
            .SelectMany(m => m.assemblies)
            .SingleOrDefault(a => a.GetName().Name == name);
        if (assembly == null || assembly.GetName().Version != typeof(GameApi).Assembly.GetName().Version)
            throw new InvalidOperationException($"[{MainFile.ModId}] Missing or incompatible {name}.dll in extra_dlls.");
        var type = assembly.GetType(typeof(GameApi).Namespace + ".ModernApi", throwOnError: true)!;
        return (GameApi)Activator.CreateInstance(type)!;
    }

    internal virtual Type MultiplayerScalingType => typeof(MultiplayerScalingModel);
    internal virtual bool IsBlitz(GameMode mode) => false;
    internal virtual AscensionManager Ascension(SerializableRun save) => new(save.Ascension);
    internal virtual IReadOnlyList<MapCoord> Visited(IRunState run) => (run as RunState)?.VisitedMapCoords ?? [];
    internal virtual void GenerateRooms(ActModel act, RunState run) =>
        act.GenerateRooms(run.Rng.UpFront, run.UnlockState, run.Players.Count > 1);
    internal virtual Task ConvertHealing(Creature target, decimal amount) => BlossomGraceDamagePatch.Deal(target, amount);
    internal virtual void AlignRewardTip(NHoverTipSet tips, NRewardButton button) =>
        tips.SetAlignment(button, HoverTipAlignment.Right);
}
