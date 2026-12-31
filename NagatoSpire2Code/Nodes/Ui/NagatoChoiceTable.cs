using Godot;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>Presentation only; the stock selection screens retain ownership of every choice.</summary>
[GlobalClass]
public partial class NagatoChoiceTable : Control
{
    public const string ScenePath = "res://NagatoSpire2/scenes/ui/nagato_choice_table.tscn";
    public const string BackgroundPath = "res://NagatoSpire2/images/ui/choice/nagato_choice_table.png";
    private Control _design = null!;
    private Control? _focus;
    private Tween? _focusTween;
    private readonly List<Control> _seals = [];
    private int _count;
    private int _focusedIndex = -1;
    private float _optionY = 548f;
    private float _maxSpacing = 390f;
    private float _totalSpan = 1140f;

    public override void _Ready()
    {
        _design = GetNode<Control>("Design");
        _focus = GetNodeOrNull<Control>("Design/Focus");
        Resized += UpdateLayout;
        UpdateLayout();
    }

    public void Configure(int count, string title, string instruction, bool showOrdinals = true,
        float optionY = 548f, float maxSpacing = 390f, float totalSpan = 1140f)
    {
        _count = count;
        _optionY = optionY;
        _maxSpacing = maxSpacing;
        _totalSpan = totalSpan;
        GetNode<Label>("Design/Heading").Text = title;
        GetNode<Label>("Design/Instruction").Text = instruction;
        foreach (var seal in _seals)
            seal.QueueFree();
        _seals.Clear();
        if (!showOrdinals)
            return;
        for (int i = 0; i < count; i++)
        {
            var seal = new Control
            {
                Position = OptionPosition(count, i, _optionY, _maxSpacing, _totalSpan) + Vector2.Up * 265f,
                MouseFilter = MouseFilterEnum.Ignore
            };
            seal.Draw += () => DrawSeal(seal);
            _design.AddChild(seal);
            _seals.Add(seal);
            var label = new Label
            {
                Text = ((char)('A' + i)).ToString(),
                Position = new Vector2(-26f, -27f),
                Size = new Vector2(52f, 52f),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore
            };
            label.AddThemeColorOverride("font_color", new Color("fff0ca"));
            label.AddThemeColorOverride("font_shadow_color", new Color("420d22"));
            label.AddThemeConstantOverride("shadow_offset_y", 2);
            label.AddThemeFontSizeOverride("font_size", 29);
            seal.AddChild(label);
        }
    }

    private static void DrawSeal(Control seal)
    {
        var ink = new Color("862238");
        var gold = new Color("efbd72");
        var rim = new Color("70311e");
        var center = Vector2.Zero;
        foreach (int side in new[] { -1, 1 })
        {
            Vector2 axis = Vector2.Right * side;
            seal.DrawLine(axis * 24, axis * 100, ink, 2, true);
            seal.DrawLine(axis * 30 + Vector2.Down * 4, axis * 78 + Vector2.Down * 4, gold, 1.5f, true);
            var tip = axis * 101;
            seal.DrawColoredPolygon([tip + Vector2.Up * 4, tip + axis * 7, tip + Vector2.Down * 4, tip - axis * 7], ink);
            for (int i = 0; i < 5; i++)
                seal.DrawCircle(axis * 45 + Vector2.Up.Rotated(i * Mathf.Tau / 5) * 6, 4.1f, ink, true, -1, true);
            seal.DrawCircle(axis * 45, 3, gold, true, -1, true);
        }
        seal.DrawCircle(new Vector2(0, 3), 30, new Color("4a182940"), true, -1, true);
        seal.DrawCircle(center, 29, rim, true, -1, true);
        seal.DrawCircle(center, 27.5f, gold, true, -1, true);
        seal.DrawCircle(center, 25, ink, true, -1, true);
        seal.DrawArc(center, 22, 0, Mathf.Tau, 64, gold, 1, true);
        seal.DrawArc(center, 26, -2.7f, -.75f, 36, new Color("fff4c3"), 2, true);
    }

    public static Vector2 OptionPosition(int count, int index,
        float optionY = 548f, float maxSpacing = 390f, float totalSpan = 1140f) =>
        new(960f + (index - (count - 1) * 0.5f) * Math.Min(maxSpacing, totalSpan / Math.Max(1, count)), optionY);

    public Vector2 OptionGlobalPosition(int index) =>
        _design.GetGlobalTransform() * OptionPosition(_count, index, _optionY, _maxSpacing, _totalSpan);

    public float LayoutScale => Math.Min(Size.X / 1920f, Size.Y / 1080f);

    public bool ContainsPaperPoint(Vector2 globalPosition)
    {
        Vector2 point = _design.GetGlobalTransform().AffineInverse() * globalPosition;
        return new Rect2(240f, 235f, 1440f, 590f).HasPoint(point);
    }

    public void SetFocusedOption(int index)
    {
        if (_focusedIndex == index)
            return;
        _focusedIndex = index;
        if (_focus == null)
            return;
        _focusTween?.Kill();
        _focusTween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        for (int i = 0; i < _seals.Count; i++)
            _focusTween.TweenProperty(_seals[i], "scale", Vector2.One * (index == i ? 1.13f : 1f), .16);
        if (index >= 0 && index < _count)
        {
            _focus.Position = OptionPosition(_count, index, _optionY, _maxSpacing, _totalSpan) - _focus.Size * 0.5f;
            _focusTween.TweenProperty(_focus, "modulate:a", 1f, .14).From(.0f);
            _focusTween.TweenProperty(_focus, "scale", Vector2.One, .21).From(Vector2.One * .86f);
        }
        else
            _focusTween.TweenProperty(_focus, "modulate:a", 0f, 0.18);
    }

    private void UpdateLayout()
    {
        float scale = LayoutScale;
        _design.Scale = Vector2.One * scale;
        _design.Position = (Size - new Vector2(1920f, 1080f) * scale) * 0.5f;
    }
}
