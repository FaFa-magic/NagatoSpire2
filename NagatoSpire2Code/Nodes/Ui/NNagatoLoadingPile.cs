using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Capabilities;
using NagatoSpire2.NagatoSpire2Code.Characters;
using STS2RitsuLib.Models.Capabilities;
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
	private int _count = -1;
	private string _cost = "";
	private bool _packing;
	private float _refreshRemaining;

	public static void Attach(NCreature creature)
	{
		if (creature.Entity.Player is not { } player || creature.HasNode(NodeName))
			return;
		creature.AddChildSafely(new NNagatoLoadingPile
		{
			Name = NodeName, MouseFilter = MouseFilterEnum.Ignore, _creature = creature, _player = player
		});
	}

	public override void _Ready()
	{
		_button = NModCardPileButton.Create(NagatoLoadingPile.Definition);
		_button.Size = new(144, 320);
		_button.PivotOffset = _button.Size * .5f;
		AddChild(_button);
		_art = new NLoadingShellArt { Name = "ShellArtwork" };
		_button.AddChild(_art);
		_button.MouseEntered += () => _art.Modulate = new Color(1.15f, 1.12f, 1.04f);
		_button.MouseExited += () => _art.Modulate = Colors.White;
		_Process(0);
	}

	public override void _Process(double delta)
	{
		if (_player.PlayerCombatState != _combatState)
		{
			_combatState = _player.PlayerCombatState;
			_packing = false;
			if (_combatState != null)
				_button.Initialize(_player);
		}
		// The registered button retains native pile inspection, controller and hover behavior.
		// Replace only its built-in deck icon and count with our layered shell.
		foreach (var child in _button.GetChildren().OfType<CanvasItem>())
			if (child != _art) child.Hide();
		if (_combatState == null || _player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
		{
			_button.Hide();
			return;
		}
		Layout();
		if (_combatState.Phase == PlayerTurnPhase.Play) _packing = false;
		_art.SetOpen(!_packing && _combatState.Phase == PlayerTurnPhase.Play);
		_refreshRemaining -= (float)delta;
		if (_refreshRemaining > 0) return;
		_refreshRemaining = .1f;
		var cards = NagatoLoadingPile.GetCards(_player);
		var top = cards.LastOrDefault();
		string cost = top == null ? "—" : (top.Capability<LoadingCardCapability>()?.EnergyValue ??
			Math.Max(0, NagatoLoadingPile.GetCurrentCost(top))).ToString();
		if (_count != cards.Count || _cost != cost)
		{
			_count = cards.Count;
			_cost = cost;
			_art.SetValues(_count, cost);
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
		if (context.CardModel?.Owner is not { } player || Find(player) is not { } display ||
			!GodotObject.IsInstanceValid(display._button))
			return null;
		display.Layout();
		return display._button.GetGlobalTransformWithCanvas() * new Vector2(72, 194) -
			(context.CardNode?.Size ?? Vector2.Zero) * .5f;
	}

	internal static async Task PackAnimation(Player player)
	{
		if (Find(player) is not { } display || !display.IsInsideTree())
			return;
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
		var bottom = _creature.GetBottomOfHitbox();
		var left = _creature.Hitbox.GlobalPosition.X;
		Vector2 target = new(left - 138, bottom.Y - 328);
		target.X = Mathf.Max(GetViewportRect().Position.X + 16, target.X);
		_button.Position = GetGlobalTransformWithCanvas().AffineInverse() * target;
		_button.Scale = Vector2.One;
	}
}
