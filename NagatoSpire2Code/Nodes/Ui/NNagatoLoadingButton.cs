using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using NagatoSpire2.NagatoSpire2Code.Combat;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoLoadingButton : Control
{
	private const string SpritePath = "res://NagatoSpire2/images/ui/loading/nagato_loading_mascot.png";
	private const string NodeName = "NagatoLoadingButton";
	private NHandCardHolder _holder = null!;
	private TextureRect _mascot = null!;
	private CardModel? _pressedCard;
	private int _pressedTurn;
	private bool _hovered;
	private float _phase;
	private float _refreshIn;

	internal static void Attach(NHandCardHolder holder)
	{
		if (holder.Hitbox.HasNode(NodeName))
			return;
		holder.Hitbox.AddChild(new NNagatoLoadingButton
		{
			Name = NodeName, _holder = holder, Visible = false,
			AnchorLeft = .5f, AnchorRight = .5f,
			OffsetLeft = -47, OffsetRight = 47, OffsetTop = -130, OffsetBottom = 0,
			MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand,
			FocusMode = FocusModeEnum.None
		});
	}

	public override void _Ready()
	{
		var spriteSize = new Vector2(Size.X, Size.Y - 10);
		_mascot = new TextureRect
		{
			MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Size = spriteSize, PivotOffset = new(spriteSize.X * .5f, spriteSize.Y),
			TextureFilter = TextureFilterEnum.Linear, ZIndex = 1
		};
		AddChild(_mascot);
		MouseEntered += () => _hovered = true;
		MouseExited += () => _hovered = false;
		VisibilityChanged += () =>
		{
			if (!IsVisibleInTree())
			{
				_hovered = false;
				_pressedCard = null;
			}
		};
	}

	private bool CanInteract(CardModel card) =>
		NPlayerHand.Instance is { CurrentMode: NPlayerHand.Mode.Play, InCardPlay: false, IsInCardSelection: false } hand &&
		_holder.GetParent() == hand.CardHolderContainer && _holder.Hitbox.IsEnabled && !_holder.InSelectMode &&
		NRun.Instance?.GlobalUi is { } ui && ui.Overlays.ScreenCount == 0 && !ui.MapScreen.IsOpen &&
		!ui.TargetManager.IsInSelection && !ui.CapstoneContainer.InUse && NagatoLoadingInput.CanRequest(card);

	public override void _Process(double delta)
	{
		_refreshIn -= (float)delta;
		if (_refreshIn <= 0)
		{
			_refreshIn = .065f;
			Visible = _holder.CardModel is { } card && CanInteract(card);
		}
		if (!Visible)
			return;
		_mascot.Texture ??= GD.Load<Texture2D>(SpritePath);
		MouseFilter = NPlayerHand.Instance?.FocusedHolder == _holder ? MouseFilterEnum.Pass : MouseFilterEnum.Stop;
		_phase = (_phase + (float)delta * 3.5f) % Mathf.Tau;
		float lift = (1 - Mathf.Cos(_phase)) * .5f;
		_mascot.Position = new(0, 5 - 4 * lift);
		_mascot.Rotation = .025f * Mathf.Sin(_phase);
		float target = _hovered ? 1.05f : 1f;
		_mascot.Scale = _mascot.Scale.Lerp(Vector2.One * target, 1f - Mathf.Exp(-20f * (float)delta));
	}

	public override void _GuiInput(InputEvent input)
	{
		if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
			return;
		AcceptEvent();
		if (click.Pressed)
		{
			_pressedCard = _holder.CardModel is { } card && CanInteract(card) ? card : null;
			_pressedTurn = _pressedCard?.Owner.PlayerCombatState?.TurnNumber ?? -1;
			return;
		}
		var pressed = _pressedCard;
		_pressedCard = null;
		if (pressed != null && pressed == _holder.CardModel && pressed.Owner.PlayerCombatState?.TurnNumber == _pressedTurn &&
			new Rect2(Vector2.Zero, Size).HasPoint(click.Position) && CanInteract(pressed))
			NagatoLoadingInput.TryRequest(pressed);
	}
}
