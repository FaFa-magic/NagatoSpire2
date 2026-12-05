using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class OtherworldPact() : NagatoCardModel(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => HoverTipFactory.FromAffliction<Sealed>();

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		NSealedCardVfx.ScenePath
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state ||
			Owner.Creature.IsDead ||
			CombatManager.Instance.IsOverOrEnding)
			return;

		await CardPileCmd.ShuffleIfNecessary(choiceContext, Owner);
		if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		if (state.DrawPile.Cards.FirstOrDefault() is { } card && ModelDb.Affliction<Sealed>().CanAfflict(card))
			await CardCmd.Afflict<Sealed>(card, 1m);

		if (!CombatManager.Instance.IsOverOrEnding && !Owner.Creature.IsDead && Owner.PlayerCombatState == state)
			await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, Owner);
	}

	protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}
