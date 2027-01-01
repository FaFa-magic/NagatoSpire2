using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class EchoingPainPower : NagatoPowerModel
{
    private const int Threshold = 6;
    private int _remainder;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => Threshold - _remainder;

    public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result,
        ValueProp props, Creature target, CardModel? cardSource)
    {
        if (Owner.IsDead || target.Side == Owner.Side || (dealer?.Player ?? dealer?.PetOwner ?? cardSource?.Owner) != Owner.Player)
            return;

        int damage = result.TotalDamage;
        if (cardSource != null && props.IsPoweredAttack() && target.GetPower<LunarCyclePower>() is { } cycle && target.IsAlive)
            damage += Math.Min(cycle.IntendedHpLoss(result), target.MaxHp - target.CurrentHp);
        if (damage <= 0)
            return;

        int backlash = Math.DivRem(_remainder + damage, Threshold, out _remainder);
        InvokeDisplayAmountChanged();
        if (backlash == 0)
            return;

        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, backlash, ValueProp.Unpowered, null, null, null);
    }
}
