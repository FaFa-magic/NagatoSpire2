using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

internal partial class NNagatoBackyardRoom : Node2D
{
	private const string ArtPath = "res://NagatoSpire2/images/ui/backyard/";
	private readonly Dictionary<string, Texture2D> _textures = [];
	private readonly Dictionary<(string Id, bool Icon), AtlasTexture> _furnitureTextures = [];
	private ShaderMaterial? _iconMaterial;
	private readonly Node2D _floor = new() { YSortEnabled = true, Name = "Floor" };
	private readonly Dictionary<BackyardPlacement, Sprite2D> _placed = [];
	private readonly Sprite2D _preview = new() { ZIndex = 1 };
	private Texture2D _background = null!;
	private Texture2D _coals = null!;
	private Texture2D? _hearth;
	private BackyardHearth _style = null!;
	private Control? _lighting;
	private BackyardPlacement? _candidate;
	private bool _valid;
	private bool _editing;
	private float _time;
	public NNagatoBackyardActor? Actor { get; init; }
	public BackyardScenery Scenery { get; private set; } = new();
	public List<BackyardPlacement> Furniture { get; private set; } = [];

	public static void ReplaceRestSite(Control container)
	{
		var background = container.GetChild<Control>(0);
		var room = new NNagatoBackyardRoom
		{
			Name = "Backyard",
			_lighting = background.GetNode<Control>("%RestSiteLighting")
		};
		container.AddChild(room);
		container.MoveChild(room, 0);
		var (furniture, scenery) = new NagatoBackyardStore().Load();
		room.SetScenery(scenery);
		room.Render(furniture, false);
		var seats = NagatoBackyardLayout.RestPositions(NagatoBackyardLayout.Walkable(room.Furniture));
		var viewport = container.GetViewport();
		void Arrange()
		{
			room.Fit(viewport.GetVisibleRect().Size);
			room.Transform = container.GetGlobalTransformWithCanvas().AffineInverse() * room.Transform;
			for (int i = 0; i < seats.Count; i++)
			{
				Control player = container.GetNode<Control>($"Character_{i + 1}");
				Vector2 feet = NagatoBackyardLayout.Feet(seats[i]);
				player.Position = room.Transform * feet;
				player.Scale = room.Scale * NagatoBackyardLayout.Perspective(feet.Y);
			}
		}
		viewport.SizeChanged += Arrange;
		room.TreeExiting += () => viewport.SizeChanged -= Arrange;
		Arrange();
		background.Hide();
	}

	public override void _Ready()
	{
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		AddChild(_floor);
		if (Actor != null)
			_floor.AddChild(Actor);
		AddChild(_preview);
	}

	private Texture2D Texture(string name)
	{
		if (!_textures.TryGetValue(name, out var texture))
			_textures[name] = texture = ResourceLoader.Load<Texture2D>($"{ArtPath}{name}.png");
		return texture;
	}

	private static AtlasTexture Crop(Texture2D atlas, Rect2 region) => new() { Atlas = atlas, Region = region, FilterClip = true };

	public ShaderMaterial IconMaterial => _iconMaterial ??= new ShaderMaterial
	{
		Shader = ResourceLoader.Load<Shader>("res://NagatoSpire2/shaders/backyard_furniture_icon.gdshader")
	};

	public AtlasTexture FurnitureTexture(BackyardFurniture item, bool icon = false)
	{
		var key = (item.Id, icon);
		if (!_furnitureTextures.TryGetValue(key, out var texture))
		{
			var atlas = Texture(item.Collection == "living" ? "furniture" : $"furniture_{item.Collection}");
			// Keep the feet tight to the floor. Only thumbnails need room for the shadow.
			_furnitureTextures[key] = texture = Crop(atlas, icon ? item.Region.Grow(12) : item.Region);
		}
		return texture;
	}

	private Texture2D Background(string season) => Texture(season == "spring" ? "nagato_backyard_day" : $"nagato_backyard_{season}");

	public AtlasTexture SeasonIcon(string season) => Crop(Background(season), new(740, 193, 570, 326));

