using System;
using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// The Water Trader brings empty Schlicht &amp; Söhne crates now and then. Same hook as the Item Duplicator's
    /// Smuggler offer: a postfix on the client factory walks the dialogue chain to its last dialogue and wraps that
    /// dialogue's endAction (the one that puts the day's stock on the counter). Our offer runs first, then the
    /// original stock. Priority.Last wraps other mods' replacements instead of being overwritten by them.
    /// </summary>
    [HarmonyPatch(typeof(StoreClientList), nameof(StoreClientList.CreateWaterSeller))]
    internal static class WaterTraderStockPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(StoreClient __result)
        {
            try
            {
                if (__result == null) return;
                Dialogue last = __result.mainDialogue;
                while (last != null && last.nextDialogue != null) last = last.nextDialogue;
                if (last == null)
                {
                    UnityEngine.Debug.LogWarning("[SchlichtSoehne] The Water Trader has no dialogue to attach the crate offer to.");
                    return;
                }

                Action previous = last.endAction;
                last.endAction = () =>
                {
                    Offer(Crates.DrinkCrate.Id);
                    Offer(Crates.RationBox.Id);
                    Offer(Crates.BottleCrate.Id);
                    Offer(Crates.WaterCrate.Id);
                    if (previous != null) previous();
                };
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] Could not hook the Water Trader: " + e); }
        }

        /// <summary>Rolls the trader chance once per crate type and visit; puts the crate on the counter if there is room.</summary>
        internal static void Offer(string id)
        {
            try
            {
                int chance = Common.TraderChance;
                if (chance <= 0 || !RNG.Roll(chance)) return;
                PlayerStore.Instance.TryAddDirectSellingItemToTable(id, false, false, false, 0);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] Could not offer '" + id + "': " + e); }
        }
    }
}
