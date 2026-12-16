using System;
using System.Collections.Generic;
using static FoodPrinter.Common;

namespace FoodPrinter
{
    /// <summary>
    /// Caffeine, narcotics and poison in a cube (owner, 2026-11-28): labels, item types and contraband status the
    /// way the Nutrient Bar Dispenser marks its bars (NutrientBarDispenser.Bars.ApplyLabels / ContrabandLevel and
    /// BarMath, read from its DLL; its classes are internal, so the rules are copied here).
    ///   Scores: euphoria = sum of µl x Liquid.euphoria, lethality = sum of µl x Liquid.lethality, caffeine = µl.
    ///   Caffeine label: Mild / Strong / Extreme from 1 / 2 / 4 ml.
    ///   Euphoria: weak .. extreme from scores 750 / 1000 / 1600 / 2200, item types NARCOTIC and SUBSTANCE.
    ///   Poison: lethality 750+ (level 1) / 1000+ (level 2, "lethal" label), item type POISON.
    /// Unlike the dispenser's bars these labels carry NO value bonus (owner, 2026-11-28): a ZuFeSa's value comes
    /// only from its calories and its grade; the purity law is absolute.
    ///   Contraband (ContrabandHelper.InitContrabandItem): a controlled liquid with µl x max(euphoria, lethality)
    ///   of at least 75 gives its level (Fanta and nightmare caps 3, dream caps and Zyanide 2); otherwise a lethal
    ///   poison (level 2) gives 2. Caffeine is legal. In the game every euphoric liquid is a controlled one.
    /// A bar is 250-1000 kcal; a cube can be far bigger, so label strength (caffeine, euphoria, poison) is measured
    /// per 500 kcal of cube. Contraband goes by the absolute amount: any real dose is illegal.
    /// With Nutrient Bars Diet Expansion (DietExpansion) three more labels, with its value bonus: Alcohol
    /// infusion (Strong makes the cube a Substance), dietary fiber, and Ketogenic Diet (a Keto Cube with it is a
    /// Medical item).
    /// </summary>
    internal static class Substances
    {
        public const string CaffeineLabel = "foodprinter_caffeine";
        public const string EuphoriaLabel = "foodprinter_euphoria";
        public const string PoisonLabel = "foodprinter_poison";
        public const string AlcoholLabel = "foodPrinterAlcohol";
        public const string KetoDietLabel = "foodPrinterKetoDiet";
        public const string FiberLabel = "foodPrinterFiber";

        private static readonly int[] CaffeineUl = { 1000, 2000, 4000 };
        private static readonly int[] EuphoriaScores = { 750, 1000, 1600, 2200 };
        private static readonly Dictionary<string, int> ControlledLevels = new Dictionary<string, int>
        {
            { "fanta", 3 }, { "nightmare_extract", 3 }, { "nightmare_cap_mush", 3 },
            { "dream_cap_extract", 2 }, { "dream_cap_mush", 2 }, { "zyanide", 2 },
        };

        private static int Level(double value, int[] thresholds)
        {
            int level = 0;
            for (int i = 0; i < thresholds.Length; i++) if (value >= thresholds[i]) level = i + 1;
            return level;
        }

        private static int ToxicLevel(double score) => score >= 1000 ? 2 : (score >= 750 ? 1 : 0);

