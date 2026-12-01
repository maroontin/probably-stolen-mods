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
                0f, 100f, tooltip: () => ModHelper.GetLocalized(ModId, "optTraderChanceTip"));

            ModHook.OnModItemDirectoryInit += dir =>
            {
                dir.Add(Crates.DrinkCrate.Id, Crates.DrinkCrate.Create);
                dir.Add(Crates.RationBox.Id, Crates.RationBox.Create);
                dir.Add(Crates.BottleCrate.Id, Crates.BottleCrate.Create);
                dir.Add(Crates.WaterCrate.Id, Crates.WaterCrate.Create);
            };
        }

        public void OnEnable()
        {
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
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn 12 cans + 6 rations",
                () =>
                {
                    for (int i = 0; i < 6; i++) { Common.SpawnAndPlace("soda_red"); Common.SpawnAndPlace("energy_drink"); }
                    for (int i = 0; i < 6; i++) Common.SpawnAndPlace(i % 2 == 0 ? "water_ration" : "water_ration_small");
                }, false);
        }

        public void OnDisable() { }
    }
}
