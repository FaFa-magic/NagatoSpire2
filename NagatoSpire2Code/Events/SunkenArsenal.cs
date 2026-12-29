using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Acts;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

[RegisterActEvent(typeof(MirrorSea))]
public sealed class SunkenArsenal : MirrorSeaEvent
{
    private const int Gold = 45;
    private const int ChordCost = 6;
    private const int EchoCost = 11;

    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: "res://NagatoSpire2/images/events/sunken_arsenal.png");

    public override void OnRoomEnter()
    {
        base.OnRoomEnter();
        SetMirrorPortrait()?.SetShaderParameter("submerged", true);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var cards = Owner!.Deck.Cards.Where(CanAnswer).ToList().UnstableShuffle(Rng);
        List<EventOption> options = [];
        if (cards.Count > 0)
        {
            var first = cards[0];
            var second = cards.FirstOrDefault(card => card.Id != first.Id) ?? cards.ElementAtOrDefault(1);
            options.Add(Thread(first, second));
            if (second != null)
                options.Add(Thread(second, first));
        }

        var surface = new EventOption(this, Surface, InitialOptionKey("SURFACE"));
        surface.Description.Add("Gold", Gold);
        options.Add(surface);
        return options;
    }

    private static bool CanAnswer(CardModel card) =>
        card.Enchantment == null && ModelDb.Enchantment<Swift>().CanEnchant(card);

    private EventOption Thread(CardModel card, CardModel? other)
    {
        var option = new EventOption(this, () => Listen(card, other), InitialOptionKey("THREAD"),
            [HoverTipFactory.FromCard(card), .. HoverTipFactory.FromEnchantment<Swift>(1)]);
        option.Title.Add("Card", card.Title);
        return option.WithOverridenHistoryName(card.TitleLocString);
    }

    private Task Listen(CardModel card, CardModel? other)
    {
        List<EventOption> options = [Answer("SOLO", [card], 0)];
        if (other != null && Owner!.Creature.CurrentHp > ChordCost)
            options.Add(Answer("CHORD", [card, other], ChordCost));
        if (Owner!.Creature.CurrentHp > EchoCost)
            options.Add(Answer("ECHO", [card], EchoCost, copy: true));

        SetEventState(PageDescription("LISTEN"), options);
        return Task.CompletedTask;
    }

    private EventOption Answer(string key, CardModel[] cards, int cost, bool copy = false)
    {
        var option = new EventOption(this, () => Reply(key, cards, cost, copy), ModOptionKey("LISTEN", key),
            [.. cards.Select(card => HoverTipFactory.FromCard(card)), .. HoverTipFactory.FromEnchantment<Swift>(1)]);
        option.Description.Add("Card", cards[0].Title);
        if (cards.Length == 2)
            option.Description.Add("Other", cards[1].Title);
        option.Description.Add("Cost", cost);
        return cost == 0 ? option : option.ThatDoesDamage(cost);
    }

    private async Task Reply(string key, CardModel[] cards, int cost, bool copy)
    {
        if (cost > 0)
            await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner!.Creature, cost,
                ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        foreach (var card in cards)
        {
            if (!Owner!.Creature.IsAlive || card.Pile != Owner.Deck || !CanAnswer(card))
                continue;

            CardCmd.Enchant<Swift>(card, 1);
            CardCmd.Preview(card, 1.5f, CardPreviewStyle.EventLayout);
            if (copy)
            {
                var echo = Owner.RunState.CloneCard(card);
                CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(echo, PileType.Deck), 2f);
            }
        }
        SetEventFinished(PageDescription(key));
    }

    private async Task Surface()
    {
        await PlayerCmd.GainGold(Gold, Owner!);
        SetEventFinished(PageDescription("SURFACE"));
    }
}
