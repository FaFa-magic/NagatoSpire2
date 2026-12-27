using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class ThunderWardPower : ShrineTwinPower
{
    internal override Task OnFaced(Creature player)
    {
        Flash();
        return CreatureCmd.GainBlock(Owner, 20m, ValueProp.Unpowered, null);
    }
}
