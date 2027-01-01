using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using NagatoSpire2.NagatoSpire2Code.Characters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

[GlobalClass]
public partial class NNagatoBackyardScreen : Control
{
	private enum Page { Home, Arrange, Shop, Scenery }

	private NNagatoBackyardRoom _room = null!;
	private NagatoBackyardStore _store = null!;
	private NBackButton _backButton = null!;
	private Node2D _hud = null!;
	private Font _font = null!;
	private Texture2D _diamond = null!;
	private Texture2D _navigation = null!;
	private Texture2D? _paper;
	private Page _page;
	private string _collection = "living";
	private BackyardFurniture? _selected;
	private BackyardHearth? _previewHearth;
	private BackyardScenery? _returnScenery;
	private BackyardPlacement? _moving;
	private BackyardPlacement? _dropTarget;
	private bool _dragging;
	private List<BackyardPlacement> _saved = [];
	private BackyardScenery _savedScenery = new();
	private Tween? _fade;
	private bool _closing;
	public Action? CloseRequested { get; set; }
	public bool IsMultiplayer { get; set; }
	public NagatoSkin Skin { get; set; }

	private static string Text(string key, int? price = null)
	{
		var text = new LocString("main_menu_ui", "NAGATO_BACKYARD." + key);
		if (price.HasValue)
			text.Add("Price", price.Value);
		return text.GetFormattedText();
	}

