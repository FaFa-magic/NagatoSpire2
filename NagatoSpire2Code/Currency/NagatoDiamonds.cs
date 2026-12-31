using System.Security.Cryptography;
using System.Text;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Networking;
using STS2RitsuLib;
using STS2RitsuLib.RunData;
using STS2RitsuLib.Utils.Persistence;

namespace NagatoSpire2.NagatoSpire2Code.Currency;

internal enum NagatoDiamondSpendStatus
{
	Unavailable,
	Affordable,
	Paid
}

public static class NagatoDiamonds
{
	private sealed class Session(RunState run, INetGameService netService, int profileId)
	{
		public readonly RunState Run = run;
		public readonly INetGameService NetService = netService;
		public readonly int ProfileId = profileId;
		public readonly string Id = Guid.NewGuid().ToString("N");
		public readonly NagatoDiamondReplica Replica = new();
		public readonly Dictionary<ulong, (string Session, string Challenge)> OwnerChallenges = [];
		public readonly int InitialRewardCount = RunData.Get(run).Rewards.Count;
		public NagatoDiamondPlayerData? LocalSnapshot;
		public string? HostSession;
		public string OwnerChallenge = "";
		public int RewardStartIndex;
		public bool WalletReady;
		public bool NeedsSync = true;
		public double RetryAfter;
	}

	private static readonly AccessTools.FieldRef<RunManager, long> StartTime =
		AccessTools.FieldRefAccess<RunManager, long>("_startTime");
	private static RunSavedData<NagatoDiamondRunData> RunData = null!;
	private static PlayerRunSavedData<NagatoDiamondPlayerData> PlayerData = null!;
	private static Session? _session;

	public static void Register()
	{
		NagatoDiamondWallet.Register();
		var store = RitsuLibFramework.GetRunSavedDataStore(MainFile.ModId);
		RunData = store.Register("diamond-run", static () => new NagatoDiamondRunData());
		PlayerData = store.RegisterPerPlayer("diamond-wallet", static () => new NagatoDiamondPlayerData(),
			new RunSavedDataOptions { SyncLobbyOnChange = true });
		NagatoDiamondSync.Register();
		RitsuLibFramework.SubscribeLifecycle<RunSavedDataLobbyStagingEvent>(StageLobby, false);
		RitsuLibFramework.SubscribeLifecycle<RunSavedDataPreparingEvent>(evt =>
		{
			if (!evt.IsMultiplayer && string.IsNullOrEmpty(RunData.Get(evt.RunState).RunId))
				RunData.Modify(evt.RunState, data => data.RunId = Guid.NewGuid().ToString("N"));
		}, false);
		RitsuLibFramework.SubscribeLifecycle<RunStartedEvent>(evt => Begin(evt.RunState, false), false);
		RitsuLibFramework.SubscribeLifecycle<RunLoadedEvent>(evt => Begin(evt.RunState, true), false);
		RitsuLibFramework.SubscribeLifecycle<CombatVictoryEvent>(OnVictory, false);
		RitsuLibFramework.SubscribeLifecycle<RoomEnteredEvent>(_ => RequestSync(), false);
		RitsuLibFramework.SubscribeLifecycle<RunEndedEvent>(_ => RequestSync(), false);
	}

	internal static int? GetProfileBalance() =>
		NagatoDiamondWallet.TryRead(ProfileManager.Instance.CurrentProfileId, out var wallet) ? wallet.Balance : null;

	public static int? GetBalance(Player player)
	{
		if (player.Character is not NagatoCharacter || _session is not { } session
			|| !IsCurrent(session) || !ReferenceEquals(player.RunState, session.Run))
			return null;
		if (player.NetId == session.NetService.NetId)
			return session.WalletReady ? session.LocalSnapshot?.Balance : null;
		return session.Replica.Players.TryGetValue(player.NetId, out var snapshot) ? snapshot.Balance : null;
	}

	internal static NagatoDiamondSpendStatus GetLocalSpendStatus(Player player, int amount, string transactionId)
	{
		if (_session is not { } session || !TryGetSpend(session, player, amount, transactionId, out var key, out var wallet))
			return NagatoDiamondSpendStatus.Unavailable;
		if (wallet.Transactions.TryGetValue(key, out int paid))
			return paid == -amount ? NagatoDiamondSpendStatus.Paid : NagatoDiamondSpendStatus.Unavailable;
		return wallet.Balance >= amount ? NagatoDiamondSpendStatus.Affordable : NagatoDiamondSpendStatus.Unavailable;
	}

