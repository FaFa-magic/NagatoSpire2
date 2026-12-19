using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class SympatheticDetonation() : NagatoCardModel(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(9m, ValueProp.Move),
		new PowerVar<SympatheticDetonationPower>(2m)
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);

		if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || !cardPlay.Target.IsHittable)
			return;

		await PowerCmd.Apply<SympatheticDetonationPower>(choiceContext, cardPlay.Target,
			DynamicVars["SympatheticDetonationPower"].BaseValue, Owner.Creature, this);
	}

	protected override void OnUpgrade() => DynamicVars["SympatheticDetonationPower"].UpgradeValueBy(1m);
}
