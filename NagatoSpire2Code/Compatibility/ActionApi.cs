using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Networking;
using STS2RitsuLib.Patching.Core;

namespace NagatoSpire2.NagatoSpire2Code;

internal partial class GameApi
{
	internal virtual void RegisterActions(ModPatcher patcher) { }

	internal virtual ICardSelector? SelectorFor(Player player) => CardSelectCmd.Selector;
	internal virtual ICardSelector? LocalSelector => CardSelectCmd.LocalSelector;
	internal virtual void UndoEndTurn(Player player) => CombatManager.Instance.UndoReadyToEndTurn(player);

	internal virtual BranchingPlayerChoiceContext Branch(CardModel source, ulong localId, PlayerChoiceContext context) =>
		new(source, localId, GameActionType.Combat, context);

	internal virtual PlayerChoiceContext NetworkChoice(PlayerChoiceContext source) => new NetworkChoiceContext(source);

	protected class NetworkChoiceContext(PlayerChoiceContext source) : BlockingPlayerChoiceContext
	{
		protected PlayerChoiceContext Source { get; } = source;
		public override ulong? OwnerId => Source.OwnerId;
		public override Task SignalPlayerChoiceBegun(Player chooser, PlayerChoiceOptions options) =>
			NagatoHostChoiceSync.Begin(Source, chooser);
		public override Task SignalPlayerChoiceEnded() => NagatoHostChoiceSync.Resume(Source);
	}

	internal virtual int TurnReplay(CardModel card) => 0;
	internal virtual void RestoreTurnReplay(CardModel card, int count) { }
	internal virtual bool AllowOffertory(IRunState run) => true;

	internal virtual void UpgradeGeneratedCard(CardModel card)
	{
		card.UpgradeInternal();
		card.FinalizeUpgradeInternal();
	}

	internal virtual Task LoseMaxHp(Creature creature, int amount) =>
		CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), creature, amount, default);

	internal virtual int TotalWins(CharacterStats stats) => stats.TotalWins;
	internal virtual bool ShowDiamonds(RunState run) => run.GameMode == GameMode.Standard;
	internal virtual void SelectSkin(StartRunLobby lobby, CharacterModel skin) => lobby.SetLocalCharacter(skin);
	internal virtual HoverTip WorkshopTip(LocString title) => new(title) { ShouldOverrideTextOverflow = true };

	internal virtual void CloseModal(Node modal)
	{
		if (NModalContainer.Instance?.OpenModal == modal)
			NModalContainer.Instance.Clear();
	}

	internal virtual void UpdateNavigation(NCombatRoom room) => room.Call(NCombatRoom.MethodName.UpdateCreatureNavigation);

	internal virtual void HideCreatureDisplay(NCreature node)
	{
		var display = node.GetNode<NCreatureStateDisplay>("%HealthBar");
		bool visible = display.Visible;
		node.ToggleIsInteractable(false);
		display.Visible = visible;
		display.AnimateOut();
	}

	internal virtual async Task<bool> AwaitTween(Tween tween, Node owner, CancellationToken token = default) =>
		await tween.AwaitFinished(owner) && !token.IsCancellationRequested;
}