	private static bool TryGetSpend(Session session, Player player, int amount, string transactionId,
		out string key, out NagatoDiamondWalletData wallet)
	{
		key = "";
		wallet = null!;
		if (amount <= 0 || transactionId is not { Length: > 0 and <= 96 } || !session.WalletReady || !IsCurrent(session)
			|| player.Character is not NagatoCharacter || player.NetId != session.NetService.NetId
			|| !ReferenceEquals(player.RunState, session.Run) || !NagatoDiamondWallet.TryRead(session.ProfileId, out wallet)
			|| session.LocalSnapshot?.WalletId != wallet.WalletId)
			return false;
		key = "spend:" + Hash($"{RunData.Get(session.Run).RunId}:{transactionId}");
		return true;
	}

	public static bool TrySpendLocal(Player player, int amount, string transactionId)
	{
		if (_session is not { } session || !TryGetSpend(session, player, amount, transactionId, out var key, out _)
			|| !NagatoDiamondWallet.TryApply(session.ProfileId, key, -amount, out _))
			return false;
		RequestSync();
		PublishLocal(session);
		return true;
	}

	internal static void Update(double delta)
	{
		if (_session is not { } session || !IsCurrent(session))
			return;
		session.RetryAfter -= delta;
		if (session.RetryAfter > 0)
			return;
		session.RetryAfter = session.NeedsSync ? 1 : 5;
		if (!session.WalletReady)
			InitializeWallet(session);
		ProcessRewards(session);
		PublishLocal(session);
	}

	internal static void ReceiveOwner(INetGameService netService, ulong sender,
		NagatoDiamondOwnerMessage message)
	{
		if (_session is not { } session || !IsCurrent(session) || !ReferenceEquals(netService, session.NetService)
			|| netService.Type != NetGameType.Host || RunData.Get(session.Run).RunId != message.RunId
			|| !Guid.TryParseExact(message.Session, "N", out _)
			|| !session.Run.Players.Any(player => player.NetId == sender))
			return;
		if (!session.OwnerChallenges.TryGetValue(sender, out var expected) || expected.Session != message.Session)
		{
			expected = (message.Session, Guid.NewGuid().ToString("N"));
			session.OwnerChallenges[sender] = expected;
		}
		if (message.Challenge != expected.Challenge)
		{
			BroadcastState(session, sender, message.Session);
			return;
		}
		if (message.Snapshot != null)
		{
			if (!IsNagato(session.Run, sender)
				|| !session.Replica.Accept(sender, message.Session, message.Snapshot, RunData.Get(session.Run).Rewards.Count))
				return;
			PlayerData.Set(session.Run, sender, message.Snapshot.Copy());
		}
		BroadcastState(session, sender, message.Session);
	}

	internal static void ReceiveState(INetGameService netService, ulong sender,
		NagatoDiamondStateMessage message)
	{
		if (_session is not { } session || !IsCurrent(session) || !ReferenceEquals(netService, session.NetService)
			|| !NagatoDiamondSync.IsHost(netService, sender) || message.RunId != RunData.Get(session.Run).RunId
			|| !Guid.TryParseExact(message.Session, "N", out _) || message.Players == null || message.Rewards == null
			|| message.Players.Count > session.Run.Players.Count)
			return;
		bool addressedToMe = message.AckPlayer == netService.NetId && message.AckSession == session.Id;
		if (session.HostSession == null)
		{
			if (!addressedToMe)
				return;
			session.HostSession = message.Session;
		}
		if (session.HostSession != message.Session)
			return;
		bool replyToChallenge = addressedToMe && Guid.TryParseExact(message.AckChallenge, "N", out _)
			&& message.AckChallenge != session.OwnerChallenge;
		if (replyToChallenge)
			session.OwnerChallenge = message.AckChallenge;
		if (addressedToMe && !IsNagato(session.Run, netService.NetId))
			session.NeedsSync = false;
		var eligible = session.Run.Players.Where(player => player.Character is NagatoCharacter)
			.Select(player => player.NetId).ToHashSet();
		var data = RunData.Get(session.Run);
		if (!NagatoDiamondReplica.MergeRewards(data.Rewards, message.Rewards, eligible))
		{
			MainFile.Logger.ErrorNoTrace("Rejected conflicting diamond boss reward history.");
			return;
		}
		RunData.Set(session.Run, data);
		foreach (var entry in message.Players)
		{
			if (entry == null || entry.Snapshot == null || !eligible.Contains(entry.Player)
				|| !session.Replica.Accept(entry.Player, entry.Session, entry.Snapshot, data.Rewards.Count))
				continue;
			if (entry.Player != netService.NetId)
				PlayerData.Set(session.Run, entry.Player, entry.Snapshot.Copy());
			else if (entry.Session == session.Id && TryLocalSnapshot(session, out var local))
				session.NeedsSync = !local.Matches(entry.Snapshot);
		}
		ProcessRewards(session);
		if (replyToChallenge)
			PublishLocal(session);
	}

