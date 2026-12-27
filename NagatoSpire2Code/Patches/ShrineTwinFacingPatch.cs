using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Encounters;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class ShrineTwinFacingPatch : IPatchMethod
{
    public static string PatchId => "nagato_shrine_twin_facing";
    public static string Description => "Resolve the shrine twins' reactions after a player changes facing";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(SurroundedPower), "FaceDirection", [typeof(SurroundedPower.Direction)])];

    [HarmonyPostfix]
    public static void Postfix(SurroundedPower __instance, ref Task __result)
    {
        if (__instance.Owner.IsPlayer && __instance.Owner.CombatState?.Encounter is ShrineGuardElite)
            __result = AfterTurn(__result, __instance);
    }

    private static async Task AfterTurn(Task turn, SurroundedPower surrounded)
    {
        await turn;
        var player = surrounded.Owner;
        if (player.IsDead || player.CombatState == null)
            return;

        var twin = player.CombatState.Enemies.FirstOrDefault(enemy =>
            enemy.IsAlive && enemy.Monster is ShrineTwin { IsDizzy: false } &&
            (surrounded.Facing == SurroundedPower.Direction.Left
                ? enemy.HasPower<BackAttackLeftPower>()
                : enemy.HasPower<BackAttackRightPower>()));
        if (twin?.GetPower<ShrineTwinPower>() is { } power)
            await power.OnFaced(player);
    }
}
