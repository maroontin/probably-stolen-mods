using System;
using System.Collections.Generic;
using static FoodPrinter.Common;

namespace FoodPrinter
{
    /// <summary>
    /// Nutrient blocks (owner, 2026-12-03): 2 l of one printer nutrient (sugar, protein, fat, minerals) pressed into a
    /// block the size of a vanilla metal ingot (48x32 = 3x2 cells). Everything runs on vanilla systems:
    ///   - Made in the vanilla Chem Finisher: one ChemFinisherRecipe per nutrient in ChemFinisherRecipe.chemFinisherRecipes,
    ///     which its recipe picker lists by itself. The finisher needs 2 l of the dry nutrient in its container, takes it
    ///     (ChemicalHelper.TransferLiquidToChem), adds its impurity and grades the block (ChemicalProductHelper).
    ///   - A chemical product like the vanilla pills and dusts (ChemicalHelper.InitChemItem soluble + blendable,
    ///     ChemicalProductHelper.InitChemicalProduct): used on a liquid container (a Food Printer tank too) it dissolves
    ///     into it (vanilla DissolveInto; owner: vanilla behaviour, so a container without room loses some of its old
    ///     contents), or it goes through the Blender. The grade (Lab Pure .. Starch Grade) follows its nutrient share.
    ///   - Sold by the Nährwerk AG representative instead of the bottles and jugs (RepStock), contaminated like they were.
    /// Value: set at creation so that a Lab Pure block is worth the representative's price per litre for that nutrient
    /// (settings repPrice*) times 2 l; the game's chemical grade scales it from there (see Value).
    /// </summary>
    internal static class Blocks
    {
        public static readonly string[] Nutrients = { "sugar", "protein", "fat", "mineral" };

        /// <summary>Sugar, protein and fat blocks are food (owner, 2026-12-03): kcal, sold as food, fed to animals
        /// through the vanilla Feed Dispenser (it takes anything with CALORIE_VALUE_TAG); the protein block is meat.
        /// Mineral blocks have no calories and stay a material.</summary>
        public static bool IsEdible(string nutrient) => nutrient == "sugar" || nutrient == "protein" || nutrient == "fat";

        public static bool Is(GameItem item) => item != null && item.identifier != null && item.identifier.StartsWith("foodPrinterBlock", StringComparison.Ordinal);

        private static string NutrientOf(GameItem block)
        {
            foreach (var n in Nutrients) if (block.identifier == ItemId(n)) return n;
            return null;
        }

        /// <summary>Calories of what the block holds (kcal; Nutrition.MkcalPerUl is kcal per ml), so contamination and
        /// the Chem Finisher's impurity lower them. Written where the vanilla food tooltip and the Feed Dispenser read
        /// them (CALORIE_VALUE_TAG). Called after every grading (GradePatch), which follows every change of content.</summary>
        public static void UpdateCalories(GameItem block)
        {
            string nutrient = NutrientOf(block);
            if (nutrient == null || !IsEdible(nutrient)) return;
            long mkcal = 0;
            foreach (var liquid in Liquid.Liquids)
            {
                int ul = block.GetTagReadonly(liquid.currentPart).GetInt();
                if (ul > 0) mkcal += (long)ul * Nutrition.MkcalPerUl(liquid.identifier);
            }
            int kcal = (int)Math.Max(1, Math.Min(int.MaxValue, mkcal / 1000));
            if (block.GetTagReadonly("CALORIE_VALUE_TAG").GetInt() != kcal) WriteInt(block, "CALORIE_VALUE_TAG", kcal);
        }
        public const int VolumeUl = 2000000;                                   // 2 l, like the bottle it replaces

