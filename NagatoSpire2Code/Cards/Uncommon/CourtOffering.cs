using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class CourtOffering() : NagatoAmbushCardModel(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		.. base.CanonicalKeywords,
		NagatoKeywords.Choice
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		.. base.CanonicalVars,
		new DamageVar(6m, ValueProp.Move)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromCard<CourtOfferingAttack>(IsUpgraded),
		HoverTipFactory.FromCard<PlatingInvocation>()
	];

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
		if (CombatState is not { } combat)
			return;

		var attack = combat.CreateCard<CourtOfferingAttack>(Owner);
		attack.SourceCard = this;
		attack.SourcePlay = cardPlay;
		if (IsUpgraded)
			CardCmd.Upgrade(attack);

		CardModel[] options =
		[
			attack,
			combat.CreateCard<PlatingInvocation>(Owner)
		];

		await NagatoChoiceCmd.Choose(choiceContext, Owner, options);
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
