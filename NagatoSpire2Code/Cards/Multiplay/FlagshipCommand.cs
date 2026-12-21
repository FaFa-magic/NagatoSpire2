using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Powers;
using NagatoSpire2.NagatoSpire2Code.Rewards;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Multiplay;

public sealed class FlagshipCommand() : NagatoCardModel(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
	public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
	protected override IEnumerable<string> ExtraRunAssetPaths => [.. base.ExtraRunAssetPaths, CardUpgradeReward.FlagshipIconPath];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(10m, ValueProp.Move),
		new MaxHpVar(3m)
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		int before = cardPlay.Target.GetPowerAmount<FlagshipCommandPower>();
		var power = await PowerCmd.Apply<FlagshipCommandPower>(choiceContext, cardPlay.Target, 1m, Owner.Creature, this);
		if (power != null)
		{
			int added = Math.Max(power.Amount - before, 0);
			if (added > 0)
				power.MaxHpBonus += added * DynamicVars.MaxHp.IntValue;
		}

		if (CombatManager.Instance.IsOverOrEnding || !cardPlay.Target.IsHittable)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(3m);
		DynamicVars.MaxHp.UpgradeValueBy(1m);
	}
}
