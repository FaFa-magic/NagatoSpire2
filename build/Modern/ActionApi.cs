using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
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
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;
using STS2RitsuLib.Patching.Core;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code;

internal sealed partial class ModernApi : GameApi
{
	internal override void RegisterActions(ModPatcher patcher) => patcher.RegisterPatch<OffertoryBlitzPatch>();

	internal override ICardSelector? SelectorFor(Player player) => RunManager.Instance.CardSelectorStack.GetSelector(player);
	internal override ICardSelector? LocalSelector => RunManager.Instance.CardSelectorStack.LocalSelector;
	internal override void UndoEndTurn(Player player) => CombatManager.Instance.TryUndoReadyToEndTurn(player);

	internal override BranchingPlayerChoiceContext Branch(CardModel source, ulong localId, PlayerChoiceContext context) =>
		new(source, localId, context);

	internal override PlayerChoiceContext NetworkChoice(PlayerChoiceContext source) => new ModernChoiceContext(source);

	private sealed class ModernChoiceContext(PlayerChoiceContext source) : NetworkChoiceContext(source)
	{
		public override GameActionType? GameActionType => Source.GameActionType;
	}

	internal override int TurnReplay(CardModel card) => card.ExtraReplayThisTurn;
	internal override void RestoreTurnReplay(CardModel card, int count) => card.ExtraReplayThisTurn = count;
	internal override bool AllowOffertory(IRunState run) => ModelDb.Card<Offertory>().IsAllowedInRun(run);

	internal override void UpgradeGeneratedCard(CardModel card)
	{
		card.UpgradeInternal();
		card.FinalizeUpgradeInternal();
	}

	internal override Task LoseMaxHp(Creature creature, int amount) =>
		CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), creature, amount, null);

	internal override int TotalWins(CharacterStats stats) =>
		stats.StandardStats.TotalWins + stats.StandardStatsMultiplayer.TotalWins
		+ stats.BlitzStats.TotalWins + stats.BlitzStatsMultiplayer.TotalWins
		+ stats.DreadStats.TotalWins + stats.DreadStatsMultiplayer.TotalWins;

	internal override bool ShowDiamonds(RunState run) => run is { GameMode: GameMode.Standard, IsCustomGame: false };
	internal override void SelectSkin(StartRunLobby lobby, CharacterModel skin) =>
		lobby.SetLocalCharacter(skin, lobby.LocalPlayer.isRotatingDread);
	internal override HoverTip WorkshopTip(LocString title) => new(title) { ShouldOverrideTextOverflow = true };
	internal override void CloseModal(Node modal) => NModalContainer.Instance?.ClearIfOpen(modal);
	internal override void UpdateNavigation(NCombatRoom room) => room.UpdateCreatureNavigation();

	internal override void HideCreatureDisplay(NCreature node)
	{
		node.SetIsInteractable(false, false);
		node.AnimateOutStateDisplay();
	}

	internal override async Task<bool> AwaitTween(Tween tween, Node owner, CancellationToken token = default) =>
		await tween.AwaitFinished(owner, token) == TweenOutcome.Finished;
}

internal sealed class OffertoryBlitzPatch : IPatchMethod
{
	public static string PatchId => "nagato_offertory_blitz";
	public static string Description => "Exclude Offertory from Blitz";
	public static bool IsCritical => true;
	public static ModPatchTarget[] GetTargets() => [new(typeof(CardModel), "get_IsAllowedInBlitz")];

	[HarmonyPostfix]
	public static void Postfix(CardModel __instance, ref bool __result)
	{
		if (__instance is Offertory)
			__result = false;
	}
}
