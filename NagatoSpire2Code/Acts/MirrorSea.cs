using Godot;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using NagatoSpire2.NagatoSpire2Code.Encounters;
using NagatoSpire2.NagatoSpire2Code.Events;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Acts;

[RegisterAct]
public sealed class MirrorSea : ModActTemplate
{
    public const string MapAssetDirectory = "res://NagatoSpire2/images/map/mirror_sea/";
    public const string SharedNodeIconPath = MapAssetDirectory + "nagato_meta_node_icon.png";
    public const string VortexMapPath = MapAssetDirectory + "map_vortex.png";
    public const string EmptyMapPath = MapAssetDirectory + "map_empty.png";
    public const string RiftDashTexturePath = MapAssetDirectory + "rift_dash.png";
    public const string RiftMarkerShaderPath = "res://NagatoSpire2/shaders/map/mirror_sea_rift.gdshader";
    public const string MapNodeShaderPath = "res://NagatoSpire2/shaders/map/mirror_sea_map_node.gdshader";
    public const string BossIconShaderPath = "res://NagatoSpire2/shaders/map/mirror_sea_boss_icon.gdshader";
    public const string AncientBgScenePath = "res://NagatoSpire2/scenes/events/nagato_meta_ancient_bg.tscn";
    public const string RestSiteScenePath = "res://NagatoSpire2/scenes/rest_site/mirror_sea_rest_site.tscn";
    public const string RiftEventPortraitPath = "res://NagatoSpire2/images/events/mirror_sea_rift_event.png";
    public const string CombatBackgroundDirectory = "res://NagatoSpire2/scenes/backgrounds/mirror_sea/";
    public const string CombatBackgroundScenePath = CombatBackgroundDirectory + "mirror_sea_background.tscn";
    public const string CombatBackgroundLayersDirectory = CombatBackgroundDirectory + "layers";
    public const string BossTitleKey = "NAGATO_SPIRE2_ACT_MIRROR_SEA.boss.title";
    public const string ActBannerNumberKey = "NAGATO_SPIRE2_ACT_MIRROR_SEA.bannerNumber";

    private static Hive VanillaAct => ModelDb.Act<Hive>();

    public static AncientEventModel MirrorAncient => ModelDb.AncientEvent<NagatoMetaAncient>();
    public static EncounterModel Boss => ModelDb.Encounter<MirrorSeaBossEncounter>();

    public static IEnumerable<EncounterModel> InitialEliteEncounters =>
    [
        ModelDb.Encounter<YuudachiMetaElite>(),
        ModelDb.Encounter<TaihouMetaElite>(),
        ModelDb.Encounter<KawakazeMetaElite>()
    ];

    public static IEnumerable<EventModel> PoolEvents =>
    [
        ModelDb.Event<Amalgamator>(),
        ModelDb.Event<Bugslayer>(),
        ModelDb.Event<ColorfulPhilosophers>(),
        ModelDb.Event<ColossalFlower>(),
        ModelDb.Event<FieldOfManSizedHoles>(),
        ModelDb.Event<InfestedAutomaton>(),
        ModelDb.Event<LostWisp>(),
        ModelDb.Event<MirrorShears>(),
        ModelDb.Event<ShrineFortune>(),
        ModelDb.Event<SpiritGrafter>(),
        ModelDb.Event<SunkenArsenal>(),
        ModelDb.Event<TideLanterns>(),
        ModelDb.Event<ZenWeaver>()
    ];

    public override int Index => -1;
    public override bool IsDefault => false;
    public override bool AllowInRandomActList => false;
    protected override int BaseNumberOfRooms => MirrorSeaMap.RingNodeCount;
    protected override int NumberOfWeakEncounters => 0;

    // Bright pale pink-white traveled rift, vivid pink-purple untraveled rift, deep dark void background.
    public override Color MapTraveledColor => new("FFE2FF");
    public override Color MapUntraveledColor => new("D972FF");
    public override Color MapBgColor => new("140D24");

    public override string[] BgMusicOptions => VanillaAct.BgMusicOptions;
    public override string[] MusicBankPaths => VanillaAct.MusicBankPaths;
    public override string AmbientSfx => VanillaAct.AmbientSfx;
    public override string ChestSpineSkinNameNormal => VanillaAct.ChestSpineSkinNameNormal;
    public override string ChestSpineSkinNameStroke => VanillaAct.ChestSpineSkinNameStroke;
    public override string ChestOpenSfx => VanillaAct.ChestOpenSfx;

    public override ActAssetProfile AssetProfile => ContentAssetProfiles.FromVanillaActId("hive") with
    {
        BackgroundScenePath = CombatBackgroundScenePath,
        BackgroundLayersDirectoryPath = CombatBackgroundLayersDirectory,
        ChestSpineResourcePath = VanillaAct.ChestSpineResourcePath,
        RestSiteBackgroundPath = RestSiteScenePath,
        MapTopBgPath = EmptyMapPath,
        MapMidBgPath = VortexMapPath,
        MapBotBgPath = EmptyMapPath
    };

    public override IEnumerable<EncounterModel> BossDiscoveryOrder => [Boss];
    public override IEnumerable<AncientEventModel> AllAncients => [MirrorAncient];
    public override IEnumerable<EventModel> AllEvents => PoolEvents;

    public override IEnumerable<EncounterModel> GenerateAllEncounters() => [.. InitialEliteEncounters, Boss];
    public override IEnumerable<AncientEventModel> GetUnlockedAncients(UnlockState unlockState) => [MirrorAncient];
    public override bool IsUnlocked(UnlockState unlockState) => true;
    public override MapPointTypeCounts GetMapPointTypes(Rng mapRng) => new(2, 2) { NumOfElites = 2 };

    protected override void ApplyActDiscoveryOrderModifications(UnlockState unlockState)
    {
    }

    public static ActModel CreateForRun(RunState runState)
    {
        MirrorSea act = (MirrorSea)ModelDb.Act<MirrorSea>().ToMutable();
        Rng rng = runState.Rng.UpFront;

        List<EncounterModel> elites = InitialEliteEncounters.ToList();
        elites.UnstableShuffle(rng);
        act._rooms.eliteEncounters.AddRange(elites);

        ModelId riftId = ModelDb.GetId<MirrorSeaRiftEvent>();
        List<EventModel> events = PoolEvents
            .Concat(ModelDb.AllSharedEvents)
            .Where(e => e.Id != riftId && !runState.VisitedEventIds.Contains(e.Id))
            .DistinctBy(e => e.Id)
            .ToList();
        if (events.Count < 4)
        {
            events = PoolEvents.ToList();
        }
        Rng eventRng = new(rng.NextUnsignedLong());
        var exclusive = events.OfType<MirrorSeaEvent>().Where(e => !runState.VisitedEventIds.Contains(e.Id));
        if (eventRng.NextItem(exclusive) is { } first)
        {
            events.Remove(first);
            act._rooms.events.Add(first);
        }
        act._rooms.events.AddRange(events.UnstableShuffle(eventRng));

        act.SetBossEncounter(Boss);
        act._rooms.Ancient = MirrorAncient;
        return act;
    }
}
