using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>All editions share one comic. Zoom crops the art and lettering to the same panel.</summary>
public partial class NagatoComicGuide : TextureRect
{
	internal const string ArtPath = "res://NagatoSpire2/images/ui/loading/nagato_guide_art.png";
	private readonly TextureRect _lettering = new()
	{
		ExpandMode = ExpandModeEnum.IgnoreSize,
		StretchMode = StretchModeEnum.KeepAspectCentered,
		MouseFilter = MouseFilterEnum.Ignore
	};
	private Texture2D _art = null!;
	private Texture2D _ink = null!;
	private int _panel = -1;
	private int _pressed = -1;

	internal static string PathFor(string language)
	{
		string edition = language switch
		{
			"ara" or "deu" or "eng" or "esp" or "fra" or "ind" or "ita" or "jpn" or "kor" or
			"pol" or "ptb" or "rus" or "spa" or "tha" or "tur" or "zhs" or "zht" => language,
			_ => "eng"
		};
		return $"res://NagatoSpire2/images/ui/loading/nagato_guide_{edition}.png";
	}

	internal void SetPoster(Texture2D art, Texture2D ink)
	{
		ExpandMode = ExpandModeEnum.IgnoreSize;
		StretchMode = StretchModeEnum.KeepAspectCentered;
		TextureFilter = TextureFilterEnum.LinearWithMipmaps;
		MouseDefaultCursorShape = CursorShape.PointingHand;
		Texture = _art = art;
		_lettering.Texture = _ink = ink;
		AddChild(_lettering);
		_lettering.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
	}

	internal void FitTo(Vector2 viewport)
	{
		// Keep the native back ribbon outside the comic, including on narrower displays.
		float width = Mathf.Max(viewport.X - 340, viewport.X * .70f);
		var source = _art.GetSize();
		Size = source * Mathf.Min(width / source.X, viewport.Y * .99f / source.Y);
		Position = (viewport - Size) * .5f;
	}

	private void ShowPanel(int index)
	{
		_panel = index;
		var cell = _art.GetSize() / 3;
		var region = new Rect2(new Vector2(index % 3, index / 3) * cell, cell);
		Texture = new AtlasTexture { Atlas = _art, FilterClip = true, Region = region };
		_lettering.Texture = new AtlasTexture { Atlas = _ink, FilterClip = true, Region = region };
	}

	internal void Step(int offset) =>
		ShowPanel(_panel < 0 ? (offset > 0 ? 0 : 8) : Mathf.Clamp(_panel + offset, 0, 8));

	internal bool ReturnToOverview()
	{
		if (_panel < 0)
			return false;
		_panel = -1;
		Texture = _art;
		_lettering.Texture = _ink;
		return true;
	}

	public override void _GuiInput(InputEvent input)
	{
		if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
			return;
		AcceptEvent();
		int index = Mathf.FloorToInt(click.Position.X * 3 / Size.X) +
			3 * Mathf.FloorToInt(click.Position.Y * 3 / Size.Y);
		if (click.Pressed)
		{
			_pressed = index;
			return;
		}
		if (_pressed == index && new Rect2(Vector2.Zero, Size).HasPoint(click.Position) && !ReturnToOverview())
			ShowPanel(index);
		_pressed = -1;
	}
}
