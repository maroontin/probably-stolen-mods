using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// Saves from before 0.3.1 hold items that left a case with their place tag only disabled (see Crates.Unplace).
    /// Right after the game rebuilds a saved inventory, items that carry the tag but no longer sit in a Schlicht &amp;
    /// Söhne case lose it, so they match their untouched twins again (Item Drawer, stacking mods). Items in a case
    /// keep theirs: it is their place in the picture.
    /// </summary>
    [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.DecodeNodes))]
    internal static class PlaceTagCleanup
    {
        private static void Postfix(GameItem __result)
        {
            if (__result == null) return;
            try
            {
                int cleaned = 0;
                foreach (var item in GraphUtils.FindAllChildrenType<GameItem>(__result))
                    if (item != null && item.state != null && item.state.dict.ContainsKey(Crates.PlaceTagName) && !Crates.InCase(item))
                    {
                        Crates.Unplace(item);
                        cleaned++;
                    }
                if (cleaned > 0) UnityEngine.Debug.Log("[SchlichtSoehne] removed a leftover place tag from " + cleaned + " item(s)");
            }
            catch (System.Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] place tag cleanup failed: " + e.Message); }
        }
    }
}
