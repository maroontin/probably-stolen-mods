using System;
using HarmonyLib;

namespace ItemDuplicator
{
    /// <summary>
    /// Lets the Hypertech Smuggler offer the Duplicator occasionally, without reflection or capabilities.
    ///
    /// Same entry point the More Hypertech Items mod uses: a Harmony postfix on
    /// StoreClientListSupplier.CreateHypertechSmuggler() walks the Smuggler's dialogue chain to its last
    /// dialogue and hooks that dialogue's endAction (the action that puts the day's stock on the counter).
    /// Instead of replacing the action we wrap it: first, with the configured chance, the Duplicator is offered
    /// through PlayerStore.TryAddDirectSellingItemToTable, then the original stock action runs unchanged.
    /// Priority.Last makes this postfix run after other mods' postfixes on the same method, so their
    /// replacement of endAction is wrapped rather than overwriting ours.
    /// </summary>
    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateHypertechSmuggler))]
    internal static class SmugglerOfferPatch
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
                    UnityEngine.Debug.LogWarning("[ItemDuplicator] The Hypertech Smuggler has no dialogue to attach the Duplicator offer to.");
                    return;
                }

                Action previous = last.endAction;
                last.endAction = () =>
                {
                    OfferDuplicator();
                    if (previous != null) previous();
                };
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[ItemDuplicator] Could not hook the Hypertech Smuggler: " + e); }
        }

        /// <summary>Once per Smuggler visit: roll the configured chance, then put the Duplicator on the counter if there is room.</summary>
        private static void OfferDuplicator()
        {
            try
            {
                int chance = (int)Math.Round(Math.Max(0f, Math.Min(100f, DuplicatorMod.SmugglerChance.Value)));
                if (chance <= 0 || !RNG.Roll(chance)) return;
                PlayerStore.Instance.TryAddDirectSellingItemToTable(DuplicatorMachine.ItemId, false, false, false, 0);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[ItemDuplicator] Could not offer the Duplicator: " + e); }
        }
    }
}
