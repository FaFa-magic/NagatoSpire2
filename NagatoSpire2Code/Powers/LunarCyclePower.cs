using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class LunarCyclePower : NagatoPowerModel
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    private bool Converts(Creature target, ValueProp props, CardModel? cardSource) =>
        target == Owner && cardSource != null && props.IsPoweredAttack();

#if STS2_111
    private Stack<int>? _incomingDamage;

    public override Task BeforeDamageReceived(PlayerChoiceContext choiceContext, Creature target, decimal amount,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (Converts(target, props, cardSource))
            (_incomingDamage ??= new()).Push((int)amount);
        return Task.CompletedTask;
    }

    internal int IntendedHpLoss(DamageResult result) =>
        _incomingDamage is { Count: > 0 } ? Math.Max(0, _incomingDamage.Peek() - result.BlockedDamage) : 0;
#else
    internal int IntendedHpLoss(DamageResult result) => result.IntendedHpLoss;
#endif

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
#if STS2_111
        Creature? dealer, CardModel? cardSource) =>
#else
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
#endif
        Converts(target, props, cardSource) ? 0m : amount;

    public override async Task AfterDamageReceivedLate(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!Converts(target, props, cardSource))
            return;

        int healing = IntendedHpLoss(result);
#if STS2_111
        _incomingDamage?.TryPop(out _);
#endif
        if (healing <= 0 || target.IsDead)
            return;

        Flash();
        await CreatureCmd.Heal(target, healing);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && creature.IsAlive && creature.CurrentHp == creature.MaxHp
            ? CreatureCmd.Kill(creature)
            : Task.CompletedTask;
}
