using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;

public partial class NShrineApproach : NCombatBackground
{
    [Export] public Texture2D TreeArt { get; set; } = null!;
    [Export] public Shader StoneShader { get; set; } = null!;
    [Export] public Shader LacquerShader { get; set; } = null!;

    internal const float Stride = 11.4f;
    private Camera3D _camera = null!;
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
            Mesh = new QuadMesh { Size = new Vector2(480, 270) },
            Position = new Vector3(Stride, -5, -210),
            MaterialOverride = sky
        });
        world.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(76, 16) },
            Position = new Vector3(Stride, -2.4f, -11f),
            MaterialOverride = new ShaderMaterial { Shader = StoneShader }
        });
        world.AddChild(new ShrineArchitecture().Build(LacquerShader));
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

    public void Follow(float progress, float gust)
    {
        _travel = Stride * progress;
        _camera.Position = Vector3.Right * _travel;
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
                if (actor.Entity.IsAlive && actor.Visible)
                    Shadow(inverse * actor.GetGlobalTransformWithCanvas().Origin, actor.Visuals.Bounds.Size.X * .49f);
        }
        DrawSetTransform(Vector2.Zero);
        for (int i = -2; i <= 4; i++)
        {
            float x = (i + .5f) * Stride - _travel;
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
