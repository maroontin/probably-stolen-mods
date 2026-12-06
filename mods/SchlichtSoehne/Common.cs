using System;

namespace SchlichtSoehne
{
    /// <summary>Texts, shop and spawn helpers shared by all Schlicht &amp; Söhne features.</summary>
    internal static class Common
    {
        public static string L(string key, params object[] args) => ModHelper.GetLocalized(SchlichtMod.ModId, key, args);

        /// <summary>Whether a mod is installed and enabled. Read each time: a mod can be switched off in the Mods menu.</summary>
        public static bool ModOn(string id)
        {
            try { return ModLoader.Mods.Exists(m => m?.Manifest != null && m.Manifest.ID == id && m.IsEnabled); }
            catch (Exception) { return false; }
        }

        /// <summary>Nutrient Bar Dispenser: the kraft Display Box is only sold while it runs.</summary>
        public static bool BarsOn => ModOn("nutrient_bar_dispenser");

        /// <summary>The empty case chance of household sellers as a whole percentage, 0 to 100.</summary>
        public static int EmptyCaseChance => (int)Math.Round(Math.Max(0f, Math.Min(100f, SchlichtMod.EmptyCaseChance.Value)));

        /// <summary>
        /// Grid size (in cells) of a vanilla item, read from a throwaway instance. Vanilla shapes come from the sprite,
        /// so this follows the game if an update redraws the item. Falls back to `fallback` if anything goes wrong.
        /// </summary>
        public static (int w, int h) MeasureVanilla(string id, int fallbackW, int fallbackH)
        {
            GameItem probe = null;
            try
            {
                probe = DirectoryMaster.Item(id);
                var s = probe?.shape;
                if (s == null) return (fallbackW, fallbackH);
                return (Math.Max(1, s.width), Math.Max(1, s.height));
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not measure '" + id + "': " + e.Message);
                return (fallbackW, fallbackH);
            }
            finally
            {
                try { probe?.Destroy(); } catch (Exception) { }
            }
        }

        /// <summary>
        /// ModHelper.SpawnItem only creates the item, so place it ourselves: player inventory first, then the back
        /// counter, then the front counter. Dev menu only.
        /// </summary>
        public static void SpawnAndPlace(string id)
        {
            GameItem item = null;
            try { item = ModHelper.SpawnItem(id); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] spawn of '" + id + "' failed: " + e); return; }
            Place(item, id);
        }

        /// <summary>Places an already created item like SpawnAndPlace does. Dev menu only.</summary>
        public static void Place(GameItem item, string id)
        {
            try
            {
                if (item == null) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not create '" + id + "'"); return; }
                var shop = EmporiumEntry.Instance;
                if (shop != null)
                    foreach (var grid in new[] { shop.invElement, shop.backInvinvElement, shop.frontInvinvElement })
                        if (grid != null && GraphUtils.TryAcceptAll(grid, item, -1) == 0) return;
                item.Destroy();
                UnityEngine.Debug.LogWarning("[SchlichtSoehne] no room for '" + id + "' in the inventory or on the counters");
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] spawn of '" + id + "' failed: " + e); }
        }
    }
}
