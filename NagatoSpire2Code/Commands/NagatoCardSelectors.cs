using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.TestSupport;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

internal static class NagatoCardSelectors
{
	internal static ICardSelector? For(Player player) => GameApi.Current.SelectorFor(player);
	internal static ICardSelector? Local => GameApi.Current.LocalSelector;

	internal static void UndoEndTurnIfNecessary(Player player)
	{
		if (player.Creature.CombatState?.CurrentSide != CombatSide.Player || !CombatManager.Instance.IsPlayerReadyToEndTurn(player))
			return;
		GameApi.Current.UndoEndTurn(player);
	}
}
