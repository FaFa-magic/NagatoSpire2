using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

internal sealed class NagatoChoiceDescriptionPatch : IPatchMethod
{
	public static string PatchId => "nagato_choice_description";
	public static string Description => "Render Nagato choice descriptions with a left-hand seal";
	public static bool IsCritical => false;

	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(MegaRichTextLabel), nameof(MegaRichTextLabel.SetTextAutoSize), [typeof(string)])
	];

	[HarmonyPostfix]
	public static void Postfix(MegaRichTextLabel __instance, string text)
	{
		NNagatoChoiceDescription.Refresh(__instance, text, __instance.MinFontSize, __instance.MaxFontSize);
	}
}
