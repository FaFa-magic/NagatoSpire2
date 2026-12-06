using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ShellTailPower : NagatoPowerModel, ITemporaryPower
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override bool UsesPackedIcon => true;

	public AbstractModel OriginModel => ModelDb.Card<ShellTail>();

	public PowerModel InternallyAppliedPower => ModelDb.Power<ShellTailPower>();

	public override decimal ModifyDamageMultiplicative(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay) =>
		cardSource != null && (dealer == Owner || dealer != null && Owner.Pets.Contains(dealer))
			? 1m + Amount / 100m
			: 1m;

	public override Task AfterSideTurnEnd(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IEnumerable<Creature> participants) =>
		participants.Contains(Owner) ? PowerCmd.Remove(this) : Task.CompletedTask;
}
