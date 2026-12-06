using System;
using System.Collections.Generic;
using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// Selling from a case (owner, 2026-12-05): a buyer takes out of a Schlicht &amp; Söhne case on the back counter
    /// only what they buy, and the case with the rest stays the player's. The game sells from one list of the back
    /// counter's items (NegociationUIManager.GetSellableBackInvItems: the Sell button, its total and the budget
    /// confirmation) and shows one row per owned item (GetOwnedBackInvItems). In both a case with something inside
    /// stands for its contents: its owned items, each with the game's own check whether this buyer wants it. A buyer
    /// who takes everything inside takes the case with it (owner, 2026-12-05): then the case is listed and sold as one
    /// item, priced with its contents, as the game does with containers. An empty case sells like any item. A sold item leaves the case for the back counter, where the game clears it
    /// away with the client's other purchases; if the counter is full, it is cleared from the case then.
    /// </summary>
    internal static class Selling
    {
        /// <summary>Our case with something inside, the one thing that stands for its contents.</summary>
        internal static bool IsFilledCase(GameItem item, out GameInventory inv)
        {
            inv = null;
            if (item?.identifier == null || !Crates.IsCase(item.identifier)) return false;
            inv = item.contentWindow?.child as GameInventory;
            return inv?.childItems != null && inv.childItems.Count > 0;
        }

        /// <summary>The game's list in counter order, each filled case on the counter replaced by those of its items
        /// that pass the filter (whether the game listed the case or not: it refuses a case with one unwanted item).
        /// Everything else stays as the game (and other mods) chose.</summary>
        internal static List<GameItem> Expand(List<GameItem> listed, Func<GameItem, bool> keep, StoreClient buyer)
        {
            var result = new List<GameItem>();
            foreach (var item in EmporiumEntry.Instance.GetBackInvItems())
            {
                if (item == null) continue;
                if (IsFilledCase(item, out var inv))
                {
                    // A pinned case keeps its contents off the sale too.
                    if (!GeneralHelper.IsItemOwned(item) || ItemPinHelper.IsPinned(item)) continue;
                    if (buyer != null && TakesAll(buyer, inv)) { result.Add(item); continue; }     // the case goes along
                    foreach (var child in inv.childItems)
                        if (child != null && keep(child)) result.Add(child);
                }
                else if (listed.Contains(item)) result.Add(item);
            }
            foreach (var item in listed)                                  // anything not on the back counter itself
                if (item != null && !result.Contains(item) && !IsFilledCase(item, out _)) result.Add(item);
            return result;
        }

        /// <summary>Whether this buyer takes everything in the case: all of it the player's, unpinned and wanted.</summary>
        internal static bool TakesAll(StoreClient buyer, GameInventory inv)
        {
            foreach (var child in inv.childItems)
                if (child == null || !GeneralHelper.IsItemOwned(child) || ItemPinHelper.IsPinned(child)
                    || !buyer.IsClientBuyingThisItem(child)) return false;
            return true;
        }

        /// <summary>The client at the counter, or null.</summary>
        internal static StoreClient Buyer => PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
    }

    /// <summary>What the buyer buys: the vanilla list, with filled cases traded for the items in them the buyer wants.</summary>
    [HarmonyPatch(typeof(NegociationUIManager), "GetSellableBackInvItems")]                    // private: by name
    internal static class SellableItemsPatch
    {
        private static void Postfix(StoreClient storeClient, ref List<GameItem> __result)
        {
            try
            {
                if (storeClient == null || EmporiumEntry.Instance == null) return;
                __result = Selling.Expand(__result, child => GeneralHelper.IsItemOwned(child)
                    && !ItemPinHelper.IsPinned(child) && storeClient.IsClientBuyingThisItem(child), storeClient);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] case contents for sale failed: " + e.Message); }
        }
    }

    /// <summary>The rows of the trade window: the items in a filled case, each with its price or the game's reason.</summary>
    [HarmonyPatch(typeof(NegociationUIManager), "GetOwnedBackInvItems")]                       // private: by name
    internal static class OwnedRowsPatch
    {
        private static void Postfix(ref List<GameItem> __result)
        {
            try
            {
                if (EmporiumEntry.Instance == null) return;
                __result = Selling.Expand(__result, GeneralHelper.IsItemOwned, Selling.Buyer);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] case contents rows failed: " + e.Message); }
        }
    }

    /// <summary>A buyer who wants everything in one of our cases buys the case with it: the game itself takes a container
    /// only if it wants the container's own kind and every item inside; for our cases the contents decide. The buyer's
    /// own refusals of the case (blacklist, variety and so on) still count.</summary>
    [HarmonyPatch(typeof(StoreClient), nameof(StoreClient.IsClientBuyingThisItem), new[] { typeof(GameItem), typeof(bool) })]
    internal static class BuysWholeCasePatch
    {
        private static void Postfix(StoreClient __instance, GameItem gameItem, bool ignoreContents, ref bool __result)
        {
            if (__result || ignoreContents) return;
            try
            {
                if (!Selling.IsFilledCase(gameItem, out var inv)) return;
                if (__instance.IsClientRefusingItem(gameItem, ignoreContents: true)) return;
                foreach (var child in inv.childItems)
                    if (child == null || !__instance.IsClientBuyingThisItem(child)) return;
                __result = true;
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] whole case check failed: " + e.Message); }
        }
    }

    /// <summary>A sold item out of a case goes onto the back counter with the client's other purchases.</summary>
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.SellItem))]
    internal static class SoldFromCasePatch
    {
        private static void Prefix(GameItem item, out bool __state)
        {
            __state = Crates.InCase(item);
        }

        private static void Postfix(GameItem item, bool __state)
        {
            if (!__state) return;
            try
            {
                var counter = EmporiumEntry.Instance?.backInvinvElement;
                if (counter != null) GraphUtils.TryAcceptAll(counter, item);      // stays in the case if full: see below
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] moving a sold item failed: " + e.Message); }
        }
    }

    /// <summary>When the client leaves, the game clears the counters' unowned items; sold ones still in a case of the
    /// player's (the counter was full) go with them.</summary>
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.RemoveNotOwnedItemFromTable))]
    internal static class ClearSoldInCasesPatch
    {
        private static void Prefix()
        {
            try
            {
                var entry = EmporiumEntry.Instance;
                if (entry == null) return;
                foreach (var item in entry.GetCountersItems())
                {
                    if (!GeneralHelper.IsItemOwned(item) || !Selling.IsFilledCase(item, out var inv)) continue;
                    foreach (var child in inv.childItems.ToArray())
                        if (child != null && !GeneralHelper.IsItemOwned(child)) child.Destroy();
                }
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] clearing sold items failed: " + e.Message); }
        }
    }
}
