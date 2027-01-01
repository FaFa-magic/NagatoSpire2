using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Audio;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using NagatoSpire2.NagatoSpire2Code.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class NagatoMeta : ModMonsterTemplate
{
    private const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/nagato_meta.tscn";
    private const int SalvoDamage = 28;
    private const int TwinDamage = 9;
    private const int BreachDamage = 15;
    private const int CardsPerPile = 3;

    private bool ShowIntentTips => MoveStateMachine == null || VanishingTidePower.ForLocalPlayer(Creature)?.Offscreen != true;

    private sealed class SalvoIntent(NagatoMeta boss, int damage) : SingleAttackIntent(damage)
    {
        public override bool HasIntentTip => boss.ShowIntentTips;
    }

    private sealed class TwinSalvoIntent(NagatoMeta boss) : MultiAttackIntent(TwinDamage, 2)
    {
        public override bool HasIntentTip => boss.ShowIntentTips;
    }

    private sealed class TideBuffIntent(NagatoMeta boss) : BuffIntent
    {
        public override bool HasIntentTip => boss.ShowIntentTips;
    }

    private sealed class BroadsideDebuffIntent(NagatoMeta boss) : DebuffIntent
    {
        public override bool HasIntentTip => boss.ShowIntentTips;
    }

    private sealed class GuardIntent(NagatoMeta boss) : DefendIntent
    {
        public override bool HasIntentTip => boss.ShowIntentTips;
    }

    private sealed class PursuitIntent(NagatoMeta boss) : StatusIntent(1)
    {
        public override bool HasIntentTip => boss.ShowIntentTips;
    }

    private sealed class TideBranch(MoveState[] attacks, MoveState guard) : MonsterState
    {
        public override string Id => "TIDE_BRANCH";
        public override bool ShouldAppearInLogs => false;

        public override string GetNextState(Creature owner, Rng rng)
        {
            var history = owner.Monster!.MoveStateMachine!.StateLog;
            int lastGuard = history.LastIndexOf(guard);
            var remaining = attacks.Where(move => history.LastIndexOf(move) <= lastGuard).ToArray();
            return remaining.Length == 0 ? guard.Id : remaining[rng.NextInt(remaining.Length)].Id;
        }

        public override void RegisterStates(Dictionary<string, MonsterState> monsterStates) => monsterStates.Add(Id, this);
    }

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 400, 380);
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    public override string DeathSfx => NagatoAudio.MetaDeathEvent;

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<HeavyArmorPower>(new ThrowingPlayerChoiceContext(), Creature, 3m, Creature, null);
        NMirrorSeaChase.Attach(Creature);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var veil = new MoveState("VEIL_MOVE", VeilMove, new BuffIntent(), new StatusIntent(CardsPerPile * 2));
        var breakwater = new MoveState("BREAKWATER_MOVE", BreakwaterMove,
            new GuardIntent(this), new PursuitIntent(this), new TideBuffIntent(this));
        MoveState[] attacks =
        [
            new("RETREAT_MOVE", targets => Fire(targets, "retreat", SalvoDamage), new SalvoIntent(this, SalvoDamage), new TideBuffIntent(this)),
            new("TWIN_SALVO_MOVE", targets => Fire(targets, "twin_salvo", TwinDamage, 2, ModelDb.Power<FrailPower>()),
                new TwinSalvoIntent(this), new BroadsideDebuffIntent(this), new TideBuffIntent(this)),
            new("BREACH_MOVE", targets => Fire(targets, "breach", BreachDamage, 1, ModelDb.Power<VulnerablePower>()),
                new SalvoIntent(this, BreachDamage), new BroadsideDebuffIntent(this), new TideBuffIntent(this))
        ];
        var next = new TideBranch(attacks, breakwater);
        veil.FollowUpState = next;
        breakwater.FollowUpState = next;
        foreach (var move in attacks)
            move.FollowUpState = next;
        return new MonsterMoveStateMachine([veil, next, .. attacks, breakwater], veil);
    }

    private async Task VeilMove(IReadOnlyList<Creature> targets)
    {
        NagatoAudio.PlayMetaVoice("veil");
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.45f);
        var context = new ThrowingPlayerChoiceContext();
        int distance = VanishingTidePower.InitialDistance;
