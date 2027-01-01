using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using NagatoSpire2.NagatoSpire2Code.Audio;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

internal static class NagatoBackyardController
{
	private const string EntrancePath = "res://NagatoSpire2/scenes/ui/nagato_backyard_entrance.tscn";
	private const string RoomPath = "res://NagatoSpire2/scenes/ui/nagato_backyard.tscn";
	private static readonly ConditionalWeakTable<NCharacterSelectScreen, State> States = new();
	private static readonly ConditionalWeakTable<StartRunLobby, ReadyGuard> ReadyGuards = new();
	private static readonly MethodInfo Unready = AccessTools.Method(typeof(NCharacterSelectScreen), "OnUnreadyPressed");

	private sealed class ReadyGuard { public bool Browsing; }
	private sealed class State
	{
		public NNagatoBackyardEntrance? Entrance;
		public NNagatoBackyardScreen? Room;
		public StartRunLobby? Lobby;
		public Control? PreviousFocus;
		public bool Starting;
		public Control? Description;
		public Control.SizeFlags OriginalDescriptionFlags;
		public Vector2 OriginalDescriptionMinimum;
		public bool LayoutReserved;
		public readonly List<NClickableControl> EnabledControls = [];
		public readonly List<BaseButton> EnabledGodotButtons = [];
	}

	public static void Update(NCharacterSelectScreen screen, bool visible)
	{
		State state = States.GetValue(screen, static _ => new State());
		if (!ReferenceEquals(state.Lobby, screen.Lobby))
		{
			Close(screen, restoreControls: false);
			state.Lobby = screen.Lobby;
			state.Starting = false;
		}
		if (!visible)
		{
			ReserveEntranceSpace(screen, state, false);
			Close(screen);
			if (GodotObject.IsInstanceValid(state.Entrance))
				state.Entrance.Hide();
			return;
		}
		if (!GodotObject.IsInstanceValid(state.Entrance))
		{
			Control? infoPanel = screen.GetNodeOrNull<Control>("InfoPanel");
			if (infoPanel == null)
				return;
			PackedScene? scene = ResourceLoader.Load<PackedScene>(EntrancePath);
			if (scene == null)
				return;
			state.Entrance = scene.Instantiate<NNagatoBackyardEntrance>();
			state.Entrance.OpenRequested = () => Open(screen);
			// Follow the official panel's entrance tween and resolution anchors.
			infoPanel.AddChild(state.Entrance);
			screen.TreeExiting += () => Close(screen, restoreControls: false);
		}
		ReserveEntranceSpace(screen, state, true);
		state.Entrance!.Visible = !state.Starting;
	}

	private static void ReserveEntranceSpace(NCharacterSelectScreen screen, State state, bool reserve)
	{
		if (reserve && !state.LayoutReserved)
		{
			state.Description = screen.GetNodeOrNull<Control>("InfoPanel/VBoxContainer/DescriptionLabel");
			if (state.Description == null)
				return;
			state.OriginalDescriptionFlags = state.Description.SizeFlagsHorizontal;
			state.OriginalDescriptionMinimum = state.Description.CustomMinimumSize;
			// The official VBox is 575 px wide. Reserve its right-hand lane without
			// shrinking the font, relic description, name, or HP/gold/diamond row.
			state.Description.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
			state.Description.CustomMinimumSize = new Vector2(460, state.OriginalDescriptionMinimum.Y);
			state.LayoutReserved = true;
		}
		else if (!reserve && state.LayoutReserved)
		{
			if (GodotObject.IsInstanceValid(state.Description))
			{
				state.Description!.SizeFlagsHorizontal = state.OriginalDescriptionFlags;
				state.Description.CustomMinimumSize = state.OriginalDescriptionMinimum;
			}
			state.LayoutReserved = false;
		}
	}

	public static bool IsOpen(NCharacterSelectScreen screen) =>
		States.TryGetValue(screen, out State? state) && GodotObject.IsInstanceValid(state.Room);

	public static bool AllowReady(StartRunLobby lobby, bool ready) =>
		!ready || !ReadyGuards.TryGetValue(lobby, out ReadyGuard? guard) || !guard.Browsing;

