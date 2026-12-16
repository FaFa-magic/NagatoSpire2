using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Encounters;

[RegisterActEncounter(typeof(MirrorSea))]
public sealed class TaihouMetaElite : ModEncounterTemplate
{
    protected override bool UseActCombatBackground => false;
    public override RoomType RoomType => RoomType.Elite;
    public override bool IsValidForAct(ActModel act) => act is MirrorSea;
    public override EncounterAssetProfile AssetProfile => new(
        EncounterScenePath: "res://NagatoSpire2/scenes/encounters/taihou_meta_elite.tscn",
        BackgroundScenePath: MirrorSea.CombatBackgroundScenePath,
        BackgroundLayersDirectoryPath: MirrorSea.CombatBackgroundLayersDirectory);

    public override IReadOnlyList<string> Slots => ["Port", "Starboard", "PortReserve", "StarboardReserve", "Taihou"];
    public override IEnumerable<string> ExtraAssetPaths => ModelDb.Monster<MetaAircraft>().AssetPaths;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<TaihouMeta>(), ModelDb.Monster<MetaAircraft>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<TaihouMeta>().ToMutable(), "Taihou")];
}
