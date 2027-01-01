using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Screens;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
#if !STS2_111
using MegaCrit.Sts2.Core.Models.Dread;
using NagatoSpire2.NagatoSpire2Code.Dread;
#endif

namespace NagatoSpire2.NagatoSpire2Code.Encounters;

[RegisterActEncounter(typeof(InkStainedSteelSakura))]
public sealed class NagatoBossEncounter : ModEncounterTemplate
{
    protected override bool UseActCombatBackground => false;
    public override RoomType RoomType => RoomType.Boss;
    public override bool IsValidForAct(ActModel act) => act is InkStainedSteelSakura;
    public override string BossNodePath => InkStainedSteelSakura.MapAssetDirectory + "nagato_boss_icon";
    public override MegaSkeletonDataResource? BossNodeSpineResource => null;
#if !STS2_111
    public override DominionModel GetDominion() => ModelDb.Dominion<NagatoDominion>();
#endif
    public override EncounterAssetProfile AssetProfile => new(
        BackgroundScenePath: InkStainedSteelSakura.BossBackgroundScenePath,
        BackgroundLayersDirectoryPath: InkStainedSteelSakura.CombatBackgroundLayersDirectory,
        MapNodeAssetPaths: [BossNodePath + ".png", BossNodePath + "_outline.png"],
        RunHistoryIconPath: InkStainedSteelSakura.BossHudIconPath,
        RunHistoryIconOutlinePath: InkStainedSteelSakura.BossHudIconPath);
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<NagatoBoss>()];
    public override IEnumerable<string> ExtraAssetPaths => NNagatoMemoryScreen.AssetPaths;

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => [(ModelDb.Monster<NagatoBoss>().ToMutable(), null)];
}
