using System.Reflection;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Audio;
using NagatoSpire2.NagatoSpire2Code.Badges;
using NagatoSpire2.NagatoSpire2Code.Configs;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Currency;
using NagatoSpire2.NagatoSpire2Code.Encounters;
using NagatoSpire2.NagatoSpire2Code.Networking;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Rewards;
using NagatoSpire2.NagatoSpire2Code.Story;
using NagatoSpire2.NagatoSpire2Code.Patches;
using STS2RitsuLib;
using STS2RitsuLib.Interop;
using STS2RitsuLib.Patching.Core;
using Logger = MegaCrit.Sts2.Core.Logging.Logger;

namespace NagatoSpire2.NagatoSpire2Code;

public static class MainFile
{
	public const string ModId = "NagatoSpire2";
#if STS2_111
	public const int GameMinor = 111;
#else
	public const int GameMinor = 115;
#endif
	public static readonly bool EnableWorkshopVote = true;

	public static Logger Logger { get; private set; } = null!;

	public static void Initialize()
	{
		var assembly = Assembly.GetExecutingAssembly();

		Logger = RitsuLibFramework.CreateLogger(ModId);
		NagatoLoadingPile.Register();
		KawakazeIntelligence.Register();
		ShrineGuardElite.Register();
		NagatoChoiceHistory.Register();
		NagatoLoadingInput.Register();
		ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);
		RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);
		NagatoConfigPage.Register();
		NagatoDiamonds.Register();
		NagatoBackyardStore.Register();
		NNagatoDiamondCounter.Register();
		NNagatoBattleRewards.Register();
		NNagatoWorkshopVoteButton.Register();
		NagatoAudio.Register();
		NagatoCombatStartVoice.Register();
		NagatoFleetVoteSync.Register();
		NagatoHostChoiceSync.Register();
		InkStainedSteelSakuraRun.Register();
		CardUpgradeReward.Register();
		CardSealReward.Register();
		OffertoryReward.Register();
		MaxHpReward.Register();
		var content = RitsuLibFramework.GetContentRegistry(ModId);
		content.RegisterBadge<MirrorSeaVictoryBadge>();
		content.RegisterBadge<NagatoKamuiVictoryBadge>();

		var actPatcher = RitsuLibFramework.CreatePatcher(ModId, "nagato_fourth_act_patches");
		actPatcher.RegisterPatch<InkStainedSteelSakuraRunPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraUnlockEpochPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraMapPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraFloorCountPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraMapRestorePatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraActLoadPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraActSerializePatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraBossSavePatch>();
#if !STS2_111
		actPatcher.RegisterPatch<NagatoMultiplayerSavePatch>();
#endif
		actPatcher.RegisterPatch<InkStainedSteelSakuraMultiplayerScalingPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraTreasureRoomPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraRestSiteActIndexPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraRestSiteReadyPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraRestSiteLayoutPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraBossRewardsPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraMapLayoutPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraMapMarkerPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraMapTexturePatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraBossIconPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraTopBarBossPatch>();
		actPatcher.RegisterPatch<InkStainedSteelSakuraTopBarRoomPatch>();
		actPatcher.RegisterPatch<MirrorSeaMapPatch>();
		actPatcher.RegisterPatch<MirrorSeaFloorCountPatch>();
		actPatcher.RegisterPatch<MirrorSeaMapRestorePatch>();
		actPatcher.RegisterPatch<MirrorSeaMapTravelPatch>();
		actPatcher.RegisterPatch<MirrorSeaWingedBootsTravelPatch>();
		actPatcher.RegisterPatch<MirrorSeaWingedBootsRoomPatch>();
		actPatcher.RegisterPatch<MirrorSeaActFloorPatch>();
		actPatcher.RegisterPatch<MirrorSeaHistoryEntryPatch>();
		actPatcher.RegisterPatch<MirrorSeaUnknownRoomTypesPatch>();
		actPatcher.RegisterPatch<MirrorSeaRoomTypeRollPatch>();
		actPatcher.RegisterPatch<MirrorSeaNextEventPatch>();
		actPatcher.RegisterPatch<NagatoTrashHeapPatch>();
		actPatcher.RegisterPatch<NagatoTrashHeapPaymentPatch>();
		actPatcher.RegisterPatch<MirrorSeaLanternKeyRoomTypesPatch>();
		actPatcher.RegisterPatch<MirrorSeaLanternKeyNextEventPatch>();
		actPatcher.RegisterPatch<MirrorSeaSaveNormalizePatch>();
		actPatcher.RegisterPatch<MirrorSeaActLoadPatch>();
		actPatcher.RegisterPatch<MirrorSeaActSerializePatch>();
		actPatcher.RegisterPatch<MirrorSeaActBannerPatch>();
		actPatcher.RegisterPatch<MirrorSeaMapLayoutPatch>();
		actPatcher.RegisterPatch<MirrorSeaMapStateVisualPatch>();
#if !STS2_111
		actPatcher.RegisterPatch<MirrorSeaMapRowScrollPatch>();
