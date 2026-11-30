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

        /// <summary>The game only prints its own manufacturers; print "Nährwerk AG" like them, underlined, in gold.
        /// Lives here only, so items of all Nährwerk mods get exactly one line.
        ///
        /// The game's own DisplayManufacturer writes the line, not this mod: AdvancedUI
        /// (tinyblack.advancedui.prototype) puts a manufacturer in the top right of its tooltip header only when the
        /// game's code wrote it (it walks the stack and files lines written from a mod assembly under "Other"). So
        /// the prefix hands DisplayManufacturer a vanilla stand-in id, ClientNamePatch swaps the stand-in's name for
        /// ours and GoldPatch its colour for gold. The vanilla line has the same shape as ours (a space, then an
        /// underlined line), so tooltips without AdvancedUI look as before. No reflection: the mod loader stops mods
        /// that use undeclared reflection.</summary>
        [HarmonyPatch(typeof(GameItem), nameof(GameItem.DisplayManufacturer))]
        internal static class DisplayManufacturerPatch
        {
            internal const RenderHandler.ColorPalette Gold = (RenderHandler.ColorPalette)0xCCB987;

            /// <summary>Vanilla manufacturer whose branch writes our line, and the name key that branch looks up.</summary>
            private const string StandIn = "pastel";
            internal const string StandInNameKey = "corpo_name_pastel";

            /// <summary>Our company name while DisplayManufacturer runs with the stand-in for a Nährwerk item, else null.</summary>
            internal static string swappedName;

            static void Prefix(ref string manufacturer, out bool __state)
            {
                __state = manufacturer == Manufacturer;
                if (!__state) return;
                swappedName = L("manufacturerNaehrwerk");
                manufacturer = StandIn;
            }

            /// <summary>A finalizer runs even if DisplayManufacturer throws, so the swap never leaks into other calls.</summary>
            static void Finalizer(bool __state)
            {
                if (__state) swappedName = null;
            }
        }

        /// <summary>Gives the stand-in branch of DisplayManufacturer our company name (see DisplayManufacturerPatch).</summary>
        [HarmonyPatch(typeof(LocHelper), nameof(LocHelper.GetLocalizedClientName))]
        internal static class ClientNamePatch
        {
            static void Postfix(string key, ref string __result)
            {
                if (DisplayManufacturerPatch.swappedName != null && key == DisplayManufacturerPatch.StandInNameKey)
                    __result = DisplayManufacturerPatch.swappedName;
            }
        }

        /// <summary>Gives the stand-in's line our gold (see DisplayManufacturerPatch).</summary>
        [HarmonyPatch(typeof(RichTextBuilder), nameof(RichTextBuilder.AddLine))]
        internal static class GoldPatch
        {
            static void Prefix(string text, ref RenderHandler.ColorPalette color)
            {
                string name = DisplayManufacturerPatch.swappedName;
                if (name != null && text == name) color = DisplayManufacturerPatch.Gold;
            }
        }
    }
}
