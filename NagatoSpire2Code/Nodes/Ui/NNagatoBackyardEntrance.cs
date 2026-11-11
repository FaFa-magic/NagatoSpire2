using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

[GlobalClass]
public partial class NNagatoBackyardEntrance : NButton
{
	private Tween? _hoverTween;
	private TextureRect _icon = null!;
	private ShaderMaterial _outline = null!;
	public Action? OpenRequested { get; set; }

	public override void _Ready()
	{
		_icon = GetNode<TextureRect>("Icon");
		_outline = (ShaderMaterial)_icon.Material;
		_icon.PivotOffset = _icon.Size * 0.5f;
		_icon.Scale = Vector2.One;
		_outline.SetShaderParameter("outline_strength", 0f);
		// The game's custom cursor is registered for Arrow, not PointingHand.
		MouseDefaultCursorShape = CursorShape.Arrow;
		TooltipText = string.Empty;
		ConnectSignals();
		GetNode<Label>("Label").Text = new LocString("main_menu_ui", "NAGATO_BACKYARD.entrance").GetFormattedText();
		Connect(SignalName.Released, Callable.From<NClickableControl>(_ => OpenRequested?.Invoke()));
	}

	protected override void OnFocus()
	{
		base.OnFocus();
		AnimateHover(true);
	}

	protected override void OnUnfocus() => AnimateHover(false);

	private void AnimateHover(bool focused)
	{
		_hoverTween?.Kill();
		_hoverTween = CreateTween().SetParallel();
		// Only the artwork grows: keep the hit rectangle and caption stationary.
		_hoverTween.TweenProperty(_icon, "scale", Vector2.One * (focused ? 1.05f : 1f), 0.14f)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		_hoverTween.TweenProperty(_outline, "shader_parameter/outline_strength", focused ? 1f : 0f, 0.14f);
	}

	public override void _ExitTree()
	{
		_hoverTween?.Kill();
		OpenRequested = null;
		base._ExitTree();
	}
}
