using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Configs;
using STS2RitsuLib;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>Restyles the owner-specific terminal combat rewards without replacing the native screen.</summary>
public partial class NNagatoBattleRewards : Node
{
    private const string NodeName = "NagatoBattleRewardsController";
    private static readonly System.Reflection.FieldInfo? SetField = AccessTools.Field(typeof(NRewardsScreen), "_rewardsSet");
    private static readonly System.Reflection.FieldInfo? TerminalField = AccessTools.Field(typeof(NRewardsScreen), "_isTerminal");
    private static readonly System.Reflection.FieldInfo? ButtonTweenField = AccessTools.Field(typeof(NProceedButton), "_animTween");
    private NRewardsScreen _screen = null!;
    private NagatoCharacter _character = null!;
    private Control _rewards = null!;
    private NProceedButton _proceed = null!;
    private NagatoBattleRewardsView? _view;
    private LocManager? _locale;
    private NRelicInventory? _relics;
    private Control? _topBar;
    private bool _presented, _hasMatchingPortrait;

    public static void Register() => RitsuLibFramework.GetNodeAttachmentRegistry(MainFile.ModId)
        .RegisterReadyChild<NRewardsScreen, NNagatoBattleRewards>("battle-rewards",
            screen => new NNagatoBattleRewards { _screen = screen },
            new NodeAttachmentOptions
            {
                Name = NodeName,
                AddMode = NodeAttachmentAddMode.AddChildDirect,
                DuplicatePolicy = NodeAttachmentDuplicatePolicy.SkipIfExistingByName
            });

    public static NNagatoBattleRewards? Find(NRewardsScreen screen) =>
        screen.GetNodeOrNull<NNagatoBattleRewards>(NodeName) is { _view: not null } controller ? controller : null;

    internal static bool ShouldDecorate(bool enabled, bool testMode, bool terminal, bool combat, bool nagato) =>
        enabled && !testMode && terminal && combat && nagato;

    public override void _Ready()
    {
        var set = SetField?.GetValue(_screen) as RewardsSet;
        var character = set?.Player.Character as NagatoCharacter;
        if (!ShouldDecorate(
                character != null && NagatoConfigPage.CustomBattleRewardsBinding.Read(), TestMode.IsOn,
                TerminalField?.GetValue(_screen) is true, set?.Room is CombatRoom, character != null))
        {
            QueueFree();
            return;
        }
        if (!TryAttach(character!))
        {
            MainFile.Logger.Warn("[BattleRewards] Missing artwork or native nodes; keeping original rewards.");
            QueueFree();
        }
    }

    private bool TryAttach(NagatoCharacter character)
    {
        string path = NagatoBattleRewardsView.PortraitPath(character.CurrentSkin);
        var portrait = Texture(path);
        bool matching = portrait != null && (path != NagatoBattleRewardsView.DefaultPortrait || character.CurrentSkin == NagatoSkin.Default);
        portrait ??= Texture(NagatoBattleRewardsView.DefaultPortrait);
        string backgroundPath = NagatoBattleRewardsView.BackgroundForSkin(character.CurrentSkin);
        var backdrop = Texture(backgroundPath);
        bool shadeBackground = backdrop != null && backgroundPath != NagatoBattleRewardsView.BackgroundPath;
        if (backgroundPath != NagatoBattleRewardsView.BackgroundPath)
            backdrop ??= Texture(NagatoBattleRewardsView.BackgroundPath);
        var grade = Texture(NagatoBattleRewardsView.GradePath);
        var button = Texture(NagatoBattleRewardsView.ButtonPath);
        var outline = Texture(NagatoBattleRewardsView.OutlinePath);
        if (portrait == null || backdrop == null || grade == null || button == null || outline == null ||
            _screen.GetNodeOrNull<Control>("Rewards") is not { } rewards ||
            _screen.GetNodeOrNull<NProceedButton>("ProceedButton") is not { } proceed ||
            proceed.GetNodeOrNull<TextureRect>("Image") is not { } image ||
            image.GetNodeOrNull<Label>("Label") is not { } label ||
            image.GetNodeOrNull<TextureRect>("Outline") is not { } glow)
            return false;

        _character = character;
        _hasMatchingPortrait = matching;
        _rewards = rewards;
        _proceed = proceed;
        _view = new NagatoBattleRewardsView(backdrop, portrait, matching ? character.CurrentSkin : NagatoSkin.Default,
            grade, shadeBackground);
        _view.Root.Hide();
        _screen.AddChild(_view.Root);
        _screen.MoveChild(_view.Root, 0);
        _view.Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        image.Texture = button;
        image.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (image.GetNodeOrNull<TextureRect>("Shadow") is { } shadow) shadow.Texture = button;
        glow.Texture = outline;
        label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        label.AddThemeColorOverride("font_color", new Color("fff3ce"));
        label.AddThemeColorOverride("font_outline_color", new Color("4d1722"));
        label.AddThemeConstantOverride("outline_size", 4);

        _locale = LocManager.Instance;
        _locale?.SubscribeToLocaleChange(UpdateText);
        _screen.Resized += UpdateLayout;
        var ui = NRun.Instance?.GlobalUi;
        _relics = ui?.RelicInventory;
        _topBar = ui?.TopBar.GetNodeOrNull<Control>("BgImage");
        if (_relics != null)
        {
            _relics.RelicsChanged += QueueLayout;
            _relics.Resized += QueueLayout;
        }
        UpdateText();
        UpdateLayout();
        return true;
    }

