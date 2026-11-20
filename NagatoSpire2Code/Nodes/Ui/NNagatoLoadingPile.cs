using Godot;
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
	private PlayerCombatState? _combatState;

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
		_button.Scale = Vector2.One * 0.75f;
		_button.Hide();
		AddChild(_button);
		_Process(0);
	}

	public override void _Process(double delta)
	{
		if (_player.PlayerCombatState != _combatState)
		{
			_combatState = _player.PlayerCombatState;
			if (_combatState != null)
				_button.Initialize(_player);
		}
		if (_button.Visible)
			Layout();
	}

	public static void Open(ModCardPileOpenContext context)
	{
		if (NRun.Instance?.GlobalUi is { } ui && ui.Overlays.ScreenCount == 0 && !ui.MapScreen.IsOpen &&
			!ui.TargetManager.IsInSelection && !ui.CapstoneContainer.InUse &&
			NPlayerHand.Instance is not { InCardPlay: true } and not { IsInCardSelection: true })
			context.ShowDefaultPileScreen();
	}

	public static Vector2? GetFlightTarget(ModCardPileFlightTargetContext context)
	{
		if (context.CardModel?.Owner is not { } player ||
			NCombatRoom.Instance?.GetCreatureNode(player.Creature)?.GetNodeOrNull<NNagatoLoadingPile>(NodeName) is not { } display ||
			!GodotObject.IsInstanceValid(display._button))
			return null;
		display.Layout();
		return display._button.GetGlobalTransformWithCanvas() * (display._button.Size * 0.5f) -
			(context.CardNode?.Size ?? Vector2.Zero) * 0.5f;
	}

	private void Layout()
	{
		var top = _creature.GetTopOfHitbox();
		top.Y -= 47f;
		if (_combatState?.OrbQueue.Capacity > 0 && _creature.OrbManager is { } manager)
			top.Y = Mathf.Min(top.Y, manager.GlobalPosition.Y -
				(manager.IsLocal ? 335f : 255f) * manager.GetGlobalTransform().Scale.Y);
		top.Y = Mathf.Max(top.Y, GetViewportRect().Position.Y + 115f);
		_button.Position = GetGlobalTransform().AffineInverse() * top - _button.Size * 0.5f;
	}
}
