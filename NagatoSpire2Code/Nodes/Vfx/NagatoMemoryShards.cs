using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NagatoMemoryShards : MeshInstance2D
{
    private const string ShaderPath = "res://NagatoSpire2/shaders/vfx/nagato_memory_glass.gdshader";
    internal static IEnumerable<string> AssetPaths => [ShaderPath];
    private float _age;
    private float _rate;
    private ShaderMaterial _glass = null!;

    internal static void Burst(Control stage, Texture2D face, Vector2 center, Vector2 size, float rate)
    {
        var glass = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(ShaderPath) };
        stage.AddChild(new NagatoMemoryShards
        {
            Position = center,
            ZIndex = 3,
            Texture = face,
            Mesh = new Fracture(size, center).Build(),
            Material = glass,
            _glass = glass,
            _rate = rate
        });
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
            return;
        _age += Mathf.Min((float)delta, .05f) * _rate;
        if (_age >= 1.35f)
            QueueFree();
        else
            _glass.SetShaderParameter("elapsed", _age);
    }

    private sealed class Fracture(Vector2 size, Vector2 center)
    {
        private readonly System.Random _random = new((int)center.X);
        private readonly List<Vector2> _points = [];
        private readonly List<Vector2> _uv = [];
        private readonly List<float> _motion = [];
        private readonly List<float> _edges = [];
        private readonly List<int> _indices = [];

        private float Range(float min, float max) => Mathf.Lerp(min, max, _random.NextSingle());

        private float CutHeight(float x)
        {
            float u = (1470f - center.X - x) / 1020f;
            return 632 + 134 * u - 57 * Mathf.Sin(Mathf.Pi * u) - center.Y;
        }

        private Vector2[] Branch(Vector2 start, Vector2 end)
        {
            int count = Mathf.Clamp((int)(start.DistanceTo(end) / 24), 3, 11);
            var points = new Vector2[count + 1];
            points[0] = start;
            points[count] = end;
            float bend = Range(-8, 8);
            for (int i = 1; i < count; i++)
            {
                float t = (i + Range(-.26f, .26f)) / count;
                points[i] = start.Lerp(end, t);
                points[i].X += (bend + Range(-4, 4)) * Mathf.Sin(Mathf.Pi * t);
            }
            return points;
        }

        internal ArrayMesh Build()
        {
            const int steps = 19;
            var seam = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float x = (i / (float)steps - .5f) * size.X;
                seam[i] = new Vector2(x, CutHeight(x) + Range(-4, 4));
            }

            for (int side = -1; side <= 1; side += 2)
            {
                int from = 0;
                float y = size.Y * side * .5f;
                Vector2[] left = [seam[0], new Vector2(-.5f * size.X, y)];
                while (from < steps)
                {
                    int to = from + _random.Next(3, 7);
                    if (to >= steps - 2)
                        to = steps;
                    float x = Mathf.Clamp(seam[to].X + Range(-55, 32), left[^1].X + 20, .5f * size.X - 9 * (steps - to));
                    Vector2[] right = to == steps
                        ? [seam[to], new Vector2(.5f * size.X, y)]
                        : Branch(seam[to], new Vector2(x, y));
                    var cell = new List<Vector2>(left);
                    for (int i = right.Length - 1; i >= 0; i--)
                        cell.Add(right[i]);
                    for (int i = to - 1; i > from; i--)
                        cell.Add(seam[i]);
                    Divide(cell, 0);
                    left = right;
                    from = to;
                }
            }
            using var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            arrays[(int)Mesh.ArrayType.Custom0] = _motion.ToArray();
            arrays[(int)Mesh.ArrayType.Custom1] = _edges.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();
            var format = (Mesh.ArrayFormat)(((ulong)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)
                | ((ulong)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift));
            var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: format);
            return mesh;
        }

        private void Divide(List<Vector2> polygon, int depth)
        {
            float area = 0;
            var sum = Vector2.Zero;
            var longest = Vector2.Zero;
            for (int i = 0; i < polygon.Count; i++)
            {
                var p = polygon[i];
                var q = polygon[(i + 1) % polygon.Count];
                float cross = p.Cross(q);
                area += cross;
                sum += (p + q) * cross;
                if ((q - p).LengthSquared() > longest.LengthSquared())
                    longest = q - p;
            }
            if (Mathf.Abs(area) < .001f)
                return;
            var pivot = sum / (3 * area);
            if (depth < 5 && Mathf.Abs(area) > size.X * size.Y * Range(.047f, .11f))
            {
                var normal = longest.Normalized().Rotated(Range(-.97f, .97f));
                var through = pivot + longest * Range(-.18f, .18f);
                var positive = new List<Vector2>();
                var negative = new List<Vector2>();
                int crossings = 0;
                for (int i = 0; i < polygon.Count; i++)
                {
                    var p = polygon[i];
                    var q = polygon[(i + 1) % polygon.Count];
                    float d = (p - through).Dot(normal);
                    float end = (q - through).Dot(normal);
                    (d > 0 ? positive : negative).Add(p);
                    if (d * end >= 0)
                        continue;
                    var split = p.Lerp(q, d / (d - end));
                    positive.Add(split);
                    negative.Add(split);
                    crossings++;
                }
                if (crossings == 2)
                {
                    Divide(negative, depth + 1);
                    Divide(positive, depth + 1);
                    return;
                }
            }
            if (area < 0)
                polygon.Reverse();
            Emit(polygon, pivot);
        }

        private void Emit(List<Vector2> polygon, Vector2 pivot)
        {
            float key = _random.NextSingle();
            float side = Mathf.Sign(pivot.Y - CutHeight(pivot.X));
            void Add(Vector2 p, float layer, Vector2 normal, float start = 0, float width = 0)
            {
                _points.Add(p);
                _uv.Add(p / size + Vector2.One * .5f);
                _motion.AddRange([pivot.X, pivot.Y, side * (key + 1), layer]);
                _edges.AddRange([normal.X, normal.Y, start, width]);
            }

            int first = _points.Count;
            foreach (var p in polygon)
                Add(p, 0, Vector2.Zero);
            foreach (int i in Geometry2D.TriangulatePolygon(polygon.ToArray()))
                _indices.Add(first + i);
            float Arrival(Vector2 p) => .093f * (.5f - p.X / size.X)
                + .00045f * Mathf.Max(0, Mathf.Abs(p.Y - CutHeight(p.X)) - 4);

            for (int i = 0; i < polygon.Count; i++)
            {
                var p = polygon[i];
                var q = polygon[(i + 1) % polygon.Count];
                var mid = (p + q) * .5f / size;
                if (Mathf.Abs(mid.X) >= .4999f || Mathf.Abs(mid.Y) >= .4999f)
                    continue;
                var inward = (p - q).Orthogonal().Normalized();
                float width = Mathf.Abs(mid.Y * size.Y - CutHeight(mid.X * size.X)) < 5 ? 1 : .56f;
                float start = Arrival(p), end = Arrival(q);
                int edge = _points.Count;
                for (int layer = 1; layer <= 3; layer++)
                {
                    Add(p, layer, inward, start, width);
                    Add(q, layer, inward, end, width);
                }
                _indices.AddRange([edge, edge + 1, edge + 2, edge + 1, edge + 3, edge + 2,
                    edge + 2, edge + 3, edge + 4, edge + 3, edge + 5, edge + 4]);
            }

            var corner = polygon[_random.Next(polygon.Count)];
            int star = _points.Count;
            Add(corner, 4, new Vector2(-1, -1));
            Add(corner, 4, new Vector2(1, -1));
            Add(corner, 4, new Vector2(1, 1));
            Add(corner, 4, new Vector2(-1, 1));
            _indices.AddRange([star, star + 1, star + 2, star, star + 2, star + 3]);
        }
    }
}