	public override void _Ready()
	{
		_store = new NagatoBackyardStore();
		(_saved, _savedScenery) = _store.Load();
		_room = new NNagatoBackyardRoom { Name = "Room", Actor = new NNagatoBackyardActor { Skin = Skin, Name = "Nagato" } };
		GetNode("Stage").AddChild(_room);
		_hud = GetNode<Node2D>("Hud");
		_font = GetNode<Label>("Status").GetThemeFont("font");
		_diamond = ResourceLoader.Load<Texture2D>("res://NagatoSpire2/images/diamond.png");
		_navigation = ResourceLoader.Load<Texture2D>("res://NagatoSpire2/images/ui/backyard/backyard_navigation.png");
		_backButton = GetNode<NBackButton>("BackButton");
		_backButton.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => RequestClose()));
		NHotkeyManager.Instance?.AddBlockingScreen(this);
		GetNode<Label>("Status").Text = Text(IsMultiplayer ? "multiplayer_status" : "status");
		Resized += RefreshLayout;
		RefreshLayout();
		ShowPage(Page.Home);
		Modulate = new Color(1f, 1f, 1f, 0f);
		_fade = CreateTween();
		_fade.TweenProperty(this, "modulate:a", 1f, 0.24f);
		_backButton.Enable();
		_backButton.FocusMode = FocusModeEnum.All;
		_backButton.GrabFocus();
	}

	private void RefreshLayout()
	{
		_room.Fit(Size);
		_hud.Transform = _room.Transform;
	}

	private void ShowPage(Page page)
	{
		_page = page;
		_dragging = false;
		_returnScenery = null;
		if (_collection == "hearth")
			_collection = "living";
		ClearSelection();
		_backButton.Visible = page == Page.Home;
		_room.SetScenery(_savedScenery);
		_room.Render([.. _saved], page == Page.Arrange);
		RefreshHud();
	}

	private void RefreshHud(string? message = null)
	{
		foreach (Node child in _hud.GetChildren())
		{
			_hud.RemoveChild(child);
			child.QueueFree();
		}
		if (_page == Page.Home)
		{
			NavigationButton("furniture", new(218, 937, 222, 75), () => ShowPage(Page.Arrange));
			NavigationButton("shop", new(454, 937, 198, 75), () => ShowPage(Page.Shop));
			NavigationButton("scenery", new(666, 937, 220, 75), () => ShowPage(Page.Scenery));
			return;
		}
		if (_page == Page.Scenery)
		{
			SceneryHud(message);
			return;
		}

		bool shop = _page == Page.Shop;
		string title = shop ? "shop" : "furniture";
		PanelAt(new(148, 80, 1624, 374));
		Icon(_hud, NavigationIcon(title), new(173, 87, 69, 67));
		Caption(Text(title), new(254, 90, 290, 59), 34, true);
		bool hearthShop = shop && _collection == "hearth";
		int tab = 0;
		var collections = shop ? BackyardFurniture.Collections.Append("hearth") : BackyardFurniture.Collections;
		foreach (var collection in collections)
		{
			NavigationButton(collection, new((shop ? 498 : 615) + tab++ * 235, 94, 220, 53), () =>
			{
				CancelMove();
				if (hearthShop)
					_room.SetScenery(_returnScenery ?? _savedScenery);
				_collection = collection;
				RefreshHud();
			}, collection == _collection);
		}
		Frame(_hud, new(1573, 97, 174, 46), Box("25161c", "93614a", 23, 1, 0));
		Icon(_hud, _diamond, new(1585, 98, 51, 45));
		Caption(_store.Balance?.ToString() ?? "—", new(1640, 97, 93, 49), 29);

		int column = 0;
		if (hearthShop)
		{
			foreach (var hearth in BackyardHearth.Catalog.Where(h => h.Price > 0))
				HearthTile(hearth, 172 + column++ * 265);
		}
		else
		{
			foreach (var item in BackyardFurniture.Catalog.Where(item => item.Collection == _collection))
				FurnitureTile(item, 172 + column++ * 265, shop);
		}

		message ??= _store.Balance == null ? "error" : hearthShop ? "hearthHint" : shop ? "shopHint" :
			_selected == null ? "arrangeHint" : "placeHint";
		string hintColor = message switch
		{
			"insufficient" or "error" => "ffafa0",
			"purchased" or "hearthUnlocked" or "owned" => "a5f4ca",
			"confirm" or "hearthConfirm" or "placeHint" => "ffdd94",
			_ => "ffebcf"
		};
		int? price = _previewHearth?.Price ?? _selected?.Price;
		Caption(Text(message, price), new(183, 380, 1150, 60), 24, true, color: hintColor);
		if (_previewHearth != null && _store.OwnsHearth(_previewHearth.Id))
			ActionButton("equip", new(1350, 383, 184, 54), EquipHearth, true);
		else if (shop && price.HasValue)
			ActionButton("buy", new(1350, 383, 184, 54), Buy, true).Disabled = !(_store.Balance >= price);
		if (!shop)
			ActionButton("save", new(1350, 383, 184, 54), Save, true).Disabled = _moving != null || _store.Balance == null;
		ActionButton(shop ? "close" : "cancel", new(1550, 383, 197, 54), RequestClose);
	}

	private void FurnitureTile(BackyardFurniture item, int left, bool shop)
	{
		int available = _store.Owned(item) - _room.Furniture.Count(p => p.Id == item.Id);
		var tile = CatalogTile(item.Id, left, _room.FurnitureTexture(item, icon: true), () => Select(item),
			_selected == item, !shop && available <= 0, shop ? item.Price : null, $"× {available}");
		if (!shop && !tile.Disabled)
			tile.SetDragForwarding(Callable.From<Vector2, Variant>(_ => BeginDrag(item)), default, default);
	}

	private void HearthTile(BackyardHearth hearth, int left)
	{
		bool owned = _store.OwnsHearth(hearth.Id);
		CatalogTile(hearth.Id, left, _room.HearthIcon(hearth), () => PreviewHearth(hearth),
			_previewHearth == hearth, false, owned ? null : hearth.Price, Text("owned"), owned);
	}

	private Button CatalogTile(string id, int left, Texture2D texture, Action choose, bool selected, bool disabled,
		int? price, string badge, bool owned = false)
	{
		var tile = ActionButton(id, new(left, 159, 250, 208), choose, artwork: true);
		tile.Disabled = disabled;
		tile.ToggleMode = true;
		tile.AddThemeStyleboxOverride("normal", Box("583233", "cb9259", 10));
		tile.AddThemeStyleboxOverride("hover", Box("7c3c36", "ffe29e", 10, 3));
		tile.AddThemeStyleboxOverride("pressed", Box("aa3833", "ffda77", 10, 4));
		tile.AddThemeStyleboxOverride("hover_pressed", Box("bc453a", "fff097", 10, 4));
		tile.AddThemeStyleboxOverride("disabled", Box("39292b", "896754", 10));

		_paper ??= ResourceLoader.Load<Texture2D>("res://NagatoSpire2/images/ui/backyard/backyard_washi.png");
		var paper = Icon(tile, _paper, new(6, 6, 238, 148));
		paper.StretchMode = TextureRect.StretchModeEnum.Scale;
		var art = Icon(tile, texture, new(26, 9, 198, 142));
		art.Material = _room.IconMaterial;
		if (tile.Disabled)
		{
			paper.SelfModulate = new Color("cfc2b4");
			art.SelfModulate = new Color("ded9d4ac");
		}
		else
			AnimateIcon(tile, art);
		var seal = Frame(tile, new(201, 12, 36, 36), Box("b43130", "ffe296", 18, 2, 2));
		seal.AddChild(new Line2D
		{
			Points = [new(9, 18), new(16, 25), new(27, 11)], Width = 4, DefaultColor = new Color("fff9db"),
			Antialiased = true, JointMode = Line2D.LineJointMode.Round,
			BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round
		});
		seal.Visible = false;
		tile.Toggled += active => seal.Visible = active;
		tile.ButtonPressed = selected;

		string ink = tile.Disabled ? "cfbcae" : "fff1d2";
		Caption(Text(id), new(10, 157, 145, 49), 24, parent: tile, color: ink);
		Frame(tile, new(159, 162, 81, 36), Box(owned ? "174137" : "26141bb0", "f1bb7155", 18, 1, 0));
		if (price.HasValue)
			Icon(tile, _diamond, new(168, 164, 35, 32));
		Caption(price?.ToString() ?? badge, price.HasValue ? new(201, 162, 31, 40) : new(163, 162, 73, 40),
			owned ? 20 : 24, parent: tile, color: owned ? "bffce0" : ink);
		return tile;
	}

	private static void AnimateIcon(Button button, TextureRect art)
	{
		art.PivotOffset = art.Size * 0.5f;
		Tween? tween = null;
		void Zoom(float scale)
		{
			tween?.Kill();
			tween = art.CreateTween();
			tween.TweenProperty(art, "scale", Vector2.One * scale, 0.13f)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		}
		button.MouseEntered += () => Zoom(1.06f);
		button.MouseExited += () => Zoom(1);
	}

	private static Panel Frame(Node parent, Rect2 area, StyleBoxFlat style)
	{
		var panel = new Panel { Position = area.Position, Size = area.Size, MouseFilter = MouseFilterEnum.Ignore };
		panel.AddThemeStyleboxOverride("panel", style);
		parent.AddChild(panel);
		return panel;
	}

	private void PanelAt(Rect2 area)
	{
		Frame(_hud, area, Box("311b23f7", "e1af6e", 18, 2, 9)).MouseFilter = MouseFilterEnum.Stop;
		Frame(_hud, area.Grow(-6), Box("00000000", "c688585c", 13, 1, 0));
	}

	private void SceneryHud(string? message)
	{
		PanelAt(new(141, 800, 1638, 251));
		var current = _room.Scenery;
		Caption(Text("season"), new(156, 817, 139, 74), 26);
		Caption(Text("hearth"), new(156, 906, 139, 126), 26);
		int column = 0;
		foreach (string season in BackyardScenery.Seasons)
		{
			var tile = ActionButton(season, new(306 + column++ * 244, 817, 231, 74), () =>
			{
				_room.SetScenery(current with { Season = season });
				RefreshHud();
			}, season == current.Season, artwork: true);
			Icon(tile, _room.SeasonIcon(season), new(10, 8, 101, 58));
			Caption(Text(season), new(114, 0, 109, 74), 22, parent: tile);
		}
		NavigationButton("shop", new(1282, 817, 214, 74), () => OpenHearthShop(null));
		column = 0;
		foreach (var hearth in BackyardHearth.Catalog)
		{
			bool owned = _store.OwnsHearth(hearth.Id);
			var tile = ActionButton(hearth.Id, new(306 + column++ * 172, 906, 158, 126), () =>
			{
				if (!owned)
				{
					OpenHearthShop(hearth);
					return;
				}
				_room.SetScenery(current with { Hearth = hearth.Id });
				RefreshHud();
			}, hearth.Id == current.Hearth, artwork: true);
			var art = Icon(tile, _room.HearthIcon(hearth), owned ? new(8, 7, 142, 79) : new(5, 8, 87, 77));
			art.Material = _room.IconMaterial;
			AnimateIcon(tile, art);
			if (!owned)
			{
				Frame(tile, new(86, 28, 65, 35), Box("26141b", "efba7655", 16, 1, 0));
				Icon(tile, _diamond, new(91, 31, 31, 29));
				Caption(hearth.Price.ToString(), new(121, 29, 24, 34), 21, parent: tile);
			}
			Caption(Text(hearth.Id), new(5, 85, 148, 36), 21, parent: tile);
		}
		ActionButton("save", new(1522, 817, 226, 96), Save, true).Disabled = _store.Balance == null;
		ActionButton("cancel", new(1522, 928, 226, 104), RequestClose);
		if (message != null || _store.Balance == null)
		{
			PanelAt(new(465, 732, 990, 58));
			Caption(Text(message ?? "error"), new(465, 732, 990, 58), 22);
		}
	}

	private void OpenHearthShop(BackyardHearth? hearth)
	{
		_returnScenery = _room.Scenery;
		_page = Page.Shop;
		_collection = "hearth";
		if (hearth != null)
			PreviewHearth(hearth);
		else
			RefreshHud();
	}

	private void PreviewHearth(BackyardHearth hearth)
	{
		_previewHearth = hearth;
		_room.SetScenery(_room.Scenery with { Hearth = hearth.Id });
		RefreshHud(_store.Balance == null ? "error" : _store.OwnsHearth(hearth.Id) ? "owned" :
			_store.Balance >= hearth.Price ? "hearthConfirm" : "insufficient");
	}

	private void ReturnToScenery(BackyardScenery scenery)
	{
		_returnScenery = null;
		_previewHearth = null;
		_page = Page.Scenery;
		_room.SetScenery(scenery);
		RefreshHud();
	}

	private void EquipHearth()
	{
		if (_closing || _page != Page.Shop || _previewHearth == null || !_store.OwnsHearth(_previewHearth.Id))
			return;
		if (_returnScenery != null)
			ReturnToScenery(_room.Scenery);
		else
			SaveLayout();
	}

	private void Buy()
	{
		if (_page != Page.Shop || _closing)
			return;
		if (_previewHearth != null)
		{
			RefreshHud(_store.BuyHearth(_previewHearth) ? "hearthUnlocked" : "error");
			return;
		}
		if (_selected == null)
			return;
		bool purchased = _store.Buy(_selected);
		_selected = null;
		RefreshHud(purchased ? "purchased" : "error");
	}

	private void Save()
	{
		if (_page is (Page.Arrange or Page.Scenery) && _moving == null && !_closing)
			SaveLayout();
	}

	private void SaveLayout()
	{
		if (!_store.Save(_room.Furniture, _room.Scenery))
		{
			RefreshHud("error");
			return;
		}
		_saved = [.. _room.Furniture];
		_savedScenery = _room.Scenery;
		ShowPage(Page.Home);
	}

	private void Select(BackyardFurniture item)
	{
		if (_page == Page.Shop)
		{
			_selected = item;
			RefreshHud(_store.Balance >= item.Price ? "confirm" : "insufficient");
			return;
		}
		SelectFurniture(item);
		RefreshHud();
	}

	private void SelectFurniture(BackyardFurniture item)
	{
		CancelMove();
		if (_room.Furniture.Count(p => p.Id == item.Id) < _store.Owned(item))
			_selected = item;
	}

	private Variant BeginDrag(BackyardFurniture? item)
	{
		if (_closing || _page != Page.Arrange)
			return default;
		if (item != null)
		{
			// Keep the drag source alive until Godot dispatches DragEnd.
			if (_selected != null && _hud.GetNodeOrNull<Button>(_selected.Id) is { } previous)
				previous.ButtonPressed = false;
			SelectFurniture(item);
			_hud.GetNode<Button>(item.Id).ButtonPressed = _selected == item;
		}
		if (_selected == null)
			return default;
		_dragging = true;
		return GetInstanceId();
	}

	public override Variant _GetDragData(Vector2 atPosition) => _moving == null ? default : BeginDrag(null);

	public override bool _CanDropData(Vector2 atPosition, Variant data) =>
		_dragging && data.AsUInt64() == GetInstanceId() && _dropTarget != null;

	public override void _DropData(Vector2 atPosition, Variant data)
	{
		if (_dropTarget is { } placement && _CanDropData(atPosition, data))
			Place(placement);
	}

	public override void _Notification(int what)
	{
		if (what != NotificationDragEnd || !_dragging)
			return;
		_dragging = false;
		if (_closing)
			return;
		CancelMove();
		RefreshHud();
	}

	private void Place(BackyardPlacement placement)
	{
		_room.Render([.. _room.Furniture, placement], true);
		ClearSelection();
	}

	private void CancelMove()
	{
		if (_moving != null)
			_room.Render([.. _room.Furniture, _moving], true);
		else
			_room.Preview(null);
		ClearSelection();
	}

	private void ClearSelection()
	{
		_previewHearth = null;
		_moving = null;
		_selected = null;
		_dropTarget = null;
	}

	public override void _GuiInput(InputEvent input)
	{
		if (_closing || input is not InputEventMouseButton { Pressed: true } mouse ||
			mouse.ButtonIndex is not (MouseButton.Left or MouseButton.Right))
			return;
		AcceptEvent();
		Vector2 point = GetGlobalTransform() * mouse.Position;
		bool left = mouse.ButtonIndex == MouseButton.Left;
		if (_page != Page.Arrange)
			return;
		if (_selected != null)
		{
			if (!left)
				CancelMove();
			else if (_room.Preview(_selected, _room.ToLocal(point)) is { } placement)
				Place(placement);
			else
				return;
		}
		else if (_room.Pick(point) is { } clicked)
		{
			if (left)
			{
				_moving = clicked;
				_selected = clicked.Item;
			}
			_room.Render(_room.Furniture.Where(p => p != clicked).ToList(), true);
		}
		else
			return;
		RefreshHud();
	}

	public override void _Input(InputEvent input)
	{
		if (_page == Page.Arrange && _selected != null && input is InputEventMouse mouse)
		{
			Vector2 point = _room.GetGlobalTransformWithCanvas().AffineInverse() * mouse.Position;
			_dropTarget = _room.Preview(_selected, point, _dragging);
		}
	}

	private static StyleBoxFlat Box(string fill, string border, int radius, int width = 2, int shadow = 5)
	{
		var box = new StyleBoxFlat
		{
			BgColor = new Color(fill), BorderColor = new Color(border),
			ShadowColor = new Color(0.06f, 0.02f, 0.02f, 0.38f), ShadowSize = shadow, ShadowOffset = new(0, 3)
		};
		box.SetBorderWidthAll(width);
		box.SetCornerRadiusAll(radius);
		return box;
	}

	private AtlasTexture NavigationIcon(string key) => new()
	{
		Atlas = _navigation, FilterClip = true,
		Region = key switch
		{
			"furniture" => new(74, 65, 380, 423),
			"shop" => new(546, 46, 430, 455),
			"scenery" => new(1027, 91, 479, 378),
			"living" => new(42, 549, 455, 449),
			"study" => new(519, 576, 459, 414),
			"garden" => new(1025, 560, 470, 418),
			_ => throw new ArgumentOutOfRangeException(nameof(key))
		}
	};

	private void NavigationButton(string key, Rect2 area, Action action, bool active = false)
	{
		var button = ActionButton(key, area, action, active, artwork: true);
		float size = area.Size.Y - 10;
		string title = Text(key);
		int fontSize = area.Size.Y > 70 ? 29 : 25;
		float textWidth = Mathf.Min(area.Size.X - size - 28, _font.GetStringSize(title, fontSize: fontSize).X + 8);
		float inset = Mathf.Round((area.Size.X - size - 10 - textWidth) / 2);
		var icon = key == "hearth" ? _room.HearthIcon(BackyardHearth.Get("bonfire")) : NavigationIcon(key);
		var art = Icon(button, icon, new(inset, 5, size, size));
		AnimateIcon(button, art);
		Caption(title, new(inset + size + 10, 2, textWidth, area.Size.Y), fontSize, parent: button);
	}

	private Button ActionButton(string key, Rect2 area, Action action, bool active = false, bool artwork = false)
	{
		var button = new Button
		{
			Name = key, Text = artwork ? "" : Text(key), Position = area.Position, Size = area.Size, FocusMode = FocusModeEnum.None
		};
		if (!artwork)
		{
			button.AddThemeFontOverride("font", _font);
			button.AddThemeFontSizeOverride("font_size", 24);
			button.AddThemeColorOverride("font_color", new Color("fff1ce"));
			button.AddThemeColorOverride("font_disabled_color", new Color("c4ac9e"));
		}
		button.AddThemeStyleboxOverride("normal", active ? Box("af3b33", "ffdc8c", 12, 3) : Box("542934fa", "ce925d", 12));
		button.AddThemeStyleboxOverride("hover", active ? Box("c44738", "fff1ac", 12, 3) : Box("823641", "ffdf8c", 12));
		button.AddThemeStyleboxOverride("pressed", Box("8f302d", "fff4cb", 12));
		button.AddThemeStyleboxOverride("disabled", Box("432d31", "91775e", 12));
		button.Pressed += action;
		_hud.AddChild(button);
		return button;
	}

	private void Caption(string text, Rect2 area, int size, bool left = false, Node? parent = null, string color = "fff0cf")
	{
		var label = new Label
		{
			Text = text, Position = area.Position, Size = area.Size, MouseFilter = MouseFilterEnum.Ignore,
			HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		label.AddThemeFontOverride("font", _font);
		while (size > 15 && _font.GetStringSize(text, fontSize: size).X > area.Size.X - 4)
			size--;
		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", new Color(color));
		(parent ?? _hud).AddChild(label);
	}

	private static TextureRect Icon(Node parent, Texture2D texture, Rect2 area)
	{
		var icon = new TextureRect
		{
			TextureFilter = TextureFilterEnum.LinearWithMipmaps,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Texture = texture, Position = area.Position, Size = area.Size, MouseFilter = MouseFilterEnum.Ignore
		};
		parent.AddChild(icon);
		return icon;
	}

	public void RequestClose()
	{
		if (_closing)
			return;
		if (_returnScenery != null)
		{
			ReturnToScenery(_returnScenery);
			return;
		}
		if (_page != Page.Home)
		{
			ShowPage(Page.Home);
			return;
		}
		_closing = true;
		_backButton.Disable();
		_fade?.Kill();
		_fade = CreateTween();
		_fade.TweenProperty(this, "modulate:a", 0f, 0.16f);
		_fade.TweenCallback(Callable.From(() => CloseRequested?.Invoke()));
	}

	public void Deactivate()
	{
		_closing = true;
		_fade?.Kill();
		if (GodotObject.IsInstanceValid(_backButton))
			_backButton.Disable();
		NHotkeyManager.Instance?.RemoveBlockingScreen(this);
	}

	public override void _ExitTree()
	{
		_fade?.Kill();
		NHotkeyManager.Instance?.RemoveBlockingScreen(this);
		CloseRequested = null;
		Resized -= RefreshLayout;
	}
}
