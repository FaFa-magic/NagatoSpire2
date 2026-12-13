using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class ReincarnationsEnd() : NagatoCardModel(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state || state.DrawPile.IsEmpty || CombatManager.Instance.IsOverOrEnding)
			return;

		var target = (await CardSelectCmd.FromCombatPile(choiceContext, state.DrawPile, Owner,
			new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();
		if (target == null)
			return;

		bool drawn = false;
		void OnDrawn() => drawn = true;
		bool CanContinue() => !drawn && Owner.PlayerCombatState == state && !Owner.Creature.IsDead &&
			!CombatManager.Instance.IsOverOrEnding && target.Pile == state.DrawPile;

		target.Drawn += OnDrawn;
		try
		{
			while (CanContinue())
			{
				if (Owner.RunState.Rng.CombatCardSelection.NextItem(state.Hand.Cards) is { } discard)
					await CardCmd.Discard(choiceContext, discard);
				if (!CanContinue() || await CardPileCmd.Draw(choiceContext, Owner) == null)
					break;
			}
		}
		finally
		{
			target.Drawn -= OnDrawn;
		}
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