        public static void Apply(GameItem cube, Dictionary<string, long> contents, int kcal, Nutrition.Makeup makeup)
        {
            double euphoria = 0, lethality = 0; long caffeine = 0;
            int contraband = 0;
            foreach (var kv in contents)
            {
                if (kv.Value <= 0) continue;
                var liquid = Liquid.GetLiquidFromId(kv.Key);
                if (liquid == null) continue;
                euphoria += kv.Value * liquid.euphoria;
                lethality += kv.Value * liquid.lethality;
                if (kv.Key == "caffeine") caffeine += kv.Value;
                if (ControlledLevels.TryGetValue(kv.Key, out int lvl)
                    && kv.Value * Math.Max(liquid.euphoria, liquid.lethality) >= 75)
                    contraband = Math.Max(contraband, lvl);
            }

            // Strength per 500 kcal of cube (a cube can hold many bars' worth).
            double per500 = 500.0 / Math.Max(250, kcal);
            int caffeineLevel = Level(caffeine * per500, CaffeineUl);
            int euphoriaLevel = Level(euphoria * per500, EuphoriaScores);
            int toxicLevel = ToxicLevel(lethality * per500);
            if (contraband == 0 && ToxicLevel(lethality) >= 2) contraband = 2;

            cube.RemoveItemFeatureByID(CaffeineLabel);
            cube.RemoveItemFeatureByID(EuphoriaLabel);
            cube.RemoveItemFeatureByID(PoisonLabel);
            cube.RemoveItemFeatureByID(AlcoholLabel);
            cube.RemoveItemFeatureByID(KetoDietLabel);
            cube.RemoveItemFeatureByID(FiberLabel);

            if (caffeineLevel > 0)
                AddLabel(cube, CaffeineLabel, L("caffeine_" + caffeineLevel));

            int alcoholTier = makeup?.AlcoholTier ?? 0;
            if (alcoholTier > 0) AddLabel(cube, AlcoholLabel, L("alcoholTier" + alcoholTier), DietExpansion.AlcoholValue(alcoholTier));

            int fiberTier = makeup?.FiberTier ?? 0;
            if (fiberTier > 0) AddLabel(cube, FiberLabel, L("fiberTier" + fiberTier), DietExpansion.FiberValue(fiberTier));

            if (euphoriaLevel > 0)
            {
                AddLabel(cube, EuphoriaLabel, EuphoriaName(euphoriaLevel));
                cube.SetGameItemType("NARCOTIC");
            }
            else cube.RemoveGameItemType("NARCOTIC");
            if (euphoriaLevel > 0 || alcoholTier >= 3) cube.SetGameItemType("SUBSTANCE");
            else cube.RemoveGameItemType("SUBSTANCE");

            int ketoTier = makeup?.KetoTier ?? 0;
            if (ketoTier > 0) AddLabel(cube, KetoDietLabel, L("ketoDiet" + ketoTier), DietExpansion.KetoValue(ketoTier));
            if (ketoTier > 0 && makeup.Recipe == Nutrition.Recipe.Keto) cube.SetGameItemType("MEDICAL");
            else cube.RemoveGameItemType("MEDICAL");

            if (toxicLevel > 0)
            {
                cube.SetGameItemType("POISON");
                if (toxicLevel >= 2)
                    AddLabel(cube, PoisonLabel, LocHelper.GetLocalizedMechanic("mech_scanner_toxicity_lethal", Array.Empty<object>()));
            }
            else cube.RemoveGameItemType("POISON");

            if (contraband > 0) ContrabandHelper.InitContrabandItem(cube, contraband);
            else if (ContrabandHelper.IsContraband(cube)) ContrabandHelper.RemoveContrabandStatus(cube);
        }

        private static string EuphoriaName(int level)
        {
            switch (level)
            {
                case 1: return LocHelper.GetLocalizedMechanic("mech_scanner_euphoria_weak", Array.Empty<object>());
                case 2: return LocHelper.GetLocalizedMechanic("mech_scanner_euphoria_mild", Array.Empty<object>());
                case 3: return LocHelper.GetLocalizedMechanic("mech_scanner_euphoria_strong", Array.Empty<object>());
                default: return LocHelper.GetLocalizedMechanic("mech_scanner_euphoria_extreme", Array.Empty<object>());
            }
        }

        /// <summary>A label built like the dispenser's Bars.AddLabel. percent 0 = information only (Food Cubes' labels,
        /// owner 2026-11-28); otherwise the game lists "(value +N%)" and applies it to the base value, like the grade
        /// label (Cubes.SetQualityLabel). The Diet Expansion labels (alcohol, fiber, Ketogenic Diet) carry its values.</summary>
        private static void AddLabel(GameItem cube, string id, string name, int percent = 0)
        {
            if (string.IsNullOrEmpty(name)) return;
            var label = new ItemFeature(ItemFeature.FeatureType.Normale);
            label.identifier = id;
            label.category = id;
            label.valueStage = ItemFeature.ValueStage.Innate;
            label.SetPublicDisplay(name);
            label.SetActualDisplay(name);
            label.isFeatureMatch = true;
            if (percent != 0)
            {
                label.SetValueModifier(percent);
                label.SetPreExposedValueMod(percent, true);
            }
            cube.AddItemFeature(label);
        }
    }
}
