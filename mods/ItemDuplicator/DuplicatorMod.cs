using System;

namespace ItemDuplicator
{
    public class DuplicatorMod : IMod
    {
        public const string ModId = "itemDuplicator";

        public static ConfigEntry<float> Factor;
        public static ConfigEntry<float> Threshold;
        public static ConfigEntry<float> Exponent;
        public static ConfigEntry<float> SmugglerChance;

        public void Init(ModManifest manifest)
        {
            ModSettingsMenu.Join(manifest);           // OwnlyMe's shared Mod Settings window (ModSettingsMenu.cs)
            var cfg = ModHelper.GetConfig(ModId);

            // Labels/tooltips are lazy lambdas: GetLocalized is not safe in Init. `section` is plain text.
            // Defaults: cost = 2x value up to a value of 160, then (value/160)^2 on top (intentionally steep):
            //   value 50 -> 100, 160 -> 320, 350 -> 1,530, 1000 -> 12,500 energy.
            Factor = cfg.Define("cost_factor", 2f, "Energy", () => ModHelper.GetLocalized(ModId, "opt_factor"),
                0f, 10f, tooltip: () => ModHelper.GetLocalized(ModId, "opt_factor_tip"));          // energy cost: 0 (free) to 5x
            Threshold = cfg.Define("threshold", 160f, "Energy", () => ModHelper.GetLocalized(ModId, "opt_threshold"),
                20f, 1000f, tooltip: () => ModHelper.GetLocalized(ModId, "opt_threshold_tip"));    // 160 -> 200: 0.1x to 5x
            Exponent = cfg.Define("exponent", 2f, "Energy", () => ModHelper.GetLocalized(ModId, "opt_exp"),
                1f, 10f, tooltip: () => ModHelper.GetLocalized(ModId, "opt_exp_tip"));             // up to 5x; below 1 is not steep

            // Share of Hypertech Smuggler visits that offer the Duplicator (it is an occasional endgame stock item).
            SmugglerChance = cfg.Define("smuggler_chance", 20f, "Shop", () => ModHelper.GetLocalized(ModId, "opt_smuggler"),
                2f, 100f, tooltip: () => ModHelper.GetLocalized(ModId, "opt_smuggler_tip"));       // 0.1x, percent
            SmugglerChance.OnChanged += _ => WriteMerchantStock();

            // Item factories are registered when the game builds the mod item directory.
            ModHook.OnModItemDirectoryInit += dir => dir.Add(DuplicatorMachine.ItemId, DuplicatorMachine.Create);
        }

        public void OnEnable()
        {
            WriteMerchantStock();                     // Better Merchants' night shops (see MerchantTables)
            // Developer-only spawn entry (F9 dev menu, needs dev.txt); plain English on purpose.
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Duplicator",
                () => SpawnAndPlace(DuplicatorMachine.ItemId), false);
        }

        /// <summary>
        /// ModHelper.SpawnItem only creates the item and does not put it anywhere, so place it ourselves:
        /// player inventory first, then the back counter, then the front counter.
        /// </summary>
        private static void SpawnAndPlace(string id)
        {
            try
            {
                var item = ModHelper.SpawnItem(id);
                if (item == null) { UnityEngine.Debug.LogWarning("[ItemDuplicator] could not create '" + id + "'"); return; }
                var shop = EmporiumEntry.Instance;
                if (shop != null)
                    foreach (var grid in new[] { shop.invElement, shop.backInvinvElement, shop.frontInvinvElement })
                        if (grid != null && GraphUtils.TryAcceptAll(grid, item, -1) == 0) return;
                item.Destroy();
                UnityEngine.Debug.LogWarning("[ItemDuplicator] no room for '" + id + "' in the inventory or on the counters");
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[ItemDuplicator] spawn of '" + id + "' failed: " + e); }
        }

        public void OnDisable()
        {
            ModSettingsMenu.Leave();
        }

        /// <summary>
        /// With Better Merchants, its Hypertech night shop offers the Duplicator at the Smuggler's chance (weight 1000 =
        /// one copy a night), and having a table keeps the Duplicator out of its auto-stock everywhere else.
        /// </summary>
        private static void WriteMerchantStock() =>
            MerchantTables.Set(ModId, "hypertech", DuplicatorMachine.ItemId,
                (float)Math.Round(Math.Max(0f, Math.Min(100f, SmugglerChance.Value))) * 10f);

        /// <summary>Energy needed to copy `item` (and everything inside it) under the current settings.</summary>
        public static int CostFor(GameItem item)
            => CostModel.ToEnergy(CostModel.Compute(GameBridge.GetValue(item), Factor.Value, Threshold.Value, Exponent.Value));

        /// <summary>
        /// Copy flow. Energy comes from the machine's own battery slot and is checked first, the copy is built, then it is placed in `output`.
        /// Nothing is charged unless at least part of the copy actually landed in the output
        /// (stacks that only partly fit are charged pro rata). The original is never touched.
        /// </summary>
        public static bool TryDuplicate(GameItem source, GameItem battery, GraphNodeStorage output, out string statusKey, out int charged)
        {
            statusKey = null; charged = 0;

            if (source == null) { statusKey = "ui_no_item"; return false; }
            if (source.identifier == DuplicatorMachine.ItemId) { statusKey = "ui_no_self"; return false; }

            int cost = CostFor(source);
            if (!GameBridge.CanAfford(battery, cost)) { statusKey = "ui_no_energy"; return false; }

            GameItem copy;
            int requested;
            try
            {
                copy = GameBridge.DeepClone(source);
                if (copy == null) { statusKey = "ui_failed"; return false; }
                requested = Math.Max(1, copy.unitCount);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning("[ItemDuplicator] clone failed for '" + source.identifier + "': " + e);
                statusKey = "ui_failed"; return false;
            }

            // TryAcceptAll returns how many units did NOT fit (0 = everything placed).
            int left = GraphUtils.TryAcceptAll(output, copy, -1);
            int placed = requested - left;
            if (placed <= 0)
            {
                copy.Destroy();
                statusKey = "ui_no_space"; return false;
            }
            if (left > 0) copy.Destroy(); // drop the units that did not fit

            charged = placed == requested ? cost : Math.Max(1, (int)Math.Ceiling(cost * (double)placed / requested));
            GameBridge.TryPay(battery, charged);
            return true;
        }
    }
}
