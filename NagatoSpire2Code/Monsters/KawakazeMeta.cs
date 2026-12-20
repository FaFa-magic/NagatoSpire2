using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Afflictions;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class KawakazeMeta : ModMonsterTemplate
{
    private const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/kawakaze_meta.tscn";
    private const int TwinDamage = 7;
    private const int SlashDamage = 20;

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 178, 164);
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    public override IEnumerable<string> AssetPaths => [.. base.AssetPaths, Bloodtide.ScenePath, .. NKawakazeVfx.AssetPaths];
    protected override string AttackSfx => "event:/sfx/enemy/enemy_attacks/test_subject/test_subject_slash";
    public override string DeathSfx => "event:/sfx/enemy/enemy_attacks/ceremonial_beast/ceremonial_beast_die";

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<BloodtidePower>(context, Creature, 3m, Creature, null);
        await PowerCmd.Apply<IntelligenceGatheringPower>(context, Creature, 1m, Creature, null);
        await PowerCmd.Apply<EscapeArtistPower>(context, Creature, 6m, Creature, null);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var twin = new MoveState("TWIN_FANG_MOVE", TwinFang, new MultiAttackIntent(TwinDamage, 2), new DebuffIntent());
        var slash = new MoveState("MOON_CUT_MOVE", MoonCut, new SingleAttackIntent(SlashDamage));
        var tide = new MoveState("RISING_TIDE_MOVE", RisingTide, new DefendIntent(), new BuffIntent());
        var second = new MoveState("MOON_CUT_MOVE_2", MoonCut, new SingleAttackIntent(SlashDamage));
        var mist = new MoveState("MIST_VEIL_MOVE", MistVeil, new BuffIntent());
        var escape = new MoveState("PARTING_CUT_MOVE", PartingCut, new SingleAttackIntent(SlashDamage), new EscapeIntent());
        twin.FollowUpState = slash;
        slash.FollowUpState = tide;
        tide.FollowUpState = second;
        second.FollowUpState = mist;
        mist.FollowUpState = escape;
        escape.FollowUpState = escape;
        return new MonsterMoveStateMachine([twin, slash, tide, second, mist, escape], twin);
    }

    private async Task Slash(int damage, int hits)
    {
        var attack = DamageCmd.Attack(damage)
            .WithHitCount(hits)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .OnlyPlayAnimOnce()
            .WithAttackerFx(null, AttackSfx);
        await attack.WithHitVfxNode(target => NKawakazeVfx.Slash(target, hits == 1, attack.Results.Count())).Execute(null);
    }

    private async Task TwinFang(IReadOnlyList<Creature> targets)
    {
        await Slash(TwinDamage, 2);
        if (Creature.IsAlive && !CombatManager.Instance.IsOverOrEnding)
            await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), targets, 1m, Creature, null);
    }

    private Task MoonCut(IReadOnlyList<Creature> targets) => Slash(SlashDamage, 1);

    private async Task RisingTide(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        await CreatureCmd.GainBlock(Creature, 30m, ValueProp.Move, null);
        await PowerCmd.Apply<BloodtidePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private async Task MistVeil(IReadOnlyList<Creature> targets)
    {
        NKawakazeVfx.Smoke(Creature);
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        await PowerCmd.Apply<SmokescreenPower>(new ThrowingPlayerChoiceContext(), Creature, 2m, Creature, null);
    }

    private async Task PartingCut(IReadOnlyList<Creature> targets)
    {
        await MoonCut(targets);
        if (Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
            return;

        await PowerCmd.Remove<BloodtidePower>(Creature);
        await NKawakazeVfx.Retreat(Creature);
        await CreatureCmd.Escape(Creature);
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
        animator.AddAnyState("Cast", new AnimState("skill") { NextState = idle });
        animator.AddAnyState("Flee", new AnimState("move_left", isLooping: true));
        animator.AddAnyState("Hit", new AnimState("touch") { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("dead"));
        return animator;
    }
}
