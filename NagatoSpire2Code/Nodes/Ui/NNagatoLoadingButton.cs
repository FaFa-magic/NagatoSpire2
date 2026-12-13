using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using NagatoSpire2.NagatoSpire2Code.Combat;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>
/// Interactive Nagato Fumo (mochi plushie head) mounted atop loadable hand cards.
/// Pops smoothly up from behind the card's top border when loadable, blinks &amp; breathes
/// softly while idle, perks up with sparkling eyes on hover, and squishes tactually on click.
/// </summary>
public partial class NNagatoLoadingButton : Control
{
	private const string IdleSpritePath = "res://NagatoSpire2/images/ui/loading/nagato_fumo_idle.png";
	private const string BlinkSpritePath = "res://NagatoSpire2/images/ui/loading/nagato_fumo_blink.png";
	private const string ExcitedSpritePath = "res://NagatoSpire2/images/ui/loading/nagato_fumo_excited.png";
	private const string NodeName = "NagatoLoadingButton";
	internal static IEnumerable<string> AssetPaths => [IdleSpritePath, BlinkSpritePath, ExcitedSpritePath];

	private const float ButtonWidth = 150f;
	private const float TopOffset = 141f;
	private const float BottomOverlap = 5f;
	private const float ClipPadX = 44f;
	private const float ClipPadTop = 38f;
	private const float EmergeDuration = 0.28f;
	private const float RetractDuration = 0.13f;
	private const float BlinkDuration = 0.13f;

	private Texture2D _idleTexture = null!;
	private Texture2D _blinkTexture = null!;
	private Texture2D _excitedTexture = null!;

	private static readonly Color GlowSakura = new(1.0f, 0.62f, 0.78f);
	private static readonly Color GlowGold = new(1.0f, 0.88f, 0.48f);
	private static GradientTexture2D? _glow;
	private static CanvasItemMaterial? _auraMaterial;

	private NHandCardHolder _holder = null!;
	private Node2D _auraNode = null!;
	private TextureRect _mascot = null!;

	private CardModel? _trackedCard;
	private CardPile? _loadingPile;
	private int _localCost;
	private bool? _canLoad;
	private CardModel? _pressedCard;
	private int _pressedTurn;
	private bool _targetActive;
	private bool _hovered;
	private bool _pressing;

	private float _emerge;
	private float _phase;
	private float _hoverBlend;
	private float _hoverAge;
	private float _pressBlend;
	private float _clickPop;
	private float _blinkCooldown;
	private float _blinkRemaining;
	private float _refreshIn;

	internal static void Attach(NHandCardHolder holder)
	{
		if (holder.Hitbox.HasNode(NodeName))
			return;
		// Keep Hitbox after Flash and HandIndex (and before CardNode) so the plushie draws above the
		// card's hotkey label while remaining at ZIndex = 0 — strictly below NGame.HoverTipsContainer.
		if (holder.GetNodeOrNull<Node>("%HandIndex") is { } handIndex)
		{
			int targetIndex = handIndex.GetIndex();
			if (holder.Hitbox.GetIndex() < targetIndex)
				holder.MoveChild(holder.Hitbox, targetIndex);
		}
		holder.Hitbox.AddChild(new NNagatoLoadingButton
		{
			Name = NodeName,
			_holder = holder,
			Visible = false,
			ZIndex = 0,
			AnchorLeft = 0.5f,
			AnchorRight = 0.5f,
			OffsetLeft = -ButtonWidth * 0.5f,
			OffsetRight = ButtonWidth * 0.5f,
			OffsetTop = -TopOffset,
			OffsetBottom = BottomOverlap,
			MouseFilter = MouseFilterEnum.Ignore,
			MouseDefaultCursorShape = CursorShape.PointingHand,
			FocusMode = FocusModeEnum.None
		});
	}

	private void TrackPile(CardPile? pile)
	{
		if (_loadingPile == pile)
			return;
		if (_loadingPile != null)
		{
			_loadingPile.ContentsChanged -= InvalidatePreview;
			CombatManager.Instance.StateTracker.CombatStateChanged -= OnCombatStateChanged;
		}
		_loadingPile = pile;
		if (pile != null)
		{
			pile.ContentsChanged += InvalidatePreview;
			CombatManager.Instance.StateTracker.CombatStateChanged += OnCombatStateChanged;
		}
		InvalidatePreview();
	}

