using HarmonyLib;

namespace Naehrwerk
{
    /// <summary>Texts, the company brand and the manufacturer line every Nährwerk AG item shows.</summary>
    internal static class Common
    {
        public static string L(string key, params object[] args) => ModHelper.GetLocalized(NaehrwerkMod.ModId, key, args);

        public static readonly RenderHandler.ColorPalette NoColor = (RenderHandler.ColorPalette)(-1);

        /// <summary>The manufacturer id every Nährwerk mod puts on its items (GameItem.EnableManufacturer).</summary>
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

        /// <summary>The game only prints its own manufacturers; add "Nährwerk AG" in the style of Davre's line, in
        /// gold. Lives here only, so items of all Nährwerk mods get exactly one line.</summary>
        [HarmonyPatch(typeof(GameItem), nameof(GameItem.DisplayManufacturer))]
        internal static class DisplayManufacturerPatch
        {
            private const RenderHandler.ColorPalette Gold = (RenderHandler.ColorPalette)0xCCB987;

            static void Postfix(RichTextBuilder builder, string manufacturer)
            {
                if (builder == null || manufacturer != Manufacturer) return;
                builder.AddLine(L("manufacturerNaehrwerk"), true, Gold, false, false, true, false, NoColor, NoColor, NoColor);
            }
        }
    }
}
