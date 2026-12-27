using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

public abstract class ShrineTwin(string scene) : ShrineGuard(scene)
{
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 172, 164);

    protected IEnumerable<Creature> LivingTwins =>
        CombatState.Enemies.Where(enemy => enemy.IsAlive && enemy.Monster is ShrineTwin);

    protected sealed class TwinMove(ShrineTwin twin, string id, Func<IReadOnlyList<Creature>, Task> move,
        params AbstractIntent[] intents) : MoveState(id, move, intents)
    {
        public override void OnExitState()
        {
            base.OnExitState();
            if (twin.IsDizzy)
                twin.Creature.GetCreatureNode()?.SetAnimationTrigger("Stun");
        }

        public override void OnEnterState()
        {
            if (twin.IsDizzy)
                twin.Creature.GetCreatureNode()?.SetAnimationTrigger("Idle");
        }
    }
}
