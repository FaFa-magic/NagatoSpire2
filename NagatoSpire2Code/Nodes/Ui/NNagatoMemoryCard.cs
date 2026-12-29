using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoMemoryCard : NClickableControl
{
    private const string FramePath = "res://NagatoSpire2/images/card_frames/nagato_ancient.png";
    private const string BannerPath = "res://NagatoSpire2/images/card_frames/nagato_ancient_Banner.png";
    private const string PlaquePath = "res://NagatoSpire2/images/card_frames/nagato_type_plaque_ancient.png";
    private const string LacquerPath = "res://NagatoSpire2/shaders/vfx/nagato_memory_lacquer.gdshader";
    internal static IEnumerable<string> AssetPaths => [FramePath, BannerPath, PlaquePath, LacquerPath];

    private static readonly Color Ivory = new("fff6e2");
    private static readonly Color Outline = new("39241e");
    private static readonly Color Cost = new("ff9a91");
    private static readonly Color Detail = new("f6cc77");
    private const TextServer.LineBreakFlag Wrap = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound |
        TextServer.LineBreakFlag.Adaptive | TextServer.LineBreakFlag.TrimStartEdgeSpaces | TextServer.LineBreakFlag.TrimEndEdgeSpaces;
    private Font _font = null!;
    private Texture2D _frame = null!, _banner = null!, _plaque = null!;
    private string _name = "", _description = "", _type = "";
    private Color _lastLine;
    private StyleBoxFlat _shadow = null!;
    private StyleBoxFlat _paper = null!;
    private Tween? _hover;
    private bool _preserved;
    private ShaderMaterial _lacquer = null!;
    private int _index;
    internal float Lift { get; private set; }
    internal Texture2D Face { get; private set; } = null!;
    private Texture2D _atlas = null!;
    private Rect2 _region;

    internal static NNagatoMemoryCard Create(Font font, Texture2D atlas, int chapter, int index, string title, string text)
    {
        var cell = atlas.GetSize() / new Vector2(3, 4);
        return new NNagatoMemoryCard
        {
            _atlas = atlas,
            _index = index,
            _region = new Rect2(cell * new Vector2(index, chapter), cell).Grow(-4),
            _font = font,
            _name = title,
            _description = text,
            _lastLine = (chapter, index) switch
            {
                (1, _) or (2, 2) or (3, 1) => Cost,
                (2, 0) or (3, 0) or (3, 2) => Detail,
                _ => Ivory
            },
            _type = new LocString("card_keywords", "NAGATO_SPIRE2_KEYWORD_CHOICE.title").GetFormattedText(),
            Size = new Vector2(306, 440),
            PivotOffset = new Vector2(153, 220),
            FocusMode = FocusModeEnum.All,
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
    }

    public override void _Ready()
    {
        _frame = ResourceLoader.Load<Texture2D>(FramePath);
        _banner = ResourceLoader.Load<Texture2D>(BannerPath);
        _plaque = ResourceLoader.Load<Texture2D>(PlaquePath);
        _shadow = new StyleBoxFlat { BgColor = new Color("15121d") };
        _shadow.SetCornerRadiusAll(14);
        _paper = new StyleBoxFlat { BgColor = new Color("15121d") };
        _paper.SetCornerRadiusAll(14);
        var capture = new SubViewport
        {
            Size = new Vector2I(656, 880),
            TransparentBg = true,
            Disable3D = true,
            GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once
        };
        var surface = new Control { Position = new Vector2(22, 0), Scale = Vector2.One * 2, Size = Size };
        surface.Draw += () => DrawFace(surface);
        capture.AddChild(surface);
        AddChild(capture);
        Face = capture.GetTexture();
        _lacquer = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(LacquerPath) };
        _lacquer.SetShaderParameter("slot", _index);
        AddChild(new TextureRect
        {
            Texture = Face, Material = _lacquer, MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = new Vector2(328, 440), Position = new Vector2(-11, 0)
        });
        ConnectSignals();
    }

    protected override void OnFocus() => Highlight(true);
    protected override void OnUnfocus() => Highlight(false);

    private void Highlight(bool focused)
    {
        if (!IsInsideTree())
            return;
        _hover?.Kill();
        _hover = CreateTween().SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.Out);
        _hover.TweenMethod(Callable.From<float>(t => Lift = t), Lift, focused ? 1f : 0f, focused ? .18f : .5f);
        QueueRedraw();
    }

    internal void Illuminate(float age, float decision)
    {
        _lacquer.SetShaderParameter("age", age);
        if (_preserved)
            _lacquer.SetShaderParameter("decision", decision);
    }

    internal void Preserve()
    {
        _preserved = true;
        _lacquer.SetShaderParameter("chosen", true);
        ZIndex = 5;
        QueueRedraw();
    }

    public override void _Draw()
    {
        bool lit = _preserved || IsFocused;
        _shadow.ShadowSize = lit ? 40 : 24;
        _shadow.ShadowOffset = lit ? Vector2.Zero : new Vector2(5, 10);
        _shadow.ShadowColor = lit ? new Color("ffcc79cc") : new Color("04020bcc");
        DrawStyleBox(_shadow, new Rect2(3, 8, 300, 422));
    }

    private void DrawFace(Control face)
    {
        face.DrawStyleBox(_paper, new Rect2(3, 8, 300, 422));
        DrawPortrait(face);
        face.DrawTextureRect(_frame, new Rect2(Vector2.Zero, Size), false);
        face.DrawTextureRect(_banner, new Rect2(-10, 13, 327, 83), false);
        int titleSize = 26;
        while (titleSize > 16 && _font.GetStringSize(_name, fontSize: titleSize).X > 192)
            titleSize--;
        var title = new Vector2(48, 45 + Baseline(titleSize));
        face.DrawStringOutline(_font, title, _name, HorizontalAlignment.Center, 210, titleSize, 3, Ivory);
        face.DrawString(_font, title, _name, HorizontalAlignment.Center, 210, titleSize, Outline);

        float width = Mathf.Max(61, _font.GetStringSize(_type, fontSize: 16).X + 20);
        face.DrawTextureRect(_plaque, new Rect2(153 - width * .5f, 221, width, 37), false);
        face.DrawString(_font, new Vector2(0, 239 + Baseline(16)), _type, HorizontalAlignment.Center, Size.X, 16, new Color("302623"));
        DrawDescription(face);
    }

    private void DrawPortrait(Control face)
    {
        var start = _region.Position / _atlas.GetSize();
        var span = _region.Size / _atlas.GetSize();
        float crop = Mathf.Min(1, 298f / 235 * _region.Size.Y / _region.Size.X);
        float left = start.X + span.X * (1 - crop) * .5f;
        float right = left + span.X * crop;
        float bottom = start.Y + span.Y;
        var clear = new Color(1, 1, 1, .18f);
        face.DrawTextureRectRegion(_atlas, new Rect2(4, 9, 298, 235),
            new Rect2(_region.GetCenter().X - crop * _region.Size.X * .5f, _region.Position.Y, _region.Size.X * crop, _region.Size.Y));
        face.DrawPolygon([new(4, 244), new(302, 244), new(302, 429), new(4, 429)],
            [clear, clear, Colors.Transparent, Colors.Transparent],
            [new(left, bottom), new(right, bottom), new(right, start.Y), new(left, start.Y)], _atlas);
        face.DrawPolygon([new(4, 178), new(302, 178), new(302, 244), new(4, 244)],
            [Colors.Transparent, Colors.Transparent, new Color("15121dd1"), new Color("15121dd1")]);
    }

    private float Baseline(int size) => (_font.GetAscent(size) - _font.GetDescent(size)) * .5f;

    private void DrawDescription(Control face)
    {
        int size = 24;
        var lines = _description.Split('\n');
        if (lines.All(line => _font.GetStringSize(line, fontSize: 18).X <= 240))
            while (size > 18 && lines.Any(line => _font.GetStringSize(line, fontSize: size).X > 240))
                size--;
        Vector2 bounds;
        while (true)
        {
            bounds = _font.GetMultilineStringSize(_description, HorizontalAlignment.Center, 243, size, -1, Wrap);
            if (bounds.Y <= 130 || size <= 15)
                break;
            size--;
        }
        var pos = new Vector2(31.5f, 325 - bounds.Y * .5f + _font.GetAscent(size));
        for (int i = 0; i < lines.Length; i++)
        {
            var color = i == lines.Length - 1 ? _lastLine : Ivory;
            face.DrawMultilineStringOutline(_font, pos, lines[i], HorizontalAlignment.Center, 243, size, -1, 4,
                new Color("070811cf"), Wrap);
            face.DrawMultilineString(_font, pos, lines[i], HorizontalAlignment.Center, 243, size, modulate: color, brkFlags: Wrap);
            pos.Y += _font.GetMultilineStringSize(lines[i], HorizontalAlignment.Center, 243, size, -1, Wrap).Y;
        }
    }
}
