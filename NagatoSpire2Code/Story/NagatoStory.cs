using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.Timeline;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Timeline;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Patches;
using STS2RitsuLib.Data;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Patching.Core;
using STS2RitsuLib.Patching.Models;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Timeline.Scaffolding;
using STS2RitsuLib.Utils.Persistence;

namespace NagatoSpire2.NagatoSpire2Code.Story;

[RegisterStory]
public sealed class NagatoSakuraStory : ModStoryTemplate
{
	protected override string StoryKey => "nagato_sakura";
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(NagatoSakuraStory))]
[AutoTimelineSlotBeforeColumn(EpochEra.Prehistoria0)]
public sealed class NagatoArrivalEpoch : ModEpochTemplate
{
	public const string EpochId = "NAGATO_ARRIVAL_EPOCH";
	public override string Id => EpochId;
	public override string StoryId => "nagato_sakura";
	public override EpochAssetProfile AssetProfile => new(
		PackedPortraitPath: "res://NagatoSpire2/images/story/chapter01/epoch_small.png",
		BigPortraitPath: "res://NagatoSpire2/images/story/chapter01/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(NagatoSakuraStory), Order = 1)]
[AutoTimelineSlotInEpochColumn(typeof(NagatoArrivalEpoch))]
public sealed class NagatoCampfireEpoch : ModEpochTemplate
{
	public const string EpochId = "NAGATO_CAMPFIRE_EPOCH";
	public override string Id => EpochId;
	public override string StoryId => "nagato_sakura";
	public override EpochAssetProfile AssetProfile => new(
		PackedPortraitPath: "res://NagatoSpire2/images/story/chapter02/epoch_small.png",
		BigPortraitPath: "res://NagatoSpire2/images/story/chapter02/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(NagatoSakuraStory), Order = 2)]
[AutoTimelineSlotInEpochColumn(typeof(NagatoArrivalEpoch))]
public sealed class NagatoPactEpoch : ModEpochTemplate
{
	public const string EpochId = "NAGATO_PACT_EPOCH";
	public override string Id => EpochId;
	public override string StoryId => "nagato_sakura";
	public override EpochAssetProfile AssetProfile => new(
		PackedPortraitPath: "res://NagatoSpire2/images/story/chapter03/epoch_small.png",
		BigPortraitPath: "res://NagatoSpire2/images/story/chapter03/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(NagatoSakuraStory), Order = 3)]
[AutoTimelineSlotInEpochColumn(typeof(NagatoArrivalEpoch))]
public sealed class NagatoStormEpoch : ModEpochTemplate
{
	public const string EpochId = "NAGATO_STORM_EPOCH";
	public override string Id => EpochId;
	public override string StoryId => "nagato_sakura";
	public override EpochAssetProfile AssetProfile => new(
		PackedPortraitPath: "res://NagatoSpire2/images/story/chapter04/epoch_small.png",
		BigPortraitPath: "res://NagatoSpire2/images/story/chapter04/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(NagatoSakuraStory), Order = 4)]
[AutoTimelineSlotInEpochColumn(typeof(NagatoArrivalEpoch))]
public sealed class NagatoOathEpoch : ModEpochTemplate
{
	public const string EpochId = "NAGATO_OATH_EPOCH";
	public override string Id => EpochId;
	public override string StoryId => "nagato_sakura";
	public override EpochAssetProfile AssetProfile => new(
		PackedPortraitPath: "res://NagatoSpire2/images/story/chapter05/epoch_small.png",
		BigPortraitPath: "res://NagatoSpire2/images/story/chapter05/epoch_big.jpg");
}

public sealed class NagatoStoryProgressData
{
	public int SeenStoryUnlockCount { get; set; }
	public List<string> RevealedEpochIds { get; set; } = [];
	public int MaxUnlockedCount { get; set; }
	public int? LastObservedStatsWins { get; set; }
}

public static class NagatoStoryRegistration
{
	public static void Register(ModPatcher patcher)
	{
		NagatoStoryProgress.RegisterStore();
		patcher.RegisterPatch<NagatoStorySlotPatch>();
		patcher.RegisterPatch<NagatoStorySlotStatePatch>();
		patcher.RegisterPatch<NagatoStoryTimelineScrollPatch>();
		patcher.RegisterPatch<NagatoStoryRevealEpochPatch>();
		patcher.RegisterPatch<NagatoStoryMainMenuDotPatch>();
		patcher.RegisterPatch<NagatoStoryEpochRevealedPatch>();
		patcher.RegisterPatch<NagatoStoryChapterNavigationPatch>();
		patcher.RegisterPatch<NagatoStoryInspectPatch>();
	}
}

internal static class NagatoStoryProgress
{
	private const string DataKey = "NagatoStoryProgress";
	private static bool _storeRegistered;
	private static readonly System.Reflection.FieldInfo? ProgressEpochsField =
		AccessTools.Field(typeof(ProgressState), "_epochs");

	private static readonly ModSettingsValueBinding<NagatoStoryProgressData, List<string>> RevealedEpochIdsBinding = new(
		MainFile.ModId, DataKey, SaveScope.Profile,
		static s => s.RevealedEpochIds,
		static (s, v) => s.RevealedEpochIds = v);

	private static readonly ModSettingsValueBinding<NagatoStoryProgressData, int> SeenStoryUnlockCountBinding = new(
		MainFile.ModId, DataKey, SaveScope.Profile,
		static s => s.SeenStoryUnlockCount,
		static (s, v) => s.SeenStoryUnlockCount = v);

	private static readonly ModSettingsValueBinding<NagatoStoryProgressData, int> MaxUnlockedCountBinding = new(
		MainFile.ModId, DataKey, SaveScope.Profile,
		static s => s.MaxUnlockedCount,
		static (s, v) => s.MaxUnlockedCount = v);

	private static readonly ModSettingsValueBinding<NagatoStoryProgressData, int?> LastObservedStatsWinsBinding = new(
		MainFile.ModId, DataKey, SaveScope.Profile,
		static s => s.LastObservedStatsWins,
		static (s, v) => s.LastObservedStatsWins = v);

	public static void CleanupLegacyVanillaEpochs()
	{
		var saveManager = SaveManager.Instance;
		var progress = saveManager?.Progress;
		if (progress == null) return;
		if (ProgressEpochsField?.GetValue(progress) is not List<SerializableEpoch> epochs) return;
		int removed = epochs.RemoveAll(e => NagatoStoryView.AllEpochIds.Contains(e.Id));
		if (removed > 0)
		{
			saveManager!.SaveProgressFile();
		}
	}

	public static void RegisterStore()
	{
		if (_storeRegistered) return;
		_storeRegistered = true;
		ModDataStore.For(MainFile.ModId).Register<NagatoStoryProgressData>(
			key: DataKey,
			fileName: "story_progress.json",
			scope: SaveScope.Profile,
			defaultFactory: () => new NagatoStoryProgressData(),
			autoCreateIfMissing: true);
	}

	public static int GetNagatoWins()
	{
		var progress = SaveManager.Instance?.Progress;
		if (progress == null) return 0;
		var nagatoId = ModelDb.Character<NagatoCharacter>().Id;
		var stats = progress.GetStatsForCharacter(nagatoId);
		if (stats == null) return 0;
#if STS2_111
		return stats.TotalWins;
#else
		return stats.StandardStats.TotalWins + stats.StandardStatsMultiplayer.TotalWins
		     + stats.BlitzStats.TotalWins + stats.BlitzStatsMultiplayer.TotalWins
		     + stats.DreadStats.TotalWins + stats.DreadStatsMultiplayer.TotalWins;
#endif
	}

	private static int GetAncientWinsLowerBound(ProgressState progress, ModelId nagatoId)
	{
		int best = 0;
		foreach (var ancient in progress.AncientStats.Values)
		{
			int wins = 0;
			foreach (var entry in ancient.CharStats)
			{
				if (NagatoSharedProgression.GetProgressionId(entry.Character) == nagatoId)
				{
					wins += entry.Wins;
				}
			}
			if (wins > best) best = wins;
		}
		return best;
	}

	/// <summary>
	/// Each victory as Nagato (across any skin) unlocks one playable chapter (Chapters 1..5).
	/// </summary>
	public static int GetUnlockedCount()
	{
		RegisterStore();
		var progress = SaveManager.Instance?.Progress;
		int liveWins = GetNagatoWins();
		int ancientFloor = progress != null
			? GetAncientWinsLowerBound(progress, ModelDb.Character<NagatoCharacter>().Id)
			: 0;

		var validRevealed = ReadRevealedList();
		int storedMax = MaxUnlockedCountBinding.Read();
		int legacySeen = SeenStoryUnlockCountBinding.Read();
		int? lastObserved = LastObservedStatsWinsBinding.Read();

		int storedFloor = Math.Max(storedMax, Math.Max(legacySeen, validRevealed.Count));
		int delta = lastObserved.HasValue && liveWins > lastObserved.Value
			? liveWins - lastObserved.Value
			: 0;
		int unlocked = Math.Clamp(
			Math.Max(Math.Max(storedFloor + delta, liveWins), ancientFloor),
			0,
			NagatoStoryView.PlayableEpochIds.Length);

		bool dirty = false;
		if (unlocked != storedMax)
		{
			MaxUnlockedCountBinding.Write(unlocked);
			dirty = true;
		}
		if (unlocked > legacySeen)
		{
			SeenStoryUnlockCountBinding.Write(unlocked);
			dirty = true;
		}
		if (lastObserved != liveWins)
		{
			LastObservedStatsWinsBinding.Write(liveWins);
			dirty = true;
		}
		if (dirty)
		{
			MaxUnlockedCountBinding.Save();
		}

		return unlocked;
	}

	public static bool IsEpochUnlocked(string epochId)
	{
		int index = Array.IndexOf(NagatoStoryView.PlayableEpochIds, epochId);
		return index >= 0 && GetUnlockedCount() > index;
	}

	public static bool IsEpochRevealed(string epochId)
	{
		if (!IsEpochUnlocked(epochId)) return false;
		return ReadRevealedList().Contains(epochId);
	}

	public static bool IsEpochPendingReveal(string epochId)
	{
		return IsEpochUnlocked(epochId) && !IsEpochRevealed(epochId);
	}

	public static bool HasUnrevealedUnlock()
	{
		foreach (var epochId in NagatoStoryView.PlayableEpochIds)
		{
			if (IsEpochPendingReveal(epochId))
				return true;
		}
		return false;
	}

	public static void MarkRevealed(string epochId)
	{
		if (!IsEpochUnlocked(epochId)) return;
		var list = ReadRevealedList();
		if (list.Contains(epochId)) return;
		list.Add(epochId);
		RevealedEpochIdsBinding.Write(list);
		RevealedEpochIdsBinding.Save();
	}

	private static List<string> ReadRevealedList()
	{
		RegisterStore();
		var raw = RevealedEpochIdsBinding.Read() ?? [];
		var valid = new List<string>(raw.Count);
		bool dirty = false;
		foreach (var id in raw)
		{
			int idx = Array.IndexOf(NagatoStoryView.PlayableEpochIds, id);
			if (idx >= 0 && !valid.Contains(id))
			{
				valid.Add(id);
			}
			else
			{
				dirty = true;
			}
		}
		if (dirty)
		{
			RevealedEpochIdsBinding.Write(valid);
			RevealedEpochIdsBinding.Save();
		}
		return valid;
	}
}

public sealed class NagatoStorySlotPatch : IPatchMethod
{
	public static string PatchId => "nagato_story_slot";
	public static string Description => "Expose Nagato's story chapters on the timeline with official Obtained/Complete/NotObtained states";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() => [new(typeof(NTimelineScreen), nameof(NTimelineScreen.AddEpochSlots),
		[typeof(List<EpochSlotData>), typeof(bool)])];

	[HarmonyPrefix, HarmonyPriority(Priority.Last)]
	public static void Prefix(List<EpochSlotData> slotsToAdd, bool isAnimated)
	{
		if (isAnimated) return;
		NagatoStoryProgress.CleanupLegacyVanillaEpochs();
		slotsToAdd.RemoveAll(slot => NagatoStoryView.AllEpochIds.Contains(slot.Model.Id));
		foreach (var epochId in NagatoStoryView.AllEpochIds)
		{
			EpochSlotState state;
			if (NagatoStoryProgress.IsEpochRevealed(epochId))
				state = EpochSlotState.Complete;
			else if (NagatoStoryProgress.IsEpochUnlocked(epochId))
				state = EpochSlotState.Obtained;
			else
				state = EpochSlotState.NotObtained;
			slotsToAdd.Add(new EpochSlotData(epochId, state));
		}
	}
}

public sealed class NagatoStorySlotStatePatch : IPatchMethod
{
	public static string PatchId => "nagato_story_slot_state";
	public static string Description => "Ensure chains are hidden whenever a Nagato epoch slot is Complete or NotObtained";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() => [new(typeof(NEpochSlot), nameof(NEpochSlot.SetState),
		[typeof(EpochSlotState)])];

	[HarmonyPostfix]
	public static void Postfix(NEpochSlot __instance, EpochSlotState setState, TextureRect? ____chains)
	{
		if (__instance.model == null || !NagatoStoryView.AllEpochIds.Contains(__instance.model.Id))
			return;
		if (____chains != null)
			____chains.Visible = setState == EpochSlotState.Obtained;
	}
}

public sealed class NagatoStoryTimelineScrollPatch : IPatchMethod
{
	public static string PatchId => "nagato_story_timeline_scroll";
	public static string Description => "Scroll the Timeline camera to unrevealed Nagato chapters using official LerpToSlot behavior";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() => [new(typeof(NTimelineScreen), "NavigateToRevealableSlot")];

	[HarmonyPrefix]
	public static bool Prefix(
		NTimelineScreen __instance,
		Dictionary<EpochEra, NEraColumn>? ____uniqueEpochEras,
		NSlotsContainer? ____slotsContainer,
		ref Task __result)
	{
		if (____uniqueEpochEras == null || ____slotsContainer == null)
			return true;

		if (NagatoStoryProgress.GetUnlockedCount() > 0)
		{
			foreach (var column in ____uniqueEpochEras.Values)
			{
				if (EnumerateSlots(column).Any(s => NagatoStoryView.AllEpochIds.Contains(s.model.Id)))
				{
					TaskHelper.RunSafely(column.SpawnNameAndYear());
					break;
				}
			}
		}

		if (SaveManager.Instance.GetDiscoveredEpochCount() > 0)
			return true;

		if (!NagatoStoryProgress.HasUnrevealedUnlock())
			return true;

		__result = NavigateToNagatoSlotAsync(__instance, ____uniqueEpochEras, ____slotsContainer);
		return false;
	}

	private static IEnumerable<NEpochSlot> EnumerateSlots(Node root)
	{
		foreach (var child in root.GetChildren())
		{
			if (child is NEpochSlot slot)
				yield return slot;
			foreach (var nested in EnumerateSlots(child))
				yield return nested;
		}
	}

	private static async Task NavigateToNagatoSlotAsync(
		NTimelineScreen screen,
		Dictionary<EpochEra, NEraColumn> uniqueEpochEras,
		NSlotsContainer slotsContainer)
	{
		await screen.ToSignal(screen.GetTree(), SceneTree.SignalName.ProcessFrame);
		float initX = slotsContainer.GetInitX;
		float slotPositionX = 0f;
		float bestDist = float.MaxValue;
		bool found = false;
		foreach (var column in uniqueEpochEras.Values)
		{
			foreach (var slot in EnumerateSlots(column))
			{
				if (slot.State == EpochSlotState.Obtained)
				{
					float dist = Math.Abs(initX - slot.GlobalPosition.X);
					if (dist < bestDist)
					{
						slotPositionX = slot.GlobalPosition.X;
						bestDist = dist;
						found = true;
					}
				}
			}
		}
		if (found)
		{
			await TaskHelper.RunSafely(slotsContainer.LerpToSlot(slotPositionX));
		}
		screen.EnableInput();
	}
}

public sealed class NagatoStoryRevealEpochPatch : IPatchMethod
{
	public static string PatchId => "nagato_story_reveal_epoch";
	public static string Description => "Persist revealed Nagato story chapters when unlocked through official NEpochSlot.RevealEpoch";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() => [new(typeof(SaveManager), nameof(SaveManager.RevealEpoch),
		[typeof(string), typeof(bool)])];

	[HarmonyPrefix]
	public static bool Prefix(string epochId)
	{
		if (!NagatoStoryView.AllEpochIds.Contains(epochId))
			return true;
		NagatoStoryProgress.MarkRevealed(epochId);
		return false;
	}
}

public sealed class NagatoStoryMainMenuDotPatch : IPatchMethod
{
	public static string PatchId => "nagato_story_main_menu_dot";
	public static string Description => "Show Timeline notification dot on main menu when new Nagato story chapters unlock";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() => [new(typeof(NMainMenu), "UpdateTimelineButtonBehavior")];

	[HarmonyPrefix]
	public static void Prefix()
	{
		NagatoStoryProgress.CleanupLegacyVanillaEpochs();
	}

	[HarmonyPostfix]
	public static void Postfix(NMainMenu __instance, NMainMenuTextButton ____timelineButton, Control ____timelineNotificationDot)
	{
		if (NagatoStoryProgress.GetUnlockedCount() > 0 && ____timelineButton != null)
		{
			____timelineButton.Visible = true;
			____timelineButton.Enable();
		}
		if (NagatoStoryProgress.HasUnrevealedUnlock() && ____timelineNotificationDot != null)
		{
			____timelineNotificationDot.Visible = true;
		}
	}
}

public sealed class NagatoStoryEpochRevealedPatch : IPatchMethod
{
	public static string PatchId => "nagato_story_epoch_revealed";
	public static string Description => "Report Nagato story chapter revealed status to ProgressState and SaveManager IsEpochRevealed";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(SaveManager), nameof(SaveManager.IsEpochRevealed), [typeof(string)]),
		new(typeof(ProgressState), nameof(ProgressState.IsEpochRevealed), [typeof(string)])
	];

	[HarmonyPostfix]
	public static void Postfix(string __0, ref bool __result)
	{
		if (NagatoStoryView.AllEpochIds.Contains(__0))
			__result = NagatoStoryProgress.IsEpochRevealed(__0);
	}
}

public sealed class NagatoStoryChapterNavigationPatch : IPatchMethod
{
	public static string PatchId => "nagato_story_chapter_navigation";
	public static string Description => "Resolve previous and next revealed chapters for Nagato's story in NEpochInspectScreen";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() =>
	[
		new(typeof(StoryModel), nameof(StoryModel.PrevChapter), [typeof(EpochModel)]),
		new(typeof(StoryModel), nameof(StoryModel.NextChapter), [typeof(EpochModel)])
	];

	[HarmonyPostfix]
	public static void Postfix(System.Reflection.MethodBase __originalMethod, EpochModel model, ref EpochModel? __result)
	{
		if (model == null || !NagatoStoryView.AllEpochIds.Contains(model.Id))
			return;

		int index = Array.IndexOf(NagatoStoryView.PlayableEpochIds, model.Id);
		if (index < 0)
		{
			__result = null;
			return;
		}

		int step = __originalMethod.Name == nameof(StoryModel.NextChapter) ? 1 : -1;
		for (int i = index + step; i >= 0 && i < NagatoStoryView.PlayableEpochIds.Length; i += step)
		{
			string candidateId = NagatoStoryView.PlayableEpochIds[i];
			if (NagatoStoryProgress.IsEpochRevealed(candidateId))
			{
				__result = EpochModel.Get(candidateId);
				return;
			}
		}
		__result = null;
	}
}

public sealed class NagatoStoryInspectPatch : IPatchMethod
{
	public static string PatchId => "nagato_story_inspect";
	public static string Description => "Add a read-story button to Nagato's epoch inspector";
	public static bool IsCritical => false;
	public static ModPatchTarget[] GetTargets() => [new(typeof(NEpochInspectScreen), nameof(NEpochInspectScreen.Open)),
		new(typeof(NEpochInspectScreen), "OpenViaPaginator")];

	[HarmonyPostfix]
	public static void Postfix(System.Reflection.MethodBase __originalMethod, NEpochInspectScreen __instance, EpochModel? epoch, bool ____wasRevealed)
	{
		if (epoch == null) return;
		if (NagatoStoryProgress.IsEpochUnlocked(epoch.Id))
			NagatoStoryProgress.MarkRevealed(epoch.Id);
		bool playRevealFade = __originalMethod.Name == nameof(NEpochInspectScreen.Open) && ____wasRevealed;
		NagatoStoryView.Attach(__instance, epoch, playRevealFade);
	}
}

internal static class NagatoStoryView
{
	private const string ButtonName = "NagatoReadStory";
	private const string LayerName = "NagatoStoryLayer";
	public const string ReaderPath = "res://NagatoSpire2/scenes/story/nagato_story_reader.tscn";

	public static readonly string[] PlayableEpochIds =
	[
		NagatoArrivalEpoch.EpochId,
		NagatoCampfireEpoch.EpochId,
		NagatoPactEpoch.EpochId,
		NagatoStormEpoch.EpochId,
		NagatoOathEpoch.EpochId
	];

	public static readonly string[] AllEpochIds =
	[
		NagatoArrivalEpoch.EpochId,
		NagatoCampfireEpoch.EpochId,
		NagatoPactEpoch.EpochId,
		NagatoStormEpoch.EpochId,
		NagatoOathEpoch.EpochId
	];

	public static readonly Dictionary<string, string> ChapterMap = new()
	{
		[NagatoArrivalEpoch.EpochId] = "chapter01",
		[NagatoCampfireEpoch.EpochId] = "chapter02",
		[NagatoPactEpoch.EpochId] = "chapter03",
		[NagatoStormEpoch.EpochId] = "chapter04",
		[NagatoOathEpoch.EpochId] = "chapter05"
	};

	public static void Attach(NEpochInspectScreen inspector, EpochModel epoch, bool playRevealFade = false)
	{
		var button = inspector.GetNodeOrNull<Button>(ButtonName);
		bool isStory = ChapterMap.TryGetValue(epoch.Id, out var chapterId);
		if (button != null) button.Visible = isStory;
		if (!isStory) return;
		if (button == null)
		{
			button = new Button
			{
				Name = ButtonName,
				ZIndex = 20,
				Size = new Vector2(144, 136),
				MouseDefaultCursorShape = Control.CursorShape.PointingHand
			};
			button.SetScript(ResourceLoader.Load<Script>("res://NagatoSpire2/scenes/story/nagato_story_entry.gd"));
			button.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
			var hover = new StyleBoxFlat
			{
				BgColor = new Color(.22f, .06f, .10f, .90f),
				BorderColor = new Color(.98f, .78f, .46f, .88f),
				BorderWidthBottom = 2,
				CornerRadiusTopLeft = 8,
				CornerRadiusTopRight = 8,
				CornerRadiusBottomLeft = 8,
				CornerRadiusBottomRight = 8
			};
			button.AddThemeStyleboxOverride("hover", hover);
			button.AddThemeStyleboxOverride("pressed", hover);
			var icon = new TextureRect
			{
				Name = "Omamori",
				Position = new Vector2(24, 0),
				Size = new Vector2(96, 96),
				Texture = ResourceLoader.Load<Texture2D>("res://NagatoSpire2/images/relics/big/LongevityCharm.png"),
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			button.AddChild(icon);
			var label = new Label
			{
				Name = "ReadLabel",
				Position = new Vector2(0, 100),
				Size = new Vector2(144, 36),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			label.AddThemeFontSizeOverride("font_size", 23);
			label.AddThemeColorOverride("font_color", Colors.White);
			label.AddThemeColorOverride("font_outline_color", new Color(.08f, .02f, .04f));
			label.AddThemeConstantOverride("outline_size", 4);
			button.AddChild(label);
			inspector.AddChild(button);
			button.Pressed += () => Open(inspector);
		}
		button.SetMeta("chapter_id", chapterId!);
		string language = LocManager.Instance.Language;
		var readLabel = button.GetNode<Label>("ReadLabel");
		readLabel.Text = language switch
		{
			"jpn" => "物語を読む",
			"kor" => "스토리 읽기",
			"eng" => "Read Story",
			_ => "阅读剧情"
		};
		var labelFont = FontManager.GetSubstituteFont(language, FontType.Bold)
			?? (ResourceLoader.Exists("res://fonts/kreon_bold.ttf")
				? ResourceLoader.Load<Font>("res://fonts/kreon_bold.ttf")
				: ResourceLoader.Load<Font>("res://NagatoSpire2/fonts/kreon_bold.ttf"));
		if (labelFont != null) readLabel.AddThemeFontOverride("font", labelFont);
		if (playRevealFade)
		{
			button.Disabled = true;
			button.Modulate = new Color(1f, 1f, 1f, 0f);
			var tw = button.CreateTween();
			tw.TweenInterval(1.4);
			tw.TweenProperty(button, "modulate:a", 1f, 0.45);
			tw.TweenCallback(Callable.From(() => button.Disabled = false));
		}
		else
		{
			button.Disabled = false;
			button.Modulate = Colors.White;
		}
		inspector.GetNodeOrNull<Label>("Mask/Portrait/PlaceholderLabel")?.Hide();
	}

	private static void Open(NEpochInspectScreen inspector)
	{
		if (inspector.GetNodeOrNull(LayerName) != null) return;
		var scene = ResourceLoader.Load<PackedScene>(ReaderPath);
		if (scene == null) return;
		var reader = scene.Instantiate<Control>();
		var layer = new CanvasLayer { Name = LayerName, Layer = 100 };
		inspector.AddChild(layer);
		layer.AddChild(reader);
		var focus = inspector.GetViewport().GuiGetFocusOwner();
		inspector.GetViewport().GuiReleaseFocus();
		bool completed = false;
		reader.Connect("closed", Callable.From(() =>
		{
			layer.QueueFree();
			if (!completed && GodotObject.IsInstanceValid(focus) && focus.IsVisibleInTree()) focus.GrabFocus();
		}));
		reader.Connect("completed", Callable.From(() =>
		{
			completed = true;
			inspector.Close();
		}));
		if (reader.HasSignal("sfx_requested"))
		{
			reader.Connect("sfx_requested", Callable.From<string>(eventPath =>
			{
				if (!string.IsNullOrEmpty(eventPath)) SfxCmd.Play(eventPath);
			}));
		}
		reader.Call("configure", LocManager.Instance.Language,
			inspector.GetNode<Button>(ButtonName).GetMeta("chapter_id").AsString());
	}
}
