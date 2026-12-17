using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;

public partial class NMoonlitPassage : NCombatBackground
{
    [Export] public Texture2D Sky { get; set; } = null!;
    [Export] public Texture2D Shrine { get; set; } = null!;
    [Export] public Texture2D Gate { get; set; } = null!;
    [Export] public Texture2D Bough { get; set; } = null!;
    [Export] public Shader FloorShader { get; set; } = null!;
    [Export] public Shader PaperShader { get; set; } = null!;

    private const float Lens = 1296f;
    private const float Step = 4.8f;
    private readonly List<(MeshInstance3D Mesh, float X, float Period)> _panels = [];
    private SubViewport _world = null!;
    private Camera3D _camera = null!;
    private MeshInstance3D _deck = null!;
    private MeshInstance3D _rail = null!;
    private ShaderMaterial _mirror = null!;
    private Texture2D _glow = null!;
    private float _travel;
    private float _dash;
    private float _clock;
    private static readonly Vector2[] Petal =
    [
        new(-1, 0), new(-0.32f, -0.83f), new(0.38f, -1), new(1, -0.54f),
        new(0.64f, 0), new(1, 0.56f), new(0.35f, 1), new(-0.45f, 0.66f)
    ];

    public override void _Ready()
    {
        _world = GetNode<SubViewport>("Diorama");
        _camera = _world.GetNode<Camera3D>("Camera");
        _mirror = (ShaderMaterial)GetNode<Sprite2D>("Mirror").Material;
        _glow = new GradientTexture2D
        {
            Width = 128, Height = 128,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1, 0.5f),
            Gradient = new Gradient
            {
                Offsets = [0, 0.12f, 0.28f, 0.58f, 1],
                Colors = [new("fff6c9fb"), new("ffb24db5"), new("ff51166c"), new("ff240330"), new("ff120000")]
            }
        };
        Panel(Sky, 270f, 960, 540, 3160, 650, 0, "e7d6e4", 0);
        for (int i = -1; i <= 2; i++)
        {
            bool flip = (i & 1) != 0;
            Panel(Shrine, 61f, 593 + 1240 * i, 540, 886, 414, 1, "907e95", 4960, flip, new Vector2(1, 0.91f));
            Panel(Gate, 27f, 1620 + 1850 * i, 540, 1010, 497, 2, "bf8795", 7400, false, new Vector2(1, 0.98f));
            Panel(Bough, 10f, 140 + 1310 * i, 162, 1040, 518, 3, "bc8b9d", 5240, flip);
        }