	private static void StageLobby(RunSavedDataLobbyStagingEvent evt)
	{
		if (evt.IsHost && evt.Reason == RunSavedDataLobbyStagingReason.Committing)
		{
			if (!RunData.Lobby.TryGet(evt.Lobby, out var staged) || string.IsNullOrEmpty(staged.RunId))
				RunData.Lobby.Set(evt.Lobby, new() { RunId = Guid.NewGuid().ToString("N") });
		}
		ulong me = evt.Lobby.NetService.NetId;
		var player = evt.Lobby.Players.FirstOrDefault(player => player.id == me);
		if (player.character is not NagatoCharacter
			|| !NagatoDiamondWallet.TryRead(ProfileManager.Instance.CurrentProfileId, out var wallet))
			return;
		var value = Snapshot(wallet, 0);
		if (!PlayerData.Lobby.TryGet(evt.Lobby, me, out var previous) || !previous.Matches(value))
			PlayerData.Lobby.Set(evt.Lobby, me, value);
	}

	private static void Begin(RunState run, bool loaded)
	{
		var manager = RunManager.Instance;
		_session = null;
		if (TestMode.IsOn || !manager.ShouldSave || manager.NetService.Type is not (NetGameType.Singleplayer or NetGameType.Host or NetGameType.Client)
			|| !ReferenceEquals(manager.DebugOnlyGetState(), run) || !run.Players.Any(player => player.Character is NagatoCharacter))
			return;
		var data = RunData.Get(run);
		if (loaded && string.IsNullOrEmpty(data.RunId))
		{
			data.RunId = Hash($"legacy:{StartTime(manager)}:{run.Rng.StringSeed}:{string.Join(',', run.Players.Select(player => player.NetId).Order())}")[..32];
			RunData.Set(run, data);
		}
		if (!Guid.TryParseExact(data.RunId, "N", out _) || data.Rewards == null)
		{
			MainFile.Logger.ErrorNoTrace("Diamond wallet disabled: the run has no synchronized identity.");
			return;
		}
		var eligible = run.Players.Where(player => player.Character is NagatoCharacter)
			.Select(player => player.NetId).ToHashSet();
		if (!NagatoDiamondReplica.MergeRewards([], data.Rewards, eligible))
		{
			MainFile.Logger.ErrorNoTrace("Diamond wallet disabled: invalid saved boss reward history.");
			return;
		}
		var session = new Session(run, manager.NetService, ProfileManager.Instance.CurrentProfileId);
		_session = session;
		InitializeWallet(session);
		ProcessRewards(session);
	}

	private static void InitializeWallet(Session session)
	{
		ulong me = session.NetService.NetId;
		if (!IsNagato(session.Run, me) || !NagatoDiamondWallet.TryRead(session.ProfileId, out var wallet))
			return;
		var previous = PlayerData.Get(session.Run, me);
		session.RewardStartIndex = previous.WalletId == wallet.WalletId
			? Math.Clamp(previous.RewardStartIndex, 0, session.InitialRewardCount)
			: session.InitialRewardCount;
		session.LocalSnapshot = Snapshot(wallet, session.RewardStartIndex);
		session.WalletReady = true;
	}

	private static void OnVictory(CombatVictoryEvent evt)
	{
		if (_session is not { } session || !IsCurrent(session) || !ReferenceEquals(evt.RunState, session.Run)
			|| evt.Room.RoomType != RoomType.Boss || evt.CombatState?.IsLiveCombat() != true)
			return;
		var run = session.Run;
		var coord = run.CurrentMapCoord;
		int roomOrdinal = run.CurrentMapPointHistoryEntry?.Rooms.Count ?? 0;
		string id = Hash($"{run.CurrentActIndex}:{coord?.col}:{coord?.row}:{roomOrdinal}:{evt.Room.Encounter.Id}");
		var data = RunData.Get(run);
		if (data.Rewards.All(reward => reward.Id != id))
		{
			data.Rewards.Add(new()
			{
				Id = id,
				Players = run.Players.Where(player => player.Character is NagatoCharacter)
					.Select(player => player.NetId).Order().ToList()
			});
			RunData.Set(run, data);
		}
		ProcessRewards(session);
		RequestSync();
		PublishLocal(session);
		if (session.NetService.Type == NetGameType.Host)
			BroadcastState(session, session.NetService.NetId, session.Id);
	}

