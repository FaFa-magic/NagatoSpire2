using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Afflictions;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class ReturnToBloom() : NagatoCardModel(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => HoverTipFactory.FromAffliction<Sealed>();

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state || CombatManager.Instance.IsOverOrEnding)
			return;

		CardPile exhaust = state.ExhaustPile;
		var selected = (await CardSelectCmd.FromCombatPile(
			choiceContext,
			exhaust,
			Owner,
			new CardSelectorPrefs(SelectionScreenPrompt, 1),
			card => card.Affliction is Sealed)).FirstOrDefault();

		if (CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead || Owner.PlayerCombatState != state)
			return;

		if (selected?.Pile == exhaust)
			await CardPileCmd.Add(selected, PileType.Draw, CardPilePosition.Top);
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
