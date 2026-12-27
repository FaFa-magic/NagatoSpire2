using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NLoadingShellFlight : Control
{
	internal Vector2 Start;
	internal Vector2 End;
	private const float Flight = .53f;
	private const float Dissolve = .65f;
	private const int Steps = 28;
	private readonly Vector2[] _arc = new Vector2[Steps];
	private readonly Vector2[] _thread = new Vector2[Steps];
	private readonly Color[] _light = new Color[Steps];
	private TextureRect _shell = null!;
	private ColorRect _landing = null!;
	private float _elapsed;
	private Vector2 _bend;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
		_bend = (Start + End) * .5f + new Vector2(-95, -150);
		_shell = new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = NLoadingShellArt.Texture(2),
			Size = new(60, 120), PivotOffset = new(30, 60), MouseFilter = MouseFilterEnum.Ignore,
			StretchMode = TextureRect.StretchModeEnum.Scale
		};
		AddChild(_shell);
		_landing = NLoadingShellArt.CreateCrest(End);
		((ShaderMaterial)_landing.Material).SetShaderParameter("impact", true);
		AddChild(_landing);
		Animate();
	}

	private Vector2 Point(float t) => (1 - t) * (1 - t) * Start + 2 * (1 - t) * t * _bend + t * t * End;
	private Vector2 Tangent(float t) => (_bend - Start).Lerp(End - _bend, t);

	public override void _Process(double delta)
	{
		_elapsed += (float)delta;
		if (_elapsed >= Dissolve)
			QueueFree();
		else
			Animate();
	}

	private void Animate()
	{
		float progress = Mathf.SmoothStep(0, Flight, _elapsed);
		float close = Mathf.SmoothStep(.44f, Flight, _elapsed);
		_shell.Position = Point(progress) - _shell.PivotOffset;
		_shell.Rotation = Tangent(progress).Angle() + Mathf.Pi * .5f;
		_shell.Scale = Vector2.One * Mathf.Lerp(1.2f, .54f, progress) * (1 - close * .7f);
		_shell.Modulate = new Color(1, 1, 1, 1 - close);
		if (_elapsed > .44f)
		{
			_landing.Show();
			((ShaderMaterial)_landing.Material).SetShaderParameter("phase", (_elapsed - .44f) / (Dissolve - .44f));
		}
		QueueRedraw();
	}

	public override void _Draw()
	{
		float head = Mathf.SmoothStep(0, Flight, _elapsed);
		float tail = Mathf.SmoothStep(.21f, Dissolve, _elapsed);
		if (head - tail < .003f)
			return;
		float fade = Mathf.SmoothStep(0, .15f, _elapsed) * (1 - Mathf.SmoothStep(.47f, Dissolve, _elapsed));
		for (int i = 0; i < Steps; i++)
		{
			float v = i / (Steps - 1f);
			float u = Mathf.Lerp(tail, head, v);
			Vector2 normal = Tangent(u).Orthogonal().Normalized();
			_arc[i] = Point(u);
			float coil = Mathf.Sin(v * 7 + 12 * _elapsed) * Mathf.Sin(v * Mathf.Pi);
			_thread[i] = _arc[i] + normal * (coil * 14);
			if (i % 2 == 0)
				continue;
			float k = Mathf.Sin(v * Mathf.Pi) * fade;
			Vector2 dust = _arc[i] + normal * (Mathf.Sin(i * 11.2f + _elapsed * 7) * 31 * (1 - v));
			Vector2 facet = Vector2.FromAngle(i * 3.8f + _elapsed * 12) * (2.8f * k);
			DrawLine(dust - facet, dust + facet, new Color(1, .79f, .35f, k), 1.8f, true);
		}
		Ribbon(_arc, 26, new Color(1, .08f, .3f, .13f), fade);
		Ribbon(_arc, 11, new Color(1, .22f, .35f, .32f), fade);
		Ribbon(_arc, 2.7f, new Color(1, .77f, .65f), fade);
		Ribbon(_thread, 4.5f, new Color(1, .42f, .09f, .31f), fade);
		Ribbon(_thread, 1.3f, new Color(1, .86f, .51f), fade);
	}

	private void Ribbon(Vector2[] path, float width, Color hue, float fade)
	{
		for (int i = 0; i < Steps; i++)
			_light[i] = new Color(hue, hue.A * fade * i / (Steps - 1));
		DrawPolylineColors(path, _light, width, true);
	}
}
