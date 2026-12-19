using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoFlagshipCandidate : NClickableControl
{
	public const float CandidateWidth = 280f;
	public const float CandidateHeight = 380f;
	public const float FootAnchorY = 330f;

	private static readonly Color NormalNameColor = new("FFF4D8");
	private static readonly Color FocusedNameColor = new("FFE596");
	private static readonly Color NormalArtTint = Colors.White;
	private static readonly Color FocusedArtTint = new(1.14f, 1.10f, 1.02f, 1f);
	private static readonly Color DimmedArtTint = new(0.68f, 0.70f, 0.78f, 1f);

	private Player _player = null!;
	private Node2D _artPivot = null!;
	private NMerchantCharacter? _art;
	private TextureRect _groundShadow = null!;
	private TextureRect _focusGlow = null!;
	private Label _nameLabel = null!;
	private Tween? _stateTween;
	private float _age;
	private bool _isFocused;
	private bool _isDimmed;
	private bool _isWinner;

	public static NNagatoFlagshipCandidate Create(Player player) => new()
	{
		_player = player,
		Size = new Vector2(CandidateWidth, CandidateHeight),
		FocusMode = FocusModeEnum.All,
		MouseFilter = MouseFilterEnum.Stop
	};

	public override void _Ready()
	{
		ConnectSignals();

		_groundShadow = new TextureRect
		{
			Texture = CreateRadialEllipseTexture(
				new Color(0.02f, 0.03f, 0.07f, 0.72f),
				new Color(0.02f, 0.03f, 0.07f, 0.34f),
				new Color(0.02f, 0.03f, 0.07f, 0f)),
			Position = new Vector2(CandidateWidth * 0.5f - 108f, FootAnchorY - 22f),
			Size = new Vector2(216f, 46f),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			MouseFilter = MouseFilterEnum.Ignore
		};
		AddChild(_groundShadow);

		_focusGlow = new TextureRect
		{
			Texture = CreateRadialEllipseTexture(
				new Color(1f, 0.86f, 0.48f, 0.78f),
				new Color(0.98f, 0.68f, 0.32f, 0.28f),
				new Color(0.95f, 0.56f, 0.22f, 0f)),
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
			Position = new Vector2(CandidateWidth * 0.5f - 134f, FootAnchorY - 34f),
			Size = new Vector2(268f, 68f),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			Modulate = new Color(1f, 1f, 1f, 0f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		AddChild(_focusGlow);

		_artPivot = new Node2D { Position = new Vector2(CandidateWidth * 0.5f, FootAnchorY) };
		AddChild(_artPivot);

		var path = _player.Character.MerchantAnimPath;
		var scene = ResourceLoader.Exists(path, "PackedScene") ? ResourceLoader.Load<PackedScene>(path) : null;
		var node = scene?.CanInstantiate() == true ? scene.Instantiate() : null;
		if (node is NMerchantCharacter merchant)
		{
			_art = merchant;
			_artPivot.AddChild(merchant);
			merchant.Position = Vector2.Zero;
		}
		else
		{
			node?.QueueFree();
			_artPivot.AddChild(new TextureRect
			{
				Texture = _player.Character.IconTexture,
				Position = new Vector2(-100f, -210f),
				Size = new Vector2(200f, 200f),
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				MouseFilter = MouseFilterEnum.Ignore
			});
			SetProcess(false);
		}

		_nameLabel = new Label
		{
			Position = new Vector2(-20f, FootAnchorY + 12f),
			Size = new Vector2(CandidateWidth + 40f, 44f),
			Text = PlatformUtil.GetPlayerNameRaw(RunManager.Instance.NetService.Platform, _player.NetId),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			MouseFilter = MouseFilterEnum.Ignore
		};
		_nameLabel.AddThemeFontSizeOverride("font_size", 27);
		_nameLabel.AddThemeColorOverride("font_color", NormalNameColor);
		_nameLabel.AddThemeColorOverride("font_outline_color", new Color(0.03f, 0.045f, 0.1f, 0.96f));
		_nameLabel.AddThemeColorOverride("font_shadow_color", new Color(0.02f, 0.03f, 0.08f, 0.9f));
		_nameLabel.AddThemeConstantOverride("outline_size", 7);
		_nameLabel.AddThemeConstantOverride("shadow_offset_y", 3);
		AddChild(_nameLabel);
	}

	public void SetVisualState(bool focused, bool dimmed = false, bool winner = false)
	{
		if (_isFocused == focused && _isDimmed == dimmed && _isWinner == winner)
			return;
		_isFocused = focused;
		_isDimmed = dimmed;
		_isWinner = winner;

		if (!IsInsideTree())
			return;

		float targetScale = winner ? 1.11f : focused ? 1.07f : dimmed ? 0.97f : 1f;
		Color targetTint = winner || focused ? FocusedArtTint : dimmed ? DimmedArtTint : NormalArtTint;
		float targetGlow = winner ? 1f : focused ? 0.68f : 0f;
		float targetShadow = dimmed ? 0.52f : focused || winner ? 0.92f : 0.78f;

		_nameLabel.AddThemeColorOverride("font_color", winner || focused ? FocusedNameColor : dimmed ? new Color(0.76f, 0.76f, 0.80f, 0.88f) : NormalNameColor);

		_stateTween?.Kill();
		_stateTween = CreateTween().SetParallel();
		_stateTween.TweenProperty(_artPivot, "scale", Vector2.One * targetScale, 0.14)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		_stateTween.TweenProperty(_artPivot, "modulate", targetTint, 0.14);
		_stateTween.TweenProperty(_focusGlow, "modulate:a", targetGlow, 0.14);
		_stateTween.TweenProperty(_groundShadow, "modulate:a", targetShadow, 0.14);
	}

	public override void _Process(double delta)
	{
		_age += (float)delta;
		if (_art == null || _age < 0.08f)
			return;
		Rect2? bounds = null;
		foreach (var node in _art.FindChildren("*", "SpineSprite", true, false).OfType<Node2D>())
		{
			var sprite = new MegaSprite(node);
			if (!sprite.IsAnimationStateReady() || sprite.GetSkeleton() is not { } skeleton)
				return;
			var rect = (_art.GlobalTransform.AffineInverse() * node.GlobalTransform) * skeleton.GetBounds();
			bounds = bounds is { } previous ? previous.Merge(rect) : rect;
		}
		if (bounds is not { Size.X: > 0f, Size.Y: > 0f } fullBounds)
			return;
		float scale = Math.Min(250f / fullBounds.Size.X, 325f / fullBounds.Size.Y);
		_art.Scale = Vector2.One * scale;
		_art.Position = -new Vector2(fullBounds.GetCenter().X, fullBounds.End.Y) * scale;
		SetProcess(false);
	}

	private static GradientTexture2D CreateRadialEllipseTexture(Color center, Color mid, Color edge)
	{
		var gradient = new Gradient();
		gradient.Offsets = [0f, 0.52f, 1f];
		gradient.Colors = [center, mid, edge];
		return new GradientTexture2D
		{
			Gradient = gradient,
			Width = 128,
			Height = 64,
			Fill = GradientTexture2D.FillEnum.Radial,
			FillFrom = new Vector2(0.5f, 0.5f),
			FillTo = new Vector2(1f, 0.5f)
		};
	}
}
