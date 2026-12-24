using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Acts;
using NagatoSpire2.NagatoSpire2Code.Cards.Event;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

[RegisterActEvent(typeof(MirrorSea))]
public sealed class ShrineFortune : ModEventTemplate
{
    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: "res://NagatoSpire2/images/events/shrine_fortune.png");

    public override bool IsAllowed(IRunState runState) =>
        runState.Act is MirrorSea && !(runState is RunState state &&
            InkStainedSteelSakuraRun.Data.TryGet(state, out var settings) && !settings.NagatoEvents);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Fortune<BloomElsewhere>("BLOOM"),
        Fortune<EnduringSpring>("SPRING"),
        Fortune<KnotUntied>("KNOT"),
        Fortune<TreasureTide>("TREASURE")
    ];

    private EventOption Fortune<T>(string key) where T : FortuneCard
    {
        var option = new EventOption(this, TakeFortune<T>, InitialOptionKey(key), HoverTipFactory.FromCardWithCardHoverTips<T>());
        option.Description.Add("Card", ModelDb.Card<T>().Title);
        return option;
    }

    private async Task TakeFortune<T>() where T : FortuneCard
    {
        var card = Owner!.RunState.CreateCard<T>(Owner);
        CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 2f);
        SetEventFinished(PageDescription("TAKEN"));
    }
}
