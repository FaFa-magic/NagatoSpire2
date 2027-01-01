using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
#if STS2_111
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game.Sync;
using MegaCrit.Sts2.Core.Runs;
#endif
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Rooms;
using NagatoSpire2.NagatoSpire2Code.Acts;
using STS2RitsuLib.Patching.Models;

#if STS2_111
namespace NagatoSpire2.NagatoSpire2Code.Patches;
#else
namespace NagatoSpire2.NagatoSpire2Code.ModernPatches;
#endif

internal static class MirrorSeaMerchant
{
    public const int GoldPerHp = 12;

    public static bool IsShop(Player player) =>
        player.RunState is { CurrentRoom: MerchantRoom, Act: MirrorSea };

    public static bool IsShop(MerchantInventory inventory) =>
#if STS2_111
        IsShop(inventory.Player);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_player")]
    public static extern ref readonly Player Buyer(MerchantEntry entry);
#else
        IsShop(inventory.Player) && inventory.BlitzEntries.Count == 0;

    public static Player Buyer(MerchantEntry entry) => entry.Player;
#endif

    public static bool UsesHp(MerchantEntry entry) =>
        entry is MerchantCardEntry or MerchantRelicEntry or MerchantPotionEntry or MerchantCardRemovalEntry
        && IsShop(Buyer(entry));
}

public sealed class MirrorSeaMerchantPricePatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_merchant_price";
    public static string Description => "Convert discounted Mirror Sea shop prices to HP";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(MerchantEntry), nameof(MerchantEntry.Cost), null, MethodType.Getter)];

    [HarmonyPostfix]
    public static void Postfix(MerchantEntry __instance, ref int __result)
    {
        if (MirrorSeaMerchant.UsesHp(__instance))
            __result = Math.Max(0, __result) / MirrorSeaMerchant.GoldPerHp;
    }
}

public sealed class MirrorSeaMerchantAffordabilityPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_merchant_affordability";
    public static string Description => "Require the buyer to keep at least one HP";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(MerchantEntry), nameof(MerchantEntry.EnoughGold), null, MethodType.Getter)];

    [HarmonyPrefix]
    public static bool Prefix(MerchantEntry __instance, ref bool __result)
    {
        if (!MirrorSeaMerchant.UsesHp(__instance))
            return true;

        __result = MirrorSeaMerchant.Buyer(__instance).Creature.CurrentHp > __instance.Cost;
        return false;
    }
}

public sealed class MirrorSeaMerchantPaymentPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_merchant_payment";
    public static string Description => "Pay HP at the original purchase step in Mirror Sea shops";
    public static bool IsCritical => true;
#if STS2_111
    private const string PurchaseMethod = "OnTryPurchase";
    private static readonly AsyncLocal<MerchantEntry?> ActiveEntry = new();
    internal static bool IsPurchasing => ActiveEntry.Value != null;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(MerchantCardEntry), PurchaseMethod),
        new(typeof(MerchantRelicEntry), PurchaseMethod),
        new(typeof(MerchantPotionEntry), PurchaseMethod),
        new(typeof(MerchantCardRemovalEntry), PurchaseMethod, [typeof(MerchantInventory), typeof(bool), typeof(bool)])
    ];

    [HarmonyPrefix]
    public static bool Prefix(MerchantEntry __instance, MerchantInventory? inventory, bool ignoreCost,
        object[] __args, ref Task<(bool, int)> __result)
    {
        if (ReferenceEquals(__instance, ActiveEntry.Value) || !MirrorSeaMerchant.UsesHp(__instance))
            return true;

        __result = Purchase(__instance, inventory, ignoreCost, __args.Length < 3 || (bool)__args[2]);
        return false;
    }

    private static async Task<(bool, int)> Purchase(MerchantEntry entry, MerchantInventory? inventory,
        bool ignoreCost, bool cancelable)
    {
        var buyer = MirrorSeaMerchant.Buyer(entry);
        int price = ignoreCost ? 0 : entry.Cost;
        if (!ignoreCost && buyer.Creature.CurrentHp <= price)
        {
            entry.InvokePurchaseFailed(PurchaseStatus.FailureGold);
            return (false, 0);
        }

        if (entry is MerchantRelicEntry && price > 0)
            await Pay(buyer, price);

        ActiveEntry.Value = entry;
        var (success, _) = entry is MerchantCardRemovalEntry removal
            ? await PurchaseRemoval(removal, inventory, true, cancelable)
            : await PurchaseInternal(entry, inventory, true);
        ActiveEntry.Value = null;

        if (success && entry is not MerchantRelicEntry && price > 0 && buyer.Creature.IsAlive)
            await Pay(buyer, price);
        return (success, 0);
    }

    private static Task Pay(Player player, int price)
    {
        RunManager.Instance.RewardSynchronizer.SyncLocalGoldLost(-price);
        return CreatureCmd.SetCurrentHp(player.Creature, Math.Max(1, player.Creature.CurrentHp - price));
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = PurchaseMethod)]
    private static extern Task<(bool, int)> PurchaseRemoval(MerchantCardRemovalEntry entry, MerchantInventory? inventory,
        bool ignoreCost, bool cancelable);
