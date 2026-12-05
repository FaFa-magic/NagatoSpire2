using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class SacredGroveStrike()
	: NagatoAmbushCardModel(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
	protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		.. base.CanonicalVars,
		new DamageVar(7m, ValueProp.Move),
		new PowerVar<WeakPower>(1m)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<WeakPower>()];

	protected override async Task OnPlayBeforeAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_slash")
			.Execute(choiceContext);
	}

	protected override async Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Target is { IsHittable: true } target)
			await PowerCmd.Apply<WeakPower>(
				choiceContext,
				target,
				DynamicVars.Weak.BaseValue,
				Owner.Creature,
				this);
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
