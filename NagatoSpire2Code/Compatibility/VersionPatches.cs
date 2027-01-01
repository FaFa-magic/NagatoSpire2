using STS2RitsuLib.Patching.Core;
#if STS2_111
using NagatoSpire2.NagatoSpire2Code.Patches;
#else
using NagatoSpire2.NagatoSpire2Code.ModernPatches;
#endif

namespace NagatoSpire2.NagatoSpire2Code;

#if STS2_111
internal partial class GameApi
#else
internal sealed partial class ModernApi
#endif
{
#if STS2_111
    internal virtual void RegisterActPatches(ModPatcher patcher)
#else
    internal override void RegisterActPatches(ModPatcher patcher)
#endif
    {
#if !STS2_111
        patcher.RegisterPatch<NagatoMultiplayerSavePatch>();
        patcher.RegisterPatch<NagatoDominionPatch>();
        patcher.RegisterPatch<NagatoAncientPronounPatch>();
#endif
        patcher.RegisterPatch<InkStainedSteelSakuraMapLayoutPatch>();
        patcher.RegisterPatch<InkStainedSteelSakuraMapMarkerPatch>();
        patcher.RegisterPatch<InkStainedSteelSakuraMapTexturePatch>();
        patcher.RegisterPatch<InkStainedSteelSakuraBossIconPatch>();
        patcher.RegisterPatch<InkStainedSteelSakuraTopBarBossPatch>();
        patcher.RegisterPatch<InkStainedSteelSakuraTopBarRoomPatch>();
        patcher.RegisterPatch<MirrorSeaMapLayoutPatch>();
        patcher.RegisterPatch<MirrorSeaMapStateVisualPatch>();
#if !STS2_111
        patcher.RegisterPatch<MirrorSeaMapRowScrollPatch>();
#endif
        patcher.RegisterPatch<MirrorSeaMapStartAnimPatch>();
        patcher.RegisterPatch<MirrorSeaMapCanScrollPatch>();
        patcher.RegisterPatch<MirrorSeaMapUpdateScrollPatch>();
        patcher.RegisterPatch<MirrorSeaMapOpenPatch>();
        patcher.RegisterPatch<MirrorSeaBossMapPointPatch>();
        patcher.RegisterPatch<MirrorSeaAncientMapPointPatch>();
        patcher.RegisterPatch<MirrorSeaNormalMapPointPatch>();
        patcher.RegisterPatch<MirrorSeaTopBarBossPatch>();
        patcher.RegisterPatch<MirrorSeaTopBarRoomPatch>();
        patcher.RegisterPatch<MirrorSeaMerchantPricePatch>();
        patcher.RegisterPatch<MirrorSeaMerchantAffordabilityPatch>();
        patcher.RegisterPatch<MirrorSeaMerchantPaymentPatch>();
#if STS2_111
        patcher.RegisterPatch<MirrorSeaMerchantGoldSyncPatch>();
        patcher.RegisterPatch<MirrorSeaMerchantRemotePaymentPatch>();
#endif
        patcher.RegisterPatch<MirrorSeaMerchantInventoryPatch>();
        patcher.RegisterPatch<MirrorSeaRemovalDescriptionPatch>();
#if STS2_111
        patcher.RegisterPatch<BlossomGraceDamagePatch>();
#endif
    }

#if STS2_111
    internal virtual void RegisterAudioPatches(ModPatcher patcher)
#else
    internal override void RegisterAudioPatches(ModPatcher patcher)
#endif
    {
        patcher.RegisterPatch<NagatoCharacterSelectVoicePatch>();
    }

#if STS2_111
    internal virtual void RegisterSkinPatches(ModPatcher patcher)
#else
    internal override void RegisterSkinPatches(ModPatcher patcher)
#endif
    {
        patcher.RegisterPatch<NagatoSkinSelectPatch>();
        patcher.RegisterPatch<NagatoRestorePreferredSkinPatch>();
        patcher.RegisterPatch<NagatoSavePreferredSkinPatch>();
        patcher.RegisterPatch<NagatoSkinSelectEmbarkPatch>();
        patcher.RegisterPatch<NagatoSkinSelectUnreadyPatch>();
#if !STS2_111
        patcher.RegisterPatch<NagatoDreadSkinPanelPatch>();
        patcher.RegisterPatch<NagatoDreadRotationTogglePatch>();
        patcher.RegisterPatch<NagatoDreadRotationIdPatch>();
        patcher.RegisterPatch<NagatoDreadSaveRotationPatch>();
        patcher.RegisterPatch<NagatoDreadPreferredCharacterPatch>();
#endif
        patcher.RegisterPatch<NagatoSpecialModeRemoteSelectionPatch>();
        patcher.RegisterPatch<NagatoDailySkinSetupPatch>();
        patcher.RegisterPatch<NagatoDailySkinPanelPatch>();
        patcher.RegisterPatch<NagatoDailySkinAscensionPatch>();
        patcher.RegisterPatch<NagatoDailySaveSkinPatch>();
        patcher.RegisterPatch<NagatoSkinModifierCharactersPatch>();
    }
}
