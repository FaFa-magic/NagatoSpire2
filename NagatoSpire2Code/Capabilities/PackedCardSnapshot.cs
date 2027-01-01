using System.Text.Json;
using System.Text.Json.Nodes;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Capabilities;

internal static class PackedCardSnapshot
{
	private static readonly AccessTools.FieldRef<CardEnergyCost, int> BaseCost =
		AccessTools.FieldRefAccess<CardEnergyCost, int>("_base");
	private static readonly AccessTools.FieldRef<CardEnergyCost, List<LocalCostModifier>> EnergyModifiers =
		AccessTools.FieldRefAccess<CardEnergyCost, List<LocalCostModifier>>("_localModifiers");
	private static readonly AccessTools.FieldRef<CardModel, List<TemporaryCardCost>> StarModifiers =
		AccessTools.FieldRefAccess<CardModel, List<TemporaryCardCost>>("_temporaryStarCosts");

	private static readonly Action<CardModel, AfflictionModel?> SetAffliction =
		AccessTools.PropertySetter(typeof(CardModel), nameof(CardModel.Affliction)).CreateDelegate<Action<CardModel, AfflictionModel?>>();

	internal static JsonObject Capture(CardModel card, int loadedEnergy)
	{
		var snapshot = new JsonObject
		{
			["card"] = JsonSerializer.SerializeToNode(card.ToSerializable(), JsonSerializationUtility.Options),
			["energy"] = loadedEnergy,
			["baseCost"] = BaseCost(card.EnergyCost),
			["keywords"] = new JsonArray(card.GetKeywordsWithSources(KeywordSources.Local)
				.Select(keyword => ModKeywordRegistry.TryGetId(keyword, out var id) ? id : keyword.ToString())
				.Order(StringComparer.Ordinal).Select(id => (JsonNode?)JsonValue.Create(id)).ToArray())
		};
		if (card.DeckVersion is { Pile.Type: PileType.Deck } deckCard)
			snapshot["deck"] = new JsonArray(deckCard.Owner.NetId, NetDeckCard.FromModel(deckCard).DeckIndex, deckCard.Id.ToString());
		if (card.Affliction is { } affliction)
		{
			snapshot["affliction"] = affliction.Id.ToString();
			snapshot["stacks"] = affliction.Amount;
		}
		if (card.DynamicVars.Count > 0)
			snapshot["vars"] = new JsonObject(card.DynamicVars.OrderBy(pair => pair.Key, StringComparer.Ordinal)
				.Select(pair => KeyValuePair.Create(pair.Key, (JsonNode?)JsonValue.Create(pair.Value.BaseValue))));
		if (EnergyModifiers(card.EnergyCost) is { Count: > 0 } energy)
			snapshot["costs"] = new JsonArray(energy.Select(modifier => (JsonNode)new JsonArray(
				modifier.Amount, (int)modifier.Type, (int)modifier.Expiration, modifier.IsReduceOnly)).ToArray());
		if (StarModifiers(card) is { Count: > 0 } stars)
			snapshot["stars"] = new JsonArray(stars.Select(cost => (JsonNode)new JsonArray(
				cost.Cost, cost.ClearsWhenTurnEnds, cost.ClearsWhenCardIsPlayed)).ToArray());
		if (card.BaseReplayCount != 0)
			snapshot["replay"] = card.BaseReplayCount;
#if !STS2_111
		if (card.ExtraReplayThisTurn != 0)
			snapshot["turnReplay"] = card.ExtraReplayThisTurn;
#endif
		if (card.ExhaustOnNextPlay)
			snapshot["exhaustOnNextPlay"] = true;
		if (card.ShouldRetainThisTurn && !card.Keywords.Contains(CardKeyword.Retain))
			snapshot["turnRetain"] = true;
		if (card.IsSlyThisTurn && !card.Keywords.Contains(CardKeyword.Sly))
			snapshot["turnSly"] = true;
		return snapshot;
	}

	internal static CardModel Restore(JsonObject snapshot, Player? player)
	{
		var save = snapshot["card"]!.Deserialize<SerializableCard>(JsonSerializationUtility.Options)!;
		var card = CardModel.FromSerializable(save);
		if (player != null && snapshot["deck"] is JsonArray deck &&
			player.RunState.GetPlayer((ulong)deck[0]!) is { } owner &&
			owner.Deck.Cards.ElementAtOrDefault((int)(uint)deck[1]!) is { } original &&
			original.Id.ToString() == (string?)deck[2])
			card.DeckVersion = original;
		var afflictionId = snapshot["affliction"]?.GetValue<string>();
		int stacks = (int?)snapshot["stacks"] ?? 0;
		RestoreAffliction(card, afflictionId == null ? null : ModelId.Deserialize(afflictionId), stacks);
		var keywords = new HashSet<CardKeyword>();
		foreach (var id in snapshot["keywords"]!.AsArray())
			if (ModKeywordRegistry.TryResolveCardKeyword((string)id!, out var keyword))
				keywords.Add(keyword);
		var local = card.GetKeywordsWithSources(KeywordSources.Local);
		foreach (var keyword in local.Except(keywords).ToArray())
			card.RemoveKeyword(keyword);
		foreach (var keyword in keywords.Except(local).ToArray())
			card.AddKeyword(keyword);
		if (snapshot["vars"] is JsonObject vars)
			foreach (var (name, value) in vars)
				if (card.DynamicVars.TryGetValue(name, out var variable))
					variable.BaseValue = (decimal)value!;
		card.EnergyCost.SetCustomBaseCost((int)snapshot["baseCost"]!);
		var modifiers = EnergyModifiers(card.EnergyCost);
		modifiers.Clear();
		if (snapshot["costs"] is JsonArray costs)
			foreach (var cost in costs.OfType<JsonArray>())
				modifiers.Add(new LocalCostModifier((int)cost[0]!, (LocalCostType)(int)cost[1]!,
					(LocalCostModifierExpiration)(int)cost[2]!, (bool)cost[3]!));
		StarModifiers(card).Clear();
		if (snapshot["stars"] is JsonArray stars)
			foreach (var cost in stars.OfType<JsonArray>())
			{
				int amount = (int)cost[0]!;
				if ((bool)cost[1]!) card.SetStarCostThisTurn(amount);
				else if ((bool)cost[2]!) card.SetStarCostUntilPlayed(amount);
				else card.SetStarCostThisCombat(amount);
			}
		card.BaseReplayCount = (int?)snapshot["replay"] ?? 0;
#if !STS2_111
		card.ExtraReplayThisTurn = (int?)snapshot["turnReplay"] ?? 0;
#endif
		card.ExhaustOnNextPlay = (bool?)snapshot["exhaustOnNextPlay"] ?? false;
		if ((bool?)snapshot["turnRetain"] == true) card.GiveSingleTurnRetain();
		if ((bool?)snapshot["turnSly"] == true) card.GiveSingleTurnSly();
		return card;
	}

	internal static void RestoreAffliction(CardModel card, ModelId? id, int amount)
	{
		if (card.Affliction?.Id == id && (card.Affliction?.Amount ?? 0) == amount)
			return;
		if (card.Affliction is { } previous)
		{
			previous.ClearInternal();
			SetAffliction(card, null);
		}
		if (id != null)
		{
			var affliction = ModelDb.GetById<AfflictionModel>(id).ToMutable();
			affliction.Amount = amount;
			card.AfflictInternal(affliction, amount);
		}
	}
}
