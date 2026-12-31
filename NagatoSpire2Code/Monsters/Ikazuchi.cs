using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class Ikazuchi() : ShrineTwin("ikazuchi")
{
    private static int StrikeDamage => Deadly ? 22 : 18;
    private const int BreachDamage = 12;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<BackAttackLeftPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<ThunderWardPower>(context, Creature, 20m, Creature, null);
        await PowerCmd.Apply<SisterlyBondPower>(context, Creature, 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = new TwinMove(this, "STRIKE_MOVE", _ => Strike(StrikeDamage), new SingleAttackIntent(StrikeDamage));
        var ward = new TwinMove(this, "TWIN_WARD_MOVE", TwinWard, new DefendIntent());
        var breach = new TwinMove(this, "BREACH_MOVE", Breach, new SingleAttackIntent(BreachDamage), new DebuffIntent());
        strike.FollowUpState = ward;
        ward.FollowUpState = breach;
        breach.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike, ward, breach], strike);
    }

    private async Task TwinWard(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", .5f);
        foreach (var twin in LivingTwins.ToList())
            await CreatureCmd.GainBlock(twin, 30m, ValueProp.Move, null);
    }

    private async Task Breach(IReadOnlyList<Creature> targets)
    {
        await Strike(BreachDamage);
        if (Creature.IsAlive)
            await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }
}
