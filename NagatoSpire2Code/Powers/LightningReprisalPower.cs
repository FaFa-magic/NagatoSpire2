using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Cards;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class LightningReprisalPower : ShrineTwinPower
{
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromCard<Wound>()];

    internal override Task OnFaced(Creature player)
    {
        Flash();
        return CardPileCmd.AddToCombatAndPreview<Wound>(player, PileType.Discard, Amount, null);
    }
}
