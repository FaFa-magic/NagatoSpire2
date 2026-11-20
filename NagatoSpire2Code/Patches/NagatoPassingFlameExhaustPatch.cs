using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Multiplay;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoPassingFlameExhaustPatch : IPatchMethod
{
	public static string PatchId => "nagato_passing_flame_exhaust";
	public static string Description => "Pass an exhausted Passing Flame to an ally after exhaust hooks resolve";
	public static bool IsCritical => true;

	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(CardCmd), nameof(CardCmd.Exhaust), [typeof(PlayerChoiceContext), typeof(CardModel), typeof(bool), typeof(bool)])];

	[HarmonyPostfix]
	public static void Postfix(CardModel card, ref Task<CardPileAddResult?> __result)
	{
		if (card is PassingFlame flame)
			__result = Complete(__result, flame);
	}

	private static async Task<CardPileAddResult?> Complete(Task<CardPileAddResult?> original, PassingFlame flame)
	{
		var result = await original;
		if (result is { success: true })
			await flame.PassAfterExhaust();
		return result;
	}
}
