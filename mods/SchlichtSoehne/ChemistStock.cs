using System;
using System.Collections.Generic;

namespace SchlichtSoehne
{
    /// <summary>
    /// With Better Merchants, its chemists sell chemicals in Schlicht &amp; Söhne packages (owner, 2026-12-04), split
    /// four ways: legal medicines at the Ashvin Clinic (pharma), and legal chemicals, restricted chemicals and illegal
    /// drugs at the Underground Chemist (chem). The chemicals are the active ingredients of the vanilla Chem Finisher
    /// products and the reagents of the vanilla chemical supplies; medical or not and legal or not come from the item
    /// the package is priced by (Packages.ReferenceOf: the product's MEDICAL type and contraband level, the supply
    /// crate's for reagents). Actives come Ampoule to Sample Jar, reagents Ampoule to Tin; methylol only mixed half and
    /// half with stabilizing agent, which is not sold alone.
    ///
    /// Better Merchants stocks by item id, and a package's id is only its size. So each group gets a stock id of its
    /// own that exists only in the game's prebuilt table (PreBuiltItemHelper, which ItemSpawner.Spawn and Better
    /// Merchants read): spawning it rolls a chemical of the group and a size and returns an ordinary package. Nothing
    /// with these ids is ever saved. Reagents are contaminated as in the vanilla chemical supplies (PreBuildChemHelper.SetImpurity):
    /// 2 to 8 % of the volume; actives are cut like the vanilla shop products, mostly Street Standard (see Cut).
    /// </summary>
    internal static class ChemistStock
    {
        internal sealed class Group
        {
            public string StockId, Slot, Key;
            public bool Medical, Illegal;
            public ConfigEntry<int> Weight;
        }

        public static readonly Group[] Groups =
        {
            new Group { StockId = "schlichtStockMedicine",  Slot = "pharma", Key = "merchantWeightMedicine",  Medical = true,  Illegal = false },
            new Group { StockId = "schlichtStockChemical",  Slot = "chem",   Key = "merchantWeightChemical",  Medical = false, Illegal = false },
            new Group { StockId = "schlichtStockRestricted", Slot = "chem",  Key = "merchantWeightRestricted", Medical = false, Illegal = true },
            new Group { StockId = "schlichtStockDrug",      Slot = "chem",   Key = "merchantWeightDrug",      Medical = true,  Illegal = true },
        };

        /// <summary>Active ingredients of the vanilla Chem Finisher recipes (ChemFinisherRecipe: Dream Dust, Nightmare
        /// Dust, Caffeine Pill, Zyanide Pill, Birth Control Pill, Fanta Pill, Pink Alt Injector).</summary>
        private static readonly string[] Actives =
            { "dream_cap_extract", "nightmare_extract", "caffeine", "zyanide", "contraceptive", "fanta", "nomore" };

        /// <summary>How many sizes, from the smallest, a chemical comes in (owner, 2026-12-04): actives at most the Sample
        /// Jar (Ampoule, Vial, Sample Jar), reagents up to the Tin (and Flat Tin, Jar, Tin).</summary>
        private const int ActiveSizes = 3, ReagentSizes = 6;

        /// <summary>Methylol only comes mixed (owner, 2026-12-04), as in the vanilla Fanta Precursor bottle (125 ml methylol +
        /// 125 ml stabilizing agent; Packages.MixPartner grades the pair as one), and the agent is never sold alone.
        /// Methylol gets the odd µl, so it stays the main ingredient that names the package.</summary>
        private static readonly string[] NeverAlone = { "stabilizing_agent" };
        private static readonly string[] Impurities = { "chemical_contaminant", "physical_contaminant", "microbe", "heavy_metal" };

        /// <summary>Called from Init: one weight per group (1000 = one package a night; 0 never, up to 5x).</summary>
        public static void DefineOptions(ModConfig cfg, Action changed)
        {
            foreach (var g in Groups)
            {
                string key = g.Key;
                g.Weight = cfg.Define(key, 1000, "Better Merchants", () => Common.L(key), 0, 5000, () => Common.L("merchantWeightTip"));
                g.Weight.OnChanged += _ => changed();
            }
            CutChance = cfg.Define("cutProductChance", 20f, "Shop", () => Common.L("cutProductChance"),
                0f, 100f, tooltip: () => Common.L("cutProductChanceTip"));
            NearPharmaChance = cfg.Define("nearPharmaChance", 10f, "Shop", () => Common.L("nearPharmaChance"),
                0f, 50f, tooltip: () => Common.L("nearPharmaChanceTip"));
        }

        public static void Enable()
        {
            foreach (var g in Groups)
            {
                var group = g;
                PreBuiltItemHelper.preBuiltItems[group.StockId] = () => Create(group);
            }
        }

        public static void Disable()
        {
            foreach (var g in Groups) PreBuiltItemHelper.preBuiltItems.Remove(g.StockId);
        }

