namespace NagatoSpire2.NagatoSpire2Code.Currency;

internal sealed class NagatoDiamondReplica
{
	private readonly Dictionary<ulong, string> _sessions = [];
	private readonly Dictionary<ulong, HashSet<string>> _retiredSessions = [];
	public Dictionary<ulong, NagatoDiamondPlayerData> Players { get; } = [];

	public bool Accept(ulong player, string session, NagatoDiamondPlayerData snapshot, int rewardCount)
	{
		if (!Guid.TryParseExact(session, "N", out _) || !snapshot.IsValid(rewardCount)
			|| _retiredSessions.TryGetValue(player, out var retired) && retired.Contains(session))
			return false;
		if (_sessions.TryGetValue(player, out string? previousSession) && previousSession == session
			&& Players.TryGetValue(player, out var previous))
		{
			if (snapshot.WalletId != previous.WalletId || snapshot.Revision < previous.Revision
				|| snapshot.RewardStartIndex != previous.RewardStartIndex
				|| snapshot.Revision == previous.Revision && !snapshot.Matches(previous))
				return false;
		}
		if (Players.TryGetValue(player, out var known) && snapshot.WalletId == known.WalletId
			&& (snapshot.Revision < known.Revision || snapshot.Revision == known.Revision && !snapshot.Matches(known)))
			return false;
		if (previousSession != null && previousSession != session)
		{
			if (!_retiredSessions.TryGetValue(player, out var oldSessions))
				_retiredSessions[player] = oldSessions = [];
			oldSessions.Add(previousSession);
		}
		_sessions[player] = session;
		Players[player] = snapshot.Copy();
		return true;
	}

	public string GetSession(ulong player) => _sessions[player];

	public static bool MergeRewards(List<NagatoDiamondBossReward> current,
		IReadOnlyList<NagatoDiamondBossReward> incoming, IReadOnlySet<ulong> eligiblePlayers)
	{
		if (incoming.Count > 256 || incoming.Any(reward => reward == null
			|| reward.Id is not { Length: 64 } || !reward.Id.All(Uri.IsHexDigit)
			|| reward.Players == null || reward.Players.Count == 0
			|| reward.Players.Distinct().Count() != reward.Players.Count
			|| reward.Players.Any(player => !eligiblePlayers.Contains(player)))
			|| incoming.Select(reward => reward.Id).Distinct().Count() != incoming.Count)
			return false;
		for (int i = 0; i < Math.Min(current.Count, incoming.Count); i++)
			if (!current[i].Matches(incoming[i]))
				return false;
		for (int i = current.Count; i < incoming.Count; i++)
			current.Add(new() { Id = incoming[i].Id, Players = [.. incoming[i].Players] });
		return true;
	}
}
