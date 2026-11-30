using System;
using System.Collections.Generic;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// Contamination the way vanilla dirties water (WaterHelper.AddWater, read from Assembly-CSharp.dll, owner
    /// 2026-11-28 19:02), at Nährwerk's own degrees:
    ///   - the clean share is rolled per 10,000 in a band; for the middle grades vanilla rolls near the band's lower
    ///     edge (WaterHelper.RollNearLowerEdge, copied below), for the extremes evenly;
    ///   - the dirty rest is split by the vanilla distribution of that water type (WaterPremadeHelper.*Contaminant-
    ///     Distribution: organic waste, microbes, physical and chemical contaminant, mineral, heavy metal), rounding
    ///     down; what rounding leaves goes to the first entry (organic waste), as in vanilla;
    ///   - plus microplastic and debris (owner, 19:05), which vanilla water lacks: light 8 % + 4 % of the dirt,
    ///     heavy 10 % + 8 %, bad 10 % + 15 %; the vanilla entries share the rest in their own proportions.
    /// Degrees (options): not contaminated (1 - contamination chance); light 2-6 % like base water (rolled near the
    /// lower edge of the clean share, so it leans dirty within the band); heavy 6-15 % like rust water (same roll);
    /// a bad batch 15-30 % like gutterflow (rolled evenly).
    /// </summary>
    internal static class Contamination
    {
        private enum Degree { None, Light, Heavy, Bad }

        private static Degree RollDegree(int dirtyChance, int heavyChance, int badChance)
        {
            if (!RNG.Roll(dirtyChance)) return Degree.None;
            int roll = RNG.GetRandomIntExculsive(0, 100);
            if (roll < badChance) return Degree.Bad;
            if (roll < badChance + heavyChance) return Degree.Heavy;
            return Degree.Light;
        }

        /// <summary>Contaminants (liquid id -> µl) for a container of the given volume; empty when clean.</summary>
        public static Dictionary<string, long> Roll(long volumeUl, int dirtyChance, int heavyChance, int badChance)
        {
            var result = new Dictionary<string, long>();
            Degree degree = RollDegree(dirtyChance, heavyChance, badChance);
            if (degree == Degree.None || volumeUl <= 0) return result;

            int low, high; Dictionary<string, float> vanilla; bool nearLowerEdge; float plastic, debris;
            switch (degree)
            {
                case Degree.Light: low = 9400; high = 9800; vanilla = WaterPremadeHelper.baseWaterContaminantDistribution; nearLowerEdge = true; plastic = 0.08f; debris = 0.04f; break;
                case Degree.Heavy: low = 8500; high = 9399; vanilla = WaterPremadeHelper.rustWaterContaminantDistribution; nearLowerEdge = true; plastic = 0.10f; debris = 0.08f; break;
                default: low = 7000; high = 8499; vanilla = WaterPremadeHelper.gutterflowContaminantDistribution; nearLowerEdge = false; plastic = 0.10f; debris = 0.15f; break;
            }
            if (vanilla == null || vanilla.Count == 0) return result;
            // Microplastic and debris on top of the vanilla mix (owner, 19:05): they take their share, the vanilla
            // entries keep their proportions in the rest. The vanilla first entry stays first (gets the rounding).
            var distribution = new Dictionary<string, float>();
            float rest = 1f - plastic - debris;
            // The vanilla tables are keyed by part TAG (CURRENT_PART_ORGANIC_WASTE, what AddWater writes), not by liquid
            // id; translate to ids (crash-free but empty bottles otherwise, owner 2026-11-28 20:02).
            foreach (var kv in vanilla)
            {
                string id = IdFromPart(kv.Key);
                if (id == null) continue;
                distribution.TryGetValue(id, out float have);
                distribution[id] = have + kv.Value * rest;
            }
            distribution.TryGetValue(Liquid.LIQUID_MICROPLASTIC, out float mp); distribution[Liquid.LIQUID_MICROPLASTIC] = mp + plastic;
            distribution.TryGetValue(Liquid.LIQUID_DEBRIS, out float db); distribution[Liquid.LIQUID_DEBRIS] = db + debris;

            int clean = nearLowerEdge ? RollNearLowerEdge(low, high) : RNG.GetRandomInt(low, high);
            long cleanUl = Math.Min(volumeUl, (volumeUl * clean + 9999) / 10000);   // vanilla rounds the clean share up
            long dirtUl = volumeUl - cleanUl;
            if (dirtUl <= 0) return result;

            long given = 0;
            foreach (var kv in distribution)
            {
                long ul = (long)(dirtUl * kv.Value);
                result[kv.Key] = ul;
                given += ul;
            }
            string first = null;
            foreach (var k in distribution.Keys) { first = k; break; }       // organic waste, as in vanilla
            if (dirtUl > given && first != null) result[first] += dirtUl - given;
            foreach (var k in new List<string>(result.Keys)) if (result[k] <= 0) result.Remove(k);
            return result;
        }

        /// <summary>Liquid id for a part tag (Liquid.currentPart); an id passes through unchanged.</summary>
        private static string IdFromPart(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (var l in Liquid.Liquids)
                if (l != null && (l.currentPart == key || l.identifier == key)) return l.identifier;
            return null;
        }

        /// <summary>Vanilla WaterHelper.RollNearLowerEdge: low plus the sum of two exponential draws with mean 8 % of
        /// the band, retried up to 10 times while it overshoots, else low.</summary>
        private static int RollNearLowerEdge(int low, int high)
        {
            int span = high - low;
            double mean = Math.Max(1.0, span * 0.08);
            for (int i = 0; i < 10; i++)
            {
                double a = Math.Max(1e-9, UnityEngine.Random.value), b = Math.Max(1e-9, UnityEngine.Random.value);
                int offset = (int)(-mean * (Math.Log(a) + Math.Log(b)));
                if (offset <= span) return low + offset;
            }
            return low;
        }
    }
}
