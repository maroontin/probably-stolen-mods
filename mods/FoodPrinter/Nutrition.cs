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
    /// </summary>
    internal static class Nutrition
    {
        public const int MinSide = 1, MaxSide = 4;                 // 1x1, 2x2, 3x3, 4x4 cells
        public const int MinUnits = 1, MaxUnits = MaxSide * MaxSide * MaxSide;   // 150 ml .. 9,600 ml

        // Tank order everywhere: sugar, protein, fat, minerals.
        public const int TankCount = 4;
        public const int UnitUl = 150000;                         // 150 ml per volume unit
        public static readonly int[] KeptUlPerUnit = { 50000, 30769, 19231, 50000 };   // sums to UnitUl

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
        public static long[] KeptUl(int units)
        {
            var r = new long[TankCount];
            for (int t = 0; t < TankCount; t++) r[t] = (long)KeptUlPerUnit[t] * ClampUnits(units);
            return r;
        }

        /// <summary>µl per tank drawn for one cube: kept / utilisation (the dispenser's SlushPerBar rounding).</summary>
        public static long[] DrawnUl(int units, int util)
        {
            util = ClampUtil(util);
            var kept = KeptUl(units);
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

        private static int BalanceDistance(long p, long c, long f)
        {
            p = Math.Max(0, p); c = Math.Max(0, c); f = Math.Max(0, f);
            long total = p + c + f;
            if (total <= 0) return 150;
            return (int)Math.Round(Math.Abs(100.0 * p / total - 25) + Math.Abs(100.0 * c / total - 50) + Math.Abs(100.0 * f / total - 25));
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
        public static int PurityDistance(long sugarUl, long fatUl, long saltUl, long totalUl)
        {
            if (totalUl <= 0) return 133;
            double third = 100.0 / 3;
            return (int)Math.Round(Math.Abs(100.0 * sugarUl / totalUl - third)
                                 + Math.Abs(100.0 * fatUl / totalUl - third)
                                 + Math.Abs(100.0 * saltUl / totalUl - third));
        }

        public sealed class Makeup
        {
            public long TotalUl, TrashUl, SaltUl, SugarUl, FatGroupUl;
            public long ProteinMkcal, CarbsMkcal, FatMkcal;
            public int Kcal;          // from the contents, no cap
            public int TrashBp, SaltBp;
            public int PurityBand;    // main factor: 1/3 sugar, 1/3 protein + fat, 1/3 salt by volume
            public int NutrientBand;  // secondary: protein / carbs / fat by calories, as the dispenser grades bars
            public int Grade;         // GradeTrash (-1) or 0..6
            public int ProteinPct, CarbsPct, FatPct;
        }

        public static Makeup Analyse(Dictionary<string, long> contents, int util)
        {
            var m = new Makeup();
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
                long mkcal = kv.Value * MkcalPerUl(kv.Key);
                if (mkcal <= 0) continue;
                var (p, c, f) = MacroSplit(kv.Key);
                m.ProteinMkcal += mkcal * p / 100;
                m.CarbsMkcal += mkcal * c / 100;
                m.FatMkcal += mkcal * f / 100;
            }
            long mkcalTotal = m.ProteinMkcal + m.CarbsMkcal + m.FatMkcal;
            m.Kcal = (int)Math.Min(int.MaxValue, mkcalTotal / 1000);
            if (mkcalTotal > 0)
            {
                m.ProteinPct = (int)(m.ProteinMkcal * 100 / mkcalTotal);
                m.CarbsPct = (int)(m.CarbsMkcal * 100 / mkcalTotal);
                m.FatPct = (int)(m.FatMkcal * 100 / mkcalTotal);
            }
            m.TrashBp = m.TotalUl > 0 && m.TrashUl > 0 ? (int)Math.Min(10000, m.TrashUl * 10000 / m.TotalUl) : 0;
            m.SaltBp = m.TotalUl > 0 ? (int)(m.SaltUl * 10000 / m.TotalUl) : 0;
            m.NutrientBand = BalanceBand(BalanceDistance(m.ProteinMkcal, m.CarbsMkcal, m.FatMkcal));
            m.PurityBand = BalanceBand(PurityDistance(m.SugarUl, m.FatGroupUl, m.SaltUl, m.TotalUl));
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