	private static void ProcessRewards(Session session)
	{
		if (!session.WalletReady || !IsNagato(session.Run, session.NetService.NetId))
			return;
		var data = RunData.Get(session.Run);
		foreach (var reward in data.Rewards.Skip(session.RewardStartIndex))
		{
			if (!reward.Players.Contains(session.NetService.NetId))
				continue;
			string key = "boss:" + Hash($"{data.RunId}:{reward.Id}:{session.NetService.NetId}");
			if (!NagatoDiamondWallet.TryApply(session.ProfileId, key, 1, out _))
			{
				MainFile.Logger.ErrorNoTrace("Diamond reward remains pending because the profile wallet is unavailable.");
				return;
			}
		}
		TryLocalSnapshot(session, out _);
	}

	private static void PublishLocal(Session session)
	{
		if (!session.NetService.IsConnected)
			return;
		ulong me = session.NetService.NetId;
		if (!TryLocalSnapshot(session, out var snapshot))
		{
			if (IsNagato(session.Run, me))
				return;
			snapshot = null;
		}
		if (snapshot != null)
		{
			PlayerData.Set(session.Run, me, snapshot.Copy());
			session.Replica.Accept(me, session.Id, snapshot, RunData.Get(session.Run).Rewards.Count);
		}
		if (session.NetService.Type == NetGameType.Singleplayer)
		{
			session.NeedsSync = false;
			return;
		}
		if (session.NetService.Type == NetGameType.Host)
			session.NeedsSync = !BroadcastState(session, me, session.Id);
		else
			NagatoDiamondSync.SendOwner(session.NetService, new()
			{
				RunId = RunData.Get(session.Run).RunId,
				Session = session.Id,
				Challenge = session.OwnerChallenge,
				Snapshot = snapshot
			});
	}

	private static bool BroadcastState(Session session, ulong ackPlayer, string ackSession)
	{
		return NagatoDiamondSync.BroadcastState(session.NetService, new()
		{
			RunId = RunData.Get(session.Run).RunId,
			Session = session.Id,
			AckPlayer = ackPlayer,
			AckSession = ackSession,
			AckChallenge = session.OwnerChallenges.TryGetValue(ackPlayer, out var owner) ? owner.Challenge : "",
			Players = session.Replica.Players.Select(pair => new NagatoDiamondPeerState
			{
				Player = pair.Key,
				Session = session.Replica.GetSession(pair.Key),
				Snapshot = pair.Value.Copy()
			}).ToList(),
			Rewards = RunData.Get(session.Run).Rewards
		});
	}

	private static bool TryLocalSnapshot(Session session, out NagatoDiamondPlayerData snapshot)
	{
		snapshot = null!;
		if (!session.WalletReady || !NagatoDiamondWallet.TryRead(session.ProfileId, out var wallet))
			return false;
		if (session.LocalSnapshot != null && session.LocalSnapshot.WalletId != wallet.WalletId)
			return false;
		snapshot = Snapshot(wallet, session.RewardStartIndex);
		session.LocalSnapshot = snapshot;
		return true;
	}

	private static NagatoDiamondPlayerData Snapshot(NagatoDiamondWalletData wallet, int rewardStartIndex) => new()
	{
		WalletId = wallet.WalletId,
		Revision = wallet.Revision,
		Balance = wallet.Balance,
		RewardStartIndex = rewardStartIndex
	};

	private static bool IsNagato(RunState run, ulong player) => run.Players
		.Any(candidate => candidate.NetId == player && candidate.Character is NagatoCharacter);

	private static bool IsCurrent(Session session) => ReferenceEquals(RunManager.Instance.DebugOnlyGetState(), session.Run)
		&& ReferenceEquals(RunManager.Instance.NetService, session.NetService)
		&& session.ProfileId == ProfileManager.Instance.CurrentProfileId
		&& RunManager.Instance.ShouldSave && !TestMode.IsOn;

	private static void RequestSync()
	{
		if (_session is not { } session)
			return;
		session.NeedsSync = true;
		session.RetryAfter = 0;
	}

	private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
