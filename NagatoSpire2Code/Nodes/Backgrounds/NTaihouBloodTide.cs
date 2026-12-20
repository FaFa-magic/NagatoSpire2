using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;

public partial class NTaihouBloodTide : MeshInstance2D
{
    public const string ShaderPath = "res://NagatoSpire2/shaders/vfx/taihou_blood_tide.gdshader";
    private const string LayerName = "TaihouBloodTide";
    private ShaderMaterial _sea = null!;
    private ShaderMaterial _lilies = null!;

    public static void Begin(Creature owner)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance is not { } room ||
            room.GetCreatureNode(owner) == null || room.Background is not { } stage ||
            !stage.IsInsideTree() || stage.HasNode(LayerName) || stage.GetNodeOrNull<TextureRect>("Ocean") == null)
            return;

        stage.AddChildSafely(new NTaihouBloodTide { Name = LayerName });
    }

    public override void _Ready()
    {
        var shader = ResourceLoader.Load<Shader>(ShaderPath);
        _sea = new ShaderMaterial { Shader = shader };
        _lilies = new ShaderMaterial { Shader = shader };
        _lilies.SetShaderParameter("flowers", true);
        GetParent().GetNode<TextureRect>("Ocean").Material = _sea;
        Position = new Vector2(-960, -540);
        Material = _lilies;
        Mesh = new LilyBed().Build();
        CreateTween().TweenMethod(Callable.From<float>(Seek), 0f, 1f, 1.9);
    }

    private void Seek(float progress)
    {
        _sea.SetShaderParameter("progress", progress);
        _lilies.SetShaderParameter("progress", progress);
    }

    private sealed class LilyBed
    {
        private readonly Random _random = new(427);
        private readonly List<Vector2> _vertices = new(65536);
        private readonly List<Vector2> _motion = new(65536);
        private readonly List<Color> _colors = new(65536);
        private readonly List<int> _indices = new(160000);
        private float _seed;
        private float _root;
        private float _height;
        private float _light;
        private static readonly Color Root = new("270a1e"), Stem = new("da3650"), Neck = new("df1230");
        private static readonly Color Petal = new("ff7556"), Tip = new("ff112d"), Gold = new("ff8559");
        private static readonly Color Filament = new("ff431e"), Anther = new("ffe8ad");

        public ArrayMesh Build()
        {
            for (int row = 0; row < 3; row++)
            {
                for (float x = -310; x < 2240; x += Range(36f, 72f) + row * 11f)
                {
                    float edge = MathF.Min(1, MathF.Abs(x - 960f) / 960f);
                    float curve = MathF.Sqrt(1f - edge * edge * .95f);
                    float bank = row == 0 ? 737f - 126f * curve : 790f + (row == 1 ? 199f : 327f) * curve;
                    float wave = MathF.Sin(x * .016f + row) * 24f + MathF.Sin(x * .027f) * 11f;
                    float scale = Range(.73f, 1.14f) * (row == 0 ? .49f : row == 1 ? .86f : 1.22f);
                    float intensity = Range(.74f, 1.07f) * (row == 0 ? .68f : row == 1 ? .88f : 1f);
                    Grow(x, bank + wave * .7f + Range(-18f, 18f), scale, intensity, row == 0);
                }
            }

            for (int i = 0; i < 180; i++)
            {
                var origin = new Vector2(Range(-230, 2150), Range(591, 1020));
                _seed = Range(0, 1);
                _height = 0;
                _light = Range(.76f, 1f);
                var size = Range(.5f, 1.6f);
                var direction = Vector2.Right.Rotated(Range(-1, 1)) * size;
                if (i % 3 == 0)
                    Stroke(origin, origin + direction * 5, origin + direction * 8 + Vector2.Down * 8,
                        origin + direction * 12, 2.1f * size, Tip, Petal, 5, true);
                else
                    Stroke(origin, origin, origin + direction, origin + direction * 2, 1.5f * size, Petal, Anther, 2);
            }

            using var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Godot.Mesh.ArrayType.Max);
            arrays[(int)Godot.Mesh.ArrayType.Vertex] = _vertices.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.TexUV] = _motion.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Color] = _colors.ToArray();
            arrays[(int)Godot.Mesh.ArrayType.Index] = _indices.ToArray();
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arrays);
            return mesh;
        }

        private float Range(float a, float b) => float.Lerp(a, b, _random.NextSingle());

        private void Grow(float x, float y, float scale, float light, bool far)
        {
            _root = y;
            _height = Range(87, 169) * scale;
            _light = light;
            _seed = x * .00041f + Range(.002f, .045f);
            var root = new Vector2(x, y);
            var stalk = root + new Vector2(Range(-42, 42) * scale, -_height);
            Stroke(root, root + Vector2.Up * _height * .41f, stalk + Vector2.Down * _height * .41f, stalk,
                2.55f * scale, Root, Stem, 7);

            float tilt = Range(-.42f, .42f);
            for (int i = far ? -1 : -2; i <= (far ? 1 : 2); i++)
            {
                float angle = tilt + i * (far ? 1.19f : .73f) + Range(-.15f, .15f);
                var direction = Vector2.Up.Rotated(angle);
                var throat = stalk + direction * Range(18, 31) * scale;
                Stroke(stalk, stalk, throat, throat, 1.3f * scale, Neck, Petal, 1);
                for (int j = -2; j <= 2; j++)
                {
                    var axis = direction.Rotated(j * .32f);
                    var side = axis.Orthogonal() * (j >= 0 ? -1 : 1);
                    var tip = throat + (axis * Range(-24, -5) + side * Range(12, 34)) * scale;
                    Stroke(throat, throat + axis * Range(19, 33) * scale, tip + (axis + side) * 19 * scale, tip,
                        Range(2.55f, 4.55f) * scale, Petal, Tip, 8, true);
                }
                for (int j = 0; j < (far ? 2 : 4); j++)
                {
                    var axis = direction.Rotated(Range(-.63f, .63f));
                    var end = throat + (axis * Range(32, 55) + Vector2.Up * 12) * scale;
                    Stroke(throat, throat + axis * 24 * scale, end + Vector2.Down * 32 * scale, end,
                        MathF.Max(.8f, scale * .80f), Filament, Gold, 7);
                    Stroke(end, end, end + Vector2.Right, end + new Vector2(2.5f, -.9f) * scale,
                        1.25f * scale, Gold, Anther, 1);
                }
            }
        }

        private void Stroke(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float radius, Color start,
            Color finish, int steps, bool petal = false)
        {
            var tangent = (d - a).Normalized();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                var p = a.BezierInterpolate(b, c, d, t);
                var slope = a.BezierDerivative(b, c, d, t);
                if (slope.LengthSquared() > .0001f)
                    tangent = slope.Normalized();
                float width = petal ? .08f + MathF.Sin(t * Mathf.Pi) * (.84f + .18f * MathF.Cos(t * 19)) : 1f;
                var normal = tangent.Orthogonal() * radius * width;
                var col = start.Lerp(finish, t) * _light;
                col.A = 0;
                var motion = new Vector2(_seed, _height == 0f ? -1f : MathF.Max(0, (_root - p.Y) / _height));
                int index = _vertices.Count;
                _vertices.Add(p - normal);
                _vertices.Add(p + normal);
                _colors.Add(col);
                col.A = 1;
                _colors.Add(petal ? col.Darkened(.45f) : col);
                _motion.Add(motion);
                _motion.Add(motion);
                if (i == 0)
                    continue;
                _indices.Add(index - 2);
                _indices.Add(index - 1);
                _indices.Add(index);
                _indices.Add(index);
                _indices.Add(index - 1);
                _indices.Add(index + 1);
            }
        }
    }
}
