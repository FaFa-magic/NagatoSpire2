using Godot;
using HarmonyLib;
using NagatoSpire2.NagatoSpire2Code.Audio;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Configs;
using NagatoSpire2.NagatoSpire2Code.Nodes;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
#if !STS2_111
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;
using NagatoSpire2.NagatoSpire2Code.Patches;
#endif
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;
using STS2RitsuLib.Patching.Models;
using System.Runtime.CompilerServices;

#if STS2_111
namespace NagatoSpire2.NagatoSpire2Code.Patches;
#else
namespace NagatoSpire2.NagatoSpire2Code.ModernPatches;
#endif

internal static class NagatoSkinSelectPanelController
{
	private const string ScenePath = "res://NagatoSpire2/scenes/ui/nagato_skin_select_panel.tscn";
	private const string PanelName = "NagatoSkinSelectPanel";
	private static readonly ConditionalWeakTable<Control, object> ObservedScreens = new();
	private static Control? _audioOwnerScreen;

	internal static void BeginSelection(Control screen)
	{
		NagatoAudio.StopCharacterSelectVoice();
		_audioOwnerScreen = screen;
		ObservedScreens.GetValue(screen, static observed =>
		{
			observed.VisibilityChanged += () =>
			{
				if (!observed.IsVisibleInTree())
					StopVoice(observed);
			};
			observed.TreeExiting += () =>
			{
				if (ReferenceEquals(_audioOwnerScreen, observed))
				{
					StopVoice(observed);
					_audioOwnerScreen = null;
				}
			};
			return new object();
		});
	}

	internal static void StopVoice(Control screen)
	{
		if (ReferenceEquals(_audioOwnerScreen, screen))
			NagatoAudio.StopCharacterSelectVoice();
	}

	internal static void Refresh(Control screen) =>
		Refresh(screen, ((ICharacterSelectButtonDelegate)screen).Lobby);

	internal static void Refresh(Control screen, StartRunLobby? lobby)
	{
		Control? parent = GetPanelParent(screen);
		if (lobby is null || parent is null)
			return;

		var player = lobby.LocalPlayer;
		var panel = parent.GetNodeOrNull<NagatoSkinSelectPanel>(PanelName);
		if (screen.GetNodeOrNull<Control>("InfoPanel") is { } infoPanel)
			NagatoCharacterInfoPanelChrome.Update(infoPanel, player.character is NagatoCharacter);
		if (player.character is not NagatoCharacter nagatoSkin)
		{
			panel?.Hide();
			return;
		}

		if (panel is null)
		{
			var scene = ResourceLoader.Load<PackedScene>(ScenePath);
			if (scene is null)
				return;

			panel = scene.Instantiate<NagatoSkinSelectPanel>(PackedScene.GenEditState.Disabled);
			parent.AddChildSafely(panel);
#if !STS2_111
			if (screen is NDreadScreen)
			{
				// Dread has no InfoPanel. Match the standard panel's center relative to the screen.
				panel.SetScreenLayout(new Vector2(0.5f, 0.5f), centerOffset: new Vector2(613f, 22f));
			}
			else
#endif
			if (screen is not (NCustomRunScreen or NDailyRunScreen))
				panel.Position = new Vector2(400f, 0f);
		}

		if (screen is NDailyRunScreen)
			panel.SetCompactScreenLayout(new Vector2(0.5f, 0.5f), new Vector2(10f, -90f), 0.5f);
		else if (screen is NCustomRunScreen)
		{
			bool multiplayer = lobby.NetService.Type.IsMultiplayer();
			if (multiplayer)
				panel.SetCompactScreenLayout(Vector2.Zero, new Vector2(135f, 365f), 0.5f, narrow: true);
			else if (screen.GetNodeOrNull<Control>("%SeedInput") is { } seedInput)
				panel.PlaceAboveSeed(seedInput);
		}

		panel.SetInteractable(!player.isReady);
		panel.ShowAndSync(lobby, nagatoSkin);
	}

