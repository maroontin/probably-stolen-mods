using System;
using System.Collections.Generic;

namespace FoodPrinter
{
    /// <summary>
    /// Pure numbers, no game calls.
    ///
    /// Recipe (owner, 2026-11-27): the cube is defined by its VOLUME, and its calories follow from what is in it
    /// (the dispenser works the other way round: calories first, then the bar).
    /// The player picks the VOLUME in 150 ml units (1 to 64, i.e. 150 ml to 9.6 l; owner, 2026-11-27). The cube is
    /// the smallest one that holds it, sizes growing in 3D: a side-s cube holds up to s^3 units, so
    ///   1x1 up to 150 ml, 2x2 up to 1,200 ml, 3x3 up to 4,050 ml, 4x4 up to 9,600 ml.
    /// Each 150 ml unit is always taken from the four tanks in fixed amounts, whatever they hold:
    ///   sugar 50 ml, protein + fat 50 ml (30.769 / 19.231 ml, i.e. 8 : 5, so both carry the same calories),
    ///   minerals ("salt") 50 ml.
    /// With pure ingredients that is 1/3 sugar, 1/3 protein and fat, 1/3 salt, about 608 kcal per 150 ml, and
    /// protein 25.3 / carbs 49.4 / fat 25.3 % of the calories: the dispenser's "Ideal" balance band.
    /// Calories are not capped (four tanks of fat: 8 kcal per ml). Price and energy go by volume. Lower utilisation
    /// draws more from the tanks (the surplus is wasted) and raises the quality grade, like the dispenser's bars.
    ///
    /// Grading (owner, 2026-11-27, second version): the ZuFeSa purity law is the main factor, the dispenser's
    /// macro balance a secondary one. Both are rated Ideal .. One-sided (BalanceLimits) and their grade steps ADD UP:
    ///   purity law (by volume: 1/3 sugar, 1/3 protein + fat, 1/3 salt)  +2 / 0 / -2 / -4 / -6
    ///   macros (by calories: 25 % protein, 50 % carbs, 25 % fat)         0 / -1 / -1 / -2 / -2
    ///   step = 1 + (100 - Utilization) / 5 + both, clamped 0..9, then the dispenser's StepGrade table
    ///   (step 0 = Gutter). Gourmet therefore needs both Ideal AND 70 % Utilization. Trash caps as before.
    /// Price (owner, 2026-11-27): by calories like the dispenser's bars (value per 500 kcal, uncapped), grade on top.
    ///
    /// Grading tables, calories per liquid and the trash list are copied from the dispenser's BarMath/Slush
    /// (read from NutrientBarDispenser.dll 2.4; its classes are internal, so they cannot be called).
    /// Liquids are counted in µl.
    ///
    /// Keto Cubes (owner, 2026-12-03; only with Nutrient Bars Diet Expansion, see DietExpansion): the printer's second
    /// recipe. The FeSa purity law (ZuFeSa without the Zucker): by volume two thirds protein + fat, one third salt, no
    /// sugar. Each 150 ml unit takes protein 34.783 ml + fat 65.217 ml (8 : 15, so protein carries a quarter of the
    /// calories and fat three quarters: Diet Expansion's Keto target 25 / 0 / 75) and salt 50 ml, about 696 kcal; the
    /// sugar tank is not used. The macro balance measures protein and fat against 25 / 75 only
    /// (Diet Expansion 2.2: no carb target, alcohol left out); grading works as for ZuFeSas.
    /// </summary>
    internal static class Nutrition
    {
        public const int MinSide = 1, MaxSide = 4;                 // 1x1, 2x2, 3x3, 4x4 cells
        public const int MinUnits = 1, MaxUnits = MaxSide * MaxSide * MaxSide;   // 150 ml .. 9,600 ml

