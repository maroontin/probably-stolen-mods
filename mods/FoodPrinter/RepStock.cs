using System;
using System.Collections.Generic;
using HarmonyLib;

namespace FoodPrinter
{
    /// <summary>
    /// What the Nährwerk AG representative (framework mod `naehrwerk`) brings for Food Cubes (owner, 2026-11-28 18:43):
    /// the Food Printer with its quick guide and the ZuFeSa Handbook, plus nutrient blocks of the four printer
    /// nutrients (sugar, protein, fat, mineral; Blocks), each with a random mix of contaminants. Until 2026-12-03 he
    /// brought 2 l bottles and 6 l jugs instead (owner: blocks only); those items stay defined for saves that hold them.
    /// Stock in the game's loot registry (owner, 2026-12-01: vanilla weighted rolls, see StockTables): the printer kit
    /// and the handbook come on every visit (core table), the bottles and jugs are rolled by weight (stock table).
    /// The old "itemId:percent,..." list in this mod's data (key naehrwerkStock) is still written for an older
    /// framework. The framework spawns everything with ItemSpawner.Spawn, which tries PreBuiltItemHelper first. DirectoryMaster.Item strips child items and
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

        /// <summary>Weight of each nutrient block in the representative's stock table (0 = never); the printer and
        /// handbook always come.</summary>
        public static ConfigEntry<int> BlockWeight;
        public static ConfigEntry<int> DirtyChance, HeavyChance, BadChance;
        /// <summary>Credits per litre, in Nutrients order (sugar, protein, fat, mineral).</summary>
        public static ConfigEntry<int>[] PricePerLitre;

        /// <summary>Called from Init (options must be defined there). Labels are lazy: GetLocalized is not safe in Init.
        /// Any change rewrites the stock list the representative reads.</summary>
        public static void DefineOptions(ModConfig cfg)
        {
            // Ranges (owner, 2026-12-02): 0.1x to 5x the default rounded to one significant figure (15 -> 20 -> up to 100).
            // Weights start at 0 (= not in the stock); prices never below 1; contamination chances stop at 100 %.
            int Sig(int def) { if (def <= 0) return def; double m = System.Math.Pow(10, System.Math.Floor(System.Math.Log10(def))); return (int)(System.Math.Round(def / m, System.MidpointRounding.AwayFromZero) * m); }
            int Lo(int def) => System.Math.Max(1, (int)System.Math.Round(Sig(def) * 0.1));
            ConfigEntry<int> Pct(string key, int def, string section, bool percent = false)
            {
                var e = cfg.Define(key, def, section, () => Common.L(key), percent ? Lo(def) : 0, percent ? System.Math.Min(100, Sig(def) * 5) : Sig(def) * 5, () => Common.L(key + "Tip"));
                e.OnChanged += _ => WriteStock();
                return e;
            }
            BlockWeight = Pct("repBlockWeight", 50, "Nährwerk representative");
            // Credits per litre of the nutrient itself (owner, 2026-11-30: the game prices every liquid as water,
            // and a container without water rates as Gutterflow, -90 %, so a 2 l bottle came to about 8 credits).
            ConfigEntry<int> Price(string key, int def)
                => cfg.Define(key, def, "Nährwerk representative", () => Common.L(key), Lo(def), Sig(def) * 5, () => Common.L("repPriceTip"));
            PricePerLitre = new[]
            {
                Price("repPriceSugar", 30), Price("repPriceProtein", 50), Price("repPriceFat", 60), Price("repPriceMineral", 20),
            };
            DirtyChance = Pct("contaminationChance", 100, "Contamination", true);
            HeavyChance = Pct("contaminationHeavyChance", 30, "Contamination", true);
            BadChance = Pct("contaminationBadChance", 10, "Contamination", true);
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
            foreach (var c in Containers)                         // no longer sold, kept for anything that still spawns them
                foreach (var n in Nutrients)
                {
                    string vanillaId = c.vanillaId, nutrient = n;
                    Register(ContainerId(c.part, n), () => CreateFilled(vanillaId, nutrient));
                }
            foreach (var n in Nutrients)                          // the representative's blocks: contaminated like the bottles were
            {
                string nutrient = n;
                Register(Blocks.ItemId(n), () => CreateBlock(nutrient));
            }
            ModHook.OnGameLoadedInit += WriteStockOnLoad;
            ModHook.OnDifficultyApplied += WriteStockForNewGame;
            WriteStock();
        }

        public static void Disable()
        {
            foreach (var id in registered) PreBuiltItemHelper.preBuiltItems.Remove(id);
            registered.Clear();
            ModHook.OnGameLoadedInit -= WriteStockOnLoad;
            ModHook.OnDifficultyApplied -= WriteStockForNewGame;
        }

        private static void Register(string id, Func<GameItem> factory)
        {
            PreBuiltItemHelper.preBuiltItems[id] = factory;
            registered.Add(id);
        }

        /// <summary>The old list for an older framework: printer and handbook always, the weights as percent chances.</summary>
        private static string Stock()
        {
            var list = new List<string> { PrinterKitId + ":100", FoodPrinterMod.HandbookId + ":100" };
            foreach (var n in Nutrients)
                list.Add(Blocks.ItemId(n) + ":" + BlockWeight.Value);
            return string.Join(",", list);
        }