	internal static void Hide(Control screen)
	{
		GetPanelParent(screen)?.GetNodeOrNull<NagatoSkinSelectPanel>(PanelName)?.Hide();
		if (screen.GetNodeOrNull<Control>("InfoPanel") is { } infoPanel)
			NagatoCharacterInfoPanelChrome.Update(infoPanel, false);
	}

	internal static void SetInteractable(Control screen, bool interactable)
	{
		GetPanelParent(screen)?.GetNodeOrNull<NagatoSkinSelectPanel>(PanelName)?.SetInteractable(interactable);
		if (screen is NCharacterSelectScreen standard)
			NNagatoWorkshopVoteButton.ForSelection(standard)?.SetInteractable(interactable);
	}

	private static Control? GetPanelParent(Control screen) => screen switch
	{
#if !STS2_111
		NDreadScreen => screen,
#endif
		NDailyRunScreen => screen,
		NCustomRunScreen => screen.GetNodeOrNull<Control>("LeftContainer"),
		_ => screen.GetNodeOrNull<Control>("InfoPanel")
	};
}

public sealed class NagatoSkinSelectPatch : IPatchMethod
{
	[ThreadStatic]
	private static StartRunLobby? _selectionLobby;

	internal static StartRunLobby? SelectionLobby => _selectionLobby;

	public static string PatchId => "nagato_skin_select_panel";
	public static string Description => "Show the Nagato Spine skin selector";
	public static bool IsCritical => false;

	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter)),
#if !STS2_111
		new(typeof(NBlitzScreen), nameof(NBlitzScreen.SelectCharacter), [typeof(NCharacterSelectButton)]),
		new(typeof(NDreadScreen), nameof(NDreadScreen.SelectCharacter), [typeof(NCharacterSelectButton)]),
#endif
		new(typeof(NCustomRunScreen), nameof(NCustomRunScreen.SelectCharacter))
	];

	[HarmonyPostfix]
	public static void Postfix(Control __instance, NCharacterSelectButton charSelectButton)
	{
		if (__instance is NCharacterSelectScreen standard)
		{
			bool isNagato = !charSelectButton.IsRandom && !charSelectButton.IsLocked &&
				charSelectButton.Character is NagatoCharacter;
			NNagatoCharacterSelectDiamondCounter.Update(standard, isNagato);
			NNagatoWorkshopVoteButton.ForSelection(standard)?.SetCharacterSelected(isNagato);
			NagatoBackyardController.Update(standard, isNagato);
		}
#if !STS2_111
		if (__instance is NDreadScreen)
			return;
#endif

		if (!charSelectButton.IsRandom && !charSelectButton.IsLocked && charSelectButton.Character is NagatoCharacter)
			NagatoSkinSelectPanelController.Refresh(__instance);
		else
			NagatoSkinSelectPanelController.Hide(__instance);
	}

	[HarmonyPrefix]
	public static void Prefix(Control __instance, NCharacterSelectButton charSelectButton, out StartRunLobby? __state)
	{
		__state = _selectionLobby;
		NagatoSkinSelectPanelController.BeginSelection(__instance);
		_selectionLobby = charSelectButton.IsLocked ? null : ((ICharacterSelectButtonDelegate)__instance).Lobby;
	}

	[HarmonyFinalizer]
	public static void Finalizer(StartRunLobby? __state) => _selectionLobby = __state;
}

public sealed class NagatoRestorePreferredSkinPatch : IPatchMethod
{
	public static string PatchId => "nagato_restore_preferred_skin";
	public static string Description => "Select the locally saved Nagato outfit through the normal lobby character message";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
#if STS2_111
		[new(typeof(StartRunLobby), nameof(StartRunLobby.SetLocalCharacter), [typeof(CharacterModel)])];
#else
		[new(typeof(StartRunLobby), nameof(StartRunLobby.SetLocalCharacter), [typeof(CharacterModel), typeof(bool)])];
#endif

