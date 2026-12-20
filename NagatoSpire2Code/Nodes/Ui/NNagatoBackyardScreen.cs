using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using NagatoSpire2.NagatoSpire2Code.Characters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

[GlobalClass]
public partial class NNagatoBackyardScreen : Control
{
	private enum Page { Home, Arrange, Shop }

	private NNagatoBackyardRoom _room = null!;
	private NagatoBackyardStore _store = null!;
	private NBackButton _backButton = null!;
	private Node2D _hud = null!;
	private Font _font = null!;
	private Texture2D _atlas = null!;
	private Texture2D _diamond = null!;
	private Page _page;
	private BackyardFurniture? _selected;
	private BackyardPlacement? _moving;
	private BackyardPlacement? _dropTarget;
	private bool _dragging;
	private List<BackyardPlacement> _saved = [];
	private Tween? _fade;
	private bool _closing;
	public Action? CloseRequested { get; set; }
	public bool IsMultiplayer { get; set; }
	public NagatoSkin Skin { get; set; }

	private static string Text(string key) => new LocString("main_menu_ui", "NAGATO_BACKYARD." + key).GetFormattedText();

	public override void _Ready()
	{
		_store = new NagatoBackyardStore();
		_saved = _store.Load();
		_room = new NNagatoBackyardRoom { Name = "Room", Actor = new NNagatoBackyardActor { Skin = Skin, Name = "Nagato" } };
		GetNode("Stage").AddChild(_room);
		_hud = GetNode<Node2D>("Hud");
		_font = GetNode<Label>("Status").GetThemeFont("font");
		_atlas = ResourceLoader.Load<Texture2D>(NNagatoBackyardRoom.AtlasPath);
		_diamond = ResourceLoader.Load<Texture2D>("res://NagatoSpire2/images/diamond.png");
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
		ClearSelection();
		_backButton.Visible = page == Page.Home;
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
			ActionButton("furniture", new(218, 937, 185, 75), () => ShowPage(Page.Arrange));
			ActionButton("shop", new(419, 937, 172, 75), () => ShowPage(Page.Shop));
			return;
		}

		bool shop = _page == Page.Shop;
		var panel = new Panel { Position = new(141, 85), Size = new(1638, 312) };
		panel.AddThemeStyleboxOverride("panel", Box("28151af5", "d6a760", 18));
		_hud.AddChild(panel);
		Caption(Text(shop ? "shop" : "furniture"), new(173, 99, 290, 56), 33, true);
		Icon(_hud, _diamond, new(1470, 105, 50, 45));
		Caption(_store.Balance?.ToString() ?? "—", new(1529, 98, 200, 56), 29, true);
		for (int i = 0; i < BackyardFurniture.Catalog.Length; i++)
		{
			var item = BackyardFurniture.Catalog[i];
			int left = 172 + i * 265;
			int available = _store.Owned(item) - _room.Furniture.Count(p => p.Id == item.Id);
			var tile = ActionButton(item.Id, new(left, 165, 249, 145), () => Select(item), _selected == item);
			tile.Text = "";
			tile.Disabled = !shop && available <= 0;
			if (tile.Disabled)
				tile.Modulate = new Color(1, 1, 1, 0.46f);
			else if (!shop)
				tile.SetDragForwarding(Callable.From<Vector2, Variant>(_ => BeginDrag(item)), default, default);
			Icon(tile, item.Texture(_atlas), new(10, 10, 109, 125));
			Caption(Text(item.Id), new(left + 115, 181, 129, 59), 22);
			if (shop)
				Icon(_hud, _diamond, new(left + 140, 247, 37, 36));
			Caption(shop ? NagatoBackyardStore.Price.ToString() : $"× {available}",
				new(left + (shop ? 176 : 120), 240, shop ? 48 : 119, 49), 25);
		}
		message ??= _store.Balance == null ? "error" : shop ? "shopHint" : _selected == null ? "arrangeHint" : "placeHint";
		Caption(Text(message), new(182, 321, 1150, 62), 23, true);
		if (shop && _selected != null)
			ActionButton("buy", new(1350, 325, 184, 54), Buy, true).Disabled = _store.Balance is not >= NagatoBackyardStore.Price;
		if (!shop)
			ActionButton("save", new(1350, 325, 184, 54), Save, true).Disabled = _moving != null || _store.Balance == null;
		ActionButton(shop ? "close" : "cancel", new(1550, 325, 197, 54), () => ShowPage(Page.Home));
	}

	private void Buy()
	{
		if (_selected == null || _page != Page.Shop || _closing)
			return;
		bool purchased = _store.Buy(_selected);
		_selected = null;
		RefreshHud(purchased ? "purchased" : "error");
	}

	private void Save()
	{
		if (_page != Page.Arrange || _moving != null || _closing)
			return;
		if (!_store.Save(_room.Furniture))
		{
			RefreshHud("error");
			return;
		}
		_saved = [.. _room.Furniture];
		ShowPage(Page.Home);
	}

	private void Select(BackyardFurniture item)
	{
		if (_page == Page.Shop)
		{
			_selected = item;
			RefreshHud(_store.Balance >= NagatoBackyardStore.Price ? "confirm" : "insufficient");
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
			SelectFurniture(item);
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
		if (_page == Page.Home && left)
			_room.Actor!.Interact(point);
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

	private static StyleBoxFlat Box(string fill, string border, int radius)
	{
		var box = new StyleBoxFlat
		{
			BgColor = new Color(fill), BorderColor = new Color(border),
			ShadowColor = new Color(0.06f, 0.02f, 0.02f, 0.38f), ShadowSize = 5, ShadowOffset = new(0, 3)
		};
		box.SetBorderWidthAll(2);
		box.SetCornerRadiusAll(radius);
		return box;
	}

	private Button ActionButton(string key, Rect2 area, Action action, bool active = false)
	{
		var button = new Button
		{
			Name = key, Text = Text(key), Position = area.Position, Size = area.Size, FocusMode = FocusModeEnum.None
		};
		button.AddThemeFontOverride("font", _font);
		button.AddThemeFontSizeOverride("font_size", area.Size.Y > 70 ? 29 : 23);
		button.AddThemeColorOverride("font_color", new Color("ffecc6"));
		button.AddThemeStyleboxOverride("normal", active ? Box("9b3439", "ffdc8c", 12) : Box("50222af7", "d0a060", 12));
		button.AddThemeStyleboxOverride("hover", Box("88333e", "ffdf8c", 12));
		button.AddThemeStyleboxOverride("pressed", Box("a54643", "fff4cb", 12));
		button.AddThemeStyleboxOverride("disabled", Box("432d31", "91775e", 12));
		button.Pressed += action;
		_hud.AddChild(button);
		return button;
	}

	private void Caption(string text, Rect2 area, int size, bool left = false)
	{
		var label = new Label
		{
			Text = text, Position = area.Position, Size = area.Size, MouseFilter = MouseFilterEnum.Ignore,
			HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		label.AddThemeFontOverride("font", _font);
		label.AddThemeFontSizeOverride("font_size", size);
		label.AddThemeColorOverride("font_color", new Color("ffebc3"));
		_hud.AddChild(label);
	}

	private static void Icon(Node parent, Texture2D texture, Rect2 area)
	{
		parent.AddChild(new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Texture = texture, Position = area.Position, Size = area.Size, MouseFilter = MouseFilterEnum.Ignore
		});
	}

	public void RequestClose()
	{
		if (_closing)
			return;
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