        private static string Cap(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
        public static string ItemId(string nutrient) => "foodPrinterBlock" + Cap(nutrient);

        public static void Register(ModItemDirectory dir)
        {
            foreach (var n in Nutrients)
            {
                string nutrient = n;
                dir.Add(ItemId(nutrient), () => Create(nutrient));
            }
        }

        /// <summary>
        /// A block with the given content (liquid id -> µl, together 2 l), graded. Always made through
        /// DirectoryMaster.Item, which marks the item owned and gives it a unique id: the vanilla dissolve check
        /// (ChemicalHelper.InitChemItem) needs an owned block, and a block built straight from the factory was not
        /// (owner, 2026-12-03: blocks could not be dissolved). The representative's table and the Chem Finisher take
        /// care of ownership themselves, as for every other item.
        /// </summary>
        public static GameItem Spawn(string nutrient, Dictionary<string, long> parts = null)
        {
            var item = DirectoryMaster.Item(ItemId(nutrient), true);
            if (item == null || parts == null) return item;
            foreach (var n in Nutrients) ChemicalHelper.SetChemContentUL(item, n, 0);
            foreach (var kv in parts)
                if (kv.Value > 0) ChemicalHelper.SetChemContentUL(item, kv.Key, (int)Math.Min(int.MaxValue, kv.Value));
            ChemicalProductHelper.GradeProduct(item);                          // GradePatch updates the calories
            return item;
        }

        /// <summary>The item factory (DirectoryMaster): a pure block, 2 l of the nutrient (Lab Pure). Spawn sets other content.</summary>
        private static GameItem Create(string nutrient)
        {
            var item = NewItem(ItemId(nutrient));
            item.name = L("block" + Cap(nutrient) + "Name");
            item.shortDescription = L("blockDesc");
            item.flavorText = L("block" + Cap(nutrient) + "Flavor");
            if (IsEdible(nutrient))
            {
                // Food like the cubes (sold to food buyers); kcal per ml from the dispenser's table, meat for protein.
                FoodItemHelper.InitFoodItem(item, Math.Max(1, VolumeUl / 1000 * Nutrition.MkcalPerUl(nutrient)), false, nutrient == "protein");
                item.SetGameItemType("FOOD");
                item.SetGameItemType("PROCESSED_FOOD");
                AudioHelper.InitFoodAudio(item);
            }
            else item.SetGameItemType("MATERIAL");
            item.unitValue = Value(nutrient);
            ChemicalHelper.InitChemItem(item, true, true);                     // soluble and blendable, like vanilla pills
            ChemicalHelper.SetChemContentUL(item, nutrient, VolumeUl);
            ChemicalProductHelper.InitChemicalProduct(item, nutrient);         // active ingredient and grade
            return item;
        }

        /// <summary>The game's chemical grade adds a percentage to the value (ItemConditionList: Lab Pure +135,
        /// Pharma Grade +85, Near Pharma +40, Street Standard 0, Cut Product -45, Junk Grade -75, Starch Grade -95).</summary>
        private const double LabPureFactor = 2.35;

        /// <summary>Base value, so that a Lab Pure block is worth the representative's price per litre for its nutrient
        /// times 2 l (owner, 2026-12-03); lower grades fall from there with the game's scale.</summary>
        private static long Value(string nutrient)
        {
            int i = Array.IndexOf(Nutrients, nutrient);
            var prices = RepStock.PricePerLitre;
            if (i < 0 || prices == null || i >= prices.Length) return 1;
            double labPure = prices[i].Value * VolumeUl / 1000000.0;
            return Math.Max(1, (long)Math.Round(labPure / LabPureFactor, MidpointRounding.AwayFromZero));
        }

        // Trash feed: nothing here. The Nutrient Bar Dispenser (required by this mod) patches the Feed Dispenser
        // (FeedDispenserBlendsSlop → Feed.BlendDirtyFood): any food with calories whose contents hold contaminants puts
        // that share of its kcal into the gutterflow pellet store, by its own measure (Slush.TrashBpOf: heavy metal,
        // organic waste, microplastic, microbe, chemical and physical contaminant, debris; minerals are no trash).
        // Blocks qualify as they are; a second patch of ours counted them twice (removed 2026-12-03, owner).

        // ---------------------------------------------------------------- Chem Finisher recipes

        private static readonly List<ChemFinisherRecipe> added = new List<ChemFinisherRecipe>();

        /// <summary>Adds the four recipes to the Chem Finisher's list (once; the display names are refreshed each
        /// time, so a changed language shows). Called from game-load hooks: GetLocalized is not safe in OnEnable.</summary>
        public static void AddRecipes()
        {
            try
            {
                var list = ChemFinisherRecipe.chemFinisherRecipes;
                if (list == null) return;
                foreach (var n in Nutrients)
                {
                    string id = ItemId(n);
                    var recipe = list.Find(r => r != null && r.identifier == id);
                    if (recipe == null)
                    {
                        recipe = new ChemFinisherRecipe
                        {
                            identifier = id,
                            requiredVolume = VolumeUl,
                            isRequireDry = true,                               // like every vanilla recipe
                            activeIngredientId = n,
                        };
                        list.Add(recipe);
                        added.Add(recipe);
                    }
                    recipe.displayName = L("block" + Cap(n) + "Name");
                }
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] could not add the Chem Finisher recipes: " + e.Message); }
        }

        public static void RemoveRecipes()
        {
            try { foreach (var r in added) ChemFinisherRecipe.chemFinisherRecipes?.Remove(r); }
            catch (Exception) { }
            added.Clear();
        }
    }
}
