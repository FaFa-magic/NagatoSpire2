using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

internal static class NagatoMemoryEffects
{
	private sealed record FlagshipChoice(int Option);

	private static readonly ConditionalWeakTable<PlayerCombatState, FlagshipChoice> FlagshipChoices = new();

	private static string Text(string key) =>
		new LocString("static_hover_tips", $"NAGATO_SPIRE2_MEMORY_{key}").GetFormattedText();

	internal static string Title(int chapter) => Text($"{chapter}.title");
	internal static string Quote(int chapter) => Text($"{chapter}.quote");
	internal static string Name(int chapter, int option) => Text($"{chapter}_{option}.title");

	internal static string Description(Player player, int chapter, int option)
	{
		(chapter, option) = Resolve(player, chapter, option);
		return Text($"{chapter}_{option}.description");
	}

	private static (int, int) Resolve(Player player, int chapter, int option)
	{
		if (chapter != 3 || option != 2)
			return (chapter, option);

		return (1, player.PlayerCombatState is { } state && FlagshipChoices.TryGetValue(state, out var choice)
			? choice.Option : 0);
	}

	internal static async Task Apply(PlayerChoiceContext context, Player player, int chapter, int option)
	{
		if (player.PlayerCombatState is not { } state || player.Creature.IsDead)
			return;

		if (chapter == 1)
			FlagshipChoices.AddOrUpdate(state, new FlagshipChoice(option));

		var owner = player.Creature;
		Task Gain<T>(int amount) where T : PowerModel => PowerCmd.Apply<T>(context, owner, amount, owner, null);

		switch (Resolve(player, chapter, option))
		{
			case (0, 0):
				await PowerCmd.Remove<WeakPower>(owner);
				await Gain<VigorPower>(6);
				break;
			case (0, 1):
				await PowerCmd.Remove<VulnerablePower>(owner);
				await Gain<PlatingPower>(4);
				break;
			case (0, 2):
				await PowerCmd.Remove<FrailPower>(owner);
				await Gain<EnergyNextTurnPower>(2);
				break;
			case (1, 0):
				await Gain<StrengthPower>(2);
				break;
			case (1, 1):
				await Gain<DexterityPower>(2);
				break;
			case (1, 2):
				await Gain<MachineLearningPower>(1);
				break;
			case (2, 0):
				await Gain<VigorPower>(24);
				await Gain<VulnerablePower>(1);
				break;
			case (2, 1):
				await Gain<PlatingPower>(12);
				await Gain<WeakPower>(1);
				break;
			case (2, 2):
				await Gain<EnergyNextTurnPower>(2);
				await Gain<DrawCardsNextTurnPower>(2);
				await Gain<RegenPower>(2);
				break;
			case (3, 0):
				await PowerCmd.Remove<RegenPower>(owner);
				await Gain<ArtifactPower>(2);
				break;
			case (3, 1):
				await Gain<RegenPower>(6);
				await Gain<PlatingPower>(18);
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(option));
		}
	}
}
