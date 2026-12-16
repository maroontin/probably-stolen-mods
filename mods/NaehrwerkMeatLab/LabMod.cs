using System;
using System.Collections.Generic;
using static NaehrwerkMeatLab.Common;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// Nährwerk Meat Culture Lab (split off from Food Cubes, owner 2026-11-28 17:21; prerequisites `naehrwerk` and
    /// `nutrient_bar_dispenser`):
    ///   - the lab (MeatLab): grows meat overnight from feed, culture disks or meat samples, culture modules;
    ///   - culture disks, cultured flesh and culture modules (CultureItems); the Meat Culture Manual (Books/).
    /// Sold only by the Nährwerk AG representative of the framework mod: this mod writes its stock list into its own
    /// mod data ("naehrwerkStock", see the framework's Representative) whenever a game loads or starts. No reference
    /// to the framework's assembly; only its ids (manufacturer "naehrwerk", logo "naehrwerk:naehrwerkLogo").
    /// </summary>
    public class LabMod : IMod
    {
        public const string ModId = "naehrwerkMeatLab";
        public const string ManualId = "naehrwerkLabManual";
        private const string StockKey = "naehrwerkStock";

        public static ConfigEntry<int> EnergyPerNight;

        public void Init(ModManifest manifest)
        {
            ModSettingsMenu.Join(manifest);           // OwnlyMe's shared Mod Settings window (ModSettingsMenu.cs)
            var cfg = ModHelper.GetConfig(ModId);
            // Power drawn per night of growth, before Efficiency modules. Labels are lazy: GetLocalized is not safe in Init.
            EnergyPerNight = cfg.Define("energyPerNight", MeatLab.DefaultEnergyPerNight, "Meat Lab", () => ModHelper.GetLocalized(ModId, "optLabEnergy"),
                0, 250, tooltip: () => ModHelper.GetLocalized(ModId, "optLabEnergyTip"));          // 0 (free) to 5x of 50
            DefineStockOptions(cfg);                                                    // the representative's stock
            ModHook.OnModItemDirectoryInit += RegisterItems;
        }

        public void OnEnable()
        {
            // The lab as sold (tank and quick guide inside) is a prebuilt item: DirectoryMaster removes child items.
            PreBuiltItemHelper.preBuiltItems[MeatLab.KitId] = MeatLab.CreateWithNote;
            // No prebuilt entry for the manual: ModHelper.SpawnPaperItem -> PaperBookRegistry.SpawnItem itself calls
            // ItemSpawner.Spawn(book item id), so one would loop forever (stack overflow, crashed the game 2026-11-28).
            FeedStock.Enable();                                                         // ready-mixed feed
            ModHook.OnCreateTooltipLate += AddTooltip;
            ModHook.OnGameLoadedInit += WriteStockOnLoad;
            ModHook.OnDifficultyApplied += WriteStockForNewGame;
            WriteStock();
            MerchantTables.Register(ModId, "market");   // Better Merchants: opt out of its auto-stock (see MerchantTables)

            // Developer-only spawn entries (F9 dev menu, needs dev.txt); plain English on purpose.
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Meat Culture Lab",
                () => SpawnAndPlace(MeatLab.ItemId, MeatLab.CreateWithNote), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Meat Culture Manual",
                () => SpawnAndPlace(ManualId, CreateManual), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn feed bottle",
                () => SpawnAndPlace(FeedStock.BottleId, () => ItemSpawner.Spawn(FeedStock.BottleId)), false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Culture Disks",
                () =>
                {
                    foreach (CultureItems.Tier t in Enum.GetValues(typeof(CultureItems.Tier)))
                        for (int i = 0; i < CultureItems.Sizes.Length; i++)
                        {
                            string id = CultureItems.DiskId(t, i);
                            SpawnAndPlace(id, () => DirectoryMaster.Item(id, true));
                        }
                }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Culture Modules",
                () =>
                {
                    foreach (var k in CultureItems.ModuleKinds)
                    {
                        string id = CultureItems.ModuleId(k);
                        SpawnAndPlace(id, () => DirectoryMaster.Item(id, true));
                    }
                }, false);
        }

        public void OnDisable()
        {
            ModSettingsMenu.Leave();
            PreBuiltItemHelper.preBuiltItems.Remove(MeatLab.KitId);
            FeedStock.Disable();
            ModHook.OnCreateTooltipLate -= AddTooltip;
            ModHook.OnGameLoadedInit -= WriteStockOnLoad;
            ModHook.OnDifficultyApplied -= WriteStockForNewGame;
            ModHelper.RemoveDebugFunctions(ModId);
        }

        private static void RegisterItems(ModItemDirectory dir)
        {
            dir.Add(MeatLab.ItemId, MeatLab.Create);
            dir.Add(MeatLab.TankId, MeatLab.CreateTank);
            CultureItems.Register(dir);
        }

        internal static GameItem CreateManual() => Brand(ModHelper.SpawnPaperItem(ModId, ManualId));

        // ---------------------------------------------------------------- the representative's stock

        /// <summary>
        /// What the Nährwerk AG representative brings, in the game's loot registry (owner, 2026-12-01: vanilla weighted
        /// rolls, see StockTables): the lab with its manual on every visit (core table); rolled by weight (stock table):
        /// basic culture disks (100 per size), renewing disks (15 per size), product modules (15 each), hypertech disks
        /// (4 per size), the recycler (4), ready-mixed feed (bottle 35, jug 15). Weight 0 = never.
        /// </summary>
        private static void WriteTables()
        {
            StockTables.Set(ModId, StockTables.CoreTable, MeatLab.KitId, 1f);
            StockTables.Set(ModId, StockTables.CoreTable, ManualId, 1f);
            for (int s = 0; s < CultureItems.Sizes.Length; s++)
            {
                StockTables.Set(ModId, StockTables.StockTable, CultureItems.DiskId(CultureItems.Tier.Basic, s), BasicDiskChance.Value);
                StockTables.Set(ModId, StockTables.StockTable, CultureItems.DiskId(CultureItems.Tier.Renewing, s), RenewDiskChance.Value);
                StockTables.Set(ModId, StockTables.StockTable, CultureItems.DiskId(CultureItems.Tier.Hypertech, s), HyperDiskChance.Value);
            }
            foreach (var k in CultureItems.ModuleKinds)
                StockTables.Set(ModId, StockTables.StockTable, CultureItems.ModuleId(k), k == CultureItems.Recycler ? RecyclerChance.Value : ModuleChance.Value);
            StockTables.Set(ModId, StockTables.StockTable, FeedStock.BottleId, FeedBottleChance.Value);
            StockTables.Set(ModId, StockTables.StockTable, FeedStock.JugId, FeedJugChance.Value);
        }

        /// <summary>The old "itemId:percent" list for an older framework: lab and manual always, the weights as percent
        /// chances (capped at 100).</summary>
        private static string Stock()
        {
            var list = new List<string> { MeatLab.KitId + ":100", ManualId + ":100" };
            for (int s = 0; s < CultureItems.Sizes.Length; s++)
            {
                list.Add(CultureItems.DiskId(CultureItems.Tier.Basic, s) + ":" + BasicDiskChance.Value);
                list.Add(CultureItems.DiskId(CultureItems.Tier.Renewing, s) + ":" + RenewDiskChance.Value);
                list.Add(CultureItems.DiskId(CultureItems.Tier.Hypertech, s) + ":" + HyperDiskChance.Value);
            }
            foreach (var k in CultureItems.ModuleKinds)
                list.Add(CultureItems.ModuleId(k) + ":" + (k == CultureItems.Recycler ? RecyclerChance.Value : ModuleChance.Value));
            // Ready-mixed feed, contaminated like Food Cubes' nutrients (owner, 2026-11-28 18:52).
            list.Add(FeedStock.BottleId + ":" + FeedBottleChance.Value);
            list.Add(FeedStock.JugId + ":" + FeedJugChance.Value);
            return string.Join(",", list);
        }

        // Options for the stock and the feed's contamination (owner, 2026-11-28 18:55). Any change rewrites the list.
        public static ConfigEntry<int> BasicDiskChance, RenewDiskChance, HyperDiskChance,
            ModuleChance, RecyclerChance, FeedBottleChance, FeedJugChance, DirtyChance, HeavyChance, BadChance;

        private static void DefineStockOptions(ModConfig cfg)
        {
            // Ranges (owner, 2026-12-02): 0.1x to 5x the default rounded to one significant figure (15 -> 20 -> up to 100).
            // Weights start at 0 (= not in the stock); prices never below 1; contamination chances stop at 100 %.
            int Sig(int def) { if (def <= 0) return def; double m = System.Math.Pow(10, System.Math.Floor(System.Math.Log10(def))); return (int)(System.Math.Round(def / m, System.MidpointRounding.AwayFromZero) * m); }
            int Lo(int def) => System.Math.Max(1, (int)System.Math.Round(Sig(def) * 0.1));
            ConfigEntry<int> Pct(string key, int def, string section, bool percent = false)
            {
                var e = cfg.Define(key, def, section, () => L(key), percent ? Lo(def) : 0, percent ? System.Math.Min(100, Sig(def) * 5) : Sig(def) * 5, () => L(key + "Tip"));
                e.OnChanged += _ => WriteStock();
                return e;
            }
            const string rep = "Nährwerk representative";
            BasicDiskChance = Pct("repBasicDiskChance", 100, rep);
            RenewDiskChance = Pct("repRenewDiskChance", 15, rep);
            HyperDiskChance = Pct("repHyperDiskChance", 4, rep);
            ModuleChance = Pct("repModuleChance", 15, rep);
            RecyclerChance = Pct("repRecyclerChance", 4, rep);
            FeedBottleChance = Pct("repFeedBottleChance", 35, rep);
            FeedJugChance = Pct("repFeedJugChance", 15, rep);
            DirtyChance = Pct("contaminationChance", 100, "Contamination", true);
            HeavyChance = Pct("contaminationHeavyChance", 30, "Contamination", true);
            BadChance = Pct("contaminationBadChance", 10, "Contamination", true);
        }

        private static void WriteStock()
        {
            WriteTables();
            try { if (EmporiumEntry.Instance != null && PlayerStore.Instance != null) ModHelper.SetModData(ModId, StockKey, Stock()); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[NaehrwerkMeatLab] could not list the stock: " + e.Message); }
        }

        private static void WriteStockForNewGame(string difficultyId) => WriteStockOnLoad();

        private static void WriteStockOnLoad() { StockTables.Reset(); WriteStock(); }

        // ---------------------------------------------------------------- tooltip and dev menu

        private static void AddTooltip(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null) return;
            try { MeatLab.AddTooltip(builder, item); }                                     // the lab and its input
            catch (Exception e) { UnityEngine.Debug.LogWarning("[NaehrwerkMeatLab] tooltip failed: " + e); }
        }

        /// <summary>Dev-menu spawn into the player inventory, else the back or front counter.</summary>
        private static void SpawnAndPlace(string id, Func<GameItem> create)
        {
            try
            {
                var item = create();
                if (item == null) { UnityEngine.Debug.LogWarning("[NaehrwerkMeatLab] could not create '" + id + "'"); return; }
                var shop = EmporiumEntry.Instance;
                if (shop != null)
                    foreach (var grid in new[] { shop.invElement, shop.backInvinvElement, shop.frontInvinvElement })
                        if (grid != null && GraphUtils.TryAcceptAll(grid, item, -1) == 0) return;
                item.Destroy();
                UnityEngine.Debug.LogWarning("[NaehrwerkMeatLab] no room for '" + id + "'");
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[NaehrwerkMeatLab] spawn of '" + id + "' failed: " + e); }
        }
    }
}
