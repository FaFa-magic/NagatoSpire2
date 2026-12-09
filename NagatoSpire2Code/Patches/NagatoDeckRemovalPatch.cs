using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Relics;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoDeckRemovalPatch : IPatchMethod
{
	public readonly record struct Removal(CardModel Card, LongevityCharm Relic);
	public static string PatchId => "nagato_deck_removal";
	public static string Description => "Resolve Longevity Charm after native deck removal completes";
	public static bool IsCritical => true;
	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(CardPileCmd), nameof(CardPileCmd.RemoveFromDeck), [typeof(IReadOnlyList<CardModel>), typeof(bool)])];

	[HarmonyPrefix]
	public static void Prefix(IReadOnlyList<CardModel> cards, out Removal[] __state) =>
		__state = cards.Where(card => card.Pile?.Type == PileType.Deck && !card.HasBeenRemovedFromState)
			.SelectMany(card => card.Owner.Relics.OfType<LongevityCharm>().Where(relic => !relic.IsMelted).Select(relic => new Removal(card, relic))).ToArray();

	[HarmonyPostfix]
	public static void Postfix(ref Task __result, Removal[] __state)
	{
		if (__state.Length > 0)
			__result = Complete(__result, __state);
	}

	private static async Task Complete(Task original, Removal[] removals)
	{
		await original;
		foreach (var removal in removals)
			if (removal.Card.HasBeenRemovedFromState && removal.Relic.Owner.Relics.Contains(removal.Relic))
				await removal.Relic.AfterDeckRemoval();
	}
}
