using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NMirrorSeaChase : Node2D
{
    public const string DangerTexturePath = "res://NagatoSpire2/images/vfx/mirror_sea_danger.svg";
    private const string LayerName = "NagatoMetaChase";
    private readonly Dictionary<NCreature, Vector2> _origins = [];
    private NCombatRoom _room = null!;
    private NMoonlitPassage _stage = null!;
    private NCreature _boss = null!;
    private NCreature? _player;
    private Sprite2D? _danger;
    private VanishingTidePower? _localTide;
    private float _dangerAge;
    private Vector2 _bodyOrigin;
    private float _steps;
    private float _fade;
    private float _pulse;
    private Vector2 _wake;
    private float _age;

    public static void Attach(Creature boss)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance is not { } room ||
            room.Background is not NMoonlitPassage stage ||
            room.GetCreatureNode(boss) is not { } node)
            return;

        var chase = new NMirrorSeaChase
        {
            Name = LayerName,
            _room = room,
            _stage = stage,
            _boss = node,
            _bodyOrigin = node.Body.Position
        };
        foreach (var actor in room.CreatureNodes)
            if (!actor.Entity.IsPet)
                chase._origins[actor] = actor.Position;
        room.BackCombatVfxContainer.AddChildSafely(chase);
    }

    public override void _Ready()
    {
        _player = _room.CreatureNodes.FirstOrDefault(actor => LocalContext.IsMe(actor.Entity));
        if (_player == null)
            return;

        _localTide = VanishingTidePower.ForLocalPlayer(_boss.Entity);
        _danger = new Sprite2D
        {
            Name = "MirrorSeaDanger",
            Texture = ResourceLoader.Load<Texture2D>(DangerTexturePath),
            Visible = false
        };
        _player.AddChildSafely(_danger);
        if (_player.OrbManager is { } orbs && orbs.GetParent() == _player)
            _player.MoveChild(_danger, orbs.GetIndex());
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_danger))
            _danger!.QueueFree();
    }

    public static Task Move(Creature boss, Creature mover)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance is not { } room ||
            room.BackCombatVfxContainer.GetNodeOrNull<NMirrorSeaChase>(LayerName) is not { } chase ||
            VanishingTidePower.ForLocalPlayer(boss) is not { } local)
            return Task.CompletedTask;

        return chase.Travel(mover, local);
    }

    private static Vector2 BossPosition(Vector2 origin, int distance)
    {
        int step = Math.Min(distance, VanishingTidePower.OffscreenDistance - 1) - VanishingTidePower.InitialDistance;
        return origin + Vector2.Right * (step * 196f);
    }

    internal static Transform2D BarrageHitboxTransform(NCreature target, Creature shooter)
    {
        var transform = target.Hitbox.GetGlobalTransformWithCanvas();
        if (VanishingTidePower.For(target.Entity, shooter) is { } tide &&
            NCombatRoom.Instance?.BackCombatVfxContainer.GetNodeOrNull<NMirrorSeaChase>(LayerName) is { } chase &&
            target == chase._boss && chase._origins.TryGetValue(target, out var origin) &&
            target.GetParent() is CanvasItem parent)
        {
            var offset = BossPosition(origin, tide.Distance) - target.Position;
            transform.Origin += parent.GetGlobalTransformWithCanvas().BasisXform(offset);
        }
        return transform;
    }

    private async Task Travel(Creature mover, VanishingTidePower local)
    {
        bool retreat = mover == _boss.Entity;
        bool pursuit = LocalContext.IsMe(mover);
        _localTide = local;
        _boss.IntentContainer.Visible = !local.Offscreen;
        float start = _steps;
        if (pursuit)
            _steps++;

        var motions = new List<(NCreature, Vector2, Vector2, bool)>();
        foreach (var actor in _room.CreatureNodes)
        {
            if (!actor.Entity.IsAlive || actor.Entity.IsPet)
                continue;

            _origins.TryAdd(actor, actor.Position);
            var origin = _origins[actor];
            if (actor == _boss)
            {
                motions.Add((actor, actor.Position, BossPosition(origin, local.Distance), false));
                continue;
            }

            var player = actor.Entity;
            if (VanishingTidePower.For(_boss.Entity, player) is not { } tide)
                continue;

            float offset = 225f * Mathf.Tanh((local.Distance - tide.Distance) * 0.74f);
            float minX = 96 - actor.GlobalPosition.X + actor.Position.X;
            float x = Mathf.Max(origin.X + offset, Mathf.Min(origin.X, minX));
            var target = new Vector2(x, origin.Y);
            motions.Add((actor, actor.Position, target, player == mover));
            foreach (var pet in player.Pets)
            {
                if (!pet.IsAlive || _room.GetCreatureNode(pet) is not { } follower)
                    continue;
                var relative = follower.Position - actor.Position;
                motions.Add((follower, follower.Position, target + relative, player == mover));
            }
        }

        var speed = SaveManager.Instance.PrefsSave.FastMode;
        var oldBody = _boss.Body.Position;
        var newBody = _bodyOrigin + Vector2.Right * (local.Offscreen ? 780f : 0);
        float oldFade = _fade;
        var runner = _room.GetCreatureNode(mover);

        void Frame(float t)
        {
            if (!IsInstanceValid(_boss) || !IsInstanceValid(_stage))
                return;

            float u = t * t * (3 - 2 * t);
            float kick = Mathf.Sin(Mathf.Pi * t);
            foreach (var (actor, from, to, running) in motions)
            {
                if (!IsInstanceValid(actor))
                    continue;
                actor.Position = from.Lerp(to, u);
                if (running)
                    actor.Position += new Vector2(62 * Mathf.Sin(t * Mathf.Tau), -23 * kick);
            }
            _fade = Mathf.Lerp(oldFade, local.Offscreen ? 1 : 0, u);
            _boss.Body.Position = oldBody.Lerp(newBody, u) + Vector2.Up * (retreat ? kick * 33 : 0);
            _boss.Body.SelfModulate = Colors.White with { A = 1f - _fade };
            _stage.Follow(Mathf.Lerp(start, _steps, u), pursuit ? kick : 0);
            _pulse = retreat && oldFade == 1 ? 0 : kick;
            if (IsInstanceValid(runner))
                _wake = ToLocal(runner!.VfxSpawnPosition) + (retreat ? _boss.Body.Position - _bodyOrigin : Vector2.Zero);
        }

        if (speed == FastModeType.Instant)
        {
            Frame(1);
            return;
        }

        bool run = mover.Player?.Character is NagatoCharacter && runner?.Visuals.SpineBody?.HasAnimation("move") == true;
        if (retreat)
            _boss.SetAnimationTrigger("Retreat");
        else if (run)
            runner!.SetAnimationTrigger("Pursue");
        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(Frame), 0f, 1f, speed == FastModeType.Fast ? 0.32 : 0.62);
        await GameApi.Current.AwaitTween(tween, this);
        if ((retreat || run) && IsInstanceValid(runner) && mover.IsAlive)
            runner!.SetAnimationTrigger("Idle");
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_boss) || _boss.Entity.IsDead)
        {
            if (IsInstanceValid(_boss) && IsInstanceValid(_boss.Body) && _fade > 0)
            {
                _boss.Body.Position = _bodyOrigin;
                _boss.Body.SelfModulate = Colors.White;
            }
            QueueFree();
            return;
        }
        UpdateDanger((float)delta);
        _age += (float)delta;
        QueueRedraw();
    }

    private void UpdateDanger(float delta)
    {
        if (_danger == null || !IsInstanceValid(_danger) || _player == null)
            return;

        if (_localTide?.Offscreen != true || _player.Entity.IsDead ||
            _player.Entity.Player is not { PlayerCombatState.Phase: not PlayerTurnPhase.None } player ||
            !CombatManager.Instance.IsPartOfPlayerTurn(player) || _boss.Entity.Monster?.IntendsToAttack != true)
        {
            _danger.Visible = false;
            _dangerAge = 0f;
            return;
        }

        _dangerAge += delta;
        float beat = Mathf.Sin(_dangerAge * 5f);
        float burst = Mathf.Exp(-_dangerAge * 13f);
        _danger.GlobalPosition = _player.GetTopOfHitbox() + Vector2.Up * (50f + 2f * beat);
        _danger.Scale = Vector2.One * (0.28f + 0.009f * beat + 0.085f * burst);
        _danger.SelfModulate = new Color(1f, 1f + 0.7f * burst, 1f, 0.94f + 0.06f * beat);
        _danger.Visible = true;
    }

    public override void _Draw()
    {
        foreach (var actor in _room.CreatureNodes)
        {
            if (!IsInstanceValid(actor) || actor.Entity.IsDead)
                continue;
            float visibility = actor == _boss ? 1 - _fade : 1;
            DrawSetTransform(ToLocal(actor.GlobalPosition), 0, new Vector2(1, 0.14f));
            for (int i = 1; i <= 4; i++)
                DrawCircle(Vector2.Zero, actor.Visuals.Bounds.Size.X * (0.15f + i * 0.085f),
                    new Color(0.018f, 0.005f, 0.043f, 0.29f * visibility));
        }
        DrawSetTransform(Vector2.Zero);
        if (_pulse > 0.01f)
        {
            for (int i = 0; i < 3; i++)
            {
                float sign = i == 1 ? -1 : 1;
                var prev = _wake;
                for (int j = 1; j <= 26; j++)
                {
                    float t = j / 26f;
                    var point = _wake + new Vector2(-t * (510 + 71 * i),
                        sign * Mathf.Sin(t * 5 + i * 0.75f) * (80 + 20 * i) * (1 - t * 0.6f));
                    float strength = _pulse * (1 - t);
                    DrawLine(prev, point, new Color(1f, 0.03f, 0.14f, strength * 0.46f), 32 * strength + 1, true);
                    DrawLine(prev, point, new Color(1f, 0.75f, 0.58f, strength), 5 * strength + 1, true);
                    prev = point;
                }
            }
            for (int i = 0; i < 32; i++)
            {
                float x = 600 * Mathf.PosMod(i * 0.618f + _age * 1.8f, 1);
                var p = _wake + new Vector2(-x, 130 * Mathf.Sin(i * 7.13f + _age));
                DrawLine(p, p + Vector2.Right * (48 + i * 4),
                    new Color(1, i % 3 == 0 ? 0.72f : 0.09f, 0.24f, _pulse * (1 - x / 600)), 3, true);
            }
        }
        if (_fade <= 0)
            return;

        var center = ToLocal(_boss.VfxSpawnPosition);
        float crossing = 4 * _fade * (1 - _fade);
        if (crossing > 0.01f)
        {
            DrawSetTransform(center, -0.21f, new Vector2(0.34f, 1));
            for (int i = 0; i < 4; i++)
            {
                float angle = _age * 6 + i * Mathf.Pi / 2;
                DrawArc(Vector2.Zero, 260 * crossing, angle, angle + 1.4f, 24,
                    new Color(1f, 0.055f, 0.16f, 0.7f * crossing), 38f, true);
                DrawArc(Vector2.Zero, 260 * crossing, angle, angle + 1.39f, 24,
                    new Color(1f, 0.91f, 0.66f, crossing), 6f, true);
            }
            DrawSetTransform(Vector2.Zero);
        }
        float beat = Mathf.Sin(4f * _age);
        float radius = 60 + beat * 2;
        DrawCircle(center, radius, new Color(0.06f, 0.02f, 0.08f, 0.88f * _fade));
        DrawArc(center, radius, 0, Mathf.Tau, 64, new Color(1, 0.21f, 0.25f, _fade), 3, true);
        for (int i = 0; i < 5; i++)
        {
            float angle = i * Mathf.Tau / 5 + _age * 0.43f;
            var gold = new Color(1f, 0.73f, 0.39f, _fade);
            DrawArc(center, radius + 8, angle + 0.11f, angle + 1.14f, 16, gold, 1.5f, true);
            var bud = center + Vector2.FromAngle(angle) * (radius + 8);
            for (int j = 0; j < 5; j++)
                DrawCircle(bud + Vector2.FromAngle(j * Mathf.Tau / 5 + angle) * 4.4f, 3.6f,
                    new Color(1, 0.19f, 0.32f, _fade), true, -1, true);
            DrawCircle(bud, 2.4f, gold);
        }
        for (int i = 0; i < 3; i++)
        {
            var point = center + Vector2.Right * (i * 21 - 12 + beat * 6);
            var color = new Color(1, 0.24f + i * 0.27f, 0.28f, _fade);
            DrawLine(point + new Vector2(-17, -22), point, color, 6, true);
            DrawLine(point + new Vector2(-17, 22), point, color, 6, true);
        }
    }
}
