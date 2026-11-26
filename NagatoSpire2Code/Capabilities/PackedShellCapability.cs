using System.Text.Json.Nodes;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using STS2RitsuLib;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models.Capabilities;
using STS2RitsuLib.Models.Identity;

namespace NagatoSpire2.NagatoSpire2Code.Capabilities;

[RegisterModelCapability]
[RegisterDefaultModelCapability(typeof(Shell))]
public sealed class PackedShellCapability : CardCapability
{
	public sealed record Entry(CardModel Card, int EnergyValue, ModModelIdentityToken Identity);

	private List<Entry> _entries = [];
	private JsonArray? _savedEntries;

	public IReadOnlyList<Entry> Entries
	{
		get
		{
			if (_savedEntries == null)
				return _entries;
			var restored = new List<Entry>();
			foreach (var node in _savedEntries)
			{
				var token = new ModModelIdentityToken(new ModModelIdentity(node!["identity"]!.GetValue<uint>()),
					ModelId.Deserialize(node["model"]!.GetValue<string>()));
				if (!RitsuLibFramework.TryResolveModelIdentity(token, out var model) || model is not CardModel card)
					throw new InvalidOperationException($"Cannot resolve packed card {token.ModelId} ({token.Identity.Value}).");
				restored.Add(new Entry(card, node["energy"]!.GetValue<int>(), token));
			}
			_entries = restored;
			_savedEntries = null;
			return _entries;
		}
	}

	internal void Bind(IEnumerable<(CardModel Card, int Energy)> cards)
	{
		AssertMutable();
		_entries = cards.Select(entry =>
		{
			var identity = RitsuLibFramework.EnsureModelIdentity(entry.Card);
			return new Entry(entry.Card, entry.Energy, new ModModelIdentityToken(identity, entry.Card.Id));
		}).ToList();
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
			result.Add(new JsonObject
			{
				["identity"] = entry.Identity.Identity.Value,
				["model"] = entry.Identity.ModelId.ToString(),
				["energy"] = entry.EnergyValue,
				["cardState"] = Convert.ToBase64String(writer.Buffer, 0, writer.BytePosition)
			});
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
			var identity = RitsuLibFramework.EnsureModelIdentity(card);
			clone._entries.Add(new Entry(card, entry.EnergyValue, new ModModelIdentityToken(identity, card.Id)));
		}
		return clone;
	}
}
