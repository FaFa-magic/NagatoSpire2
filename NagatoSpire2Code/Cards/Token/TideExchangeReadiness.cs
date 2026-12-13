using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;
using NagatoSpire2.NagatoSpire2Code.HoverTips;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class TideExchangeReadiness() : NagatoChoiceOption(nameof(TideExchange))
{
	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromKeyword(NagatoKeywords.Readiness), NagatoHoverTips.Loading];

	public override Task OnChosen(PlayerChoiceContext choiceContext)
	{
		if (Owner.PlayerCombatState is not { } state)
			return Task.CompletedTask;

		foreach (var card in state.Hand.Cards.ToArray())
		{
			if (card.Pile == state.Hand && !card.HasBeenRemovedFromState && !card.Keywords.Contains(NagatoKeywords.Readiness))
				CardCmd.ApplyKeyword(card, NagatoKeywords.Readiness);
		}

		return Task.CompletedTask;
	}
}
