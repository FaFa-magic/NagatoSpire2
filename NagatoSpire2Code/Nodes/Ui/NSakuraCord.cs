using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NSakuraCord : Node2D
{
    private static readonly Vector2[] Stops =
    [
        new(0, 1300), new(-205, 890), new(145, 485), new(206, 46),
        new(-168, -375), new(-114, -820), new(0, -1175)
    ];

    private static readonly Color Umber = new("662918");
    private static readonly Color Garnet = new("7d141b");
    private static readonly Color Silk = new("c52828");
    private static readonly Color Gold = new("d79b47");
    private static readonly Color Light = new("ffe19b");
    private static readonly Color Shade = new("44132145");

    private bool _binding;
    private Vector2[][] _strands = [];

    public static void Attach(Control paths, Vector2 center, Dictionary<MapCoord, NMapPoint> points,
        Dictionary<(MapCoord, MapCoord), IReadOnlyList<TextureRect>> ticks)
    {
        var nodes = points.Values.OrderBy(n => n.Point.coord.row).ToArray();
        if (nodes.Length != Stops.Length || nodes[^1] is not NBossMapPoint boss)
            return;

        var anchor = new Control { Name = "SakuraCord", MouseFilter = Control.MouseFilterEnum.Ignore };
        paths.AddChild(anchor);
        paths.MoveChild(anchor, 0);
        anchor.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        anchor.Position = center;
        var cord = new NSakuraCord { _strands = new Vector2[Stops.Length - 1][] };
        anchor.AddChild(cord);
        for (int i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];
            node.Position = center + Stops[i] - node.PivotOffset;
            if (node is NNormalMapPoint normal)
            {
                normal.SetAngle(0f);
                normal.Scale = Vector2.One * 1.17f;
            }
            if (i == 0)
                continue;

            Vector2 start = Stops[i - 1];
            Vector2 end = node == boss ? Stops[i] + new Vector2(0, 98) : Stops[i];
            Vector2 outgoing = i == 1 ? new(-46, -152) : (end - Stops[i - 2]) * 0.2f;
            Vector2 incoming = node == boss ? new(0, 114) : (start - Stops[i + 1]) * 0.2f;
            var strand = cord._strands[i - 1] = Curve(start, start + outgoing, end + incoming, end, 80);
            if (!ticks.TryGetValue((nodes[i - 1].Point.coord, node.Point.coord), out var stitches))
                continue;

            for (int j = 0; j < stitches.Count; j++)
            {
                TextureRect stitch = stitches[j];
                int index = (j + 1) * (strand.Length - 1) / (stitches.Count + 1);
                Vector2 pos = strand[index];
                if (pos.DistanceTo(start) < 65 || pos.DistanceTo(end) < 65)
                {
                    stitch.Hide();
                    continue;
                }
                stitch.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
                stitch.StretchMode = TextureRect.StretchModeEnum.Scale;
                stitch.Size = new(6, 13);
                stitch.PivotOffset = stitch.Size / 2;
                stitch.Position = center + pos - stitch.PivotOffset;
                stitch.Rotation = (strand[index + 1] - pos).Angle() + 0.52f;
                stitch.SelfModulate = new Color(1, 0.48f, 0.18f, 0.63f);
            }
        }

        boss.GetNode<Node2D>("%SpriteContainer").AddChild(new NSakuraCord
        {
            Name = "SilkKnot", _binding = true
        });
    }

    public override void _Draw()
    {
        if (_binding)
        {
            DrawBinding();
            return;
        }

        DrawHalo(Stops[^1]);
        foreach (var strand in _strands)
            DrawSilk(strand, 11);
        DrawTassel(Stops[0] + new Vector2(0, 47), 1.2f);
        foreach (var center in Stops[..^1])
            DrawSeal(center);
    }

    private static Vector2[] Curve(Vector2 start, Vector2 a, Vector2 b, Vector2 end, int steps = 24)
    {
        var path = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
            path[i] = start.BezierInterpolate(a, b, end, (float)i / steps);
        return path;
    }

    private void DrawSilk(Vector2[] path, float width)
    {
        DrawSetTransform(new Vector2(1.4f, 2.8f));
        DrawPolyline(path, Shade, width + 2, true);
        DrawSetTransform(Vector2.Zero);
        DrawPolyline(path, new Color("57121a"), width, true);
        DrawPolyline(path, Silk, width * 0.76f, true);
        DrawSetTransform(new Vector2(-0.7f, -1));
        DrawPolyline(path, new Color("ff8055"), width * 0.22f, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawHalo(Vector2 p)
    {
        DrawCircle(p, 164, new Color("b74b232b"), true, -1, true);
        DrawCircle(p, 165, new Color("b77332"), false, 2.5f, true);
        DrawCircle(p, 171, new Color("ffe19b"), false, 1.6f, true);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.Tau / 12;
            DrawArc(p, 178, angle + 0.055f, angle + 0.47f, 18, new Color("ad692eb0"), 2, true);
            Diamond(p + Vector2.FromAngle(angle) * 178, 6, angle);
        }
    }

    private void DrawSeal(Vector2 p)
    {
        DrawCircle(p + new Vector2(1, 4), 56, Shade, true, -1, true);
        DrawCircle(p, 55, Umber, true, -1, true);
        DrawCircle(p, 53, Gold, true, -1, true);
        DrawCircle(p, 50, Garnet, true, -1, true);
        DrawCircle(p, 46, new Color("f4d7a4"), true, -1, true);
        DrawCircle(p, 43, new Color("ad7329"), false, 1.6f, true);
        foreach (int side in new[] { -1, 1 })
        {
            Vector2 edge = p + new Vector2(54 * side, 0);
            DrawLine(edge, edge + new Vector2(24 * side, 0), Umber, 2, true);
            Diamond(edge + new Vector2(11 * side, 0), 8, 0);
            DrawCircle(edge + new Vector2(27 * side, 0), 2.8f, Umber, true, -1, true);
        }
    }

    private void Diamond(Vector2 p, float r, float angle)
    {
        Vector2 a = Vector2.FromAngle(angle) * r;
        Vector2 b = a.Orthogonal() * 0.7f;
        DrawColoredPolygon([p + a, p + b, p - a, p - b], Umber);
        DrawColoredPolygon([p + a * 0.7f, p + b * 0.7f, p - a * 0.7f, p - b * 0.7f], Light);
    }

    private void DrawBinding()
    {
        foreach (int side in new[] { -1, 1 })
        {
            DrawPolyline(Curve(new(89 * side, 52), new(110 * side, 45), new(108 * side, 62), new(93 * side, 69)),
                new Color("63141b"), 10, true);
            DrawSilk(Curve(new(-102 * side, 56), new(-70 * side, 74), new(18 * side, 100), new(92 * side, 110)), 10);
            DrawSilk(Curve(new(-100 * side, 68), new(-63 * side, 88), new(22 * side, 110), new(83 * side, 119)), 6);
        }
        Vector2 knot = new(0, 94);
        foreach (int side in new[] { -1, 1 })
        {
            Vector2 end = new(side * 43, side > 0 ? 140 : 151);
            DrawSilk(Curve(knot, new(43 * side, 93), new(34 * side, 126), end), 6);
            DrawTassel(end, 0.68f);
            DrawSilk(Curve(knot, new(60 * side, 35), new(72 * side, 111), knot), 7);
            DrawSilk(Curve(knot, new(28 * side, 134), new(59 * side, 92), knot), 6);
        }
        DrawCircle(knot, 13, Garnet, true, -1, true);
        Diamond(knot, 13, Mathf.Pi / 2);
        DrawCircle(knot, 4, Silk, true, -1, true);
    }

    private void DrawTassel(Vector2 p, float size)
    {
        DrawSetTransform(p, 0, Vector2.One * size);
        DrawLine(Vector2.Zero, new(0, 21), Garnet, 7, true);
        for (int i = -5; i <= 5; i++)
            DrawLine(new(i, 22), new(i * 2.6f, 65 - Mathf.Abs(i) * 1.8f), i % 2 == 0 ? Garnet : Silk, 3, true);
        DrawCircle(new(0, 14), 9, Umber, true, -1, true);
        DrawCircle(new(0, 14), 7.5f, Gold, true, -1, true);
        DrawCircle(new(-2, 11), 3, Light, true, -1, true);
        DrawRect(new(-8, 21, 16, 6), Umber);
        DrawRect(new(-7, 22, 14, 3), Light);
        DrawSetTransform(Vector2.Zero);
    }
}
