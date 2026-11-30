using HarmonyLib;
using UnityEngine;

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

        /// <summary>
        /// The manufacturer line "Nährwerk AG" (gold, underlined, like the game's own manufacturers). Lives here only,
        /// so items of all Nährwerk mods get exactly one line.
        ///
        /// The game only prints its own manufacturers, so the game's own code prints ours through a stand-in: reading
        /// the manufacturer tag of a Nährwerk item answers "pastel" (GetTagReadonly hands out a clone, so the item
        /// keeps "naehrwerk"), DisplayManufacturer takes its Pastel branch, and that branch's name lookup answers
        /// "Nährwerk AG", with the gold as a TextMeshPro colour tag because the branch's colour is fixed.
        ///
        /// Why this way (AdvancedUI, tinyblack.advancedui.prototype, which shows manufacturers top right in its
        /// header): it renders a baseline tooltip with clean copies of the game's tooltip methods, without other
        /// mods' patches, and files every line missing from that baseline under "Other". The clean copies still call
        /// the live GetTagReadonly and GetLocalizedClientName, so these two patches reach the baseline too. Patching
        /// RichTextBuilder.Add* is avoided (AdvancedUI then distrusts its source tracking), and so is reflection
        /// (the mod loader stops mods that use undeclared reflection).
        /// </summary>
        [HarmonyPatch(typeof(GameItem), nameof(GameItem.GetTagReadonly), typeof(string))]
        internal static class ManufacturerTagPatch
        {
            private const string Tag = "manufacturer";
            private const string StandIn = "pastel";
            internal const string StandInNameKey = "corpo_name_pastel";

            /// <summary>Frame of the last stand-in hand-out, -1 when the next Pastel name lookup is a real Pastel one.</summary>
            internal static int swapFrame = -1;

            static void Postfix(string tagName, TagState __result)
            {
                if (tagName != Tag || __result == null) return;
                if (__result.valueString != Manufacturer)
                {
                    swapFrame = -1;     // any other manufacturer read: a following Pastel lookup is genuine
                    return;
                }
                __result.valueString = StandIn;
                swapFrame = Time.frameCount;
            }
        }

        /// <summary>Gives the stand-in branch of DisplayManufacturer our company name (see ManufacturerTagPatch).
        /// Only the first Pastel lookup in the frame of a stand-in hand-out, so real Pastel names stay untouched.</summary>
        [HarmonyPatch(typeof(LocHelper), nameof(LocHelper.GetLocalizedClientName))]
        internal static class ClientNamePatch
        {
            static void Postfix(string key, ref string __result)
            {
                if (key != ManufacturerTagPatch.StandInNameKey || ManufacturerTagPatch.swapFrame != Time.frameCount) return;
                ManufacturerTagPatch.swapFrame = -1;
                // The line is wrapped as <color=Pastel><u>name</u></color>, and TextMeshPro takes the underline colour
                // from the colour active at <u>: close the outer underline and open ours after switching to gold.
                // The tags stay balanced and the visible text is unchanged.
                __result = "<color=#CCB987></u><u>" + L("manufacturerNaehrwerk") + "</color>";
            }
        }
    }
}
