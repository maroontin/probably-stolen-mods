using System;
using System.Collections.Generic;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// Ready-mixed lab feed from the Nährwerk AG representative (owner, 2026-11-28 18:52): a bottle (2 l) or a jug
    /// (6 l) of plant matter, water and minerals in the lab's 16:8:1 ratio, contaminated like vanilla water (Contamination,
    /// the same as in Food Cubes, copied: the mods share no code). Prebuilt items, because the
    /// liquids are tags set after DirectoryMaster has created the container.
    /// </summary>
    internal static class FeedStock
    {
        public const string BottleId = "naehrwerkFeedBottle";
        public const string JugId = "naehrwerkFeedJug";

        // The lab's recipe (MeatLab.RecipeIds / RecipeUlPerKcal): 4/3 : 2/3 : 1/12 ml per kcal = 16 : 8 : 1.
        private static readonly (string id, int parts)[] Recipe = { ("plant_matter", 16), ("water", 8), ("mineral", 1) };

        public static void Enable()
        {
            PreBuiltItemHelper.preBuiltItems[BottleId] = () => CreateFilled("large_bottled_water");
            PreBuiltItemHelper.preBuiltItems[JugId] = () => CreateFilled("water_jug");
        }

        public static void Disable()
        {
            PreBuiltItemHelper.preBuiltItems.Remove(BottleId);
            PreBuiltItemHelper.preBuiltItems.Remove(JugId);
        }

        private static int Rand(int min, int maxExclusive) => RNG.GetRandomIntExculsive(min, maxExclusive);

        /// <summary>Filled to the brim with the 16:8:1 feed, contaminated like vanilla water (Contamination) to the
        /// degree the options roll.</summary>
        public static GameItem CreateFilled(string vanillaId)
        {
            var item = DirectoryMaster.Item(vanillaId, true);
            if (item == null) return null;
            GameBridge.RunSafe(() =>
            {
                long capacity = (long)WaterHelper.GetTotalCapacityML(item) * 1000;   // parts are µl
                if (capacity <= 0) return;
                GameBridge.ClearLiquids(item);
                var add = Contamination.Roll(capacity, LabMod.DirtyChance.Value, LabMod.HeavyChance.Value, LabMod.BadChance.Value);
                long used = 0;
                foreach (var v in add.Values) used += v;

                long feed = capacity - used;
                int recipeSum = 0;
                foreach (var r in Recipe) recipeSum += r.parts;
                long given = 0;
                for (int i = 0; i < Recipe.Length; i++)
                {
                    long ul = i == Recipe.Length - 1 ? feed - given : feed * Recipe[i].parts / recipeSum;
                    add.TryGetValue(Recipe[i].id, out long have);                // vanilla dirt includes minerals
                    add[Recipe[i].id] = have + ul; given += ul;
                }
                GameBridge.AddLiquids(item, add);
            }, "fill " + vanillaId + " with lab feed");
            return item;
        }
    }
}
