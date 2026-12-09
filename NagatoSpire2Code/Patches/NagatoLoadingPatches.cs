using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public static class NagatoLoadingPatches
{
	public sealed class EntryPatch : IPatchMethod
	{
		public static string PatchId => "nagato_loading_first_entry";
		public static string Description => "Unlock the loading pile on its first actual card entry";
		public static bool IsCritical => true;
		public static ModPatchTarget[] GetTargets() =>
			[new(typeof(CardPile), nameof(CardPile.AddInternal), [typeof(CardModel), typeof(int), typeof(bool)])];
		[HarmonyPostfix]
		public static void Postfix(CardPile __instance, CardModel card) => NagatoLoadingPile.OnCardAdded(__instance, card);
	}

	public sealed class HandHolderPatch : IPatchMethod
	{
		public static string PatchId => "nagato_loading_mascot";
		public static string Description => "Attach the manual loading button to combat hand cards";
		public static bool IsCritical => true;
		public static ModPatchTarget[] GetTargets() => [new(typeof(NHandCardHolder), nameof(NHandCardHolder._Ready), [])];
		[HarmonyPostfix]
		public static void Postfix(NHandCardHolder __instance) => NNagatoLoadingButton.Attach(__instance);
	}

	public sealed class PlayPatch : IPatchMethod
	{
		public static string PatchId => "nagato_loading_play";
		public static string Description => "Load a played card only after its native resolution completes";
		public static bool IsCritical => true;
		public static ModPatchTarget[] GetTargets() =>
		[
			new(typeof(CardModel), nameof(CardModel.OnPlayWrapper),
				[typeof(PlayerChoiceContext), typeof(Creature), typeof(bool), typeof(ResourceInfo), typeof(bool)])
		];

		[HarmonyPrefix]
		internal static void Prefix(CardModel __instance, out NagatoLoadingPile.PlayEntry? __state) =>
			__state = NagatoLoadingPile.BeginPlay(__instance);

		[HarmonyPostfix]
		internal static void Postfix(PlayerChoiceContext choiceContext, ref Task __result, NagatoLoadingPile.PlayEntry? __state)
		{
			if (__state != null)
				__result = Complete(__result, choiceContext, __state);
		}

		private static async Task Complete(Task original, PlayerChoiceContext context, NagatoLoadingPile.PlayEntry entry)
		{
			try
			{
				await original;
				if (entry.Card is BloodSakuraDance bloodSakuraDance)
					await bloodSakuraDance.ResolvePendingRepeats(context);
			}
			catch
			{
				if (entry.Card is BloodSakuraDance failedBloodSakuraDance)
					failedBloodSakuraDance.ClearPendingRepeats();
				NagatoLoadingPile.EndPlay(entry);
				throw;
			}
			await NagatoLoadingPile.FinishPlay(context, entry);
		}
	}

	public sealed class DrawPatch : IPatchMethod
	{
		public static string PatchId => "nagato_sealed_after_draw";
		public static string Description => "Autoplay and exhaust sealed cards after native draw hooks finish";
		public static bool IsCritical => true;
		public static ModPatchTarget[] GetTargets() =>
		[
			new(typeof(Hook), nameof(Hook.AfterCardDrawn),
				[typeof(ICombatState), typeof(PlayerChoiceContext), typeof(CardModel), typeof(bool)])
		];

		[HarmonyPrefix]
		public static void Prefix(CardModel card, out (PlayerCombatState? Combat, int Plays) __state) =>
			__state = (card.Owner?.PlayerCombatState, CountPlays(card));

		[HarmonyPostfix]
		public static void Postfix(PlayerChoiceContext choiceContext, CardModel card, ref Task __result,
			(PlayerCombatState? Combat, int Plays) __state)
		{
			if (__state.Combat != null)
				__result = Complete(__result, choiceContext, card, __state.Combat, __state.Plays);
		}

		private static int CountPlays(CardModel card) =>
			CombatManager.Instance.History.CardPlaysStarted.Count(entry => entry.CardPlay.Card == card);

		private static async Task Complete(Task original, PlayerChoiceContext context, CardModel card,
			PlayerCombatState combat, int plays)
		{
			await original;
			if (card.Owner.PlayerCombatState == combat && !card.HasBeenRemovedFromState &&
				(card.Pile?.Type is PileType.Hand or PileType.Discard or PileType.Play || NagatoLoadingPile.IsLoaded(card)) &&
				card.Affliction is Sealed seal)
				await seal.Play(context, alreadyPlayed: CountPlays(card) != plays);
		}
	}

	public sealed class ReadyPatch : IPatchMethod
	{
		public static string PatchId => "nagato_loading_ready";
		public static string Description => "Mount the loading-pile button above each player creature";
		public static bool IsCritical => true;
		public static ModPatchTarget[] GetTargets() => [new(typeof(NCreature), nameof(NCreature._Ready), [])];
		[HarmonyPostfix]
		public static void Postfix(NCreature __instance) => NNagatoLoadingPile.Attach(__instance);
	}
}
