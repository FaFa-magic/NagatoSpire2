using System.Text.Json;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using NagatoSpire2.NagatoSpire2Code.Currency;
using STS2RitsuLib.Networking.Sidecar;

namespace NagatoSpire2.NagatoSpire2Code.Networking;

internal sealed class NagatoDiamondOwnerMessage
{
	public string RunId { get; set; } = "";
	public string Session { get; set; } = "";
	public string Challenge { get; set; } = "";
	public NagatoDiamondPlayerData? Snapshot { get; set; }
}

internal sealed class NagatoDiamondPeerState
{
	public ulong Player { get; set; }
	public string Session { get; set; } = "";
	public NagatoDiamondPlayerData Snapshot { get; set; } = new();
}

internal sealed class NagatoDiamondStateMessage
{
	public string RunId { get; set; } = "";
	public string Session { get; set; } = "";
	public ulong AckPlayer { get; set; }
	public string AckSession { get; set; } = "";
	public string AckChallenge { get; set; } = "";
	public List<NagatoDiamondPeerState> Players { get; set; } = [];
	public List<NagatoDiamondBossReward> Rewards { get; set; } = [];
}

internal static class NagatoDiamondSync
{
	private static readonly RitsuLibSidecarSyncMessageDescriptor<NagatoDiamondOwnerMessage> Owner = new(
		MainFile.ModId, "diamond-owner-v2", Serialize, Deserialize<NagatoDiamondOwnerMessage>, context =>
		{
			if (context.NetService != null)
				NagatoDiamonds.ReceiveOwner(context.NetService, context.SenderNetId, context.Message);
			return Task.CompletedTask;
		}, FailurePolicy: RitsuLibSidecarSyncFailurePolicy.BestEffort,
		BroadcastScope: RitsuLibSidecarSyncBroadcastScope.AllConnectedPeers,
		DispatchLocalOnBroadcast: false);

	private static readonly RitsuLibSidecarSyncMessageDescriptor<NagatoDiamondStateMessage> State = new(
		MainFile.ModId, "diamond-state-v2", Serialize, Deserialize<NagatoDiamondStateMessage>, context =>
		{
			if (context.NetService != null)
				NagatoDiamonds.ReceiveState(context.NetService, context.SenderNetId, context.Message);
			return Task.CompletedTask;
		}, FailurePolicy: RitsuLibSidecarSyncFailurePolicy.BestEffort,
		BroadcastScope: RitsuLibSidecarSyncBroadcastScope.AllConnectedPeers,
		DispatchLocalOnBroadcast: false);

	public static void Register()
	{
		RitsuLibSidecarSyncMessages.Register(Owner);
		RitsuLibSidecarSyncMessages.Register(State);
	}

	public static bool SendOwner(INetGameService service, NagatoDiamondOwnerMessage message) =>
		RitsuLibSidecarSyncMessages.SendToHost(service, Owner, message);

	public static bool BroadcastState(INetGameService service, NagatoDiamondStateMessage message) =>
		RitsuLibSidecarSyncMessages.Broadcast(service, State, message);

	public static bool IsHost(INetGameService service, ulong sender) => service is NetClientGameService client
		&& client.IsConnected && client.HostNetId == sender;

	internal static byte[] Serialize<T>(T message) => JsonSerializer.SerializeToUtf8Bytes(message);

	internal static T Deserialize<T>(ReadOnlySpan<byte> bytes)
	{
		if (bytes.Length is 0 or > 65536)
			throw new InvalidDataException("Invalid diamond message size.");
		return JsonSerializer.Deserialize<T>(bytes) ?? throw new InvalidDataException("Empty diamond message.");
	}
}
