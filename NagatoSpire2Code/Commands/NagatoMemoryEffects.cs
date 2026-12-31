using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

internal static class NagatoMemoryEffects
{
    private static string Text(string key) =>
        new LocString("static_hover_tips", $"NAGATO_SPIRE2_MEMORY_{key}").GetFormattedText();

    internal static string Title(int chapter) => Text($"{chapter}.title");
    internal static string Quote(int chapter) => Text($"{chapter}.quote");
    internal static string Name(int chapter, int option) => Text($"{chapter}_{option}.title");
    internal static string Description(int chapter, int option) => Text($"{chapter}_{option}.description");

    internal static Task Apply(PlayerChoiceContext context, Creature boss, Player player, int chapter, int option)
    {
        var owner = player.Creature;
        Task Vow<T>() where T : PowerModel => PowerCmd.Apply<T>(context, owner, 1m, boss, null);

        return (chapter, option) switch
        {
            (0, 0) => PowerCmd.Remove<VulnerablePower>(owner),
            (0, 1) => PowerCmd.Remove<WeakPower>(owner),
            (0, 2) => PowerCmd.Remove<FrailPower>(owner),
            (1, 0) => Exhaust(context, player, card => card is BadLuck or Regret),
            (1, 1) => Exhaust(context, player, card => card is Normality or Decay),
            (1, 2) => Exhaust(context, player, card => card is Enthralled or Greed),
            (2, 0) => Vow<TwinCranesPower>(),
            (2, 1) => Vow<BurntOfferingPower>(),
            (2, 2) => Vow<ResonantBellPower>(),
            (3, 0) => Vow<RisingTollPower>(),
            (3, 1) => Vow<TwinSalvoPower>(),
            (3, 2) => Vow<EchoingPainPower>(),
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
    }

    private static async Task Exhaust(PlayerChoiceContext context, Player player, Func<CardModel, bool> matches)
    {
        if (player.PlayerCombatState is not { } state)
            return;

        var cards = state.AllCards;
        if (NagatoLoadingPile.HasLoadingPile(player))
            cards = cards.Concat(NagatoLoadingPile.GetCards(player)).Distinct();
        foreach (var card in cards.Where(matches).ToArray())
        {
            if (player.Creature.IsDead || player.PlayerCombatState != state || CombatManager.Instance.IsOverOrEnding)
                return;
            if (card.Owner == player && card.Pile is { Type: not (PileType.Exhaust or PileType.Play) })
                await CardCmd.Exhaust(context, card);
        }
    }

    internal static async Task EndPhase(ICombatState combat)
    {
        foreach (var player in combat.PlayerCreatures)
        {
            foreach (var power in player.Powers.Where(p => p is GraceVowPower or RisingTollPower or TwinSalvoPower or EchoingPainPower).ToArray())
                await PowerCmd.Remove(power);
        }
    }
}
