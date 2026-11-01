using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using NagatoSpire2.NagatoSpire2Code.Combat;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoBarrageHitTimingPatch : IPatchMethod
{
	public static string PatchId => "nagato_barrage_hit_timing";
	public static string Description => "Skip the native per-damage presentation delay only inside Sakura barrage hits";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(Cmd), nameof(Cmd.CustomScaledWait), [typeof(float), typeof(float), typeof(bool), typeof(CancellationToken)])
	];

	[HarmonyPrefix]
	public static bool Prefix(float fastSeconds, float standardSeconds, bool ignoreCombatEnd, CancellationToken cancellationToken, ref Task __result)
	{
		if (cancellationToken.IsCancellationRequested || !NagatoBarrageTiming.SkipDamageWait(fastSeconds, standardSeconds, ignoreCombatEnd))
			return true;
		__result = Task.CompletedTask;
		return false;
	}
}
