using System;
using System.Collections.Generic;
using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// The shop's display case (bug report, 2026-12-15): the game adds a displayed item's whole value, contents
    /// included, to every item type it has. Our cases are always household goods and take on their contents' types,
    /// so a case of food counted in full as household goods too and drew the elite household buyer. On display a
    /// filled case stands for its contents: each item inside counts with its own value for its own types, the case
    /// itself for nothing. An empty case counts like any item.
    /// </summary>
    internal static class DisplayCase
    {
        /// <summary>Like the game's own check (ShowcaseHelper.CountsAsDisplayType, private).</summary>
        internal static bool Counts(GameItem item, string type) =>
            item.IsGameItemType(type) || (type == "MATERIAL" && item.IsGameItemType("ENERGY_CELL"));

        internal static int Value(GameItem item) =>
            (int)item.GetCurrentValue(useRetailMarkup: false, withChild: true, includeEvents: true, forceMarkup: false, 0L);
    }

    /// <summary>Which types draw buyers: the filled cases in the list traded for the items in them. A copy, because the
    /// game passes the display case's own list.</summary>
    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.GetTypesByValue))]
    internal static class DisplayedTypesPatch
    {
        private static void Prefix(ref List<GameItem> items)
        {
            try
            {
                if (items == null || !items.Exists(i => Selling.IsFilledCase(i, out _))) return;
                var result = new List<GameItem>();
                foreach (var item in items)
                    if (!Selling.IsFilledCase(item, out _)) result.Add(item);
                foreach (var item in items)
                {
                    if (!Selling.IsFilledCase(item, out var inv)) continue;
                    foreach (var child in inv.childItems)            // other mods' lists may hold the contents already
                        if (child != null && !result.Contains(child)) result.Add(child);
                }
                items = result;
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] displayed case types failed: " + e.Message); }
        }
    }

    /// <summary>How good a buyer a type draws: each filled case's full value traded for that of its matching contents.</summary>
    [HarmonyPatch(typeof(ShowcaseHelper), nameof(ShowcaseHelper.GetTypeTotalValue))]
    internal static class DisplayedValuePatch
    {
        private static void Postfix(string type, ref int __result)
        {
            try
            {
                var shown = EmporiumEntry.Instance?.showcaseElement?.childItems;
                if (shown == null) return;
                int change = 0;
                foreach (var item in shown)
                {
                    if (!Selling.IsFilledCase(item, out var inv) || !DisplayCase.Counts(item, type)) continue;
                    change -= DisplayCase.Value(item);
                    foreach (var child in inv.childItems)
                        if (child != null && DisplayCase.Counts(child, type)) change += DisplayCase.Value(child);
                }
                __result = Math.Max(0, __result + change);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] displayed case value failed: " + e.Message); }
        }
    }
}
