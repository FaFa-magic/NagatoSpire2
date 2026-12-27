using Godot;
using NagatoSpire2.NagatoSpire2Code.Audio;
using NagatoSpire2.NagatoSpire2Code.Configs;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;
using STS2RitsuLib.Scaffolding.Godot;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;

namespace NagatoSpire2.NagatoSpire2Code.Characters;

[RegisterCharacter]
public class NagatoCharacter : ModCharacterTemplate<NagatoCardPool, NagatoRelicPool, NagatoPotionPool>
{
	public const string CharacterId = "Nagato";
	public const string CharacterColor = "Nagato_sakura";
	public const string SpeechBubbleTexturePath = "res://NagatoSpire2/images/vfx/nagato_speech_bubble.png";
	public virtual NagatoSkin CurrentSkin => NagatoSkin.Default;
	public NagatoSkinDefinition CurrentSkinDefinition => NagatoSkinManager.GetDefinition(CurrentSkin);

	public override CharacterGender Gender => CharacterGender.Feminine;
	public override int StartingHp => 80;
	public override int StartingGold => 99;

	public override Color NameColor => new("#9A72A1");
	public override Color EnergyLabelOutlineColor => new("#806018");
	public override Color MapDrawingColor => new("#FFB7C5");
	public override Color DialogueColor => new("#9A72A1");
	public override Color RemoteTargetingLineColor => new("#AAAAAA");
	public override Color RemoteTargetingLineOutline => Colors.Black;

	public override CharacterAssetProfile AssetProfile => CharacterAssetProfiles.Merge(
		CharacterAssetProfiles.Ironclad(),
		new(
			Scenes: new(
				VisualsPath: "res://NagatoSpire2/scenes/characters/Nagato.tscn",
				EnergyCounterPath: "res://NagatoSpire2/scenes/vfx/nagato_energy_counter.tscn",
				MerchantAnimPath: CurrentSkinDefinition.MerchantAnimPath,
				RestSiteAnimPath: CurrentSkinDefinition.RestSiteAnimPath
			),
			Ui: new(
				IconTexturePath: "res://NagatoSpire2/images/characters/character_icon_nagato.png",
				IconOutlineTexturePath: "res://NagatoSpire2/images/characters/character_icon_nagato_outline.png",
				IconPath: "res://NagatoSpire2/scenes/characters/Nagato_icon.tscn",
				CharacterSelectBgPath: "res://NagatoSpire2/scenes/characters/char_select_bg_Nagato.tscn",
				CharacterSelectIconPath: "res://NagatoSpire2/images/characters/char_select_nagato.png",
				CharacterSelectLockedIconPath: "res://NagatoSpire2/images/characters/char_select_nagato_locked.png",
				CharacterSelectTransitionPath: "res://NagatoSpire2/materials/nagato_transition_mat.tres",
				MapMarkerPath: "res://NagatoSpire2/images/characters/map_marker_nagato.png"
			),
			Vfx: new(
				TrailPath: "res://NagatoSpire2/scenes/vfx/card_trail_nagato.tscn"
			),
			Spine: new(
				CombatSkeletonDataPath: CurrentSkinDefinition.SpineSkeletonDataPath
			),
			Audio: new(
				AttackSfx: NagatoAudio.AttackEvent,
				CastSfx: NagatoAudio.CastEvent,
				DeathSfx: NagatoAudio.DeathEvent,
				CharacterSelectSfx: NagatoAudio.CharacterSelectEvent,
				CharacterTransitionSfx: NagatoAudio.CharacterTransitionEvent
			),
			Multiplayer: new(
				ArmPointingTexturePath: NagatoConfigPage.ModelModeBinding.Read() == NagatoModelMode.手部模型
					? "res://NagatoSpire2/images/characters/hands/multiplayer_hand_nagato_point.png"
					: "res://NagatoSpire2/images/characters/feet/multiplayer_foot_nagato_point.png",
				ArmRockTexturePath: NagatoConfigPage.ModelModeBinding.Read() == NagatoModelMode.手部模型
					? "res://NagatoSpire2/images/characters/hands/multiplayer_hand_nagato_rock.png"
					: "res://NagatoSpire2/images/characters/feet/multiplayer_foot_nagato_rock.png",
				ArmPaperTexturePath: NagatoConfigPage.ModelModeBinding.Read() == NagatoModelMode.手部模型
					? "res://NagatoSpire2/images/characters/hands/multiplayer_hand_nagato_paper.png"
					: "res://NagatoSpire2/images/characters/feet/multiplayer_foot_nagato_paper.png",
				ArmScissorsTexturePath: NagatoConfigPage.ModelModeBinding.Read() == NagatoModelMode.手部模型
					? "res://NagatoSpire2/images/characters/hands/multiplayer_hand_nagato_scissors.png"
					: "res://NagatoSpire2/images/characters/feet/multiplayer_foot_nagato_scissors.png"
			),
			VanillaRelicVisualOverrides:
			[
				new(CharacterOwnedVanillaRelicModelId.YummyCookie, new(
					"res://NagatoSpire2/images/relics/packed/YummyCookie_Nagato.png",
					"res://NagatoSpire2/images/relics/outline/YummyCookie_Nagato.png",
					"res://NagatoSpire2/images/relics/big/YummyCookie_Nagato.png"
				))
			]
		));

