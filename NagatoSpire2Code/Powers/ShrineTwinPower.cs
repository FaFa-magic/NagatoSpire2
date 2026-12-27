using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public abstract class ShrineTwinPower : NagatoPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    internal abstract Task OnFaced(Creature player);
}
