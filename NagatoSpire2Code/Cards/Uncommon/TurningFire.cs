using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class TurningFire() : NagatoCardModel(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
	public override bool GainsBlock => true;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new BlockVar(4m, ValueProp.Move),
		new DamageVar(4m, ValueProp.Move),
		new EnergyVar(1)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [EnergyHoverTip];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));
		if (CombatState is not { } combatState || Owner.PlayerCombatState is not { } state ||
			CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
			return;

		bool alreadyTargeted = CombatManager.Instance.History.CardPlaysStarted.Any(entry =>
			entry.CardPlay != cardPlay && entry.CardPlay.Card == this &&
			entry.CardPlay.Target == cardPlay.Target && entry.HappenedThisTurn(combatState));

		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
		if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || Owner.PlayerCombatState != state)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);
		if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || Owner.PlayerCombatState != state)
			return;

		EnergyCost.AddThisCombat(alreadyTargeted ? DynamicVars.Energy.IntValue : -DynamicVars.Energy.IntValue);
		InvokeEnergyCostChanged();
	}

	protected override CardLocation GetResultLocationForCardPlay()
	{
		var location = base.GetResultLocationForCardPlay();
		if (location.pileType == PileType.Discard)
			location.pileType = PileType.Hand;
		return location;
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Block.UpgradeValueBy(2m);
		DynamicVars.Damage.UpgradeValueBy(2m);
	}
}
