using System;
using System.Collections.Generic;
using static FoodPrinter.Common;

namespace FoodPrinter
{
    /// <summary>
    /// ZuFeSa cubes: one item id per size (the size is the item's shape, which comes from its sprite,
    /// and saves rebuild items from their id). Contents, calories, grade and value are per item and saved
    /// in its tags and liquid parts.
    /// Keto Cubes (with Nutrient Bars Diet Expansion; owner, 2026-12-03) are a second family of ids,
    /// foodPrinterKetoCube1..4, with their own sprites, texts and purity law (Nutrition.Recipe.Keto). They are always
    /// registered, so saved Keto Cubes still load without Diet Expansion; only printing them needs it.
    /// </summary>
    internal static class Cubes
    {
        private const string IdPrefix = "foodprinter_cube_";      // + side (1..4); also the sprite name
        private const string KetoIdPrefix = "foodPrinterKetoCube"; // + side (1..4); also the sprite name
        private const string MeatTag = "MEAT_FOOD_TAG";           // the game's meat-food flag (FoodItemHelper.IsMeatFood)
        // Written for saves and other mods to read (the dispenser's NutriScan reads the liquids, not these).
        private const string KcalTag = "FOODPRINTER_KCAL_INT";
        private const string GradeTag = "FOODPRINTER_GRADE_INT";  // grade + 1 (0 = Trash Grade)
        private const string TrashTag = "FOODPRINTER_TRASH_BP_INT";
        private const string UnitsTag = "FOODPRINTER_UNITS_INT";  // volume in 150 ml units (1..64)
        private const string QualityLabel = "foodprinter_quality";   // item feature id and category of the grade label

        public static string IdFor(int side, Nutrition.Recipe recipe = Nutrition.Recipe.ZuFeSa)
            => (recipe == Nutrition.Recipe.Keto ? KetoIdPrefix : IdPrefix) + Nutrition.ClampSide(side);

        public static bool IsKeto(GameItem cube) => cube != null && cube.identifier != null && cube.identifier.StartsWith(KetoIdPrefix, StringComparison.Ordinal);

        public static void Register(ModItemDirectory dir)
        {
            for (int side = Nutrition.MinSide; side <= Nutrition.MaxSide; side++)
            {
                int s = side; // captured per size
                dir.Add(IdFor(s), () => Create(s));
                dir.Add(IdFor(s, Nutrition.Recipe.Keto), () => Create(s, Nutrition.Recipe.Keto));
            }
        }

        /// <summary>Text key per family: ZuFeSas use cube_*, Keto Cubes ketoCube* (name, Desc, Flavor, FlavorGourmet).</summary>
        private static string Key(Nutrition.Recipe recipe, string part)
        {
            if (recipe != Nutrition.Recipe.Keto) return "cube_" + part;
            switch (part)
            {
                case "name": return "ketoCubeName";
                case "desc": return "ketoCubeDesc";
                case "flavor": return "ketoCubeFlavor";
                default: return "ketoCubeFlavorGourmet";
            }
        }

        /// <summary>Factory: a full cube (side^3 units) of pure ingredients at the default utilisation. The printer then sets the real makeup.</summary>
        public static GameItem Create(int side, Nutrition.Recipe recipe = Nutrition.Recipe.ZuFeSa)
        {
            var cube = NewItem(IdFor(side, recipe));                                 // 16 px per cell
            cube.name = L(Key(recipe, "name"));
            cube.shortDescription = L(Key(recipe, "desc"));

            var pure = new Dictionary<string, long>();
            int units = side * side * side;
            var kept = Nutrition.KeptUl(units, recipe);
            if (kept[0] > 0) pure[Liquid.LIQUID_SUGAR] = kept[0];
            pure[Liquid.LIQUID_PROTEIN] = kept[1];
            pure[Liquid.LIQUID_FAT] = kept[2];
            pure[Liquid.LIQUID_MINERAL] = kept[3];
            var makeup = Nutrition.Analyse(pure, Nutrition.UtilDefault, recipe, DietExpansion.On);

            FoodItemHelper.InitFoodItem(cube, Math.Max(1, makeup.Kcal), false, false);
            // Chem item: holds its liquids, so blenders, the dispenser's NutriScan and its grading read the real makeup.
            ChemicalHelper.InitChemItem(cube, true, false);
            AudioHelper.InitFoodAudio(cube);

            Configure(cube, units, pure, makeup);
            return cube;
        }