        // Tank order everywhere: sugar, protein, fat, minerals.
        public const int TankCount = 4;
        public const int UnitUl = 150000;                         // 150 ml per volume unit
        public static readonly int[] KeptUlPerUnit = { 50000, 30769, 19231, 50000 };   // sums to UnitUl
        public static readonly int[] KetoKeptUlPerUnit = { 0, 34783, 65217, 50000 };   // sums to UnitUl

        public enum Recipe { ZuFeSa = 0, Keto = 1 }

        public static Recipe ClampRecipe(int r) => r == (int)Recipe.Keto ? Recipe.Keto : Recipe.ZuFeSa;
        private static int[] KeptPerUnit(Recipe r) => r == Recipe.Keto ? KetoKeptUlPerUnit : KeptUlPerUnit;

        // Targets: purity law by volume (sugar, protein + fat, salt), macros by calories (protein, carbs, fat), in %.
        private static readonly double[] ZuFeSaPurity = { 100.0 / 3, 100.0 / 3, 100.0 / 3 };
        private static readonly double[] KetoPurity = { 0, 200.0 / 3, 100.0 / 3 };
        private static readonly int[] ZuFeSaMacros = { 25, 50, 25 };
        private const int KetoProtein = 25, KetoFat = 75;

        public const int UtilMin = 70, UtilMax = 100, UtilStep = 5, UtilDefault = 90;

        public static int ClampSide(int side) => Math.Max(MinSide, Math.Min(MaxSide, side));
        public static int ClampUnits(int units) => Math.Max(MinUnits, Math.Min(MaxUnits, units));

        /// <summary>Smallest cube that holds `units` x 150 ml: side^3 >= units.</summary>
        public static int SideFor(int units)
        {
            units = ClampUnits(units);
            int s = MinSide;
            while (s < MaxSide && s * s * s < units) s++;
            return s;
        }

        /// <summary>Volume in µl.</summary>
        public static long CubeUl(int units) => (long)UnitUl * ClampUnits(units);

        public static int ClampUtil(int util)
        {
            int u = (int)Math.Round(util / (double)UtilStep, MidpointRounding.AwayFromZero) * UtilStep;
            return Math.Max(UtilMin, Math.Min(UtilMax, u));
        }

        /// <summary>µl per tank that end up in the cube.</summary>
        public static long[] KeptUl(int units, Recipe recipe = Recipe.ZuFeSa)
        {
            var per = KeptPerUnit(recipe);
            var r = new long[TankCount];
            for (int t = 0; t < TankCount; t++) r[t] = (long)per[t] * ClampUnits(units);
            return r;
        }

        /// <summary>µl per tank drawn for one cube: kept / utilisation (the dispenser's SlushPerBar rounding).</summary>
        public static long[] DrawnUl(int units, int util, Recipe recipe = Recipe.ZuFeSa)
        {
            util = ClampUtil(util);
            var kept = KeptUl(units, recipe);
            var r = new long[TankCount];
            for (int t = 0; t < TankCount; t++) r[t] = (kept[t] * 100 + util / 2) / util;
            return r;
        }

        // ---------------------------------------------------------------- liquids (dispenser BarMath)

        /// <summary>mkcal per µl (= kcal per ml). Dispenser BarMath.MkcalPerUl.</summary>
        public static int MkcalPerUl(string id)
        {
            switch (id)
            {
                case "sugar": case "starch": return 6;
                case "protein": return 5;
                case "fat": return 8;
                case "nb_food": case "nb_meat": case "nb_rat_meat": case "nb_fish_meat": case "nb_fish_feed": return 4;
                case "plant_matter": case "coffee_mush": case "dream_cap_mush": case "nightmare_cap_mush": case "nb_greens": return 3;
                default: return 0;
            }
        }

