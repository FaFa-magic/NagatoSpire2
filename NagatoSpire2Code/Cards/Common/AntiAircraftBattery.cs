using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class AntiAircraftBattery() : NagatoSalvageCardModel(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, 5)
{
	protected override IEnumerable<DynamicVar> CanonicalVars =>
		[.. base.CanonicalVars, new DamageVar(1m, ValueProp.Move), new IntVar("Hits", 3), new PowerVar<StrengthPower>(1m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

	public override Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
		ValueProp props, Creature target, CardModel? cardSource) =>
		cardSource == this && dealer == Owner.Creature && result.TotalDamage > 0
			? PowerCmd.Apply<AntiAircraftBatteryPower>(choiceContext, Owner.Creature,
				DynamicVars.Strength.BaseValue, Owner.Creature, this) : Task.CompletedTask;

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));
		await DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(DynamicVars["Hits"].IntValue)
			.FromCard(this, cardPlay).Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
	}

	protected override void OnUpgrade() => DynamicVars["Hits"].UpgradeValueBy(1m);
}
