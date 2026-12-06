using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class ForgeKagura() : NagatoCardModel(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
	public override bool GainsBlock => true;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(5m, ValueProp.Move),
		new BlockVar(3m, ValueProp.Move)
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		var state = Owner.PlayerCombatState;
		var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_slash")
			.Execute(choiceContext);

		int damageDealt = attack.Results
			.SelectMany(results => results)
			.Sum(result => result.TotalDamage + result.OverkillDamage);
		if (damageDealt > 0)
			DynamicVars.Block.BaseValue = Math.Min(999999999m, DynamicVars.Block.BaseValue + damageDealt);

		if (state == null
			|| Owner.PlayerCombatState != state
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
			return;

		decimal blockGained = await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
		if (blockGained > 0m)
			DynamicVars.Damage.BaseValue = Math.Min(999999999m, DynamicVars.Damage.BaseValue + blockGained);
	}

	protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
