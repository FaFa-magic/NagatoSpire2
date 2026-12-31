using System.Text.Json;
using STS2RitsuLib;
using STS2RitsuLib.Data;
using STS2RitsuLib.Utils;
using STS2RitsuLib.Utils.Persistence;

namespace NagatoSpire2.NagatoSpire2Code.Currency;

internal static class NagatoDiamondWallet
{
	private const string DataKey = "diamonds";
	private const string FileName = "diamonds.json";
	private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
	private static ModDataStore Store => ModDataStore.For(MainFile.ModId);

	public static void Register() => Store.Register(DataKey, FileName, SaveScope.Profile,
		static () => new NagatoDiamondWalletData());

	public static bool TryRead(int profileId, out NagatoDiamondWalletData data)
	{
		data = null!;
		if (profileId < 0 || ProfileManager.Instance.CurrentProfileId != profileId)
			return false;
		Store.ReloadIfPathChanged();
		data = Store.Get<NagatoDiamondWalletData>(DataKey);
		if (string.IsNullOrEmpty(data.WalletId) && CanInitialize(profileId))
		{
			var created = new NagatoDiamondWalletData { WalletId = Guid.NewGuid().ToString("N") };
			if (!TrySave(profileId, created))
				return false;
			data = Store.Get<NagatoDiamondWalletData>(DataKey);
		}
		return data.IsValid();
	}

	private static bool CanInitialize(int profileId)
	{
		string path = ProfileManager.GetFilePath(FileName, SaveScope.Profile, profileId, MainFile.ModId);
		if (FileOperations.FileExists(path + ".corrupt") || FileOperations.FileExists(path + ".tmp"))
			return false;
		bool exists = FileOperations.FileExists(path);
		if (!exists && Store.HasExistingData(DataKey))
			return false;
		return (!exists || IsEmptyFile(path))
			&& (!FileOperations.FileExists(path + ".backup") || IsEmptyFile(path + ".backup"));
	}

	private static bool IsEmptyFile(string path)
	{
		var result = FileOperations.ReadText(path, DataKey);
		if (!result.Success)
			return false;
		try
		{
			using var document = JsonDocument.Parse(result.Content!);
			var root = document.RootElement;
			return root.GetProperty("SchemaVersion").GetInt32() == 1
				&& root.GetProperty("WalletId").GetString() == ""
				&& root.GetProperty("Balance").GetInt32() == 0
				&& root.GetProperty("Revision").GetInt64() == 0
				&& root.GetProperty("Transactions") is { ValueKind: JsonValueKind.Object } transactions
				&& !transactions.EnumerateObject().Any();
		}
		catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
		{
			return false;
		}
	}

	public static bool TryApply(int profileId, string transactionId, int amount,
		out NagatoDiamondWalletData data)
	{
		if (!TryRead(profileId, out data))
			return false;
		var next = data.Copy();
		if (!next.TryApply(transactionId, amount, out bool changed))
			return false;
		if (changed && !TrySave(profileId, next))
			return false;
		data = next;
		return true;
	}

	private static bool TrySave(int profileId, NagatoDiamondWalletData next)
	{
		if (ProfileManager.Instance.CurrentProfileId != profileId)
			return false;
		var previous = Store.Get<NagatoDiamondWalletData>(DataKey).Copy();
		Store.Modify<NagatoDiamondWalletData>(DataKey, data => Assign(data, next));
		try
		{
			Store.Save(DataKey);
			string path = ProfileManager.GetFilePath(FileName, SaveScope.Profile, profileId, MainFile.ModId);
			var result = FileOperations.ReadText(path, DataKey);
			var saved = result.Success ? JsonSerializer.Deserialize<NagatoDiamondWalletData>(result.Content!, JsonOptions) : null;
			if (saved?.IsValid() == true && saved.WalletId == next.WalletId
				&& saved.Revision == next.Revision && saved.Balance == next.Balance
				&& saved.Transactions.Count == next.Transactions.Count
				&& next.Transactions.All(pair => saved.Transactions.TryGetValue(pair.Key, out int value) && value == pair.Value))
				return true;
		}
		catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
		{
			MainFile.Logger.ErrorNoTrace($"Diamond wallet verification failed: {exception.Message}");
		}
		Store.Modify<NagatoDiamondWalletData>(DataKey, data => Assign(data, previous));
		MainFile.Logger.ErrorNoTrace("Diamond wallet could not be saved. The transaction was not acknowledged.");
		return false;
	}

	private static void Assign(NagatoDiamondWalletData target, NagatoDiamondWalletData source)
	{
		target.SchemaVersion = source.SchemaVersion;
		target.WalletId = source.WalletId;
		target.Balance = source.Balance;
		target.Revision = source.Revision;
		target.Transactions = new(source.Transactions);
	}
}
