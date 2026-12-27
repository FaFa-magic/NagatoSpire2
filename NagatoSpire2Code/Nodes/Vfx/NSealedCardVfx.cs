using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NSealedCardVfx : Control
{
	public const string ScenePath = "res://NagatoSpire2/scenes/cards/overlays/afflictions/Sealed.tscn";

	private static ArrayMesh? _knot;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		PivotOffset = new Vector2(150, 151);
		_knot ??= MakeKnot();
		Scale = Vector2.One * 1.045f;
		Modulate = new Color(1, .91f, .73f, 0);
		var entry = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		entry.TweenProperty(this, "scale", Vector2.One, .42);
		entry.TweenProperty(this, "modulate", Colors.White, .33);
	}

	public override void _Draw() => DrawMesh(_knot!, null);

	private static ArrayMesh MakeKnot()
	{
		var points = new List<Vector2>();
		var uv = new List<Vector2>();
		var indices = new List<int>();
		void Braid(Vector2[] path, bool fringe = false)
		{
			float travel = 0;
			for (int i = 0; i < path.Length; i++)
			{
				var tangent = path[Math.Min(i + 1, path.Length - 1)] - path[Math.Max(i - 1, 0)];
				var normal = tangent.Orthogonal().Normalized() * 11;
				int v = points.Count;
				if (i > 0)
				{
					travel += path[i].DistanceTo(path[i - 1]);
					indices.AddRange([v - 2, v - 1, v, v, v - 1, v + 1]);
				}
				points.Add(path[i] - normal);
				points.Add(path[i] + normal);
				float s = fringe ? -1 - travel : travel;
				uv.Add(new Vector2(-11, s));
				uv.Add(new Vector2(11, s));
			}
		}

		Braid(Bezier(new(-5, 66), new(56, 97), new(230, 175), new(305, 236)));
		Braid(Bezier(new(305, 66), new(244, 97), new(70, 175), new(-5, 236)));
		Braid(Join(
			Bezier(new(149, 161), new(117, 147), new(88, 119), new(104, 103)),
			Bezier(new(104, 103), new(120, 84), new(153, 103), new(156, 132)),
			Bezier(new(156, 132), new(160, 160), new(165, 183), new(194, 179)),
			Bezier(new(194, 179), new(216, 173), new(199, 143), new(151, 143))));
		Braid(Join(
			Bezier(new(151, 162), new(184, 147), new(213, 118), new(197, 103)),
			Bezier(new(197, 103), new(180, 84), new(147, 103), new(144, 133)),
			Bezier(new(144, 133), new(140, 162), new(135, 184), new(107, 179)),
			Bezier(new(107, 179), new(84, 173), new(101, 143), new(151, 143))));
		Braid(Bezier(new(143, 164), new(143, 186), new(128, 194), new(128, 215)));
		Braid(Bezier(new(159, 164), new(159, 186), new(174, 194), new(174, 215)));
		Braid(Bezier(new(134, 151), new(145, 141), new(157, 139), new(166, 150)));
		Braid([new(128, 215), new(125, 237)], true);
		Braid([new(174, 215), new(177, 237)], true);

		using var arrays = new Godot.Collections.Array();
		arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
		arrays[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
		arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
		var mesh = new ArrayMesh();
		mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		return mesh;
	}

	private static Vector2[] Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
	{
		Vector2[] points = new Vector2[49];
		for (int i = 0; i < points.Length; i++)
		{
			float t = i / (float)(points.Length - 1);
			float u = 1f - t;
			points[i] = u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
		}
		return points;
	}

	private static Vector2[] Join(params Vector2[][] paths) =>
		paths.SelectMany((path, index) => index == 0 ? path : path.Skip(1)).ToArray();
}
