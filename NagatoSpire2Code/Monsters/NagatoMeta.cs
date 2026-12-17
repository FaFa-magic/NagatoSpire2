using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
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
    private const int Damage = 20;
    private const int CardsPerPile = 3;

    private bool ShowRetreatTips => MoveStateMachine == null || VanishingTidePower.ForLocalPlayer(Creature)?.Offscreen != true;

    private sealed class RetreatAttackIntent(NagatoMeta boss) : SingleAttackIntent(Damage)
    {
        public override bool HasIntentTip => boss.ShowRetreatTips;
    }

    private sealed class RetreatBuffIntent(NagatoMeta boss) : BuffIntent
    {
        public override bool HasIntentTip => boss.ShowRetreatTips;
    }

    public override int MinInitialHp => 800;
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    protected override string AttackSfx => NagatoAudio.AttackEvent;
    public override string DeathSfx => NagatoAudio.DeathEvent;

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        NMirrorSeaChase.Attach(Creature);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var veil = new MoveState("VEIL_MOVE", VeilMove, new BuffIntent(), new StatusIntent(CardsPerPile * 2));
        var retreat = new MoveState("RETREAT_MOVE", RetreatMove, new RetreatAttackIntent(this), new RetreatBuffIntent(this));
        veil.FollowUpState = retreat;
        retreat.FollowUpState = retreat;
        return new MonsterMoveStateMachine([veil, retreat], veil);
    }

    private async Task VeilMove(IReadOnlyList<Creature> targets)
    {
        await CreatureCmd.TriggerAnim(Creature, "Cast", 0.45f);
        var context = new ThrowingPlayerChoiceContext();
        foreach (var target in targets)
        {
            var tide = (VanishingTidePower)ModelDb.Power<VanishingTidePower>().ToMutable();
            tide.Target = target;
            await PowerCmd.Apply(context, tide, Creature, 1m, Creature, null);
        }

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

    private async Task RetreatMove(IReadOnlyList<Creature> targets)
    {
        await DamageCmd.Attack(Damage)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f)
            .WithAttackerFx(null, AttackSfx)
            .WithAttackerFx(() => NMirrorSeaSalvo.Create(Creature))
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);

        if (Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
            return;

        var context = new ThrowingPlayerChoiceContext();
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