#if !STS2_111
        if (CombatState.RunState.GameMode == GameMode.Dread)
            distance = 2;
#endif
        foreach (var target in targets)
        {
            var tide = (VanishingTidePower)ModelDb.Power<VanishingTidePower>().ToMutable();
            tide.Target = target;
            await PowerCmd.Apply(context, tide, Creature, distance + 1, Creature, null);
        }

        if (distance > VanishingTidePower.InitialDistance)
            await NMirrorSeaChase.Move(Creature, Creature);

        foreach (var target in targets)
        {
            if (target.Player is not { } player || target.IsDead)
                continue;

            var cards = new List<CardPileAddResult>();
            foreach (var pile in new[] { PileType.Draw, PileType.Discard })
            {
                for (int i = 0; i < CardsPerPile; i++)
                {
                    var card = CombatState.CreateCard<Pursuit>(player);
                    cards.Add(await CardPileCmd.AddGeneratedCardToCombat(card, pile, null, CardPilePosition.Random));
                }
            }

            if (LocalContext.IsMe(player))
            {
                CardCmd.PreviewCardPileAdd(cards);
                await Cmd.Wait(1f);
            }
        }
    }

    private async Task BreakwaterMove(IReadOnlyList<Creature> targets)
    {
        NagatoAudio.PlayMetaVoice("breakwater");
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.45f);
        await CreatureCmd.GainBlock(Creature, 40m, ValueProp.Move, null);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 3m, Creature, null);
        foreach (var target in targets)
        {
            if (target.Player is not { } player || target.IsDead)
                continue;

            var card = CombatState.CreateCard<Pursuit>(player);
            var added = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, null, CardPilePosition.Top);
            if (LocalContext.IsMe(player))
                CardCmd.PreviewCardPileAdd([added]);
        }
    }

    private async Task Fire(IReadOnlyList<Creature> targets, string voice, int damage, int hits = 1, PowerModel? debuff = null)
    {
        NagatoAudio.PlayMetaVoice(voice);
        await DamageCmd.Attack(damage)
            .WithHitCount(hits)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .OnlyPlayAnimOnce()
            .WithAttackerFx(() => NMirrorSeaSalvo.Create(Creature))
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);

        if (Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
            return;

        var context = new ThrowingPlayerChoiceContext();
        if (debuff != null)
            foreach (var target in targets.Where(target => target.IsAlive))
                await PowerCmd.Apply(context, debuff.ToMutable(), target, 2m, Creature, null);

        foreach (var tide in Creature.Powers.OfType<VanishingTidePower>().ToArray())
            await PowerCmd.ModifyAmount(context, tide, 1m, Creature, null);

        await NMirrorSeaChase.Move(Creature, Creature);
    }

    internal async Task Pursue(PlayerChoiceContext context, Pursuit card)
    {
        var player = card.Owner.Creature;
        if (VanishingTidePower.For(Creature, player) is not { Distance: > 0 } tide)
            return;

        await PowerCmd.ModifyAmount(context, tide, -1m, player, card);
        await NMirrorSeaChase.Move(Creature, player);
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
        animator.AddAnyState("Attack", new AnimState("attack_main") { NextState = idle });
        animator.AddAnyState("Cast", new AnimState("skill") { NextState = idle });
        animator.AddAnyState("Retreat", new AnimState("move_left") { NextState = idle });
        animator.AddAnyState("Hit", new AnimState("touch") { NextState = idle });
        animator.AddAnyState("Dead", new AnimState("dead"));
        return animator;
    }
}
