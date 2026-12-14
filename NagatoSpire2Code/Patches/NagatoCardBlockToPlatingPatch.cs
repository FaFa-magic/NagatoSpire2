using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Powers;
using NagatoSpire2.NagatoSpire2Code.Relics;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoCardBlockToPlatingPatch : IPatchMethod
{
	public static string PatchId => "nagato_card_block_to_temporary_plating";
	public static string Description => "Convert Block gained from cards into equal temporary Plating for Big Ships, Big Guns relics";
	public static bool IsCritical => true;

	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(CreatureCmd), nameof(CreatureCmd.GainBlock),
			[typeof(Creature), typeof(decimal), typeof(ValueProp), typeof(CardPlay), typeof(bool)])
	];

	[HarmonyPrefix]
	public static bool Prefix(Creature creature, decimal amount, ValueProp props, CardPlay? cardPlay,
		ref Task<decimal> __result)
	{
		if (CombatManager.Instance.IsOverOrEnding
			|| creature.IsDead
			|| (cardPlay == null && !props.IsCardOrMonsterMove())
			|| creature.Player is not { } player
			|| player.Relics.OfType<SakuraBarrageRelicModel>().FirstOrDefault(relic => !relic.IsMelted) is not { } barrageRelic)
			return true;

		__result = ConvertCardBlockToTemporaryPlating(creature, amount, props, cardPlay, barrageRelic);
		return false;
	}

	private static async Task<decimal> ConvertCardBlockToTemporaryPlating(
		Creature creature,
		decimal amount,
		ValueProp props,
		CardPlay? cardPlay,
		SakuraBarrageRelicModel relic)
	{
		if (CombatManager.Instance.IsOverOrEnding || creature.IsDead || creature.CombatState is not { } combatState)
			return 0m;

		CardModel? cardSource = cardPlay?.Card;
		await Hook.BeforeBlockGained(combatState, creature, amount, props, cardSource);
		if (CombatManager.Instance.IsOverOrEnding || creature.IsDead || creature.CombatState != combatState)
			return 0m;

		decimal modifiedBlock = Hook.ModifyBlock(combatState, creature, amount, props, cardSource, cardPlay, out var modifyingModels);
		await Hook.AfterModifyingBlockAmount(combatState, modifiedBlock, cardSource, cardPlay, modifyingModels);

		decimal finalBlock = decimal.Floor(modifiedBlock);
		if (finalBlock <= 0m || CombatManager.Instance.IsOverOrEnding || creature.IsDead || creature.CombatState != combatState)
			return 0m;

		if (creature.GetPower<SteadfastGuardPower>() is { } guard)
			finalBlock += guard.Trigger();

		relic.Flash();
		await PowerCmd.Apply<TemporaryPlatingPower>(
			new BlockingPlayerChoiceContext(),
			creature,
			finalBlock,
			creature,
			cardSource);

		return finalBlock;
	}
}
