using System;
using System.Collections.Generic;
using static FoodPrinter.Common;

namespace FoodPrinter
{
    /// <summary>
    /// Food Cubes - a Nutrient Bars Addon (prerequisites `nutrient_bar_dispenser` and `naehrwerk`, the Nährwerk AG
    /// framework that prints the manufacturer line and provides the logo), all made by "Nährwerk AG":
    ///   - Food Printer (PrinterMachine, Nutrition, Cubes, Substances): prints ZuFeSa cubes from four tanks;
    ///   - Coarse Sieve (CoarseSieve): a reusable filter that clogs and is cleaned by emptying it;
    ///   - liquid colours for sugar, starch, protein and fat (LiquidColors); the ZuFeSa Handbook (Books/).
    /// This class holds the settings, item registration, shop offers, dev-menu spawns and the tooltip hook.
    /// No reflection and no types from the dispenser (they are internal); only its public ids are used:
    /// the network upgrades `NB_NUTRIENT_BARS` and `NB_WASTE_MANAGEMENT` and the starting scenario `nb_slop_salesman`.
    /// </summary>
    public class FoodPrinterMod : IMod
    {
        public const string ModId = "foodPrinter";

        // Same unlock the dispenser itself uses (NutrientBarDispenser.Market.IsUnlocked).
        private const string NutrientBarsUpgrade = "NB_NUTRIENT_BARS";
        private const string SlopSalesmanScenario = "nb_slop_salesman";
        // The dispenser's second network upgrade ("Upper Levels Waste Management", needs NB_NUTRIENT_BARS;
        // NutrientBarDispenser.WasteContact.RegisterUpgrade). The Food Printer needs it too (owner, 2026-11-28).
        private const string WasteManagementUpgrade = "NB_WASTE_MANAGEMENT";
        public static ConfigEntry<float> EnergyPerLitre;
        public static ConfigEntry<float> ValuePer500Kcal;
        public static ConfigEntry<float> InventorChance;
        public static ConfigEntry<int> SieveDurability;
        /// <summary>Better Merchants: weight of each nutrient block at its night shop (1000 = one a night, 0 = never).</summary>
        public static ConfigEntry<int>[] MerchantBlockWeight;
        /// <summary>Where each block sells with Better Merchants (owner, 2026-12-04), in MerchantBlockWeight order.</summary>
        private static readonly (string nutrient, string slot)[] MerchantShops =
            { ("mineral", "mining"), ("fat", "market"), ("protein", "market"), ("sugar", "farm") };

        public void Init(ModManifest manifest)
        {
            ModSettingsMenu.Join(manifest);           // OwnlyMe's shared Mod Settings window (ModSettingsMenu.cs)
            var cfg = ModHelper.GetConfig(ModId);

            // Labels/tooltips are lazy lambdas: GetLocalized is not safe in Init. `section` is plain text.
            // 100 per litre: 1x1 (0.15 l) 15, 2x2 (1.2 l) 120, 3x3 405, 4x4 (9.6 l) 960 - a disposable battery holds ~1000.
            EnergyPerLitre = cfg.Define("energy_per_litre", 100f, "Printing", () => ModHelper.GetLocalized(ModId, "opt_energy"),
                0f, 500f, tooltip: () => ModHelper.GetLocalized(ModId, "opt_energy_tip"));         // 0 (free) to 5x
            // Price per ml before the grade. 0.18 = 27 per 150 ml, about what a pure 150 ml (~608 kcal) would be at the
            // dispenser's 22 credits per 500 kcal.
            ValuePer500Kcal = cfg.Define("value_per_500_kcal", 22f, "Printing", () => ModHelper.GetLocalized(ModId, "opt_value"),
                2f, 100f, tooltip: () => ModHelper.GetLocalized(ModId, "opt_value_tip"));          // 22 -> 20: 0.1x to 5x
            InventorChance = cfg.Define("inventor_chance", 40f, "Shop", () => ModHelper.GetLocalized(ModId, "opt_inventor"),
                4f, 100f, tooltip: () => ModHelper.GetLocalized(ModId, "opt_inventor_tip"));       // 0.1x, percent
            // Coarse sieve capacity (owner, 2026-11-28): 400 like the vanilla water filter, i.e. ~300 ml of
            // Physical Contaminant per fill. Applies to newly made sieves; existing ones keep their saved maximum.
            SieveDurability = cfg.Define("sieve_durability", CoarseSieve.DefaultDurability, "Sieve", () => ModHelper.GetLocalized(ModId, "opt_sieve"),
                40, 2000, tooltip: () => ModHelper.GetLocalized(ModId, "opt_sieve_tip"));          // 0.1x to 5x
            RepStock.DefineOptions(cfg);                          // what the Nährwerk representative brings
            SellerStock.DefineOptions(cfg);                       // cubes from visiting food sellers
            // Better Merchants' night shops (MerchantTables): weight 1000 = one block a night; 0 (never) to 5x.
            MerchantBlockWeight = new ConfigEntry<int>[MerchantShops.Length];
            for (int i = 0; i < MerchantShops.Length; i++)
            {
                string key = "merchantWeight" + char.ToUpperInvariant(MerchantShops[i].nutrient[0]) + MerchantShops[i].nutrient.Substring(1);
                MerchantBlockWeight[i] = cfg.Define(key, 1000, "Better Merchants", () => ModHelper.GetLocalized(ModId, key),
                    0, 5000, () => ModHelper.GetLocalized(ModId, "merchantWeightTip"));
                MerchantBlockWeight[i].OnChanged += _ => WriteMerchantStock();
            }
            ModHook.OnModItemDirectoryInit += RegisterItems;
        }

