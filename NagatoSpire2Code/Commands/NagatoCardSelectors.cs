using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace NagatoSpire2.NagatoSpire2Code.Commands;

internal static class NagatoCardSelectors
{
#if STS2_111
	internal static ICardSelector? For(Player player) => CardSelectCmd.Selector;
	internal static ICardSelector? Local => CardSelectCmd.LocalSelector;
#else
	internal static ICardSelector? For(Player player) => RunManager.Instance.CardSelectorStack.GetSelector(player);
	internal static ICardSelector? Local => RunManager.Instance.CardSelectorStack.LocalSelector;
#endif

	internal static void UndoEndTurnIfNecessary(Player player)
	{
		if (player.Creature.CombatState?.CurrentSide != CombatSide.Player || !CombatManager.Instance.IsPlayerReadyToEndTurn(player))
			return;
#if STS2_111
		CombatManager.Instance.UndoReadyToEndTurn(player);
#else
		CombatManager.Instance.TryUndoReadyToEndTurn(player);
#endif
	}
}
