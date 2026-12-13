using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Capabilities;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Keywords;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Powers;
using NagatoSpire2.NagatoSpire2Code.Relics;
using STS2RitsuLib.CardPiles;
using STS2RitsuLib.Models.Capabilities;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

public static class NagatoLoadingPile
{
	private static readonly ConditionalWeakTable<PlayerCombatState, LoadingState> States = new();
	public static PileType PileType => Definition.PileType;
	internal static ModCardPileDefinition Definition { get; private set; } = null!;

	private sealed class LoadingState
	{
		public bool HasLoaded;
		public bool Resolving;
		public int LastPackTurn;
		public int Sequence;
		public readonly HashSet<CardModel> Pending = [];
		public readonly Dictionary<CardModel, PlayEntry> Playing = [];
		public readonly HashSet<Shell> FiringShells = [];
	}

	internal sealed class PlayEntry(CardModel card, PlayerCombatState combat, PlayEntry? previous)
	{
		public CardModel Card { get; } = card;
		public PlayerCombatState Combat { get; } = combat;
		public PlayEntry? Previous { get; } = previous;
		public bool LoadAfterPlay;
	}

	public static void Register() => Definition = ModCardPileRegistry.For(MainFile.ModId).RegisterOwned("LoadingPile",
		new ModCardPileSpec
		{
			Style = ModCardPileUiStyle.Headless,
			IconPath = "res://NagatoSpire2/images/ui/loading/loading_shell_icon.tres",
			VisibleWhen = context => context.Player is { } player && HasLoadingPile(player) &&
				!player.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding,
			View = new ModCardPileViewSpec { EnableCardInspect = true },
			OnOpen = NNagatoLoadingPile.Open,
			FlightTargetPositionResolver = NNagatoLoadingPile.GetFlightTarget
		});

	private static LoadingState GetState(Player player) => States.GetOrCreateValue(player.PlayerCombatState!);

	internal static bool HasLoadingPile(Player player) => player.PlayerCombatState is { } state &&
		(player.Character is NagatoCharacter || States.TryGetValue(state, out var loading) && loading.HasLoaded);

	internal static void OnCardAdded(CardPile pile, CardModel card)
	{
		if (pile.Type == PileType && card.Owner?.PlayerCombatState is { } state)
			States.GetOrCreateValue(state).HasLoaded = true;
	}

	public static IReadOnlyList<CardModel> GetCards(Player player) => player.PlayerCombatState == null ? [] :
		PileType.GetPile(player).Cards.Where(card => !card.HasBeenRemovedFromState)
			.OrderBy(card => card.Capability<LoadingCardCapability>()?.Sequence ?? 0).ToArray();

	public static int GetCurrentCost(CardModel card) => card.EnergyCost.CostsX
		? card.EnergyCost.GetAmountToSpend() : card.EnergyCost.GetWithModifiers(CostModifiers.All);

	public static int GetNextCost(Player player) => player.PlayerCombatState == null
		? 0 : GetStatus(PileType.GetPile(player)).NextCost;

	internal readonly record struct LoadingStatus(int Count, CardModel? Last, LoadingCardCapability? Slot)
	{
		public int NextCost => Last == null || !Last.EnergyCost.CostsX && Last.EnergyCost.GetWithModifiers(CostModifiers.None) < 0
			? 0 : (Slot?.EnergyValue ?? GetCurrentCost(Last)) + 1;
	}

	internal static LoadingStatus GetStatus(CardPile pile)
	{
		var cards = pile.Cards;
		CardModel? last = null;
		LoadingCardCapability? slot = null;
		int count = 0;
		for (int i = 0; i < cards.Count; i++)
		{
			var card = cards[i];
			if (card.HasBeenRemovedFromState)
				continue;
			count++;
			var current = card.Capability<LoadingCardCapability>();
			if ((current?.Sequence ?? 0) < (slot?.Sequence ?? 0))
				continue;
			last = card;
			slot = current;
		}
		return new(count, last, slot);
	}

	public static bool CanLoadManually(CardModel card) => TryGetManualCost(card, out _);

	private static bool TryGetManualCost(CardModel card, out int cost)
	{
		cost = 0;
		if (card.Owner is not { PlayerCombatState: { Phase: PlayerTurnPhase.Play } state } player ||
			!HasLoadingPile(player) || !CanResolve(player, state) || !player.IsActiveForHooks || !state.Hand.Cards.Contains(card))
			return false;

		cost = GetCurrentCost(card);
		return cost >= 0 && cost == GetNextCost(player);
	}

