using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NSevenStarsPanel : Control
{
    private static readonly Color Gold = new("ffdc90");
    private static readonly Color Ivory = new("fff7e5");
    private static readonly Color Bronze = new("a77749");
    private static readonly Color Lacquer = new("211525fa");
    private static readonly Vector2[] Frame = [
        new(1, 18), new(18, 1), new(492, 1), new(509, 18), new(509, 94),
        new(492, 111), new(18, 111), new(1, 94), new(1, 18)
    ];
    private static readonly Vector2[] Tablet = [
        new(-88, -21), new(-81, -28), new(81, -28), new(88, -21), new(88, 21),
        new(81, 28), new(-81, 28), new(-88, 21), new(-88, -21)
    ];

    private Font _font = null!;
    private string _title = "";
    private string _locked = "";
    private string _swap = "";
    private (int Index, string Name, string Hint) _current = (-1, "", ""), _following = (-1, "", "");
    private bool _mayReverse;
    private int _count;
    private int _threshold = 1;
    private float _turn;
    private Tween? _exchange;

    internal static void Refresh(NagatoBoss boss, SevenStarsPower? power)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || !boss.CombatState.IsLiveCombat() ||
            NCombatRoom.Instance?.Ui is not { } ui)
            return;

        var panel = ui.GetNodeOrNull<NSevenStarsPanel>(nameof(NSevenStarsPanel));
        if (power == null)
        {
            panel?.Hide();
            panel?.QueueFree();
            return;
        }
        if (panel == null)
        {
            panel = new NSevenStarsPanel { Name = nameof(NSevenStarsPanel) };
            ui.AddChild(panel);
        }
        panel.UpdateOrder(boss, power);
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Size = new Vector2(510, 112);
        SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop, LayoutPresetMode.KeepSize);
        Position += new Vector2(0, 170);
        _font = FontManager.GetSubstituteFont(LocManager.Instance.Language, FontType.Bold)
            ?? ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres");
        _title = new LocString("powers", "NAGATO_SPIRE2_POWER_SEVEN_STARS_POWER.title").GetFormattedText();
        _locked = new LocString("intents", "NAGATO_SPIRE2_SEVEN_STARS_LOCKED.title").GetFormattedText();
        _swap = new LocString("intents", "NAGATO_SPIRE2_SEVEN_STARS_SWAP.title").GetFormattedText();
    }

    private void UpdateOrder(NagatoBoss boss, SevenStarsPower power)
    {
        int first = boss.CurrentStar, next = boss.FollowingStar;
        if (first != _current.Index || next != _following.Index)
        {
            bool reversed = _mayReverse && first == _following.Index && next == _current.Index;
            _exchange?.Kill();
            _turn = reversed ? 1 : 0;
            if (reversed)
            {
                _exchange = CreateTween();
                _exchange.TweenMethod(Callable.From<float>(t =>
                {
                    _turn = t;
                    QueueRedraw();
                }), 1f, 0f, .38).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            }
            _current = (first, boss.StarTitle(first), boss.StarHint(first));
            _following = (next, boss.StarTitle(next), boss.StarHint(next));
        }
        _mayReverse = boss.MayReverse;
        _count = power.DisplayAmount;
        _threshold = Math.Max(1, power.Amount);
        QueueRedraw();
    }

    public override void _ExitTree() => _exchange?.Kill();

    public override void _Draw()
    {
        DrawSetTransform(new Vector2(0, 4));
        DrawColoredPolygon(Frame, new Color("10071bb0"));
        DrawSetTransform(Vector2.Zero);
        DrawColoredPolygon(Frame, Lacquer);
        DrawPolyline(Frame, new Color("dbaf6e"), 2, true);
        DrawSetTransform(new Vector2(5, 5), 0, new Vector2(500f / 510, 102f / 112));
        DrawPolyline(Frame, new Color("956543"), 1, true);
        DrawSetTransform(Vector2.Zero);
        DrawDial();
        DrawText(_title, new(218, 22), 214, 20, Gold);
        DrawLine(new(331, 22), new(372, 22), Bronze, 1, true);
        DrawColoredPolygon([new(346, 22), new(352, 18), new(358, 22), new(352, 26)], Gold);
        Color status = _mayReverse ? new Color("a2ffe2") : new Color("f7c6b7");
        DrawText(_mayReverse ? _swap : _locked, new(434, 22), 108, 17, status);

        float crossing = Mathf.Sin(Mathf.Pi * _turn);
        float offset = 101 * (1 - 2 * _turn);
        var axis = new Vector2(offset, 18 * crossing);
        var center = new Vector2(302, 70);
        DrawPolyline([new(296, 61), new(306, 70), new(296, 79)], Gold, 2.5f, true);
        DrawMove(center + axis, 1 - .48f * crossing, _following, false);
        DrawMove(center - axis, 1 - .48f * crossing, _current, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawDial()
    {
        var center = new Vector2(57, 56);
        Color ink = _count + 1 >= _threshold ? new Color("ff7665") : Gold;
        DrawCircle(center, 47, new Color("130f1b"), true, -1, true);
        DrawCircle(center, 36, new Color("671931"), true, -1, true);
        DrawArc(center, 47, 0, Mathf.Tau, 90, Bronze, 1, true);
        DrawArc(center, 36, 0, Mathf.Tau, 72, ink, 1, true);
        float step = Mathf.Tau / _threshold;
        for (int i = 0; i < _threshold; i++)
        {
            float start = step * i - Mathf.Pi / 2;
            DrawArc(center, 41.5f, start + .034f, start + step - .034f, 12,
                i < _count ? ink : new Color("62404a"), 5, true);
        }
        DrawText($"{_count}/{_threshold}", center, 65, 26, Ivory);
        for (int i = 0; i < 2; i++)
        {
            Vector2 flower = center + new Vector2(0, i == 0 ? -23 : 23);
            for (int petal = 0; petal < 5; petal++)
                DrawCircle(flower + Vector2.Up.Rotated(petal * Mathf.Tau / 5) * 3, 2, Gold, true, -1, true);
            DrawCircle(flower, 1.5f, Bronze, true, -1, true);
        }
    }

    private void DrawMove(Vector2 center, float scale, (int Index, string Name, string Hint) move, bool current)
    {
        DrawSetTransform(center, 0, Vector2.One * scale);
        DrawColoredPolygon(Tablet, current ? new Color("752036") : new Color("302539"));
        DrawPolyline(Tablet, current ? Gold : Bronze, 1.3f, true);
        DrawText(move.Name, new(0, -11), 162, 20, current ? Gold : new Color("e5c797"));
        DrawText(move.Hint, new(0, 12), 164, 18, Ivory);
    }

    private void DrawText(string text, Vector2 center, int width, int size, Color color)
    {
        while (size > 12 && _font.GetStringSize(text, fontSize: size).X > width)
            size--;
        var at = center + new Vector2(-width * .5f, (_font.GetAscent(size) - _font.GetDescent(size)) * .5f);
        DrawString(_font, at, text, HorizontalAlignment.Center, width, size, color);
    }
}