#else
    private const string PurchaseMethod = "OnTryPurchaseInternal";
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(MerchantCardEntry), PurchaseMethod),
        new(typeof(MerchantRelicEntry), PurchaseMethod),
        new(typeof(MerchantPotionEntry), PurchaseMethod),
        new(typeof(MerchantCardRemovalEntry), PurchaseMethod)
    ];

    [HarmonyPrefix]
    public static bool Prefix(MerchantEntry __instance, MerchantInventory? inventory, bool ignoreCost,
        ref Task<(bool, int)> __result)
    {
        if (ignoreCost || !MirrorSeaMerchant.UsesHp(__instance))
            return true;

        __result = Purchase(__instance, inventory);
        return false;
    }

    private static async Task<(bool, int)> Purchase(MerchantEntry entry, MerchantInventory? inventory)
    {
        var buyer = entry.Player.Creature;
        int price = entry.Cost;
        if (buyer.CurrentHp <= price)
        {
            entry.InvokePurchaseFailed(PurchaseStatus.FailureGold);
            return (false, 0);
        }

        if (entry is MerchantRelicEntry && price > 0)
            await CreatureCmd.SetCurrentHp(buyer, buyer.CurrentHp - price);
        var (success, _) = await PurchaseInternal(entry, inventory, ignoreCost: true);
        if (success && entry is not MerchantRelicEntry && price > 0 && buyer.IsAlive)
            await CreatureCmd.SetCurrentHp(buyer, Math.Max(1, buyer.CurrentHp - price));
        return (success, 0);
    }
#endif

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = PurchaseMethod)]
    private static extern Task<(bool, int)> PurchaseInternal(MerchantEntry entry, MerchantInventory? inventory, bool ignoreCost);
}

#if STS2_111
public sealed class MirrorSeaMerchantGoldSyncPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_merchant_gold_sync";
    public static string Description => "Suppress the automatic gold debit while a Mirror Sea purchase is in progress";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(RewardSynchronizer), nameof(RewardSynchronizer.SyncLocalGoldLost))];

    [HarmonyPrefix]
    public static bool Prefix(int goldLost) => goldLost < 0 || !MirrorSeaMerchantPaymentPatch.IsPurchasing;
}

public sealed class MirrorSeaMerchantRemotePaymentPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_merchant_remote_payment";
    public static string Description => "Apply negative merchant debits as HP payments for the sending player";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(RewardSynchronizer), "HandleGoldLostMessage")];

    [HarmonyPrefix]
    public static bool Prefix(GoldLostMessage message, ulong senderId, IPlayerCollection ____playerCollection)
    {
        if (message.goldLost >= 0 || ____playerCollection.GetPlayer(senderId) is not { } player ||
            !MirrorSeaMerchant.IsShop(player))
            return true;

        if (player.Creature.IsAlive)
            TaskHelper.RunSafely(CreatureCmd.SetCurrentHp(player.Creature, Math.Max(1, player.Creature.CurrentHp + message.goldLost)));
        return false;
    }
}
#endif

public sealed class MirrorSeaMerchantInventoryPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_merchant_inventory";
    public static string Description => "Show heart prices and HP payment dialogue in the Mirror Sea shop";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NMerchantInventory), nameof(NMerchantInventory.Initialize))];

    [HarmonyPrefix]
    public static void Prefix(MerchantInventory inventory, ref MerchantDialogueSet dialogue)
    {
        if (!MirrorSeaMerchant.IsShop(inventory))
            return;

        dialogue = MerchantDialogueSet.CreateFromLocStrings([
            .. dialogue.WelcomeLines,
            .. dialogue.FoulPotionLines,
            .. dialogue.PlayerDeadLines,
            .. dialogue.GetPurchaseSuccessLines(PurchaseStatus.Success),
            .. dialogue.GetPurchaseSuccessLines(PurchaseStatus.FailureSpace),
            .. dialogue.GetPurchaseSuccessLines(PurchaseStatus.FailureForbidden),
            new LocString("gameplay_ui", "NAGATO_MIRROR_SHOP.openInventory.line1"),
            new LocString("gameplay_ui", "NAGATO_MIRROR_SHOP.purchaseFailureGold.line1")
        ]);
    }

    [HarmonyPostfix]
    public static void Postfix(NMerchantInventory __instance, MerchantInventory inventory)
    {
        if (!MirrorSeaMerchant.IsShop(inventory))
            return;

        var heart = GD.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/top_bar/top_bar_heart.tres");
        foreach (var slot in __instance.GetAllSlots())
        {
            if (slot.GetNodeOrNull<Control>("Cost")?.GetChildren().OfType<TextureRect>().FirstOrDefault() is { } icon)
                icon.Texture = heart;
        }
    }
}

public sealed class MirrorSeaRemovalDescriptionPatch : IPatchMethod
{
    public static string PatchId => "nagato_mirror_sea_removal_description";
    public static string Description => "Keep the future card removal surcharge denominated in gold";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NMerchantCardRemoval), "Description", null, MethodType.Getter)];

    [HarmonyPostfix]
    public static void Postfix(NMerchantCardRemoval __instance, ref LocString __result)
    {
        if (__instance.Entry is { } entry && MirrorSeaMerchant.UsesHp(entry))
            __result = new LocString("gameplay_ui", "NAGATO_MIRROR_SHOP.cardRemoval.description");
    }
}
