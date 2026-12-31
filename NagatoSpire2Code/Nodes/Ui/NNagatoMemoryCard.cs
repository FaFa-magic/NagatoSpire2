using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NNagatoMemoryCard : NClickableControl
{
    private const string AncientAtlas = "res://images/atlases/compressed_atlas.sprites/ancient_";
    private const string FramePath = AncientAtlas + "card_border.tres";
    private const string TextPath = AncientAtlas + "text_bg_skill.tres";
    private const string MaskPath = "res://scenes/cards/card_canvas_group_mask_material.tres";
    private const string BannerPath = "res://images/atlases/ui_atlas.sprites/card/ancient_banner.tres";
    private const string PlaquePath = "res://images/ui/cards/card_portrait_border_plaque2.png";
    private const string PlaqueMaterialPath = "res://materials/cards/banners/card_banner_ancient_mat.tres";
    private const string LacquerPath = "res://NagatoSpire2/shaders/vfx/nagato_memory_lacquer.gdshader";
    private static readonly string[] Flames = Enumerable.Range(0, 10).Select(i => $"{AncientAtlas}card_flame_{i}.tres").ToArray();
    internal static IEnumerable<string> AssetPaths =>
        [FramePath, TextPath, MaskPath, BannerPath, PlaquePath, PlaqueMaterialPath, LacquerPath, .. Flames];

    private static readonly Vector2I Resolution = new(606, 852);
    private static readonly Vector2 DisplaySize = (Vector2)Resolution * (328f / Resolution.X);
    private static readonly Vector2 FrameOffset = new(11, 14);
    private static readonly Color Cost = new("ff9a91");
    private static readonly Color Detail = new("f6cc77");
    private const TextServer.LineBreakFlag Wrap = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound |
        TextServer.LineBreakFlag.Adaptive | TextServer.LineBreakFlag.TrimStartEdgeSpaces | TextServer.LineBreakFlag.TrimEndEdgeSpaces;
    private Font _font = null!;
    private string _name = "", _description = "", _type = "";
    private Color _lastLine;
    private StyleBoxFlat _shadow = null!;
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
            _lastLine = chapter switch
            {
                2 => Detail,
                3 => Cost,
                _ => StsColors.cream
            },
            _type = new LocString("card_keywords", "NAGATO_SPIRE2_KEYWORD_CHOICE.title").GetFormattedText(),
            Size = DisplaySize,
            PivotOffset = DisplaySize * .5f,
            FocusMode = FocusModeEnum.All,
            MouseFilter = MouseFilterEnum.Stop,
            MouseDefaultCursorShape = CursorShape.PointingHand
        };
    }

    public override void _Ready()
    {
        _shadow = new StyleBoxFlat { DrawCenter = false };
        _shadow.SetCornerRadiusAll(14);
        var capture = new SubViewport
        {
            Size = Resolution,
            TransparentBg = true,
            Disable3D = true,
            GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once
        };
        float scale = Resolution.X / Size.X;
        var surface = new Control { Position = FrameOffset * scale, Scale = Vector2.One * scale, Size = new Vector2(306, 440) };
        BuildFace(surface, capture);
        capture.AddChild(surface);
        AddChild(capture);
        Face = capture.GetTexture();
        _lacquer = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(LacquerPath) };
        _lacquer.SetShaderParameter("slot", _index);
        AddChild(new TextureRect
        {
            Texture = Face, Material = _lacquer, MouseFilter = MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Size = Size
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
        _shadow.ShadowOffset = lit ? Vector2.Zero : new Vector2(3, 6);
        _shadow.ShadowColor = lit ? new Color("ffcc79cc") : new Color("04020bcc");
        DrawStyleBox(_shadow, new Rect2(FrameOffset + new Vector2(6, 11), new Vector2(294, 416)));
    }

    private void BuildFace(Control surface, SubViewport capture)
    {
        var glass = new CanvasGroup { FitMargin = 1, ClearMargin = 1, Material = ResourceLoader.Load<Material>(MaskPath) };
        var portrait = new Control { Position = new Vector2(3, 9), Size = new Vector2(300, 422) };
        portrait.Draw += () => DrawPortrait(portrait);
        glass.AddChild(portrait);
        surface.AddChild(glass);
        surface.AddChild(new TextureRect
        {
            Texture = ResourceLoader.Load<Texture2D>(FramePath),
            Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
            Modulate = new Color(1, .978f, .906f, .502f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Size = surface.Size
        });
        float width = Mathf.Max(61, _font.GetStringSize(_type, fontSize: 16).X + 17);
        surface.AddChild(new NinePatchRect
        {
            Texture = ResourceLoader.Load<Texture2D>(PlaquePath),
            Material = ResourceLoader.Load<Material>(PlaqueMaterialPath),
            PatchMarginLeft = 13, PatchMarginRight = 12,
            Position = new Vector2(153 - width * .5f, 221), Size = new Vector2(width, 37)
        });
        var labels = new Control { Size = surface.Size };
        labels.Draw += () => DrawLabels(labels);
        surface.AddChild(labels);
        var frames = new SpriteFrames();
        frames.SetAnimationSpeed("default", 10);
        foreach (string path in Flames)
            frames.AddFrame("default", ResourceLoader.Load<Texture2D>(path));
        var flame = new AnimatedSprite2D { SpriteFrames = frames, Position = new Vector2(155, 8), Scale = Vector2.One * .6f };
        surface.AddChild(flame);
        flame.FrameChanged += () =>
        {
            if (IsVisibleInTree())
                capture.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        };
        flame.Play();
    }

    private void DrawLabels(Control face)
    {
        face.DrawTextureRect(ResourceLoader.Load<Texture2D>(BannerPath), new Rect2(-8, 10, 322, 87), false);
        int titleSize = 26;
        while (titleSize > 16 && _font.GetStringSize(_name, fontSize: titleSize).X > 192)
            titleSize--;
        var title = new Vector2(48, 43 + Baseline(titleSize));
        face.DrawStringOutline(_font, title, _name, HorizontalAlignment.Center, 210, titleSize, 7, StsColors.cardTitleOutlineCommon);
        face.DrawString(_font, title, _name, HorizontalAlignment.Center, 210, titleSize, StsColors.cream);
        face.DrawString(_font, new Vector2(0, 239 + Baseline(16)), _type, HorizontalAlignment.Center, face.Size.X, 16, new Color("000000c0"));
        DrawDescription(face);
    }

    private void DrawPortrait(Control face)
    {
        face.DrawTextureRectRegion(_atlas, new Rect2(Vector2.Zero, face.Size), new Rect2(5, 5, 116, 163));
        float height = face.Size.X * _region.Size.Y / _region.Size.X;
        face.DrawTextureRectRegion(_atlas, new Rect2(0, 134 - height * .5f, face.Size.X, height), _region);
        face.DrawTextureRect(ResourceLoader.Load<Texture2D>(TextPath), new Rect2(17, 189, 264, 203), false, new Color(0, 0, 0, .66f));
    }

    private float Baseline(int size) => (_font.GetAscent(size) - _font.GetDescent(size)) * .5f;

    private void DrawDescription(Control face)
    {
        int size = 24;
        var lines = _description.Split('\n');
        foreach (var line in lines)
        {
            if (_font.GetStringSize(line, fontSize: 18).X > 243)
                continue;
            while (size > 18 && _font.GetStringSize(line, fontSize: size).X > 243)
                size--;
        }
        Vector2 bounds;
        while (true)
        {
            bounds = _font.GetMultilineStringSize(_description, HorizontalAlignment.Center, 243, size, -1, Wrap);
            if (bounds.Y <= 130 || size <= 15)
                break;
            size--;
        }
        float y = 325 - bounds.Y * .5f + _font.GetAscent(size);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            float height = _font.GetMultilineStringSize(line, HorizontalAlignment.Center, 243, size, -1, Wrap).Y;
            int width = 243;
            if (_font.GetStringSize(line, fontSize: size).X > width)
                while (width > 165 && _font.GetMultilineStringSize(line, HorizontalAlignment.Center, width - 8, size, -1, Wrap).Y <= height)
                    width -= 8;
            var pos = new Vector2((face.Size.X - width) * .5f, y);
            var color = i == lines.Length - 1 ? _lastLine : StsColors.cream;
            face.DrawMultilineStringOutline(_font, pos, line, HorizontalAlignment.Center, width, size, -1, 4,
                new Color("070811cf"), Wrap);
            face.DrawMultilineString(_font, pos, line, HorizontalAlignment.Center, width, size, modulate: color, brkFlags: Wrap);
            y += height;
        }
    }
}
