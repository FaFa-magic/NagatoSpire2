using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using NagatoSpire2.NagatoSpire2Code.Cards;
using NagatoSpire2.NagatoSpire2Code.Configs;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

/// <summary>
/// Keeps Nagato's custom chrome un-tinted and selects type-plaque artwork by rarity,
/// including one shared ivory plaque for all Ancient card types. The base game assigns
/// CardModel.BannerMaterial to these nodes, so corrections run after visual refreshes.
/// Aligns the outer frame, portrait rails and overhanging banner as one ordinary torii frame.
/// Leaves highlight sizing and animations entirely to the base game.
/// Only active for Frame 1 (Torii); Frames 2 and 3 use standard Janus-style asset replacement.
/// </summary>
[HarmonyAfter("com.ritsukage.sts2-RitsuLib.framework-content-assets")]
internal sealed class NagatoCardChromePatch : IPatchMethod
{
	private const string CardFramesPathPrefix =
		"res://NagatoSpire2/images/card_frames/";
	private const string PlaquePathPrefix =
		"res://NagatoSpire2/images/card_frames/nagato_type_plaque_";

	private static readonly ConditionalWeakTable<NinePatchRect, OriginalPlaqueState> OriginalPlaques = new();
	private static readonly ConditionalWeakTable<TextureRect, OriginalTextureLayout> OriginalLayouts = new();
	private static readonly ConditionalWeakTable<NCard, AppliedFrameMode> AppliedModes = new();
	private static readonly Dictionary<string, Texture2D?> CustomPlaqueCache = new(StringComparer.Ordinal);
	private static readonly Action<NCard>? RefreshCardPortrait =
		AccessTools.Method(typeof(NCard), "UpdatePortrait") is { } method
			? AccessTools.MethodDelegate<Action<NCard>>(method)
			: null;
	// Fit chrome around the unchanged official 250x190 portrait, not vice versa.
	private const float ToriiAttackPortraitBorderWidthScale = 1.040f;
	private const float ToriiSkillPortraitBorderWidthScale = 1.045f;
	private const float ToriiPowerPortraitBorderWidthScale = 1.045f;
	// A small silhouette trim; keep the portrait, rails and description area unchanged.
	private const float ToriiAttackFrameWidthScale = 1.051f;
	private const float ToriiSkillFrameWidthScale = 1.100f;
	private const float ToriiPowerFrameWidthScale = 1.081f;
	private const float ToriiBannerWidthScale = 1.109f;
	private const float ToriiBannerHeightScale = 1.12f;

	private static Texture2D? _commonPlaque;
	private static Texture2D? _uncommonPlaque;
	private static Texture2D? _rarePlaque;
	private static Texture2D? _ancientPlaque;

	public static string PatchId => "nagato_card_chrome_refresh";
	public static string Description => "Decouple Nagato chrome and select type plaques by rarity";

	public static ModPatchTarget[] GetTargets() =>
	[
		PatchTarget.Method<NCard>("Reload"),
		PatchTarget.Method<NCard>("UpdatePortrait"),
		PatchTarget.Method<NCard>("UpdateVisuals")
	];

	[HarmonyPostfix]
	private static void Postfix(NCard __instance, MethodBase __originalMethod)
	{
		if (__originalMethod.Name == "UpdatePortrait")
			FleetRegisterGlint.Refresh(__instance);

		if (__instance.Model is NagatoCardModel nagatoModel)
		{
			if (nagatoModel.UsesDedicatedCardChrome)
			{
				AppliedModes.Remove(__instance);
				UpdateToriiLayout(__instance, useToriiChrome: false);
				ApplyDedicatedChrome(__instance, nagatoModel);
				return;
			}

			var currentMode = NagatoConfigPage.CardFrameBinding.Read();
			if (__originalMethod.Name == "UpdateVisuals")
			{
				if (__instance.IsNodeReady() &&
					RefreshCardPortrait != null &&
					AppliedModes.TryGetValue(__instance, out AppliedFrameMode? applied) &&
					applied.Mode != currentMode)
				{
					applied.Mode = currentMode;
					RefreshCardPortrait(__instance);
					return;
				}
			}
			else
			{
				AppliedModes.GetValue(__instance, _ => new AppliedFrameMode(currentMode)).Mode = currentMode;
			}

			bool useToriiChrome = currentMode == NagatoCardFrameMode.卡框一;
			UpdateToriiLayout(__instance, useToriiChrome);

			NinePatchRect? typePlaque = __instance.GetNodeOrNull<NinePatchRect>("%TypePlaque");
			if (!useToriiChrome)
			{
				RestoreChromeIfNeeded(__instance, nagatoModel, typePlaque);
				return;
			}

			RestoreUnfilteredMaterial(__instance.GetNodeOrNull<TextureRect>("%Frame"), nagatoModel.FrameMaterial);

			// Ancient cards have separate border/banner nodes; only their type plaque
			// is customized here. Leave the established Ancient frame binding intact.
			if (nagatoModel.Rarity != CardRarity.Ancient)
			{
				TextureRect? portraitBorder = __instance.GetNodeOrNull<TextureRect>("%PortraitBorder");
				TextureRect? titleBanner = __instance.GetNodeOrNull<TextureRect>("%TitleBanner");

				if (portraitBorder != null)
				{
					portraitBorder.UseParentMaterial = false;
					portraitBorder.Material = NagatoCardModel.UnfilteredChromeMaterial;
				}

				if (titleBanner != null)
				{
					titleBanner.UseParentMaterial = false;
					titleBanner.Material = NagatoCardModel.UnfilteredChromeMaterial;
				}
			}

			if (typePlaque == null)
				return;

			OriginalPlaques.GetValue(typePlaque, static plaque => new OriginalPlaqueState(plaque));
			Texture2D? texture = LoadPlaque(nagatoModel.Rarity);
			if (texture != null)
				typePlaque.Texture = texture;

			typePlaque.UseParentMaterial = false;
			typePlaque.Material = NagatoCardModel.UnfilteredChromeMaterial;
			return;
		}

		AppliedModes.Remove(__instance);
		UpdateToriiLayout(__instance, useToriiChrome: false);
		RestoreChromeIfNeeded(__instance, __instance.Model, __instance.GetNodeOrNull<NinePatchRect>("%TypePlaque"));
	}