	public override void _ExitTree() => TrackPile(null);

	private void OnCombatStateChanged(CombatState _) => InvalidatePreview();

	private void InvalidatePreview() => _canLoad = null;

	private void CreateVisuals()
	{
		_idleTexture = PreloadManager.Cache.GetTexture2D(IdleSpritePath);
		_blinkTexture = PreloadManager.Cache.GetTexture2D(BlinkSpritePath);
		_excitedTexture = PreloadManager.Cache.GetTexture2D(ExcitedSpritePath);

		// Deterministic per-holder visual seed (never touches combat RNG) so hand cards don't blink in unison.
		ulong id = GetInstanceId();
		float seed = ((id * 2654435761UL) & 0xFFFFUL) / 65535f;
		_phase = seed * Mathf.Tau;
		_blinkCooldown = 1.6f + seed * 2.8f;

		var clipBox = new Control
		{
			Name = "CardEdgePeekClip",
			ClipContents = true,
			MouseFilter = MouseFilterEnum.Ignore,
			Position = new Vector2(-ClipPadX, -ClipPadTop),
			Size = new Vector2(ButtonWidth + ClipPadX * 2f, TopOffset + ClipPadTop)
		};
		AddChild(clipBox);

		_auraNode = new Node2D
		{
			Name = "FumoHoverAura",
			Visible = false,
			Material = _auraMaterial ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }
		};
		_auraNode.Draw += DrawHoverAura;
		clipBox.AddChild(_auraNode);

		Vector2 spriteSize = new(ButtonWidth, TopOffset);
		_mascot = new TextureRect
		{
			Name = "NagatoFumoSprite",
			MouseFilter = MouseFilterEnum.Ignore,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			Size = spriteSize,
			PivotOffset = new Vector2(spriteSize.X * 0.5f, spriteSize.Y * 0.99f),
			TextureFilter = TextureFilterEnum.Linear,
			Position = new Vector2(ClipPadX, ClipPadTop + TopOffset + 12f)
		};
		clipBox.AddChild(_mascot);

