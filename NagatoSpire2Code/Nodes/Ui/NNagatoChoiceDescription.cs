using System.Runtime.CompilerServices;
using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

internal partial class NNagatoChoiceDescription : Control
{
	private const string Start = "[left][color=#FFA6CB]";
	private const string End = "[/left]";
	private static readonly ConditionalWeakTable<RichTextLabel, NNagatoChoiceDescription> Views = new();
	private readonly RichTextLabel[] _parts = new RichTextLabel[4];
	private RichTextLabel _source = null!;
	private Font _font = null!;
	private Color _originalColor;
	private string _text = "";
	private string _stamp = "";
	private int _maxSize;
	private int _minSize;
	private Rect2 _seal;

	internal static void Refresh(RichTextLabel source, string? text, int minSize, int maxSize)
	{
		int start = text?.IndexOf(Start, StringComparison.Ordinal) ?? -1;
		if (text == null || start < 0)
		{
			if (Views.TryGetValue(source, out var previous))
			{
				previous.Restore();
				Views.Remove(source);
				previous.QueueFree();
			}
			return;
		}

		var view = Views.GetValue(source, label =>
		{
			var node = new NNagatoChoiceDescription
			{
				_source = label,
				_originalColor = label.SelfModulate,
				MouseFilter = MouseFilterEnum.Ignore
			};
			label.AddChild(node);
			node.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			return node;
		});
		view.UpdateText(text, start, minSize, maxSize);
	}

	public override void _Ready()
	{
		for (int i = 0; i < _parts.Length; i++)
		{
			var part = new RichTextLabel
			{
				BbcodeEnabled = true,
				ScrollActive = false,
				MouseFilter = MouseFilterEnum.Ignore,
				CustomEffects = _source.CustomEffects.Duplicate(),
				AutowrapMode = TextServer.AutowrapMode.WordSmart,
				HorizontalAlignment = HorizontalAlignment.Center
			};
			part.AddThemeColorOverride("default_color", _source.GetThemeColor("default_color"));
			part.AddThemeColorOverride("font_shadow_color", _source.GetThemeColor("font_shadow_color"));
			part.AddThemeConstantOverride("shadow_offset_x", _source.GetThemeConstant("shadow_offset_x"));
			part.AddThemeConstantOverride("shadow_offset_y", _source.GetThemeConstant("shadow_offset_y"));
			_parts[i] = part;
			AddChild(part);
		}
		Resized += Layout;
		if (_text.Length > 0)
			UpdateText(_text, _text.IndexOf(Start, StringComparison.Ordinal), _minSize, _maxSize);
	}

	private void UpdateText(string text, int start, int minSize, int maxSize)
	{
		var font = _source.GetThemeFont("normal_font");
		if (_text == text && _font == font && _maxSize == maxSize && _minSize == minSize)
			return;
		_text = text;
		_maxSize = maxSize;
		_minSize = minSize;
		if (_parts[0] == null)
			return;

		Restore();
		int end = text.IndexOf(End, start, StringComparison.Ordinal);
		if (end < 0)
			return;
		var rows = text[(start + Start.Length)..end].Split('\n');
		if (rows.Length != 3 || !rows[0].EndsWith("[/color]", StringComparison.Ordinal))
			return;

		_font = font;
		_stamp = rows[0][..^8];
		if (_stamp is not ("抉择" or "選択" or "선택" or "Choose"))
		{
			_stamp = "";
			return;
		}
		var before = text[..start].TrimEnd();
		var after = text[(end + End.Length)..].TrimStart();
		if (before.StartsWith("[center]", StringComparison.Ordinal) && after.EndsWith("[/center]", StringComparison.Ordinal))
		{
			before = before[8..];
			after = after[..^9];
		}
		foreach (var part in _parts)
			part.AddThemeFontOverride("normal_font", font);
		_parts[0].Text = before;
		_parts[1].Text = rows[1];
		_parts[2].Text = rows[2];
		_parts[3].Text = after;
		Layout();
	}

	private void Restore()
	{
		Visible = false;
		_source.SelfModulate = _originalColor;
		_stamp = "";
	}