	private static void UpdateToriiLayout(NCard card, bool useToriiChrome)
	{
		bool useToriiLayout = useToriiChrome && card.Model is NagatoCardModel model && model.Rarity != CardRarity.Ancient &&
			model.Type is CardType.Attack or CardType.Skill or CardType.Power;
		float portraitBorderWidthScale = card.Model?.Type switch
		{
			CardType.Attack => ToriiAttackPortraitBorderWidthScale,
			CardType.Skill => ToriiSkillPortraitBorderWidthScale,
			CardType.Power => ToriiPowerPortraitBorderWidthScale,
			_ => 1f
		};
		float frameWidthScale = card.Model?.Type switch
		{
			CardType.Attack => ToriiAttackFrameWidthScale,
			CardType.Skill => ToriiSkillFrameWidthScale,
			CardType.Power => ToriiPowerFrameWidthScale,
			_ => 1f
		};
		// Release the former 1.10 portrait zoom. The base game owns the portrait's
		// rectangle, aspect-preserving stretch mode, scale and position unchanged.
		ApplyNodeLayout(card, "%Portrait", false, Vector2.One);
		ApplyNodeLayout(card, "%PortraitBorder", useToriiLayout, new Vector2(portraitBorderWidthScale, 1f));
		ApplyNodeLayout(card, "%Frame", useToriiLayout, new Vector2(frameWidthScale, 1f));
		ApplyNodeLayout(card, "%TitleBanner", useToriiLayout,
			new Vector2(ToriiBannerWidthScale, ToriiBannerHeightScale));
	}

	private static void ApplyNodeLayout(NCard card, string path, bool useToriiLayout, Vector2 factor)
	{
		TextureRect? node = card.GetNodeOrNull<TextureRect>(path);
		if (node == null)
			return;

		if (!useToriiLayout)
		{
			if (OriginalLayouts.TryGetValue(node, out OriginalTextureLayout? original))
			{
				original.Apply(node, Vector2.One);
				OriginalLayouts.Remove(node);
			}
			return;
		}

		// Existing TextureRects only: no additional render pass, texture, shader or overlay.
		OriginalLayouts.GetValue(node, static texture => new OriginalTextureLayout(texture)).Apply(node, factor);
	}

	private static Texture2D? LoadPlaque(CardRarity rarity)
	{
		return rarity switch
		{
			CardRarity.Ancient =>
				LoadTexture(ref _ancientPlaque, $"{PlaquePathPrefix}ancient.png"),
			CardRarity.Basic or CardRarity.Common =>
				LoadTexture(ref _commonPlaque, $"{PlaquePathPrefix}common.png"),
			CardRarity.Rare =>
				LoadTexture(ref _rarePlaque, $"{PlaquePathPrefix}rare.png"),
			_ => LoadTexture(ref _uncommonPlaque, $"{PlaquePathPrefix}uncommon.png")
		};
	}

	private static Texture2D? LoadTexture(ref Texture2D? texture, string path)
	{
		if (texture == null || !GodotObject.IsInstanceValid(texture))
		{
			texture = ResourceLoader.Load<Texture2D>(
				path,
				null,
				ResourceLoader.CacheMode.Reuse);
		}

		return texture;
	}

