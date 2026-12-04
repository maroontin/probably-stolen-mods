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

        public static ConfigEntry<float> TraderChance;

        public void Init(ModManifest manifest)
        {
            var cfg = ModHelper.GetConfig(ModId);

            // Labels and tooltips are lazy lambdas: GetLocalized is not safe in Init.
            TraderChance = cfg.Define("traderChance", 50f, "Shop", () => ModHelper.GetLocalized(ModId, "optTraderChance"),
                5f, 100f, tooltip: () => ModHelper.GetLocalized(ModId, "optTraderChanceTip"));     // 0.1x, percent
            TraderChance.OnChanged += _ => WriteMerchantStock();
            ChemistStock.DefineOptions(cfg, WriteMerchantStock);      // Better Merchants' chemists (see ChemistStock)
            SellerStock.DefineOptions(cfg);                           // packages from visiting sellers

            ModHook.OnModItemDirectoryInit += dir =>
            {
                dir.Add(Crates.DrinkCrate.Id, Crates.DrinkCrate.Create);
                dir.Add(Crates.RationBox.Id, Crates.RationBox.Create);
                dir.Add(Crates.BottleCrate.Id, Crates.BottleCrate.Create);
                dir.Add(Crates.WaterCrate.Id, Crates.WaterCrate.Create);
                Packages.Register(dir);
            };
        }

        public void OnEnable()
        {
            ChemistStock.Enable();                    // the chemists' packages, as prebuilt stock ids
            WriteMerchantStock();                     // Better Merchants' night shops (see MerchantTables)
            // The Chem Finisher's package recipes: on load, and for a new game once the difficulty is applied.
            ModHook.OnGameLoadedInit += Packages.AddRecipes;
            ModHook.OnDifficultyApplied += AddRecipesForNewGame;
            // Package texts again once the language is surely loaded, and before each tooltip (see Packages).
            ModHook.OnGameLoadedLate += Packages.RefreshAllTexts;
            ModHook.OnCreateTooltipEarly += Packages.OnTooltip;

            // Developer-only spawn entries (F9 dev menu, needs dev.txt); plain English on purpose.
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Drink Crate",
                () => Common.SpawnAndPlace(Crates.DrinkCrate.Id), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Ration Box",
                () => Common.SpawnAndPlace(Crates.RationBox.Id), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Deposit Crate",
                () => Common.SpawnAndPlace(Crates.BottleCrate.Id), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn 4 empty beer + 4 wine bottles",
                () => { for (int i = 0; i < 4; i++) { Common.SpawnAndPlace("empty_beer_bottle"); Common.SpawnAndPlace("wine_bottle"); } }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Water Bottle Crate",
                () => Common.SpawnAndPlace(Crates.WaterCrate.Id), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn 750/450/250 ml bottles",
                () => { for (int i = 0; i < 3; i++) { Common.SpawnAndPlace("bottled_water"); Common.SpawnAndPlace("small_bottled_water"); Common.SpawnAndPlace("mini_bottle"); } }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn packages: caffeine, every size",
                () => { foreach (var s in Packages.Sizes) Common.Place(Packages.Spawn(s, ("caffeine", 100)), s.Id); }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn packages: 50 ml street dream dust + 1 l cut mineral",
                () =>
                {
                    Common.Place(Packages.Spawn(Packages.Sizes[2], ("dream_cap_extract", 70), ("physical_contaminant", 30)), Packages.Sizes[2].Id);
                    Common.Place(Packages.Spawn(Packages.Sizes[6], ("mineral", 50), ("sugar", 30), ("physical_contaminant", 20)), Packages.Sizes[6].Id);
                }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn chemist stock (one package per group)",
                () => { foreach (var g in ChemistStock.Groups) Common.Place(ItemSpawner.Spawn(g.StockId), g.StockId); }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn 12 cans + 6 rations",
                () =>
                {
                    for (int i = 0; i < 6; i++) { Common.SpawnAndPlace("soda_red"); Common.SpawnAndPlace("energy_drink"); }
                    for (int i = 0; i < 6; i++) Common.SpawnAndPlace(i % 2 == 0 ? "water_ration" : "water_ration_small");
                }, false);
        }

        public void OnDisable()
        {
            ModHook.OnGameLoadedInit -= Packages.AddRecipes;
            ModHook.OnDifficultyApplied -= AddRecipesForNewGame;
            ModHook.OnGameLoadedLate -= Packages.RefreshAllTexts;
            ModHook.OnCreateTooltipEarly -= Packages.OnTooltip;
            Packages.RemoveRecipes();
            ChemistStock.Disable();
        }

        private static void AddRecipesForNewGame(string difficultyId) => Packages.AddRecipes();

        /// <summary>
        /// With Better Merchants, its night shops offer the empty cases where our sellers do: the Water Trader's shop
        /// all four, the Red Imp's the Deposit Case, at the trader chance (weight 1000 = one copy a night); its chemists
        /// filled packages (ChemistStock), by their weights. Having tables also keeps the packages out of its
        /// auto-stock, which would make them empty.
        /// </summary>
        private static void WriteMerchantStock()
        {
            float weight = Common.TraderChance * 10f;
            foreach (var id in new[] { Crates.DrinkCrate.Id, Crates.RationBox.Id, Crates.BottleCrate.Id, Crates.WaterCrate.Id })
                MerchantTables.Set(ModId, "water", id, weight);
            MerchantTables.Set(ModId, "redimp", Crates.BottleCrate.Id, weight);
            foreach (var g in ChemistStock.Groups)
                MerchantTables.Set(ModId, g.Slot, g.StockId, g.Weight == null ? 1000f : Math.Max(0, g.Weight.Value));
        }
    }
}