	private void Layout()
	{
		if (_stamp.Length == 0 || Size.X <= 0 || Size.Y <= 0)
			return;
		int min = Math.Clamp(_minSize, 11, 19);
		int max = Math.Clamp(_maxSize, min, 19);
		for (int size = max; size >= min; size--)
		{
			if (!TryArrange(size))
				continue;
			_source.SelfModulate = Colors.Transparent;
			Visible = true;
			QueueRedraw();
			return;
		}
		_source.SelfModulate = _originalColor;
		Visible = false;
	}

	private bool TryArrange(int size)
	{
		float scale = size / 19f;
		float inset = (_stamp.Length == 2 ? 36 : 70) * scale;
		float gap = 5 * scale;
		float height = gap;
		bool tall = _font.GetHeight(size) >= size + 6;
		int sections = 0;
		for (int i = 0; i < _parts.Length; i++)
		{
			var part = _parts[i];
			part.Visible = part.Text.Length > 0;
			if (!part.Visible)
				continue;
			sections++;
			float w = Size.X - (i is 1 or 2 ? inset : 0);
			if (w < 1)
				return false;
			part.Size = new Vector2(w, Size.Y);
			part.AddThemeConstantOverride("line_separation", tall ? -3 : 0);
			part.AddThemeConstantOverride("paragraph_separation", tall ? -4 : 0);
			part.AddThemeFontSizeOverride("normal_font_size", size);
			float h = part.GetContentHeight();
			if (h <= 0 || part.GetContentWidth() > w + 1)
				return false;
			part.Size = new Vector2(w, h);
			height += h;
		}
		float padding = Mathf.Clamp((Size.Y - height) / (sections - 1), tall ? -3 : 0, 4);
		height += padding * (sections - 1);
		if (height > Size.Y + .01f)
			return false;

		float y = (Size.Y - height) / 2;
		for (int i = 0; i < _parts.Length; i++)
		{
			var part = _parts[i];
			if (!part.Visible)
				continue;
			if (i == 2)
			{
				Vector2 dimensions = (_stamp.Length == 2 ? new Vector2(24, 38) : new Vector2(58, 26)) * scale;
				_seal = new Rect2(new Vector2(inset / 2, y + (gap - padding) / 2) - dimensions / 2, dimensions);
				y += gap;
			}
			float x = 0;
			if (i is 1 or 2)
				x = part.GetLineCount() == 1 && part.GetContentWidth() <= Size.X - 2 * inset ? inset / 2 : inset;
			part.Position = new Vector2(x, y);
			y += part.Size.Y + padding;
		}
		return true;
	}

	public override void _Draw()
	{
		if (_stamp.Length == 0)
			return;
		var center = _seal.GetCenter();
		var end = new Vector2(Size.X - 7, center.Y);
		var start = new Vector2(_seal.End.X, center.Y);
		DrawLine(start, end, new Color("cb5b63"), 1, true);
		DrawLine(start + Vector2.Down, end + Vector2.Down, new Color("ba895a"), .5f, true);
		for (int i = 0; i < 5; i++)
			DrawCircle(end + Vector2.Up.Rotated(i * Mathf.Tau / 5) * 2.7f, 1.6f, new Color("f9aec0"), true, -1, true);
		DrawCircle(end, 1.2f, new Color("fbd395"));
		DrawRect(_seal.Grow(1), new Color("571732"));
		DrawRect(_seal, new Color("992336"));
		DrawRect(_seal, new Color("deb48a"), false, 1);
		DrawRect(_seal.Grow(-2), new Color("d57554"), false, .5f);
		if (_stamp.Length == 2)
		{
			DrawLetter(_stamp[..1], center.Y - _seal.Size.Y * .21f, 15);
			DrawLetter(_stamp[1..], center.Y + _seal.Size.Y * .21f, 15);
		}
		else
			DrawLetter(_stamp, center.Y, 16);
	}

	private void DrawLetter(string text, float y, int size)
	{
		int pt = Mathf.RoundToInt(size * _seal.Size.X / (_stamp.Length == 2 ? 24 : 58));
		var position = new Vector2(_seal.Position.X, y + (_font.GetAscent(pt) - _font.GetDescent(pt)) / 2);
		DrawString(_font, position, text, HorizontalAlignment.Center, _seal.Size.X, pt, new Color("fff2d4"));
	}
}
