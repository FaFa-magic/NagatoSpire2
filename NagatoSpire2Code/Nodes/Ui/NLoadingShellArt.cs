using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NLoadingShellArt : Control
{
	internal const string AtlasPath = "res://NagatoSpire2/images/ui/loading/loading_shell_atlas.png";
	internal const string GroundPath = "res://NagatoSpire2/scenes/ui/loading_shell_ground.tscn";
	internal const string CrestPath = "res://NagatoSpire2/shaders/vfx/nagato_loading_crest.gdshader";
	private TextureRect _door = null!;
	private ColorRect _crest = null!;
	private int _loaded;
	private float _pulse;
	private float _duration;
	private Label _count = null!;
	private Label _cost = null!;
	private readonly List<Polygon2D> _charges = [];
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
		AddChild(ResourceLoader.Load<PackedScene>(GroundPath).Instantiate());
		AddChild(Sprite(Texture(0)));
		for (int i = 0; i < 6; i++)
		{
			float bottom = 249 - i * 17;
			var charge = new Polygon2D
			{
				Name = "LoadedCharge" + i, Visible = false, Color = new Color("d5a553"),
				Polygon = [new(51, bottom - 13), new(91, bottom - 13), new(94, bottom - 7),
					new(91, bottom), new(51, bottom), new(48, bottom - 7)]
			};
			charge.AddChild(new Polygon2D
			{
				Color = new Color("963b2b"),
				Polygon = [new(53, bottom - 10), new(89, bottom - 10), new(91, bottom - 7),
					new(89, bottom - 3), new(53, bottom - 3), new(51, bottom - 7)]
			});
			_charges.Add(charge);
			AddChild(charge);
		}
		_door = Sprite(Texture(1));
		AddChild(_door);
		_crest = CreateCrest(new Vector2(72, 198));
		AddChild(_crest);
		_cost = AddBadge("NextEnergy", new(96, 222),
			"res://NagatoSpire2/images/packed/sprite_fonts/Nagato_energy_icon_original.png");
		_count = AddBadge("PileCount", new(96, 270),
			"res://images/packed/combat_ui/pile_button_count.png");
		SetValues(0, 0);
		SetProcess(false);
	}

	internal void SetValues(int count, int nextCost)
	{
		if (count > _loaded)
			Pulse(false);
		_loaded = count;
		_count.Text = count.ToString();
		_cost.Text = nextCost.ToString();
		for (int i = 0; i < _charges.Count; i++)
			_charges[i].Visible = i < Math.Clamp(count, 0, 6);
	}

	internal static ColorRect CreateCrest(Vector2 center)
	{
		var size = new Vector2(240, 240);
		return new ColorRect
		{
			Position = center - size * .5f, Size = size, Visible = false, MouseFilter = MouseFilterEnum.Ignore,
			Material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(CrestPath) }
		};
	}

	private void Pulse(bool seal)
	{
		_duration = seal ? .38f : .48f;
		_pulse = 0;
		var light = (ShaderMaterial)_crest.Material;
		light.SetShaderParameter("phase", 0f);
		light.SetShaderParameter("seal", seal);
		_crest.Show();
		SetProcess(true);
	}

	internal void Seal()
	{
		SetOpen(false);
		Pulse(true);
	}

	internal void SetOpen(bool open)
	{
		if (_open == open)
			return;
		_open = open;
		SetProcess(true);
	}

	public override void _Process(double delta)
	{
		_opening = Mathf.MoveToward(_opening, _open ? 1 : 0, (float)delta * 3.8f);
		float eased = _opening * _opening * (3 - 2 * _opening);
		_door.Position = new(-49 * eased, 0);
		if (_crest.Visible)
		{
			_pulse += (float)delta;
			if (_pulse >= _duration)
				_crest.Hide();
			else
				((ShaderMaterial)_crest.Material).SetShaderParameter("phase", _pulse / _duration);
		}
		if (!_crest.Visible && _opening == (_open ? 1 : 0))
			SetProcess(false);
	}

	private static TextureRect Sprite(Texture2D texture) => new()
	{
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = texture, Size = new(144, 320),
		MouseFilter = MouseFilterEnum.Ignore, StretchMode = TextureRect.StretchModeEnum.Scale
	};

	private Label AddBadge(string name, Vector2 position, string texturePath)
	{
		var badge = new Control { Name = name, Position = position, Size = new(48, 48),
			MouseFilter = MouseFilterEnum.Ignore };
		badge.AddChild(new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			Texture = ResourceLoader.Load<Texture2D>(texturePath), Size = new(48, 48),
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore
		});
		var number = Text(Vector2.Zero, new(48, 48), 26);
		number.Name = "Number";
		number.AddThemeColorOverride("font_color", new Color(1, .964706f, .886275f));
		number.AddThemeColorOverride("font_outline_color", new Color(.532586f, .122998f, .123998f));
		number.AddThemeFontOverride("font", ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres"));
		number.AddThemeConstantOverride("outline_size", name == "PileCount" ? 12 : 7);
		badge.AddChild(number);
		AddChild(badge);
		return number;
	}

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