#endif
		actPatcher.RegisterPatch<MirrorSeaMapStartAnimPatch>();
		actPatcher.RegisterPatch<MirrorSeaMapCanScrollPatch>();
		actPatcher.RegisterPatch<MirrorSeaMapUpdateScrollPatch>();
		actPatcher.RegisterPatch<MirrorSeaMapOpenPatch>();
		actPatcher.RegisterPatch<MirrorSeaBossMapPointPatch>();
		actPatcher.RegisterPatch<MirrorSeaAncientMapPointPatch>();
		actPatcher.RegisterPatch<MirrorSeaNormalMapPointPatch>();
		actPatcher.RegisterPatch<MirrorSeaTopBarBossPatch>();
		actPatcher.RegisterPatch<MirrorSeaTopBarRoomPatch>();
		actPatcher.RegisterPatch<MirrorSeaMerchantPricePatch>();
		actPatcher.RegisterPatch<MirrorSeaMerchantAffordabilityPatch>();
		actPatcher.RegisterPatch<MirrorSeaMerchantPaymentPatch>();
#if STS2_111
		actPatcher.RegisterPatch<MirrorSeaMerchantGoldSyncPatch>();
		actPatcher.RegisterPatch<MirrorSeaMerchantRemotePaymentPatch>();
#endif
		actPatcher.RegisterPatch<MirrorSeaMerchantInventoryPatch>();
		actPatcher.RegisterPatch<MirrorSeaRemovalDescriptionPatch>();
		actPatcher.RegisterPatch<BlossomGraceHealPatch>();
#if STS2_111
		actPatcher.RegisterPatch<BlossomGraceDamagePatch>();
#endif
		actPatcher.RegisterPatch<VanishingTideTargetPatch>();
		actPatcher.RegisterPatch<ShrineTwinFacingPatch>();
		actPatcher.RegisterPatch<NagatoBadgeOrderPatch>();
		actPatcher.RegisterPatch<NagatoBadgeFramePatch>();
		if (!actPatcher.PatchAll())
			throw new InvalidOperationException("Critical Nagato act patches failed.");

		var audioPatcher = RitsuLibFramework.CreatePatcher(ModId, "nagato_audio_patches");
		audioPatcher.RegisterPatch<NagatoCharacterSelectVoicePatch>();
		audioPatcher.RegisterPatch<NagatoAttackAudioContextPatch>();
		audioPatcher.RegisterPatch<NagatoAttackAudioPlaybackPatch>();
		if (!audioPatcher.PatchAll())
			Logger.ErrorNoTrace("Nagato audio lifecycle patches failed to apply.");

		var cardVisualPatcher = RitsuLibFramework.CreatePatcher(ModId, "card-visuals");
		cardVisualPatcher.RegisterPatch<NagatoCardChromePatch>();
		cardVisualPatcher.RegisterPatch<NagatoChoiceDescriptionPatch>();
		cardVisualPatcher.RegisterPatch<NagatoChoiceScreenPatch>();
		cardVisualPatcher.RegisterPatch<NagatoWhiteLightVisualBootstrapPatch>();
		cardVisualPatcher.RegisterPatch<NagatoBarrageHitTimingPatch>();
		cardVisualPatcher.RegisterPatch<NagatoBattleRewardsShownPatch>();
		cardVisualPatcher.RegisterPatch<NagatoBattleRewardsHiddenPatch>();
		cardVisualPatcher.RegisterPatch<NagatoBattleRewardsProceedPatch>();
		cardVisualPatcher.RegisterPatch<NagatoBattleRewardsHoverTipPatch>();
		cardVisualPatcher.RegisterPatch<NagatoSpeechBubbleCreatePatch>();
		cardVisualPatcher.RegisterPatch<NagatoSpeechBubbleStylePatch>();
		if (!cardVisualPatcher.PatchAll())
			Logger.ErrorNoTrace("Nagato card visual patches failed to apply.");

		var transitionPatcher = RitsuLibFramework.CreatePatcher(ModId, "nagato_transition_patches");
		transitionPatcher.RegisterPatch<NagatoTransitionPatch>();
		if (!transitionPatcher.PatchAll())
			Logger.ErrorNoTrace("Nagato character transition patch failed to apply.");

		var spinePatcher = RitsuLibFramework.CreatePatcher(ModId, "nagato_spine_patches");
		spinePatcher.RegisterPatch<NagatoSkinEnumerationPatch>();
		spinePatcher.RegisterPatch<NagatoSkinCardLibrarySelectionPatch>();
		spinePatcher.RegisterPatch<NagatoSharedProgressionLookupPatch>();
		spinePatcher.RegisterPatch<NagatoSkinAncientDialogueLookupPatch>();
		spinePatcher.RegisterPatch<NagatoSharedGameOverProgressionPatch>();
		spinePatcher.RegisterPatch<NagatoSkinSelectPatch>();
		spinePatcher.RegisterPatch<NagatoRestorePreferredSkinPatch>();
		spinePatcher.RegisterPatch<NagatoSavePreferredSkinPatch>();
		spinePatcher.RegisterPatch<NagatoSkinSelectEmbarkPatch>();
		spinePatcher.RegisterPatch<NagatoSkinSelectUnreadyPatch>();
