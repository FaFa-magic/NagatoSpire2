using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class FlagshipCommandPower : NagatoPowerModel
{
	private bool _claimed;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool UsesPackedIcon => true;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("MaxHp", 0)];

	[SavedProperty]
	public int MaxHpBonus
	{
		get => DynamicVars["MaxHp"].IntValue;
		set
		{
			AssertMutable();
			DynamicVars["MaxHp"].BaseValue = Math.Max(value, 0);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		var killer = dealer?.Player ?? dealer?.PetOwner;
		if (target != Owner
			|| !result.WasTargetKilled
			|| _claimed
			|| killer == null
			|| killer.Creature.Side == Owner.Side
			|| killer.Creature.IsDead
			|| Owner.Powers.Any(power => !power.ShouldOwnerDeathTriggerFatal()))
			return;

		_claimed = true;
		int count = Amount;
		int maxHp = MaxHpBonus > 0 ? MaxHpBonus : 3 * count;
		Flash();
		await CreatureCmd.GainMaxHp(killer.Creature, maxHp);

		if (Owner.CombatState?.RunState.CurrentRoom is CombatRoom room)
			for (int i = 0; i < count; i++)
				room.AddExtraReward(killer, new CardUpgradeReward(killer));
	}

	public override Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState) =>
		side == CombatSide.Enemy ? PowerCmd.Remove(this) : Task.CompletedTask;
}