        /// <summary>The chemicals of a group, read now (the reference products need the recipes and items loaded).</summary>
        private static List<string> Members(Group g)
        {
            var list = new List<string>();
            foreach (var id in Candidates())
            {
                var r = Packages.ReferenceOf(id);
                if (r == null) continue;
                bool medical = r.Types.Contains("MEDICAL"), illegal = r.Contraband > 0;
                if (medical == g.Medical && illegal == g.Illegal) list.Add(id);
            }
            return list;
        }

        private static IEnumerable<string> Candidates()
        {
            foreach (var id in Actives) yield return id;
            foreach (var id in Packages.CommonReagents) yield return id;
            foreach (var id in Packages.RestrictedReagents)
                if (Array.IndexOf(NeverAlone, id) < 0) yield return id;
        }

        public static Group Medicine => Groups[0];
        public static Group Chemical => Groups[1];
        public static Group Restricted => Groups[2];
        public static Group Drug => Groups[3];

        /// <summary>A filled package of the group (a chemical and a size rolled), or null.</summary>
        internal static GameItem Create(Group g)
        {
            try
            {
                var members = Members(g);
                if (members.Count == 0) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] no chemicals for " + g.StockId); return null; }
                string chemical = members[RNG.GetRandomInt(0, members.Count - 1)];
                int sizes = Array.IndexOf(Actives, chemical) >= 0 ? ActiveSizes : ReagentSizes;
                var size = Packages.Sizes[RNG.GetRandomInt(0, sizes - 1)];
                var parts = Array.IndexOf(Actives, chemical) >= 0 ? Cut(chemical, size.VolumeUl) : Contaminated(chemical, size.VolumeUl);
                return Packages.SpawnUl(size, parts);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not pack stock for " + g.StockId + ": " + e.Message); return null; }
        }

        /// <summary>Street quality for actives (owner, 2026-12-04): usually Street Standard (60 to 80 % active, the vanilla
        /// shop products' ChemFinisherRecipe.SetCompositionStreetStandard), now and then Cut Product (45 to 60 %, like the
        /// vanilla Pink Alt Injector) and sometimes Near Pharma (80 to 90 %). The two outer chances are settings; Street
        /// Standard gets the rest; 0 turns a grade off (owner, 2026-12-04; if they add up to more than 100, they share it in proportion).</summary>
        public static ConfigEntry<float> CutChance, NearPharmaChance;
        private static readonly string[] Cutting = { "physical_contaminant", "chemical_contaminant", "starch" };

        /// <summary>An active the way vanilla shop products are made (ChemFinisherRecipe.SetCompositionByPurity): a purity
        /// rolled in a band, the rest split at random over physical contaminant, chemical contaminant and starch.</summary>
        private static Dictionary<string, int> Cut(string chemical, int volumeUl)
        {
            float cut = Math.Max(0f, CutChance == null ? 20f : CutChance.Value);
            float near = Math.Max(0f, NearPharmaChance == null ? 10f : NearPharmaChance.Value);
            float scale = cut + near > 100f ? 100f / (cut + near) : 1f;
            float roll = RNG.GetRandomInt(0, 9999) / 100f;                    // 0.00 to 99.99
            int min = 60, max = 80;                                            // Street Standard
            if (roll < cut * scale) { min = 45; max = 60; }                    // Cut Product
            else if (roll < (cut + near) * scale) { min = 80; max = 90; }      // Near Pharma
            int lo = (int)Math.Ceiling(volumeUl * (min / 100.0)), hi = (int)Math.Floor(volumeUl * (max / 100.0)) - 1;
            int active = RNG.GetRandomInt(lo, Math.Max(lo, hi));
            var parts = new Dictionary<string, int> { [chemical] = active };
            int left = volumeUl - active;
            for (int i = 0; i < Cutting.Length; i++)
            {
                int share = i == Cutting.Length - 1 ? left : RNG.GetRandomInt(0, left);
                parts[Cutting[i]] = share;
                left -= share;
            }
            return parts;
        }

        /// <summary>Reagents: PreBuildChemHelper.SetImpurity's rule on a dry content: 200 to 800 parts in 10,000 of the volume are
        /// impurity, the first contaminant gets a random share of it, the next a random share of the rest, the last the remainder.</summary>
        private static Dictionary<string, int> Contaminated(string chemical, int volumeUl)
        {
            int dirt = (int)((long)volumeUl * RNG.GetRandomInt(200, 800) / 10000);
            int clean = volumeUl - dirt;
            var parts = new Dictionary<string, int>();
            if (Array.IndexOf(NeverAlone, chemical) < 0 && Packages.MixPartner.TryGetValue(chemical, out string partner))
            {
                parts[partner] = clean / 2;
                parts[chemical] = clean - clean / 2;
            }
            else parts[chemical] = clean;
            int left = dirt;
            for (int i = 0; i < Impurities.Length; i++)
            {
                int share = i == Impurities.Length - 1 ? left : RNG.GetRandomInt(0, left);
                parts[Impurities[i]] = share;
                left -= share;
            }
            return parts;
        }
    }
}
