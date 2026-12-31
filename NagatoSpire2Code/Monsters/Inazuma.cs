using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class Inazuma() : ShrineTwin("inazuma")
{
    private const int StrikeDamage = 8;
    private static int FlurryDamage => Deadly ? 6 : 5;
    private const int FlurryHits = 4;
    private const int RallyDamage = 12;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<BackAttackRightPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<LightningReprisalPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<SisterlyBondPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<SurroundedPower>(context, CombatState.GetOpponentsOf(Creature), 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = new TwinMove(this, "STRIKE_MOVE", StrikeAndWeaken, new SingleAttackIntent(StrikeDamage), new DebuffIntent());
        var flurry = new TwinMove(this, "FLURRY_MOVE", _ => Strike(FlurryDamage, FlurryHits), new MultiAttackIntent(FlurryDamage, FlurryHits));
        var rally = new TwinMove(this, "RALLY_MOVE", Rally, new SingleAttackIntent(RallyDamage), new BuffIntent());
        strike.FollowUpState = flurry;
        flurry.FollowUpState = rally;
        rally.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike, flurry, rally], strike);
    }

    private async Task StrikeAndWeaken(IReadOnlyList<Creature> targets)
    {
        await Strike(StrikeDamage);
        if (Creature.IsAlive)
            await PowerCmd.Apply<WeakPower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }

    private async Task Rally(IReadOnlyList<Creature> targets)
    {
        await Strike(RallyDamage);
        if (Creature.IsAlive)
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), LivingTwins.ToList(), 2m, Creature, null);
    }
}
