using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class TaihouMeta : ModMonsterTemplate
{
    private const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/taihou_meta.tscn";
    private const string ReversalMoveId = "CRIMSON_REVERSAL_MOVE";
    private const int LilyCount = 2;
    private int BloomDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 15, 13);
    private int RaidDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 26, 23);
    private int StormDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 8, 7);

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 306, 278);
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Concat(NTaihouStrikeVfx.AssetPaths);
    protected override string AttackSfx => "event:/sfx/enemy/enemy_attacks/entomancer/entomancer_attack_ranged";
    public override string DeathSfx => "event:/sfx/enemy/enemy_attacks/ceremonial_beast/ceremonial_beast_die";

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<PhoenixSacrificePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var launch = new MoveState("LAUNCH_MOVE", LaunchMove, new SummonIntent(), new StatusIntent(LilyCount));
        var bloom = new MoveState("BLOOM_MOVE", BloomMove, new SingleAttackIntent(BloomDamage), new StatusIntent(LilyCount));
        var reversal = new MoveState(ReversalMoveId, ReversalMove, new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        var raid = new MoveState("AIR_RAID_MOVE", AirRaidMove, new SummonIntent(), new SingleAttackIntent(RaidDamage));
        var storm = new MoveState("FLOWER_STORM_MOVE", _ => Attack(StormDamage, 4), new MultiAttackIntent(StormDamage, 4));
        launch.FollowUpState = bloom;
        bloom.FollowUpState = launch;
        reversal.FollowUpState = raid;
        raid.FollowUpState = storm;
        storm.FollowUpState = raid;
        return new MonsterMoveStateMachine([launch, bloom, reversal, raid, storm], launch);
    }

    internal void PrepareReversal()
    {
        if (NextMove.Id != ReversalMoveId && MoveStateMachine?.States[ReversalMoveId] is MoveState reversal)
            SetMoveImmediate(reversal, forceTransition: true);
    }

    private async Task LaunchMove(IReadOnlyList<Creature> targets)
    {
        await SummonAircraft();
        await AddLilies(targets);
    }

    private async Task BloomMove(IReadOnlyList<Creature> targets)
    {
        await Attack(BloomDamage);
        await AddLilies(targets);
    }

    private Task AddLilies(IReadOnlyList<Creature> targets) =>
        Creature.IsDead || CombatManager.Instance.IsOverOrEnding
            ? Task.CompletedTask
            : CardPileCmd.AddToCombatAndPreview<RedSpiderLily>(targets, PileType.Draw, LilyCount, null, CardPilePosition.Bottom);

    private async Task ReversalMove(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.45f);
        NTaihouStrikeVfx.Blossom(Creature);
        await PowerCmd.Remove<PhoenixSacrificePower>(Creature);
        await PowerCmd.Apply<CrimsonReversalPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private async Task AirRaidMove(IReadOnlyList<Creature> targets)
    {
        await SummonAircraft();
        await Attack(RaidDamage);
    }

    private async Task SummonAircraft()
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.45f);
        for (int i = 0; i < 2 && Creature.IsAlive && CombatState.IsLiveCombat(); i++)
        {
            string? slot = CombatState.Encounter?.GetNextSlot(CombatState);
            if (string.IsNullOrEmpty(slot))
                break;

            await CreatureCmd.Add(ModelDb.Monster<MetaAircraft>().ToMutable(), CombatState, CombatSide.Enemy, slot);
        }
    }

    private Task Attack(int damage, int hits = 1) => DamageCmd.Attack(damage)
        .WithHitCount(hits)
        .FromMonster(this)
        .WithAttackerAnim("Attack", 0.52f)
        .OnlyPlayAnimOnce()
        .WithAttackerFx(null, AttackSfx)
        .WithAttackerFx(() => NTaihouStrikeVfx.Launch(Creature, 0.52f))
        .WithHitVfxNode(target => NTaihouStrikeVfx.Impact(target, hits == 1 ? 1.25f : 0.85f))
        .Execute(null);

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
        animator.AddAnyState("Cast", new AnimState("skill") { NextState = idle });
        animator.AddAnyState("Hit", new AnimState("touch") { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("dead"));
        return animator;
    }
}
