using MegaCrit.Sts2.Core.Combat;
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

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class BloodSakuraDance() : NagatoCardModel(0, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Choice];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7m, ValueProp.Move)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		.. ModelDb.Card<BloodSakuraDanceContinue>().RunAssetPaths,
		.. ModelDb.Card<BloodSakuraDanceExhaust>().RunAssetPaths
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		if (CombatState is not { } combat || Owner.PlayerCombatState is not { } state ||
			Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_slash")
			.Execute(choiceContext);

		if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		if (Pile?.Type == PileType.Play && cardPlay.ResultPile is PileType.Discard or PileType.Hand)
		{
			var position = cardPlay.ResultPile == PileType.Hand ? CardPilePosition.Top : CardPilePosition.Bottom;
			await CardPileCmd.Add(this, PileType.Hand, position);
		}

		var continueDance = combat.CreateCard<BloodSakuraDanceContinue>(Owner);
		continueDance.SourcePlay = cardPlay;

		var exhaust = combat.CreateCard<BloodSakuraDanceExhaust>(Owner);
		exhaust.SourceCard = this;

		await NagatoChoiceCmd.Choose(choiceContext, Owner, [continueDance, exhaust]);
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
