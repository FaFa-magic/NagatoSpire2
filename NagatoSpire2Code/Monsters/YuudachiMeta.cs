using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class YuudachiMeta : ModMonsterTemplate
{
    private const int ClawDamage = 3;
    private const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/yuudachi_meta.tscn";
    private int _hits = 3;
    private int _unspentVigor;

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 172, 164);
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Concat(NYuudachiClawVfx.AssetPaths);
    protected override string AttackSfx => "event:/sfx/enemy/enemy_attacks/test_subject/test_subject_slash";
    public override string DeathSfx => "event:/sfx/enemy/enemy_attacks/ceremonial_beast/ceremonial_beast_die";

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<MadDogPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<VigorPower>(context, Creature, 4m, Creature, null);
        await PowerCmd.Apply<WindupPower>(context, Creature, 3m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var claws = new MoveState("RAVAGING_CLAWS_MOVE", ClawMove, new MultiAttackIntent(ClawDamage, () => _hits));
        claws.FollowUpState = claws;
        return new MonsterMoveStateMachine([claws], claws);
    }

    private async Task ClawMove(IReadOnlyList<Creature> targets)
    {
        AssertMutable();
        var vigor = Creature.GetPower<VigorPower>();
        _unspentVigor = vigor?.Amount ?? 0;
        var attack = DamageCmd.Attack(ClawDamage)
            .WithHitCount(_hits)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.2f)
            .OnlyPlayAnimOnce()
            .WithAttackerFx(null, AttackSfx);
        await attack.WithHitVfxNode(target => NYuudachiClawVfx.Create(target, attack.Results.Count())).Execute(null);
        if (_unspentVigor > 0 && Creature.IsAlive && vigor != null && Creature.GetPower<VigorPower>() == vigor)
            await PowerCmd.ModifyAmount(new ThrowingPlayerChoiceContext(), vigor, -Math.Min(_unspentVigor, vigor.Amount), null, null);
        _hits++;
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (_unspentVigor > 0 && power is VigorPower && power.Owner == Creature && amount < 0)
            _unspentVigor = Math.Max(0, _unspentVigor + (int)amount);
        return Task.CompletedTask;
    }

    public override void SetupSkins(MegaSprite spine, MegaSkeleton skeleton)
    {
        skeleton.SetSkinByName("default");
        skeleton.SetSlotsToSetupPose();
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        var idle = new AnimState("normal", isLooping: true);
        var animator = new CreatureAnimator(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Attack", new AnimState("attack") { NextState = idle });
        animator.AddAnyState("Hit", new AnimState("touch") { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("dead"));
        return animator;
    }
}
