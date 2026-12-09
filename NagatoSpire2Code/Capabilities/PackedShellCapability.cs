using System.Text.Json.Nodes;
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
	private bool _writingHeader;

	public IReadOnlyList<Entry> Entries
	{
		get
		{
			if (_savedEntries != null && _entries.Count == 0)
				_entries = RestoreEntries(_savedEntries, null);
			return _entries;
		}
	}

	internal void RestoreForCombat(Player player)
	{
		if (_savedEntries == null)
			return;
		_entries = RestoreEntries(_savedEntries, player);
		_savedEntries = null;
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
		if (_writingHeader)
			return null;
		if (_savedEntries != null)
			return _savedEntries.DeepClone();
		if (_entries.Count == 0)
			return null;
		var result = new JsonArray();
		var pending = new Stack<(Entry Entry, int Parent)>(_entries.AsEnumerable().Reverse().Select(entry => (entry, -1)));
		while (pending.TryPop(out var current))
		{
			var nested = current.Entry.Card is Shell shell ? shell.Capability<PackedShellCapability>() : null;
			int parent = result.Count;
			if (nested != null)
				nested._writingHeader = true;
			try
			{
				var row = PackedCardSnapshot.Capture(current.Entry.Card, current.Entry.EnergyValue);
				if (current.Parent >= 0)
					row["parent"] = current.Parent;
				result.Add(row);
			}
			finally
			{
				if (nested != null)
					nested._writingHeader = false;
			}
			if (nested?._savedEntries is { } saved)
			{
				int offset = result.Count;
				foreach (var child in saved.OfType<JsonObject>())
				{
					var row = (JsonObject)child.DeepClone();
					row["parent"] = child["parent"] is JsonValue index ? offset + index.GetValue<int>() : parent;
					result.Add(row);
				}
			}
			else if (nested != null)
			{
				for (int i = nested._entries.Count - 1; i >= 0; i--)
					pending.Push((nested._entries[i], parent));
			}
		}
		return result;
	}

	protected override void LoadAdditionalState(JsonNode? state, int schemaVersion)
	{
		_entries = [];
		_savedEntries = state is JsonArray entries ? (JsonArray)entries.DeepClone() : null;
		if (_savedEntries != null && _savedEntries.OfType<JsonObject>().Any(row => !row.ContainsKey("card")))
		{
			_entries = RestoreEntries(_savedEntries, null);
			_savedEntries = null;
		}
	}

	public override IModelCapability CloneFor(AbstractModel clonedOwner)
	{
		var clone = (PackedShellCapability)base.CloneFor(clonedOwner);
		clone._entries = [];
		clone._savedEntries = (JsonArray?)_savedEntries?.DeepClone();
		if (clone._savedEntries != null)
		{
			foreach (var row in clone._savedEntries.OfType<JsonObject>())
				row.Remove("deck");
			return clone;
		}

		foreach (var entry in _entries)
		{
			var card = (CardModel)entry.Card.ClonePreservingMutability();
			card.Owner = null!;
			card.HasBeenRemovedFromState = true;
			clone._entries.Add(new Entry(card, entry.EnergyValue));
		}
		return clone;
	}

	private static List<Entry> RestoreEntries(JsonArray savedEntries, Player? player)
	{
		var restored = new List<Entry>(savedEntries.Count);
		var rows = new List<CardModel>(savedEntries.Count);
		foreach (var obj in savedEntries.OfType<JsonObject>())
		{
			var card = obj.ContainsKey("card") ? PackedCardSnapshot.Restore(obj, player) : RestoreLegacyCard(obj);
			card.HasBeenRemovedFromState = true;
			var entry = new Entry(card, obj["energy"]?.GetValue<int>() ?? 0);
			if (obj["parent"] is JsonValue index)
			{
				var parent = (Shell)rows[index.GetValue<int>()];
				parent.GetOrCreateCapability<PackedShellCapability>()._entries.Add(entry);
			}
			else
				restored.Add(entry);
			rows.Add(card);
		}
		return restored;
	}

	private static CardModel RestoreLegacyCard(JsonObject obj)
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

			PackedCardSnapshot.RestoreAffliction(card, cardState.affliction, cardState.afflictionCount);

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
		return card;
	}
}
