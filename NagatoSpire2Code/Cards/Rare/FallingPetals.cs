using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class FallingPetals()
	: NagatoAmbushCardModel(0, CardType.Attack, CardRarity.Rare, TargetType.RandomEnemy, initialAmbushCount: 1)
{
	protected override bool HasEnergyCostX => true;

	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		.. base.CanonicalKeywords,
		CardKeyword.Retain
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		.. base.CanonicalVars,
		new DamageVar(1m, ValueProp.Move),
		new IntVar("Hits", 1),
		new EnergyVar(1)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [EnergyHoverTip];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		NFallingPetalsVfx.ScenePath,
		NagatoFallingPetalsVfx.ImpactSoundPath
	];

	protected override async Task OnPlayWithAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay, int count)
	{
		var state = Owner.PlayerCombatState;
		int ambushEnergy = 0;

		for (int i = 0; i < count; i++)
		{
			if (state == null
				|| Owner.PlayerCombatState != state
				|| Owner.Creature.IsDead
				|| CombatManager.Instance.IsOverOrEnding)
				break;

			int beforeEnergy = state.Energy;
			await OnAmbush(choiceContext, cardPlay);
			if (Owner.PlayerCombatState == state)
				ambushEnergy += Math.Max(0, state.Energy - beforeEnergy);

			await NotifyAmbushTriggered(choiceContext, state);
		}

		if (state == null
			|| CombatState is not { } combatState
			|| Owner.PlayerCombatState != state
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
			return;

		int extraEnergy = Math.Min(ambushEnergy, state.Energy);
		if (extraEnergy > 0)
		{
			await PlayerCmd.LoseEnergy(extraEnergy, Owner);
			EnergyCost.CapturedXValue += extraEnergy;
		}

		if (Owner.PlayerCombatState != state
			|| CombatState != combatState
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
			return;

		int x = ResolveEnergyXValue();
		decimal damage = x + DynamicVars.Damage.BaseValue;
		Creature? visualTarget = null;

		await DamageCmd.Attack(damage)
			.WithHitCount(x + DynamicVars["Hits"].IntValue)
			.FromCard(this, cardPlay)
			.TargetingRandomOpponents(combatState)
			.WithHitVfxNode(target =>
			{
				visualTarget = target;
				return null;
			})
			.BeforeDamage(() => visualTarget == null
				? Task.CompletedTask
				: NagatoFallingPetalsVfx.Play(Owner.Creature, visualTarget, damage))
			.Execute(choiceContext);
	}

	protected override Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(1m);
		DynamicVars["Hits"].UpgradeValueBy(1m);
	}
}
