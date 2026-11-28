using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>Layered shell artwork. The pile button owns all input.</summary>
public partial class NLoadingShellArt : Control
{
	internal const string AtlasPath = "res://NagatoSpire2/images/ui/loading/loading_shell_atlas.png";
	private TextureRect _door = null!;
	private Label _count = null!;
	private Label _cost = null!;
	private float _opening;
	private bool _open;

	internal static AtlasTexture Texture(int cell)
	{
		var atlas = ResourceLoader.Load<Texture2D>(AtlasPath);
		var cellSize = new Vector2(atlas.GetWidth() / 3f, atlas.GetHeight());
		return new AtlasTexture { Atlas = atlas, Region = new Rect2(new Vector2(cell * cellSize.X, 0), cellSize),
			FilterClip = true };
	}

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		Size = new(144, 320);
		AddChild(Sprite(Texture(0)));
		_door = Sprite(Texture(1));
		AddChild(_door);
		_count = Text(new(38, 148), new(68, 39), 30);
		_cost = Text(new(38, 188), new(68, 32), 23);
		AddChild(_count);
		AddChild(_cost);
		SetValues(0, "—");
	}

	internal void SetValues(int count, string cost)
	{
		_count.Text = "×" + count;
		_cost.Text = "E " + cost;
	}

	internal void SetOpen(bool open, bool immediate = false)
	{
		_open = open;
		if (immediate) _opening = open ? 1 : 0;
	}

	public override void _Process(double delta)
	{
		_opening = Mathf.MoveToward(_opening, _open ? 1 : 0, (float)delta * 3.8f);
		float eased = _opening * _opening * (3 - 2 * _opening);
		_door.Position = new(-30 * eased, 0);
		_door.Scale = new(1 - .50f * eased, 1);
		_door.Modulate = new Color(1, 1, 1, 1 - .25f * eased);
	}

	private static TextureRect Sprite(Texture2D texture) => new()
	{
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = texture, Size = new(144, 320),
		MouseFilter = MouseFilterEnum.Ignore, StretchMode = TextureRect.StretchModeEnum.Scale
	};

	private static Label Text(Vector2 position, Vector2 size, int fontSize)
	{
		var label = new Label { Position = position, Size = size, MouseFilter = MouseFilterEnum.Ignore,
			HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
		label.AddThemeFontSizeOverride("font_size", fontSize);
		label.AddThemeColorOverride("font_color", new Color("fff1ca"));
		label.AddThemeColorOverride("font_outline_color", new Color("291916"));
		label.AddThemeConstantOverride("outline_size", 5);
		return label;
	}
}
