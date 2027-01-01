using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Relics;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

[RegisterActAncient(typeof(MirrorSea))]
public sealed class NagatoMetaAncient : ModAncientEventTemplate
{
    public override bool IsValidForAct(ActModel act) => act is MirrorSea;
#if !STS2_111
    public override FoolPronounGuess FoolPronounGuess => FoolPronounGuess.Feminine;
#endif
    public override Color ButtonColor => new(0.11f, 0.05f, 0.16f, 0.78f);
    public override Color DialogueColor => new("261333");

    public override EventAssetProfile AssetProfile => new(
        BackgroundScenePath: MirrorSea.AncientBgScenePath);

    // Single shared icon for BOTH Ancient and Boss nodes / run history.
    public override AncientEventPresentationAssetProfile AncientPresentationAssetProfile => new(
        MapIconPath: MirrorSea.SharedNodeIconPath,
        MapIconOutlinePath: MirrorSea.SharedNodeIconPath,
        RunHistoryIconPath: MirrorSea.SharedNodeIconPath,
        RunHistoryIconOutlinePath: MirrorSea.SharedNodeIconPath);

    public override IEnumerable<EventOption> AllPossibleOptions => GenerateInitialOptions();

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        CreateModRelicOption<SolarMirror>(),
        CreateModRelicOption<LunarMirror>(),
        CreateModRelicOption<StellarMirror>()
    ];
}
