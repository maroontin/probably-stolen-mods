using System;
using HarmonyLib;
using UnityEngine;

namespace UnholyMeatObelisk
{
    /// <summary>
    /// The vanilla Scrap Compactor learns a third material besides Scrap Metal and Junk: Peat. Pressing, merging,
    /// taking a can out and the tooltip are the game's own (MaterialCompactorHelper); this mod only answers its lookups.
    /// </summary>
    public class UnholyMeatObeliskMod : IMod
    {
        public const string ModId = "unholyMeatObelisk";
        private const string HarmonyId = "mod.unholyMeatObelisk";
        internal const string LogTag = "[Unholy Meat Obelisk] ";

        private Harmony harmony;

        public void Init(ModManifest manifest)
        {
            ModHook.OnModItemDirectoryInit += dir => dir.Add(Obelisk.Id, Obelisk.Create);
        }

        public void OnEnable()
        {
            harmony = new Harmony(HarmonyId);
            foreach (var patch in new[]
            {
                typeof(KindOfToolForPatch), typeof(KindOfCompactedPatch), typeof(IsStoredByToolPatch),
                typeof(MaterialNamePatch), typeof(SetCountPatch), typeof(PlacedItemForSellingPatch),
            })
                harmony.CreateClassProcessor(patch).Patch();
            ModHook.OnCreateTooltipLate += Obelisk.OnTooltip;

            // Developer-only spawn entries (F9 dev menu, needs dev.txt); plain English on purpose.
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn Scrap Compactor and 5 Peat", () =>
            {
                Place(DirectoryMaster.Item(Obelisk.ToolId));
                for (int i = 0; i < 5; i++) Place(DirectoryMaster.Item(Obelisk.MaterialId));
            }, false);
            ModHelper.AddDebugFunction(ModId, ModHelper.DEBUG_CATEGORY_SPAWN, "Spawn full Unholy Meat Obelisk",
                () => Place(Obelisk.CreateFull()), false);
        }

        public void OnDisable()
        {
            ModHook.OnCreateTooltipLate -= Obelisk.OnTooltip;
            ModHelper.RemoveDebugFunctions(ModId);
            harmony?.UnpatchAll(HarmonyId);
            harmony = null;
            Reactions.Reset();
        }

        internal static string L(string key, params object[] args) => ModHelper.GetLocalized(ModId, key, args);

        private static void Place(GameItem item)
        {
            var shop = EmporiumEntry.Instance;
            if (item == null) return;
            if (shop != null)
                foreach (var grid in new[] { shop.invElement, shop.backInvinvElement, shop.frontInvinvElement })
                    if (grid != null && GraphUtils.TryAcceptAll(grid, item, -1) == 0) return;
            item.Destroy();
            Debug.LogWarning(LogTag + "no room in the inventory or on the counters");
        }
    }
}
