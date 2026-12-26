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
	}

	private const string Key = "backyard";
	private const string FileName = "backyard.json";
	private static ModDataStore Store => ModDataStore.For(MainFile.ModId);
	private readonly int _profile = ProfileManager.Instance.CurrentProfileId;
	private readonly Dictionary<string, int> _owned = [];
	public int? Balance { get; private set; }

	public static void Register() => Store.Register(Key, FileName, SaveScope.Profile, static () => new LayoutData());

	public NagatoBackyardStore()
	{
		if (NagatoDiamondWallet.TryRead(_profile, out var wallet))
			Refresh(wallet);
	}

	private static string Prefix(BackyardFurniture item) => $"backyard:{item.Id}:";

	private void Refresh(NagatoDiamondWalletData wallet)
	{
		Balance = wallet.Balance;
		foreach (var item in BackyardFurniture.Catalog)
			_owned[item.Id] = item.Initial + wallet.Transactions.Count(pair =>
				pair.Value < 0 && pair.Key.StartsWith(Prefix(item), StringComparison.Ordinal));
	}

	public int Owned(BackyardFurniture item) => _owned.GetValueOrDefault(item.Id, item.Initial);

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
		return (result, layout.Scenery?.Validated() ?? new());
	}

	public bool Save(List<BackyardPlacement> furniture, BackyardScenery scenery)
	{
		if (Balance == null || ProfileManager.Instance.CurrentProfileId != _profile)
			return false;
		var layout = Store.Get<LayoutData>(Key);
		var previous = (layout.Furniture, layout.Scenery);
		Store.Modify<LayoutData>(Key, data =>
		{
			data.Furniture = [.. furniture];
			data.Scenery = scenery;
		});
		Store.Save(Key);
		try
		{
			string path = ProfileManager.GetFilePath(FileName, SaveScope.Profile, _profile, MainFile.ModId);
			var saved = FileOperations.ReadText(path, Key);
			var result = saved.Success ? JsonSerializer.Deserialize<LayoutData>(saved.Content!,
				new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) : null;
			if (result?.Furniture?.SequenceEqual(furniture) == true && result.Scenery == scenery)
				return true;
		}
		catch (JsonException exception)
		{
			MainFile.Logger.ErrorNoTrace($"Backyard verification failed: {exception.Message}");
		}
		Store.Modify<LayoutData>(Key, data => (data.Furniture, data.Scenery) = previous);
		return false;
	}
}
