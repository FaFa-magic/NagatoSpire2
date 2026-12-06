using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class SacredGroveStrike()
	: NagatoCardModel(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy)
{
	protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(2m, ValueProp.Move),
		new CalculationBaseVar(0m),
		new CalculationExtraVar(1m),
		new CalculatedHitCountVar("CalculatedHits").WithMultiplier((card, _) => CountUpgradableHandCards(card))
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combatState || Owner.PlayerCombatState is not { } state)
			return;

		int upgraded = 0;
		foreach (var card in state.Hand.Cards.ToArray())
		{
			if (card == this || card.Pile != state.Hand || !card.IsUpgradable)
				continue;

			CardCmd.Upgrade(card);
			upgraded++;
		}

		if (upgraded <= 0
			|| Owner.PlayerCombatState != state
			|| CombatState != combatState
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.WithHitCount(upgraded)
			.FromCard(this, cardPlay)
			.TargetingRandomOpponents(combatState)
			.WithHitFx("vfx/vfx_attack_slash")
			.Execute(choiceContext);
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1m);

	private static int CountUpgradableHandCards(CardModel source)
	{
		if (source.Owner?.PlayerCombatState is not { } state)
			return 0;

		return state.Hand.Cards.Count(card => card != source && card.IsUpgradable);
	}
}
