using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class WindupPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	public override PowerAssetProfile AssetProfile => new(
		IconPath: "res://images/atlases/power_atlas.sprites/prep_time_power.tres",
		BigIconPath: "res://images/powers/prep_time_power.png");
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

	public override Task BeforeSideTurnEndEarly(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
		participants.Contains(Owner) ? Trigger(choiceContext, deferExpiration: true) : Task.CompletedTask;

	internal static async Task Trigger(PlayerChoiceContext choiceContext, Creature creature, int count = 1)
	{
		if (count <= 0 || CombatManager.Instance.IsOverOrEnding || creature.IsDead ||
			creature.GetPower<WindupPower>() is not { Amount: > 0 } windup)
			return;

		await windup.Trigger(choiceContext, deferExpiration: false, count: count);
	}

	private async Task Trigger(PlayerChoiceContext choiceContext, bool deferExpiration, int count = 1)
	{
		if (count <= 0 || CombatManager.Instance.IsOverOrEnding || Owner.IsDead || Amount <= 0 || Owner.CombatState is not { } combat)
			return;
		int repeats = NavyHolidayPower.GetTriggerCount(Owner, Amount, count);
		for (int i = 0; i < repeats && CanTrigger(); i++)
		{
			Flash();
			if (deferExpiration)
				await TemporaryVigorPower.ApplyDeferred(choiceContext, Owner, Amount, Owner, null);
			else
				await PowerCmd.Apply<TemporaryVigorPower>(choiceContext, Owner, Amount, Owner, null);
			if (!CanTrigger())
				break;
			await PowerCmd.ModifyAmount(choiceContext, this, -1m, null, null);
		}

		bool CanTrigger() => !CombatManager.Instance.IsOverOrEnding && !Owner.IsDead && Owner.CombatState == combat &&
			Amount > 0 && Owner.Powers.Contains(this);
	}
}
