using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class SignalStrike()
	: NagatoAmbushCardModel(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, initialAmbushCount: 2)
{
	protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		.. base.CanonicalVars,
		new CalculationBaseVar(5m),
		new ExtraDamageVar(2m),
		new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => CountAmbushCards(card))
	];

	protected override Task OnPlayBeforeAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));
		return Task.CompletedTask;
	}

	protected override async Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Target is not { IsHittable: true } target)
			return;

		await DamageCmd.Attack(DynamicVars.CalculatedDamage)
			.FromCard(this, cardPlay)
			.Targeting(target)
			.WithHitFx("vfx/vfx_attack_slash")
			.Execute(choiceContext);
	}

	protected override void OnUpgrade() => DynamicVars.ExtraDamage.UpgradeValueBy(1m);

	private static int CountAmbushCards(CardModel source)
	{
		if (source.Owner?.PlayerCombatState is not { } state)
			return 0;

		return state.AllCards
			.Concat(NagatoLoadingPile.GetCards(source.Owner))
			.Distinct()
			.Count(card => card is NagatoAmbushCardModel || card.Keywords.Contains(NagatoKeywords.Ambush));
	}
}
