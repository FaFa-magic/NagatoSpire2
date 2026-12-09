using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class ReturnToBloom() : NagatoCardModel(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.IsAutoPlay || !cardPlay.IsFirstInSeries || CombatState is not { } combat)
			return;

		var previous = CombatManager.Instance.History.CardPlaysStarted
			.TakeWhile(entry => entry.CardPlay != cardPlay)
			.LastOrDefault(entry => entry.CardPlay.Player == Owner && entry.HappenedThisTurn(combat));
		if (previous?.CardPlay.Card is not { } card)
			return;

		if (card.Owner != Owner || card.HasBeenRemovedFromState || card.Pile is not { IsCombatPile: true, Type: not PileType.Play })
			card = card.CreateDupe(Owner);
		await CardCmd.AutoPlay(choiceContext, card, null);
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
