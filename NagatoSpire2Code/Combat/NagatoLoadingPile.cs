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
using NagatoSpire2.NagatoSpire2Code.Powers;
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
		public bool Resolving;
		public int LastSalvoTurn;
		public int Sequence;
		public CardModel? NextSalvoCard;
		public readonly HashSet<CardModel> Pending = [];
		public readonly Dictionary<CardModel, PlayEntry> Playing = [];
	}

	internal sealed class PlayEntry(CardModel card, PlayerCombatState combat, PlayEntry? previous, bool isSalvo)
	{
		public CardModel Card { get; } = card;
		public PlayerCombatState Combat { get; } = combat;
		public PlayEntry? Previous { get; } = previous;
		public bool IsSalvo { get; } = isSalvo;
		public bool LoadAfterPlay;
	}

	public static void Register() => Definition = ModCardPileRegistry.For(MainFile.ModId).RegisterOwned("LoadingPile",
		new ModCardPileSpec
		{
			Style = ModCardPileUiStyle.Headless,
			IconPath = "res://images/atlases/ui_atlas.sprites/top_bar/top_bar_deck.tres",
			VisibleWhen = context => context.Player is { PlayerCombatState: not null } player &&
				!player.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding && context.Pile is { Cards.Count: > 0 },
			View = new ModCardPileViewSpec { EnableCardInspect = true },
			OnOpen = NNagatoLoadingPile.Open,
			FlightTargetPositionResolver = NNagatoLoadingPile.GetFlightTarget
		});

	private static LoadingState GetState(Player player) => States.GetOrCreateValue(player.PlayerCombatState!);

	public static IReadOnlyList<CardModel> GetCards(Player player) => player.PlayerCombatState == null ? [] :
		PileType.GetPile(player).Cards.Where(card => !card.HasBeenRemovedFromState)
			.OrderBy(card => card.Capability<LoadingCardCapability>()?.Sequence ?? 0).ToArray();

	public static int GetCurrentCost(CardModel card) => card.EnergyCost.CostsX
		? card.EnergyCost.GetAmountToSpend() : card.EnergyCost.GetWithModifiers(CostModifiers.All);

	public static int GetNextCost(Player player)
	{
		var last = GetCards(player).LastOrDefault();
		return last == null ? 0 : (last.Capability<LoadingCardCapability>()?.EnergyValue ?? Math.Max(0, GetCurrentCost(last))) + 1;
	}

	public static bool CanLoadManually(CardModel card)
	{
		if (card.Owner is not { Character: NagatoCharacter, PlayerCombatState: { Phase: PlayerTurnPhase.Play } state } player ||
			!CanResolve(player, state) || !player.IsActiveForHooks || card.Pile != state.Hand)
			return false;

		int cost = GetCurrentCost(card);
		return cost >= 0 && cost == GetNextCost(player);
	}

	public static bool IsLoaded(CardModel card) => card.Owner?.PlayerCombatState != null && card.Pile?.Type == PileType;

	public static bool IsSalvo(CardModel card) => card.Owner?.PlayerCombatState is { } combat &&
		States.TryGetValue(combat, out var loading) && loading.Playing.TryGetValue(card, out var play) && play.IsSalvo;

	internal static PlayEntry? BeginPlay(CardModel card)
	{
		if (card.Owner?.PlayerCombatState is not { } combat)
			return null;
		var loading = GetState(card.Owner);
		bool isSalvo = loading.NextSalvoCard == card;
		if (isSalvo)
			loading.NextSalvoCard = null;
		var entry = new PlayEntry(card, combat, loading.Playing.GetValueOrDefault(card), isSalvo);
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
		if (player.PlayerCombatState is not { } state || !CanResolve(player, state) || card.HasBeenRemovedFromState ||
			manual && !CanLoadManually(card))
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
		loading.Sequence = Math.Max(loading.Sequence, GetCards(player).Select(model =>
			model.Capability<LoadingCardCapability>()?.Sequence ?? 0).DefaultIfEmpty().Max()) + 1;
		var capability = card.GetOrCreateCapability<LoadingCardCapability>();
		capability.Set(loading.Sequence, Math.Max(0, GetCurrentCost(card)));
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
		if (result.success && card.Owner == player && IsLoaded(card) && CanResolve(player, state) &&
			player.Creature.GetPower<SoulWelcomingPower>() is { } soulWelcoming)
			await soulWelcoming.AfterLoad(choiceContext);
	}

	internal static async Task SalvoAfterFlush(PlayerChoiceContext choiceContext, Player player)
	{
		if (player.PlayerCombatState is not { Phase: PlayerTurnPhase.End } state || !CanResolve(player, state))
			return;
		var loading = GetState(player);
		if (loading.Resolving || loading.LastSalvoTurn == state.TurnNumber || loading.Pending.Count > 0)
			return;
		loading.LastSalvoTurn = state.TurnNumber;
		var batch = GetCards(player).Reverse().ToArray();
		if (batch.Length == 0)
			return;
		loading.Resolving = true;
		try
		{
			foreach (var card in batch)
			{
				if (!CanResolve(player, state))
					break;
				if (!IsLoaded(card))
					continue;
				if (card.EnergyCost.CostsX)
					card.EnergyCost.CapturedXValue = card.Capability<LoadingCardCapability>()?.EnergyValue ?? 0;
				loading.NextSalvoCard = card;
				try
				{
					if (card.Affliction is Sealed seal)
						await seal.Play(choiceContext, preserveXValue: true);
					else
						await CardCmd.AutoPlay(choiceContext, card, null, skipXCapture: true);
				}
				finally { loading.NextSalvoCard = null; }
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
		finally { loading.Resolving = false; }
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
		if (!IsLoaded(card) && ModelCapabilities.TryGet(card, out var capabilities))
			capabilities.Get<LoadingCardCapability>()?.Clear();
	}
}