	private AtlasTexture HearthTexture(BackyardHearth hearth, bool icon) =>
		Crop(Texture(hearth.Id == "embers" ? "hearth_embers" : "hearths"),
			icon ? hearth.Region.Grow(12) : hearth.Region);

	public AtlasTexture HearthIcon(BackyardHearth hearth)
	{
		if (hearth.Id != "embers")
			return HearthTexture(hearth, icon: true);
		// The long strip in the room would be too thin to read as a button.
		var icon = Texture("hearth_embers_icon");
		float scale = icon.GetWidth() / 1536f;
		return Crop(icon, new(312 * scale, 120 * scale, 924 * scale, 800 * scale));
	}

	public void SetScenery(BackyardScenery scenery)
	{
		_background = Background(scenery.Season);
		_coals ??= HearthTexture(BackyardHearth.Embers, icon: false);
		_style = BackyardHearth.Get(scenery.Hearth);
		_hearth = scenery.Hearth == "embers" ? null : HearthTexture(_style, icon: false);
		Scenery = scenery;
		QueueRedraw();
	}

	public void Fit(Vector2 size)
	{
		float scale = MathF.Min(size.X / 1920, size.Y / 1080);
		Scale = Vector2.One * scale;
		Position = (size - new Vector2(1920, 1080) * scale) / 2;
	}

	public void Render(List<BackyardPlacement> furniture, bool editing)
	{
		_editing = editing;
		Furniture = furniture;
		foreach (var node in _placed.Values)
		{
			_floor.RemoveChild(node);
			node.QueueFree();
		}
		_placed.Clear();
		foreach (var placement in Furniture)
		{
			var sprite = new Sprite2D { Name = placement.Id };
			PositionItem(sprite, placement);
			_placed.Add(placement, sprite);
			_floor.AddChild(sprite);
		}
		Actor?.SetFloor(NagatoBackyardLayout.Walkable(furniture), editing);
		Preview(null);
		QueueRedraw();
	}

	private void PositionItem(Sprite2D sprite, BackyardPlacement placement)
	{
		var area = NagatoBackyardLayout.Floor(placement.Cells);
		var item = placement.Item;
		sprite.Texture = FurnitureTexture(item);
		sprite.Position = new(area.GetCenter().X, area.End.Y - 6);
		sprite.Scale = Vector2.One * (item.Size / item.Region.Size.X) *
			MathF.Min(1, NagatoBackyardLayout.Perspective(sprite.Position.Y));
		sprite.Offset = new(0, -item.Region.Size.Y / 2);
	}

	public BackyardPlacement? Pick(Vector2 point)
	{
		return _placed.Where(pair =>
		{
			var p = pair.Value.ToLocal(point);
			return pair.Value.GetRect().HasPoint(p) && pair.Value.IsPixelOpaque(p);
		}).OrderByDescending(pair => pair.Value.Position.Y).FirstOrDefault().Key;
	}

	public BackyardPlacement? Preview(BackyardFurniture? item, Vector2 mouse = default, bool dragging = false)
	{
		if (item == null || mouse.Y < 500 && !dragging)
		{
			_candidate = null;
			_preview.Visible = false;
			_preview.Texture = null;
			return null;
		}
		if (mouse.Y < 640 || mouse.X < 0 || mouse.X > 1920 || mouse.Y > 1050)
		{
			_candidate = null;
			var icon = FurnitureTexture(item, icon: true);
			_preview.Material = IconMaterial;
			_preview.Texture = icon;
			_preview.Position = mouse;
			_preview.Offset = new(0, -icon.GetHeight() * 0.36f);
			_preview.Scale = Vector2.One * Mathf.Min(178f / icon.GetWidth(), 132f / icon.GetHeight());
			_preview.Modulate = new Color(1, 1, 1, 0.93f);
			_preview.Visible = true;
			return null;
		}
		int x = Mathf.RoundToInt(mouse.X / 80 - item.Width * 0.5f);
		int y = Mathf.RoundToInt((mouse.Y - 650) / 40 - item.Depth * 0.5f);
		var next = new BackyardPlacement(item.Id, x, y);
		if (next != _candidate)
		{
			_candidate = next;
			_valid = CanPlace(next);
			_preview.Material = null;
			PositionItem(_preview, next);
			_preview.Visible = true;
			_preview.Modulate = _valid ? new Color(1, 1, 1, 0.83f) : new Color(1, 0.4f, 0.4f, 0.65f);
		}
		return _valid ? next : null;
	}

