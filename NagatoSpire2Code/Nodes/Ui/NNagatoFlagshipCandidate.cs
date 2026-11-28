using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoFlagshipCandidate : NClickableControl
{
	private Player _player = null!;
	private NMerchantCharacter _art = null!;
	private float _age;

	public static NNagatoFlagshipCandidate Create(Player player) => new()
	{
		_player = player, Size = new Vector2(260f, 380f), FocusMode = FocusModeEnum.All,
		MouseFilter = MouseFilterEnum.Stop
	};

	public override void _Ready()
	{
		ConnectSignals();
		_art = PreloadManager.Cache.GetScene(_player.Character.MerchantAnimPath).Instantiate<NMerchantCharacter>();
		AddChild(_art);
		_art.Position = new Vector2(130f, 320f);
		var label = new Label
		{
			Position = new Vector2(-20f, 330f), Size = new Vector2(300f, 45f),
			Text = PlatformUtil.GetPlayerNameRaw(RunManager.Instance.NetService.Platform, _player.NetId),
			HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore
		};
		label.AddThemeFontSizeOverride("font_size", 26);
		label.AddThemeColorOverride("font_color", new Color("fff0cc"));
		label.AddThemeColorOverride("font_outline_color", new Color("321b29"));
		label.AddThemeConstantOverride("outline_size", 6);
		AddChild(label);
	}

	public override void _Process(double delta)
	{
		_age += (float)delta;
		if (_age < 0.3f)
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
		float scale = Math.Min(240f / fullBounds.Size.X, 315f / fullBounds.Size.Y);
		_art.Scale = Vector2.One * scale;
		_art.Position = new Vector2(130f, 320f) - new Vector2(fullBounds.GetCenter().X, fullBounds.End.Y) * scale;
		SetProcess(false);
	}
}
