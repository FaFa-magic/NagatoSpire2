using System.Text.Json.Nodes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models.Capabilities;

namespace NagatoSpire2.NagatoSpire2Code.Capabilities;

[RegisterModelCapability]
[RegisterDefaultModelCapability(typeof(Shell))]
public sealed class PackedShellCapability : CardCapability
{
	public sealed record Entry(CardModel Card, int EnergyValue);

	private List<Entry> _entries = [];
	private JsonArray? _savedEntries;

	public IReadOnlyList<Entry> Entries
	{
		get
		{
			if (_savedEntries == null)
				return _entries;
			_entries = RestoreEntries(_savedEntries);
			_savedEntries = null;
			return _entries;
		}
	}

	internal void Bind(IEnumerable<(CardModel Card, int Energy)> cards)
	{
		AssertMutable();
		_entries = cards.Select(entry => new Entry(entry.Card, entry.Energy)).ToList();
		_savedEntries = null;
		MarkDirty();
	}

	protected override JsonNode? SaveAdditionalState()
	{
		if (_savedEntries != null)
			return _savedEntries.DeepClone();
		if (_entries.Count == 0)
			return null;
		var result = new JsonArray();
		foreach (var entry in _entries)
		{
			var writer = new PacketWriter { WarnOnGrow = false };
			NetFullCombatState.CardState.From(entry.Card).Serialize(writer);
			writer.ZeroByteRemainder();
			var item = new JsonObject
			{
				["model"] = entry.Card.Id.ToString(),
				["energy"] = entry.EnergyValue,
				["cardState"] = Convert.ToBase64String(writer.Buffer, 0, writer.BytePosition)
			};
			if (entry.Card.ExhaustOnNextPlay)
				item["exhaustOnNextPlay"] = true;
			result.Add(item);
		}
		return result;
	}

	protected override void LoadAdditionalState(JsonNode? state, int schemaVersion)
	{
		_entries = [];
		_savedEntries = state is JsonArray entries ? (JsonArray)entries.DeepClone() : null;
	}

	public override IModelCapability CloneFor(AbstractModel clonedOwner)
	{
		var clone = (PackedShellCapability)base.CloneFor(clonedOwner);
		clone._entries = [];
		clone._savedEntries = null;
		if (clonedOwner is not CardModel owner)
			return clone;
		foreach (var entry in Entries)
		{
			var card = entry.Card.CreateCloneForPlayer(owner.Owner);
			card.ExhaustOnNextPlay = entry.Card.ExhaustOnNextPlay;
			card.HasBeenRemovedFromState = true;
			clone._entries.Add(new Entry(card, entry.EnergyValue));
		}
		return clone;
	}

	private List<Entry> RestoreEntries(JsonArray savedEntries)
	{
		var restored = new List<Entry>();
		var ownerCard = Owner as CardModel;
		var ownerPlayer = ownerCard?.Owner;
		var combatState = ownerCard?.CombatState as CombatState;
		foreach (var node in savedEntries)
		{
			if (node is not JsonObject obj)
				continue;
			var card = RestoreCard(obj, ownerPlayer, combatState);
			int energy = obj["energy"]?.GetValue<int>() ?? 0;
			restored.Add(new Entry(card, energy));
		}
		return restored;
	}

	private static CardModel RestoreCard(JsonObject obj, Player? ownerPlayer, CombatState? combatState)
	{
		CardModel card;
		if (obj["cardState"]?.GetValue<string>() is { Length: > 0 } encoded)
		{
			var reader = new PacketReader();
			reader.Reset(Convert.FromBase64String(encoded));
			var cardState = new NetFullCombatState.CardState();
			cardState.Deserialize(reader);
			if (cardState.card == null)
				throw new InvalidOperationException("PackedShellCapability cardState is missing SerializableCard.");
			card = CardModel.FromSerializable(cardState.card);

			if (cardState.affliction != null)
			{
				if (card.Affliction?.Id != cardState.affliction || card.Affliction.Amount != cardState.afflictionCount)
				{
					card.ClearAfflictionInternal();
					var affliction = ModelDb.GetById<AfflictionModel>(cardState.affliction).ToMutable();
					affliction.Amount = cardState.afflictionCount;
					card.AfflictInternal(affliction, cardState.afflictionCount);
					affliction.AfterApplied();
				}
			}
			else if (card.Affliction != null)
			{
				card.ClearAfflictionInternal();
			}

			var targetKeywords = cardState.keywords != null
				? new HashSet<CardKeyword>(cardState.keywords)
				: new HashSet<CardKeyword>();
			foreach (var existing in card.Keywords.ToArray())
			{
				if (!targetKeywords.Contains(existing))
					card.RemoveKeyword(existing);
			}
			foreach (var keyword in targetKeywords)
			{
				if (!card.Keywords.Contains(keyword))
					card.AddKeyword(keyword);
			}

			if (cardState.energyCost is { } cost)
				card.EnergyCost.SetThisCombat(cost, false);
		}
		else if (obj["model"]?.GetValue<string>() is { Length: > 0 } modelId)
		{
			card = ModelDb.GetById<CardModel>(ModelId.Deserialize(modelId)).ToMutable();
		}
		else
		{
			throw new InvalidOperationException("PackedShellCapability entry is missing both cardState and model.");
		}

		card.ExhaustOnNextPlay = obj["exhaustOnNextPlay"]?.GetValue<bool>() ?? false;
		if (combatState != null && ownerPlayer != null)
			combatState.AddCard(card, ownerPlayer);
		else if (ownerPlayer != null)
			card.Owner = ownerPlayer;
		card.HasBeenRemovedFromState = true;
		return card;
	}
}
