using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

internal static class NagatoSpeechBubbleState
{
	internal static readonly StringName CustomBubbleMeta = new("nagato_custom_speech_bubble");
}

public sealed class NagatoSpeechBubbleCreatePatch : IPatchMethod
{
	public static string PatchId => "nagato_speech_bubble_create";
	public static string Description => "Tag combat/Architect speech bubbles spoken by Nagato for custom sakura bubble styling";
	public static bool IsCritical => false;

	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(NSpeechBubbleVfx), nameof(NSpeechBubbleVfx.Create),
			[typeof(string), typeof(Creature), typeof(double), typeof(VfxColor)])
	];

	[HarmonyPostfix]
	public static void Postfix(Creature speaker, NSpeechBubbleVfx? __result)
	{
		if (__result == null || speaker?.Player?.Character is not NagatoCharacter)
			return;

		__result.SetMeta(NagatoSpeechBubbleState.CustomBubbleMeta, true);
	}
}

public sealed class NagatoSpeechBubbleStylePatch : IPatchMethod
{
	public static string PatchId => "nagato_speech_bubble_style";
	public static string Description => "Apply Nagato's custom sakura painterly speech bubble texture and readable text insets";
	public static bool IsCritical => false;

	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(NSpeechBubbleVfx), nameof(NSpeechBubbleVfx._Ready))
	];

	[HarmonyPostfix]
	public static void Postfix(
		NSpeechBubbleVfx __instance,
		Sprite2D? ____bubble,
		Sprite2D? ____shadow,
		MegaRichTextLabel? ____label)
	{
		if (!__instance.HasMeta(NagatoSpeechBubbleState.CustomBubbleMeta) ||
			____bubble == null ||
			!GodotObject.IsInstanceValid(____bubble) ||
			!ResourceLoader.Exists(NagatoCharacter.SpeechBubbleTexturePath))
			return;

		Texture2D? texture = ResourceLoader.Load<Texture2D>(NagatoCharacter.SpeechBubbleTexturePath);
		if (texture == null)
			return;

		// Bypass vanilla HSV recolor shader so the bespoke sakura-rose/champagne-gold palette renders as authored.
		____bubble.Material = null;
		____bubble.Texture = texture;
		if (____shadow != null && GodotObject.IsInstanceValid(____shadow))
			____shadow.Texture = texture;

		// Keep dialogue text comfortably inside the champagne-gold inner contour with crisp contrast.
		if (____label != null && GodotObject.IsInstanceValid(____label))
		{
			____label.OffsetLeft = -70f;
			____label.OffsetRight = 194f;
			____label.OffsetTop = -128f;
			____label.OffsetBottom = -6f;
			____label.AddThemeColorOverride("default_color", new Color("FFF9F4"));
			____label.AddThemeColorOverride("font_shadow_color", new Color(0.22f, 0.04f, 0.11f, 0.78f));
		}
	}
}
