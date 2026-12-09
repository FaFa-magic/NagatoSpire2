namespace NagatoSpire2.NagatoSpire2Code.Combat;

internal sealed class NagatoFleetBallot(IReadOnlyList<ulong> players, int optionCount)
{
	private readonly Dictionary<ulong, int> _votes = [];
	private readonly Dictionary<ulong, uint> _revisions = [];
	private readonly HashSet<ulong> _awaiting = players.ToHashSet();
	private readonly TaskCompletionSource<int[]> _completed = new();
	public IReadOnlyDictionary<ulong, int> Votes => _votes;
	public Task<int[]> Completed => _completed.Task;
	public bool IsLocked { get; private set; }
	public event Action? Changed;

	public bool Accept(ulong player, int option, uint revision)
	{
		if (IsLocked || !players.Contains(player) || option < 0 || option >= optionCount || revision == 0 ||
			_revisions.TryGetValue(player, out uint previous) && revision <= previous)
			return false;
		_revisions[player] = revision;
		_votes[player] = option;
		_awaiting.Remove(player);
		Changed?.Invoke();
		FinishIfReady();
		return true;
	}

	public void SkipDisconnected(ulong player)
	{
		if (_awaiting.Remove(player))
			FinishIfReady();
	}

	private void FinishIfReady()
	{
		if (_awaiting.Count == 0 && !IsLocked)
			_completed.TrySetResult(players.Select(id => _votes.GetValueOrDefault(id, -1)).ToArray());
	}

	public void Lock()
	{
		IsLocked = true;
		_completed.TrySetCanceled();
	}
}
