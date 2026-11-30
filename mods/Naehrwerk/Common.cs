using System.Collections;
using System.Reflection;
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
        /// gold. Lives here only, so items of all Nährwerk mods get exactly one line.
        ///
        /// AdvancedUI (tinyblack.advancedui.prototype) shows the manufacturer in the top right of its tooltip header,
        /// but only for text the game's own DisplayManufacturer writes: it walks the stack and files lines written
        /// from a mod assembly under "Other". So while AdvancedUI is running, the game's own code writes our line:
        /// the prefix hands DisplayManufacturer a vanilla stand-in id, ClientNamePatch swaps the stand-in's name
        /// for "Nährwerk AG", and the postfix recolours that slice gold. Without AdvancedUI we add the line ourselves.</summary>
        [HarmonyPatch(typeof(GameItem), nameof(GameItem.DisplayManufacturer))]
        internal static class DisplayManufacturerPatch
        {
            private const RenderHandler.ColorPalette Gold = (RenderHandler.ColorPalette)0xCCB987;

            /// <summary>Vanilla manufacturer whose branch writes our line, and the name key that branch looks up.</summary>
            private const string StandIn = "pastel";
            internal const string StandInNameKey = "corpo_name_pastel";

            /// <summary>True only while DisplayManufacturer runs with the stand-in for a Nährwerk item.</summary>
            internal static bool swapping;

            static void Prefix(ref string manufacturer, out bool __state)
            {
                __state = manufacturer == Manufacturer && AdvancedUi.Active;
                if (!__state) return;
                manufacturer = StandIn;
                swapping = true;
            }

            static void Postfix(RichTextBuilder builder, string manufacturer, bool __state)
            {
                if (builder == null) return;
                if (__state)
                {
                    Recolour(builder, L("manufacturerNaehrwerk"));
                    return;
                }
                if (manufacturer != Manufacturer) return;
                builder.AddLine(L("manufacturerNaehrwerk"), true, Gold, false, false, true, false, NoColor, NoColor, NoColor);
            }

            static void Finalizer(bool __state)
            {
                if (__state) swapping = false;
            }

            private static readonly FieldInfo SlicesField = AccessTools.Field(typeof(RichTextBuilder), "slices");
            private static FieldInfo textField, colorField;

            /// <summary>Sets the colour of the slice the game just wrote for our name (same slice object, so
            /// AdvancedUI keeps it in the header).</summary>
            private static void Recolour(RichTextBuilder builder, string name)
            {
                if (!(SlicesField?.GetValue(builder) is IList slices)) return;
                for (int i = slices.Count - 1; i >= 0 && i >= slices.Count - 4; i--)
                {
                    object slice = slices[i];
                    if (slice == null) continue;
                    if (textField == null)
                    {
                        textField = AccessTools.Field(slice.GetType(), "text");
                        colorField = AccessTools.Field(slice.GetType(), "color");
                        if (textField == null || colorField == null) return;
                    }
                    if ((string)textField.GetValue(slice) != name) continue;
                    colorField.SetValue(slice, Gold);
                    return;
                }
            }
        }

        /// <summary>Gives the stand-in branch of DisplayManufacturer our company name (see DisplayManufacturerPatch).</summary>
        [HarmonyPatch(typeof(LocHelper), nameof(LocHelper.GetLocalizedClientName))]
        internal static class ClientNamePatch
        {
            static void Postfix(string key, ref string __result)
            {
                if (DisplayManufacturerPatch.swapping && key == DisplayManufacturerPatch.StandInNameKey)
                    __result = L("manufacturerNaehrwerk");
            }
        }

        /// <summary>Whether AdvancedUI is loaded and switched on (its internal flag Runtime.Enabled, read by reflection
        /// because we have no reference to it). Looked up once, at the first tooltip, when all mods are loaded.</summary>
        private static class AdvancedUi
        {
            private static bool looked;
            private static FieldInfo enabled;

            public static bool Active
            {
                get
                {
                    if (!looked)
                    {
                        looked = true;
                        var runtime = AccessTools.TypeByName("AdvancedUI.Prototype.Runtime");
                        if (runtime != null) enabled = AccessTools.Field(runtime, "Enabled");
                    }
                    return enabled != null && enabled.GetValue(null) is bool on && on;
                }
            }
        }
    }
}
