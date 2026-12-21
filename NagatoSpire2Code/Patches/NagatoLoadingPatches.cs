using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public static class NagatoLoadingPatches
{
	public sealed class PileFramePatch : IPatchMethod
	{
		public static string PatchId => "nagato_card_pile_frame";
		public static string Description => "Decorate Nagato's combat piles and the loading pile";
		public static bool IsCritical => false;
		public static ModPatchTarget[] GetTargets() =>
			[new(typeof(NCardPileScreen), nameof(NCardPileScreen.ShowScreen), [typeof(CardPile), typeof(string[])])];

		[HarmonyPostfix]
		public static void Postfix(NCardPileScreen __result) => NNagatoCardPileFrame.Attach(__result);
	}

	public sealed class PowerExhaustPatch : IPatchMethod
	{
		public static string PatchId => "nagato_power_exhaust_visual";
		public static string Description => "Keep the power flight animation in sole control of an exhausted card node";
		public static bool IsCritical => true;
		public static ModPatchTarget[] GetTargets() =>
			[new(typeof(CardPileCmd), nameof(CardPileCmd.GetTweenForCardsChangingPiles),
				[typeof(IEnumerable<CardPileAddResult>), typeof(bool)])];

		[HarmonyPrefix]
		public static bool Prefix(IEnumerable<CardPileAddResult> results, bool fromSilentAdd, ref (Tween?, bool) __result)
		{
			if (fromSilentAdd || results is not IReadOnlyList<CardPileAddResult> { Count: 1 } batch ||
				batch[0] is not { success: true, oldPile.Type: PileType.Play, targetPile: PileType.Exhaust })
				return true;

			var card = batch[0].cardAdded;
			if (card.Type != CardType.Power || card.Pile is not { Type: PileType.Exhaust } pile ||
				(card.Affliction is not Sealed { IsAutoplaying: true } && !card.Owner.Creature.HasPower<SoulWelcomingPower>()))
				return true;

			if (NCombatRoom.Instance is not { } room || room.Ui.GetCardFromPlayContainer(card) is not { } node ||
				!room.CombatVfxContainer.GetChildren().OfType<NCardFlyPowerVfx>().Any(flight => flight.CardNode == node))
				return true;

			pile.InvokeCardAddFinished();
			__result = (null, true);
			return false;
		}
	}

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

	private static bool IsLocalNagatoCard(CardModel? card) =>
		card is { IsMutable: true, Owner: { Character: NagatoCharacter } player } && LocalContext.IsMe(player);

	private static bool IsActiveHandCard(NPlayerHand hand, NHandCardHolder holder, NCard card) =>
		holder.CardNode == card && holder.GetParent() == hand.CardHolderContainer &&
		!hand.IsAwaitingPlay(holder) && !hand.IsInCardSelection && card.Model?.Pile?.Type == PileType.Hand;

	public sealed class HandHolderPatch : IPatchMethod
	{
		public static string PatchId => "nagato_loading_mascot";
		public static string Description => "Attach the manual loading button and track Nagato's hand visuals";
		public static bool IsCritical => true;
		public static ModPatchTarget[] GetTargets() => [new(typeof(NHandCardHolder), nameof(NHandCardHolder._Ready), [])];
		[HarmonyPostfix]
		public static void Postfix(NHandCardHolder __instance)
		{
			NNagatoLoadingButton.Attach(__instance);
			if (!IsLocalNagatoCard(__instance.CardModel))
				return;

			__instance.ChildExitingTree += child =>
			{
				if (child == __instance.CardNode && child is NCard { Model: { Pile.Type: PileType.Hand } model } card)
					Callable.From(() => RestoreDetachedCard(__instance, card, model)).CallDeferred();
			};
		}

		private static void RestoreDetachedCard(NHandCardHolder holder, NCard card, CardModel model)
		{
			if (!GodotObject.IsInstanceValid(holder) || !holder.IsInsideTree() || holder.IsQueuedForDeletion() ||
				!GodotObject.IsInstanceValid(card) || card.GetParent() != null || card.Model != model ||
				NCombatRoom.Instance?.Ui is not { } ui || !IsActiveHandCard(ui.Hand, holder, card) ||
				ui.PlayQueue.GetCardNode(model) != null)
				return;

			var replacement = NCard.Create(model);
			if (replacement == null)
				return;

			var index = holder.GetIndex();
			replacement.GlobalPosition = holder.GlobalPosition;
			ui.Hand.RemoveCardHolder(holder);
			ui.Hand.Add(replacement, index);
		}
	}

	public sealed class HandEntryPatch : IPatchMethod
	{
		public static string PatchId => "nagato_hand_card_reentry";
		public static string Description => "Restore the existing hand visual on a repeated draw animation callback";
		public static bool IsCritical => false;
		public static ModPatchTarget[] GetTargets() => [new(typeof(NPlayerHand), nameof(NPlayerHand.Add), [typeof(NCard), typeof(int)])];

		[HarmonyPrefix]
		public static bool Prefix(NPlayerHand __instance, NCard card, ref NHandCardHolder __result)
		{
			if (card.Model is not { } model || !IsLocalNagatoCard(model) ||
				__instance.GetCardHolder(model) is not NHandCardHolder holder || !IsActiveHandCard(__instance, holder, card))
				return true;

			if (card.GetParent() is not { } parent || (parent != holder && parent != NCombatRoom.Instance?.Ui))
				return true;
			if (parent != holder)
				card.Reparent(holder, false);
			card.Position = Vector2.Zero;
			card.Rotation = 0f;
			card.Scale = Vector2.One;
			__result = holder;
			return false;
		}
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
			}
			catch
			{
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
