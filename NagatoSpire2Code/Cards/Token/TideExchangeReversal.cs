using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using NagatoSpire2.NagatoSpire2Code.Cards.Uncommon;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class TideExchangeReversal() : NagatoChoiceOption(nameof(TideExchange))
{
	public override Task OnChosen(PlayerChoiceContext choiceContext)
	{
		if (Owner.PlayerCombatState?.DrawPile is not { Cards.Count: > 1 } draw)
			return Task.CompletedTask;

		for (int i = draw.Cards.Count - 2; i >= 0; i--)
			draw.MoveToBottomInternal(draw.Cards[i]);
		draw.InvokeContentsChanged();
		return Task.CompletedTask;
	}
}
