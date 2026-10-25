using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Capabilities;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using STS2RitsuLib.Models.Capabilities;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

public static class NagatoCardSlots
{
	public const int InitialCapacity = 4;
	private static readonly ConditionalWeakTable<PlayerCombatState, Slots> States = new();

	private sealed class Slots(int capacity)
	{
		public int Capacity = capacity;
		public readonly Queue<LoadEntry> Pending = new();
		public readonly Dictionary<CardModel, PlayEntry> Playing = [];
		public CardModel? NextSalvoCard;
		public bool Resolving;
		public int LastSalvoTurn;
	}

	internal sealed class PlayEntry(CardModel card, PlayerCombatState combat, PlayEntry? previous, bool isSalvo)
	{
		public CardModel Card { get; } = card;
		public PlayerCombatState Combat { get; } = combat;
		public PlayEntry? Previous { get; } = previous;
		public bool IsSalvo { get; } = isSalvo;
		public bool LoadAfterPlay;
	}

	private sealed class LoadEntry(CardModel card)
	{
		public CardModel Card { get; } = card;
		internal bool Ready;
		internal bool Load;
	}

	private static Slots GetState(Player player) => States.GetValue(player.PlayerCombatState!,
		_ => new Slots(player.Character is NagatoCharacter ? InitialCapacity : 0));

	public static int GetCapacity(Player player)
	{
		if (player.PlayerCombatState is not { } state)
			return 0;
		return player.Character is NagatoCharacter || States.TryGetValue(state, out var slots) && slots.Capacity > 0 || GetCards(player).Count > 0
			? InitialCapacity : 0;
	}

	public static IReadOnlyList<CardModel> GetCards(Player player) =>
		player.PlayerCombatState?.PlayPile.Cards
			.Where(card => !card.HasBeenRemovedFromState && GetSlot(card) > 0).OrderBy(GetSlot).ToArray() ?? [];

	public static int GetEmptySlotCount(Player player)
	{
		if (player.PlayerCombatState is not { } state)
			return 0;
		int pending = GetState(player).Pending
			.Where(entry => entry.Card.Owner == player && !entry.Card.HasBeenRemovedFromState &&
				(!entry.Ready || entry.Load && IsStored(entry.Card, state)) && GetSlot(entry.Card) == 0)
			.Select(entry => entry.Card).Distinct().Count();
		return Math.Max(0, InitialCapacity - GetCards(player).Count - pending);
	}

	private static int GetSlot(CardModel card) => ModelCapabilities.TryGet(card, out var capabilities)
		? capabilities.Get<LoadedCardCapability>()?.SlotIndex ?? 0 : 0;

	public static bool IsSalvo(CardModel card) => card.Owner?.PlayerCombatState is { } combat &&
		States.TryGetValue(combat, out var slots) && slots.Playing.TryGetValue(card, out var play) && play.IsSalvo;

	internal static PlayEntry? BeginPlay(CardModel card)
	{
		if (card.Owner?.PlayerCombatState is not { } combat)
			return null;
		var slots = GetState(card.Owner);
		bool isSalvo = slots.NextSalvoCard == card;
		if (isSalvo)
			slots.NextSalvoCard = null;
		var entry = new PlayEntry(card, combat, slots.Playing.GetValueOrDefault(card), isSalvo);
		slots.Playing[card] = entry;
		return entry;
	}

	internal static void EndPlay(PlayEntry entry)
	{
		if (!States.TryGetValue(entry.Combat, out var slots) || slots.Playing.GetValueOrDefault(entry.Card) != entry)
			return;
		if (entry.Previous is { } previous)
			slots.Playing[entry.Card] = previous;
		else
			slots.Playing.Remove(entry.Card);
	}

	internal static async Task FinishPlay(PlayerChoiceContext choiceContext, PlayEntry entry)
	{
		EndPlay(entry);
		if (!entry.LoadAfterPlay || entry.Card.Affliction is Sealed { IsAutoplaying: true } ||
			!CanResolve(entry.Card.Owner, entry.Combat))
			return;
		if (entry.Previous is { } previous)
			previous.LoadAfterPlay = true;
		else
			await Load(choiceContext, entry.Card);
	}

