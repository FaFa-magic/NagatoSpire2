using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

[GlobalClass]
public partial class NNagatoBackyardEntrance : NButton
{
	private Tween? _hoverTween;
	public Action? OpenRequested { get; set; }

	public override void _Ready()
	{
		ConnectSignals();
		GetNode<Label>("Label").Text = new LocString("main_menu_ui", "NAGATO_BACKYARD.entrance").GetFormattedText();
		TooltipText = new LocString("main_menu_ui", "NAGATO_BACKYARD.tooltip").GetFormattedText();
		Connect(SignalName.Released, Callable.From<NClickableControl>(_ => OpenRequested?.Invoke()));
	}

	protected override void OnFocus()
	{
		base.OnFocus();
		AnimateHover(1.06f, new Color(1.08f, 1.04f, 1.02f));
	}

	protected override void OnUnfocus() => AnimateHover(1f, Colors.White);

	private void AnimateHover(float scale, Color color)
	{
		_hoverTween?.Kill();
		_hoverTween = CreateTween().SetParallel();
		_hoverTween.TweenProperty(this, "scale", Vector2.One * scale, 0.14f)
			.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		_hoverTween.TweenProperty(this, "modulate", color, 0.14f);
	}

	public override void _ExitTree()
	{
		_hoverTween?.Kill();
		OpenRequested = null;
		base._ExitTree();
	}
}
