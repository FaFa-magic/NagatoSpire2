using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>A short curved shell flight drawn in combat-UI coordinates.</summary>
public partial class NLoadingShellFlight : Control
{
	internal Vector2 Start;
	internal Vector2 End;
	private TextureRect _shell = null!;
	private float _elapsed;
	private Vector2 _bend;

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		_bend = (Start + End) * .5f + new Vector2(-95, -150);
		_shell = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			Texture = NLoadingShellArt.Texture(2), Size = new(60, 120),
			PivotOffset = new(30, 60), MouseFilter = MouseFilterEnum.Ignore,
			StretchMode = TextureRect.StretchModeEnum.Scale };
		AddChild(_shell);
	}

	private Vector2 Point(float t) => (1 - t) * (1 - t) * Start + 2 * (1 - t) * t * _bend + t * t * End;

	public override void _Process(double delta)
	{
		_elapsed += (float)delta;
		float t = Mathf.Clamp(_elapsed / .65f, 0, 1);
		float travel = t * t * (3 - 2 * t);
		_shell.Position = Point(travel) - _shell.Size * .5f;
		_shell.Rotation = (Point(Mathf.Min(travel + .02f, 1)) - Point(Mathf.Max(travel - .02f, 0))).Angle() + Mathf.Pi * .5f;
		_shell.Scale = Vector2.One * Mathf.Lerp(1.2f, .5f, t);
		QueueRedraw();
		if (_elapsed >= .72f) QueueFree();
	}

	public override void _Draw()
	{
		float head = Mathf.Clamp(_elapsed / .65f, 0, 1);
		head = head * head * (3 - 2 * head);
		float tail = Mathf.Max(0, head - .32f);
		for (int i = 1; i <= 24; i++)
		{
			float a = Mathf.Lerp(tail, head, (i - 1) / 24f);
			float b = Mathf.Lerp(tail, head, i / 24f);
			DrawLine(Point(a), Point(b), new Color(1, .72f, .78f, i / 24f * .8f), 4, true);
			if (i % 4 == 0)
				DrawCircle(Point(a) + new Vector2(10 * Mathf.Sin(i), -12 * Mathf.Cos(i)), 4,
					new Color(1, .82f, .67f, .7f));
		}
	}
}
