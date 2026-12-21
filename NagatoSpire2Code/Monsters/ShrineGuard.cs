using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using NagatoSpire2.NagatoSpire2Code.Audio;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

public abstract class ShrineGuard(string scene) : ModMonsterTemplate
{
    private const int Damage = 20;
    private bool HasStunAnimation => this is Ikazuchi or Inazuma;
    private bool IsDizzy => HasStunAnimation && NextMove.Id == stunnedMoveId;
    private string VisualsScenePath => $"res://NagatoSpire2/scenes/monsters/{scene}.tscn";

    public override int MinInitialHp => 200;
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    protected override string AttackSfx => this is Mutsu ? NagatoAudio.AttackEvent :
        "event:/sfx/enemy/enemy_attacks/test_subject/test_subject_slash";
    public override string DeathSfx => "event:/sfx/enemy/enemy_attacks/ceremonial_beast/ceremonial_beast_die";

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    private sealed class GuardStrike(ShrineGuard guard) : MoveState("STRIKE_MOVE", guard.Strike, new SingleAttackIntent(Damage))
    {
        public override void OnExitState()
        {
            base.OnExitState();
            if (guard.IsDizzy)
                guard.Creature.GetCreatureNode()?.SetAnimationTrigger("Stun");
        }

        public override void OnEnterState()
        {
            if (guard.IsDizzy)
                guard.Creature.GetCreatureNode()?.SetAnimationTrigger("Idle");
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = new GuardStrike(this);
        strike.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike], strike);
    }

    private Task Strike(IReadOnlyList<Creature> targets) =>
        DamageCmd.Attack(Damage)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .WithAttackerFx(null, AttackSfx)
            .WithHitFx(this is Mutsu ? "vfx/vfx_attack_blunt" : "vfx/vfx_attack_slash")
            .Execute(null);

    public override void SetupSkins(MegaSprite spine, MegaSkeleton skeleton)
    {
        skeleton.SetSkinByName("default");
        skeleton.SetSlotsToSetupPose();
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        var idle = new AnimState("normal", isLooping: true);
        var dizzy = new AnimState("yun", isLooping: true);
        var animator = new CreatureAnimator(IsDizzy ? dizzy : idle, controller);
        animator.AddAnyState("Idle", idle);
        if (HasStunAnimation)
            animator.AddAnyState("Stun", dizzy);
        animator.AddAnyState("Attack", new AnimState(this is Mutsu ? "attack_main" : "attack") { NextState = idle });
        animator.AddAnyState("Hit", new AnimState("touch") { NextState = idle }, () => !IsDizzy);
        animator.AddAnyState("Dead", new AnimState("dead"));
        return animator;
    }
}

[RegisterMonster]
public sealed class Ikazuchi() : ShrineGuard("ikazuchi")
{
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<BackAttackLeftPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }
}

[RegisterMonster]
public sealed class Inazuma() : ShrineGuard("inazuma")
{
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<BackAttackRightPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<SurroundedPower>(context, CombatState.GetOpponentsOf(Creature), 1m, Creature, null);
    }
}

[RegisterMonster]
public sealed class Kawakaze() : ShrineGuard("kawakaze");

[RegisterMonster]
public sealed class Mutsu() : ShrineGuard("mutsu");
