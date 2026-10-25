using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public abstract partial class NNagatoDiamondDisplay : HBoxContainer
{
	private Label _label = null!;
	private int? _balance;
	private bool _refreshed;

	protected void InitializeDisplay(Control gold, string iconName, string labelName)
	{
		Visible = false;
		FocusMode = FocusModeEnum.All;
		MouseFilter = MouseFilterEnum.Stop;
		var goldIcon = gold.GetNode<TextureRect>(iconName);
		var goldLabel = gold.GetNode<Label>(labelName);
		CustomMinimumSize = gold.CustomMinimumSize;
		if (gold is Container container)
			AddThemeConstantOverride("separation", container.GetThemeConstant("separation"));
		AddChild(new TextureRect
		{
			Name = "DiamondIcon",
			Texture = ResourceLoader.Load<Texture2D>("res://NagatoSpire2/images/diamond.png"),
			CustomMinimumSize = goldIcon.CustomMinimumSize,
			ExpandMode = goldIcon.ExpandMode,
			StretchMode = goldIcon.StretchMode,
			MouseFilter = MouseFilterEnum.Ignore
		});
		_label = new Label
		{
			Name = "DiamondLabel",
			CustomMinimumSize = goldLabel.CustomMinimumSize,
			VerticalAlignment = goldLabel.VerticalAlignment,
			MouseFilter = MouseFilterEnum.Ignore
		};
		foreach (string name in new[] { "font_shadow_color", "font_outline_color" })
			_label.AddThemeColorOverride(name, goldLabel.GetThemeColor(name));
		foreach (string name in new[] { "shadow_offset_x", "shadow_offset_y", "outline_size", "shadow_outline_size" })
			_label.AddThemeConstantOverride(name, goldLabel.GetThemeConstant(name));
		_label.AddThemeFontOverride("font", goldLabel.GetThemeFont("font"));
		_label.AddThemeFontSizeOverride("font_size", goldLabel.GetThemeFontSize("font_size"));
		_label.AddThemeColorOverride("font_color", new Color("FF8FA9"));
		AddChild(_label);
		MouseEntered += ShowHoverTip;
		MouseExited += HideHoverTip;
		FocusEntered += ShowHoverTip;
		FocusExited += HideHoverTip;
		VisibilityChanged += () =>
		{
			if (!IsVisibleInTree())
				HideHoverTip();
		};
	}

	protected void SetBalance(int? balance)
	{
		if (_refreshed && _balance == balance)
			return;
		_refreshed = true;
		_balance = balance;
		_label.Text = balance?.ToString() ?? "—";
	}

	public override void _ExitTree() => HideHoverTip();

	private void ShowHoverTip()
	{
		if (!IsVisibleInTree())
			return;
		var tip = new HoverTip(new LocString("static_hover_tips", "NAGATO_SPIRE2_DIAMOND.title"),
			new LocString("static_hover_tips", "NAGATO_SPIRE2_DIAMOND.description"));
		NHoverTipSet.CreateAndShow(this, tip)?.SetGlobalPosition(GlobalPosition + new Vector2(0, Size.Y + 20));
	}

	private void HideHoverTip() => NHoverTipSet.Remove(this);
}