        /// <summary>Share of protein / carbs / fat in a liquid's calories, in %. Dispenser BarMath.MacroSplit.</summary>
        public static (int protein, int carbs, int fat) MacroSplit(string id)
        {
            switch (id)
            {
                case "protein": case "nb_meat": case "nb_rat_meat": case "nb_fish_meat": return (100, 0, 0);
                case "fat": return (0, 0, 100);
                case "nb_food": case "nb_fish_feed": return (15, 55, 30);
                case "sugar": case "starch": case "plant_matter": case "coffee_mush": case "dream_cap_mush":
                case "nightmare_cap_mush": case "nb_greens": return (0, 100, 0);
                default: return (0, 0, 0);
            }
        }

        /// <summary>Counted as Trash (dispenser Slush.Contaminants + Fish Feed). Minerals are not trash.</summary>
        private static readonly HashSet<string> Trash = new HashSet<string>
        {
            "heavy_metal", "organic_waste", "microplastic", "microbe", "chemical_contaminant",
            "physical_contaminant", "debris", "nb_fish_feed",
        };

        // ---------------------------------------------------------------- grading (dispenser BarMath)

        public const int GradeTrash = -1, GradeGutter = 0, GradeGourmet = 6;
        private static readonly int[] GradePercents = { -60, -50, 0, 25, 60, 100, 140 };
        private const int TrashGradePercent = -75;
        private static readonly int[] StepGrade = { 0, 1, 2, 2, 3, 3, 4, 4, 5, 6 };
        private static readonly int[] BalanceLimits = { 10, 25, 45, 70 };
        private static readonly int[] PurityShift = { 2, 0, -2, -4, -6 };   // main factor
        private static readonly int[] MacroShift = { 0, -1, -1, -2, -2 };   // secondary
        private static readonly int[] TrashCapBp = { 20, 35, 50, 100, 150, 225, 350, 500, 800 };
        private const int TrashLimitBp = 1500;

        public static int GradePercent(int grade)
            => grade == GradeTrash ? TrashGradePercent : GradePercents[Math.Max(0, Math.Min(6, grade))];

        /// <summary>Macro distance from the target shares. `other` (alcohol, with Diet Expansion) counts for the total
        /// only, as Diet Expansion's share patches do, so alcohol pulls every share down.</summary>
        private static int BalanceDistance(long p, long c, long f, int[] target, long other = 0)
        {
            p = Math.Max(0, p); c = Math.Max(0, c); f = Math.Max(0, f);
            long total = p + c + f + Math.Max(0, other);
            if (total <= 0) return 150;
            return (int)Math.Round(Math.Abs(100.0 * p / total - target[0]) + Math.Abs(100.0 * c / total - target[1]) + Math.Abs(100.0 * f / total - target[2]));
        }

        /// <summary>Macro distance of a Keto Cube (Diet Expansion 2.2, blkc_KetoMath.Distance): protein and fat only. All
        /// carbs count for the total; alcohol does not.</summary>
        private static int KetoDistance(long p, long c, long f)
        {
            p = Math.Max(0, p); f = Math.Max(0, f);
            long total = p + Math.Max(0, c) + f;
            if (total <= 0) return 150;
            return (int)Math.Round(Math.Abs(100.0 * p / total - KetoProtein) + Math.Abs(100.0 * f / total - KetoFat));
        }

        public static int BalanceBand(int distance)
        {
            for (int i = 0; i < BalanceLimits.Length; i++) if (distance <= BalanceLimits[i]) return i;
            return 4;
        }

        public static int RecipeGrade(int util, int purityBand, int macroBand)
        {
            int step = 1 + (100 - ClampUtil(util)) / 5
                     + PurityShift[Math.Max(0, Math.Min(4, purityBand))] + MacroShift[Math.Max(0, Math.Min(4, macroBand))];
            return StepGrade[Math.Max(0, Math.Min(9, step))];
        }

        private static int TrashCap(int trashBp)
        {
            for (int i = 0; i < TrashCapBp.Length; i++) if (trashBp < TrashCapBp[i]) return StepGrade[9 - i];
            return 0;
        }

        // ---------------------------------------------------------------- a cube's makeup

        // ---------------------------------------------------------------- purity law (own rule, owner 2026-11-27)

