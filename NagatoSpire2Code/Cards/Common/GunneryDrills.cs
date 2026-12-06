using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class GunneryDrills()
	: NagatoAmbushCardModel(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, initialAmbushCount: 0)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		.. base.CanonicalKeywords,
		NagatoKeywords.Choice
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		.. base.CanonicalVars,
		new DamageVar(4m, ValueProp.Move),
		new IntVar("Hits", 4)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromCard<GunneryDrillsDamage>(),
		HoverTipFactory.FromCard<GunneryDrillsHits>()
	];

	protected override async Task OnPlayBeforeAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.WithHitCount(DynamicVars["Hits"].IntValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);
	}

	protected override async Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat)
			return;

		var damageOption = combat.CreateCard<GunneryDrillsDamage>(Owner);
		damageOption.SourceCard = this;
		var hitsOption = combat.CreateCard<GunneryDrillsHits>(Owner);
		hitsOption.SourceCard = this;

		CardModel[] options =
		[
			damageOption,
			hitsOption
		];

		await NagatoChoiceCmd.Choose(choiceContext, Owner, options);
	}

	protected override void OnUpgrade() => DynamicVars["Ambush"].UpgradeValueBy(1m);
}
