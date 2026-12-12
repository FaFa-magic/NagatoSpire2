using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class OperationVictory() : NagatoCardModel(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12m, ValueProp.Move)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<WindupPower>()];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		var state = Owner.PlayerCombatState;
		var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);
		if (state == null || Owner.PlayerCombatState != state ||
			Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		int amount = attack.Results
			.SelectMany(results => results)
			.Sum(result => result.TotalDamage + result.OverkillDamage) / 2;
		if (amount > 0)
			await PowerCmd.Apply<WindupPower>(choiceContext, Owner.Creature, amount, Owner.Creature, this);

		if (Owner.PlayerCombatState == state && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
			await WindupPower.Trigger(choiceContext, Owner.Creature, 1);
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}
