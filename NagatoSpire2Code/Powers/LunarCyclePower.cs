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

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
        Converts(target, props, cardSource) ? 0m : amount;

    public override async Task AfterDamageReceivedLate(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!Converts(target, props, cardSource) || result.IntendedHpLoss <= 0 || target.IsDead)
            return;

        Flash();
        await CreatureCmd.Heal(target, result.IntendedHpLoss);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta) =>
        creature == Owner && creature.IsAlive && creature.CurrentHp == creature.MaxHp
            ? CreatureCmd.Kill(creature)
            : Task.CompletedTask;
}
