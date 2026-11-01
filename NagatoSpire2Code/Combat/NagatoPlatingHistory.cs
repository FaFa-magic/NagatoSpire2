using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

public static class NagatoPlatingHistory
{
	private static readonly ConditionalWeakTable<PlayerCombatState, Counts> States = new();

	private sealed class Counts
	{
		public int Total;
		public int ThisTurn;
		public int TurnNumber;
		public int RoundNumber;
		public CombatSide Side;
	}

	public static int GetTotal(Player player) => player.PlayerCombatState is { } state &&
		States.TryGetValue(state, out var counts) ? counts.Total : 0;

	public static int GetThisTurn(Player player) => player.PlayerCombatState is { } state &&
		States.TryGetValue(state, out var counts) && IsCurrentTurn(player, counts) ? counts.ThisTurn : 0;

	internal static void Record(Player player)
	{
		if (player.PlayerCombatState is not { } state || player.Creature.CombatState is not { } combat)
			return;
		var counts = States.GetOrCreateValue(state);
		if (!IsCurrentTurn(player, counts))
		{
			counts.ThisTurn = 0;
			counts.TurnNumber = state.TurnNumber;
			counts.RoundNumber = combat.RoundNumber;
			counts.Side = combat.CurrentSide;
		}
		counts.Total = (int)Math.Min(int.MaxValue, counts.Total + 1L);
		counts.ThisTurn = (int)Math.Min(int.MaxValue, counts.ThisTurn + 1L);
	}

	private static bool IsCurrentTurn(Player player, Counts counts) =>
		player.PlayerCombatState?.TurnNumber == counts.TurnNumber &&
		player.Creature.CombatState is { } combat && combat.RoundNumber == counts.RoundNumber &&
		combat.CurrentSide == counts.Side;
}