	[HarmonyPrefix]
	public static void Prefix(StartRunLobby __instance, ref CharacterModel character)
	{
		if (ReferenceEquals(__instance, NagatoDailySkinSetupPatch.SetupLobby))
		{
			character = NagatoDailySkinSetupPatch.ResolveSkin(character, __instance.LocalPlayer.character);
			return;
		}
		if (ReferenceEquals(__instance, NagatoSkinSelectPatch.SelectionLobby) &&
			character is NagatoCharacter { CurrentSkin: NagatoSkin.Default } nagato)
		{
			character = NagatoSkinSelectPanel.ResolvePreferredSkin(NagatoConfigPage.LastPlayedSkinBinding.Read(), nagato);
		}
	}
}

public sealed class NagatoSavePreferredSkinPatch : IPatchMethod
{
	private static readonly Type[] BeginRunParameters =
		[typeof(string), typeof(List<ActModel>), typeof(IReadOnlyList<ModifierModel>)];

	public static string PatchId => "nagato_save_preferred_skin";
	public static string Description => "Remember the local player's chosen Nagato outfit when the lobby starts a run";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.BeginRun), BeginRunParameters),
#if !STS2_111
		new(typeof(NBlitzScreen), nameof(NBlitzScreen.BeginRun), BeginRunParameters),
		new(typeof(NDreadScreen), nameof(NDreadScreen.BeginRun), BeginRunParameters),
#endif
		new(typeof(NCustomRunScreen), nameof(NCustomRunScreen.BeginRun), BeginRunParameters)
	];

	[HarmonyPrefix]
	public static void Prefix(ICharacterSelectButtonDelegate __instance, NCharacterSelectButton? ____selectedButton)
		=> RememberSkin(____selectedButton?.Character, __instance.Lobby.LocalPlayer.character);

	internal static void RememberSkin(CharacterModel? selected, CharacterModel? localCharacter)
	{
#if STS2_111
		if (selected is not NagatoCharacter ||
#else
		if (selected is not (NagatoCharacter or RotatingCharacter) ||
#endif
			localCharacter is not NagatoCharacter nagato ||
			NagatoConfigPage.LastPlayedSkinBinding.Read() == nagato.CurrentSkin)
			return;

		NagatoConfigPage.LastPlayedSkinBinding.Write(nagato.CurrentSkin);
		NagatoConfigPage.LastPlayedSkinBinding.Save();
	}
}

public sealed class NagatoCharacterSelectVoicePatch : IPatchMethod
{
	public static string PatchId => "nagato_character_select_voice_lifecycle";
	public static string Description => "Keep Nagato's character-select voice stoppable across selection and transition";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(NAudioManager), nameof(NAudioManager.PlayOneShot),
			[typeof(string), typeof(Dictionary<string, float>), typeof(float)])
	];

	[HarmonyPrefix]
	[HarmonyPriority(Priority.First)]
	public static bool Prefix(string path, float volume)
	{
		if (path == NagatoAudio.CharacterTransitionEvent)
			NagatoAudio.StopCharacterSelectVoice();

		if (path != NagatoAudio.CharacterSelectEvent || TestMode.IsOn)
			return true;

		NagatoAudio.PlayCharacterSelectVoice(volume);
		return false;
	}
}

public sealed class NagatoSkinSelectEmbarkPatch : IPatchMethod
{
	public static string PatchId => "nagato_skin_select_panel_embark";
	public static string Description => "Stop the character-select voice on embark or when leaving the screen";
	public static bool IsCritical => false;

	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(NCharacterSelectScreen), "OnEmbarkPressed", null),
		new(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.OnSubmenuClosed), []),
#if !STS2_111
		new(typeof(NBlitzScreen), "OnEmbarkPressed", null),
		new(typeof(NBlitzScreen), nameof(NBlitzScreen.OnSubmenuClosed), []),
		new(typeof(NDreadScreen), "OnEmbarkPressed", null),
		new(typeof(NDreadScreen), nameof(NDreadScreen.OnSubmenuClosed), []),