	private bool CanPlace(BackyardPlacement placement)
	{
		if (Actor == null || Actor.Feet.Intersects(placement.Cells) || !NagatoBackyardLayout.Fits(placement, Furniture))
			return false;
		var free = NagatoBackyardLayout.Walkable([.. Furniture, placement]);
		return NagatoBackyardLayout.HasExit(free, Actor.Feet.Position) && NagatoBackyardLayout.RestPositions(free).Count == 4;
	}

	public override void _Process(double delta)
	{
		_time += (float)delta;
		if (_lighting is { Visible: false })
			SetProcess(false);
		QueueRedraw();
	}

	public override void _Draw()
	{
		DrawTextureRect(_background, new Rect2(0, 0, 1920, 1080), false);
		DrawGarden();
		if (_lighting is not { Visible: false })
			DrawHearth();
		foreach (var (placement, sprite) in _placed)
			DrawContactShadow(placement.Id, sprite);
		DrawSetTransform(Vector2.Zero);
		if (!_editing)
			return;
		for (int y = 0; y < NagatoBackyardLayout.Rows; y++)
		for (int x = 0; x < NagatoBackyardLayout.Columns; x++)
		{
			var cell = new Rect2I(x, y, 1, 1);
			if (!NagatoBackyardLayout.OnFloor(cell))
				continue;
			Rect2 area = NagatoBackyardLayout.Floor(cell).Grow(-1);
			DrawRect(area, new Color(1, 0.94f, 0.74f, 0.10f));
			DrawRect(area, new Color(1, 0.94f, 0.78f, 0.45f), false, 1.3f);
		}
		if (_candidate != null)
		{
			Rect2 area = NagatoBackyardLayout.Floor(_candidate.Cells);
			Color tint = _valid ? new("55f2ae") : new("ff604c");
			DrawRect(area, new Color(tint, 0.44f));
			DrawRect(area, _valid ? new Color("19624a") : new Color("8a302b"), false, 6);
			DrawRect(area, tint, false, 3);
		}
	}

	private void DrawContactShadow(string id, Sprite2D sprite)
	{
		// Contact patch in fractions of the displayed width. The bottom of a
		// cushion is a tassel, whereas a bonsai rests on a small, shallow pot.
		var (lift, rx, ry) = id switch
		{
			"cushion" => (0.27f, 0.44f, 0.24f),
			"desk" or "table" or "goban" => (0.19f, 0.49f, 0.21f),
			"lamp" or "stoneLamp" => (0.15f, 0.42f, 0.18f),
			"bonsai" or "maple" or "goldfish" => (0.07f, 0.33f, 0.10f),
			"hydrangea" or "lotus" => (0.07f, 0.40f, 0.10f),
			_ => (0.09f, 0.48f, 0.13f)
		};
		float width = sprite.Texture.GetWidth() * sprite.Scale.X;
		DrawSetTransform(sprite.Position + new Vector2(0.02f, -lift) * width, 0, new Vector2(rx, ry) * width);
		DrawCircle(Vector2.Zero, 1.09f, new Color("3a151416"), antialiased: true);
		DrawCircle(Vector2.Zero, 0.94f, new Color("3a15141f"), antialiased: true);
		DrawCircle(Vector2.Zero, 0.79f, new Color("3a151421"), antialiased: true);
	}