	public static void Open(NCharacterSelectScreen screen)
	{
		if (!States.TryGetValue(screen, out State? state) || state.Starting || IsOpen(screen) ||
			!screen.IsVisibleInTree() || screen.Lobby?.LocalPlayer.character is not NagatoCharacter nagato ||
			screen.Lobby.IsAboutToBeginGame())
			return;
		PackedScene? scene = ResourceLoader.Load<PackedScene>(RoomPath);
		if (scene == null)
			return;
		NNagatoBackyardScreen room = scene.Instantiate<NNagatoBackyardScreen>();
		room.Skin = nagato.CurrentSkin;
		state.Lobby = screen.Lobby;
		ReadyGuards.GetValue(screen.Lobby, static _ => new ReadyGuard()).Browsing = true;
		state.PreviousFocus = screen.GetViewport().GuiGetFocusOwner();
		try
		{
			// Use the official unready flow so the network message AND lobby controls agree.
			// Do not push an NSubmenu: closing character select would disconnect its lobby.
			if (screen.Lobby.NetService.Type.IsMultiplayer())
				Unready.Invoke(screen, [null]);
			NagatoAudio.StopCharacterSelectVoice();
			NNagatoWorkshopVoteButton.ForSelection(screen)?.SetInteractable(false);
			foreach (Node node in screen.FindChildren("*", "", true, false))
			{
				if (node is NClickableControl clickable && clickable.IsEnabled)
				{
					state.EnabledControls.Add(clickable);
					clickable.Disable();
				}
				else if (node is BaseButton button && !button.Disabled)
				{
					state.EnabledGodotButtons.Add(button);
					button.Disabled = true;
				}
			}
			room.IsMultiplayer = screen.Lobby.NetService.Type.IsMultiplayer();
			room.CloseRequested = () => Close(screen);
			state.Room = room;
			screen.AddChild(room);
		}
		catch (Exception exception)
		{
			if (state.Room == null)
				room.QueueFree();
			Close(screen);
			GD.PushError($"[NagatoBackyard] Could not open the lounge: {exception}");
		}
	}

	public static void Close(NCharacterSelectScreen screen, bool restoreControls = true)
	{
		if (!States.TryGetValue(screen, out State? state))
			return;
		if (state.Lobby != null)
			ReadyGuards.Remove(state.Lobby);
		if (GodotObject.IsInstanceValid(state.Room))
		{
			state.Room!.CloseRequested = null;
			state.Room.Deactivate();
			state.Room.Hide();
			state.Room.QueueFree();
		}
		state.Room = null;
		bool restore = restoreControls && !state.Starting && screen.IsInsideTree() && !screen.IsQueuedForDeletion();
		if (restore)
		{
			foreach (NClickableControl button in state.EnabledControls)
				if (GodotObject.IsInstanceValid(button) && !button.IsQueuedForDeletion())
					button.Enable();
			foreach (BaseButton button in state.EnabledGodotButtons)
				if (GodotObject.IsInstanceValid(button) && !button.IsQueuedForDeletion())
					button.Disabled = false;
			NNagatoWorkshopVoteButton.ForSelection(screen)?.SetInteractable(true);
			if (GodotObject.IsInstanceValid(state.PreviousFocus) && state.PreviousFocus!.IsVisibleInTree())
				state.PreviousFocus.GrabFocus();
		}
		state.EnabledControls.Clear();
		state.EnabledGodotButtons.Clear();
		state.PreviousFocus = null;
		// Deliberately never restore isReady=true. Leaving the room still requires an explicit Ready click.
	}

	public static void Leaving(NCharacterSelectScreen screen)
	{
		if (States.TryGetValue(screen, out State? state))
		{
			state.Starting = true;
			if (GodotObject.IsInstanceValid(state.Entrance))
				state.Entrance!.Hide();
		}
		Close(screen, restoreControls: false);
	}
}

public sealed class NagatoBackyardReadyGuardPatch : IPatchMethod
{
	public static string PatchId => "nagato_backyard_lobby_unready";
	public static string Description => "Keep only the local browsing lobby unready while in Nagato's backyard";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() => [new(typeof(StartRunLobby), nameof(StartRunLobby.SetReady), [typeof(bool)])];
	[HarmonyPrefix]
	public static bool Prefix(StartRunLobby __instance, bool ready) => NagatoBackyardController.AllowReady(__instance, ready);
}

public sealed class NagatoBackyardEmbarkGuardPatch : IPatchMethod
{
	public static string PatchId => "nagato_backyard_embark_guard";
	public static string Description => "Do not embark underneath the backyard overlay";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() => [new(typeof(NCharacterSelectScreen), "OnEmbarkPressed", null)];
	[HarmonyPrefix]
	[HarmonyPriority(Priority.First)]
	public static bool Prefix(NCharacterSelectScreen __instance) => !NagatoBackyardController.IsOpen(__instance);
}

public sealed class NagatoBackyardLifecyclePatch : IPatchMethod
{
	public static string PatchId => "nagato_backyard_screen_lifecycle";
	public static string Description => "Dispose the local backyard when character select exits or starts a run";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.OnSubmenuClosed), []),
		 new(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.BeginRun), null)];
	[HarmonyPrefix]
	public static void Prefix(NCharacterSelectScreen __instance)
	{
		NNagatoWorkshopVoteButton.ForSelection(__instance)?.CloseSelection();
		NagatoBackyardController.Leaving(__instance);
	}
}
