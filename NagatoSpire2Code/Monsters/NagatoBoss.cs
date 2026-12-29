using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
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
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class NagatoBoss : ModMonsterTemplate
{
    private static bool Deadly => AscensionHelper.HasAscension(AscensionLevel.DeadlyEnemies);
    private static int BombardmentDamage => Deadly ? 38 : 34;
    private static int BarrageDamage => Deadly ? 5 : 4;
    private const int BarrageHits = 8;
    private const int Burns = 2;
    private const string Awakening = "KAMUI_MOVE";
    private const string Shatter = "KAMUI_SHATTER_MOVE";
    public const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/nagato_boss.tscn";
    private const string AuraName = "KamuiAura";
    private bool _isReviving;
    private bool _playedIntro;

    public bool IsKamui { get; private set; }
    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 990, 900);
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
        .. NagatoDecreeVfx.AssetPaths,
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
        MoveState Strike(int? chapter) => MemoryMove("BOMBARDMENT_MOVE", chapter, Bombardment,
            new SingleAttackIntent(BombardmentDamage), new DefendIntent());
        MoveState Salvo(int? chapter) => MemoryMove("BARRAGE_MOVE", chapter, Barrage,
            new MultiAttackIntent(BarrageDamage, BarrageHits), new BurnIntent());
        MoveState Guard(int? chapter) => MemoryMove("BASTION_MOVE", chapter, Bastion, new DefendIntent(), new BuffIntent());
        MoveState[] memories =
        [
            MemoryMove("VOW_MOVE", 0, Vow, new VowIntent(), new DebuffIntent(strong: true)),
            Strike(1), Salvo(2), Guard(3), Strike(null), Salvo(null), Guard(null)
        ];
        for (int i = 0; i + 1 < memories.Length; i++)
            memories[i].FollowUpState = memories[i + 1];
        memories[^1].FollowUpState = memories[4];

        var guns = new KamuiCrossfire();
        CrossfireMove Volley(string id, KamuiOrder order) => new(id, this, guns, order,
            _ => Fire(guns.SalvoDamage(Deadly, order), guns.Hits), new VolleyIntent(guns, order));
        var first = Volley("KAMUI_ATTACK_MOVE", KamuiOrder.Attack);
        var second = Volley("KAMUI_SKILL_MOVE", KamuiOrder.Skill);
        var eclipse = new CrossfireMove("KAMUI_ECLIPSE_MOVE", this, guns, KamuiOrder.Eclipse,
            _ => Fire(guns.EclipseDamage(Deadly), climax: true), new EclipseIntent(guns));
        var broken = new CrossfireMove(Shatter, this, guns, KamuiOrder.Eclipse, ShatterMove, new StunIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };
        var judgment = new ConditionalBranchState("KAMUI_JUDGMENT");
        judgment.AddState(broken, () => guns.Broken);
        judgment.AddState(eclipse, () => true);
        var awaken = new MoveState(Awakening, KamuiMove, new HealIntent(), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true,
            FollowUpState = first
        };
        first.FollowUpState = second;
        second.FollowUpState = judgment;
        eclipse.FollowUpState = broken.FollowUpState = first;
        return new MonsterMoveStateMachine([.. memories, awaken, first, second, judgment, eclipse, broken], memories[0]);
    }

    private MoveState MemoryMove(string id, int? chapter, Func<IReadOnlyList<Creature>, Task> action, params AbstractIntent[] intents) =>
        chapter is not int index ? new MoveState(id + "_2", action, intents) : new MoveState(id, async targets =>
        {
            await action(targets);
            await NagatoMemoryCmd.Choose(this, index);
        }, [.. intents, new MemoryIntent()]);

    private sealed class CrossfireMove(string id, NagatoBoss boss, KamuiCrossfire guns, KamuiOrder order,
        Func<IReadOnlyList<Creature>, Task> action, AbstractIntent intent) : MoveState(id, action, intent)
    {
        internal KamuiCrossfire Guns => guns;

        public override void OnEnterState()
        {
            if (boss.MoveStateMachine != null)
                guns.Begin(order, boss.CombatState.PlayerCreatures.Count(player => player.IsAlive));
        }

        public override void OnExitState()
        {
            base.OnExitState();
            if (boss.Creature.IsStunned)
                NKamuiCrossfire.Refresh(boss.CombatState, null);
        }
    }

    private sealed class VolleyIntent : MultiAttackIntent
    {
        private readonly KamuiOrder _order;

        internal VolleyIntent(KamuiCrossfire guns, KamuiOrder order) : base(0, () => guns.Hits)
        {
            _order = order;
            DamageCalc = () => guns.SalvoDamage(Deadly, order);
        }

        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            CrossfireDescription(_order, GetSingleDamage(targets, owner), Repeats);
    }

    private sealed class EclipseIntent(KamuiCrossfire guns) : SingleAttackIntent(() => guns.EclipseDamage(Deadly))
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            CrossfireDescription(KamuiOrder.Eclipse, GetSingleDamage(targets, owner), 1);
    }

    private static LocString CrossfireDescription(KamuiOrder order, int damage, int hits)
    {
        var text = new LocString("intents", $"NAGATO_SPIRE2_KAMUI_{order.ToString().ToUpperInvariant()}.description");
        text.Add("Damage", damage);
        text.Add("Hits", hits);
        text.Add("Reduction", Deadly ? 11 : 10);
        return text;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (IsKamui && side == CombatSide.Player && Creature.IsAlive)
            NKamuiCrossfire.Refresh(combatState, (NextMove as CrossfireMove)?.Guns);
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsKamui || Creature.IsDead || CombatState.CurrentSide != CombatSide.Player ||
            NextMove is not CrossfireMove move || cardPlay.Player.Creature.CombatState != CombatState)
            return Task.CompletedTask;

        var guns = move.Guns;
        int before = guns.Total;
        if (!guns.Record(cardPlay.Card.Type))
            return Task.CompletedTask;

        if (guns.Broken && guns.Order == KamuiOrder.Eclipse)
            SetMoveImmediate((MoveState)MoveStateMachine!.States[Shatter], forceTransition: true);
        if (guns.Total > before)
            NagatoDecreeVfx.Intercept(this);
        NKamuiCrossfire.Refresh(CombatState, guns);
        return Task.CompletedTask;
    }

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

    private sealed class BurnIntent() : StatusIntent(Burns)
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var text = new LocString("intents", "NAGATO_SPIRE2_KAMUI_BURN.description");
            text.Add("CardCount", CardCount);
            return text;
        }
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
            NKamuiCrossfire.Refresh(CombatState, null);
            GetKamuiAura()?.Extinguish();
            return Task.CompletedTask;
        }

        if (_isReviving)
            return Task.CompletedTask;

        AssertMutable();
        _isReviving = true;
        SetMoveImmediate((MoveState)MoveStateMachine!.States[Awakening], forceTransition: true);
        return Task.CompletedTask;
    }

    private async Task Vow(IReadOnlyList<Creature> targets)
    {
        NagatoDecreeVfx.Cast(this);
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        await CardPileCmd.AddToCombatAndPreview<Enthralled>(targets, PileType.Hand, 1, null);
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<VulnerablePower>(context, targets, 3m, Creature, null);
        await PowerCmd.Apply<WeakPower>(context, targets, 3m, Creature, null);
        await PowerCmd.Apply<FrailPower>(context, targets, 3m, Creature, null);
    }

    private Task Fire(int damage, int hits = 1, bool climax = false) => NagatoDecreeVfx.Strike(this,
        DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this), hits, climax).Execute(null);

    private async Task Bombardment(IReadOnlyList<Creature> targets)
    {
        await Fire(BombardmentDamage);
        if (Creature.IsAlive)
            await CreatureCmd.GainBlock(Creature, 30m, ValueProp.Move, null);
    }

    private async Task Barrage(IReadOnlyList<Creature> targets)
    {
        await Fire(BarrageDamage, BarrageHits);
        if (Creature.IsAlive)
            await CardPileCmd.AddToCombatAndPreview<Burn>(targets.Where(t => t.IsAlive), PileType.Discard, Burns, null);
    }

    private Task ShatterMove(IReadOnlyList<Creature> targets)
    {
        NagatoDecreeVfx.Shatter(this);
        return CreatureCmd.TriggerAnim(Creature, "Hit", 0.4f);
    }

    private async Task Bastion(IReadOnlyList<Creature> targets)
    {
        NagatoDecreeVfx.Cast(this);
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
        int baseHp = AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 960, 900);
        decimal hp = Creature.ScaleHpForMultiplayer(baseHp, CombatState.Encounter, CombatState.Players.Count, CombatState.RunState.CurrentActIndex);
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
