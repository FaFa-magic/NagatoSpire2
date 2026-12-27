using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ThunderWardPower : ShrineTwinPower
{
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    internal override Task OnFaced(Creature player)
    {
        Flash();
        return CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}
