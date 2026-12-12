using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Encounters;

[RegisterActEncounter(typeof(MirrorSea))]
public sealed class MirrorSeaBossEncounter : ModEncounterTemplate
{
    protected override bool UseActCombatBackground => false;
    public override RoomType RoomType => RoomType.Boss;
    public override bool IsValidForAct(ActModel act) => act is MirrorSea;
    public override string BossNodePath => MirrorSea.MapAssetDirectory + "nagato_meta_node_icon";
    public override MegaSkeletonDataResource? BossNodeSpineResource => null;

    // Single shared icon file reused for both Boss and Ancient nodes / HUD / Run History.
    public override EncounterAssetProfile AssetProfile => new(
        BackgroundScenePath: MirrorSea.CombatBackgroundScenePath,
        BackgroundLayersDirectoryPath: MirrorSea.CombatBackgroundLayersDirectory,
        MapNodeAssetPaths: [MirrorSea.SharedNodeIconPath],
        RunHistoryIconPath: MirrorSea.SharedNodeIconPath,
        RunHistoryIconOutlinePath: MirrorSea.SharedNodeIconPath);

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<NagatoBoss>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<NagatoBoss>().ToMutable(), null)];
}
