namespace NagatoSpire2.NagatoSpire2Code.Currency;

public sealed class NagatoDiamondWalletData
{
	public int SchemaVersion { get; set; } = 1;
	public string WalletId { get; set; } = "";
	public long Revision { get; set; }
	public int Balance { get; set; }
	public Dictionary<string, int> Transactions { get; set; } = [];

	public bool IsValid() => SchemaVersion == 1 && Guid.TryParseExact(WalletId, "N", out _)
		&& Transactions != null && Revision == Transactions.Count && Balance >= 0
		&& Transactions.All(entry => IsTransactionId(entry.Key) && entry.Value != 0)
		&& Transactions.Values.Sum(static amount => (long)amount) == Balance;

	public NagatoDiamondWalletData Copy() => new()
	{
		SchemaVersion = SchemaVersion,
		WalletId = WalletId,
		Revision = Revision,
		Balance = Balance,
		Transactions = new(Transactions)
	};

	public bool TryApply(string transactionId, int amount, out bool changed)
	{
		changed = false;
		if (!IsValid() || !IsTransactionId(transactionId) || amount == 0)
			return false;
		if (Transactions.TryGetValue(transactionId, out int previous))
			return previous == amount;
		long next = (long)Balance + amount;
		if (next < 0 || next > int.MaxValue || Revision == long.MaxValue)
			return false;
		Transactions.Add(transactionId, amount);
		Balance = (int)next;
		Revision++;
		changed = true;
		return true;
	}

	private static bool IsTransactionId(string id) => id is { Length: > 0 and <= 160 }
		&& !id.Any(char.IsControl);
}
