namespace NagatoSpire2.NagatoSpire2Code.Currency;

public sealed class NagatoDiamondRunData
{
	public string RunId { get; set; } = "";
	public List<NagatoDiamondBossReward> Rewards { get; set; } = [];
}

public sealed class NagatoDiamondBossReward
{
	public string Id { get; set; } = "";
	public List<ulong> Players { get; set; } = [];

	public bool Matches(NagatoDiamondBossReward other) => Id == other.Id
		&& Players.SequenceEqual(other.Players);
}

public sealed class NagatoDiamondPlayerData
{
	public string WalletId { get; set; } = "";
	public long Revision { get; set; }
	public int Balance { get; set; }
	public int RewardStartIndex { get; set; }

	public bool IsValid(int rewardCount) => Guid.TryParseExact(WalletId, "N", out _)
		&& Revision >= 0 && Balance >= 0 && RewardStartIndex >= 0 && RewardStartIndex <= rewardCount;

	public bool Matches(NagatoDiamondPlayerData other) => WalletId == other.WalletId
		&& Revision == other.Revision && Balance == other.Balance && RewardStartIndex == other.RewardStartIndex;

	public NagatoDiamondPlayerData Copy() => new()
	{
		WalletId = WalletId,
		Revision = Revision,
		Balance = Balance,
		RewardStartIndex = RewardStartIndex
	};
}
