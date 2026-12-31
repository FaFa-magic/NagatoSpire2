using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using NagatoSpire2.NagatoSpire2Code.Audio;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

public abstract class ShrineGuard(string scene) : ModMonsterTemplate
{
    protected static bool Deadly => AscensionHelper.HasAscension(AscensionLevel.DeadlyEnemies);
    private bool HasStunAnimation => this is Ikazuchi or Inazuma;
    internal bool IsDizzy => HasStunAnimation && NextMove.Id == stunnedMoveId;
    private string VisualsScenePath => $"res://NagatoSpire2/scenes/monsters/{scene}.tscn";

    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    protected override string AttackSfx => "event:/sfx/enemy/enemy_attacks/test_subject/test_subject_slash";
    public override string DeathSfx => NagatoAudio.ShipDeathEvent;

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    protected Task Strike(decimal damage, int repeats = 1) =>
        DamageCmd.Attack(damage)
            .WithHitCount(repeats)
            .FromMonster(this)
            .OnlyPlayAnimOnce()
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
        animator.AddAnyState("Cast", new AnimState("skill") { NextState = idle });
        animator.AddAnyState("Attack", new AnimState(this is Mutsu ? "attack_main" : "attack") { NextState = idle });
        animator.AddAnyState("Hit", new AnimState("touch") { NextState = idle }, () => !IsDizzy);
        animator.AddAnyState("Dead", new AnimState("dead"));
        return animator;
    }
}
