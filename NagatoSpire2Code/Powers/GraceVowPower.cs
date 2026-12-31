using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public abstract class GraceVowPower : NagatoPowerModel
{
    private int _progress;
    protected virtual int Required => 1;
    internal bool Fulfilled => _progress >= Required;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => Required - _progress;

    protected void Advance()
    {
        if (Fulfilled || Owner.CombatState?.CurrentSide != CombatSide.Player)
            return;

        _progress++;
        InvokeDisplayAmountChanged();
        if (Fulfilled)
            Flash();
    }

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && _progress > 0)
        {
            _progress = 0;
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }
}
