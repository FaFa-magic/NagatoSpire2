using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib;
using STS2RitsuLib.RunData;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

public sealed class NagatoChoiceHistoryData
{
	public int Count { get; set; }
}

public static class NagatoChoiceHistory
{
	private static PlayerRunSavedData<NagatoChoiceHistoryData> Data = null!;

	public static void Register() => Data ??= RitsuLibFramework.GetRunSavedDataStore(MainFile.ModId)
		.RegisterPerPlayer("choice-history", static () => new NagatoChoiceHistoryData());

	public static int GetTotal(Player player) => player.PlayerCombatState != null && player.RunState is RunState run &&
		Data.TryGet(run, player.NetId, out var data) ? data.Count : 0;

	internal static void Record(Player player) => Data.Modify(player,
		data => data.Count = (int)Math.Clamp((long)data.Count + 1, 0, 999999999));

	internal static void Clear(Player player)
	{
		if (player.RunState is RunState run)
			Data.Remove(run, player.NetId);
	}
}
