using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class MoveAsThunder() : NagatoCardModel(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RepeatVar(3),
		new CalculationBaseVar(0m),
		new ExtraDamageVar(1m),
		new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => card.Owner.Creature.Block)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromPower<WindupPower>()
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat)
			return;

		int triggers = DynamicVars.Repeat.IntValue;
		await NagatoPlatingCmd.Trigger(choiceContext, Owner, triggers);
		await WindupPower.Trigger(choiceContext, Owner.Creature, triggers);

		if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead && CombatState == combat)
			await DamageCmd.Attack(DynamicVars.CalculatedDamage)
				.FromCard(this, cardPlay)
				.TargetingAllOpponents(combat)
				.WithHitFx("vfx/vfx_attack_blunt")
				.Execute(choiceContext);
	}

	protected override void OnUpgrade() => DynamicVars.Repeat.UpgradeValueBy(1m);
}
