using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// The exchange (owner, 2026-12-06): a deal takes the first items in the trash can that fit its conditions, and it
    /// looks inside containers too (ExchangeBarter.GetRequiredItems, GraphUtils.FindAllChildrenType). Our cases take on
    /// their contents' item types, which are tags, so a pack with one poison pill would fit "POISON" itself, be found
    /// before its contents and be used up with everything in it. Our cases never fit a condition: the deal takes the
    /// items inside them one by one, as with the game's own containers, and leaves the case and the rest.
    /// </summary>
    [HarmonyPatch(typeof(BarterCondition), nameof(BarterCondition.IsItemValid))]
    internal static class ExchangeRefusesCasesPatch
    {
        private static void Postfix(GameItem gameItem, ref bool __result)
        {
            if (__result && gameItem?.identifier != null && Crates.IsCase(gameItem.identifier)) __result = false;
        }
    }
}
