using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using STS2RitsuLib;
using STS2RitsuLib.RunData;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

public sealed class KawakazeIntelligence
{
    private static RunSavedData<KawakazeIntelligence> Data = null!;

    public int Amount { get; set; }

    public static void Register() => Data ??= RitsuLibFramework.GetRunSavedDataStore(MainFile.ModId)
        .Register<KawakazeIntelligence>("kawakaze-intelligence");

    internal static void AfterCombatEnd(CombatRoom room)
    {
        if (room.CombatState.RunState is not RunState run)
            return;

        if (room.RoomType == RoomType.Boss)
            Data.Remove(run);
        if (room.CombatState.EscapedCreatures.Any(creature => creature.Monster is KawakazeMeta))
            Data.Set(run, new() { Amount = 3 });
    }

    internal static async Task Apply(CombatState? combat)
    {
        if (combat?.Encounter?.RoomType != RoomType.Boss || combat.RunState is not RunState run ||
            !Data.TryGet(run, out var data))
            return;

        var context = new ThrowingPlayerChoiceContext();
        var players = combat.PlayerCreatures;
        await PowerCmd.Apply<WeakPower>(context, players, data.Amount, null, null);
        await PowerCmd.Apply<VulnerablePower>(context, players, data.Amount, null, null);
        await PowerCmd.Apply<FrailPower>(context, players, data.Amount, null, null);
    }
}
