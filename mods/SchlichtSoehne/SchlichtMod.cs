using System;

namespace SchlichtSoehne
{
    /// <summary>
    /// Schlicht &amp; Söhne: small conveniences from Nährwerk AG's friendly rival. The mod is a collection; each
    /// feature lives in its own file and registers its items here.
    /// </summary>
    public class SchlichtMod : IMod
    {
        public const string ModId = "schlichtSoehne";

        public static ConfigEntry<float> EmptyCaseChance;

        public void Init(ModManifest manifest)
        {
            ModSettingsMenu.Join(manifest);           // OwnlyMe's shared Mod Settings window (ModSettingsMenu.cs)
            var cfg = ModHelper.GetConfig(ModId);

            // Labels and tooltips are lazy lambdas: GetLocalized is not safe in Init.
            // Household sellers' empty cases (owner, 2026-12-05): 10 % by default -> 1 to 50 %. A new key: the old
            // "traderChance" (50 %) was rolled per case at the Water Trader and meant something else.
            EmptyCaseChance = cfg.Define("emptyCaseChance", 10f, "Shop", () => ModHelper.GetLocalized(ModId, "optEmptyCaseChance"),
                1f, 50f, tooltip: () => ModHelper.GetLocalized(ModId, "optEmptyCaseChanceTip"));
            ChemistStock.DefineOptions(cfg, WriteMerchantStock);      // Better Merchants' chemists (see ChemistStock)
            SellerStock.DefineOptions(cfg);                           // packages from visiting sellers
            MedicineCrafting.DefineOptions(cfg);                      // Kuon's medicine mod: uncertified packages
            Packing.DefineOptions(cfg);                               // offers that come packed in a case

            ModHook.OnModItemDirectoryInit += dir =>
            {
                dir.Add(Crates.DrinkCrate.Id, Crates.DrinkCrate.Create);
                dir.Add(Crates.DrinkCrateCream.Id, Crates.DrinkCrateCream.Create);
                dir.Add(Crates.RationBox.Id, Crates.RationBox.Create);
                dir.Add(Crates.BottleCrate.Id, Crates.BottleCrate.Create);
                dir.Add(Crates.WaterCrate.Id, Crates.WaterCrate.Create);
                dir.Add(Crates.BarCarton.Id, Crates.BarCarton.Create);
                dir.Add(Crates.PantryCrate.Id, Crates.PantryCrate.Create);
                dir.Add(Crates.PantryCrateCream.Id, Crates.PantryCrateCream.Create);
                dir.Add(Crates.SortingPack.Id, Crates.SortingPack.Create);
                dir.Add(Crates.SortingPackCream.Id, Crates.SortingPackCream.Create);
                Packages.Register(dir);
            };
        }

        public void OnEnable()
        {
            ChemistStock.Enable();                    // the chemists' packages, as prebuilt stock ids
            WriteMerchantStock();                     // Better Merchants' night shops (see MerchantTables)
            // The Chem Finisher's package recipes: on load, and for a new game once the difficulty is applied.
            ModHook.OnGameLoadedInit += Packages.AddRecipes;
            ModHook.OnGameLoadedInit += Tablets.AddRecipes;
            ModHook.OnDifficultyApplied += AddRecipesForNewGame;
            // Package reference prices and texts once everything is loaded, and before each tooltip (see Packages).
            ModHook.OnGameLoadedLate += Packages.OnLoadedLate;
            ModHook.OnCreateTooltipEarly += Packages.OnTooltip;

            // Developer-only spawn entries (F9 dev menu, needs dev.txt); plain English on purpose.
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn every case (both looks)",
                () => { foreach (var c in Crates.All) Common.SpawnAndPlace(c.Id); }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn case contents (cans, food, bottles, small items)",
                () =>
                {
                    foreach (var id in new[]
                    {
                        "soda_red", "soda_red", "energy_drink", "energy_drink", "mini_bottle",                   // carrier
                        "water_ration", "water_ration_small", "water_ration_small", "li_eat_snackbar", "cat_bar",        // display box
                        "nb_nutrient_bar", "nb_candy_bar",                                                       // (Nutrient Bar Dispenser)
                        "processed_juice", "processed_milk", "processed_meat", "cup_noodle",                     // pantry crate
                        "empty_beer_bottle", "wine_bottle", "bottled_water", "small_bottled_water", "large_bottled_water", // bottle case
                        "caffeine_pill", "caffeine_pill", "water_tablet", "dream_cap_seed", "bloomberry_seed", "coffee_bean", // sorting pack
                    })
                        Common.SpawnAndPlace(id);
                }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn packages (caffeine, every size)",
                () => { foreach (var s in Packages.Sizes) Common.Place(Packages.Spawn(s, ("caffeine", 100)), s.Id); }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn special packages (street, cut, Kuon, chemist stock)",
                () =>
                {
                    Common.Place(Packages.Spawn(Packages.Sizes[2], ("dream_cap_extract", 70), ("physical_contaminant", 30)), Packages.Sizes[2].Id);
                    Common.Place(Packages.Spawn(Packages.Sizes[6], ("mineral", 50), ("sugar", 30), ("physical_contaminant", 20)), Packages.Sizes[6].Id);
                    foreach (var id in new[] { "synaprest", "pe_oxymo", "pe_naloxgone" })
                        Common.Place(Packages.Spawn(Packages.Sizes[1], (id, 100)), Packages.Sizes[1].Id);
                    foreach (var g in ChemistStock.Groups) Common.Place(ItemSpawner.Spawn(g.StockId), g.StockId);
                }, false);
        }

        public void OnDisable()
        {
            ModSettingsMenu.Leave();
            ModHook.OnGameLoadedInit -= Packages.AddRecipes;
            ModHook.OnGameLoadedInit -= Tablets.AddRecipes;
            ModHook.OnDifficultyApplied -= AddRecipesForNewGame;
            ModHook.OnGameLoadedLate -= Packages.OnLoadedLate;
            ModHook.OnCreateTooltipEarly -= Packages.OnTooltip;
            Packages.RemoveRecipes();
            Tablets.RemoveRecipes();
            ChemistStock.Disable();
        }

        private static void AddRecipesForNewGame(string difficultyId)
        {
            Packages.AddRecipes();
            Tablets.AddRecipes();
            try { Packages.EnsureReferences(); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not build the package references: " + e.Message); }
        }

        /// <summary>
        /// With Better Merchants, its chemists sell filled packages (ChemistStock), by their weights (weight 1000 = one
        /// copy a night). Its night shops offer no empty cases (owner, 2026-12-05: only household sellers do, and Better
        /// Merchants has no household shop); having tables keeps all our items out of its auto-stock, which would make
        /// packages empty and sell cases anywhere.
        /// </summary>
        private static void WriteMerchantStock()
        {
            foreach (var g in ChemistStock.Groups)
                MerchantTables.Set(ModId, g.Slot, g.StockId, g.Weight == null ? 1000f : Math.Max(0, g.Weight.Value));
        }
    }
}
