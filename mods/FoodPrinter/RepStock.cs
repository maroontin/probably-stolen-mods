using System;
using System.Collections.Generic;

namespace FoodPrinter
{
    /// <summary>
    /// What the Nährwerk AG representative (framework mod `naehrwerk`) brings for Food Cubes (owner, 2026-11-28 18:43):
    /// the Food Printer with its quick guide and the ZuFeSa Handbook, plus bottles and jugs of the four printer
    /// nutrients (sugar, protein, fat, mineral), each with a random mix of contaminants.
    /// The framework reads "itemId:percent,..." from this mod's data (key naehrwerkStock), rolls each entry and spawns
    /// it with ItemSpawner.Spawn, which tries PreBuiltItemHelper first. DirectoryMaster.Item strips child items and
    /// liquids are tags set after creation, so the printer kit and the filled containers are prebuilt items.
    /// </summary>
    internal static class RepStock
    {
        private const string StockKey = "naehrwerkStock";
        public const string PrinterKitId = "foodPrinterKit";

        // Vanilla containers: Large Bottled Water (2 l, FoodItemDirectory.LargeBottledWater) and the Water Jug
        // (6 l, FoodItemDirectory.WaterJug; owner, 2026-11-28 20:02: jugs, not 20 l tanks).
        private static readonly (string part, string vanillaId)[] Containers =
        {
            ("Bottle", "large_bottled_water"),
            ("Jug", "water_jug"),
        };

        // ---------------------------------------------------------------- options (owner, 2026-11-28 18:55)

        public static ConfigEntry<int> PrinterChance, HandbookChance, BottleChance, JugChance;
        public static ConfigEntry<int> DirtyChance, HeavyChance, BadChance;

        /// <summary>Called from Init (options must be defined there). Labels are lazy: GetLocalized is not safe in Init.
        /// Any change rewrites the stock list the representative reads.</summary>
        public static void DefineOptions(ModConfig cfg)
        {
            ConfigEntry<int> Pct(string key, int def, string section)
            {
                var e = cfg.Define(key, def, section, () => Common.L(key), 0, 100, () => Common.L(key + "Tip"));
                e.OnChanged += _ => WriteStock();
                return e;
            }
            PrinterChance = Pct("repPrinterChance", 100, "Nährwerk representative");
            HandbookChance = Pct("repHandbookChance", 100, "Nährwerk representative");
            BottleChance = Pct("repBottleChance", 50, "Nährwerk representative");
            JugChance = Pct("repJugChance", 20, "Nährwerk representative");
            DirtyChance = Pct("contaminationChance", 100, "Contamination");
            HeavyChance = Pct("contaminationHeavyChance", 30, "Contamination");
            BadChance = Pct("contaminationBadChance", 10, "Contamination");
        }

        // The printer's four tanks (PrinterMachine: sugar, protein, fat, minerals). Vanilla liquid ids.
        private static readonly string[] Nutrients = { "sugar", "protein", "fat", "mineral" };

        private static string Cap(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
        public static string ContainerId(string part, string nutrient) => "foodPrinter" + part + Cap(nutrient);

        private static readonly List<string> registered = new List<string>();

        public static void Enable()
        {
            Register(PrinterKitId, PrinterMachine.CreateWithNote);
            // No prebuilt entry for the handbook: ModHelper.SpawnPaperItem -> PaperBookRegistry.SpawnItem itself calls
            // ItemSpawner.Spawn(book item id), so one would loop forever (stack overflow, crashed the game 2026-11-28).
            foreach (var c in Containers)
                foreach (var n in Nutrients)
                {
                    string vanillaId = c.vanillaId, nutrient = n;
                    Register(ContainerId(c.part, n), () => CreateFilled(vanillaId, nutrient));
                }
            ModHook.OnGameLoadedInit += WriteStock;
            ModHook.OnDifficultyApplied += WriteStockForNewGame;
            WriteStock();
        }

        public static void Disable()
        {
            foreach (var id in registered) PreBuiltItemHelper.preBuiltItems.Remove(id);
            registered.Clear();
            ModHook.OnGameLoadedInit -= WriteStock;
            ModHook.OnDifficultyApplied -= WriteStockForNewGame;
        }

        private static void Register(string id, Func<GameItem> factory)
        {
            PreBuiltItemHelper.preBuiltItems[id] = factory;
            registered.Add(id);
        }

        /// <summary>Defaults: printer and handbook always; per nutrient a bottle (50 %) and a jug (20 %).</summary>
        private static string Stock()
        {
            var list = new List<string> { PrinterKitId + ":" + PrinterChance.Value, FoodPrinterMod.HandbookId + ":" + HandbookChance.Value };
            foreach (var c in Containers)
                foreach (var n in Nutrients)
                    list.Add(ContainerId(c.part, n) + ":" + (c.part == "Bottle" ? BottleChance.Value : JugChance.Value));
            return string.Join(",", list);
        }

        internal static void WriteStock()
        {
            try { if (EmporiumEntry.Instance != null && PlayerStore.Instance != null) ModHelper.SetModData(FoodPrinterMod.ModId, StockKey, Stock()); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] could not list the stock: " + e.Message); }
        }

        private static void WriteStockForNewGame(string difficultyId) => WriteStock();

        // ---------------------------------------------------------------- filled containers

        /// <summary>A vanilla container filled to the brim with one nutrient, contaminated like vanilla water
        /// (Contamination) to the degree the options roll.</summary>
        public static GameItem CreateFilled(string vanillaId, string nutrient)
        {
            var item = DirectoryMaster.Item(vanillaId, true);
            if (item == null) return null;
            GameBridge.RunSafe(() =>
            {
                long capacity = (long)WaterHelper.GetTotalCapacityML(item) * 1000;   // parts are µl
                if (capacity <= 0) return;
                GameBridge.ClearLiquids(item);
                var add = Contamination.Roll(capacity, DirtyChance.Value, HeavyChance.Value, BadChance.Value);
                long dirt = 0;
                foreach (var v in add.Values) dirt += v;
                add.TryGetValue(nutrient, out long same);                   // vanilla dirt includes minerals
                add[nutrient] = same + capacity - dirt;
                GameBridge.AddLiquids(item, add);
            }, "fill " + vanillaId + " with " + nutrient);
            return item;
        }
    }
}