    private static Texture2D? Texture(string path) =>
        ResourceLoader.Exists(path, "Texture2D") ? ResourceLoader.Load<Texture2D>(path) : null;

    private void UpdateText()
    {
        if (_view == null) return;
        string language = _locale?.Language ?? "eng";
        var font = FontManager.GetSubstituteFont(language, FontType.Bold)
            ?? ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres")
            ?? ThemeDB.FallbackFont;
        string title = _character.Title.GetFormattedText();
        string skin = _hasMatchingPortrait
            ? LocString.GetIfExists("characters", _character.Id.Entry + ".skinName")?.GetFormattedText() ?? ""
            : "";
        _view.UpdateText(font, Text("victory", "Victory"), Text("result", "Battle results"), title, skin);
    }

    private static string Text(string key, string fallback) =>
        LocString.GetIfExists("gameplay_ui", NagatoBattleRewardsView.LocPrefix + key)?.GetFormattedText() ?? fallback;

    private void QueueLayout() => Callable.From(() =>
    {
        if (GodotObject.IsInstanceValid(this) && IsInsideTree()) UpdateLayout();
    }).CallDeferred();

    private float SafeTop()
    {
        float unit = Mathf.Min(_screen.Size.X / 1920, _screen.Size.Y / 1080);
        float bottom = 168 * unit;
        var inverse = _screen.GetGlobalTransformWithCanvas().AffineInverse();
        if (GodotObject.IsInstanceValid(_topBar))
            bottom = Mathf.Max(bottom, (inverse * _topBar!.GetGlobalTransformWithCanvas() * new Vector2(0, _topBar.Size.Y)).Y);
        if (GodotObject.IsInstanceValid(_relics) && _relics!.GetParent() is CanvasItem parent &&
            _relics.GetChildCount() > 0 && _relics.GetChild(0) is Control firstRelic)
        {
            Vector2 firstRowBottom = _relics.GetDefaultPosition() + new Vector2(0, firstRelic.Position.Y + firstRelic.Size.Y);
            bottom = Mathf.Max(bottom, (inverse * parent.GetGlobalTransformWithCanvas() * firstRowBottom).Y);
        }
        return bottom + 12 * unit;
    }

    private void UpdateLayout()
    {
        if (_view == null) return;
        _view.Layout(_screen.Size, SafeTop());
        _rewards.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _rewards.Scale = Vector2.One * (_view.Unit * 0.96f);
        _rewards.Position = _view.Origin + NagatoBattleRewardsView.RewardsPosition * _view.Unit;
        // Let the original enable/disable tween finish its colors before retargeting on resize.
        if (ButtonTweenField?.GetValue(_proceed) is Tween tween && tween.IsValid() && tween.IsRunning())
            tween.CustomStep(2);
        _proceed.Position = ProceedPosition(!_proceed.IsEnabled);
    }

    public Vector2 ProceedPosition(bool hidden)
    {
        float unit = _view?.Unit ?? 1f;
        Vector2 position = _screen.Size - _proceed.Size - new Vector2(42, 27) * unit;
        return position + (hidden ? new Vector2(_proceed.Size.X + 100, 0) : Vector2.Zero);
    }

    public void ShowPresentation()
    {
        _view!.Root.Show();
        UpdateLayout();
    }

    public void AnimatePresentation(ref Tween? vanillaFade)
    {
        if (_screen.IsComplete)
        {
            _presented = true;
            _view!.FinishEntrance();
            return;
        }
        vanillaFade?.Kill();
        UpdateLayout();
        if (!_presented)
        {
            _presented = true;
            _view!.PlayEntrance();
            _rewards.Modulate = new Color(1, 1, 1, 0);
        }
        // Use the vanilla tween slot so completion and overlay transitions can cancel it.
        vanillaFade = _screen.CreateTween();
        vanillaFade.TweenProperty(_rewards, "modulate", Colors.White, 0.30).SetDelay(0.12);
    }

    public void HidePresentation()
    {
        _view!.FinishEntrance();
        _view.Root.Hide();
    }

    public override void _ExitTree()
    {
        if (_view == null) return;
        _locale?.UnsubscribeToLocaleChange(UpdateText);
        if (GodotObject.IsInstanceValid(_screen)) _screen.Resized -= UpdateLayout;
        if (GodotObject.IsInstanceValid(_relics))
        {
            _relics!.RelicsChanged -= QueueLayout;
            _relics.Resized -= QueueLayout;
        }
    }
}
