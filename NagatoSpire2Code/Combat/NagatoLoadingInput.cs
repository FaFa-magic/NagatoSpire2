using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Interactions.RightClick;
using STS2RitsuLib.Networking.ManagedActions;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

public static class NagatoLoadingInput
{
	private readonly record struct LoadRequest(uint CombatCardId, int TurnNumber);
	private static readonly RitsuLibManagedNetActionDescriptor<LoadRequest> Descriptor = new(
		MainFile.ModId, "manual_load_card_v1", Serialize, Deserialize, Execute, GameActionType.CombatPlayPhaseOnly);
	private static readonly LoadingRightClickHandler Handler = new();
	private static int _registered;

	public static void Register()
	{
		if (Interlocked.Exchange(ref _registered, 1) != 0)
			return;
		RitsuLibManagedNetActions.Register(Descriptor);
		ModRightClickRegistry.Register(Handler);
	}

	private static bool CanAct(Player player, int turnNumber) => CombatManager.Instance.IsInProgress &&
		!CombatManager.Instance.IsOverOrEnding && player.Creature.IsAlive &&
		player.PlayerCombatState is { Phase: PlayerTurnPhase.Play } state && state.TurnNumber == turnNumber &&
		CombatManager.Instance.IsPartOfPlayerTurn(player) && !CombatManager.Instance.IsPlayerReadyToEndTurn(player) &&
		RunManager.Instance.ActionQueueSynchronizer.CombatState == ActionSynchronizerCombatState.PlayPhase;

	private static byte[] Serialize(LoadRequest request)
	{
		var writer = new PacketWriter { WarnOnGrow = false };
		writer.WriteUInt(request.CombatCardId);
		writer.WriteInt(request.TurnNumber);
		writer.ZeroByteRemainder();
		return [.. writer.Buffer.AsSpan(0, writer.BytePosition)];
	}

	private static LoadRequest Deserialize(ReadOnlySpan<byte> bytes)
	{
		if (bytes.Length != 8)
			throw new InvalidDataException("Invalid manual loading request length.");
		var reader = new PacketReader();
		reader.Reset(bytes.ToArray());
		return new(reader.ReadUInt(), reader.ReadInt());
	}

	private static async Task Execute(RitsuLibManagedNetActionContext<LoadRequest> context)
	{
		if (!CanAct(context.Player, context.Message.TurnNumber) ||
			!NetCombatCardDb.Instance.TryGetCard(context.Message.CombatCardId, out var card) ||
			card?.Owner != context.Player || !NagatoLoadingPile.CanLoadManually(card))
			return;
		await NagatoLoadingPile.Load(context.PlayerChoiceContext, card, manual: true);
	}

	private sealed class LoadingRightClickHandler : IModRightClickHandler
	{
		public int Priority => 100;

		public bool TryHandle(ModRightClickContext context)
		{
			if (!LocalContext.IsMe(context.Player) || context.Trigger.Source != ModRightClickSource.HandCard ||
				context.Model is not CardModel { IsMutable: true } card || card.Owner != context.Player ||
				context.Player.PlayerCombatState is not { } state || !CanAct(context.Player, state.TurnNumber) ||
				CombatManager.Instance.PlayerActionsDisabled || !NagatoLoadingPile.CanLoadManually(card) ||
				NPlayerHand.Instance is not { CurrentMode: NPlayerHand.Mode.Play, InCardPlay: false, IsInCardSelection: false } ||
				NRun.Instance?.GlobalUi is not { } ui || ui.Overlays.ScreenCount != 0 || ui.MapScreen.IsOpen ||
				ui.TargetManager.IsInSelection || ui.CapstoneContainer.InUse ||
				!NetCombatCardDb.Instance.TryGetCardId(card, out uint cardId))
				return false;
			return RitsuLibManagedNetActions.Request(RunManager.Instance, Descriptor,
				new LoadRequest(cardId, state.TurnNumber), context.Player.NetId);
		}
	}
}
