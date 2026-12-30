using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.GameOverScreen;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Workshop;
using STS2RitsuLib;
using STS2RitsuLib.Scaffolding.Godot.NodeAttachments;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

[GlobalClass]
public partial class NNagatoWorkshopVoteButton : NButton
{
    private const string ScenePath = "res://NagatoSpire2/scenes/ui/nagato_workshop_vote_button.tscn";
    private const string TitleKey = "NAGATO_SPIRE2_WORKSHOP_VOTE.title";
    private readonly IWorkshopVoteClient _client = new SteamWorkshopVoteClient();
    private WorkshopVoteSession _session = null!;
    private NGameOverScreen _screen = null!;
    private Control _mainMenu = null!;
    private Control _leaderboardButton = null!;
    private Control _leaderboard = null!;
    private TextureRect _background = null!;
    private double _accountPoll;

    public static void Register()
    {
        if (!MainFile.EnableWorkshopVote)
            return;

        RitsuLibFramework.GetNodeAttachmentRegistry(MainFile.ModId)
            .RegisterReadyChildFromScene<NGameOverScreen, NNagatoWorkshopVoteButton>(
                "workshop-vote", ScenePath, (screen, button) => button._screen = screen,
                new NodeAttachmentOptions
                {
                    Name = nameof(NNagatoWorkshopVoteButton),
                    AttachParentSelector = screen => screen.GetNode<Control>("%Ui"),
                    DuplicatePolicy = NodeAttachmentDuplicatePolicy.SkipIfExistingByName
                });
    }

    public override void _Ready()
    {
        SetProcess(false);
        var run = RunManager.Instance.DebugOnlyGetState();
        if (run == null || LocalContext.GetMe(run)?.Character is not NagatoCharacter ||
            !(RunManager.Instance.History?.Win ?? run.CurrentRoom?.IsVictoryRoom ?? false))
        {
            QueueFree();
            return;
        }

        _mainMenu = _screen.GetNode<Control>("%MainMenuButton");
        _leaderboardButton = _screen.GetNode<Control>("%LeaderboardButton");
        _leaderboard = _screen.GetNode<Control>("%DailyRunLeaderboard");
        _background = GetNode<TextureRect>("Background");
        _session = new WorkshopVoteSession(_client, message => MainFile.Logger.Warn(message));
        _session.Changed += RefreshVisibility;
        _mainMenu.VisibilityChanged += OnSummaryChanged;
        _leaderboardButton.VisibilityChanged += OnSummaryChanged;
        _leaderboard.VisibilityChanged += OnSummaryChanged;
        ConnectSignals();
        Connect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(OnReleased));
        OnSummaryChanged();
    }

    private bool OnSummary => !_leaderboard.Visible &&
        (_mainMenu.IsVisibleInTree() || _leaderboardButton.IsVisibleInTree());

    private void OnSummaryChanged()
    {
        SetProcess(OnSummary);
        if (OnSummary && _session.State == WorkshopVoteState.Unknown)
            _ = TaskHelper.RunSafely(_session.RefreshAsync());
        RefreshVisibility();
    }

    public override void _Process(double delta)
    {
        _accountPoll += delta;
        if (_accountPoll < 1d)
            return;
        _accountPoll = 0d;

        bool available = _client.TryGetCurrentUser(out ulong userId);
        if (userId == _session.UserId)
            return;
        _session.Reset();
        if (available)
            _ = TaskHelper.RunSafely(_session.RefreshAsync());
    }

    public override void _ExitTree()
    {
        if (_session != null)
        {
            _mainMenu.VisibilityChanged -= OnSummaryChanged;
            _leaderboardButton.VisibilityChanged -= OnSummaryChanged;
            _leaderboard.VisibilityChanged -= OnSummaryChanged;
            _session.Changed -= RefreshVisibility;
            _session.Reset();
            NHoverTipSet.Remove(this);
        }
        base._ExitTree();
    }

    private void RefreshVisibility()
    {
        if (!IsInsideTree())
            return;
        Visible = OnSummary && _session.State is WorkshopVoteState.Available or WorkshopVoteState.Submitting;
        SetEnabled(Visible && _session.State == WorkshopVoteState.Available);
        if (!Visible)
            NHoverTipSet.Remove(this);
    }

    private void OnReleased(NClickableControl button)
    {
        if (IsEnabled && IsVisibleInTree() && OnSummary && NModalContainer.Instance?.OpenModal == null &&
            _session.State == WorkshopVoteState.Available)
            _ = TaskHelper.RunSafely(_session.VoteUpAsync(_session.UserId));
    }

    protected override void OnFocus()
    {
        base.OnFocus();
        Scale = Vector2.One * 1.06f;
        _background.SelfModulate = StsColors.gold;
        NHoverTipSet.Remove(this);
        var hoverTip = new HoverTip(new LocString("static_hover_tips", TitleKey)) { ShouldOverrideTextOverflow = true };
        var hoverTipSet = NHoverTipSet.CreateAndShow(this, hoverTip, HoverTipAlignment.Right);
        if (hoverTipSet == null)
            return;
        var container = hoverTipSet.GetNodeOrNull<VFlowContainer>("textHoverTipContainer");
        if (container == null)
            return;
        foreach (var tip in container.GetChildren().OfType<Control>())
        {
            var description = tip.GetNodeOrNull<RichTextLabel>("%Description");
            if (description == null)
                continue;
            description.CustomMinimumSize = Vector2.Zero;
            description.ResetSize();
            tip.ResetSize();
        }
        container.ResetSize();
        hoverTipSet.SetAlignment(this, HoverTipAlignment.Right);
        hoverTipSet.SetFollowOwner();
    }

    protected override void OnUnfocus()
    {
        Scale = Vector2.One;
        if (GodotObject.IsInstanceValid(_background))
            _background.SelfModulate = Colors.White;
        NHoverTipSet.Remove(this);
    }

    protected override void OnPress()
    {
        base.OnPress();
        Scale = Vector2.One * 0.95f;
    }

    protected override void OnRelease() => Scale = IsFocused ? Vector2.One * 1.06f : Vector2.One;
    protected override void OnEnable() { base.OnEnable(); Modulate = Colors.White; }
    protected override void OnDisable() { base.OnDisable(); Modulate = new Color(0.65f, 0.65f, 0.65f); }
}
