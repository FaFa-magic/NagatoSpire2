using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Monsters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NKamuiCrossfire : Control
{
    private const string Key = "NAGATO_SPIRE2_KAMUI_";
    private static readonly Color Gold = new("ffdf9b");
    private static readonly Color Vermilion = new("ff6170");
    private static readonly Color Jade = new("95ffe1");
    private static readonly Vector2[] Plate =
    [
        new(0, 56), new(29, 3), new(374, 3), new(388, 17), new(388, 95),
        new(374, 109), new(29, 109), new(0, 56)
    ];

    private Font _font = null!;
    private string _title = "";
    private string _hint = "";
    private int _crew;
    private int _total;
    private bool _hovered;
    private float _pulse;
    private Tween? _flash;

    internal static void Refresh(ICombatState combat, KamuiCrossfire? guns)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || !combat.IsLiveCombat() ||
            NCombatRoom.Instance?.Ui is not { } ui)
            return;

        var panel = ui.GetNodeOrNull<NKamuiCrossfire>(nameof(NKamuiCrossfire));
        if (guns == null)
        {
            panel?.QueueFree();
            return;
        }
        if (panel == null)
        {
            panel = new NKamuiCrossfire { Name = nameof(NKamuiCrossfire) };
            ui.AddChild(panel);
        }
        panel.UpdateOrder(guns);
    }

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.TopRight);
        Size = new Vector2(392f, 112f);
        Position = new Vector2(GetParent<Control>().Size.X - Size.X - 26f, 171f);
        MouseFilter = MouseFilterEnum.Pass;
        _font = FontManager.GetSubstituteFont(LocManager.Instance.Language, FontType.Bold)
            ?? ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres");
        MouseEntered += ShowTip;
        MouseExited += HideTip;
    }

    private void UpdateOrder(KamuiCrossfire guns)
    {
        string order = guns.Order.ToString().ToUpperInvariant();
        bool crewChanged = _crew != guns.Crew;
        _crew = guns.Crew;
        _title = new LocString("intents", Key + order + ".title").GetFormattedText();
        string hint = guns.Blocked == guns.Limit
            ? guns.Order == KamuiOrder.Eclipse ? "BROKEN" : "LIMIT"
            : _crew == 1 ? order + "_SOLO" : order;
        var text = new LocString("intents", Key + hint + ".hint");
        text.Add("Crew", _crew);
        text.Add("Progress", guns.Effort % _crew);
        text.Add("Attacks", guns.Attacks);
        text.Add("Skills", guns.Skills);
        _hint = text.GetFormattedText();

        if (_total < guns.Total)
        {
            _flash?.Kill();
            _flash = CreateTween();
            _flash.TweenMethod(Callable.From<float>(value =>
            {
                _pulse = value;
                QueueRedraw();
            }), 1f, 0f, 0.46).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        }
        _total = guns.Total;
        if (_hovered && crewChanged)
        {
            HideTip();
            ShowTip();
        }
        QueueRedraw();
    }

    private void ShowTip()
    {
        _hovered = true;
        var text = new LocString("intents", Key + "INTERCEPT.description");
        text.Add("Crew", _crew);
        var tip = new HoverTip(new LocString("intents", Key + "INTERCEPT.title"), text);
        NHoverTipSet.CreateAndShow(this, tip)?.SetGlobalPosition(GlobalPosition + new Vector2(-44f, Size.Y + 8f));
    }

    private void HideTip()
    {
        _hovered = false;
        NHoverTipSet.Remove(this);
    }

    public override void _ExitTree()
    {
        _flash?.Kill();
        HideTip();
    }

    public override void _Draw()
    {
        bool complete = _total == KamuiCrossfire.BreakThreshold;
        Color ink = complete ? Jade : Gold;
        DrawSetTransform(new Vector2(0f, 5f));
        DrawColoredPolygon(Plate, new Color("0a0317ac"));
        DrawSetTransform(Vector2.Zero);
        DrawColoredPolygon(Plate, new Color("1b1429f6"));
        DrawPolyline(Plate, new Color(ink, 0.7f + 0.3f * _pulse), 2f, true);
        DrawLine(new(31, 56), new(365, 56), new Color("935162"), 2f);
        DrawLine(new(37, 60), new(359, 60), new Color("492338"), 1f);
        DrawFitted(_title, new(22, 31), 274, 23, ink);
        DrawFitted($"{_total} / {KamuiCrossfire.BreakThreshold}", new(297, 31), 79, 24, ink);
        DrawFitted(_hint, new(30, 96), 344, 19, complete ? Jade : new Color("fff0eb"));
        for (int i = 0; i < KamuiCrossfire.BreakThreshold; i++)
        {
            bool sealedGun = i < _total;
            Color accent = sealedGun ? ink : Vermilion;
            float flash = i == _total - 1 ? _pulse : 0f;
            DrawSetTransform(new Vector2(48 + i * 42 + (i >= 4 ? 10 : 0), 56), 0, Vector2.One * (1f + flash * 0.23f));
            DrawCircle(Vector2.Zero, 17, new Color(accent, 0.10f + flash * 0.34f), true, -1f, true);
            Vector2[] gem = [new(-14, 0), new(0, -13), new(14, 0), new(0, 13), new(-14, 0)];
            DrawColoredPolygon(gem, sealedGun ? new Color("3c2438") : new Color("971b40"));
            DrawPolyline(gem, accent, 1.7f, true);
            if (sealedGun)
            {
                DrawLine(new(-6, 1), new(-2, 5), ink, 2.8f, true);
                DrawLine(new(-2, 5), new(6, -5), ink, 2.8f, true);
            }
            else
            {
                DrawColoredPolygon([new(-5, 0), new(0, -11), new(5, 0), new(0, 11)], accent);
                DrawLine(new(-6, 0), new(6, 0), Gold, 1.4f, true);
            }
        }
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawFitted(string text, Vector2 baseline, int width, int size, Color color)
    {
        while (size > 13 && _font.GetStringSize(text, fontSize: size).X > width)
            size--;
        DrawString(_font, baseline, text, HorizontalAlignment.Center, width, size, color);
    }
}
