using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace NagatoSpire2.NagatoSpire2Code.Monsters;

[RegisterMonster]
public sealed class MetaAircraft : ModMonsterTemplate
{
    private const string VisualsScenePath = "res://NagatoSpire2/scenes/monsters/meta_aircraft.tscn";
    private int StrafeDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);
    private int DiveDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 25, 22);

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 35, 30);
    public override int MaxInitialHp => MinInitialHp;
    public override MonsterAssetProfile AssetProfile => new(VisualsScenePath);
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Concat(NTaihouStrikeVfx.AssetPaths);
    public override string DeathSfx => "event:/sfx/enemy/enemy_attacks/living_fog/living_fog_explode";

    protected override NCreatureVisuals? TryCreateCreatureVisuals() =>
        RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(VisualsScenePath);

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        if (Creature.GetCreatureNode()?.Visuals.Body is { } body)
            StartFlight(body);

        await PowerCmd.Apply<MinionPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private void StartFlight(Node2D body)
    {
        bool port = Creature.SlotName is "Port" or "PortReserve";
        body.GetNode<Sprite2D>("Port").Visible = port;
        body.GetNode<Sprite2D>("Starboard").Visible = !port;
        float period = port ? 0.95f : 1.15f;
        var hover = body.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        hover.TweenProperty(body, "position:y", -65f, period);
        hover.TweenProperty(body, "position:y", -85f, period);
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strafe = new MoveState("STRAFE_MOVE", _ => Attack(false), new MultiAttackIntent(StrafeDamage, 2));
        var dive = new MoveState("DIVE_MOVE", _ => Attack(true), new DeathBlowIntent(() => DiveDamage));
        strafe.FollowUpState = dive;
        return new MonsterMoveStateMachine([strafe, dive], strafe);
    }

    private async Task Attack(bool dive)
    {
        if (Creature.GetCreatureNode()?.Visuals.Body is { } body)
        {
            var motion = body.CreateTween().SetTrans(Tween.TransitionType.Quad);
            motion.TweenProperty(body, "position:x", dive ? -145f : -55f, 0.2f);
            motion.TweenProperty(body, "position:x", 0f, 0.22f);
        }

        await DamageCmd.Attack(dive ? DiveDamage : StrafeDamage)
            .WithHitCount(dive ? 1 : 2)
            .FromMonster(this)
            .WithAttackerAnim("Attack", 0.23f)
            .WithAttackerFx(() => NTaihouStrikeVfx.Launch(Creature, 0.23f))
            .WithHitVfxNode(target => NTaihouStrikeVfx.Impact(target, dive ? 1.15f : 0.65f))
            .Execute(null);
        if (dive && Creature.IsAlive)
        {
            NTaihouStrikeVfx.Blossom(Creature);
            await CreatureCmd.Kill(Creature);
        }
    }
}