	private void DrawGarden()
	{
		bool snow = Scenery.Season == "winter";
		bool petal = Scenery.Season is "spring" or "autumn";
		Color tint = Scenery.Season switch
		{
			"winter" => new("f3faff"),
			"summer" => new("fff9b0"),
			"autumn" => new("ed5824"),
			_ => new("ffc3d8")
		};
		for (int i = 0; i < (snow ? 48 : 13); i++)
		{
			float t = _time * (0.08f + i % 5 * 0.013f) + i * 0.618f;
			float phase = t - MathF.Floor(t);
			float x = 895 + i * 173 % 562 + MathF.Sin(t * 8 + i) * 31;
			float y = 226 + 314 * (Scenery.Season == "summer" ? 1 - phase : phase);
			DrawSetTransform(new(x, y), t * 5, petal ? new(1.5f, 0.62f) : Vector2.One);
			DrawCircle(Vector2.Zero, petal ? 3.5f : 1.3f + i % 3 * 0.55f,
				new Color(tint, MathF.Sin(phase * Mathf.Pi) * 0.85f), antialiased: true);
		}
		DrawSetTransform(Vector2.Zero);
	}

	private void DrawHearth()
	{
		bool fire = _style.Id == "bonfire";
		float flicker = MathF.Sin(_time * 7) * 0.02f + MathF.Sin(_time * 11) * 0.015f;
		DrawSetTransform(new(960, 754), 0, new(1, 0.34f));
		for (int i = 1; i <= 12; i++)
			DrawCircle(Vector2.Zero, (fire ? 20 : 15) * i + 8 * MathF.Sin(_time * 3), new Color(1, 0.34f, 0.04f, 0.055f));
		DrawSetTransform(Vector2.Zero);

		// Two offset rows sit inside the existing recessed irori in all four backgrounds.
		float bedWidth = BackyardHearth.Embers.Size;
		DrawTextureRect(_coals, new(820, 722, 265, 34), false, new Color("cda7a0"));
		DrawTextureRect(_coals, new(960 - bedWidth / 2, 735, bedWidth, 33), false, Colors.White * (1 + flicker));
		float height = _style.Size * _style.Region.Size.Y / _style.Region.Size.X;
		if (_hearth != null)
		{
			if (fire)
				height *= 1 + flicker;
			DrawTextureRect(_hearth, new(960 - _style.Size / 2, 765 - height, _style.Size, height), false);
		}

		if (_style.Id is "embers" or "bonfire")
		{
			for (int i = 0; i < 13; i++)
			{
				float t = _time * 0.7f + i * 1.618f;
				float phase = t - MathF.Floor(t);
				Vector2 ember = new(960 + 89 * MathF.Sin(i * 4.1f) + MathF.Sin(t * 5) * 8, 758 - (fire ? 188 : 76) * phase);
				DrawCircle(ember, 2.6f - 1.8f * phase, new Color(1, 0.74f, 0.34f, 1 - phase), antialiased: true);
			}
			return;
		}

		// Emission points follow the spout, lid or grill in the painted sprite.
		var (x, y, spread) = _style.Id switch
		{
			"kettle" => (-70f, 0.42f, 2f),
			"hotpot" => (0f, 0.29f, 54f),
			"grilledFish" => (0f, 0.32f, 45f),
			"mochi" => (0f, 0.18f, 39f),
			_ => (26f, 0.07f, 0f)
		};
		bool incense = _style.Id == "foxIncense";
		int count = incense ? 26 : 16;
		for (int i = 0; i < count; i++)
		{
			float phase = (_time * (incense ? 0.35f : 0.58f) + (float)i / count) % 1;
			float drift = MathF.Sin(phase * 8 - _time * 2) * (3 + phase * 10);
			Vector2 mist = new(960 + x + spread * MathF.Sin(i * 4.1f) + drift,
				765 - height * (1 - y) - (incense ? 94 : 71) * phase);
			float alpha = MathF.Sin(Mathf.Pi * phase);
			DrawCircle(mist, incense ? 2 + phase * 3 : 4 + phase * 9,
				incense ? new Color(0.9f, 0.88f, 1, 0.19f * alpha) : new Color(1, 0.95f, 0.87f, 0.12f * alpha), antialiased: true);
		}
	}
}