        /// <summary>Which third of the purity law a liquid belongs to: 0 Zucker, 1 Fett (protein and fat), 2 Salz; -1 none.</summary>
        public static int PurityGroup(string id)
        {
            switch (id)
            {
                case "sugar": case "starch": return 0;
                // liquid meats are pure protein for the macros too (MacroSplit), so they belong to the Fett third
                case "protein": case "fat": case "nb_meat": case "nb_rat_meat": case "nb_fish_meat": return 1;
                case "mineral": return 2;
                default: return -1;
            }
        }

        /// <summary>
        /// Purity distance on the dispenser's scale: sum of how far each third (by volume) is off 33.3 %, in
        /// percentage points. Anything outside the three groups (water, slush, trash) lowers all three shares.
        /// 0 = perfect, 133 = everything in one group or nothing of them. BalanceLimits {10,25,45,70} make the bands.
        /// </summary>
        public static int PurityDistance(long sugarUl, long fatUl, long saltUl, long totalUl, Recipe recipe = Recipe.ZuFeSa)
        {
            if (totalUl <= 0) return 133;
            var t = recipe == Recipe.Keto ? KetoPurity : ZuFeSaPurity;
            return (int)Math.Round(Math.Abs(100.0 * sugarUl / totalUl - t[0])
                                 + Math.Abs(100.0 * fatUl / totalUl - t[1])
                                 + Math.Abs(100.0 * saltUl / totalUl - t[2]));
        }

        public sealed class Makeup
        {
            public Recipe Recipe;
            public bool Diet;         // analysed with Nutrient Bars Diet Expansion's rules
            public long TotalUl, TrashUl, SaltUl, SugarUl, FatGroupUl;
            public long ProteinMkcal, CarbsMkcal, FatMkcal;
            public long AlcoholMkcal, MeatLiquidMkcal;   // Diet Expansion only
            public long FiberMkcal, NetCarbsMkcal;         // Diet Expansion only
            public int AlcoholPct, AlcoholTier, KetoTier;  // Diet Expansion only (tiers 0 = none)
            public int FiberPct, NetCarbsPct, FiberTier;   // Diet Expansion only
            public bool Meat;                              // Diet Expansion only
            public int Kcal;          // from the contents, no cap
            public int TrashBp, SaltBp;
            public int PurityBand;    // main factor: 1/3 sugar, 1/3 protein + fat, 1/3 salt by volume
            public int NutrientBand;  // secondary: protein / carbs / fat by calories, as the dispenser grades bars
            public int Grade;         // GradeTrash (-1) or 0..6
            public int ProteinPct, CarbsPct, FatPct;
        }

