using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class MadDogPower : NagatoPowerModel
{
    private const int HpPerPlayer = 8;
    private int _lostHp;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => HpPerVigor - _lostHp;
    private int HpPerVigor => DynamicVars["HpPerVigor"].IntValue;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar("HpPerVigor", HpPerPlayer)];
    protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

    public override Task BeforeApplied(Creature target, decimal amount, Creature? applier, CardModel? cardSource)
    {
        DynamicVars["HpPerVigor"].BaseValue = HpPerPlayer * Math.Max(1, target.CombatState!.RunState.Players.Count);
        _lostHp = 0;
        return Task.CompletedTask;
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0 || Owner.IsDead)
            return;

        AssertMutable();
        int vigor = Math.DivRem(_lostHp - (int)delta, HpPerVigor, out _lostHp);
        InvokeDisplayAmountChanged();
        if (vigor == 0)
            return;

        Flash();
        await PowerCmd.Apply<VigorPower>(new ThrowingPlayerChoiceContext(), Owner, vigor, Owner, null);
    }
}
