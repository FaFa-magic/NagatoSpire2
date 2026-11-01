using Godot;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NVector = System.Numerics.Vector2;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NSakuraBarrageVfx : Node2D
{
	private const string ArtPath = "res://NagatoSpire2/images/vfx/sakura_barrage/";
	private static readonly Color GlowColor = new(1f, 180f / 255f, 68f / 255f);
	private static readonly Color[] TrailColors =
	[
		new(204f / 255f, 190f / 255f, 0f, 28f / 255f), new(1f, 235f / 255f, 122f / 255f, 20f / 255f),
		new(247f / 255f, 1f, 197f / 255f, 17f / 255f), new(1f, 1f, 1f, 6f / 255f), new(1f, 1f, 1f, 0f)
	];
	private SakuraBarragePattern.Projectile[] _shots = [];
	private bool[] _spent = [];
	private Texture2D _small = null!;
	private Texture2D _large = null!;
	private Texture2D _glow = null!;
	private Texture2D _trail = null!;
	private Texture2D _smoke = null!;
	private float _time;
	private float _deadline;
	private Func<bool>? _active;

	public override void _Ready()
	{
		ZIndex = 30;
		Material = new CanvasItemMaterial
		{
			BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded
		};
		_small = ResourceLoader.Load<Texture2D>(ArtPath + "chuantoudan.png");
		_large = ResourceLoader.Load<Texture2D>(ArtPath + "kuashetuowei.png");
		_glow = ResourceLoader.Load<Texture2D>(ArtPath + "glow.png");
		_trail = ResourceLoader.Load<Texture2D>(ArtPath + "rocket_tail.png");
		_smoke = ResourceLoader.Load<Texture2D>(ArtPath + "smoke.png");
	}

	public void Initialize(SakuraBarragePattern.Projectile[] shots, Func<bool> active)
	{
		_shots = shots;
		_spent = new bool[shots.Length];
		_active = active;
	}

	public void AdvanceTo(float time) => _deadline = time;
	public void SnapTo(float time) { _time = time; _deadline = time; QueueRedraw(); }
	public void Impact(int index) { _spent[index] = true; QueueRedraw(); }

	public override void _Process(double delta)
	{
		if (_active?.Invoke() == false)
		{
			QueueFree();
			return;
		}
		_time = Math.Min(_deadline, _time + (float)delta);
		QueueRedraw();
	}

	private Vector2 Project(NVector point)
	{
		var viewport = GetViewportRect();
		return GetGlobalTransformWithCanvas().AffineInverse() *
			(viewport.Position + new Vector2(point.X / SakuraBarragePattern.Width * viewport.Size.X,
				point.Y / SakuraBarragePattern.Height * viewport.Size.Y));
	}

	private static NVector GroundOffset(NVector direction, float x, float y = 0f, float z = 0f) =>
		new NVector(direction.X * x - direction.Y * z,
			-(direction.Y * x + direction.X * z) * SakuraBarragePattern.GroundProjection - y * SakuraBarragePattern.HeightProjection)
		* SakuraBarragePattern.WorldToPixels;

	public override void _Draw()
	{
		foreach (var shot in _shots)
		{
			if (_spent[shot.Index] || _time < shot.SpawnTime || _time > shot.EndTime)
				continue;
			var direction = shot.DirectionAt(_time);
			var center = shot.PositionAt(_time);
			if (shot.Large)
			{
				DrawTrail(shot);
				DrawSmoke(shot);
				DrawQuad(_large, center, GroundOffset(direction, 1.2f * 7.5850897f * 0.5f),
					GroundOffset(direction, 0f, 0.4f * 9.752268f * 0.5f), Colors.White);
			}
			else
				DrawQuad(_small, center, GroundOffset(direction, 4f), GroundOffset(direction, 0f, 0.6f),
					new Color(2f, 2f, 2f, 2f));
			DrawGlow(shot);
		}
	}

	private void DrawQuad(Texture2D texture, NVector center, NVector horizontal, NVector vertical, Color color)
	{
		Vector2[] points = [Project(center - horizontal + vertical), Project(center + horizontal + vertical),
			Project(center + horizontal - vertical), Project(center - horizontal - vertical)];
		Vector2[] uv = [new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f)];
		DrawPolygon(points, new Color[] { color }, uv, texture);
	}

	private void DrawGlow(SakuraBarragePattern.Projectile shot)
	{
		float lifetime = shot.Large ? 1f : 0.6f;
		int latest = (int)((_time - shot.SpawnTime) * 4f);
		for (int i = Math.Max(0, latest - (int)MathF.Ceiling(lifetime * 4f)); i <= latest; i++)
		{
			float age = _time - shot.SpawnTime - i / 4f;
			if (age < 0f || age >= lifetime)
				continue;
			float t = age / lifetime;
			float size = (shot.Large ? 1.09f : 1.9f) * 3f * Growth(t);
			var direction = shot.DirectionAt(_time);
			var center = shot.PositionAt(_time) + GroundOffset(direction, shot.Large ? -2.93f - age : 5.81f + age);
			var along = NVector.Normalize(GroundOffset(direction, shot.Large ? -1f : 1f));
			var across = new NVector(-along.Y, along.X);
			float radius = size * SakuraBarragePattern.WorldToPixels * 0.5f;
			float alpha = Fade(t, 11165f / 65535f, 1f, 27767f / 65535f, 100f / 255f);
			DrawQuad(_glow, center, along * radius * (shot.Large ? 1f : 2.5f), across * radius, GlowColor with { A = alpha });
		}
	}

	private void DrawSmoke(SakuraBarragePattern.Projectile shot)
	{
		int latest = (int)((_time - shot.SpawnTime) * 25f);
		for (int i = Math.Max(0, latest - 13); i <= latest; i++)
		{
			float emitted = shot.SpawnTime + i / 25f;
			float age = _time - emitted;
			if (age < 0f || age >= 0.5f)
				continue;
			var center = shot.PositionAt(emitted) + GroundOffset(shot.DirectionAt(emitted), -1.57f, -0.07f);
			float alpha = Fade(age / 0.5f, 19072f / 65535f, 104f / 255f, 42239f / 65535f, 100f / 255f);
			float angle = -MathF.PI / 6f + Fraction((uint)shot.Index * 941u + (uint)i * 4099u) * (Mathf.Tau + MathF.PI / 6f);
			var axis = new NVector(MathF.Cos(angle), MathF.Sin(angle)) * SakuraBarragePattern.WorldToPixels;
			DrawQuad(_smoke, center, axis, new NVector(-axis.Y, axis.X), new Color(90f / 255f, 90f / 255f, 90f / 255f, alpha));
		}
	}

	private void DrawTrail(SakuraBarragePattern.Projectile shot)
	{
		for (int i = 0; i < 16; i++)
		{
			float t0 = i / 16f;
			float t1 = (i + 1) / 16f;
			float time0 = _time - t0 * 0.4f;
			float time1 = _time - t1 * 0.4f;
			if (time0 < shot.SpawnTime)
				break;
			time1 = Math.Max(time1, shot.SpawnTime);
			var first = shot.PositionAt(time0) + GroundOffset(shot.DirectionAt(time0), -0.81f);
			var second = shot.PositionAt(time1) + GroundOffset(shot.DirectionAt(time1), -0.81f);
			var delta = first - second;
			if (delta.LengthSquared() < 0.0001f)
				continue;
			var normal = NVector.Normalize(new NVector(-delta.Y, delta.X)) * (0.6f * SakuraBarragePattern.WorldToPixels);
			var a = normal * (1f - Smooth(t0));
			var b = normal * (1f - Smooth(t1));
			DrawPolygon(new Vector2[] { Project(first + a), Project(second + b), Project(second - b), Project(first - a) },
				new Color[] { TrailColor(t0), TrailColor(t1), TrailColor(t1), TrailColor(t0) },
				new Vector2[] { new(t0, 0f), new(t1, 0f), new(t1, 1f), new(t0, 1f) }, _trail);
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