		MouseEntered += () =>
		{
			if (_targetActive)
			{
				_hovered = true;
				_hoverAge = 0f;
			}
		};
		MouseExited += () =>
		{
			_hovered = false;
			_pressing = false;
		};
		VisibilityChanged += () =>
		{
			if (!IsVisibleInTree())
				ResetVisualState();
		};
	}

	private void ResetVisualState()
	{
		_targetActive = false;
		_hovered = false;
		_pressing = false;
		_pressedCard = null;
		_emerge = 0f;
		_hoverBlend = 0f;
		_pressBlend = 0f;
		_clickPop = 0f;
		_auraNode?.Hide();
		MouseFilter = MouseFilterEnum.Ignore;
	}

	private bool CanInteract(CardModel card) =>
		NagatoLoadingInput.IsInputEnabled(card) &&
		NPlayerHand.Instance is { CurrentMode: NPlayerHand.Mode.Play, InCardPlay: false } hand &&
		_holder.GetParent() == hand.CardHolderContainer && _holder.Hitbox.IsEnabled && !_holder.InSelectMode &&
		NRun.Instance?.GlobalUi is { } ui && ui.Overlays.ScreenCount == 0 && !ui.MapScreen.IsOpen &&
		!ui.TargetManager.IsInSelection && !ui.CapstoneContainer.InUse;

	private bool ShouldShow(CardModel? card)
	{
		if (card != _trackedCard)
		{
			TrackPile(null);
			_trackedCard = card;
			ResetVisualState();
		}
		if (card == null || !CanInteract(card))
		{
			_canLoad = null;
			return false;
		}
		if (_loadingPile == null)
			TrackPile(NagatoLoadingPile.PileType.GetPile(card.Owner));
		int localCost = card.EnergyCost.CostsX ? card.EnergyCost.GetAmountToSpend()
			: card.EnergyCost.GetWithModifiers(CostModifiers.Local);
		if (_canLoad == null || localCost != _localCost)
		{
			_localCost = localCost;
			_canLoad = NagatoLoadingPile.CanLoadManually(card);
		}
		return _canLoad.Value;
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_refreshIn -= dt;
		if (_refreshIn <= 0f)
		{
			_refreshIn = 0.055f;
			bool nextActive = ShouldShow(_holder.CardModel);
			if (nextActive && !_targetActive)
			{
				if (_mascot == null)
					CreateVisuals();
				_targetActive = true;
				Visible = true;
			}
			else if (!nextActive && _targetActive)
			{
				_targetActive = false;
				_hovered = false;
				_pressing = false;
				_pressedCard = null;
				MouseFilter = MouseFilterEnum.Ignore;
			}
		}

		if (!Visible || _mascot == null)
			return;

		// Animate popping up from behind the card edge or swiftly ducking back behind it
		if (_targetActive)
		{
			_emerge = Math.Min(1f, _emerge + dt / EmergeDuration);
			var filter = NPlayerHand.Instance?.FocusedHolder == _holder
				? MouseFilterEnum.Pass
				: MouseFilterEnum.Stop;
			if (MouseFilter != filter)
				MouseFilter = filter;
		}
		else
		{
			_emerge = Math.Max(0f, _emerge - dt / RetractDuration);
			if (_emerge <= 0.001f)
			{
				Visible = false;
				return;
			}
		}

		// Update blink timer (idle only; excited hover/press stays wide-eyed & sparkling!)
		if (_hovered || _pressing || _clickPop > 0.05f)
		{
			_blinkRemaining = 0f;
		}
		else if (_blinkRemaining > 0f)
		{
			_blinkRemaining -= dt;
		}
		else
		{
			_blinkCooldown -= dt;
			if (_blinkCooldown <= 0f)
			{
				_blinkRemaining = BlinkDuration;
				float jitter = Mathf.Abs(Mathf.Sin(_phase * 7.31f + GetInstanceId() * 0.017f));
				_blinkCooldown = 2.6f + jitter * 2.4f;
			}
		}

		// Select active plushie expression frame
		var desiredTex = (_hovered || _pressing || _clickPop > 0.08f)
			? _excitedTexture : (_blinkRemaining > 0f ? _blinkTexture : _idleTexture);
		if (_mascot.Texture != desiredTex)
			_mascot.Texture = desiredTex;

		// Smooth reactive blends
		_phase = (_phase + dt * 3.1f) % Mathf.Tau;
		if (_hovered)
			_hoverAge += dt;
		float exp20 = 1f - Mathf.Exp(-20f * dt);
		float exp28 = 1f - Mathf.Exp(-28f * dt);
		_hoverBlend = Mathf.Lerp(_hoverBlend, _hovered ? 1f : 0f, exp20);
		_pressBlend = Mathf.Lerp(_pressBlend, _pressing ? 1f : 0f, exp28);
		_clickPop = Math.Max(0f, _clickPop - dt * 4.5f);

		// 1. Card-edge peeking vertical motion (EaseOutBack bouncy pop-up / EaseInQuad swift duck-down)
		float peekCurve = _targetActive
			? EaseOutBack(_emerge, 1.85f)
			: EaseInQuad(_emerge);
		float hiddenY = ClipPadTop + TopOffset + 14f;
		float restedY = ClipPadTop + 3f; // Flat boxy chin rests dead-flush on the card's top border!
		float baseY = Mathf.Lerp(hiddenY, restedY, peekCurve);

		// 2. Alive plushie idle breathing + excited hover peek + tactile click press
		float breathe = Mathf.Sin(_phase);
		float idleBob = (1f - Mathf.Cos(_phase)) * -2.2f * _emerge;
		float hoverPeek = -5.5f * _hoverBlend * (1f - _pressBlend);
		float pressSink = 7.0f * _pressBlend;
		float clickJump = -10f * Mathf.Sin(_clickPop * Mathf.Pi);

		_mascot.Position = new Vector2(ClipPadX, baseY + idleBob + hoverPeek + pressSink + clickJump);

		// 3. Volume-preserving mochi plushie squash & stretch!
		// Emergence rubber bounce: stretches tall while popping out, squishes slightly on landing.
		float emergeStretch = _targetActive && _emerge < 0.999f
			? Mathf.Sin(_emerge * Mathf.Pi * 1.35f) * 0.13f * (1f - _emerge)
			: 0f;
		float breatheSquish = breathe * 0.022f;
		float hoverScaleX = 1f + 0.06f * _hoverBlend;
		float hoverScaleY = 1f + 0.095f * _hoverBlend;
		float pressSquishX = 1f + 0.14f * _pressBlend;
		float pressSquishY = 1f - 0.19f * _pressBlend;
		float popStretch = Mathf.Sin(_clickPop * Mathf.Pi) * 0.16f;

		float sx = (1f - emergeStretch * 0.85f + breatheSquish - popStretch * 0.65f) * hoverScaleX * pressSquishX;
		float sy = (1f + emergeStretch - breatheSquish + popStretch) * hoverScaleY * pressSquishY;
		_mascot.Scale = new Vector2(sx, sy);

		// 4. Playful head tilt sway (gentle idle rock + delighted quick wiggle when hovered!)
		float idleSway = 0.032f * Mathf.Sin(_phase * 0.68f) * _emerge;
		float hoverWiggle = _hoverBlend * Mathf.Sin(_hoverAge * 13f) * 0.078f * Mathf.Exp(-_hoverAge * 2.4f);
		float hoverTilt = _hoverBlend * 0.042f * Mathf.Sin(_phase * 1.4f);
		_mascot.Rotation = (idleSway + hoverWiggle + hoverTilt) * (1f - _pressBlend * 0.7f);

		bool glow = (_hoverBlend > 0.012f || _clickPop > 0.01f) && _emerge > 0.25f;
		if (_auraNode.Visible != glow)
			_auraNode.Visible = glow;
		if (glow)
			_auraNode.QueueRedraw();
	}

	private void DrawHoverAura()
	{
		float strength = Math.Max(_hoverBlend * 0.85f, _clickPop);
		if (strength <= 0.01f || _emerge <= 0.25f)
			return;

		Vector2 center = new(ClipPadX + ButtonWidth * 0.5f, ClipPadTop + TopOffset * 0.56f);
		float radius = (66f + 15f * strength + 12f * _clickPop) * _emerge;
		float pulse = 0.85f + 0.15f * Mathf.Sin(_phase * 2.4f);
		float alpha = strength * pulse * 0.34f;

		_glow ??= new GradientTexture2D
		{
			Width = 128, Height = 128,
			Fill = GradientTexture2D.FillEnum.Radial,
			FillFrom = new(.5f, .5f), FillTo = new(1f, .5f),
			Gradient = new Gradient { Colors = [GlowSakura, new Color(GlowGold, 0)] }
		};
		_auraNode.DrawTextureRect(_glow, new Rect2(center - Vector2.One * radius, Vector2.One * (2 * radius)),
			false, new Color(Colors.White, alpha));

		// Brief celebratory warm ring burst right on click!
		if (_clickPop > 0.02f)
		{
			float p = 1f - _clickPop;
			float ringR = 44f + p * 66f;
			_auraNode.DrawArc(center, ringR, 0, Mathf.Tau, 33, new Color(GlowGold, _clickPop * 0.75f), 2.2f, true);
		}
	}

	public override void _GuiInput(InputEvent input)
	{
		if (!_targetActive || input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
			return;

		AcceptEvent();
		if (click.Pressed)
		{
			_pressing = true;
			_pressedCard = _holder.CardModel is { } card && CanInteract(card) && NagatoLoadingPile.CanLoadManually(card)
				? card : null;
			_pressedTurn = _pressedCard?.Owner.PlayerCombatState?.TurnNumber ?? -1;
			return;
		}

		_pressing = false;
		CardModel? pressed = _pressedCard;
		_pressedCard = null;
		if (pressed != null && pressed == _holder.CardModel &&
			pressed.Owner.PlayerCombatState?.TurnNumber == _pressedTurn &&
			new Rect2(Vector2.Zero, Size).HasPoint(click.Position) && CanInteract(pressed) &&
			NagatoLoadingInput.TryRequest(pressed))
			_clickPop = 1f;
	}

	private static float EaseOutBack(float t, float overshoot)
	{
		float u = t - 1f;
		return 1f + (overshoot + 1f) * u * u * u + overshoot * u * u;
	}

	private static float EaseInQuad(float t) => t * t;
}
