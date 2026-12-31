using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Networking;
using NagatoSpire2.NagatoSpire2Code.Nodes.Screens;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

internal static class NagatoMemoryCmd
{
    internal static async Task Choose(NagatoBoss boss, int chapter)
    {
        if (boss.Creature.CombatState is not { } combat || boss.Creature.IsDead || boss.IsKamui ||
            CombatManager.Instance.IsOverOrEnding)
            return;

        var players = combat.RunState.Players.Where(player => player.Creature.CombatState == combat &&
            player.PlayerCombatState != null && !player.Creature.IsDead).ToArray();
        var choices = await Task.WhenAll(players.Select(player => Select(player, chapter)));
        for (int i = 0; i < players.Length; i++)
        {
            if (boss.Creature.CombatState != combat || boss.Creature.IsDead || boss.IsKamui || CombatManager.Instance.IsOverOrEnding)
                break;
            var player = players[i];
            if (player.Creature.CombatState != combat || player.Creature.IsDead)
                continue;

            var context = new BlockingPlayerChoiceContext();
            int option = choices[i];
            await NagatoChoiceCmd.Resolve(context, player, () => NagatoMemoryEffects.Apply(context, boss.Creature, player, chapter, option));
        }
    }

    private static async Task<int> Select(Player player, int chapter)
    {
        var run = RunManager.Instance;
        var sync = run.PlayerChoiceSynchronizer;
        if (sync == null)
            return 0;

        uint id = sync.ReserveChoiceId(player);
        var mode = run.NetService.Type;
        if (mode == NetGameType.Replay || mode != NetGameType.Singleplayer && !LocalContext.IsMe(player))
        {
            var result = await NagatoHostChoiceSync.WaitForPlayer(player, id, () => PlayerChoiceResult.FromIndex(0));
            return Normalize(result.AsIndex());
        }

        int option = NonInteractiveMode.IsActive || run.CardSelectorStack.LocalSelector != null
            ? 0
            : Normalize(await NNagatoMemoryScreen.ChooseAsync(chapter));
        if (run.PlayerChoiceSynchronizer == sync && player.Creature.CombatState != null)
            sync.SyncLocalChoice(player, id, PlayerChoiceResult.FromIndex(option));
        return option;
    }

    private static int Normalize(int option) => option is >= 0 and < 3 ? option : 0;
}