        /// <summary>Defaults: printer and handbook every visit; per nutrient a block (weight 50).</summary>
        private static void WriteTables()
        {
            string mod = FoodPrinterMod.ModId;
            StockTables.Set(mod, StockTables.CoreTable, PrinterKitId, 1f);
            StockTables.Set(mod, StockTables.CoreTable, FoodPrinterMod.HandbookId, 1f);
            foreach (var n in Nutrients)
                StockTables.Set(mod, StockTables.StockTable, Blocks.ItemId(n), BlockWeight.Value);
        }

        internal static void WriteStock()
        {
            WriteTables();
            try { if (EmporiumEntry.Instance != null && PlayerStore.Instance != null) ModHelper.SetModData(FoodPrinterMod.ModId, StockKey, Stock()); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] could not list the stock: " + e.Message); }
        }

        private static void WriteStockForNewGame(string difficultyId) => WriteStockOnLoad();

        private static void WriteStockOnLoad() { StockTables.Reset(); WriteStock(); }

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
                SetPremium(item, nutrient, add[nutrient]);
            }, "fill " + vanillaId + " with " + nutrient);
            return item;
        }

        /// <summary>A 2 l block of one nutrient, contaminated to the degree the options roll (as the bottles were).
        /// alwaysDirty (dev menu): contaminated for sure; how badly still follows the heavy and bad chances.</summary>
        public static GameItem CreateBlock(string nutrient, bool alwaysDirty = false)
        {
            GameItem block = null;
            GameBridge.RunSafe(() =>
            {
                var add = Contamination.Roll(Blocks.VolumeUl, alwaysDirty ? 100 : DirtyChance.Value, HeavyChance.Value, BadChance.Value);
                long dirt = 0;
                foreach (var v in add.Values) dirt += v;
                add.TryGetValue(nutrient, out long same);                   // vanilla dirt includes minerals
                add[nutrient] = same + Blocks.VolumeUl - dirt;
                block = Blocks.Spawn(nutrient, add);
            }, "press a " + nutrient + " block");
            return block ?? Blocks.Spawn(nutrient);
        }

        /// <summary>A block's calories follow its content: the game grades a chemical product after every change of
        /// content (Chem Finisher, Blocks.Spawn, the factory), so the calories are recounted right after it.</summary>
        [HarmonyPatch(typeof(ChemicalProductHelper), nameof(ChemicalProductHelper.GradeProduct))]
        internal static class GradePatch
        {
            private static void Postfix(GameItem item)
            {
                if (Blocks.Is(item)) GameBridge.RunSafe(() => Blocks.UpdateCalories(item), "block calories");
            }
        }

        // ---------------------------------------------------------------- price of the representative's containers

        /// <summary>The premium this container got from the representative (credits); removed once its liquid changes.</summary>
        private const string PremiumTag = "foodPrinterRepPremium";

        /// <summary>
        /// The game values a filled container as water: 40 credits per litre of anything, and a container without
        /// water is Gutterflow (-90 %). The representative's containers get the nutrient's own price on top, as
        /// lateUnitValue: the game adds it after all percentages (purity, store events and the supplier markup leave
        /// it alone; ComposeStagedValue), saves it with the item and never touches it for liquid containers. Only the
        /// nutrient counts, so contamination makes a container cheaper. The premium goes as soon as the container's
        /// liquid is poured (PourOutOfPatch, PourIntoPatch), so poured out, refilled or drawn by the printer it is
        /// vanilla again. Reactions inside the bottle do not count (see below).
        /// </summary>
        private static void SetPremium(GameItem item, string nutrient, long nutrientUl)
        {
            int i = Array.IndexOf(Nutrients, nutrient);
            if (i < 0 || PricePerLitre == null) return;
            int premium = (int)Math.Round(PricePerLitre[i].Value * nutrientUl / 1000000.0, MidpointRounding.AwayFromZero);
            if (premium <= 0) return;
            item.lateUnitValue += premium;
            Common.WriteInt(item, PremiumTag, premium, true);
        }

        internal static void ClearPremium(GameItem item)
        {
            if (item == null || !item.IsTag(PremiumTag)) return;
            item.lateUnitValue = Math.Max(0, item.lateUnitValue - Common.ReadInt(item, PremiumTag));
            item.DisableTag(PremiumTag, true);
        }

        /// <summary>The player's ways of changing a container's liquid end in one of these two (read from
        /// Assembly-CSharp: pouring and removing; our own GameBridge.Refresh, used by the printer and the sieve, too).
        /// Not WaterFeatureHelper.OnLiquidChanged: the temperature tick fires it for any container with microbes
        /// (HandleMicrobeHeat counts as a reaction even when nothing changes), so a contaminated bottle lost its premium
        /// on its first tick (owner, 2026-12-01: only the player's pouring clears it).</summary>
        [HarmonyPatch(typeof(WaterFeatureHelper), nameof(WaterFeatureHelper.OnLiquidContainerPourOutOf))]
        internal static class PourOutOfPatch
        {
            private static void Postfix(GameItem gameItem) => ClearPremium(gameItem);
        }

        [HarmonyPatch(typeof(WaterFeatureHelper), nameof(WaterFeatureHelper.OnLiquidContainerPourInto))]
        internal static class PourIntoPatch
        {
            private static void Postfix(GameItem target) => ClearPremium(target);
        }
    }
}
