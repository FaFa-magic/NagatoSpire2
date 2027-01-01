using System.Text.Json;
using NagatoSpire2.NagatoSpire2Code.Currency;
using STS2RitsuLib;
using STS2RitsuLib.Data;
using STS2RitsuLib.Utils;
using STS2RitsuLib.Utils.Persistence;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

internal sealed class NagatoBackyardStore
{
	private sealed class LayoutData
	{
		public List<BackyardPlacement> Furniture { get; set; } = [];
		public BackyardScenery Scenery { get; set; } = new();
		public string? LegacyHearth { get; set; }
	}

	private const string Key = "backyard";
	private const string FileName = "backyard.json";
	private static ModDataStore Store => ModDataStore.For(MainFile.ModId);
	private readonly int _profile = ProfileManager.Instance.CurrentProfileId;
	private readonly Dictionary<string, int> _owned = [];
	private readonly HashSet<string> _purchasedHearths = [];
	private readonly string _legacyHearth = "embers";
	public int? Balance { get; private set; }

	public static void Register() => Store.Register(Key, FileName, SaveScope.Profile, static () => new LayoutData());

	public NagatoBackyardStore()
	{
		if (!NagatoDiamondWallet.TryRead(_profile, out var wallet))
			return;
		Refresh(wallet);
		// A missing field marks an old save. Preserve only its equipped, formerly free
		// hearth. Saving "embers" also marks profiles with no legacy unlock as migrated.
		var layout = Store.Get<LayoutData>(Key);
		string? legacy = layout.LegacyHearth ?? layout.Scenery?.Hearth;
		if (legacy is "bonfire" or "kettle" or "hotpot")
			_legacyHearth = legacy;
	}

	private static string Prefix(BackyardFurniture item) => $"backyard:{item.Id}:";
	private static string HearthTransaction(string id) => $"backyard:hearth:{id}";

	private void Refresh(NagatoDiamondWalletData wallet)
	{
		Balance = wallet.Balance;
		foreach (var item in BackyardFurniture.Catalog)
			_owned[item.Id] = item.Initial + wallet.Transactions.Count(pair =>
				pair.Value < 0 && pair.Key.StartsWith(Prefix(item), StringComparison.Ordinal));
		_purchasedHearths.Clear();
		foreach (var hearth in BackyardHearth.Catalog)
			if (wallet.Transactions.GetValueOrDefault(HearthTransaction(hearth.Id)) < 0)
				_purchasedHearths.Add(hearth.Id);
	}

	public int Owned(BackyardFurniture item) => _owned.GetValueOrDefault(item.Id, item.Initial);

	public bool OwnsHearth(string id) => id == "embers" ||
		(ProfileManager.Instance.CurrentProfileId == _profile && (id == _legacyHearth || _purchasedHearths.Contains(id)));

	public bool BuyHearth(BackyardHearth hearth)
	{
		if (ProfileManager.Instance.CurrentProfileId != _profile || !BackyardHearth.Catalog.Contains(hearth) ||
			hearth.Price <= 0 || OwnsHearth(hearth.Id) || Balance is not int balance || balance < hearth.Price ||
			!NagatoDiamondWallet.TryApply(_profile, HearthTransaction(hearth.Id), -hearth.Price, out var wallet))
			return false;
		Refresh(wallet);
		return true;
	}

	public bool Buy(BackyardFurniture item)
	{
		if (ProfileManager.Instance.CurrentProfileId != _profile || Balance is not int balance || balance < item.Price ||
			!NagatoDiamondWallet.TryApply(_profile, Prefix(item) + Guid.NewGuid().ToString("N"), -item.Price, out var wallet))
			return false;
		Refresh(wallet);
		return true;
	}

	public (List<BackyardPlacement> Furniture, BackyardScenery Scenery) Load()
	{
		if (Balance == null || ProfileManager.Instance.CurrentProfileId != _profile)
			return ([], new());
		var layout = Store.Get<LayoutData>(Key);
		List<BackyardPlacement> result = [];
		foreach (var placement in layout.Furniture ?? [])
		{
			if (placement == null || !BackyardFurniture.Catalog.Any(item => item.Id == placement.Id) ||
				result.Count(p => p.Id == placement.Id) >= Owned(placement.Item) ||
				!NagatoBackyardLayout.Fits(placement, result))
				continue;
			result.Add(placement);
		}
		if (NagatoBackyardLayout.RestPositions(NagatoBackyardLayout.Walkable(result)).Count != 4)
			result.Clear();
		var scenery = layout.Scenery?.Validated() ?? new BackyardScenery();
		if (!OwnsHearth(scenery.Hearth))
			scenery = scenery with { Hearth = "embers" };
		return (result, scenery);
	}

	public bool Save(List<BackyardPlacement> furniture, BackyardScenery scenery)
	{
		if (Balance == null || ProfileManager.Instance.CurrentProfileId != _profile ||
			scenery != scenery.Validated() || !OwnsHearth(scenery.Hearth))
			return false;
		var layout = Store.Get<LayoutData>(Key);
		var previous = (layout.Furniture, layout.Scenery, layout.LegacyHearth);
		Store.Modify<LayoutData>(Key, data =>
		{
			data.Furniture = [.. furniture];
			data.Scenery = scenery;
			data.LegacyHearth = _legacyHearth;
		});
		try
		{
			Store.Save(Key);
			string path = ProfileManager.GetFilePath(FileName, SaveScope.Profile, _profile, MainFile.ModId);
			var saved = FileOperations.ReadText(path, Key);
			var result = saved.Success ? JsonSerializer.Deserialize<LayoutData>(saved.Content!,
				new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) : null;
			if (result?.Furniture?.SequenceEqual(furniture) == true && result.Scenery == scenery &&
				result.LegacyHearth == _legacyHearth)
				return true;
		}
		catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
		{
			MainFile.Logger.ErrorNoTrace($"Backyard verification failed: {exception.Message}");
		}
		Store.Modify<LayoutData>(Key, data => (data.Furniture, data.Scenery, data.LegacyHearth) = previous);
		return false;
	}
}
