using HarmonyLib;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoMonsterWindupPatch : IPatchMethod
{
	public static string PatchId => "nagato_monster_windup";
	public static string Description => "Resolve Windup once per attack intent after the monster finishes its move";
	public static bool IsCritical => true;
	public static ModPatchTarget[] GetTargets() => [new(typeof(MonsterModel), nameof(MonsterModel.PerformMove))];

	[HarmonyPrefix]
	public static void Prefix(MonsterModel __instance, out int __state) =>
		__state = __instance.Creature.HasPower<WindupPower>()
			? __instance.NextMove.Intents.Count(intent => intent.IntentType is IntentType.Attack or IntentType.DeathBlow)
			: 0;

	[HarmonyPostfix]
	public static void Postfix(MonsterModel __instance, int __state, ref Task __result)
	{
		if (__state > 0)
			__result = AfterMove(__result, __instance, __state);
	}

	private static async Task AfterMove(Task move, MonsterModel monster, int attacks)
	{
		await move;
		await WindupPower.Trigger(new BlockingPlayerChoiceContext(), monster.Creature, attacks);
	}
}
