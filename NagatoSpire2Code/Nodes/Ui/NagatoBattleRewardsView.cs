using Godot;
using NagatoSpire2.NagatoSpire2Code.Characters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>Input-transparent presentation. No reward data or gameplay callbacks.</summary>
internal sealed class NagatoBattleRewardsView
{
    public const string ArtRoot = "res://NagatoSpire2/images/ui/battle_rewards/";
    public const string BackgroundPath = ArtRoot + "sakura_victory_background.png";
    public const string ButtonPath = ArtRoot + "proceed.svg";
    public const string OutlinePath = ArtRoot + "proceed_outline.svg";
    public const string DefaultPortrait = ArtRoot + "changmen_painting.png";
    public const string LocPrefix = "NAGATO_BATTLE_REWARDS.";
    public static readonly Vector2 DesignSize = new(1920, 900);
    public static readonly Vector2 RewardsPosition = new(238, 212);
    public static string PortraitPath(NagatoSkin skin) => skin switch
    {
        NagatoSkin.VariantTwo => ArtRoot + "changmen_2_painting.png",
        NagatoSkin.VariantThree => ArtRoot + "changmen_3_painting.png",
        NagatoSkin.VariantFour => ArtRoot + "changmen_4_painting.png",
        NagatoSkin.VariantFive => ArtRoot + "changmen_5_painting.png",
        NagatoSkin.VariantSix => ArtRoot + "changmen_6_painting.png",
        NagatoSkin.VariantH => ArtRoot + "changmen_h_painting.png",
        _ => DefaultPortrait
    };

    public Control Root { get; } = new() { Name = "NagatoBattleRewardsArt", MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Control _design;
    private readonly TextureRect _portrait;
    private readonly Control _header;
    private readonly Control _nameplate;
    private readonly Label _grade, _victory, _result, _name, _skin;
    private Tween? _entrance;
    public Vector2 Origin { get; private set; }
    public float Unit { get; private set; } = 1f;

    public NagatoBattleRewardsView(Texture2D background, Texture2D portrait)
    {
        var backdrop = new TextureRect
        {
            Name = "ShrineBackground", Texture = background, MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered
        };
        Root.AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _design = Box(Root, "Design", 0, 0, 1920, 900);
        _portrait = new TextureRect
        {
            Name = "StaticPortrait", Texture = portrait, MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Position = new(925, 30), Size = new(954, 730)
        };
        _design.AddChild(_portrait);

        _header = Box(_design, "VictoryHeader", 0, 0, 1090, 172);
        Polygon(_header, new Color("752637ee"), [new(0, 20), new(1090, 20), new(993, 171), new(0, 171)]);
        Polygon(_header, new Color("ecba75"), [new(1076, 20), new(1090, 20), new(993, 171), new(979, 171)]);
        Polygon(_header, new Color("c89464"), [new(0, 173), new(983, 173), new(980, 177), new(0, 177)]);
        _grade = Text(_header, "Grade", 126, -3, 185, 184, 134, new Color("ffda80"));
        _grade.HorizontalAlignment = HorizontalAlignment.Center;
        _grade.Text = "S";
        _grade.AddThemeConstantOverride("outline_size", 12);
        _victory = Text(_header, "Victory", 340, 26, 635, 92, 72, new Color("fff2d6"));
        _result = Text(_header, "Result", 344, 111, 570, 48, 30, new Color("f4d3ab"));

        _nameplate = Box(_design, "Nameplate", 961, 746, 464, 106);
        Polygon(_nameplate, new Color("542630f5"), [new(22, 0), new(464, 0), new(436, 106), new(0, 106)]);
        Polygon(_nameplate, new Color("ecba75"), [new(22, 0), new(464, 0), new(463, 4), new(21, 4)]);
        _name = Text(_nameplate, "CharacterName", 37, 8, 380, 53, 44, new Color("fff2d6"));
        _skin = Text(_nameplate, "SkinName", 39, 62, 376, 34, 24, new Color("f4d3ab"));
    }

    public void UpdateText(Font font, string victory, string result, string character, string skin)
    {
        Fit(_victory, victory, font, 72, 30);
        Fit(_result, result, font, 30, 18);
        Fit(_name, character, font, 44, 24);
        Fit(_skin, skin, font, 24, 15);
    }

    public void Layout(Vector2 size, float safeTop)
    {
        float top = Mathf.Clamp(safeTop, 0, size.Y * 0.45f);
        Unit = Mathf.Max(0.001f, Mathf.Min(size.X / DesignSize.X, (size.Y - top) / DesignSize.Y));
        Origin = new((size.X - DesignSize.X * Unit) * 0.5f,
            top + (size.Y - top - DesignSize.Y * Unit) * 0.5f);
        _design.Position = Origin;
        _design.Scale = Vector2.One * Unit;
    }

    public void PlayEntrance()
    {
        FinishEntrance();
        _entrance = Root.CreateTween().SetParallel();
        Reveal(_header, new Vector2(-60, 0), 0, 0.36);
        Reveal(_portrait, new Vector2(74, 0), 0.08, 0.55);
        Reveal(_nameplate, new Vector2(40, 0), 0.34, 0.36);
    }

    private void Reveal(Control item, Vector2 offset, double delay, double duration)
    {
        Vector2 target = item.Position;
        item.Position += offset;
        item.Modulate = Colors.Transparent;
        _entrance!.TweenProperty(item, "position", target, duration).SetDelay(delay)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _entrance.TweenProperty(item, "modulate", Colors.White, duration).SetDelay(delay);
    }

    public void FinishEntrance()
    {
        _entrance?.Kill();
        _header.Position = Vector2.Zero;
        _portrait.Position = new(925, 30);
        _nameplate.Position = new(961, 746);
        _header.Modulate = _portrait.Modulate = _nameplate.Modulate = Colors.White;
    }

    private static Control Box(Control parent, string name, float x, float y, float w, float h)
    {
        var node = new Control { Name = name, MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new(x, y), Size = new(w, h) };
        parent.AddChild(node);
        return node;
    }

    private static void Polygon(Control parent, Color color, Vector2[] points) =>
        parent.AddChild(new Polygon2D { Color = color, Polygon = points });

    private static Label Text(Control parent, string name, float x, float y, float w, float h, int size, Color color)
    {
        var label = new Label { Name = name, Position = new(x, y), Size = new(w, h),
            MouseFilter = Control.MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color("32151d"));
        label.AddThemeConstantOverride("outline_size", 5);
        label.AddThemeFontSizeOverride("font_size", size);
        parent.AddChild(label);
        return label;
    }

    private static void Fit(Label label, string text, Font font, int size, int minimum)
    {
        label.Text = text;
        label.AddThemeFontOverride("font", font);
        while (size > minimum && font.GetStringSize(text, fontSize: size).X > label.Size.X - 12)
            size--;
        label.AddThemeFontSizeOverride("font_size", size);
    }
}
