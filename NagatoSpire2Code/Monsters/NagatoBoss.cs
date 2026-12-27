using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Audio;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class NagatoBoss : ModMonsterTemplate
{
    private const int BombardmentDamage = 31;
    private const int BarrageDamage = 3;
    private const int BarrageHits = 8;
    private const int KamuiDamage = 20;
    public const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/nagato_boss.tscn";
    private const string AuraName = "KamuiAura";
    private MoveState _kamuiState = null!;
    private bool _isReviving;
    private bool _playedIntro;

    public bool IsKamui { get; private set; }
    public override int MinInitialHp => 900;
    public override int MaxInitialHp => MinInitialHp;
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
        if (_playedIntro || IsKamui || _isReviving || Creature.IsDead)
            return;
        _playedIntro = true;

        Creature.SetCurrentHpInternal(Creature.MaxHp / 3);
        var choiceContext = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<InvertedPrayerPower>(choiceContext, Creature, 1m, Creature, null);
        await PowerCmd.Apply<LunarCyclePower>(choiceContext, Creature, 1m, Creature, null);
        await PowerCmd.Apply<BlossomGracePower>(choiceContext, Creature, 1m, Creature, null);
        await PowerCmd.Apply<ArtifactPower>(choiceContext, Creature, 3m, Creature, null);
        await PowerCmd.Apply<HeavyArmorPower>(choiceContext, Creature, 2m, Creature, null);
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
        var opening = MemoryMove("VOW_MOVE", 0, Vow, new VowIntent(), new DebuffIntent(strong: true));
        var strike = MemoryMove("BOMBARDMENT_MOVE", 1, _ => Fire(BombardmentDamage), new SingleAttackIntent(BombardmentDamage));
        var barrage = MemoryMove("BARRAGE_MOVE", 2, _ => Fire(BarrageDamage, BarrageHits), new MultiAttackIntent(BarrageDamage, BarrageHits));
        var guard = MemoryMove("BASTION_MOVE", 3, Bastion, new DefendIntent(), new BuffIntent());
        var repeatStrike = new MoveState("BOMBARDMENT_MOVE_2", _ => Fire(BombardmentDamage), new SingleAttackIntent(BombardmentDamage));
        var repeatBarrage = new MoveState("BARRAGE_MOVE_2", _ => Fire(BarrageDamage, BarrageHits), new MultiAttackIntent(BarrageDamage, BarrageHits));
        var repeatGuard = new MoveState("BASTION_MOVE_2", Bastion, new DefendIntent(), new BuffIntent());
        opening.FollowUpState = strike;
        strike.FollowUpState = barrage;
        barrage.FollowUpState = guard;
        guard.FollowUpState = repeatStrike;
        repeatStrike.FollowUpState = repeatBarrage;
        repeatBarrage.FollowUpState = repeatGuard;
        repeatGuard.FollowUpState = repeatStrike;

        var kamuiAttack = new MoveState("KAMUI_BOMBARDMENT_MOVE", _ => Fire(KamuiDamage), new SingleAttackIntent(KamuiDamage));
        _kamuiState = new MoveState("KAMUI_MOVE", KamuiMove, new HealIntent())
        {
            MustPerformOnceBeforeTransitioning = true,
            FollowUpState = kamuiAttack
        };
        kamuiAttack.FollowUpState = kamuiAttack;
        return new MonsterMoveStateMachine([opening, strike, barrage, guard, repeatStrike, repeatBarrage, repeatGuard, _kamuiState, kamuiAttack], opening);
    }

    private MoveState MemoryMove(string id, int index, Func<IReadOnlyList<Creature>, Task> action, params AbstractIntent[] intents) =>
        new(id, async targets =>
        {
            await action(targets);
            await NagatoMemoryCmd.Choose(this, index);
        }, [.. intents, new MemoryIntent()]);

    private sealed class MemoryIntent : UnknownIntent
    {
        protected override string IntentPrefix => "NAGATO_SPIRE2_MEMORY";
        public override string GetAnimation(IEnumerable<Creature> targets, Creature owner) => "unknown";
    }

    private sealed class VowIntent() : StatusIntent(1)
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            new("intents", "NAGATO_SPIRE2_VOW.description");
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
        SetMoveImmediate(_kamuiState, forceTransition: true);
        return Task.CompletedTask;
    }

    private async Task Vow(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        await CardPileCmd.AddToCombatAndPreview<Enthralled>(targets, PileType.Hand, 1, null);
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<VulnerablePower>(context, targets, 3m, Creature, null);
        await PowerCmd.Apply<WeakPower>(context, targets, 3m, Creature, null);
        await PowerCmd.Apply<FrailPower>(context, targets, 3m, Creature, null);
    }

    private Task Fire(int damage, int hits = 1) => DamageCmd.Attack(damage)
        .WithHitCount(hits)
        .FromMonster(this)
        .WithAttackerAnim("Attack", 0f)
        .OnlyPlayAnimOnce()
        .WithAttackerFx(null, NagatoAudio.AttackEvent)
        .WithHitFx("vfx/vfx_attack_blunt")
        .Execute(null);

    private async Task Bastion(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        await CreatureCmd.GainBlock(Creature, 60m, ValueProp.Move, null);
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<StrengthPower>(context, Creature, 3m, Creature, null);
        decimal artifact = Creature.HasPower<ArtifactPower>() ? CombatState.Players.Count : 1m;
        await PowerCmd.Apply<ArtifactPower>(context, Creature, artifact, Creature, null);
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

        IsKamui = true;
        decimal hp = Creature.ScaleHpForMultiplayer(MaxInitialHp, CombatState.Encounter, CombatState.Players.Count, CombatState.RunState.CurrentActIndex);
        await CreatureCmd.SetMaxHp(Creature, hp);
        await CreatureCmd.Heal(Creature, hp);
        _isReviving = false;
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<HardenedShellPower>(context, Creature, 300m, Creature, null);
        await PowerCmd.Apply<HeavyArmorPower>(context, Creature, 3m, Creature, null);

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