#if !STS2_111
		spinePatcher.RegisterPatch<NagatoDreadSkinPanelPatch>();
		spinePatcher.RegisterPatch<NagatoDreadRotationTogglePatch>();
		spinePatcher.RegisterPatch<NagatoDreadRotationIdPatch>();
		spinePatcher.RegisterPatch<NagatoDreadSaveRotationPatch>();
		spinePatcher.RegisterPatch<NagatoDreadPreferredCharacterPatch>();
#endif
		spinePatcher.RegisterPatch<NagatoSpecialModeRemoteSelectionPatch>();
		spinePatcher.RegisterPatch<NagatoDailySkinSetupPatch>();
		spinePatcher.RegisterPatch<NagatoDailySkinPanelPatch>();
		spinePatcher.RegisterPatch<NagatoDailySkinAscensionPatch>();
		spinePatcher.RegisterPatch<NagatoDailySaveSkinPatch>();
		spinePatcher.RegisterPatch<NagatoSkinModifierCharactersPatch>();
		spinePatcher.RegisterPatch<NagatoBackyardReadyGuardPatch>();
		spinePatcher.RegisterPatch<NagatoBackyardEmbarkGuardPatch>();
		spinePatcher.RegisterPatch<NagatoBackyardLifecyclePatch>();
		spinePatcher.RegisterPatch<NagatoCombatSpineIdleBootstrapPatch>();
		spinePatcher.RegisterPatch<NagatoDeathAnimationCuePatch>();

		if (!spinePatcher.PatchAll())
			throw new InvalidOperationException("Critical Nagato Spine patches failed.");

		var loadingPatcher = RitsuLibFramework.CreatePatcher(ModId, "nagato_loading_patches");
		loadingPatcher.RegisterPatch<NagatoLoadingPatches.PowerExhaustPatch>();
		loadingPatcher.RegisterPatch<NagatoLoadingPatches.DrawPatch>();
		loadingPatcher.RegisterPatch<NagatoLoadingPatches.PlayPatch>();
		loadingPatcher.RegisterPatch<NagatoLoadingPatches.ReadyPatch>();
		loadingPatcher.RegisterPatch<NagatoLoadingPatches.EntryPatch>();
		loadingPatcher.RegisterPatch<NagatoLoadingPatches.HandHolderPatch>();
		loadingPatcher.RegisterPatch<NagatoLoadingPatches.HandEntryPatch>();
		loadingPatcher.RegisterPatch<NagatoLoadingPatches.PileFramePatch>();
		if (!loadingPatcher.PatchAll())
			throw new InvalidOperationException("Critical Nagato loading patches failed.");

		var previewPatcher = RitsuLibFramework.CreatePatcher(ModId, "draw-pile-previews");
		previewPatcher.RegisterPatch<NagatoDrawPilePreviewPatches.InitializePatch>();
		previewPatcher.RegisterPatch<NagatoDrawPilePreviewPatches.AddPatch>();
		previewPatcher.RegisterPatch<NagatoDrawPilePreviewPatches.RemovePatch>();
		previewPatcher.RegisterPatch<NagatoDrawPilePreviewPatches.ShufflePatch>();
		previewPatcher.RegisterPatch<NagatoDrawPilePreviewPatches.RandomizePatch>();
		previewPatcher.RegisterPatch<NagatoDrawPilePreviewPatches.MoveToTopPatch>();
		previewPatcher.RegisterPatch<NagatoDrawPilePreviewPatches.TransformPatch>();
		if (!previewPatcher.PatchAll())
			Logger.ErrorNoTrace("Nagato draw-pile preview patches failed to apply.");

		var platingPatcher = RitsuLibFramework.CreatePatcher(ModId, "nagato_plating_patches");
		platingPatcher.RegisterPatch<NagatoPlatingTriggerPatch>();
		platingPatcher.RegisterPatch<NagatoPlatingTurnStartPatch>();
		platingPatcher.RegisterPatch<NagatoTemporaryPlatingRemovalPatch>();
		platingPatcher.RegisterPatch<NagatoCardBlockToPlatingPatch>();
		platingPatcher.RegisterPatch<NagatoMonsterWindupPatch>();
		if (!platingPatcher.PatchAll())
			throw new InvalidOperationException("Critical Nagato Plating or Windup patches failed.");

		var removalPatcher = RitsuLibFramework.CreatePatcher(ModId, "nagato_deck_removal_patches");
		removalPatcher.RegisterPatch<NagatoDeckRemovalPatch>();
		if (!removalPatcher.PatchAll())
			throw new InvalidOperationException("Critical Nagato deck removal patch failed.");

		var storyPatcher = RitsuLibFramework.CreatePatcher(ModId, "nagato_story_patches");
		NagatoStoryRegistration.Register(storyPatcher);
		if (!storyPatcher.PatchAll())
			Logger.ErrorNoTrace("Nagato story patches failed to apply.");
	}
}
