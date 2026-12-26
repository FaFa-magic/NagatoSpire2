using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

internal partial class NNagatoBackyardRoom : Node2D
{
	private const string ArtPath = "res://NagatoSpire2/images/ui/backyard/";
	private readonly Dictionary<string, Texture2D> _textures = [];
	private readonly Node2D _floor = new() { YSortEnabled = true, Name = "Floor" };
	private readonly Dictionary<BackyardPlacement, Sprite2D> _placed = [];
	private readonly Sprite2D _preview = new() { ZIndex = 1 };
	private Texture2D _background = null!;
	private Texture2D? _hearth;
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

	public AtlasTexture FurnitureIcon(BackyardFurniture item) =>
		Crop(Texture(item.Collection == "living" ? "furniture" : $"furniture_{item.Collection}"), item.Region);

	private Texture2D Background(string season) => Texture(season == "spring" ? "nagato_backyard_day" : $"nagato_backyard_{season}");

	public AtlasTexture SeasonIcon(string season) => Crop(Background(season), new(740, 193, 570, 326));

	public AtlasTexture HearthIcon(string hearth) =>
		Crop(hearth == "embers" ? _background : Texture("hearths"), BackyardScenery.Hearths[hearth]);

	public void SetScenery(BackyardScenery scenery)
	{
		_background = Background(scenery.Season);
		_hearth = scenery.Hearth == "embers" ? null : HearthIcon(scenery.Hearth);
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
		sprite.Texture = FurnitureIcon(item);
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
		if (mouse.Y < 640)
		{
			_candidate = null;
			_preview.Texture ??= FurnitureIcon(item);
			_preview.Position = mouse;
			_preview.Offset = new Vector2(0, -item.Region.Size.Y * 0.4f);
			_preview.Scale = Vector2.One * (item.Size * 0.82f / item.Region.Size.X);
			_preview.Modulate = new Color(1, 1, 1, 0.8f);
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
		foreach (var pair in _placed)
		{
			DrawSetTransform(pair.Value.Position - new Vector2(0, 10), 0, new(1, 0.18f));
			DrawCircle(Vector2.Zero, pair.Key.Item.Size * 0.48f, new Color(0.19f, 0.09f, 0.06f, 0.19f), antialiased: true);
		}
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
			DrawRect(area, new Color(1, 0.94f, 0.74f, 0.16f));
			DrawRect(area, new Color(1, 0.94f, 0.78f, 0.55f), false, 1.4f);
		}
		if (_candidate != null)
		{
			Rect2 area = NagatoBackyardLayout.Floor(_candidate.Cells);
			Color tint = _valid ? new("61ebad") : new("ff4942");
			DrawRect(area, new Color(tint, 0.4f));
			DrawRect(area, tint, false, 4);
		}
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
		bool fire = Scenery.Hearth == "bonfire";
		bool steam = Scenery.Hearth is "kettle" or "hotpot";
		float flicker = MathF.Sin(_time * 7) * 0.02f + MathF.Sin(_time * 11) * 0.015f;
		DrawSetTransform(new(960, 754), 0, new(1, 0.34f));
		for (int i = 1; i <= 12; i++)
			DrawCircle(Vector2.Zero, (fire ? 20 : 15) * i + 8 * MathF.Sin(_time * 3), new Color(1, 0.34f, 0.04f, 0.055f));
		DrawSetTransform(Vector2.Zero);
		if (_hearth != null)
		{
			float height = 345 * _hearth.GetHeight() / _hearth.GetWidth();
			if (fire)
				height *= 1 + flicker;
			DrawTextureRect(_hearth, new(787.5f, 771 - height, 345, height), false);
		}
		for (int i = 0; i < 13; i++)
		{
			float t = _time * 0.7f + i * 1.618f;
			float phase = t - MathF.Floor(t);
			if (steam)
			{
				float origin = Scenery.Hearth == "kettle" ? 891 : 960 + 61 * MathF.Sin(i * 4.1f);
				Vector2 mist = new(origin + MathF.Sin(t * 5) * 7, 698 - 90 * phase);
				DrawCircle(mist, 3 + 9 * phase, new Color(1, 0.95f, 0.87f, 0.085f * (1 - phase)), antialiased: true);
				continue;
			}
			Vector2 ember = new(960 + 89 * MathF.Sin(i * 4.1f) + MathF.Sin(t * 5) * 8, 758 - (fire ? 180 : 97) * phase);
			DrawCircle(ember, 2.8f - 1.9f * phase, new Color(1, 0.74f, 0.34f, 1 - phase), antialiased: true);
		}
	}
}
