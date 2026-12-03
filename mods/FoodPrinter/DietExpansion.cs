using System;

namespace FoodPrinter
{
    /// <summary>
    /// Optional support for Nutrient Bars Diet Expansion (BLKCandy, `blkc_nutrient_bars_diet_expansion`, Workshop
    /// 3848551152; owner, 2026-12-03). Its rules only reach the dispenser's bars (every one of its patches checks
    /// NutrientBarDispenser.Bars.IsBarId), so cubes get the same rules here, copied from its version 2.0.0
    /// (blkc_AlcoholMath, blkc_KetoMath, blkc_MeatMath; its classes are public but not called, so Food Cubes runs
    /// without it). Only while it is installed and enabled:
    ///   - Alcohol has 5 kcal per ml and counts for the calories and the macro shares.
    ///     Alcohol infusion label by its share of the calories: Mild from 1.5 %, Medium from 3.5 %, Strong from 5.5 %
    ///     (its book rounds to 2 / 4 / 6 %); Strong makes the cube a Substance. The label raises the value by 10 / 19 /
    ///     28 % like on Diet Expansion's bars (blkc_AlcoholMath.ValuePercent; owner, 2026-12-03).
    ///   - Ketogenic Diet label by the carbs' share of the calories: I up to 5.5 %, II up to 3.5 %, III up to 1.5 %
    ///     (book: under 5 / 3 / 1 %). A Keto Cube with the label is a Medical item, a Keto Cube of Deluxe or Gourmet
    ///     Grade a Treat (Diet Expansion: Keto bars). The label raises the value by 28 / 55 / 82 % like on Diet
    ///     Expansion's bars (blkc_KetoMath.ValuePercent; owner, 2026-12-03), on every cube that earns it.
    ///   - Counts as meat (MEAT_FOOD_TAG, read by FoodItemHelper.IsMeatFood for animal feed) with at least 28.5 %
    ///     protein and 24.5 % fat of the calories (book: about 29 / 25 %), or half the calories from liquid meat.
    ///   - The Food Printer gets a recipe switch for Keto Cubes (Nutrition.Recipe.Keto).
    /// Food Cubes' own labels (caffeine, euphoria, poison) stay information only (owner, 2026-11-28).
    /// </summary>
    internal static class DietExpansion
    {
        public const string ModId = "blkc_nutrient_bars_diet_expansion";

        /// <summary>Installed and enabled. Read each time: a mod can be switched off in the Mods menu.</summary>
        public static bool On
        {
            get
            {
                try { return ModLoader.Mods.Exists(m => m?.Manifest != null && m.Manifest.ID == ModId && m.IsEnabled); }
                catch (Exception) { return false; }
            }
        }

        public const int AlcoholMkcalPerUl = 5;
        private static readonly int[] AlcoholPermille = { 15, 35, 55 };   // Mild, Medium, Strong (at least)
        private static readonly int[] AlcoholValuePercent = { 10, 19, 28 }; // Mild, Medium, Strong (blkc_AlcoholMath.ValuePercent)
        private static readonly int[] KetoPermille = { 55, 35, 15 };      // Diet I, II, III (at most)
        private static readonly int[] KetoValuePercent = { 28, 55, 82 };  // Diet I, II, III (blkc_KetoMath.ValuePercent)
        private const int MeatProteinPermille = 285, MeatFatPermille = 245, MeatLiquidPermille = 500;

        /// <summary>0 none, 1 Mild, 2 Medium, 3 Strong (blkc_AlcoholMath.Tier).</summary>
        public static int AlcoholTier(long alcoholMkcal, long totalMkcal)
        {
            if (alcoholMkcal <= 0 || totalMkcal <= 0) return 0;
            for (int t = AlcoholPermille.Length; t >= 1; t--)
                if (alcoholMkcal * 1000 >= AlcoholPermille[t - 1] * totalMkcal) return t;
            return 0;
        }

        /// <summary>0 none, 1..3 Ketogenic Diet I..III (blkc_KetoMath.Tier; the total includes alcohol).</summary>
        public static int KetoTier(long carbsMkcal, long totalMkcal)
        {
            if (totalMkcal <= 0) return 0;
            long carbs = Math.Max(0, carbsMkcal);
            for (int t = KetoPermille.Length; t >= 1; t--)
                if (carbs * 1000 <= KetoPermille[t - 1] * totalMkcal) return t;
            return 0;
        }

        /// <summary>Value percent of the alcohol infusion label for tier 1..3, 0 for none.</summary>
        public static int AlcoholValue(int tier) => tier >= 1 && tier <= AlcoholValuePercent.Length ? AlcoholValuePercent[tier - 1] : 0;

        /// <summary>Value percent of the Ketogenic Diet label for tier 1..3, 0 for none.</summary>
        public static int KetoValue(int tier) => tier >= 1 && tier <= KetoValuePercent.Length ? KetoValuePercent[tier - 1] : 0;

        /// <summary>blkc_MeatMath.CountsAsMeat; the total includes alcohol.</summary>
        public static bool CountsAsMeat(long proteinMkcal, long fatMkcal, long meatLiquidMkcal, long totalMkcal)
        {
            if (totalMkcal <= 0) return false;
            if (proteinMkcal * 1000 >= MeatProteinPermille * totalMkcal && fatMkcal * 1000 >= MeatFatPermille * totalMkcal) return true;
            return Math.Max(0, meatLiquidMkcal) * 1000 >= MeatLiquidPermille * totalMkcal;
        }

        /// <summary>The dispenser's liquid meats (Diet Expansion: blkc_Base.OtherMeatMkcal + RatMeatMkcal).</summary>
        public static bool IsMeatLiquid(string id) => id == "nb_meat" || id == "nb_rat_meat" || id == "nb_fish_meat";
    }
}
