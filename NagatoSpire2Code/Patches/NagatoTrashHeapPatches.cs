using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Currency;
using NagatoSpire2.NagatoSpire2Code.Relics;
using STS2RitsuLib.Patching.Models;

namespace NagatoSpire2.NagatoSpire2Code.Patches;

public sealed class NagatoTrashHeapPatch : IPatchMethod
{
	private const string Pages = "NAGATO_SPIRE2_EVENT_TRASH_HEAP.pages.";
	private const string OptionKey = Pages + "INITIAL.options.TORII";
	private const int Price = 1;

	public static string PatchId => "nagato_trash_heap";
	public static string Description => "Offer Torii to Nagato in the Trash Heap";
	public static bool IsCritical => true;
	public static ModPatchTarget[] GetTargets() => [new(typeof(TrashHeap), "GenerateInitialOptions")];

	[HarmonyPostfix]
	public static void Postfix(TrashHeap __instance, ref IReadOnlyList<EventOption> __result)
	{
		if (__instance.Owner is not { Character: NagatoCharacter } owner || owner.Relics.Any(r => r is Torii))
			return;

		var status = LocalContext.IsMe(owner)
			? NagatoDiamonds.GetLocalSpendStatus(owner, Price, TransactionId(owner))
			: NagatoDiamondSpendStatus.Affordable;
		string description = status == NagatoDiamondSpendStatus.Paid ? "PAID" : "INITIAL";
		var text = new LocString(__instance.LocTable, Pages + description + ".options.TORII.description");
		text.Add("Price", Price);
		var option = new EventOption(__instance,
			status == NagatoDiamondSpendStatus.Unavailable ? null : () => Obtain(__instance, owner),
			new LocString(__instance.LocTable, OptionKey + ".title"), text, OptionKey,
			HoverTipFactory.FromRelic(ModelDb.Relic<Torii>()));
		__result = [.. __result, option];
	}

	private static string TransactionId(Player owner)
	{
		var run = owner.RunState;
		var coord = run.CurrentMapCoord;
		return $"trash-heap:torii:{owner.NetId}:{run.CurrentActIndex}:{coord?.col}:{coord?.row ?? run.ActFloor}";
	}

	internal static bool TryChoose(TrashHeap heap, int index)
	{
		if (heap.Owner is not { Character: NagatoCharacter } owner)
			return true;
		if (heap.IsFinished)
			return false;
		if ((uint)index >= heap.CurrentOptions.Count || heap.CurrentOptions[index].TextKey != OptionKey)
			return true;

		var option = heap.CurrentOptions[index];
		if (!option.IsLocked && !option.WasChosen && NagatoDiamonds.TrySpendLocal(owner, Price, TransactionId(owner)))
			return true;

		SetEventState(heap, new LocString(heap.LocTable, Pages + "FAILED.description"), heap.CurrentOptions.ToArray());
		return false;
	}

	private static async Task Obtain(TrashHeap heap, Player owner)
	{
		await RelicCmd.Obtain<Torii>(owner);
		SetEventFinished(heap, new LocString(heap.LocTable, Pages + "TORII.description"));
	}

	[UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SetEventState")]
	private static extern void SetEventState(EventModel model, LocString description, IEnumerable<EventOption> options);

	[UnsafeAccessor(UnsafeAccessorKind.Method, Name = "SetEventFinished")]
	private static extern void SetEventFinished(EventModel model, LocString description);
}

public sealed class NagatoTrashHeapPaymentPatch : IPatchMethod
{
	public static string PatchId => "nagato_trash_heap_payment";
	public static string Description => "Commit the local Torii payment before sending the event option";
	public static bool IsCritical => true;
	public static ModPatchTarget[] GetTargets() =>
		[new(typeof(EventSynchronizer), nameof(EventSynchronizer.ChooseLocalOption), [typeof(int)])];

	[HarmonyPrefix]
	public static bool Prefix(EventSynchronizer __instance, int __0) =>
		__instance.GetLocalEvent() is not TrashHeap heap || NagatoTrashHeapPatch.TryChoose(heap, __0);
}
