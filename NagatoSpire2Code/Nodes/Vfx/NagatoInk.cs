using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal sealed partial class NagatoInk
{
    private static readonly Color Gold = new("ffc663"), Cream = new("fff5cf"), Vermilion = new("ef4532"),
        Sakura = new("ffaac8"), Rose = new("eb367b"), Ink = new("231733"), Jade = new("62e2be"), Ice = new("9fe5ff");

    private Vector2[] _points = new Vector2[3072];
    private Vector2[] _uv = new Vector2[3072];
    private Color[] _colors = new Color[3072];
    private int[] _indices = new int[9216];
    private int _v, _i;
    private float T;
    private int Hit;

    internal void Paint(Rid canvas, Action<NagatoInk> draw, float progress, int hit)
    {
        T = progress;
        Hit = hit;
        _v = _i = 0;
        draw(this);
        if (_i > 0)
            RenderingServer.CanvasItemAddTriangleArray(canvas, _indices.AsSpan(0, _i), _points.AsSpan(0, _v),
                _colors.AsSpan(0, _v), _uv.AsSpan(0, _v), [], [], default, -1);
    }

    private static float Sat(float x) => Mathf.Clamp(x, 0, 1);
    private static float Ease(float x)
    {
        float v = 1 - Sat(x);
        return 1 - v * v * v;
    }

    private static float Phase(float start, float end, float t) => Sat((t - start) / (end - start));
    private static float Smooth(float a, float b, float x)
    {
        float v = Phase(a, b, x);
        return v * v * (3 - 2 * v);
    }

    private static float Fade(float t, float attack = .1f, float release = .55f) =>
        Smooth(0, attack, t) * (1 - Smooth(release, 1, t));

    private static float Rand(int i)
    {
        uint bits = unchecked((uint)i + 0x91e10da5u);
        bits = unchecked((bits ^ (bits >> 16)) * 0x7feb352du);
        bits = unchecked((bits ^ (bits >> 15)) * 0x846ca68bu);
        return (bits >> 8) / 16777216f;
    }

    private static Color A(Color c, float alpha) => new(c, Sat(c.A * alpha));
    private static Vector2 Polar(float angle, float radius = 1) => Vector2.FromAngle(angle) * radius;

    private void Reserve(int count)
    {
        if (_v + count <= _points.Length)
            return;

        int size = Math.Max(_v + count, _points.Length * 2);
        Array.Resize(ref _points, size);
        Array.Resize(ref _uv, size);
        Array.Resize(ref _colors, size);
        Array.Resize(ref _indices, size * 3);
    }

    private void Vertex(Vector2 point, Color color, float u, float v)
    {
        _points[_v] = point;
        _colors[_v] = color;
        _uv[_v++] = new Vector2(u, v);
    }

    private void Triangle(int a, int b, int c)
    {
        _indices[_i++] = a;
        _indices[_i++] = b;
        _indices[_i++] = c;
    }

    private void Join()
    {
        Triangle(_v - 4, _v - 3, _v - 2);
        Triangle(_v - 2, _v - 3, _v - 1);
    }

    private void Poly(ReadOnlySpan<Vector2> points, Color color)
    {
        if (color.A <= .001f || points.Length < 3)
            return;
        Reserve(points.Length);
        int start = _v;
        foreach (var point in points)
            Vertex(point, color, 0, 0);
        for (int j = start + 2; j < _v; j++)
            Triangle(start, j - 1, j);
    }

    private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color) => Poly([a, b, c, d], color);

    private void Stamp(Vector2 center, Vector2 radii, Color color, float rotation, float shape)
    {
        if (color.A <= .001f || radii.X <= .05f || radii.Y <= .05f)
            return;
        Reserve(4);
        var axis = Polar(rotation);
        var x = axis * radii.X;
        var y = new Vector2(-axis.Y, axis.X) * radii.Y;
        Vertex(center - x - y, color, shape - 1, -1);
        Vertex(center + x - y, color, shape + 1, -1);
        Vertex(center - x + y, color, shape - 1, 1);
        Vertex(center + x + y, color, shape + 1, 1);
        Join();
    }

    private void Glow(Vector2 center, float radius, Color color) => Glow(center, new Vector2(radius, radius), color);
    private void Glow(Vector2 center, Vector2 radii, Color color, float rotation = 0) => Stamp(center, radii, color, rotation, 8);
    private void Disc(Vector2 center, float radius, Color color) => Stamp(center, Vector2.One * radius, color, 0, 5);
    private void Star(Vector2 center, float radius, Color color, float rotation = 0) =>
        Stamp(center, Vector2.One * radius, color, rotation, 11);
    private void Petal(Vector2 center, float size, float rotation, Color color) =>
        Stamp(center, new Vector2(size * .5f, size * .33f), color, rotation, 14);

    private void Blossom(Vector2 center, float radius, float rotation, Color color)
    {
        for (int j = 0; j < 5; j++)
        {
            float a = rotation + j * Mathf.Tau / 5;
            Petal(center + Polar(a, radius * .49f), radius, a, color);
        }
        Disc(center, radius * .16f, A(Gold, color.A));
        Star(center, radius * .44f, A(Cream, color.A), rotation);
    }

    private void Edge(Vector2 center, Vector2 normal, float width, Color color)
    {
        float half = Math.Max(0, width * .5f);
        float u = 2 + half / (half + .85f);
        var d = normal * (half + .85f);
        Vertex(center - d, color, u, -1);
        Vertex(center + d, color, u, 1);
    }

    private void Line(Vector2 a, Vector2 b, float width, Color color) => Stroke(a, b, width, width, color, color);

    private void Stroke(Vector2 a, Vector2 b, float widthA, float widthB, Color colorA, Color colorB)
    {
        if (Math.Max(colorA.A, colorB.A) <= .001f || Math.Max(widthA, widthB) <= 0)
            return;
        Reserve(4);
        var normal = (b - a).Orthogonal().Normalized();
        Edge(a, normal, widthA, colorA);
        Edge(b, normal, widthB, colorB);
        Join();
    }

    private void Ring(Vector2 center, float radius, float width, Color color) =>
        Arc(center, Vector2.One * radius, 0, Mathf.Tau, width, color, segments: radius > 76 ? 64 : 36);

    private void Arc(Vector2 center, Vector2 radii, float start, float sweep, float width, Color color,
        float rotation = 0, int segments = 36)
    {
        if (color.A <= .001f || width <= 0 || segments < 1)
            return;
        Reserve((segments + 1) * 2);
        var axis = Polar(rotation);
        var up = new Vector2(-axis.Y, axis.X);
        for (int j = 0; j <= segments; j++)
        {
            var p = Polar(start + sweep * j / segments);
            var normal = (axis * (p.X * radii.Y) + up * (p.Y * radii.X)).Normalized();
            Edge(center + axis * (p.X * radii.X) + up * (p.Y * radii.Y), normal, width, color);
            if (j > 0)
                Join();
        }
    }

    private void Ribbon(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float width, Color color, int segments = 20)
    {
        if (color.A <= .001f || width <= 0 || segments < 2)
            return;
        Reserve((segments + 1) * 2);
        for (int j = 0; j <= segments; j++)
        {
            float s = (float)j / segments;
            var normal = a.BezierDerivative(b, c, d, s).Orthogonal().Normalized();
            Edge(a.BezierInterpolate(b, c, d, s), normal, width * (4 * s * (1 - s)), color);
            if (j > 0)
                Join();
        }
    }
}
