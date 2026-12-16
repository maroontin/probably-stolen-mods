using System;

namespace FoodPrinter
{
    /// <summary>
    /// Helpers every part of the mod uses: texts, tags, tooltip lines, item creation with the Nährwerk AG brand,
    /// quick-guide notes, output grids and shop offers. Files use it with `using static FoodPrinter.Common;`.
    /// </summary>
    internal static class Common
    {
        // ---------------------------------------------------------------- texts and tags

        public static string L(string key, params object[] args) => ModHelper.GetLocalized(FoodPrinterMod.ModId, key, args);

        public static int ReadInt(GameItem item, string tag, int fallback = 0)
            => item != null && item.IsTag(tag) ? item.GetTagReadonly(tag).GetInt() : fallback;   // not ReadTagInt: missing in game build 100-Rev13 (player report 2026-11-29); the dispenser reads this way too

        /// <summary>Sets an int tag. quiet skips the item's validation (for values written while the player may be
        /// dragging the item: validating every second made a dragged machine snap back).</summary>
        public static void WriteInt(GameItem item, string tag, int value, bool quiet = false)
            => item.ModifyTag(tag, t => t.Enable().SetInt(value), quiet);

        // ---------------------------------------------------------------- tooltip lines

        private const RenderHandler.ColorPalette TipColor = (RenderHandler.ColorPalette)4367018;   // the dispenser's lines
        private const RenderHandler.ColorPalette NoColor = (RenderHandler.ColorPalette)(-1);

        public static void TipLine(RichTextBuilder b, string text)
            => b.AddLine(text, true, TipColor, false, false, false, false, NoColor, NoColor, NoColor);

        // ---------------------------------------------------------------- items

        /// <summary>An empty item with its id set from the start (liquid-container and module setup read it) and its
        /// own sprite and shape from Textures/Items (sprite defaults to the id), branded Nährwerk AG.</summary>
        public static GameItem NewItem(string id, string sprite = null)
            => Brand(ItemDirectory.CreateEmptyItem(id).SetSpriteAndShapeFromMod(FoodPrinterMod.ModId, sprite ?? id));

        /// <summary>The quick-guide post-it in a machine's note slot: texts `prefix`name / short / flavor.</summary>
        public static GameItem Note(string prefix)
        {
            var note = DirectoryMaster.Item("postit", true);
            note.name = L(prefix + "name");
            note.shortDescription = L(prefix + "short");
            note.flavorText = L(prefix + "flavor");
            note.SetGameItemType("DOCUMENT");
            note.EnableTag("IMPORTANT_TAG", false);
            note.EnableTag("MACHINE_MANUAL_TAG", false);
            note.unitValue = 0;
            return Brand(note);
        }

        /// <summary>Puts an item into an output-only grid (opened just for this, as the dispenser does). An item that
        /// does not fit is destroyed; returns whether it was placed.</summary>
        public static bool PlaceInOutput(GameGridInventory output, GameItem item)
        {
            int left;
            output.mayInventoryAddItemFunc = (i, inv) => true;
            try { left = GraphUtils.TryAcceptAll(output, item, -1); }
            finally { output.mayInventoryAddItemFunc = (i, inv) => false; }
            if (left > 0) item.Destroy();
            return left == 0;
        }

        // ---------------------------------------------------------------- shops

        /// <summary>The "shop chance" setting as a percentage roll (Inventor).</summary>
        public static int ShopChance => (int)Math.Round(Math.Max(0f, Math.Min(100f, FoodPrinterMod.InventorChance.Value)));

        public static void Sell(GameItem item)
        {
            if (item != null && PlayerStore.Instance != null)
                PlayerStore.Instance.AddDirectSellingItemToTable(item, false, false, false, 0);
        }

        // ---------------------------------------------------------------- manufacturer

        /// <summary>Manufacturer id of all Nährwerk items; the framework mod `naehrwerk` names it for AdvancedUI.</summary>
        public const string Manufacturer = "naehrwerk";

        public static GameItem Brand(GameItem item)
        {
            item?.EnableManufacturer(Manufacturer);
            return item;
        }
    }
}
