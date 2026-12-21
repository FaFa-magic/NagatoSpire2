using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards;
using STS2RitsuLib.Networking.Sidecar;

namespace NagatoSpire2.NagatoSpire2Code.Networking;

internal static class NagatoHostChoiceSync
{
	private static readonly AccessTools.FieldRef<BranchingPlayerChoiceContext, HookPlayerChoiceContext?> BranchedChoice =
		AccessTools.FieldRefAccess<BranchingPlayerChoiceContext, HookPlayerChoiceContext?>("_createdContext");
	private static readonly AccessTools.FieldRef<BranchingPlayerChoiceContext, PlayerChoiceContext> OriginalChoice =
		AccessTools.FieldRefAccess<BranchingPlayerChoiceContext, PlayerChoiceContext>("_originalContext");

	private static readonly RitsuLibSidecarSyncMessageDescriptor<byte[]> Descriptor = new(
		MainFile.ModId, "host_combat_choice_v1", data => data, bytes => bytes.ToArray(), Receive, LocationTargeted: true);

	public static void Register() => RitsuLibSidecarSyncMessages.Register(Descriptor);

	public static bool IsAuthority => RunManager.Instance.NetService.Type is NetGameType.Singleplayer or NetGameType.Host;

	public static async Task<List<int>> Resolve(Player owner, uint choiceId, Func<Task<List<int>>> choose)
	{
		var run = RunManager.Instance;
		if (IsAuthority)
		{
			var indexes = await choose();
			if (run.NetService.Type == NetGameType.Singleplayer)
			{
				run.PlayerChoiceSynchronizer.SyncLocalChoice(owner, choiceId, PlayerChoiceResult.FromIndexes(indexes));
				return indexes;
			}
			Broadcast(owner, choiceId, PlayerChoiceResult.FromIndexes(indexes));
		}
		return (await run.PlayerChoiceSynchronizer.WaitForRemoteChoice(owner, choiceId)).AsIndexes();
	}

	public static async Task<PlayerChoiceResult> WaitForPlayer(Player owner, uint choiceId, Func<PlayerChoiceResult> fallback)
	{
		var run = RunManager.Instance;
		var pending = run.PlayerChoiceSynchronizer.WaitForRemoteChoice(owner, choiceId);
		if (run.NetService.Type != NetGameType.Host || run.RunLobby is not { } lobby || pending.IsCompleted)
			return await pending;

		void OnDisconnected(ulong voter)
		{
			if (voter == owner.NetId && !pending.IsCompleted)
				Broadcast(owner, choiceId, fallback());
		}
		lobby.RemotePlayerDisconnected += OnDisconnected;
		try
		{
			if (!lobby.PlayerIds.Contains(owner.NetId))
				OnDisconnected(owner.NetId);
			return await pending;
		}
		finally
		{
			lobby.RemotePlayerDisconnected -= OnDisconnected;
		}
	}

	private static void Broadcast(Player owner, uint choiceId, PlayerChoiceResult result)
	{
		var writer = new PacketWriter();
		writer.WriteULong(owner.NetId);
		writer.WriteUInt(choiceId);
		writer.Write(result.ToNetData());
		if (!RitsuLibSidecarSyncMessages.Broadcast(RunManager.Instance.NetService, Descriptor, writer.Buffer[..writer.BytePosition]))
			throw new InvalidOperationException("Could not broadcast the finalized combat choice.");
	}

	private static Task Receive(RitsuLibSidecarSyncMessageContext<byte[]> context)
	{
		var run = RunManager.Instance;
		var service = context.NetService;
		if (ReferenceEquals(run.NetService, service) && service.IsConnected &&
			context.SenderNetId == (service is NetClientGameService client ? client.HostNetId : service.NetId))
		{
			var reader = new PacketReader();
			reader.Reset(context.Message);
			var owner = run.DebugOnlyGetState()?.GetPlayer(reader.ReadULong());
			if (owner != null)
				run.PlayerChoiceSynchronizer.ReceiveReplayChoice(owner, reader.ReadUInt(), reader.Read<NetPlayerChoiceResult>());
		}
		return Task.CompletedTask;
	}

	private static PlayerChoiceContext Unwrap(PlayerChoiceContext context)
	{
		while (context is BranchingPlayerChoiceContext branch)
			context = BranchedChoice(branch) ?? OriginalChoice(branch);
		return context;
	}

	public static async Task Begin(PlayerChoiceContext context, Player player)
	{
		var source = Unwrap(context);
		if (source.LastInvolvedModel is not NagatoCardModel card ||
			(card.Type != CardType.Power && card.Pile?.Type != PileType.Hand))
		{
			await Pause(context, player);
			return;
		}

		var preview = card.ClonePreservingMutability();
		source.PushModel(preview);
		try
		{
			await Pause(context, player);
		}
		finally
		{
			source.PopModel(preview);
		}
	}

	private static async Task Pause(PlayerChoiceContext context, Player player)
	{
		var run = RunManager.Instance;
		var pending = context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.None);
		if (pending.IsCompleted || run.NetService.Type != NetGameType.Host || run.RunLobby is not { } lobby ||
			Unwrap(context) is not HookPlayerChoiceContext { GameAction: { } action })
		{
			await pending;
			return;
		}

		void OnDisconnected(ulong netId)
		{
			if (netId == action.OwnerId && action.Id == null)
				run.ActionQueueSynchronizer.RequestEnqueueHookAction(action);
		}
		lobby.RemotePlayerDisconnected += OnDisconnected;
		try
		{
			if (!lobby.PlayerIds.Contains(action.OwnerId))
				OnDisconnected(action.OwnerId);
			await pending;
		}
		finally
		{
			lobby.RemotePlayerDisconnected -= OnDisconnected;
		}
	}

	public static Task Resume(PlayerChoiceContext context)
	{
		context = Unwrap(context);
		var action = context switch
		{
			GameActionPlayerChoiceContext player => player.Action,
			HookPlayerChoiceContext hook => hook.GameAction,
			_ => null
		};
		if (action == null || !RunManager.Instance.NetService.Type.IsMultiplayer())
			return context.SignalPlayerChoiceEnded();
		if (IsAuthority)
			RunManager.Instance.ActionQueueSynchronizer.RequestResumeActionAfterPlayerChoice(action);
		return action.WaitForActionToResumeExecutingAfterPlayerChoice();
	}
}
