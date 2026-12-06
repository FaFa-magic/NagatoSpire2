using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using NagatoSpire2.NagatoSpire2Code.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

public sealed class TideExchange() : NagatoCardModel(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromKeyword(NagatoKeywords.Readiness),
		NagatoHoverTips.Loading
	];

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.PlayerCombatState is not { } state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return Task.CompletedTask;

		foreach (var card in state.Hand.Cards.ToArray())
		{
			if (card == this || card.Pile != state.Hand || card.HasBeenRemovedFromState)
				continue;

			if (!card.Keywords.Contains(NagatoKeywords.Readiness))
				CardCmd.ApplyKeyword(card, NagatoKeywords.Readiness);
		}

		return Task.CompletedTask;
	}

	protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);
}
