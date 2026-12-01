using System;
using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// The Red Imp beer courier also brings an empty Deposit Crate now and then, for the bottles its beer leaves
    /// behind. Same hook as the Water Trader (WaterTraderStock.cs): wrap the last dialogue's endAction, our offer
    /// first, then the courier's own stock. Only the paid courier, not the free first delivery.
    /// </summary>
    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateCourrierBeer))]
    internal static class RedImpStockPatch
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
                    UnityEngine.Debug.LogWarning("[SchlichtSoehne] The Red Imp courier has no dialogue to attach the crate offer to.");
                    return;
                }

                Action previous = last.endAction;
                last.endAction = () =>
                {
                    WaterTraderStockPatch.Offer(Crates.BottleCrate.Id);
                    if (previous != null) previous();
                };
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] Could not hook the Red Imp courier: " + e); }
        }
    }
}
