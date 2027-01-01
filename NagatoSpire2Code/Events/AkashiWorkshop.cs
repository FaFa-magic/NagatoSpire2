using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Relics;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

[RegisterActEvent(typeof(InkStainedSteelSakura))]
public sealed class AkashiWorkshop : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: "res://NagatoSpire2/images/events/akashi_workshop.png");

    public override bool IsAllowed(IRunState runState) => runState.Act is InkStainedSteelSakura;

    public override LocString InitialDescription =>
        Owner != null && RepairableMirrors().Any() ? PageDescription("REPAIR") : base.InitialDescription;

    private IEnumerable<(RelicModel Broken, RelicModel Perfect)> RepairableMirrors()
    {
        foreach (var mirror in Owner!.Relics.OfType<CelestialMirror>().Where(r => !r.IsMelted))
        {
            RelicModel? replacement = mirror switch
            {
                BrokenSolarMirror => ModelDb.Relic<PerfectSolarMirror>(),
                BrokenLunarMirror => ModelDb.Relic<PerfectLunarMirror>(),
                BrokenStellarMirror => ModelDb.Relic<PerfectStellarMirror>(),
                _ => null
            };
            if (replacement != null)
                yield return (mirror, replacement);
        }
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var mirrors = RepairableMirrors().ToArray();
        if (mirrors.Length == 0)
            return WorkshopOptions();

        var perfect = string.Join(" / ", mirrors.Select(m => m.Perfect.Title.GetFormattedText()));
        var repair = new EventOption(this, async () =>
        {
            foreach (var (broken, replacement) in mirrors)
                await RelicCmd.Replace(broken, replacement.ToMutable());

            var description = PageDescription("REPAIRED");
            description.Add("Mirrors", perfect);
            SetEventState(description, WorkshopOptions());
        }, ModOptionKey("REPAIR", "RESTORE"), mirrors.SelectMany(m => HoverTipFactory.FromRelic(m.Perfect)));
        repair.Description.Add("Broken", string.Join(" / ", mirrors.Select(m => m.Broken.Title.GetFormattedText())));
        repair.Description.Add("Perfect", perfect);
        return [repair];
    }

    private IReadOnlyList<EventOption> WorkshopOptions()
    {
        var research = new EventOption(this, Research, InitialOptionKey("RESEARCH"));
        if (Owner!.Character.StartingRelics.FirstOrDefault() is not { } starter)
            return [research];

        var copy = new EventOption(this, () => Replicate(starter, false), InitialOptionKey("REPLICATE"),
            HoverTipFactory.FromRelic(starter));
        var both = new EventOption(this, () => Replicate(starter, true), InitialOptionKey("BOTH"),
            HoverTipFactory.FromRelic(starter));
        copy.Description.Add("Relic", starter.Title.GetFormattedText());
        both.Description.Add("MaxHpLoss", Owner.Creature.MaxHp / 2);
        return [copy, research, both];
    }

    private Task SubmitCards() => CardPileCmd.RemoveFromDeck(
        Owner!.Deck.Cards.Where(card => card.IsBasicStrikeOrDefend && card.IsRemovable).ToArray());

    private async Task Research()
    {
        await SubmitCards();
        SetEventFinished(PageDescription("RESEARCH"));
    }

    private async Task Replicate(RelicModel starter, bool both)
    {
        if (both)
            await CreatureCmd.LoseMaxHp(new ThrowingPlayerChoiceContext(), Owner!.Creature, Owner.Creature.MaxHp / 2, default);

        await RelicCmd.Obtain(starter.ToMutable(), Owner!);
        if (both)
            await SubmitCards();
        SetEventFinished(PageDescription(both ? "BOTH" : "REPLICATE"));
    }
}