        public static Makeup Analyse(Dictionary<string, long> contents, int util, Recipe recipe = Recipe.ZuFeSa, bool diet = false)
        {
            var m = new Makeup { Recipe = recipe, Diet = diet };
            foreach (var kv in contents)
            {
                if (kv.Value <= 0) continue;
                m.TotalUl += kv.Value;
                if (Trash.Contains(kv.Key)) m.TrashUl += kv.Value;
                switch (PurityGroup(kv.Key))
                {
                    case 0: m.SugarUl += kv.Value; break;
                    case 1: m.FatGroupUl += kv.Value; break;
                    case 2: m.SaltUl += kv.Value; break;
                }
                if (diet && kv.Key == "alcohol") { m.AlcoholMkcal += kv.Value * DietExpansion.AlcoholMkcalPerUl; continue; }
                long mkcal = kv.Value * MkcalPerUl(kv.Key);
                if (mkcal <= 0) continue;
                if (DietExpansion.IsMeatLiquid(kv.Key)) m.MeatLiquidMkcal += mkcal;
                var (p, c, f) = MacroSplit(kv.Key);
                m.ProteinMkcal += mkcal * p / 100;
                m.CarbsMkcal += mkcal * c / 100;
                if (diet)
                {
                    m.FiberMkcal += DietExpansion.FiberMkcal(kv.Key, mkcal);
                    m.NetCarbsMkcal += mkcal * c / 100 - DietExpansion.FiberExemptMkcal(kv.Key, mkcal);
                }
                m.FatMkcal += mkcal * f / 100;
            }
            long mkcalTotal = m.ProteinMkcal + m.CarbsMkcal + m.FatMkcal + m.AlcoholMkcal;
            m.Kcal = (int)Math.Min(int.MaxValue, mkcalTotal / 1000);
            if (mkcalTotal > 0)
            {
                m.ProteinPct = (int)(m.ProteinMkcal * 100 / mkcalTotal);
                m.CarbsPct = (int)(m.CarbsMkcal * 100 / mkcalTotal);
                m.FatPct = (int)(m.FatMkcal * 100 / mkcalTotal);
                m.AlcoholPct = (int)Math.Round(100.0 * m.AlcoholMkcal / mkcalTotal);
                m.FiberPct = (int)Math.Round(100.0 * m.FiberMkcal / mkcalTotal);
                m.NetCarbsPct = (int)Math.Round(100.0 * m.NetCarbsMkcal / mkcalTotal);
            }
            if (diet)
            {
                m.AlcoholTier = DietExpansion.AlcoholTier(m.AlcoholMkcal, mkcalTotal);
                m.KetoTier = DietExpansion.KetoTier(m.NetCarbsMkcal, mkcalTotal);
                m.FiberTier = DietExpansion.FiberTier(m.FiberMkcal, mkcalTotal);
                m.Meat = DietExpansion.CountsAsMeat(m.ProteinMkcal, m.FatMkcal, m.MeatLiquidMkcal, mkcalTotal);
            }
            m.TrashBp = m.TotalUl > 0 && m.TrashUl > 0 ? (int)Math.Min(10000, m.TrashUl * 10000 / m.TotalUl) : 0;
            m.SaltBp = m.TotalUl > 0 ? (int)(m.SaltUl * 10000 / m.TotalUl) : 0;
            m.NutrientBand = BalanceBand(recipe == Recipe.Keto
                ? KetoDistance(m.ProteinMkcal, m.CarbsMkcal, m.FatMkcal)
                : BalanceDistance(m.ProteinMkcal, m.CarbsMkcal, m.FatMkcal, ZuFeSaMacros, m.AlcoholMkcal));
            m.PurityBand = BalanceBand(PurityDistance(m.SugarUl, m.FatGroupUl, m.SaltUl, m.TotalUl, recipe));
            m.Grade = m.TrashBp > TrashLimitBp || m.Kcal <= 0
                ? GradeTrash
                : Math.Min(RecipeGrade(util, m.PurityBand, m.NutrientBand), TrashCap(m.TrashBp));
            return m;
        }

        // ---------------------------------------------------------------- value, energy, text

        /// <summary>
        /// Base value by calories, the dispenser's BarMath.BarBaseValue without its kcal clamp (owner, 2026-11-27):
        /// valuePer500 credits per 500 kcal, rounded. The grade's percent (Gourmet +140 % down to Gutter -60 %,
        /// Trash -75 %) comes on top as a label, like the bars. Minerals carry no calories but the purity law needs them.
        /// </summary>
        public static long CubeBaseValue(int kcal, float valuePer500)
            => Math.Max(1L, (long)Math.Round(valuePer500 * Math.Max(0, kcal) / 500.0));

        /// <summary>Energy drawn from the battery slot for one cube, by its volume. 0 means printing is free.</summary>
        public static int EnergyCost(int units, float energyPerLitre)
            => energyPerLitre <= 0f ? 0 : Math.Max(1, (int)Math.Ceiling(energyPerLitre * CubeUl(units) / 1000000.0));

        public static string Ml(long ul) => (ul / 1000.0).ToString("0.#");
        public static string Pct(int bp) => (bp / 100.0).ToString("0.##");
    }
}