	private static void ApplyDedicatedChrome(NCard card, NagatoCardModel model)
	{
		ApplyUnfilteredMaterial(card.GetNodeOrNull<TextureRect>("%Frame"));
		ApplyUnfilteredMaterial(card.GetNodeOrNull<TextureRect>("%PortraitBorder"));
		ApplyUnfilteredMaterial(card.GetNodeOrNull<TextureRect>("%TitleBanner"));

		NinePatchRect? typePlaque = card.GetNodeOrNull<NinePatchRect>("%TypePlaque");
		if (typePlaque == null)
			return;

		if (model.CustomTypePlaquePath is { Length: > 0 } plaquePath)
		{
			OriginalPlaques.GetValue(typePlaque, static plaque => new OriginalPlaqueState(plaque));
			Texture2D? texture = LoadCachedTexture(plaquePath);
			if (texture != null)
				typePlaque.Texture = texture;

			ApplyUnfilteredMaterial(typePlaque);
		}
		else
		{
			RestoreChromeIfNeeded(card, model, typePlaque);
		}
	}

	private static void ApplyUnfilteredMaterial(CanvasItem? node)
	{
		if (node == null)
			return;

		node.UseParentMaterial = false;
		node.Material = NagatoCardModel.UnfilteredChromeMaterial;
	}

	private static Texture2D? LoadCachedTexture(string path)
	{
		if (CustomPlaqueCache.TryGetValue(path, out Texture2D? cached) &&
			cached != null && GodotObject.IsInstanceValid(cached))
			return cached;

		Texture2D? loaded = ResourceLoader.Load<Texture2D>(
			path,
			null,
			ResourceLoader.CacheMode.Reuse);
		CustomPlaqueCache[path] = loaded;
		return loaded;
	}

	private static void RestoreChromeIfNeeded(NCard card, CardModel? model, NinePatchRect? typePlaque)
	{
		RestoreUnfilteredMaterial(card.GetNodeOrNull<TextureRect>("%Frame"), model?.FrameMaterial);
		Material? bannerMaterial = model?.BannerMaterial;
		RestoreUnfilteredMaterial(card.GetNodeOrNull<TextureRect>("%PortraitBorder"), bannerMaterial);
		RestoreUnfilteredMaterial(card.GetNodeOrNull<TextureRect>("%TitleBanner"), bannerMaterial);

		if (typePlaque == null)
			return;

		if (OriginalPlaques.TryGetValue(typePlaque, out OriginalPlaqueState? original))
		{
			if (typePlaque.Texture?.ResourcePath.StartsWith(CardFramesPathPrefix, StringComparison.Ordinal) == true)
				typePlaque.Texture = original.Texture;

			if (typePlaque.Material == NagatoCardModel.UnfilteredChromeMaterial)
			{
				typePlaque.UseParentMaterial = original.UseParentMaterial;
				typePlaque.Material = bannerMaterial ?? original.Material;
			}
		}
		else if (typePlaque.Material == NagatoCardModel.UnfilteredChromeMaterial)
		{
			typePlaque.Material = bannerMaterial;
		}
	}

	private static void RestoreUnfilteredMaterial(CanvasItem? node, Material? fallbackMaterial)
	{
		if (node != null && node.Material == NagatoCardModel.UnfilteredChromeMaterial)
			node.Material = fallbackMaterial;
	}

	private sealed class AppliedFrameMode(NagatoCardFrameMode mode)
	{
		public NagatoCardFrameMode Mode { get; set; } = mode;
	}

	private sealed class OriginalPlaqueState(NinePatchRect plaque)
	{
		public Texture2D? Texture { get; } = plaque.Texture;
		public Material? Material { get; } = plaque.Material;
		public bool UseParentMaterial { get; } = plaque.UseParentMaterial;
	}

	private sealed class OriginalTextureLayout(TextureRect node)
	{
		private readonly float _left = node.OffsetLeft;
		private readonly float _top = node.OffsetTop;
		private readonly float _right = node.OffsetRight;
		private readonly float _bottom = node.OffsetBottom;
		private readonly Vector2 _scale = node.Scale;
		private readonly Vector2 _centerFromPivot = node.Size * 0.5f - node.PivotOffset;

		public void Apply(TextureRect node, Vector2 factor)
		{
			// Derive from the captured layout every refresh; never accumulate scaling on pooled cards.
			Vector2 scale = _scale * factor;
			Vector2 shift = (_centerFromPivot * (_scale - scale)).Rotated(node.Rotation);
			node.Scale = scale;
			node.OffsetLeft = _left + shift.X;
			node.OffsetRight = _right + shift.X;
			node.OffsetTop = _top + shift.Y;
			node.OffsetBottom = _bottom + shift.Y;
		}
	}
}
