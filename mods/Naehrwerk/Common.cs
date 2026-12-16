using HarmonyLib;
using UnityEngine;

namespace Naehrwerk
{
    /// <summary>Texts and the company brand every Nährwerk AG item carries.</summary>
    internal static class Common
    {
        public static string L(string key, params object[] args) => ModHelper.GetLocalized(NaehrwerkMod.ModId, key, args);

        public static readonly RenderHandler.ColorPalette NoColor = (RenderHandler.ColorPalette)(-1);

        /// <summary>The manufacturer id every Nährwerk mod puts on its items (GameItem.EnableManufacturer).
        /// The game prints only its own manufacturers; AdvancedUI shows ours in its header through the `manufacturers` entry
        /// in source-routes.json (owner, 2026-12-16). No patches: other mods must read the real manufacturer (Kuon's
        /// medicine mod picks the signature isotope by it).</summary>
        public const string Manufacturer = "naehrwerk";

        public static GameItem Brand(GameItem item)
        {
            item?.EnableManufacturer(Manufacturer);
            return item;
        }

        public static void Sell(GameItem item)
        {
            if (item != null && PlayerStore.Instance != null)
                PlayerStore.Instance.AddDirectSellingItemToTable(item, false, false, false, 0);
        }
    }
}
