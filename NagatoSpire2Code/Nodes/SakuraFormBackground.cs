using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;

namespace NagatoSpire2.NagatoSpire2Code.Nodes;

public partial class SakuraFormBackground : Node2D
{
	public const string ScenePath = "res://NagatoSpire2/scenes/vfx/sakura_form_background.tscn";
	private const string LayerName = "NagatoSakuraForm";
	private Control _room = null!;
	private TextureRect _image = null!;
	private ShaderMaterial _ink = null!;
	private bool _active;
	private float _progress;

	public static void SetActive(bool active)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance is not { } room ||
			room.Background is not { } background || !background.IsInsideTree())
			return;

		var layer = background.GetNodeOrNull<SakuraFormBackground>(LayerName);
		if (layer == null)
		{
			if (!active)
				return;

			var image = PreloadManager.Cache.GetScene(ScenePath).Instantiate<TextureRect>();
			layer = new SakuraFormBackground
			{
				Name = LayerName,
				_room = room,
				_image = image,
				_ink = (ShaderMaterial)image.Material
			};
			layer.AddChild(image);
			var scenery = background.GetChildren().LastOrDefault(node =>
				node.Name.ToString().StartsWith("Layer_", StringComparison.Ordinal));
			int index = scenery?.GetIndex() + 1 ?? background.GetNodeOrNull("Foreground")?.GetIndex()
				?? background.GetChildCount();
			background.AddChild(layer);
			background.MoveChild(layer, index);
			if (background is NShrineApproach shrine)
				shrine.ShowPillarsAbove(layer);
		}
		layer._active = active;
	}

	public override void _Process(double delta)
	{
		Transform = GetParent<Control>().GetGlobalTransform().AffineInverse() * _room.GetGlobalTransform();
		_image.Size = _room.Size;

		if (_active && _progress >= 1f)
			return;

		_progress = Mathf.MoveToward(_progress, _active ? 1f : 0f, (float)delta / (_active ? 2.6f : 1.8f));
		_ink.SetShaderParameter("reveal", 0.5f - 0.5f * Mathf.Cos(Mathf.Pi * _progress));
		if (!_active && _progress <= 0f)
		{
			Name = LayerName + "_expired";
			QueueFree();
		}
	}
}