	public static async Task Load(PlayerChoiceContext choiceContext, CardModel card, bool generated = false)
	{
		var player = card.Owner;
		if (player.PlayerCombatState is not { } state || !CanResolve(player, state))
			return;
		var slots = GetState(player);
		if (slots.Playing.TryGetValue(card, out var play))
		{
			play.LoadAfterPlay = true;
			return;
		}
		if (GetCards(player).Contains(card) || slots.Pending.Any(entry => entry.Card == card) ||
			GetEmptySlotCount(player) == 0)
			return;
		var entry = new LoadEntry(card);
		slots.Pending.Enqueue(entry);
		try
		{
			if (generated)
				await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Play, player);
			entry.Load = card.Owner == player && player.PlayerCombatState == state && await Stage(card);
		}
		finally
		{
			entry.Ready = true;
			AssignSlots(player, state);
		}
	}

	private static async Task<bool> Stage(CardModel card)
	{
		var player = card.Owner;
		if (player.PlayerCombatState is not { } state || !CanResolve(player, state) || card.HasBeenRemovedFromState)
			return false;
		var slots = GetState(player);
		if (slots.Capacity == 0)
			slots.Capacity = InitialCapacity;
		NNagatoCardSlots.RemoveHandVisual(card);
		if (card.Pile == state.PlayPile)
			return true;
		return (await CardPileCmd.Add(card, PileType.Play, skipVisuals: true)).success && card.Pile == state.PlayPile;
	}

	private static void AssignSlots(Player player, PlayerCombatState state)
	{
		if (!CanResolve(player, state) || !States.TryGetValue(state, out var slots))
			return;
		while (CanResolve(player, state) && slots.Pending.TryPeek(out var entry) && entry.Ready)
		{
			slots.Pending.Dequeue();
			var loaded = GetCards(player);
			if (!entry.Load || entry.Card.Owner != player || !IsStored(entry.Card, state) || loaded.Contains(entry.Card))
				continue;
			for (int i = 0; i < loaded.Count; i++)
				loaded[i].Capability<LoadedCardCapability>()!.SetSlot(i + 1);
			entry.Card.GetOrCreateCapability<LoadedCardCapability>().SetSlot(loaded.Count + 1);
		}
	}

	internal static async Task SalvoAtTurnEnd(PlayerChoiceContext choiceContext, Player player)
	{
		if (player.PlayerCombatState is not { Phase: PlayerTurnPhase.End } state || !CanResolve(player, state) ||
			GetCapacity(player) == 0)
			return;
		var slots = GetState(player);
		if (slots.Resolving || slots.LastSalvoTurn == state.TurnNumber)
			return;
		slots.LastSalvoTurn = state.TurnNumber;
		var batch = GetCards(player);
		if (batch.Count != slots.Capacity || slots.Pending.Count > 0)
			return;
		slots.Resolving = true;
		try
		{
			foreach (var card in batch)
				card.Capability<LoadedCardCapability>()!.SetSlot(0);
			foreach (var card in batch)
			{
				if (!CanResolve(player, state))
					break;
				if (!IsStored(card, state))
					continue;
				slots.NextSalvoCard = card;
				try
				{
					if (card.Affliction is Sealed seal)
						await seal.Play(choiceContext);
					else
						await CardCmd.AutoPlay(choiceContext, card, null);
				}
				finally
				{
					slots.NextSalvoCard = null;
				}
			}
			foreach (var listener in player.Creature.Powers.Cast<AbstractModel>().Concat(player.Relics.Where(relic => !relic.IsMelted))
				.Where(model => model is INagatoSalvoListener).ToArray())
			{
				if (!CanResolve(player, state))
					break;
				if (listener is PowerModel power && !player.Creature.Powers.Contains(power) ||
					listener is RelicModel relic && (!player.Relics.Contains(relic) || relic.IsMelted))
					continue;
				await ((INagatoSalvoListener)listener).AfterNagatoSalvo(choiceContext);
			}
		}
		finally
		{
			slots.Resolving = false;
		}
	}

	private static bool IsStored(CardModel card, PlayerCombatState state) =>
		!card.HasBeenRemovedFromState && card.Pile == state.PlayPile;

	private static bool CanResolve(Player player, PlayerCombatState state) =>
		player.PlayerCombatState == state && !player.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding;

	public static void Clear(Player player)
	{
		foreach (var card in GetCards(player))
			card.Capability<LoadedCardCapability>()!.SetSlot(0);
		if (player.PlayerCombatState is { } state)
			States.Remove(state);
	}

	public static void AfterCardChangedPiles(CardModel card)
	{
		if (card.Pile?.Type != PileType.Play && ModelCapabilities.TryGet(card, out var capabilities))
			capabilities.Get<LoadedCardCapability>()?.SetSlot(0);
	}
}
