using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Combat;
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
    private static readonly Rect2 WavePlate = new(0, 104, 374, 44);
    private static readonly Color[] CountdownColors = [new("ff2938"), new("ff8938"), new("ffda71")];
    private Texture2D _portrait = null!;
    private Texture2D _strengthIcon = null!;
    private Font _font = null!;
    private string _title = "";
    private string _waveNotice = "";
    private int _wavesRemaining;
    private int _turns = ShrineGuardElite.SupportInterval;
    private int _strength;
    private Panel _glow = null!;
    private Tween? _pulse;
    private NIntent _intent = null!;

    private sealed class SalvoIntent(ShrineGuardElite encounter) : MultiAttackIntent(encounter.SupportDamage, ShrineGuardElite.SupportHits)
    {
        public override bool HasIntentTip => false;

        public override int GetTotalDamage(IEnumerable<Creature> targets, Creature owner) =>
            encounter.PreviewSupportDamage(owner) * Repeats;

        public override LocString GetIntentLabel(IEnumerable<Creature> targets, Creature owner)
        {
            var label = IntentLabelFormat;
            label.Add("Damage", encounter.PreviewSupportDamage(owner));
            label.Add("Repeat", Repeats);
            return label;
        }
    }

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

        if (indicator._wavesRemaining != encounter.WavesRemaining)
        {
            indicator._wavesRemaining = encounter.WavesRemaining;
            var notice = new LocString("gameplay_ui", "NAGATO_SHRINE_GUARD.wavesRemaining");
            notice.Add("Waves", encounter.WavesRemaining);
            indicator._waveNotice = notice.GetFormattedText();
        }
        else if (indicator._turns == encounter.SupportCountdown && indicator._strength == encounter.SupportStrength)
            return;

        var observer = LocalContext.GetMe(combat)?.Creature ?? combat.PlayerCreatures.First();
        indicator._intent.UpdateIntent(new SalvoIntent(encounter), combat.PlayerCreatures, observer);
        indicator.SetValues(encounter.SupportCountdown, encounter.SupportStrength);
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
        Size = new Vector2(374, 96);
        Position = new Vector2(GetParent<Control>().Size.X - Size.X - 26, 173);
        MouseFilter = MouseFilterEnum.Pass;
        _portrait = PreloadManager.Cache.GetTexture2D(PortraitPath);
        _strengthIcon = ModelDb.Power<StrengthPower>().Icon;
        _font = FontManager.GetSubstituteFont(LocManager.Instance.Language, FontType.Bold)
            ?? ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres");
        _title = new LocString("static_hover_tips", TextKey + ".title").GetFormattedText();

        _glow = new Panel
        {
            Size = Size,
            MouseFilter = MouseFilterEnum.Ignore,
            ShowBehindParent = true,
            Visible = false
        };
        var style = new StyleBoxFlat
        {
            BgColor = new Color("ff3026"),
            ShadowColor = new Color("ff1616"),
            ShadowSize = 26
        };
        style.SetExpandMarginAll(3);
        style.SetCornerRadiusAll(10);
        _glow.AddThemeStyleboxOverride("panel", style);
        AddChild(_glow);

        _intent = NIntent.Create(0f);
        _intent.Position = new Vector2(243, 20);
        _intent.Scale = Vector2.One * .93f;
        _intent.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_intent);
        MouseEntered += ShowTip;
        MouseExited += HideTip;
    }

    private void SetValues(int turns, int strength)
    {
        _turns = turns;
        _strength = strength;
        _pulse?.Kill();
        _glow.Visible = turns == 1;
        if (_glow.Visible)
        {
            _glow.Modulate = new Color(1, 1, 1, .2f);
            _pulse = _glow.CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine);
            _pulse.TweenProperty(_glow, "modulate:a", 1f, .36);
            _pulse.TweenProperty(_glow, "modulate:a", .2f, .36);
        }
        QueueRedraw();
    }

    private void ShowTip()
    {
        var text = new LocString("static_hover_tips", TextKey + ".description");
        text.Add("Turns", _turns);
        var tip = new HoverTip(new LocString("static_hover_tips", TextKey + ".title"), text);
        NHoverTipSet.CreateAndShow(this, tip)?.SetGlobalPosition(GetGlobalTransform() * new Vector2(-40, WavePlate.End.Y + 8));
    }

    private void HideTip() => NHoverTipSet.Remove(this);

    public override void _ExitTree()
    {
        _pulse?.Kill();
        HideTip();
    }

    public override void _Draw()
    {
        var accent = CountdownColors[_turns - 1];
        Vector2[] plate = [new(0, 14), new(14, 0), new(374, 0), new(374, 96), new(14, 96), new(0, 82), new(0, 14)];
        DrawSetTransform(new Vector2(-2, 4));
        DrawColoredPolygon(plate, new Color("160d22a6"));
        DrawSetTransform(Vector2.Zero);
        DrawColoredPolygon(plate, new Color("211b2af8"));
        DrawPolyline(plate, _turns == 1 ? new Color("ff946b") : new Color("cb9857"), 2, true);
        DrawRect(new Rect2(12, 9, 78, 78), Gold);
        DrawTextureRect(_portrait, new Rect2(14, 11, 74, 74), false);
        int size = 20;
        while (size > 13 && _font.GetStringSize(_title, fontSize: size).X > 142)
            size--;
        DrawString(_font, new Vector2(95, 33), _title, HorizontalAlignment.Center, 146, size, Gold);
        DrawLine(new Vector2(99, 43), new Vector2(237, 43), new Color("916041"), 1);
        DrawTextureRect(_strengthIcon, new Rect2(134, 49, 36, 36), false);
        DrawString(_font, new Vector2(177, 77), _strength.ToString(), HorizontalAlignment.Left, 60, 26, Colors.White);
        DrawLine(new Vector2(308, 14), new Vector2(308, 82), new Color("916041"), 1);
        var center = new Vector2(341, 44);
        DrawCircle(center, 23, accent.Darkened(.38f));
        DrawArc(center, 23, 0, Mathf.Tau, 48, accent, 2.5f, true);
        DrawString(_font, new Vector2(318, 54), _turns.ToString(), HorizontalAlignment.Center, 46, 28, Colors.White);
        for (int i = 0; i < ShrineGuardElite.SupportInterval; i++)
            DrawRect(new Rect2(321 + 14 * i, 76, 11, 5), i < _turns ? accent : new Color("513743"));

        DrawRect(WavePlate, new Color("211b2af8"));
        DrawRect(WavePlate, new Color("cb9857"), false, 2);
        const int width = 342;
        int fontSize = 23;
        while (fontSize > 14 && _font.GetStringSize(_waveNotice, fontSize: fontSize).X > width)
            fontSize--;
        float baseline = WavePlate.GetCenter().Y + (_font.GetAscent(fontSize) - _font.GetDescent(fontSize)) * .5f;
        DrawString(_font, new Vector2(16, baseline), _waveNotice, HorizontalAlignment.Center, width, fontSize, Gold);
    }
}