        _deck = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(42, 16) },
            Position = new Vector3(0, -2.1f, -11f),
            MaterialOverride = new ShaderMaterial { Shader = FloorShader }
        };
        _world.AddChild(_deck);
        _rail = MakeBridge();
        _world.AddChild(_rail);
        Follow(0, 0);
    }

    private void Panel(Texture2D art, float depth, float x, float bottom, float width, float height,
        int order, string ink, float period, bool flip = false, Vector2? crop = null)
    {
        var paint = new ShaderMaterial { Shader = PaperShader, RenderPriority = order };
        paint.SetShaderParameter("art", art);
        paint.SetShaderParameter("tint", new Color(ink));
        paint.SetShaderParameter("crop", crop ?? Vector2.One);
        paint.SetShaderParameter("flip", flip);
        paint.SetShaderParameter("sky", art == Sky);
        float scale = depth / Lens;
        var panel = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(width, height) * scale },
            MaterialOverride = paint,
            Position = new Vector3((x - 960f) * scale, (540f - bottom + height * 0.5f) * scale, -depth)
        };
        if (art == Bough)
            panel.RotationDegrees = new Vector3(0, 0, flip ? 23 : -23);
        _world.AddChild(panel);
        _panels.Add((panel, panel.Position.X, period * scale));
    }

    public void Follow(float steps, float dash)
    {
        _travel = Step * steps;
        _dash = dash;
        _camera.Position = Vector3.Right * _travel;
        _deck.Position = new Vector3(_travel, -2.1f, -11f);
        _rail.Position = Vector3.Right * (Mathf.Floor(_travel / (2 * Step)) * 2 * Step);
        foreach (var (mesh, origin, period) in _panels)
        {
            var pos = mesh.Position;
            pos.X = period > 0
                ? origin + Mathf.Round((_travel - origin) / period) * period
                : _travel - 30f * Mathf.Tanh(_travel / 30f);
            mesh.Position = pos;
        }
        _mirror.SetShaderParameter("travel", _travel * 96);
        _mirror.SetShaderParameter("dash", dash);
    }

    private static MeshInstance3D MakeBridge()
    {
        using var pen = new SurfaceTool();
        pen.Begin(Mesh.PrimitiveType.Triangles);

        void Layer(float x, float y, float w, float top, float h, string front, string side, string rim)
        {
            var p = new Vector3(x, y - 2.1f, -18.75f);
            Vector3 Corner(float width, int i) => p + new Vector3(i is 0 or 3 ? -width : width,
                0, i < 2 ? width : -width);

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string color)
            {
                pen.SetColor(new Color(color));
                pen.AddVertex(a);
                pen.AddVertex(b);
                pen.AddVertex(c);
                pen.AddVertex(a);
                pen.AddVertex(c);
                pen.AddVertex(d);
            }

            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                Face(Corner(w, i), Corner(w, j), Corner(top, j) + Vector3.Up * h,
                    Corner(top, i) + Vector3.Up * h, i == 0 ? front : side);
            }
            p.Y += h;
            Face(Corner(top, 0), Corner(top, 1), Corner(top, 2), Corner(top, 3), rim);
        }

        foreach (float y in new[] { 0.12f, 0.45f, 0.81f })
        {
            float height = y > 0.8f ? 0.14f : 0.065f;
            foreach (var (offset, color) in new (float, string)[] { (0, "1c0d1b"), (height, "852329"), (height + 0.035f, "e55639") })
            {
                pen.SetColor(new Color(color));
                var v = new Vector3(-32, y + offset - 2.1f, -18.73f);
                var a = Vector3.Right * 64;
                var b = Vector3.Up * (offset > 0 ? 0.036f : height);
                pen.AddVertex(v);
                pen.AddVertex(v + a);
                pen.AddVertex(v + b);
                pen.AddVertex(v + a);
                pen.AddVertex(v + a + b);
                pen.AddVertex(v + b);
            }
        }

        for (int i = -9; i <= 13; i++)
        {
            float x = Step / 2 * i;
            Layer(x, 0, 0.16f, 0.13f, 1.08f, "470f1a", "210e1a", "b42f23");
            Layer(x, 0.03f, 0.19f, 0.19f, 0.24f, "180e16", "0b0b14", "693c32");
            Layer(x, 0.95f, 0.155f, 0.155f, 0.08f, "ac5321", "502619", "ff9563");
            Layer(x, 1.05f, 0.19f, 0.08f, 0.16f, "241222", "120918", "dfa560");
            if (i % 4 != 0)
                continue;
            Layer(x, 1.12f, 0.09f, 0.11f, 0.34f, "300e21", "110b17", "b62c25");
            Layer(x, 1.44f, 0.23f, 0.34f, 0.09f, "4c131b", "180e1b", "ed5921");
            Layer(x, 1.53f, 0.24f, 0.27f, 0.49f, "ffd086", "ff7938", "ad2920");
            foreach (float d in new[] { -0.24f, 0, 0.24f })
            {
                float z = -18.47f;
                pen.SetColor(new Color("5d191d"));
                var v = new Vector3(x+d, -0.57f, z);
                pen.AddVertex(v);
                pen.AddVertex(v + new Vector3(0.045f, 0, 0));
                pen.AddVertex(v + new Vector3(0.03f, 0.50f, 0));
            }
            Layer(x, 2.02f, 0.33f, 0.49f, 0.06f, "791e1c", "33101b", "df6434");
            Layer(x, 2.08f, 0.50f, 0.14f, 0.20f, "321523", "130e1b", "f99854");
            Layer(x, 2.28f, 0.14f, 0.012f, 0.20f, "8d432a", "3c1b25", "fcc581");
        }

        return new MeshInstance3D
        {
            Mesh = pen.Commit(),
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                VertexColorIsSrgb = true,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled
            }
        };
    }

    public override void _Process(double delta)
    {
        _clock += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float px = Lens / 18.75f;
        float interval = Step * 2 * px;
        float phase = Mathf.PosMod(_travel * px, interval);
        for (int n = -2; n <= 3; n++)
        {
            var center = new Vector2(n * interval - phase, 21);
            float pulse = 0.96f + 0.04f * Mathf.Sin(3f * _clock + n);
            var extent = new Vector2(120, 122) * pulse;
            DrawTextureRect(_glow, new Rect2(center - extent, extent * 2), false);
        }
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 0.5f) * 1450 - Mathf.PosMod(_travel * 131, 2900);
            float side = i % 2 == 0 ? 1 : -1;
            DrawSetTransform(new Vector2(x, 726), -0.53f * side, new Vector2(side, 1));
            DrawTextureRect(Bough, new Rect2(-645, -292, 924, 465), false, new Color("743b50"));
        }
        for (int i = 0; i < 106; i++)
        {
            float depth = (i % 17) / 17f;
            float t = i * 17.6f + _clock * (0.9f + depth);
            float x = Mathf.PosMod(317 * i - _travel * (18 + depth * 132) - t * 36, 2360f) - 1180;
            float y = Mathf.PosMod(79 * i + t * 20, 1350f) - 675;
            float r = 1.7f + 8.7f * depth * depth;
            DrawSetTransform(new Vector2(x + Mathf.Sin(t) * 23, y + Mathf.Cos(t * 1.3f) * 9), 0.7f * Mathf.Sin(t) - 0.48f,
                new Vector2(1f + _dash, 0.16f + 0.54f * Mathf.Abs(Mathf.Sin(2.1f * t))) * r);
            DrawColoredPolygon(Petal, new Color(1f, 0.06f + (i % 3) * 0.18f, 0.26f + depth * 0.25f, 0.40f + depth * 0.47f));
        }
    }
}
