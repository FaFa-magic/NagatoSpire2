using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SustainedFirePower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool UsesPackedIcon => true;

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target != Owner || cardSource == null || Amount <= 0 || CombatManager.Instance.IsOverOrEnding)
			return;

		Creature? recipient = cardSource.Owner?.Creature is { IsDead: false } cardOwner
			? cardOwner
			: dealer is { IsPlayer: true, IsDead: false } playerDealer
				? playerDealer
				: null;
		if (recipient == null)
			return;

		Flash();
		await PowerCmd.Apply<PlatingPower>(choiceContext, recipient, Amount, Owner, null);
	}
}