	public static bool IsLoaded(CardModel card) => card.Owner?.PlayerCombatState != null && card.Pile?.Type == PileType;

	internal static PlayEntry? BeginPlay(CardModel card)
	{
		if (card.Owner?.PlayerCombatState is not { } combat)
			return null;
		var loading = GetState(card.Owner);
		var entry = new PlayEntry(card, combat, loading.Playing.GetValueOrDefault(card));
		loading.Playing[card] = entry;
		return entry;
	}

	internal static void EndPlay(PlayEntry entry)
	{
		if (!States.TryGetValue(entry.Combat, out var loading) || loading.Playing.GetValueOrDefault(entry.Card) != entry)
			return;
		if (entry.Previous is { } previous)
			loading.Playing[entry.Card] = previous;
		else
			loading.Playing.Remove(entry.Card);
	}

	internal static async Task FinishPlay(PlayerChoiceContext choiceContext, PlayEntry entry)
	{
		EndPlay(entry);
		if (IsLoaded(entry.Card))
		{
			if (entry.Previous == null)
				await NotifyLoaded(choiceContext, entry.Card.Owner, entry.Combat, entry.Card);
			return;
		}
		if (!entry.LoadAfterPlay || entry.Card.Affliction is Sealed { IsAutoplaying: true } ||
			!CanResolve(entry.Card.Owner, entry.Combat))
			return;
		if (entry.Previous is { } previous)
			previous.LoadAfterPlay = true;
		else
			await Load(choiceContext, entry.Card);
	}

	public static async Task Load(PlayerChoiceContext choiceContext, CardModel card, bool generated = false, bool manual = false)
	{
		var player = card.Owner;
		int cost = 0;
		if (player.PlayerCombatState is not { } state || !CanResolve(player, state) || card.HasBeenRemovedFromState ||
			manual && !TryGetManualCost(card, out cost))
			return;
		var loading = GetState(player);
		if (loading.Playing.TryGetValue(card, out var play))
		{
			if (!manual)
				play.LoadAfterPlay = true;
			return;
		}
		if (IsLoaded(card) || loading.Pending.Contains(card))
			return;
		var capability = PrepareLoad(card, manual ? cost : null);
		loading.Pending.Add(card);
		CardPileAddResult result;
		try
		{
			result = generated
				? await CardPileCmd.AddGeneratedCardToCombat(card, PileType, player)
				: await CardPileCmd.Add(card, PileType);
		}
		finally
		{
			loading.Pending.Remove(card);
			if (!IsLoaded(card))
				capability.Clear();
		}
		if (result.success && card.Owner == player && IsLoaded(card))
			await NotifyLoaded(choiceContext, player, state, card);
	}

	private static async Task NotifyLoaded(
		PlayerChoiceContext choiceContext,
		Player player,
		PlayerCombatState state,
		CardModel card)
	{
		if (CanResolve(player, state) && card.Keywords.Contains(NagatoKeywords.Readiness))
			await CardPileCmd.Draw(choiceContext, 1m, player);
		if (card.Type == CardType.Power && CanResolve(player, state) && player.GetRelic<LoadingBell>() is { IsMelted: false } bell)
			await bell.AfterPowerLoaded(choiceContext);
		if (CanResolve(player, state) && player.Creature.GetPower<SalvoFirePower>() is { } salvoFire)
			await salvoFire.AfterLoad(choiceContext);
		if (CanResolve(player, state) && player.Creature.GetPower<ThousandfoldLitanyPower>() is { } litany)
			await litany.AfterLoad(choiceContext);
	}

	private static LoadingCardCapability PrepareLoad(CardModel card, int? energy = null)
	{
		var loading = GetState(card.Owner);
		var status = GetStatus(PileType.GetPile(card.Owner));
		loading.Sequence = Math.Max(loading.Sequence, status.Slot?.Sequence ?? 0) + 1;
		var capability = card.GetOrCreateCapability<LoadingCardCapability>();
		capability.Set(loading.Sequence, energy ?? Math.Max(0, GetCurrentCost(card)));
		return capability;
	}

	internal static async Task PackAfterFlush(PlayerChoiceContext choiceContext, Player player)
	{
		if (player.PlayerCombatState is not { Phase: PlayerTurnPhase.End } state || !CanResolve(player, state))
			return;
		var loading = GetState(player);
		if (loading.LastPackTurn != state.TurnNumber && await Pack(choiceContext, player))
			loading.LastPackTurn = state.TurnNumber;
	}

