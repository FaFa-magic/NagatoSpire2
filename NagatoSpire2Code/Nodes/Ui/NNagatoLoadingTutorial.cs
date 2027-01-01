using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Debug;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Configs;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

/// <summary>Local to the player. Never wait for a tutorial inside a synchronized combat action.</summary>
public partial class NNagatoLoadingTutorial : Control, IScreenContext
{
	private NNagatoLoadingPile _owner = null!;
	private Player _player = null!;
	private PlayerCombatState _state = null!;
	private readonly NagatoComicGuide _guide = new();
	private NBackButton _back = null!;

	public Control DefaultFocusedControl => _back;

	internal static bool ShouldOffer(Player player) =>
		player.Character is NagatoCharacter && !NonInteractiveMode.IsActive && LocalContext.IsMe(player) &&
		RunManager.Instance.NetService.Type != NetGameType.Replay && NagatoConfigPage.LoadingTutorialBinding.Read() &&
		ResourceLoader.Exists(NagatoComicGuide.ArtPath) && ResourceLoader.Exists(GuidePath);

	private static string GuidePath => NagatoComicGuide.PathFor(LocManager.Instance.Language);

	internal static bool TryOpen(NNagatoLoadingPile owner, Player player, PlayerCombatState state)
	{
		if (NModalContainer.Instance is not { OpenModal: null } modals ||
			NCombatRoom.Instance is not { } room || !ActiveScreenContext.Instance.IsCurrent(room) ||
			CombatManager.Instance.PlayerActionsDisabled || !NagatoLoadingInput.CanAct(player, state.TurnNumber) ||
			NPlayerHand.Instance is not { CurrentMode: NPlayerHand.Mode.Play, InCardPlay: false, IsInCardSelection: false } ||
			NRun.Instance?.GlobalUi.TargetManager.IsInSelection != false || Input.IsMouseButtonPressed(MouseButton.Left))
			return false;

		// Load only the selected language, and never block play with an empty modal.
		var art = ResourceLoader.Load<Texture2D>(NagatoComicGuide.ArtPath);
		var ink = ResourceLoader.Load<Texture2D>(GuidePath);
		if (art == null || ink == null || art.GetWidth() != ink.GetWidth() || art.GetHeight() != ink.GetHeight())
			return true;
		var tutorial = new NNagatoLoadingTutorial { _owner = owner, _player = player, _state = state };
		tutorial._guide.SetPoster(art, ink);
		modals.Add(tutorial);
		return true;
	}

	internal static void CloseFor(NNagatoLoadingPile owner)
	{
		if (NModalContainer.Instance?.OpenModal is NNagatoLoadingTutorial t && t._owner == owner)
			t.CloseIfOpen();
	}

	private void CloseIfOpen()
	{
#if STS2_111
		if (NModalContainer.Instance?.OpenModal == this)
			NModalContainer.Instance.Clear();
#else
		NModalContainer.Instance?.ClearIfOpen(this);
#endif
	}

	public override void _Ready()
	{
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		AddChild(_guide);
		Resized += LayoutGuide;
		LayoutGuide();

		_back = ResourceLoader.Load<PackedScene>("res://scenes/ui/back_button.tscn").Instantiate<NBackButton>();
		_back.FocusMode = FocusModeEnum.All;
		_back.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => GoBack()));
		AddChild(_back);
		_back.Enable();
	}

	private void LayoutGuide() => _guide.FitTo(Size);

	public override void _Process(double delta)
	{
		// A teammate can end combat while the guide is open. Keep it unread in that case.
		if (_player.PlayerCombatState != _state || _player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			CloseIfOpen();
	}

	public override void _Input(InputEvent input)
	{
		if (input is InputEventMouse || input.IsEcho() || !ActiveScreenContext.Instance.IsCurrent(this) ||
			NDevConsole.IsConsoleVisible)
			return;
		var key = input is InputEventKey { Pressed: true } pressed ? pressed.Keycode : Key.None;
		// The native back button handles Cancel, Escape and controller selection.
		if (input.IsActionPressed(MegaInput.confirm) || key is Key.Enter or Key.KpEnter or Key.Space)
			GoBack();
		else if (input.IsActionPressed(MegaInput.left) || key == Key.Left)
			_guide.Step(-1);
		else if (input.IsActionPressed(MegaInput.right) || key == Key.Right)
			_guide.Step(1);
		else
			return;
		GetViewport().SetInputAsHandled();
	}

	private void GoBack()
	{
		if (NModalContainer.Instance?.OpenModal != this)
			return;
		if (_guide.ReturnToOverview())
			return;
		_back.Disable();
		CloseIfOpen();
		var binding = NagatoConfigPage.LoadingTutorialBinding;
		binding.Write(false);
		binding.Save();
	}
}
