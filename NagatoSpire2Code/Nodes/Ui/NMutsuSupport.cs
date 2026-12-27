using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Encounters;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

public partial class NMutsuSupport : Control
{
    internal const string PortraitPath = "res://NagatoSpire2/images/ui/mutsu_support.png";
    private const string TextKey = "NAGATO_SPIRE2_MUTSU_SUPPORT";
    private static readonly Color Gold = new("ffdc95");
    private Texture2D _portrait = null!;
    private Font _font = null!;
    private string _title = "";
    private int _turns;
    private int _damage;
    private Tween? _pulse;

    internal static void Refresh(ShrineGuardElite encounter, ICombatState combat)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || !combat.IsLiveCombat() ||
            NCombatRoom.Instance?.Ui is not { } ui)
            return;

        var indicator = ui.GetNodeOrNull<NMutsuSupport>(nameof(NMutsuSupport));
        if (indicator == null)
        {
            indicator = new NMutsuSupport { Name = nameof(NMutsuSupport) };
            ui.AddChild(indicator);
        }
        indicator.SetValues(encounter.SupportCountdown, encounter.SupportDamage);
    }

    internal static void Dismiss(ICombatState combat)
    {
        if (combat.IsLiveCombat() && NCombatRoom.Instance?.Ui?.GetNodeOrNull<NMutsuSupport>(nameof(NMutsuSupport)) is { } indicator)
        {
            indicator.Hide();
            indicator.QueueFree();
        }
    }

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.TopRight);
        Size = new Vector2(264, 90);
        Position = new Vector2(GetParent<Control>().Size.X - Size.X - 22, 173);
        PivotOffset = new Vector2(Size.X, Size.Y * .5f);
        MouseFilter = MouseFilterEnum.Pass;
        _portrait = PreloadManager.Cache.GetTexture2D(PortraitPath);
        _font = FontManager.GetSubstituteFont(LocManager.Instance.Language, FontType.Bold)
            ?? ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres");
        _title = new LocString("static_hover_tips", TextKey + ".title").GetFormattedText();
        MouseEntered += ShowTip;
        MouseExited += HideTip;
    }

    private void SetValues(int turns, int damage)
    {
        if (_turns == turns && _damage == damage)
            return;

        _turns = turns;
        _damage = damage;
        _pulse?.Kill();
        Modulate = Colors.White;
        if (_turns == 1)
        {
            _pulse = CreateTween().SetLoops();
            _pulse.TweenProperty(this, "modulate", new Color(1.4f, 1.14f, 1f), .5);
            _pulse.TweenProperty(this, "modulate", Colors.White, .5);
        }
        QueueRedraw();
    }

    private void ShowTip()
    {
        var text = new LocString("static_hover_tips", TextKey + ".description");
        text.Add("Turns", _turns);
        text.Add("Damage", _damage);
        text.Add("Hits", ShrineGuardElite.SupportHits);
        var tip = new HoverTip(new LocString("static_hover_tips", TextKey + ".title"), text);
        NHoverTipSet.CreateAndShow(this, tip)?.SetGlobalPosition(GlobalPosition + new Vector2(-135, Size.Y + 8));
    }

    private void HideTip() => NHoverTipSet.Remove(this);

    public override void _ExitTree()
    {
        _pulse?.Kill();
        HideTip();
    }

    public override void _Draw()
    {
        var accent = _turns == 1 ? new Color("fa4938") : new Color("b73141");
        Vector2[] plate = [new(0, 14), new(14, 0), new(264, 0), new(264, 90), new(14, 90), new(0, 76), new(0, 14)];
        DrawSetTransform(new Vector2(-2, 4));
        DrawColoredPolygon(plate, new Color("160d22a6"));
        DrawSetTransform(Vector2.Zero);
        DrawColoredPolygon(plate, new Color("211b2af5"));
        DrawPolyline(plate, new Color("cb9857"), 2, true);
        DrawRect(new Rect2(12, 8, 74, 74), Gold);
        DrawTextureRect(_portrait, new Rect2(14, 10, 70, 70), false);
        int size = 21;
        while (size > 13 && _font.GetStringSize(_title, fontSize: size).X > 160)
            size--;
        DrawString(_font, new Vector2(91, 31), _title, HorizontalAlignment.Center, 165, size, Gold);
        DrawLine(new Vector2(96, 39), new Vector2(251, 39), new Color("916041"), 1);
        DrawString(_font, new Vector2(92, 70), $"{_damage} × {ShrineGuardElite.SupportHits}", HorizontalAlignment.Center, 90, 25, Colors.White);
        DrawCircle(new Vector2(228, 62), 19, accent);
        DrawArc(new Vector2(228, 62), 19, 0, Mathf.Tau, 48, Gold, 1.5f, true);
        DrawString(_font, new Vector2(208, 71), _turns.ToString(), HorizontalAlignment.Center, 40, 24, Colors.White);
        for (int i = 0; i < ShrineGuardElite.SupportInterval; i++)
            DrawRect(new Rect2(187, 74 - 11 * i, 12, 7), i < _turns ? Gold : new Color("513743"));
    }
}
