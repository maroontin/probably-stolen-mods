using System;
using UnityEngine;

namespace UnholyMeatObelisk
{
    /// <summary>The pressed block: built like the vanilla Compacted Junk (MaterialCompactorHelper.CreateCompacted), but food.</summary>
    internal static class Obelisk
    {
        public const string Id = "unholyMeatObelisk";
        public const string MaterialId = "processed_meat";                           // Peat
        public const string ToolId = MaterialCompactorHelper.SCRAP_COMPACTOR_ID;

        private const int CanValue = 25;                                             // vanilla Peat
        private const int CanCalories = 800;                                         // vanilla Peat
        private const float CanKilograms = 0.75f;                                    // a full obelisk weighs 15 kg

        /// <summary>The compactor's table entry for Peat. The game's own table is private, so the patches hand this out.</summary>
        public static readonly MaterialCompactorHelper.Kind Kind =
            new MaterialCompactorHelper.Kind(ToolId, ToolId, MaterialId, CanValue, Id, Id);

        public static GameItem Create()
        {
            var item = ItemDirectory.CreateEmptyItem(Id).SetSpriteAndShapeFromMod(UnholyMeatObeliskMod.ModId, Id);
            item.name = UnholyMeatObeliskMod.L("obeliskName");
            item.shortDescription = UnholyMeatObeliskMod.L("obeliskDesc");
            item.flavorText = UnholyMeatObeliskMod.L("obeliskFlavor");
            item.SetGameItemType("FOOD");
            item.SetGameItemType("PROCESSED_FOOD");
            item.unitValue = CanValue;
            item.EnableTag(MaterialCompactorHelper.COMPACTED_TAG);
            item.ModifyTag(MaterialCompactorHelper.COMPACTED_COUNT_INT, state => state.Enable().SetInt(1));
            // Still counts as canned, like the Peat in it: fish and animals leave it alone.
            FoodItemHelper.InitFoodItem(item, CanCalories, isCanned: true, isMeat: true);
            item.mayActivateSlotItemFunc = (self, inventory, slot) => GeneralHelper.IsItemOwned(self);
            item.canActivateSlotItemFunc = (self, inventory, slot) => GeneralHelper.IsItemOwned(self);
            item.onActivateSlotItemFunc = (self, inventory, slot) => MaterialCompactorHelper.TakeOneOut(self);
            AudioHelper.InitMeaty(item);
            return item;
        }

        /// <summary>Dev menu only.</summary>
        public static GameItem CreateFull()
        {
            var item = DirectoryMaster.Item(Id);
            item.unitValue = (long)CanValue * MaterialCompactorHelper.MAX_STACK;
            item.ModifyTag(MaterialCompactorHelper.COMPACTED_COUNT_INT, state => state.Enable().SetInt(MaterialCompactorHelper.MAX_STACK));
            SetCalories(item, MaterialCompactorHelper.MAX_STACK);
            return item;
        }

        public static void SetCalories(GameItem obelisk, int cans) =>
            obelisk.ModifyTag(FoodItemHelper.CALORIE_VALUE_TAG, state => state.Enable().SetInt(CanCalories * cans));

        public static void OnTooltip(RichTextBuilder builder, GameItem item)
        {
            if (item == null) return;
            if (item.identifier == Id)
                builder.AddLine(UnholyMeatObeliskMod.L("obeliskMass", (MaterialCompactorHelper.GetCount(item) * CanKilograms).ToString("0.##")),
                    ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
            else if (item.identifier == ToolId)
                builder.AddLine(UnholyMeatObeliskMod.L("compactorHint", MaterialCompactorHelper.MaterialName(Kind),
                    UnholyMeatObeliskMod.L("obeliskName"), MaterialCompactorHelper.MAX_STACK), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
        }
    }
}
