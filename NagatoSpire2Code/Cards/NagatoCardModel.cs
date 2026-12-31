using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Configs;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards;

[RegisterCard(typeof(NagatoCardPool), Inherit = true)]
public abstract class NagatoCardModel : ModCardTemplate
{
	private const string PortraitBorderPathPrefix =
		"res://NagatoSpire2/images/card_frames/nagato_portrait_border_";

	internal static readonly Material UnfilteredChromeMaterial = new CanvasItemMaterial
	{
		LightMode = CanvasItemMaterial.LightModeEnum.Unshaded
	};

	internal static bool IsToriiFrameMode =>
		NagatoConfigPage.CardFrameBinding.Read() == NagatoCardFrameMode.卡框一;

	internal virtual bool UsesDedicatedCardChrome => false;

	internal virtual string? CustomTypePlaquePath => null;

	protected override IEnumerable<string> ExtraRunAssetPaths =>
		[.. base.ExtraRunAssetPaths, NNagatoCardVfx.ShaderPath, NNagatoCardVfx.InkShaderPath];

	public override Task BeforeAttack(AttackCommand command)
	{
		if (command.ModelSource == this)
			NNagatoCardVfx.Attach(command);
		return base.BeforeAttack(command);
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card == this)
			NNagatoCardVfx.Cast(this);
		return base.BeforeCardPlayed(cardPlay);
	}

	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
		Creature? applier, CardModel? cardSource)
	{
		if (cardSource == this && amount > 0)
			NNagatoCardVfx.Empower(power, this);
		return base.AfterPowerAmountChanged(choiceContext, power, amount, applier, cardSource);
	}

	protected CardAssetProfile CreateOrdnanceAssetProfile(string typeSuffix) => new(
		PortraitPath: $"res://NagatoSpire2/images/cards/{GetType().Name}.png",
		FramePath: $"res://NagatoSpire2/images/card_frames/ordnance_{typeSuffix}.png",
		FrameMaterial: UnfilteredChromeMaterial,
		BannerTexturePath: "res://NagatoSpire2/images/card_frames/ordnance_banner.png",
		BannerMaterial: UnfilteredChromeMaterial,
		PortraitBorderPath: $"res://NagatoSpire2/images/card_frames/ordnance_portrait_border_{typeSuffix}.png",
		PortraitBorderMaterial: UnfilteredChromeMaterial);

	protected NagatoCardModel(
		int energyCost,
		CardType type,
		CardRarity rarity,
		TargetType targetType,
		bool shouldShowInCardLibrary = true)
		: base(energyCost, type, rarity, targetType, shouldShowInCardLibrary)
	{
	}

	public override CardAssetProfile AssetProfile
	{
		get
		{
			var frameMode = NagatoConfigPage.CardFrameBinding.Read();
			if (frameMode == NagatoCardFrameMode.卡框一)
			{
				return new(
					PortraitPath: $"res://NagatoSpire2/images/cards/{GetType().Name}.png",
					BannerTexturePath: ResolveBannerTexturePath(),
					BannerMaterial: UnfilteredChromeMaterial,
					PortraitBorderPath: ResolvePortraitBorderPath(),
					PortraitBorderMaterial: UnfilteredChromeMaterial,
					AncientBannerPath: "res://NagatoSpire2/images/card_frames/nagato_ancient_Banner.png",
					AncientBorderPath: "res://NagatoSpire2/images/card_frames/nagato_ancient.png",
					AncientBorderMaterialPath: "res://NagatoSpire2/materials/cards/nagato_ancient_border_opaque.tres",
					FramePath: Type switch
					{
						CardType.Attack => "res://NagatoSpire2/images/card_frames/nagato_attack.png",
						CardType.Skill => "res://NagatoSpire2/images/card_frames/nagato_skill.png",
						CardType.Power => "res://NagatoSpire2/images/card_frames/nagato_power.png",
						_ => ""
					}
				);
			}

			string suffix = frameMode == NagatoCardFrameMode.卡框二 ? "2" : "3";
			return new(
				PortraitPath: $"res://NagatoSpire2/images/cards/{GetType().Name}.png",
				BannerTexturePath: "res://NagatoSpire2/images/card_frames/nagato_ancient_Banner.png",
				AncientBannerPath: "res://NagatoSpire2/images/card_frames/nagato_ancient_Banner.png",
				AncientBorderPath: "res://NagatoSpire2/images/card_frames/nagato_ancient.png",
				AncientBorderMaterialPath: "res://NagatoSpire2/materials/cards/nagato_ancient_border_opaque.tres",
				FramePath: Type switch
				{
					CardType.Attack => $"res://NagatoSpire2/images/card_frames/nagato_attack_{suffix}.png",
					CardType.Skill => $"res://NagatoSpire2/images/card_frames/nagato_skill_{suffix}.png",
					CardType.Power => $"res://NagatoSpire2/images/card_frames/nagato_power_{suffix}.png",
					_ => ""
				}
			);
		}
	}

	private string ResolveBannerTexturePath() => Rarity switch
	{
		CardRarity.Basic or CardRarity.Common =>
			"res://NagatoSpire2/images/card_frames/nagato_Banner_common.png",
		CardRarity.Rare => "res://NagatoSpire2/images/card_frames/nagato_Banner_rare.png",
		_ => "res://NagatoSpire2/images/card_frames/nagato_Banner.png"
	};

	private string? ResolvePortraitBorderPath()
	{
		if (Rarity == CardRarity.Ancient)
			return null;

		string? typeSuffix = Type switch
		{
			CardType.Attack => "attack",
			CardType.Skill => "skill",
			CardType.Power => "power",
			_ => null
		};

		if (typeSuffix == null)
			return null;

		string rarityPrefix = Rarity switch
		{
			CardRarity.Basic or CardRarity.Common => "common_",
			CardRarity.Rare => "rare_",
			_ => ""
		};

		return $"{PortraitBorderPathPrefix}{rarityPrefix}{typeSuffix}.png";
	}
}
