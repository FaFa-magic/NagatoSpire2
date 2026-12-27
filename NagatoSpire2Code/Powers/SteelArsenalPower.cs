using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class SteelArsenalPower : NagatoPowerModel
{
    private int _block;
    private int BlockPerStrength => DynamicVars[nameof(BlockPerStrength)].IntValue;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => BlockPerStrength - _block;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new IntVar(nameof(BlockPerStrength), 15)];
    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.Static(StaticHoverTip.Block), HoverTipFactory.FromPower<StrengthPower>()];

    public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        if (creature != Owner || amount < 1m || Owner.IsDead)
            return;

        AssertMutable();
        int strength = Math.DivRem(_block + (int)amount, BlockPerStrength, out _block);
        InvokeDisplayAmountChanged();
        if (strength == 0)
            return;

        Flash();
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner, strength, Owner, null);
    }
}
