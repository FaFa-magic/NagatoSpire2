using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using VoidCard = MegaCrit.Sts2.Core.Models.Cards.Void;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

internal static class NagatoMemoryEffects
{
	private sealed record FlagshipChoice(int Option);

	private static readonly ConditionalWeakTable<PlayerCombatState, FlagshipChoice> FlagshipChoices = new();

	private static LocString Text(string key) => new("static_hover_tips", $"NAGATO_SPIRE2_MEMORY_{key}");

	internal static string Title(int chapter) => Text($"{chapter}.title").GetFormattedText();
	internal static string Quote(int chapter) => Text($"{chapter}.quote").GetFormattedText();
	internal static string Name(int chapter, int option) => Text($"{chapter}_{option}.title").GetFormattedText();

	private static int BreakthroughVigor(int regen) => 8 + 3 * regen;
	private static int EvacuationBlock(int regen) => 12 + 2 * regen;

	internal static string Description(Player player, int chapter, int option)
	{
		var description = Text($"{chapter}_{option}.description");
		var state = player.PlayerCombatState;
		switch (chapter, option)
		{
			case (1, _):
				description.Add("Order", Text($"1_{option}.order"));
				break;
			case (2, 0):
			case (3, 0):
				int regen = player.Creature.GetPowerAmount<RegenPower>();
				description.Add("Regen", regen);
				description.Add("Amount", chapter == 2 ? BreakthroughVigor(regen) : EvacuationBlock(regen));
				break;
			case (2, 1):
				description.Add("Count", state?.DiscardPile.Cards.Count(card => card.Type == CardType.Status) ?? 0);
				break;
			case (3, 2):
				if (state == null || !FlagshipChoices.TryGetValue(state, out var choice))
					return Text("3_2.relief").GetFormattedText();
				description.Add("Signal", Name(1, choice.Option));
				description.Add("Order", Text($"1_{choice.Option}.order"));
				break;
		}
		return description.GetFormattedText();
	}

	internal static async Task Apply(PlayerChoiceContext context, Player player, int chapter, int option)
	{
		if (player.PlayerCombatState is not { } state || player.Creature.IsDead)
			return;

		var owner = player.Creature;
		Task Gain<T>(int amount) where T : PowerModel => PowerCmd.Apply<T>(context, owner, amount, owner, null);
		Task Order(int signal) => signal switch
		{
			0 => Gain<StrengthPower>(3),
			1 => Gain<DexterityPower>(3),
			2 => Gain<MachineLearningPower>(1),
			_ => throw new ArgumentOutOfRangeException(nameof(signal))
		};

		switch (chapter, option)
		{
			case (0, 0):
				await PowerCmd.Remove<WeakPower>(owner);
				await Gain<VigorPower>(12);
				break;
			case (0, 1):
				await PowerCmd.Remove<VulnerablePower>(owner);
				await Gain<PlatingPower>(4);
				break;
			case (0, 2):
				await PowerCmd.Remove<FrailPower>(owner);
				await Gain<EnergyNextTurnPower>(2);
				break;
			case (1, _):
				FlagshipChoices.AddOrUpdate(state, new FlagshipChoice(option));
				await Order(option);
				if (option == 0)
					await Gain<RegenPower>(3);
				else if (option == 1)
					await CardPileCmd.AddToCombatAndPreview<Wound>(owner, PileType.Discard, 2, null);
				else
					await CardPileCmd.AddToCombatAndPreview<VoidCard>(owner, PileType.Draw, 1, null, CardPilePosition.Top);
				break;
			case (2, 0):
			case (3, 0):
				int regen = owner.GetPowerAmount<RegenPower>();
				await PowerCmd.Remove<RegenPower>(owner);
				if (chapter == 2)
					await Gain<VigorPower>(BreakthroughVigor(regen));
				else
					await Gain<BlockNextTurnPower>(EvacuationBlock(regen));
				break;
			case (2, 1):
				int exhausted = 0;
				foreach (var card in state.DiscardPile.Cards.Where(card => card.Type == CardType.Status).ToArray())
				{
					if (owner.IsDead || player.PlayerCombatState != state || CombatManager.Instance.IsOverOrEnding)
						return;
					if (card.Pile == state.DiscardPile && await CardCmd.Exhaust(context, card) is { success: true })
						exhausted++;
				}
				if (exhausted > 0 && player.PlayerCombatState == state && !owner.IsDead && !CombatManager.Instance.IsOverOrEnding)
					await Gain<PlatingPower>(2 * exhausted);
				break;
			case (2, 2):
				await Gain<EnergyNextTurnPower>(3);
				await Gain<DrawCardsNextTurnPower>(3);
				await Gain<RegenPower>(4);
				break;
			case (3, 1):
				await Gain<VigorPower>(30);
				await Gain<RegenPower>(6);
				break;
			case (3, 2):
				if (FlagshipChoices.TryGetValue(state, out var choice))
					await Order(choice.Option);
				else
					await Gain<ArtifactPower>(1);
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(option));
		}
	}
}