        public void OnEnable()
        {
            ModHook.OnPlaceInventorInventoryItemLate += OfferAtInventor;
            ModHook.OnGameLoadedInit += LiquidColors.Apply;
            ModHook.OnGameLoadedInit += Blocks.AddRecipes;        // the Chem Finisher's nutrient block recipes
            ModHook.OnDifficultyApplied += AddRecipesForNewGame;
            ModHook.OnCreateTooltipLate += AddTooltip;
            RepStock.Enable();                                    // what the Nährwerk representative brings
            DietPages.Enable();                                   // handbook pages only while Diet Expansion runs
            WriteMerchantStock();                                 // Better Merchants' night shops (see MerchantTables)
            // Developer-only spawn entries (F9 dev menu, needs dev.txt); plain English on purpose.
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Food Printer",
                () => SpawnAndPlace("Food Printer", PrinterMachine.CreateWithNote), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn ZuFeSa Cube 2x2",
                () => SpawnAndPlace(Cubes.IdFor(2), () => ModHelper.SpawnItem(Cubes.IdFor(2))), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn 4 seller cubes (random size, purity, utilisation)",
                () => { for (int i = 0; i < 4; i++) SpawnAndPlace("seller cube", SellerStock.SellerCube); }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn ZuFeSa Handbook",
                () => SpawnAndPlace(HandbookId, CreateHandbook), false);
            // Nutrient blocks, one of each (owner, 2026-12-03; they replace the old bottles entry): pure = 100 % nutrient
            // (Lab Pure), impure = always contaminated like the representative's (the heavy/bad chances still apply).
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn pure nutrient blocks",
                () => { foreach (var n in Blocks.Nutrients) { string nutrient = n;
                            SpawnAndPlace(Blocks.ItemId(nutrient), () => Blocks.Spawn(nutrient)); } }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn impure nutrient blocks",
                () => { foreach (var n in Blocks.Nutrients) { string nutrient = n;
                            SpawnAndPlace(Blocks.ItemId(nutrient), () => RepStock.CreateBlock(nutrient, true)); } }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Coarse Sieve",
                () => SpawnAndPlace(CoarseSieve.ItemId, () => ModHelper.SpawnItem(CoarseSieve.ItemId)), false);
        }

        public void OnDisable()
        {
            ModSettingsMenu.Leave();
            ModHook.OnPlaceInventorInventoryItemLate -= OfferAtInventor;
            ModHook.OnGameLoadedInit -= LiquidColors.Apply;
            ModHook.OnGameLoadedInit -= Blocks.AddRecipes;
            ModHook.OnDifficultyApplied -= AddRecipesForNewGame;
            Blocks.RemoveRecipes();
            LiquidColors.Restore();
            ModHook.OnCreateTooltipLate -= AddTooltip;
            RepStock.Disable();
            DietPages.Disable();
            ModHelper.RemoveDebugFunctions(ModId);
        }

        /// <summary>
        /// Dev-menu spawn. ModHelper.SpawnItem only creates the item (ItemSpawner.Spawn -> DirectoryMaster.Item) and
        /// does not put it anywhere, so place it ourselves: player inventory first, then the back counter, then the
        /// front counter (the grids ModHelper.MoveItemTo* use). Developer-only messages stay English.
        /// </summary>
        private static void SpawnAndPlace(string id, Func<GameItem> create)
        {
            try
            {
                var item = create();
                if (item == null) { UnityEngine.Debug.LogWarning("[FoodPrinter] could not create '" + id + "'"); return; }
                var shop = EmporiumEntry.Instance;
                if (shop != null)
                    foreach (var grid in new[] { shop.invElement, shop.backInvinvElement, shop.frontInvinvElement })
                        if (grid != null && GraphUtils.TryAcceptAll(grid, item, -1) == 0) return;
                item.Destroy();
                UnityEngine.Debug.LogWarning("[FoodPrinter] no room for '" + id + "' in the inventory or on the counters");
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] spawn of '" + id + "' failed: " + e); }
        }

        // ---------------------------------------------------------------- handbook

        /// <summary>Paper book in Books/foodprinter_handbook.json; its item block declares the readable item.</summary>
        public const string HandbookId = "foodprinter_handbook";

        internal static GameItem CreateHandbook() => Brand(ModHelper.SpawnPaperItem(ModId, HandbookId));

        private static void AddRecipesForNewGame(string difficultyId) => Blocks.AddRecipes();

        /// <summary>
        /// With Better Merchants, its night shops sell the nutrient blocks where the nutrient comes from (owner,
        /// 2026-12-04): GP Mining the mineral block, the Gutter Market (and the retired rancher there) fat and protein,
        /// the greenhouse (and the retired farmer) sugar; weights from the settings, 1000 = one a night. Spawned blocks go through the
        /// representative's prebuilt entry (RepStock), so they come filled and contaminated like his. Having tables also
        /// keeps every other item of this mod out of its auto-stock.
        /// </summary>
        private static void WriteMerchantStock()
        {
            for (int i = 0; i < MerchantShops.Length; i++)
                MerchantTables.Set(ModId, MerchantShops[i].slot, Blocks.ItemId(MerchantShops[i].nutrient),
                                   MerchantBlockWeight == null ? 1000f : Math.Max(0, MerchantBlockWeight[i].Value));
        }

        private static void RegisterItems(ModItemDirectory dir)
        {
            dir.Add(PrinterMachine.ItemId, PrinterMachine.Create);
            dir.Add(CoarseSieve.ItemId, CoarseSieve.Create);
            Cubes.Register(dir);
            Blocks.Register(dir);                                 // nutrient blocks (Chem Finisher, representative)
        }

        // ---------------------------------------------------------------- shop

        /// <summary>Nutrient Bars unlocked (the dispenser's own check): enough for the Coarse Sieve.</summary>
        public static bool IsUnlocked()
            => ModHelper.IsNetworkUpgradeUnlocked(NutrientBarsUpgrade) || ModHelper.IsStartingScenario(SlopSalesmanScenario);

        /// <summary>The Food Printer and its handbook also need the dispenser's second upgrade, Waste Management.</summary>
        public static bool IsPrinterUnlocked()
            => IsUnlocked() && ModHelper.IsNetworkUpgradeUnlocked(WasteManagementUpgrade);

        /// <summary>
        /// The Inventor's stock, each with the shop chance per visit: the Coarse Sieve once Nutrient Bars are unlocked;
        /// with Upper Levels Waste Management the Food Printer with the ZuFeSa Handbook (like the dispenser: prebuilt
        /// machines with their quick guide).
        /// </summary>
        private static void OfferAtInventor(List<GameItem> ownedItems)
        {
            try
            {
                if (PlayerStore.Instance == null || !IsUnlocked()) return;
                int chance = ShopChance;
                if (chance <= 0) return;
                if (RNG.Roll(chance))                                                       // consumable: own roll
                    PlayerStore.Instance.TryAddDirectSellingItemToTable(CoarseSieve.ItemId, false, false, false, 0);
                if (!IsPrinterUnlocked()) return;
                if (!RNG.Roll(chance)) return;
                Sell(PrinterMachine.CreateWithNote());
                Sell(CreateHandbook());
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] Could not stock the Inventor: " + e); }
        }

        // ---------------------------------------------------------------- tooltip

        private static void AddTooltip(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null) return;
            try
            {
                // Cubes get no extra lines (owner, 2026-11-27): the game's own tooltip is enough.
                if (item.identifier == PrinterMachine.ItemId) TipLine(builder, PrinterMachine.TooltipLine(item));
                else if (item.identifier == CoarseSieve.ItemId)
                {
                    string line = CoarseSieve.TooltipLine(item);
                    if (line != null) TipLine(builder, line);
                }
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] tooltip failed: " + e); }
        }
    }
}
