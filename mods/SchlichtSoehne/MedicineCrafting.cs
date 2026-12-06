using System;
using System.Collections.Generic;

namespace SchlichtSoehne
{
    /// <summary>
    /// Optional support for Kuon's medicine crafting and certification mod (`MedicineCraftingbyKuon`, Workshop
    /// 3847108241, source https://github.com/NstzJC/MedicineCraftingbyKuon; owner, 2026-12-05). It adds Chem Finisher recipes for its medicines, so a package of one of their
    /// active ingredients takes that medicine's value and types (Packages.Reference). Its own self-made doses are
    /// "Uncertified" until they go through its certifier: −50 % value (its Balance.json PendingPricePercent) and a
    /// contraband level per medicine. A package skipped all of that and sold like a certified original.
    /// Only while that mod is installed and enabled, a package whose main ingredient is one of its certifiable
    /// medicines is uncertified like a self-made dose:
    ///   - an "Uncertified" label (a plain item feature like Food Cubes' grade) that lowers the value by the
    ///     uncertifiedCut setting (default 66 %, owner 2026-12-05; Kuon's own setting can't be read without reflection);
    ///   - at least the contraband level its uncertified dose of that medicine has (MedicineIdentity.PendingLevel).
    /// Packages can't be certified: its certifier only takes its catalogue's item ids. Salve has no company in its
    /// catalogue (never certified), so a Salve package is left alone.
    /// Rules copied from its version 2026.12.04.10 (MedicineCatalog.Recipes); no assembly reference, Schlicht runs
    /// without it.
    /// </summary>
    internal static class MedicineCrafting
    {
        public const string ModId = "MedicineCraftingbyKuon";
        public const string Label = "schlichtUncertified";

        public static ConfigEntry<float> UncertifiedCut;

        /// <summary>Installed and enabled. Read each time: a mod can be switched off in the Mods menu.</summary>
        public static bool On
        {
            get
            {
                try { return ModLoader.Mods.Exists(m => m?.Manifest != null && m.Manifest.ID == ModId && m.IsEnabled); }
                catch (Exception) { return false; }
            }
        }

        /// <summary>Active ingredient of a certifiable medicine -> contraband level of its uncertified dose.</summary>
        private static readonly Dictionary<string, int> Uncertified = new Dictionary<string, int>
        {
            ["pe_antibiotic"] = 2,   // Phagimycin (Carmicheal)
            ["pe_oxymo"] = 2,        // Oxymo, pink injector (Carmicheal)
            ["pe_immunivax"] = 2,    // Immunivax (Carmicheal)
            ["pe_naloxgone"] = 1,    // Naloxgone, white injector (Carmicheal)
            ["synaprest"] = 3,       // Synaprest, black injector (Pastel)
            ["pe_biogel"] = 3,       // Blue Blood (Ashvins)
        };

        /// <summary>Called from Init. Percent taken off the value: 66 by default (owner, 2026-12-05), 7 to 100
        /// (0.1x of 70; a cut can't pass 100).</summary>
        public static void DefineOptions(ModConfig cfg)
        {
            UncertifiedCut = cfg.Define("uncertifiedCut", 66f, "Medicine Crafting", () => Common.L("uncertifiedCut"),
                7f, 100f, tooltip: () => Common.L("uncertifiedCutTip"));
            UncertifiedCut.OnChanged += _ => Packages.RefreshAll();
        }

        /// <summary>The contraband level the package must have at least, or -1 when it isn't uncertified medicine.</summary>
        public static int Level(string mainIngredient)
            => mainIngredient != null && On && Uncertified.TryGetValue(mainIngredient, out int level) ? level : -1;

        /// <summary>Adds, updates or removes the label. `uncertified` comes from Level (>= 0).</summary>
        public static void Apply(GameItem item, bool uncertified)
        {
            item.RemoveItemFeatureByID(Label);
            if (!uncertified) return;
            int percent = -(int)Math.Round(UncertifiedCut?.Value ?? 66f);
            string name = Common.L("uncertified");
            var label = new ItemFeature(ItemFeature.FeatureType.Normale);
            label.identifier = Label;
            label.category = Label;
            label.valueStage = ItemFeature.ValueStage.Innate;
            label.SetPublicDisplay(name);
            label.SetActualDisplay(name);
            label.isFeatureMatch = true;
            label.SetValueModifier(percent);
            label.SetPreExposedValueMod(percent, true);
            item.AddItemFeature(label);
        }
    }
}
