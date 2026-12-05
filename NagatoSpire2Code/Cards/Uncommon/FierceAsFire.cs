using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class FierceAsFire() : NagatoCardModel(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(11m, ValueProp.Move),
		new EnergyVar(1)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [EnergyHoverTip];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState == null)
			return;

		var attack = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(CombatState)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);

		int count = attack.Results
			.SelectMany(results => results)
			.Select(result => result.Receiver)
			.Where(creature => creature.Side == CombatSide.Enemy)
			.Distinct()
			.Count();

		for (int i = 0; i < count && !CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead; i++)
			await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4m);
}
