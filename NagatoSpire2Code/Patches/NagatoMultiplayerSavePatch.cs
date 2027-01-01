#if !STS2_111
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoMultiplayerSavePatch : IPatchMethod
{
	public static string PatchId => "nagato_multiplayer_custom_run_save";
	public static string Description => "Preserve Nagato's custom run mode when the host canonicalizes a multiplayer save";
	public static bool IsCritical => true;
	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(RunManager), nameof(RunManager.CanonicalizeSave), [typeof(SerializableRun), typeof(ulong)])];

	[HarmonyPostfix]
	public static void Postfix(SerializableRun save, SerializableRun __result)
	{
		if (save.IsCustomGame && save.Players.Any(player => player.CharacterId == ModelDb.GetId<NagatoCharacter>()))
			__result.IsCustomGame = true;
	}
}
#endif
