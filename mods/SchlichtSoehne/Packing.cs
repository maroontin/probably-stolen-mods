using System;
using System.Collections.Generic;
using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// Packed offers (owner, 2026-12-05): when a seller lays out two or more items one of our cases takes (sodas,
    /// rations, cartons, bottles ...), there is a chance they come packed in that case. Sellers lay out their whole offer
    /// in one frame, so the items laid out in one frame are one offer: per offer and kind of case one roll; on success a
    /// case of the matching look is put on the counter and the items go into it, later ones of the same offer too while
    /// they fit. The case is priced with its contents (the game's container value) and, once bought, hands its
    /// ownership on to them (OwnershipPatch), so they can be taken out and repacked like any of the player's goods.
    /// Covers every offer that goes through PlayerStore.TryAddDirectSellingItemToTable: vanilla sellers, and Better
    /// Merchants' counter offers and night shops (its StockPlan.PlaceOne lays every copy out that way). Items a paging
    /// seller holds back for a later page are not on the counter and stay loose.
    /// </summary>
    internal static class Packing
    {
        public static ConfigEntry<float> Chance;

        /// <summary>True while we pack: the cases take the not yet owned offer items then (Crates.Accepts).</summary>
        internal static bool Busy;

        public static void DefineOptions(ModConfig cfg)
        {
            // Rule 11: default 20 % -> 2 to 100 %.
            Chance = cfg.Define("packChance", 20f, "Shop", () => Common.L("optPackChance"),
                2f, 100f, tooltip: () => Common.L("optPackChanceTip"));
        }

        /// <summary>Kinds of case, each item belongs to the first that takes it (owner, 2026-12-05): drink cans in the
        /// Can Carrier, bottles in the bottle cases, food and household goods in a Display Box or, if it does not fit
        /// one, a Pantry Crate.</summary>
        private enum Kind { None, Display, Pantry, Bottles, Cans, Small }

        /// <summary>Item types packed in the Sorting Pack (owner, 2026-12-05: pills and medicine, seeds, the tablets), when
        /// 1x1: hydroponic nutrient tablets are FARMING_SUPPLIES, water purification tablets WATER_PURIFICATION_SUPPLY.</summary>
        private static readonly string[] SmallGoods = { "MEDICAL", "NARCOTIC", "SEED", "FARMING_SUPPLIES", "WATER_PURIFICATION_SUPPLY" };

        /// <summary>Item types that count as food or household goods (vanilla ones; other mods' items use them too).</summary>
        private static readonly string[] FoodOrHousehold =
            { "FOOD", "PROCESSED_FOOD", "TREAT", "BREVAGE", "WATER_RATION", "HOUSEHOLD_GOOD" };

        private static Kind KindOf(GameItem item)
        {
            if (item == null) return Kind.None;
            // Bottles: what the bottle cases take that is glass (beer, wine) or one of the game's liquid containers.
            if (Crates.BottleCrate.TakesKind(item) && (Crates.IsGlass(item) || item.IsTag("LIQUID_CONTAINER_TAG"))) return Kind.Bottles;
            // Drinks the carrier takes: its sizes and the beverage type (the game's cans are BREVAGE; no sound check).
            if (Crates.DrinkCrate.TakesKind(item) && Array.IndexOf(item.GetGameItemType().ToArray(), "BREVAGE") >= 0) return Kind.Cans;
            if (Crates.SortingPack.TakesKind(item))
            {
                foreach (var t in item.GetGameItemType())
                    if (Array.IndexOf(SmallGoods, t) >= 0) return Kind.Small;
                return Kind.None;                                      // other 1x1 goods stay loose
            }
            bool food = false;
            foreach (var t in item.GetGameItemType())
                if (Array.IndexOf(FoodOrHousehold, t) >= 0) { food = true; break; }
            if (!food) return Kind.None;
            if (Crates.RationBox.TakesKind(item)) return Kind.Display;
            if (Crates.PantryCrate.TakesKind(item)) return Kind.Pantry;
            return Kind.None;
        }

        /// <summary>The look for a group: bars in the kraft Display Box, else the cream one; glass in the Deposit Case,
        /// else the Water Bottle Case; the Pantry Crate and the Can Carrier either look.</summary>
        private static Crates LookFor(Kind kind, List<GameItem> items)
        {
            switch (kind)
            {
                case Kind.Display:
                    return items.Exists(i => i.identifier != null && (i.identifier.StartsWith("nb_") || i.identifier.StartsWith("blkc_")))
                        ? Crates.BarCarton : Crates.RationBox;
                case Kind.Small:
                    return RNG.Roll(50) ? Crates.SortingPack : Crates.SortingPackCream;
                case Kind.Pantry:
                    return RNG.Roll(50) ? Crates.PantryCrate : Crates.PantryCrateCream;
                case Kind.Bottles:
                    int glass = items.FindAll(Crates.IsGlass).Count;
                    return glass * 2 >= items.Count ? Crates.BottleCrate : Crates.WaterCrate;
                default:
                    return RNG.Roll(50) ? Crates.DrinkCrate : Crates.DrinkCrateCream;
            }
        }

        // One offer = one frame.
        private static int frame = -1;
        private static readonly HashSet<GameItem> considered = new HashSet<GameItem>();       // seen on the counter
        // Groups of one offer, each packed on its own roll. A Sorting Pack holds one kind of item only (owner,
        // 2026-12-05: only caffeine pills, only Fillerweed seeds ...), so its group is the kind plus the item id, and
        // one offer can bring several packs; the other cases take a mix of their kind.
        private static readonly Dictionary<(Kind kind, string id), List<GameItem>> offer = new Dictionary<(Kind, string), List<GameItem>>();
        private static readonly HashSet<(Kind, string)> rolled = new HashSet<(Kind, string)>();
        private static readonly Dictionary<(Kind, string), GameItem> open = new Dictionary<(Kind, string), GameItem>();   // case of this offer

        private static (Kind kind, string id) GroupOf(Kind kind, GameItem item) => (kind, kind == Kind.Small ? item.identifier : null);

        /// <summary>After an item went onto the counter: group what is new there and pack where the roll says so.</summary>
        internal static void OnOffer(GameItem gameItem, bool isStolen)
        {
            var counter = EmporiumEntry.Instance?.frontInvinvElement;
            // Only what really lies on the counter: a seller's stock that pages holds the rest back (newer builds).
            if (counter == null || gameItem == null || gameItem.parentInventory != counter) return;
            if (UnityEngine.Time.frameCount != frame)
            {
                frame = UnityEngine.Time.frameCount;
                offer.Clear(); rolled.Clear(); open.Clear();
                considered.RemoveWhere(i => i == null || i.parentInventory != counter);
            }

            // New on the counter (a stack laid out splits into several items), not owned, of a kind a case takes.
            var fresh = new List<GameItem>();
            foreach (var child in counter.childItems)
            {
                if (child == null || !considered.Add(child) || GeneralHelper.IsItemOwned(child)) continue;
                var kind = KindOf(child);
                if (kind == Kind.None) continue;
                var group = GroupOf(kind, child);
                if (!offer.TryGetValue(group, out var list)) offer[group] = list = new List<GameItem>();
                list.Add(child);
                fresh.Add(child);
            }
            if (fresh.Count == 0) return;

            foreach (var pair in offer)
            {
                var group = pair.Key;
                var kind = group.kind;
                var items = pair.Value.FindAll(i => i != null && i.parentInventory == counter);
                if (open.TryGetValue(group, out var crate))
                {
                    Fill(crate, items);                                        // later items of the same offer
                    continue;
                }
                if (items.Count < 2 || !rolled.Add(group)) continue;
                float chance = Chance == null ? 20f : Chance.Value;
                if (!RNG.Roll((int)Math.Round(Math.Max(0f, Math.Min(100f, chance))))) continue;
                crate = Place(LookFor(kind, items), isStolen);
                if (crate == null) continue;
                open[group] = crate;
                considered.Add(crate);
                Fill(crate, items);
            }
        }

        /// <summary>An empty case on the counter, laid out like any offer (not owned, stolen with the goods), or null
        /// when the counter has no room.</summary>
        private static GameItem Place(Crates look, bool isStolen)
        {
            Busy = true;
            try
            {
                var crate = ItemSpawner.Spawn(look.Id);
                if (crate == null) return null;
                return PlayerStore.Instance.TryAddDirectSellingItemToTable(crate, false, isStolen, true, 0) ? crate : null;
            }
            finally { Busy = false; }
        }

        private static void Fill(GameItem crate, List<GameItem> items)
        {
            Busy = true;
            try
            {
                foreach (var item in items)
                    if (item.parentInventory != null && item.parentInventory == EmporiumEntry.Instance.frontInvinvElement)
                        GraphUtils.TryAcceptAll(crate, item);                    // moves it; stays on the counter if no room
            }
            finally { Busy = false; }
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.TryAddDirectSellingItemToTable),
        new[] { typeof(GameItem), typeof(bool), typeof(bool), typeof(bool), typeof(int) })]
    internal static class PackingOfferPatch
    {
        private static void Postfix(GameItem gameItem, bool isOwend, bool isStolen, bool __result)
        {
            if (!__result || isOwend || Packing.Busy) return;
            try { Packing.OnOffer(gameItem, isStolen); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] packing the offer failed: " + e.Message); }
        }
    }

    /// <summary>Buying or selling one of our cases hands the change of owner on to what is inside (the game only
    /// changes the item itself), so the contents of a bought packed case are the player's.</summary>
    [HarmonyPatch(typeof(GeneralHelper), nameof(GeneralHelper.SetItemOwned))]
    internal static class OwnershipPatch
    {
        private static void Postfix(GameItem item, bool own)
        {
            try
            {
                if (item?.identifier == null || !Crates.IsCase(item.identifier)) return;
                if (!(item.contentWindow?.child is GameInventory inv) || inv.childItems == null) return;
                foreach (var child in inv.childItems.ToArray())
                    if (child != null && GeneralHelper.IsItemOwned(child) != own) GeneralHelper.SetItemOwned(child, own);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] case ownership failed: " + e.Message); }
        }
    }
}
