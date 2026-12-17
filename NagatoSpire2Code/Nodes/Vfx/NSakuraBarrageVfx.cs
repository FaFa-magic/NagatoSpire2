using Godot;
using MegaCrit.Sts2.Core.Assets;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NVector = System.Numerics.Vector2;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NSakuraBarrageVfx : Node2D
{
	private const string ArtPath = "res://NagatoSpire2/images/vfx/sakura_barrage/";
	private const string SmallPath = ArtPath + "chuantoudan.png";
	private const string LargePath = ArtPath + "kuashetuowei.png";
	private const string GlowPath = ArtPath + "glow.png";
	private const string TrailPath = ArtPath + "rocket_tail.png";
	private const string SmokePath = ArtPath + "smoke.png";
	private const int TrailSegments = 16;
	public static IEnumerable<string> AssetPaths => [SmallPath, LargePath, GlowPath, TrailPath, SmokePath];

	private static readonly Color GlowColor = new(1f, 180f / 255f, 68f / 255f);
	private static readonly Color[] TrailColors =
	[
		new(204f / 255f, 190f / 255f, 0f, 28f / 255f), new(1f, 235f / 255f, 122f / 255f, 20f / 255f),
		new(247f / 255f, 1f, 197f / 255f, 17f / 255f), new(1f, 1f, 1f, 6f / 255f), new(1f, 1f, 1f, 0f)
	];
	private SakuraBarragePattern.Projectile[] _shots = [];
	private bool[] _spent = [];
	private QuadBatch _small = null!;
	private QuadBatch _large = null!;
	private QuadBatch _glow = null!;
	private QuadBatch _trail = null!;
	private QuadBatch _smoke = null!;
	private float _elapsed;
	private float _deadline;
	private float PlaybackTime => Math.Min(_elapsed, _deadline);
	private Func<bool>? _active;

	public override void _Ready()
	{
		ZIndex = 30;
		Material = new CanvasItemMaterial
		{
			BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded
		};
	}

	public void Initialize(SakuraBarragePattern.Projectile[] shots, Func<bool> active)
	{
		_shots = shots;
		_spent = new bool[shots.Length];
		_active = active;
		int large = shots.Count(shot => shot.Large);
		int small = shots.Length - large;
		_small = new QuadBatch(SmallPath, small);
		_large = new QuadBatch(LargePath, large);
		_glow = new QuadBatch(GlowPath, small * 3 + large * 5);
		_trail = new QuadBatch(TrailPath, large * TrailSegments);
		_smoke = new QuadBatch(SmokePath, large * 14);
	}

	public float AdvanceTo(float time)
	{
		_deadline = time;
		return time - _elapsed;
	}

	public void SnapTo(float time)
	{
		_elapsed = Math.Max(_elapsed, time);
		_deadline = time;
		QueueRedraw();
	}

	public void Impact(int index) { _spent[index] = true; QueueRedraw(); }

	public override void _Process(double delta)
	{
		if (_active?.Invoke() == false)
		{
			QueueFree();
			return;
		}
		if (_elapsed >= _deadline)
			return;
		_elapsed += (float)delta;
		QueueRedraw();
	}

	private static NVector GroundOffset(NVector direction, float x, float y = 0f, float z = 0f) =>
		new NVector(direction.X * x - direction.Y * z,
			-(direction.Y * x + direction.X * z) * SakuraBarragePattern.GroundProjection - y * SakuraBarragePattern.HeightProjection)
		* SakuraBarragePattern.WorldToPixels;

	public override void _Draw()
	{
		var viewport = GetViewportRect();
		var projection = new Transform2D(Vector2.Right * (viewport.Size.X / SakuraBarragePattern.Width),
			Vector2.Down * (viewport.Size.Y / SakuraBarragePattern.Height), viewport.Position);
		DrawSetTransformMatrix(GetGlobalTransformWithCanvas().AffineInverse() * projection);
		float time = PlaybackTime;
		foreach (var shot in _shots)
		{
			if (_spent[shot.Index] || time < shot.SpawnTime || time > shot.EndTime)
				continue;
			var direction = shot.DirectionAt(time);
			var center = shot.PositionAt(time);
			if (shot.Large)
			{
				DrawTrail(shot, time);
				DrawSmoke(shot, time);
				DrawQuad(_large, center, GroundOffset(direction, 1.2f * 7.5850897f * 0.5f),
					GroundOffset(direction, 0f, 0.4f * 9.752268f * 0.5f), Colors.White);
			}
			else
				DrawQuad(_small, center, GroundOffset(direction, 4f), GroundOffset(direction, 0f, 0.6f),
					new Color(2f, 2f, 2f, 2f));
			DrawGlow(shot, time, center, direction);
		}
		var canvas = GetCanvasItem();
		_trail.Flush(canvas);
		_smoke.Flush(canvas);
		_large.Flush(canvas);
		_small.Flush(canvas);
		_glow.Flush(canvas);
	}

	private static void DrawQuad(QuadBatch batch, NVector center, NVector horizontal, NVector vertical, Color color) =>
		batch.Add(center - horizontal + vertical, center + horizontal + vertical,
			center + horizontal - vertical, center - horizontal - vertical, color, color);

	private void DrawGlow(SakuraBarragePattern.Projectile shot, float time, NVector position, NVector direction)
	{
		float lifetime = shot.Large ? 1f : 0.6f;
		var along = NVector.Normalize(GroundOffset(direction, shot.Large ? -1f : 1f));
		var across = new NVector(-along.Y, along.X);
		int latest = (int)((time - shot.SpawnTime) * 4f);
		for (int i = Math.Max(0, latest - (int)MathF.Ceiling(lifetime * 4f)); i <= latest; i++)
		{
			float age = time - shot.SpawnTime - i / 4f;
			if (age <= 0f || age >= lifetime)
				continue;
			float t = age / lifetime;
			float size = (shot.Large ? 1.09f : 1.9f) * 3f * Growth(t);
			var center = position + GroundOffset(direction, shot.Large ? -2.93f - age : 5.81f + age);
			float radius = size * SakuraBarragePattern.WorldToPixels * 0.5f;
			float alpha = Fade(t, 11165f / 65535f, 1f, 27767f / 65535f, 100f / 255f);
			DrawQuad(_glow, center, along * radius * (shot.Large ? 1f : 2.5f), across * radius, GlowColor with { A = alpha });
		}
	}

	private void DrawSmoke(SakuraBarragePattern.Projectile shot, float time)
	{
		int latest = (int)((time - shot.SpawnTime) * 25f);
		for (int i = Math.Max(0, latest - 13); i <= latest; i++)
		{
			float emitted = shot.SpawnTime + i / 25f;
			float age = time - emitted;
			if (age < 0f || age >= 0.5f)
				continue;
			var center = shot.PositionAt(emitted) + GroundOffset(shot.DirectionAt(emitted), -1.57f, -0.07f);
			float alpha = Fade(age / 0.5f, 19072f / 65535f, 104f / 255f, 42239f / 65535f, 100f / 255f);
			float angle = -MathF.PI / 6f + Fraction((uint)shot.Index * 941u + (uint)i * 4099u) * (Mathf.Tau + MathF.PI / 6f);
			var axis = new NVector(MathF.Cos(angle), MathF.Sin(angle)) * SakuraBarragePattern.WorldToPixels;
			DrawQuad(_smoke, center, axis, new NVector(-axis.Y, axis.X), new Color(90f / 255f, 90f / 255f, 90f / 255f, alpha));
		}
	}

	private void DrawTrail(SakuraBarragePattern.Projectile shot, float time)
	{
		var first = shot.PositionAt(time) + GroundOffset(shot.DirectionAt(time), -0.81f);
		for (int i = 0; i < TrailSegments; i++)
		{
			float t0 = (float)i / TrailSegments;
			float t1 = (float)(i + 1) / TrailSegments;
			float time0 = time - t0 * 0.4f;
			float time1 = time - t1 * 0.4f;
			if (time0 <= shot.SpawnTime)
				break;
			time1 = Math.Max(time1, shot.SpawnTime);
			var second = shot.PositionAt(time1) + GroundOffset(shot.DirectionAt(time1), -0.81f);
			var delta = first - second;
			if (delta.LengthSquared() < 0.0001f)
				continue;
			var normal = NVector.Normalize(new NVector(-delta.Y, delta.X)) * (0.6f * SakuraBarragePattern.WorldToPixels);
			var a = normal * (1f - Smooth(t0));
			var b = normal * (1f - Smooth(t1));
			_trail.Add(first + a, second + b, second - b, first - a, TrailColor(t0), TrailColor(t1), t0, t1);
			first = second;
		}
	}

	private sealed class QuadBatch
	{
		private readonly Texture2D _texture;
		private readonly int[] _indices;
		private readonly Vector2[] _vertices;
		private readonly Vector2[] _uv;
		private readonly Color[] _colors;
		private int _count;

		public QuadBatch(string path, int capacity)
		{
			_texture = PreloadManager.Cache.GetTexture2D(path);
			_indices = new int[capacity * 6];
			_vertices = new Vector2[capacity * 4];
			_uv = new Vector2[capacity * 4];
			_colors = new Color[capacity * 4];
			for (int i = 0, v = 0; i < _indices.Length; i += 6, v += 4)
			{
				_indices[i] = _indices[i + 3] = v;
				_indices[i + 1] = v + 1;
				_indices[i + 2] = _indices[i + 4] = v + 2;
				_indices[i + 5] = v + 3;
			}
		}

		public void Add(NVector a, NVector b, NVector c, NVector d, Color start, Color end, float u0 = 0f, float u1 = 1f)
		{
			int v = _count++ * 4;
			_vertices[v] = new(a.X, a.Y);
			_vertices[v + 1] = new(b.X, b.Y);
			_vertices[v + 2] = new(c.X, c.Y);
			_vertices[v + 3] = new(d.X, d.Y);
			_colors[v] = _colors[v + 3] = start;
			_colors[v + 1] = _colors[v + 2] = end;
			_uv[v] = new(u0, 0);
			_uv[v + 1] = new(u1, 0);
			_uv[v + 2] = new(u1, 1);
			_uv[v + 3] = new(u0, 1);
		}

		public void Flush(Rid canvas)
		{
			if (_count == 0)
				return;
			int length = _count * 4;
			RenderingServer.CanvasItemAddTriangleArray(canvas, _indices.AsSpan(0, _count * 6),
				_vertices.AsSpan(0, length), _colors.AsSpan(0, length), _uv.AsSpan(0, length),
				default, default, _texture.GetRid(), -1);
			_count = 0;
		}
	}

	private static Color TrailColor(float t)
	{
		float index = Math.Clamp(t * 4f, 0f, 4f);
		int first = Math.Min((int)index, 3);
		return TrailColors[first].Lerp(TrailColors[first + 1], index - first);
	}

	private static float Fraction(uint value)
	{
		value = (value ^ (value >> 16)) * 0x7feb352du;
		value = (value ^ (value >> 15)) * 0x846ca68bu;
		return (value ^ (value >> 16)) / (float)uint.MaxValue;
	}

	private static float Growth(float t) => 3.0999067f * (t * t * t - 2f * t * t + t) - 2f * t * t * t + 3f * t * t;
	private static float Smooth(float t) => t * t * (3f - 2f * t);
	private static float Fade(float t, float peakTime, float peak, float middleTime, float middle) => t <= peakTime
		? peak * t / peakTime : t <= middleTime ? Mathf.Lerp(peak, middle, (t - peakTime) / (middleTime - peakTime))
		: middle * (1f - t) / (1f - middleTime);
}
