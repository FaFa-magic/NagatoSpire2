using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using NagatoSpire2.NagatoSpire2Code.Combat;
using STS2RitsuLib.CardPiles;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoLoadingPile : Control
{
	private sealed class Entry(CardModel model, Control hitbox, NCard node)
	{
		public CardModel Model { get; } = model;
		public Control Hitbox { get; } = hitbox;
		public NCard Node { get; } = node;
	}

	private static readonly AccessTools.FieldRef<NOrbManager, NCreature> CreatureNode =
		AccessTools.FieldRefAccess<NOrbManager, NCreature>("_creatureNode");
	private static readonly AccessTools.FieldRef<NOrbManager, List<NOrb>> OrbNodes =
		AccessTools.FieldRefAccess<NOrbManager, List<NOrb>>("_orbs");
	private static readonly AccessTools.FieldRef<NOrbManager, Tween?> LayoutTween =
		AccessTools.FieldRefAccess<NOrbManager, Tween?>("_curTween");
	private readonly List<Entry> _entries = [];
	private NOrbManager _manager = null!;
	private Player _player = null!;
	private Panel _panel = null!;
	private Label _heading = null!;
	private Label _hint = null!;
	private NCard? _preview;
	private Entry? _hovered;
	private bool _refresh = true;
	private NOrb[] _layoutNodes = [];
	private Vector2 _orbCenter;
	private Vector2 _center;
	private float _spacing;
	private float _width;
	private static bool PreviewBlocked => NRun.Instance?.GlobalUi is { } ui &&
		(ui.TargetManager.IsInSelection || ui.Overlays.ScreenCount > 0 || ui.CapstoneContainer.InUse || ui.MapScreen.IsOpen);

	public static void Attach(NOrbManager manager)
	{
		if (manager.GetNodeOrNull<NNagatoLoadingPile>("NagatoLoadingPile") != null ||
			CreatureNode(manager).Entity.Player is not { } player)
			return;
		manager.AddChild(new NNagatoLoadingPile
		{
			Name = "NagatoLoadingPile", MouseFilter = MouseFilterEnum.Ignore, _manager = manager, _player = player
		});
	}

	public static bool TryLayout(NOrbManager manager)
	{
		if (CreatureNode(manager).Entity.Player is not { } player || !NagatoLoadingPile.IsEnabled(player))
			return false;
		Attach(manager);
		manager.GetNode<NNagatoLoadingPile>("NagatoLoadingPile").Layout();
		return true;
	}

	public static Vector2? GetFlightTarget(ModCardPileFlightTargetContext context)
	{
		if (context.CardModel?.Owner is not { } player ||
			NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.OrbManager?
				.GetNodeOrNull<NNagatoLoadingPile>("NagatoLoadingPile") is not { } display ||
			!GodotObject.IsInstanceValid(display._panel))
			return null;
		display.Layout();
		return display._panel.GetGlobalTransformWithCanvas() * (display._panel.Size * 0.5f) -
			(context.CardNode?.Size ?? Vector2.Zero) * 0.5f;
	}

	public override void _Ready()
	{
		_panel = new Panel { MouseFilter = MouseFilterEnum.Stop };
		_panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
		{
			BgColor = new Color(0.08f, 0.055f, 0.065f, 0.85f), BorderColor = new Color("c5a575"),
			BorderWidthLeft = 2, BorderWidthRight = 2, BorderWidthTop = 2, BorderWidthBottom = 2,
			CornerRadiusTopLeft = 12, CornerRadiusTopRight = 12, CornerRadiusBottomLeft = 12, CornerRadiusBottomRight = 12
		});
		_panel.GuiInput += input =>
		{
			if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } && !PreviewBlocked &&
				NagatoLoadingPile.GetCards(_player).Count > 0 && NPlayerHand.Instance?.InCardPlay != true)
			{
				ClearPreview();
				NCardPileScreen.ShowScreen(NagatoLoadingPile.PileType.GetPile(_player), []);
				_panel.AcceptEvent();
			}
		};
		AddChild(_panel);
		_heading = new Label { MouseFilter = MouseFilterEnum.Ignore };
		_hint = new Label { MouseFilter = MouseFilterEnum.Ignore };
		_heading.AddThemeFontSizeOverride("font_size", _manager.IsLocal ? 22 : 18);
		_hint.AddThemeFontSizeOverride("font_size", _manager.IsLocal ? 16 : 14);
		_panel.AddChild(_heading);
		_panel.AddChild(_hint);
	}

	public override void _EnterTree() => CombatManager.Instance.StateTracker.CombatStateChanged += Changed;
	private void Changed(CombatState _) => _refresh = true;

	public override void _Process(double delta)
	{
		Visible = NagatoLoadingPile.IsEnabled(_player) && !_player.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding;
		if (!Visible)
		{
			ClearPreview();
			return;
		}
		Layout();
		_panel.MouseFilter = PreviewBlocked ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
		RefreshCards();
		if (_hovered != null && PreviewBlocked)
			ClearPreview();
	}

	private void Layout()
	{
		var viewport = GetViewportRect();
		Vector2 globalScale = _manager.GetGlobalTransform().Scale;
		_width = _manager.IsLocal ? 430f : 330f;
		Vector2 top = CreatureNode(_manager).GetTopOfHitbox();
		foreach (var player in _player.RunState.Players.Where(player => player != _player && NagatoLoadingPile.IsEnabled(player)))
		{
			if (NCombatRoom.Instance?.GetCreatureNode(player.Creature) is not { } other)
				continue;
			Vector2 otherTop = other.GetTopOfHitbox();
			if (Mathf.Abs(top.Y - otherTop.Y) < 140f && Mathf.Abs(top.X - otherTop.X) > 1f)
				_width = Mathf.Min(_width, Mathf.Abs(top.X - otherTop.X) * 0.85f / globalScale.X);
		}
		_width = Mathf.Max(190f, _width);
		top.X = Mathf.Clamp(top.X, viewport.Position.X + _width * globalScale.X * 0.5f + 12f,
			viewport.End.X - _width * globalScale.X * 0.5f - 12f);
		top.Y = Mathf.Max(top.Y - 170f * globalScale.Y, viewport.Position.Y + 185f);
		_center = _manager.GetGlobalTransform().AffineInverse() * top;
		if (GodotObject.IsInstanceValid(_panel))
		{
			_panel.Position = _center - new Vector2(_width * 0.5f, 0f);
			_panel.Size = new Vector2(_width, _manager.IsLocal ? 168f : 140f);
		}
		var nodes = OrbNodes(_manager);
		Vector2 orbCenter = _center + new Vector2(0f, -45f);
		float spacing = Mathf.Min(65f, _width / Math.Max(1, nodes.Count));
		if (_layoutNodes.SequenceEqual(nodes) && _orbCenter.IsEqualApprox(orbCenter) && Mathf.IsEqualApprox(_spacing, spacing))
			return;
		_layoutNodes = nodes.ToArray();
		_orbCenter = orbCenter;
		_spacing = spacing;
		_manager.GetNode<Control>("%Orbs").Position = Vector2.Zero;
		LayoutTween(_manager)?.Kill();
		LayoutTween(_manager) = null;
		if (nodes.Count == 0)
			return;
		var tween = _manager.CreateTween().SetParallel();
		LayoutTween(_manager) = tween;
		for (int i = 0; i < nodes.Count; i++)
		{
			nodes[i].Scale = Vector2.One * Mathf.Min(_manager.IsLocal ? 0.65f : 0.5f, spacing / 80f);
			tween.TweenProperty(nodes[i], "position", orbCenter + Vector2.Left * ((i - (nodes.Count - 1) * 0.5f) * spacing), 0.25)
				.SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		}
	}

	private void RefreshCards()
	{
		var cards = NagatoLoadingPile.GetCards(_player);
		foreach (var entry in _entries.Where(entry => !cards.Contains(entry.Model)).ToArray())
		{
			if (_hovered == entry)
				ClearPreview();
			entry.Hitbox.QueueFreeSafely();
			_entries.Remove(entry);
		}
		foreach (var model in cards.Where(card => _entries.All(entry => entry.Model != card)))
		{
			var hitbox = new Control { MouseFilter = MouseFilterEnum.Pass };
			var node = CreateCard(model);
			var entry = new Entry(model, hitbox, node);
			hitbox.MouseEntered += () => ShowPreview(entry);
			hitbox.MouseExited += () => { if (_hovered == entry) ClearPreview(); };
			_panel.AddChild(hitbox);
			hitbox.AddChild(node);
			_entries.Add(entry);
			_refresh = true;
		}
		var title = new LocString("static_hover_tips", "NAGATO_SPIRE2_LOADING_PILE.heading");
		title.Add("Count", cards.Count);
		title.Add("Capacity", NagatoLoadingPile.Capacity);
		title.Add("NextCost", NagatoLoadingPile.GetNextCost(_player));
		_heading.Text = title.GetFormattedText();
		_heading.Position = new Vector2(12f, 4f);
		_hint.Text = new LocString("static_hover_tips", _manager.IsLocal
			? "NAGATO_SPIRE2_LOADING_PILE.instruction" : "NAGATO_SPIRE2_LOADING_PILE.remoteInstruction").GetFormattedText();
		_hint.Position = new Vector2(12f, _panel.Size.Y - 27f);
		_heading.Size = new Vector2(_width - 24f, 30f);
		_heading.ClipText = true;
		_hint.Size = new Vector2(_width - 24f, 24f);
		_hint.ClipText = true;
		var focused = _manager.IsLocal ? NPlayerHand.Instance?.FocusedHolder?.CardModel : null;
		_heading.Modulate = focused == null ? Colors.White : NagatoLoadingPile.CanLoadManually(focused)
			? new Color("a5e8c0") : new Color("e5aaa5");
		float scale = _manager.IsLocal ? 0.22f : 0.17f;
		Vector2 size = NCard.defaultSize * scale;
		float spacing = Math.Min(size.X + 8f, (_width - 24f - size.X) / Math.Max(1, cards.Count - 1));
		for (int i = 0; i < cards.Count; i++)
		{
			var entry = _entries.First(entry => entry.Model == cards[i]);
			entry.Hitbox.Size = size;
			entry.Hitbox.Position = new Vector2(12f + spacing * i, 37f);
			entry.Hitbox.ZIndex = i;
			entry.Hitbox.MouseFilter = PreviewBlocked ? MouseFilterEnum.Ignore : MouseFilterEnum.Pass;
			entry.Node.Scale = Vector2.One * scale;
			entry.Node.Position = size * 0.5f;
			if (_refresh)
				entry.Node.UpdateVisuals(NagatoLoadingPile.PileType, CardPreviewMode.Normal);
		}
		if (_refresh && _preview != null)
			_preview.UpdateVisuals(NagatoLoadingPile.PileType, CardPreviewMode.Normal);
		_refresh = false;
	}

	private static NCard CreateCard(CardModel model)
	{
		var node = PreloadManager.Cache.GetScene("res://scenes/cards/card.tscn").Instantiate<NCard>();
		node.Model = model;
		node.MouseFilter = MouseFilterEnum.Ignore;
		foreach (var control in node.FindChildren("*", "Control", true, false).OfType<Control>())
			control.MouseFilter = MouseFilterEnum.Ignore;
		return node;
	}

	private void ShowPreview(Entry entry)
	{
		ClearPreview();
		if (PreviewBlocked)
			return;
		_hovered = entry;
		_preview = CreateCard(entry.Model);
		_preview.TopLevel = true;
		_preview.ZIndex = 100;
		_preview.Scale = Vector2.One * 0.65f;
		AddChild(_preview);
		Vector2 size = NCard.defaultSize * _preview.Scale;
		var viewport = GetViewportRect();
		Vector2 position = entry.Hitbox.GlobalPosition + new Vector2(entry.Hitbox.Size.X * 0.5f, -size.Y * 0.5f - 20f);
		_preview.GlobalPosition = new Vector2(
			Mathf.Clamp(position.X, viewport.Position.X + size.X * 0.5f + 12f, viewport.End.X - size.X * 0.5f - 12f),
			Mathf.Clamp(position.Y, viewport.Position.Y + size.Y * 0.5f + 100f, viewport.End.Y - size.Y * 0.5f - 12f));
		_preview.UpdateVisuals(NagatoLoadingPile.PileType, CardPreviewMode.Normal);
		NHoverTipSet.CreateAndShow(_preview, entry.Model.HoverTips);
	}

	private void ClearPreview()
	{
		if (GodotObject.IsInstanceValid(_preview))
		{
			NHoverTipSet.Remove(_preview!);
			_preview!.QueueFreeSafelyNoPool();
		}
		_preview = null;
		_hovered = null;
	}

	public override void _ExitTree()
	{
		CombatManager.Instance.StateTracker.CombatStateChanged -= Changed;
		ClearPreview();
	}
}