#endif
		new(typeof(NCustomRunScreen), "OnEmbarkPressed", null),
		new(typeof(NCustomRunScreen), nameof(NCustomRunScreen.OnSubmenuClosed), []),
		new(typeof(NDailyRunScreen), "OnEmbarkPressed", null),
		new(typeof(NDailyRunScreen), nameof(NDailyRunScreen.OnSubmenuClosed), [])
	];

	[HarmonyPostfix]
	public static void Postfix(Control __instance) => NagatoSkinSelectPanelController.SetInteractable(__instance, false);

	[HarmonyPrefix]
	public static void Prefix(Control __instance) => NagatoSkinSelectPanelController.StopVoice(__instance);
}

public sealed class NagatoSkinSelectUnreadyPatch : IPatchMethod
{
	public static string PatchId => "nagato_skin_select_panel_unready";
	public static string Description => "Unlock the Nagato skin selector after unreadying";
	public static bool IsCritical => false;

	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(NCharacterSelectScreen), "OnUnreadyPressed", null),
#if !STS2_111
		new(typeof(NBlitzScreen), "OnUnreadyPressed", null),
		new(typeof(NDreadScreen), "OnUnreadyPressed", null),
#endif
		new(typeof(NCustomRunScreen), "OnUnreadyPressed", null),
		new(typeof(NDailyRunScreen), "OnUnreadyPressed", null)
	];

	[HarmonyPostfix]
	public static void Postfix(Control __instance) => NagatoSkinSelectPanelController.SetInteractable(__instance, true);
}

#if !STS2_111
public sealed class NagatoDreadSkinPanelPatch : IPatchMethod
{
	public static string PatchId => "nagato_dread_skin_panel";
	public static string Description => "Show the skin selector when the Dread selection resolves to Nagato";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(NDreadScreen), nameof(NDreadScreen.SelectCharacter), [typeof(NCharacterSelectButton)]),
		new(typeof(NDreadScreen), "SetSelectedCharacterVisuals", [typeof(CharacterModel)])
	];

	[HarmonyPostfix]
	public static void Postfix(
		NDreadScreen __instance,
		NCharacterSelectButton? ____selectedButton,
		CharacterModel? ____rotatingDisplayCharacterOverride,
		CharacterModel? ____rotatingCharacter)
	{
		if (____selectedButton is { IsLocked: false } button &&
			ResolveDisplayedCharacter(button.Character, ____rotatingDisplayCharacterOverride, ____rotatingCharacter)
				is NagatoCharacter)
		{
			NagatoSkinSelectPanelController.Refresh(__instance);
		}
		else
		{
			NagatoSkinSelectPanelController.Hide(__instance);
		}
	}

	internal static CharacterModel? ResolveDisplayedCharacter(
		CharacterModel selected, CharacterModel? rotationOverride, CharacterModel? rotatingCharacter) =>
		selected is RotatingCharacter ? rotationOverride ?? rotatingCharacter : selected;
}

public sealed class NagatoDreadRotationTogglePatch : IPatchMethod
{
	public static string PatchId => "nagato_dread_skin_panel_rotation_toggle";
	public static string Description => "Keep the selected Nagato outfit when the Dread rotation checkbox changes";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(NDreadScreen), nameof(NDreadScreen.BeginRotationTickboxChanged), [typeof(bool)])];

	[HarmonyPrefix]
	public static void Prefix(NDreadScreen __instance, bool beginRotation, NCharacterSelectButton? ____selectedButton)
	{
		if (____selectedButton?.Character is not NagatoCharacter)
			return;

		var lobby = __instance.Lobby;
		var player = lobby.LocalPlayer;
		// Update the official flag with the exact skin so the original skips its base-button selection.
		if (player.isRotatingDread != beginRotation && player.character is NagatoSkinVariant skin)
		{
			lobby.SetLocalCharacter(skin, beginRotation);
		}
	}
}

