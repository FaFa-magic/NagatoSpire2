using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;

public partial class NShrineApproach : NCombatBackground
{
    [Export] public Texture2D TreeArt { get; set; } = null!;
    [Export] public Shader StoneShader { get; set; } = null!;
    [Export] public Shader LacquerShader { get; set; } = null!;

    internal const float Stride = 13.4f;
    private readonly MeshInstance3D[] _pillars = new MeshInstance3D[2];
    private readonly float[] _impact = [-1, -1];
    private Camera3D _camera = null!;
    private SubViewport? _pillarView;
    private GradientTexture2D _light = null!;
    private float _travel;
    private float _time;
    private float _gust;
    private static readonly Vector2[] Petal =
    [
        new(-1,0), new(-.54f,-.76f), new(.46f,-.94f), new(1,-.57f),
        new(.66f,0), new(1,.54f), new(.22f,1), new(-.57f,.68f)
    ];

    public override void _Ready()
    {
        var world = GetNode<SubViewport>("Diorama");
        _camera = world.GetNode<Camera3D>("Camera");
        var sky = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoTexture = TreeArt,
            AlbedoColor = new Color("f0e3f7")
        };
        world.AddChild(new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(600, 337.5f) },
            Position = new Vector3(Stride * 1.25f, -5, -210),
            MaterialOverride = sky
        });
        world.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(80, 16) },
            Position = new Vector3(20, -2.4f, -11f),
            MaterialOverride = new ShaderMaterial { Shader = StoneShader }
        });
        world.AddChild(new ShrineArchitecture().Build(LacquerShader));
        for (int i = 0; i < _pillars.Length; i++)
        {
            var pedestal = new ShrineArchitecture().BuildPillarBase(LacquerShader, i == 0);
            _pillars[i] = new ShrineArchitecture().BuildPillar(LacquerShader, i == 0);
            pedestal.Layers = _pillars[i].Layers = 2u << i;
            world.AddChild(pedestal);
            world.AddChild(_pillars[i]);
        }
        if (NCombatRoom.Instance is { } room && room.Background == this)
        {
            bool finished = room.Mode == CombatRoomMode.FinishedCombat;
            if (finished)
                Follow(2, 0);
            ShrineAdvance.PositionParty(room.CreatureNodes.Where(n => n.Entity.IsPlayer || n.Entity.PetOwner != null).ToList(), !finished);
#if STS2_111
            room.Call(NCombatRoom.MethodName.UpdateCreatureNavigation);
#else
            room.UpdateCreatureNavigation();
#endif
            AlignStage();
            GetViewport().SizeChanged += AlignStage;
        }
        _light = new GradientTexture2D
        {
            Width = 128,
            Height = 128,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = Vector2.One * .5f,
            FillTo = new Vector2(1, .5f),
            Gradient = new Gradient
            {
                Offsets = [0, .16f, .46f, 1],
                Colors = [new("fffeddf9"), new("ffd079a2"), new("ff744032"), new("ff483000")]
            }
        };
    }

    internal void ShowPillarsAbove(SakuraFormBackground layer)
    {
        if (!_pillars.Any(pillar => pillar.Visible))
            return;

        var view = GetNode<Sprite2D>("View");
        var overlay = new Sprite2D { Transform = view.Transform };
        var viewport = new SubViewport
        {
            World3D = _camera.GetWorld3D(),
            Size = GetNode<SubViewport>("Diorama").Size,
            TransparentBg = true,
            GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once
        };
        viewport.AddChild(_camera.Duplicate());
        overlay.AddChild(viewport);
        GetNode("Foreground").AddChild(overlay);
        overlay.Texture = viewport.GetTexture();
        _pillarView = viewport;
        RefreshPillars();
        layer.TreeExiting += overlay.QueueFree;
        overlay.TreeExiting += () =>
        {
            if (_pillarView == viewport)
                _pillarView = null;
        };
    }

    private void RefreshPillars()
    {
        if (_pillarView?.GetCamera3D() is not { } camera)
            return;

        camera.Transform = _camera.Transform;
        camera.CullMask = (_pillars[0].Visible ? _pillars[0].Layers : 0)
            | (_pillars[1].Visible ? _pillars[1].Layers : 0);
        if (camera.CullMask == 0)
        {
            _pillarView.GetParent().QueueFree();
            return;
        }
        _pillarView.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    private void AlignStage()
    {
        if (NCombatRoom.Instance is not { } room || room.Background != this)
            return;
        Scale = Vector2.One / GetParent<Control>().Scale;
        GlobalPosition = room.SceneContainer.GetGlobalTransform() * (room.SceneContainer.Size * .5f);
    }

    public void CollapsePillar(bool left)
    {
        int index = left ? 0 : 1;
        var pillar = _pillars[index];
        void HidePillar()
        {
            pillar.Hide();
            RefreshPillars();
        }

        var mode = SaveManager.Instance.PrefsSave.FastMode;
        if (mode == FastModeType.Instant)
        {
            HidePillar();
            return;
        }

        float direction = left ? 1 : -1;
        var axis = new Vector3(-.76f, 0, -direction * .65f).Normalized();
        var pivot = pillar.Position;
        var fall = pillar.CreateTween().SetSpeedScale(mode == FastModeType.Fast ? 1.85f : 1f);
        fall.TweenMethod(Callable.From<float>(angle =>
        {
            pillar.Basis = new Basis(axis, angle);
            RefreshPillars();
        }), 0f, 1.80f, .47)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        fall.TweenCallback(Callable.From(() => _impact[index] = _time));
        fall.TweenMethod(Callable.From<Vector3>(position =>
        {
            pillar.Position = position;
            RefreshPillars();
        }), pivot, pivot + Vector3.Down * 1.9f, .42)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        fall.TweenCallback(Callable.From(HidePillar));
    }

    public void Follow(float progress, float gust)
    {
        _travel = Stride * (progress + .5f * Mathf.Min(1, progress));
        _camera.Position = Vector3.Right * _travel;
        RefreshPillars();
        _gust = gust;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (NCombatRoom.Instance is { } room && room.Background == this)
        {
            var inverse = GetGlobalTransformWithCanvas().AffineInverse();
            foreach (var actor in room.CreatureNodes)
                if (actor.Entity.IsAlive && actor.Visible && actor.Entity.Monster is not ShrinePillar)
                    Shadow(inverse * actor.GetGlobalTransformWithCanvas().Origin, actor.Visuals.Bounds.Size.X * actor.Scale.X * .49f);
        }
        for (int i = 0; i < _impact.Length; i++)
            if (_time - _impact[i] < .6f)
                DrawImpact(i == 0 ? 1 : -1, (_time - _impact[i]) / .6f);
        DrawSetTransform(Vector2.Zero);
        for (int i = -2; i <= 4; i++)
        {
            float x = ShrineArchitecture.PortalX(i) - _travel;
            float pulse = .91f + .09f * Mathf.Sin(i * 3f + _time * 3.1f);
            Glow((x - 2.85f) * 69f, 25, 99, pulse * .7f);
            Glow((x - .87f) * 161f, -400, 138, pulse * .73f);
            Glow((x + .87f) * 161f, -400, 138, pulse * .73f);
        }
        for (int i = 0; i < 98; i++)
        {
            float depth = i % 19 / 19f;
            float t = i * 4.57f + _time * (.75f + depth);
            float x = Mathf.PosMod(i * 743f + t * 25 - _travel * (21f + 155f * depth), 2850) - 1425;
            float y = Mathf.PosMod(i * 211f + t * 26, 1480) - 740;
            var center = new Vector2(x + Mathf.Sin(t) * 35, y + Mathf.Cos(t * 1.5f) * 8);
            float r = 2.6f + 8 * depth * depth;
            DrawSetTransform(center, Mathf.Sin(t * .93f) * .72f, new Vector2(1 + _gust, .2f + .5f * Mathf.Abs(Mathf.Cos(t))) * r);
            DrawColoredPolygon(Petal, new Color(1, .54f + .17f * (i % 3), .71f + .09f * (i % 3), .54f + depth * .38f));
        }
    }

    private void DrawImpact(int side, float t)
    {
        var origin = new Vector2(-side * 634 - _travel * 133, 274);
        for (int i = 0; i < 24; i++)
        {
            float v = Mathf.Sin(i * 17.3f);
            var p = origin + new Vector2(side * (v * 252 * t + 130 * t), t * (340 * t - 207 - 143 * Mathf.Cos(i * 9.2f)));
            float r = 5 + i % 7;
            DrawSetTransform(p, t * 12 + i, new Vector2(r * 1.45f, r * .55f));
            DrawColoredPolygon(Petal, new Color(i % 3 == 0 ? "992928" : "ffcf83") with { A = 1 - t });
        }
    }

    private void Shadow(Vector2 p, float radius)
    {
        DrawSetTransform(p, 0, new Vector2(1, .155f));
        for (int i = 0; i < 6; i++)
            DrawCircle(Vector2.Zero, radius * (1.04f - .12f * i), new Color(.05f, .025f, .11f, .16f));
    }

    private void Glow(float x, float y, float radius, float alpha)
    {
        if (Mathf.Abs(x) < 1480)
            DrawTextureRect(_light, new Rect2(x - radius, y - radius, radius * 2, radius * 2), false, Colors.White with { A = alpha });
    }
}
