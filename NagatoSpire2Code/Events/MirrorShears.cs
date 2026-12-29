using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using NagatoSpire2.NagatoSpire2Code.Acts;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

[RegisterActEvent(typeof(MirrorSea))]
public sealed class MirrorShears : MirrorSeaEvent
{
    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: "res://NagatoSpire2/images/events/mirror_shears.png");

    public override void OnRoomEnter()
    {
        base.OnRoomEnter();
        SetMirrorPortrait();
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        List<CardModel> shadows = [];
        foreach (var type in new[] { CardType.Attack, CardType.Skill, CardType.Power })
        {
            var candidates = Owner!.Deck.Cards.Where(c => c.Type == type && c.IsRemovable);
            if (Rng.NextItem(candidates) is { } shadow)
                shadows.Add(shadow);
        }

        List<EventOption> options = [];
        foreach (var cut in shadows)
        {
            var kept = shadows.Where(c => c != cut && c.IsUpgradable).ToArray();
            var option = new EventOption(this, () => Cut(cut, kept), InitialOptionKey(kept.Length == 0 ? "CUT" : "WEAVE"),
                [HoverTipFactory.FromCard(cut), .. kept.Select(c => HoverTipFactory.FromCard(c, true))]);
            option.Title.Add("Card", cut.Title);
            option.Description.Add("Cut", cut.Title);
            option.Description.Add("Kept", string.Join(" / ", kept.Select(c => c.Title)));
            options.Add(option.WithOverridenHistoryName(cut.TitleLocString));
        }
        options.Add(new EventOption(this, Leave, InitialOptionKey("LEAVE")));
        return options;
    }

    private async Task Cut(CardModel cut, CardModel[] kept)
    {
        await CardPileCmd.RemoveFromDeck(cut);
        CardCmd.Upgrade(kept.Where(c => c.Pile == Owner!.Deck), CardPreviewStyle.EventLayout);
        SetEventFinished(PageDescription("SEVERED"));
    }

    private Task Leave()
    {
        SetEventFinished(PageDescription("INTACT"));
        return Task.CompletedTask;
    }
}
