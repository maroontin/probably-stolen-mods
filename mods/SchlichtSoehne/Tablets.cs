using System;
using System.Collections.Generic;

namespace SchlichtSoehne
{
    /// <summary>
    /// Tablets from the Chem Finisher (owner, 2026-12-05): the vanilla Hydroponic Nutrient Tablet (15 ml mineral) and
    /// Water Purification Tablet (15 ml chlorine) as recipes of the vanilla Chem Finisher, like its own pills: 15 ml
    /// of the dry ingredient make one tablet. The finisher empties the new tablet and fills it from its container
    /// (MachineChemFinisher: RemoveAllLiquid, TransferLiquidToChem), so it holds what went in, impurity included. The
    /// recipe picker shows the game's own item names. The tablets are no chemical products, so they get no purity grade
    /// and keep their vanilla value, as bought ones do.
    /// </summary>
    internal static class Tablets
    {
        private static readonly (string id, string ingredient, string nameKey)[] Recipes =
        {
            ("nutrient_tablet", "mineral", "item_hydroponic_nutrient_tablet_name"),
            ("water_tablet", "chlorine", "item_water_tablet_name"),
        };

        private const int VolumeUl = 15000;                    // the vanilla tablets' 15 ml

        private static readonly List<ChemFinisherRecipe> added = new List<ChemFinisherRecipe>();

        /// <summary>Whether a Chem Finisher recipe is one of these (Packages uses them for prices only as a last resort).</summary>
        internal static bool IsTabletRecipe(string id) => Array.Exists(Recipes, r => r.id == id);

        /// <summary>Adds the two recipes (once; names refreshed each time). Called from the game-load hooks.</summary>
        public static void AddRecipes()
        {
            try
            {
                var list = ChemFinisherRecipe.chemFinisherRecipes;
                if (list == null) return;
                foreach (var (id, ingredient, nameKey) in Recipes)
                {
                    var recipe = list.Find(r => r != null && r.identifier == id);
                    if (recipe == null)
                    {
                        recipe = new ChemFinisherRecipe
                        {
                            identifier = id,
                            requiredVolume = VolumeUl,
                            isRequireDry = true,                       // like every vanilla recipe
                            activeIngredientId = ingredient,
                        };
                        list.Add(recipe);
                        added.Add(recipe);
                    }
                    if (added.Contains(recipe)) recipe.displayName = LocHelper.GetLocalizedItem(nameKey);
                }
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not add the tablet recipes: " + e.Message); }
        }

        public static void RemoveRecipes()
        {
            try { foreach (var r in added) ChemFinisherRecipe.chemFinisherRecipes?.Remove(r); }
            catch (Exception) { }
            added.Clear();
        }
    }
}