	public static async Task<bool> Pack(PlayerChoiceContext choiceContext, Player player)
	{
		if (player.PlayerCombatState is not { } state || !CanResolve(player, state))
			return false;
		var loading = GetState(player);
		if (loading.Resolving || loading.Pending.Count > 0)
			return false;
		var batch = GetCards(player).Select(card => (Card: card,
			Energy: card.Capability<LoadingCardCapability>()?.EnergyValue ?? Math.Max(0, GetCurrentCost(card)))).ToArray();
		if (batch.Length == 0 || player.Creature.CombatState is not { } combat)
			return false;
		loading.Resolving = true;
		try
		{
			await NNagatoLoadingPile.PackAnimation(player);
			if (!CanResolve(player, state))
				return false;
			var shell = combat.CreateCard<Shell>(player);
			shell.GetOrCreateCapability<PackedShellCapability>().Bind(batch);
			try
			{
				await CardPileCmd.RemoveFromCombat(batch.Select(entry => entry.Card), skipVisuals: true);
				if (!CanResolve(player, state))
					return false;
				var result = await CardPileCmd.AddGeneratedCardToCombat(shell, PileType.Draw, player, CardPilePosition.Bottom);
				if (!result.success)
					throw new InvalidOperationException("Could not add packed Shell to the draw pile.");
				shell.Pile?.InvokeCardAddFinished();
				return true;
			}
			catch
			{
				if (CanResolve(player, state))
					foreach (var entry in batch)
					{
						if (entry.Card.Pile != null)
							continue;
						entry.Card.HasBeenRemovedFromState = false;
						entry.Card.GetOrCreateCapability<LoadingCardCapability>().Set(++loading.Sequence, entry.Energy);
						await CardPileCmd.Add([entry.Card], PileType.GetPile(player), isChangingOwners: true, skipVisuals: true);
					}
				throw;
			}
		}
		finally { loading.Resolving = false; }
	}

	internal static async Task FireShell(PlayerChoiceContext choiceContext, Shell shell)
	{
		var player = shell.Owner;
		if (player.PlayerCombatState is not { } state || !CanResolve(player, state))
			return;
		var loading = GetState(player);
		if (!loading.FiringShells.Add(shell))
			return;
		try
		{
			shell.Capability<PackedShellCapability>()?.RestoreForCombat(player);
			foreach (var entry in shell.Contents)
			{
				if (!CanResolve(player, state))
					break;
				var card = entry.Card;
				if (loading.Playing.ContainsKey(card))
					continue;
				card.HasBeenRemovedFromState = false;
				if (player.Creature.CombatState is { } combat && !combat.ContainsCard(card))
					combat.AddCard(card, player);
				if (card.Owner != player)
					await CardPileCmd.GiveToAnotherPlayer(card, player, PileType.Play);
				else
					await CardPileCmd.Add([card], PileType.Play.GetPile(player), isChangingOwners: true);
				if (!CanResolve(player, state) || card.Owner != player || card.Pile?.Type != PileType.Play)
					continue;
				if (card.EnergyCost.CostsX)
					card.EnergyCost.CapturedXValue = entry.EnergyValue;
				if (card.Affliction is Sealed seal)
					await seal.Play(choiceContext, preserveXValue: true);
				else if (player.Creature.GetPower<SoulWelcomingPower>() is { } soulWelcoming)
					await soulWelcoming.PlayFromShell(choiceContext, card);
				else
					await CardCmd.AutoPlay(choiceContext, card, null, skipXCapture: true);
			}
		}
		finally { loading.FiringShells.Remove(shell); }
	}
	private static bool CanResolve(Player player, PlayerCombatState state) =>
		player.PlayerCombatState == state && !player.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding;

	public static void Clear(Player player)
	{
		if (player.PlayerCombatState is { } state)
			States.Remove(state);
	}

	public static void AfterCardChangedPiles(CardModel card)
	{
		if (card is Shell shell && card.Pile?.IsCombatPile == true)
		{
			shell.Capability<PackedShellCapability>()?.RestoreForCombat(card.Owner);
			shell.RefreshSeal();
		}
		if (IsLoaded(card))
		{
			if (card.Capability<LoadingCardCapability>() is not { Sequence: > 0 })
				PrepareLoad(card);
		}
		else if (ModelCapabilities.TryGet(card, out var capabilities))
			capabilities.Get<LoadingCardCapability>()?.Clear();
	}
}