public sealed class NagatoDreadRotationIdPatch : IPatchMethod
{
	public static string PatchId => "nagato_dread_rotation_character_id";
	public static string Description => "Resolve saved Nagato outfits to the shared Dread rotation character";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(AscensionHelper), nameof(AscensionHelper.GetRotatingCharacterIdForStreak), [typeof(ModelId), typeof(int)])];

	[HarmonyPrefix]
	public static void Prefix(ref ModelId startingCharacter) =>
		startingCharacter = NagatoSharedProgression.GetProgressionId(startingCharacter);
}

public sealed class NagatoDreadSaveRotationPatch : IPatchMethod
{
	public static string PatchId => "nagato_dread_save_rotation_character";
	public static string Description => "Save the base Nagato identity as the Dread rotation starting character";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(NDreadScreen), "UpdateProgressForRotation", [typeof(CharacterModel)])];

	[HarmonyPrefix]
	public static void Prefix(ref CharacterModel embarkingCharacter)
	{
		if (embarkingCharacter is NagatoSkinVariant)
			embarkingCharacter = ModelDb.Character<NagatoCharacter>();
	}
}

public sealed class NagatoDreadPreferredCharacterPatch : IPatchMethod
{
	public static string PatchId => "nagato_dread_preferred_character";
	public static string Description => "Restore Dread focus to Nagato when saved preferences refer to an outfit";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(NDreadScreen), nameof(NDreadScreen.OnSubmenuOpened), [])];

	[HarmonyPrefix]
	public static void Prefix(NDreadScreen __instance)
	{
		NagatoSkinSelectPanelController.Hide(__instance);
		var progress = SaveManager.Instance.Progress;
		if (__instance.Lobby.NetService.Type == NetGameType.Singleplayer)
			progress.PreferredDreadCharacter = NagatoSharedProgression.GetProgressionId(progress.PreferredDreadCharacter);
		else
			progress.PreferredMultiplayerDreadCharacter = NagatoSharedProgression.GetProgressionId(progress.PreferredMultiplayerDreadCharacter);
	}
}

#endif
public sealed class NagatoSpecialModeRemoteSelectionPatch : IPatchMethod
{
	public static string PatchId => "nagato_special_mode_remote_skin_selection";
	public static string Description => "Show remote Nagato skin selections on the base Nagato lobby button";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
	[
#if !STS2_111
		new(typeof(NBlitzScreen), "RefreshButtonSelectionForPlayer", [typeof(StartRunLobbyPlayer)]),
		new(typeof(NBlitzScreen), nameof(NBlitzScreen.RemotePlayerDisconnected), [typeof(StartRunLobbyPlayer)]),
#endif
		new(typeof(NCharacterSelectScreen), "RefreshButtonSelectionForPlayer", [typeof(StartRunLobbyPlayer)]),
		new(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.RemotePlayerDisconnected), [typeof(StartRunLobbyPlayer)]),
#if !STS2_111
		new(typeof(NDreadScreen), "RefreshButtonSelectionForPlayer", [typeof(StartRunLobbyPlayer)]),
		new(typeof(NDreadScreen), nameof(NDreadScreen.RemotePlayerDisconnected), [typeof(StartRunLobbyPlayer)]),
#endif
		new(typeof(NCustomRunScreen), "RefreshButtonSelectionForPlayer", [typeof(StartRunLobbyPlayer)]),
		new(typeof(NCustomRunScreen), nameof(NCustomRunScreen.RemotePlayerDisconnected), [typeof(StartRunLobbyPlayer)])
	];

	[HarmonyPrefix]
	public static void Prefix(ref StartRunLobbyPlayer player)
	{
		// Only the button lookup uses the shared character. The lobby keeps the exact skin ID.
		if (player.character is NagatoSkinVariant)
			player.character = ModelDb.Character<NagatoCharacter>();
	}
}
