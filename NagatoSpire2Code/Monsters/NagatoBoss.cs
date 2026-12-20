using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Audio;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class NagatoBoss : ModMonsterTemplate
{
    private enum Phase { Maiden, Lunar, Kamui }

    public const int PhaseHp = 500;
    public const int AttackDamage = 20;
    public const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/nagato_boss.tscn";
    private const string AuraName = "KamuiAura";
    private MoveState _lunarState = null!;
    private MoveState _kamuiState = null!;
    private Phase _phase;
    private bool _isReviving;
    private bool _playedIntro;

    public bool IsKamui => _phase == Phase.Kamui;
    public override int MinInitialHp => PhaseHp;
    public override int MaxInitialHp => PhaseHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Concat(
    [
        NNagatoKamuiAuraVfx.ShaderPath,
        NNagatoKamuiStormVfx.ShaderPath,
        NNagatoKamuiStormVfx.BackdropShaderPath,
        NNagatoBossIntroVfx.PillarShaderPath,
        NNagatoBossIntroVfx.SealRingTexturePath,
        NNagatoKamuiTransitionVfx.CutInTexturePath,
        NNagatoKamuiTransitionVfx.CutInShaderPath,
        "res://NagatoSpire2/images/vfx/sakura.png"
    ]);
    public override LocString Title => IsKamui ? L10NMonsterLookup(Id.Entry + ".kamui.name") : base.Title;
    protected override string AttackSfx => NagatoAudio.AttackEvent;
    protected override string CastSfx => NagatoAudio.CastEvent;
    public override string DeathSfx => NagatoAudio.DeathEvent;
    public override bool ShouldDisappearFromDoom => IsKamui;
    public override bool ShouldFadeAfterDeath => IsKamui;

    public override void SetupSkins(MegaSprite spine, MegaSkeleton skeleton)
    {
        skeleton.SetSkinByName("default");
        skeleton.SetSlotsToSetupPose();
    }

    protected override NCreatureVisuals? TryCreateCreatureVisuals()
    {
        NCreatureVisuals visuals = RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);
        NNagatoKamuiAuraVfx.Attach(visuals, startActive: IsKamui);
        if (IsKamui)
            visuals.Ready += () => Godot.Callable.From(() => NagatoKamuiStormVfx.Ensure(this, instantFull: true)).CallDeferred();
        return visuals;
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        if (_playedIntro || _phase != Phase.Maiden || _isReviving || Creature.IsDead)
            return;
        _playedIntro = true;

        await PowerCmd.Apply<InvertedPrayerPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
        await NNagatoBossIntroVfx.PlayAsync(this, L10NMonsterLookup(Id.Entry + ".intro.banner"));
        if (!Creature.IsDead)
            TalkCmd.Play(L10NMonsterLookup(Id.Entry + ".intro.dialogue"), Creature, VfxColor.Gold, VfxDuration.Standard);
    }

    internal void IgniteKamuiAura(bool withBurst = true, float darknessEyeFlare = 0f)
    {
        if (GetKamuiAura() is not { } aura)
            return;
        aura.SetDarknessEyeFlare(darknessEyeFlare);
        aura.Ignite(withBurst);
    }

    internal void SetKamuiDarknessEyeFlare(float amount) => GetKamuiAura()?.SetDarknessEyeFlare(amount);

    internal void SetKamuiLightningRim(float rim) => GetKamuiAura()?.SetStormLightningRim(rim);

    private NNagatoKamuiAuraVfx? GetKamuiAura() =>
        Creature.GetCreatureNode()?.Visuals.GetNodeOrNull<NNagatoKamuiAuraVfx>(AuraName);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack = new MoveState("BOMBARDMENT_MOVE", AttackMove, new SingleAttackIntent(AttackDamage));
        var blessing = new MoveState("BLOSSOM_GRACE_MOVE", BlessingMove, new SingleAttackIntent(AttackDamage), new BuffIntent());
        var rotation = new ConditionalBranchState("MAIDEN_ROTATION");
        rotation.AddState(blessing, () => MoveStateMachine!.StateLog.Count % 4 == 3);
        rotation.AddState(attack, () => true);
        attack.FollowUpState = rotation;
        blessing.FollowUpState = attack;

        var lunarAttack = new MoveState("LUNAR_BOMBARDMENT_MOVE", AttackMove, new SingleAttackIntent(AttackDamage));
        lunarAttack.FollowUpState = lunarAttack;
        _lunarState = new MoveState("LUNAR_AWAKENING_MOVE", LunarMove, new HealIntent(), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true,
            FollowUpState = lunarAttack
        };

        var kamuiAttack = new MoveState("KAMUI_BOMBARDMENT_MOVE", AttackMove, new SingleAttackIntent(AttackDamage));
        _kamuiState = new MoveState("KAMUI_MOVE", KamuiMove, new HealIntent())
        {
            MustPerformOnceBeforeTransitioning = true,
            FollowUpState = kamuiAttack
        };
        kamuiAttack.FollowUpState = kamuiAttack;
        return new MonsterMoveStateMachine(
            [attack, rotation, blessing, _lunarState, lunarAttack, _kamuiState, kamuiAttack], attack);
    }

    public override bool ShouldStopCombatFromEnding() => !IsKamui || _isReviving;
    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature) => creature != Creature || IsKamui;
    public override bool ShouldAllowHitting(Creature creature) => creature != Creature || !_isReviving;

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented)
            return Task.CompletedTask;

        if (IsKamui)
        {
            GetKamuiAura()?.Extinguish();
            return Task.CompletedTask;
        }

        if (_isReviving)
            return Task.CompletedTask;

        AssertMutable();
        _isReviving = true;
        SetMoveImmediate(_phase == Phase.Maiden ? _lunarState : _kamuiState, forceTransition: true);
        return Task.CompletedTask;
    }

    private Task AttackMove(IReadOnlyList<Creature> targets) => DamageCmd.Attack(AttackDamage)
        .FromMonster(this)
        .WithAttackerAnim("Attack", 0f)
        .WithAttackerFx(null, NagatoAudio.AttackEvent)
        .WithHitFx("vfx/vfx_attack_blunt")
        .Execute(null);

    private async Task BlessingMove(IReadOnlyList<Creature> targets)
    {
        await AttackMove(targets);
        if (Creature.IsAlive)
            await PowerCmd.Apply<BlossomGracePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private async Task Revive(Phase phase)
    {
        _phase = phase;
        decimal hp = Creature.ScaleHpForMultiplayer(PhaseHp, CombatState.Encounter, CombatState.Players.Count, CombatState.RunState.CurrentActIndex);
        await CreatureCmd.SetMaxHp(Creature, phase == Phase.Lunar ? hp * 2 : hp);
        await CreatureCmd.Heal(Creature, hp);
        _isReviving = false;
    }

    private async Task LunarMove(IReadOnlyList<Creature> targets)
    {
        AssertMutable();
        if (Creature.GetCreatureNode()?.DeathAnimationTask is { } deathAnimation)
            await deathAnimation;

        await Revive(Phase.Lunar);
        await PowerCmd.Apply<LunarCyclePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
        await NNagatoBossIntroVfx.PlayAsync(this, L10NMonsterLookup(Id.Entry + ".lunar.banner"));
    }

    private async Task KamuiMove(IReadOnlyList<Creature> targets)
    {
        AssertMutable();
        if (Creature.GetCreatureNode()?.DeathAnimationTask is { } deathAnimation)
            await deathAnimation;

        NNagatoKamuiTransitionVfx? transition = NNagatoKamuiTransitionVfx.Start(
            this,
            L10NMonsterLookup(Id.Entry + ".kamui.cutinQuote"),
            L10NMonsterLookup(Id.Entry + ".kamui.banner"));

        if (transition != null)
            await transition.WaitForThunderClimaxAsync();
        else
            IgniteKamuiAura(withBurst: true);

        await Revive(Phase.Kamui);

        NagatoKamuiStormVfx.Ensure(this, instantFull: true)?
            .TriggerImmediateStrike(dramaticFork: true, playAudio: false, microShake: false);

        if (transition != null)
            await transition.WaitForFinishedAsync();

        if (!Creature.IsDead)
            TalkCmd.Play(L10NMonsterLookup(Id.Entry + ".kamui.dialogue"), Creature, VfxColor.Red, VfxDuration.Standard);
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        var idle = new AnimState("normal", isLooping: true);
        var advent = new AnimState("victory") { NextState = idle };
        var attack = new AnimState("attack") { NextState = idle };
        var cast = new AnimState("attack_left") { NextState = idle };
        var hit = new AnimState("touch") { NextState = idle };
        var dead = new AnimState("dead");
        var revive = new AnimState("skill") { NextState = idle };
        var animator = new CreatureAnimator(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Advent", advent);
        animator.AddAnyState("Attack", attack);
        animator.AddAnyState("Cast", cast);
        animator.AddAnyState("Hit", hit);
        animator.AddAnyState("Dead", dead);
        animator.AddAnyState("Revive", revive);
        return animator;
    }
}
