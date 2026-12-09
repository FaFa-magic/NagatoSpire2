using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

public static class NagatoPlatingCmd
{
	private static readonly Action<PowerModel> FlashPower = AccessTools.MethodDelegate<Action<PowerModel>>(
		AccessTools.DeclaredMethod(typeof(PowerModel), "Flash"));

	public static async Task Trigger(PlayerChoiceContext choiceContext, Player player, int count = 1)
	{
		if (count <= 0 || CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead ||
			player.Creature.GetPower<PlatingPower>() is not { Amount: > 0 } plating)
			return;

		await Trigger(choiceContext, plating, count);
	}

	internal static async Task Trigger(PlayerChoiceContext choiceContext, PlatingPower plating, int count = 1)
	{
		if (count <= 0)
			return;
		var owner = plating.Owner;
		var combatState = owner.CombatState;
		int repeats = NavyHolidayPower.GetTriggerCount(owner, plating.Amount, count);
		for (int i = 0; i < repeats; i++)
		{
			if (CombatManager.Instance.IsOverOrEnding || owner.IsDead || owner.CombatState != combatState ||
				plating.Amount <= 0 || !owner.Powers.Contains(plating))
				break;
			int amount = plating.Amount;
			FlashPower(plating);
			await CreatureCmd.GainBlock(owner, amount, ValueProp.Unpowered, null);
			if (owner.GetPower<MartialBearingPower>() is { } bearing)
				await bearing.AfterPlatingTriggered(choiceContext);
			if (owner.GetPower<ArmoredReprisalPower>() is { } reprisal)
				await reprisal.AfterPlatingTriggered(choiceContext, amount);
			if (CombatManager.Instance.IsOverOrEnding || owner.IsDead || owner.CombatState != combatState ||
				!owner.Powers.Contains(plating))
				break;
			await PowerCmd.ModifyAmount(choiceContext, plating, -1m, null, null);
			if (owner.Player is { IsActiveForHooks: true, PlayerCombatState: { } state } && !state.DrawPile.IsEmpty)
			{
				var blades = state.AllCards.OfType<ReturningBlade>().Where(card => card.Pile != state.DrawPile).ToArray();
				foreach (var blade in blades)
					await blade.AfterPlatingTriggered(choiceContext);
			}
		}
	}
}