        /// <summary>Contents, calories, grade, value and item types. Called by the factory and after printing.</summary>
        public static void Configure(GameItem cube, int units, Dictionary<string, long> contents, Nutrition.Makeup makeup)
        {
            int kcal = makeup.Kcal, grade = makeup.Grade;
            WriteInt(cube, UnitsTag, Nutrition.ClampUnits(units));
            WriteInt(cube, KcalTag, kcal);
            WriteInt(cube, "CALORIE_VALUE_TAG", kcal);
            WriteInt(cube, GradeTag, grade + 1);
            WriteInt(cube, TrashTag, makeup.TrashBp);

            ChemicalHelper.RemoveAllLiquid(cube);
            foreach (var kv in contents)
                if (kv.Value > 0) ChemicalHelper.SetChemContentUL(cube, kv.Key, (int)Math.Min(int.MaxValue, kv.Value));

            // Food unless it is so full of trash it no longer counts as food (dispenser: over 15 %).
            // Luxury item only at Gourmet Grade, like the dispenser's bars (owner, 2026-11-27).
            if (grade == Nutrition.GradeTrash)
            {
                cube.RemoveGameItemType("FOOD");
                cube.RemoveGameItemType("PROCESSED_FOOD");
            }
            else
            {
                cube.SetGameItemType("FOOD");
                cube.SetGameItemType("PROCESSED_FOOD");
            }
            if (grade == Nutrition.GradeGourmet) cube.SetGameItemType("LUXURY_ITEM");
            else cube.RemoveGameItemType("LUXURY_ITEM");

            // Keto Cubes follow Diet Expansion's Keto bars: Deluxe and Gourmet are Treats, the Ketogenic Diet label makes
            // them Medical items (set in Substances.Apply). Meat for animal feed: the game's own meat-food flag.
            bool keto = makeup.Recipe == Nutrition.Recipe.Keto;
            if (keto && grade >= 5) cube.SetGameItemType("TREAT");
            else cube.RemoveGameItemType("TREAT");
            if (makeup.Meat) cube.EnableTag(MeatTag);
            else if (cube.IsTag(MeatTag)) cube.DisableTag(MeatTag);

            // Gourmet cubes get their own flavour text, like the dispenser's gourmet bars (the game saves flavour text).
            cube.flavorText = L(Key(makeup.Recipe, grade == Nutrition.GradeGourmet ? "flavor_gourmet" : "flavor"));

            cube.SetValue(Nutrition.CubeBaseValue(makeup.Kcal, FoodPrinterMod.ValuePer500Kcal.Value));
            SetQualityLabel(cube, grade);
            // Caffeine, narcotics, poison: labels, item types, contraband (like the dispenser's bars).
            Substances.Apply(cube, contents, kcal, makeup);
        }

        /// <summary>
        /// The grade as a label, the way the Nutrient Bar Dispenser adds its labels (Bars.AddLabel): a plain item
        /// feature with the grade name and its value percent. The game lists it under "Labels" with "(value +N%)"
        /// and applies the percent to the base value. Saved and restored with the item's features.
        /// </summary>
        private static void SetQualityLabel(GameItem cube, int grade)
        {
            cube.RemoveItemFeatureByID(QualityLabel);
            string name = GradeName(grade);
            int percent = Nutrition.GradePercent(grade);
            var label = new ItemFeature(ItemFeature.FeatureType.Normale);
            label.identifier = QualityLabel;
            label.category = QualityLabel;
            label.valueStage = ItemFeature.ValueStage.Innate;
            label.SetPublicDisplay(name);
            label.SetActualDisplay(name);
            label.isFeatureMatch = true;
            label.SetValueModifier(percent);
            label.SetPreExposedValueMod(percent, true);
            cube.AddItemFeature(label);
        }

        /// <summary>Localized grade name ("Gourmet Grade", ...). Keys grade_trash, grade_0..grade_6.</summary>
        public static string GradeName(int grade)
            => L(grade == Nutrition.GradeTrash ? "grade_trash" : "grade_" + Math.Max(0, Math.Min(6, grade)));
    }
}
