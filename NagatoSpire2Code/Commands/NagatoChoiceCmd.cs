using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Networking;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Powers;
using NagatoSpire2.NagatoSpire2Code.Relics;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

public static class NagatoChoiceCmd
{
	private static readonly HashSet<CardModel> ActiveOptions = [];

	public static IEnumerable<string> AssetPaths =>
	[
		NagatoChoiceTable.ScenePath, NagatoChoiceTable.BackgroundPath, "res://scenes/ui/hand_image.tscn",
		.. NagatoChoicePointingImage.AssetPaths
	];

	internal static bool IsChoiceOption(CardModel card) => card is NagatoChoiceOption || ActiveOptions.Contains(card);

	public static Task Choose(PlayerChoiceContext choiceContext, Player player, IReadOnlyList<CardModel> options) =>
		Choose(choiceContext, player, options, option => ((NagatoChoiceOption)option).OnChosen(choiceContext));

	public static async Task Choose(PlayerChoiceContext choiceContext, Player player, IReadOnlyList<CardModel> options,
		Func<CardModel, Task> onChosen)
	{
		foreach (var option in options)
			ActiveOptions.Add(option);
		try
		{
			await ChooseInternal(choiceContext, player, options, onChosen);
		}
		finally
		{
			foreach (var option in options)
				ActiveOptions.Remove(option);
		}
	}

	private static async Task ChooseInternal(PlayerChoiceContext choiceContext, Player player, IReadOnlyList<CardModel> options,
		Func<CardModel, Task> onChosen)
	{
		if (player.PlayerCombatState is not { } state || player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		bool firstChoice = player.GetRelic<TwinLots>()?.UseForChoice() == true;
		bool multiple = firstChoice || player.Creature.GetPower<MyriadRevelationsPower>() != null;
		bool useGrid = multiple || options.Count > 3;
		int maxCount = multiple ? options.Count : 1;
		async Task<CardModel[]> SelectFromScreen(PlayerChoiceContext context)
		{
			if (!useGrid)
			{
				var option = await CardSelectCmd.FromChooseACardScreen(context, options, player);
				return option == null ? [] : [option];
			}
			return (await CardSelectCmd.FromSimpleGrid(context, options, player,
				new CardSelectorPrefs(multiple
					? new LocString("powers", "NAGATO_SPIRE2_POWER_MYRIAD_REVELATIONS_POWER.selectionScreenPrompt")
					: new LocString("card_keywords", "NAGATO_SPIRE2_KEYWORD_CHOICE.selectionScreenPrompt"), 1, maxCount)
				{
					RequireManualConfirmation = multiple,
					Cancelable = false
				})).ToArray();
		}
		var run = RunManager.Instance;
		var selectors = run.CardSelectorStack;
		CardModel[] selected;
		if (run.NetService?.Type.IsMultiplayer() != true || selectors.GetSelector(player) != null)
			selected = await SelectFromScreen(choiceContext);
		else if (LocalContext.IsMe(player) && selectors.LocalSelector == null)
			selected = await SelectFromScreen(new NetworkChoiceContext(choiceContext));
		else
		{
			if (CombatManager.Instance.IsPlayerReadyToEndTurn(player) && player.Creature.CombatState?.CurrentSide == CombatSide.Player)
				CombatManager.Instance.TryUndoReadyToEndTurn(player);
			uint id = run.PlayerChoiceSynchronizer.ReserveChoiceId(player);
			await NagatoHostChoiceSync.Begin(choiceContext, player);
			try
			{
				if (LocalContext.IsMe(player))
				{
					selected = (await selectors.LocalSelector!.GetSelectedCards(options, useGrid ? 1 : 0, maxCount)).ToArray();
					var optionList = options.ToList();
					var indexes = selected.Select(card => optionList.IndexOf(card)).ToList();
					run.PlayerChoiceSynchronizer.SyncLocalChoice(player, id, PlayerChoiceResult.FromIndexes(indexes));
				}
				else
				{
					var result = await NagatoHostChoiceSync.WaitForPlayer(player, id, () => PlayerChoiceResult.FromIndex(0));
					selected = result.AsIndexes().Where(index => index >= 0).Select(index => options[index]).ToArray();
				}
			}
			finally
			{
				await NagatoHostChoiceSync.Resume(choiceContext);
			}
		}
		if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead || player.PlayerCombatState != state)
			return;

		if (useGrid && (selected.Length < 1 || selected.Length > maxCount || selected.Distinct().Count() != selected.Length))
			throw new InvalidOperationException("A choice must select the permitted number of distinct options.");
		if (selected.Any(card => !options.Contains(card)))
			throw new InvalidOperationException("A choice selected a card outside its options.");

		foreach (var choice in options.Where(selected.Contains))
		{
			if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead || player.PlayerCombatState != state)
				break;

			await Resolve(choiceContext, player, () => onChosen(choice));
		}
	}

	private sealed class NetworkChoiceContext(PlayerChoiceContext original) : PlayerChoiceContext
	{
		public override ulong? OwnerId => original.OwnerId;
		public override GameActionType? GameActionType => original.GameActionType;
		public override Task SignalPlayerChoiceBegun(Player chooser, PlayerChoiceOptions options) =>
			NagatoHostChoiceSync.Begin(original, chooser);
		public override Task SignalPlayerChoiceEnded() => NagatoHostChoiceSync.Resume(original);
	}

	public static async Task Resolve(PlayerChoiceContext choiceContext, Player player, Func<Task> apply)
	{
		if (player.PlayerCombatState is not { } state || player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		var listeners = player.Creature.Powers.Where(power => power is INagatoChoiceListener).ToArray();
		await apply();
		if (player.PlayerCombatState == state && !CombatManager.Instance.IsOverOrEnding)
			NagatoChoiceHistory.Record(player);
		foreach (var power in listeners)
		{
			if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead || player.PlayerCombatState != state)
				break;
			if (player.Creature.Powers.Contains(power))
				await ((INagatoChoiceListener)power).AfterNagatoChoice(choiceContext);
		}
	}
}
