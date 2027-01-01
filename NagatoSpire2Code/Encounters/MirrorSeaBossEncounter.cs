using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
#if !STS2_111
using MegaCrit.Sts2.Core.Models.Dread;
using NagatoSpire2.NagatoSpire2Code.Dread;
#endif

namespace NagatoSpire2.NagatoSpire2Code.Encounters;

[RegisterActEncounter(typeof(MirrorSea))]
public sealed class MirrorSeaBossEncounter : ModEncounterTemplate
{
    protected override bool UseActCombatBackground => false;
    public override RoomType RoomType => RoomType.Boss;
    public override bool IsValidForAct(ActModel act) => act is MirrorSea;
    public override string BossNodePath => MirrorSea.MapAssetDirectory + "nagato_meta_node_icon";
    public override MegaSkeletonDataResource? BossNodeSpineResource => null;
#if !STS2_111
    public override DominionModel GetDominion() => ModelDb.Dominion<NagatoMetaDominion>();
#endif

    public override EncounterAssetProfile AssetProfile => new(
        BackgroundScenePath: "res://NagatoSpire2/scenes/backgrounds/moonlit_passage/moonlit_passage.tscn",
        BackgroundLayersDirectoryPath: MirrorSea.CombatBackgroundLayersDirectory,
        MapNodeAssetPaths: [MirrorSea.SharedNodeIconPath],
        RunHistoryIconPath: MirrorSea.SharedNodeIconPath,
        RunHistoryIconOutlinePath: MirrorSea.SharedNodeIconPath);

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<NagatoMeta>()];
    public override IEnumerable<string> ExtraAssetPaths => [NMirrorSeaChase.DangerTexturePath];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<NagatoMeta>().ToMutable(), null)];
}
