using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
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
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed partial class NagatoBoss : ModMonsterTemplate
{
    private static bool Deadly => AscensionHelper.HasAscension(AscensionLevel.DeadlyEnemies);
    private static int BombardmentDamage => Deadly ? 18 : 16;
    private static int BarrageDamage => Deadly ? 3 : 2;
    private static int BastionBlock => Deadly ? 40 : 32;
    private const int BarrageHits = 8;
    private const int Burns = 1;
    private const int CurseDuration = 99;
    private const string Awakening = "KAMUI_MOVE";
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
        Afflictions.Offbeat.ScenePath,
        Cards.Token.ReverseTide.TidePortraitPath,
        NSevenStarsVfx.StarShaderPath,
        NSevenStarsVfx.ThunderShaderPath,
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
        await PowerCmd.Apply<LunarCyclePower>(choiceContext, Creature, 1m, Creature, null);
        await PowerCmd.Apply<BlossomGracePower>(choiceContext, Creature, 1m, Creature, null);
        await PowerCmd.Apply<ArtifactPower>(choiceContext, Creature, 3m, Creature, null);
        await PowerCmd.Apply<HeavyArmorPower>(choiceContext, Creature, 2m, Creature, null);
        await PowerCmd.Apply<PlatingPower>(choiceContext, CombatState.PlayerCreatures, 5m, Creature, null);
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
            new MoveState("VOW_MOVE", Vow, new VowDebuffIntent(), new VowIntent()),
            Strike(0), Salvo(1), Guard(2), Strike(3), Salvo(null), Guard(null), Strike(null)
        ];
        for (int i = 0; i + 1 < memories.Length; i++)
            memories[i].FollowUpState = memories[i + 1];
        memories[^1].FollowUpState = memories[5];

        var stars = CreateStarMoves();
        var awaken = new MoveState(Awakening, KamuiMove, new HealIntent(), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true,
            FollowUpState = stars[0]
        };
        return new MonsterMoveStateMachine([.. memories, awaken, .. stars], memories[0]);
    }

    private MoveState MemoryMove(string id, int? chapter, Func<IReadOnlyList<Creature>, Task> action, params AbstractIntent[] intents) =>
        chapter is not int index ? new MoveState(id + "_2", action, intents) : new MoveState(index == 3 ? id + "_3" : id, async targets =>
        {
            await action(targets);
            await NagatoMemoryCmd.Choose(this, index);
        }, [.. intents, new MemoryIntent()]);

    private sealed class MemoryIntent : UnknownIntent
    {
        protected override string IntentPrefix => "NAGATO_SPIRE2_MEMORY";
        public override string GetAnimation(IEnumerable<Creature> targets, Creature owner) => "unknown";
    }

    private sealed class VowDebuffIntent() : DebuffIntent(strong: true)
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            var text = new LocString("intents", "NAGATO_SPIRE2_VOW_DEBUFF.description");
            text.Add("Amount", CurseDuration);
            return text;
        }
    }

    private sealed class VowIntent() : StatusIntent(6)
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            new("intents", "NAGATO_SPIRE2_VOW.description");
    }

    private sealed class BurnIntent(int count = Burns) : StatusIntent(count)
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

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        card.Type == CardType.Attack && card.Owner?.Creature.GetPower<TwinSalvoPower>() is { } limit
            ? Math.Min(playCount, limit.Remaining) : playCount;

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature,
        bool wasRemovalPrevented, float deathAnimLength) => ResolveDeath(creature, wasRemovalPrevented);

    internal Task ResolveDeath(Creature creature, bool wasRemovalPrevented)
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
        SetMoveImmediate((MoveState)MoveStateMachine!.States[Awakening], forceTransition: true);
        return NagatoMemoryEffects.EndPhase(CombatState);
    }

    private async Task Vow(IReadOnlyList<Creature> targets)
    {
        NagatoDecreeVfx.Cast(this);
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        var context = new BlockingPlayerChoiceContext();
        await PowerCmd.Apply<VulnerablePower>(context, targets, CurseDuration, Creature, null);
        await PowerCmd.Apply<WeakPower>(context, targets, CurseDuration, Creature, null);
        await PowerCmd.Apply<FrailPower>(context, targets, CurseDuration, Creature, null);
        foreach (var target in targets)
        {
            if (target.IsDead || target.Player is not { } player)
                continue;
            var draw = await CardPileCmd.AddGeneratedCardsToCombat(
                [CombatState.CreateCard<BadLuck>(player), CombatState.CreateCard<Regret>(player)], PileType.Draw, null);
            await CardPileCmd.AddGeneratedCardsToCombat(
                [CombatState.CreateCard<Normality>(player), CombatState.CreateCard<Decay>(player)], PileType.Hand, null);
            var discard = await CardPileCmd.AddGeneratedCardsToCombat(
                [CombatState.CreateCard<Enthralled>(player), CombatState.CreateCard<Greed>(player)], PileType.Discard, null);
            if (LocalContext.IsMe(player))
                CardCmd.PreviewCardPileAdd([.. draw, .. discard]);
        }
    }

    private Task Fire(int damage, int hits = 1, bool climax = false) => NagatoDecreeVfx.Strike(this,
        DamageCmd.Attack(damage).WithHitCount(hits).FromMonster(this), hits, climax).Execute(null);

    private async Task Bombardment(IReadOnlyList<Creature> targets)
    {
        await Fire(BombardmentDamage);
        if (Creature.IsAlive)
            await CreatureCmd.GainBlock(Creature, 12m, ValueProp.Move, null);
    }

    private async Task Barrage(IReadOnlyList<Creature> targets)
    {
        await Fire(BarrageDamage, BarrageHits);
        if (Creature.IsAlive)
            await CardPileCmd.AddToCombatAndPreview<Burn>(targets.Where(t => t.IsAlive), PileType.Discard, Burns, null);
    }

    private async Task Bastion(IReadOnlyList<Creature> targets)
    {
        NagatoDecreeVfx.Cast(this);
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.4f);
        await CreatureCmd.GainBlock(Creature, BastionBlock, ValueProp.Move, null);
        var context = new ThrowingPlayerChoiceContext();
        await PowerCmd.Apply<StrengthPower>(context, Creature, 1m, Creature, null);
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
        await PowerCmd.Apply<SevenStarsPower>(context, Creature, 7 + 6 * (CombatState.Players.Count - 1), Creature, null);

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