	protected override IEnumerable<string> ExtraAssetPaths =>
	[
		.. base.ExtraAssetPaths,
		CustomIconOutlineTexturePath!,
		CustomArmPointingTexturePath!,
		CustomArmRockTexturePath!,
		CustomArmPaperTexturePath!,
		CustomArmScissorsTexturePath!,
		SpeechBubbleTexturePath,
		ModelDb.CardPool<NagatoCardPool>().TextEnergyIconPath,
		ModelDb.CardPool<NagatoCardPool>().BigEnergyIconPath,
		.. NNagatoLoadingButton.AssetPaths,
		FleetRegisterGlint.ShaderPath,
		.. NSakuraBarrageVfx.AssetPaths,
		NLoadingShellArt.AtlasPath,
		NLoadingShellArt.CrestPath,
		NLoadingShellArt.GroundPath,
		NNagatoCardPileFrame.CornerTexturePath
	];

	public override float AttackAnimDelay => 0f;
	public override float CastAnimDelay => 0f;
	public override bool RequiresEpochAndTimeline => false;

	protected override NCreatureVisuals? TryCreateCreatureVisuals()
	{
		var visuals = RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(AssetProfile.Scenes!.VisualsPath!);
		if (visuals is null || CurrentSkin == NagatoSkin.Default)
			return visuals;

		// The game-over screen creates visuals directly, without NCreature._Ready.
		var spineNode = visuals.GetNodeOrNull<Node2D>("%Visuals");
		if (!GodotObject.IsInstanceValid(spineNode) || spineNode.GetClass() != MegaSprite.spineClassName)
			return visuals;

		var skeletonData = ResourceLoader.Load<Resource>(CurrentSkinDefinition.SpineSkeletonDataPath);
		if (skeletonData is not null)
			new MegaSprite((Variant)(GodotObject)spineNode).SetSkeletonDataRes(new MegaSkeletonDataResource(skeletonData));

		return visuals;
	}

	protected override CreatureAnimator? SetupCustomCreatureAnimator(MegaSprite controller)
	{
		var animator = ModAnimStateMachines.Standard(
			controller,
			idleName: "normal",
			deadName: "dead",
			hitName: "touch",
			attackName: "attack",
			castName: "attack_left",
			relaxedName: "sleep");
		animator.AddAnyState("Pursue", new AnimState("move", isLooping: true));
		return animator;
	}

	public override List<string> GetArchitectAttackVfx() =>
	[
		"vfx/vfx_attack_blunt",
		"vfx/vfx_heavy_blunt",
		"vfx/vfx_attack_slash",
		"vfx/vfx_bloody_impact",
		"vfx/vfx_rock_shatter"
	];
}
