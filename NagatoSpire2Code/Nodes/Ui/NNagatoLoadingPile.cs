using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using NagatoSpire2.NagatoSpire2Code.Combat;
using STS2RitsuLib.CardPiles;
using STS2RitsuLib.CardPiles.Nodes;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoLoadingPile : Control
{
	private const string NodeName = "NagatoLoadingPile";
	private NCreature _creature = null!;
	private Player _player = null!;
	private NModCardPileButton _button = null!;
	private NLoadingShellArt _art = null!;
	private PlayerCombatState? _combatState;
	private CardPile? _pile;
	private bool _needsRefresh;
	private bool _packing;
	private bool _compact;
	private bool _tutorialPending;

	public static void Attach(NCreature creature)
	{
		if (creature.Entity.Player is not { } player || creature.HasNode(NodeName))
			return;
		creature.AddChildSafely(new NNagatoLoadingPile
		{
			Name = NodeName, MouseFilter = MouseFilterEnum.Ignore, _creature = creature, _player = player
		});
	}

	internal static void PositionBeside(NCreature creature, bool right)
	{
		if (creature.GetNodeOrNull<NNagatoLoadingPile>(NodeName) is not { } display)
			return;
		display._compact = true;
		display.Scale = Vector2.One * .54f;
		display.Position = new Vector2(right ? 68 : -145, -169);
		display.ZIndex = 1;
		if (display._button != null)
			display._button.Position = Vector2.Zero;
	}

	private NModCardPileButton CreateButton()
	{
		var button = NModCardPileButton.Create(NagatoLoadingPile.Definition);
		button.Size = new(144, 320);
		button.PivotOffset = button.Size * .5f;
		AddChild(button);
		_art = new NLoadingShellArt { Name = "ShellArtwork" };
		button.AddChild(_art);
		button.MouseEntered += () => _art.Modulate = new Color(1.15f, 1.12f, 1.04f);
		button.MouseExited += () => _art.Modulate = Colors.White;
		return button;
	}

	public override void _ExitTree()
	{
		NNagatoLoadingTutorial.CloseFor(this);
		if (_pile != null)
			_pile.ContentsChanged -= InvalidateValues;
		_pile = null;
		_combatState = null;
	}

	private void InvalidateValues() => _needsRefresh = true;

	private void Bind(PlayerCombatState state)
	{
		if (_combatState == state)
			return;
		if (_pile != null)
			_pile.ContentsChanged -= InvalidateValues;
		_button ??= CreateButton();
		_combatState = state;
		_tutorialPending = NNagatoLoadingTutorial.ShouldOffer(_player);
		_packing = false;
		_button.Initialize(_player);
		foreach (var child in _button.GetChildren())
			if (child is CanvasItem item && item != _art)
				item.Hide();
		_pile = NagatoLoadingPile.PileType.GetPile(_player);
		_pile.ContentsChanged += InvalidateValues;
		InvalidateValues();
	}

	public override void _Process(double delta)
	{
		if (_player.PlayerCombatState is not { } state || !NagatoLoadingPile.HasLoadingPile(_player))
			return;
		Bind(state);
		if (!_button.Visible)
			return;
		Layout();
		if (state.Phase == PlayerTurnPhase.Play)
			_packing = false;
		_art.SetOpen(!_packing && state.Phase == PlayerTurnPhase.Play);
		if (_tutorialPending && state.Phase == PlayerTurnPhase.Play && NNagatoLoadingTutorial.TryOpen(this, _player, state))
			_tutorialPending = false;
		if (_needsRefresh)
		{
			_needsRefresh = false;
			var status = NagatoLoadingPile.GetStatus(_pile!);
			_art.SetValues(status.Count, status.NextCost);
		}
	}

	public static void Open(ModCardPileOpenContext context)
	{
		if (NRun.Instance?.GlobalUi is { } ui && ui.Overlays.ScreenCount == 0 && !ui.MapScreen.IsOpen &&
			!ui.TargetManager.IsInSelection && !ui.CapstoneContainer.InUse &&
			NPlayerHand.Instance is not { InCardPlay: true } and not { IsInCardSelection: true })
			context.ShowDefaultPileScreen();
	}

	private static NNagatoLoadingPile? Find(Player player) =>
		NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.GetNodeOrNull<NNagatoLoadingPile>(NodeName);

	public static Vector2? GetFlightTarget(ModCardPileFlightTargetContext context)
	{
		if (context.CardModel?.Owner is not { PlayerCombatState: { } state } player ||
			Find(player) is not { } display || !display.IsInsideTree())
			return null;
		display.Bind(state);
		display.Layout();
		return display._button.GetGlobalTransformWithCanvas() * new Vector2(72, 194) -
			(context.CardNode?.Size ?? Vector2.Zero) * .5f;
	}

	internal static async Task PackAnimation(Player player)
	{
		if (player.PlayerCombatState is not { } state || Find(player) is not { } display || !display.IsInsideTree())
			return;
		display.Bind(state);
		display._packing = true;
		display._art.SetOpen(false);
		await Cmd.Wait(.29f);
		if (!GodotObject.IsInstanceValid(display) || !display.IsInsideTree() ||
			player.PlayerCombatState != display._combatState || player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		var room = NCombatRoom.Instance;
		if (room?.Ui?.DrawPile is not { } drawPile)
			return;
		if (!LocalContext.IsMe(player))
			return;
		var layer = room.Ui;
		var inverse = layer.GetGlobalTransformWithCanvas().AffineInverse();
		Vector2 start = inverse * (display._button.GetGlobalTransformWithCanvas() * new Vector2(72, 190));
		Vector2 end = inverse * (drawPile.GetGlobalTransformWithCanvas() * (drawPile.Size * .5f));
		var flight = new NLoadingShellFlight { Start = start, End = end };
		layer.AddChild(flight);
		await Cmd.Wait(.65f);
		if (GodotObject.IsInstanceValid(flight)) flight.QueueFree();
	}

	private void Layout()
	{
		if (_compact)
			return;
		var bottom = _creature.GetBottomOfHitbox();
		var left = _creature.Hitbox.GlobalPosition.X;
		Vector2 target = new(left - 138, bottom.Y - 328);
		target.X = Mathf.Max(GetViewportRect().Position.X + 16, target.X);
		_button.Position = GetGlobalTransformWithCanvas().AffineInverse() * target;
	}
}
