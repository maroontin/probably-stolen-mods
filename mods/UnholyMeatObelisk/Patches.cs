using System;
using HarmonyLib;
using UnityEngine;

namespace UnholyMeatObelisk
{
    // The compactor's lookups, each answered for Peat where the game's own table has no entry.
    // Left alone on purpose: KindOfMaterial. The Deconstructor asks it, and would press every can it finds in a machine.

    [HarmonyPatch(typeof(MaterialCompactorHelper), nameof(MaterialCompactorHelper.KindOfToolFor))]
    internal static class KindOfToolForPatch
    {
        private static void Postfix(GameItem tool, string materialId, ref MaterialCompactorHelper.Kind __result)
        {
            if (__result == null && materialId == Obelisk.MaterialId && tool != null && tool.identifier == Obelisk.ToolId)
                __result = Obelisk.Kind;
        }
    }

    [HarmonyPatch(typeof(MaterialCompactorHelper), nameof(MaterialCompactorHelper.KindOfCompacted))]
    internal static class KindOfCompactedPatch
    {
        private static void Postfix(GameItem compacted, ref MaterialCompactorHelper.Kind __result)
        {
            if (__result == null && compacted != null && compacted.identifier == Obelisk.Id) __result = Obelisk.Kind;
        }
    }

    [HarmonyPatch(typeof(MaterialCompactorHelper), "IsStoredByTool")]                // private in the game: by name
    internal static class IsStoredByToolPatch
    {
        private static void Postfix(string toolId, string itemId, ref bool __result)
        {
            if (toolId == Obelisk.ToolId && (itemId == Obelisk.Id || itemId == Obelisk.MaterialId)) __result = true;
        }
    }

    /// <summary>The game's fallback name for an unknown material is "Wire".</summary>
    [HarmonyPatch(typeof(MaterialCompactorHelper), nameof(MaterialCompactorHelper.MaterialName))]
    internal static class MaterialNamePatch
    {
        private static void Postfix(MaterialCompactorHelper.Kind kind, ref string __result)
        {
            if (kind == Obelisk.Kind) __result = LocHelper.GetLocalizedItem("item_processed_meat_name");
        }
    }

    /// <summary>Every change of the can count goes through here: the calories follow.</summary>
    [HarmonyPatch(typeof(MaterialCompactorHelper), "SetCount")]                      // private in the game: by name
    internal static class SetCountPatch
    {
        private static void Postfix(GameItem compacted, int count)
        {
            if (compacted != null && compacted.identifier == Obelisk.Id) Obelisk.SetCalories(compacted, count);
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.PlacedItemForSelling))]
    internal static class PlacedItemForSellingPatch
    {
        private static void Postfix(PlayerStore __instance, GameItem targetItem)
        {
            try { Reactions.OnPlaced(__instance, targetItem); }
            catch (Exception e) { Debug.LogWarning(UnholyMeatObeliskMod.LogTag + "reaction failed: " + e.Message); }
        }
    }

    /// <summary>A buyer who would take the obelisk comments on it, once per visit.</summary>
    internal static class Reactions
    {
        private const string ChefId = "privateChef";
        private const int ChefLines = 5, CustomerLines = 5;

        private static StoreClientInstance commented;

        public static void Reset() => commented = null;

        public static void OnPlaced(PlayerStore store, GameItem item)
        {
            if (item == null || item.identifier != Obelisk.Id || ItemPinHelper.IsPinned(item)) return;
            var visitor = store.currentClientInstance;
            var client = visitor?.GetClientBlueprint();
            if (client == null || visitor == commented || !client.IsClientBuyingThisItem(item)) return;
            commented = visitor;
            string key = client.identifier == ChefId ? "chef" + UnityEngine.Random.Range(1, ChefLines + 1)
                : "customer" + UnityEngine.Random.Range(1, CustomerLines + 1);
            var line = new Dialogue().SetText(client.displayName, UnholyMeatObeliskMod.L(key));
            line.priority = 4;                                       // like the game's own "right item" lines
            DialogUIManager.Instance.StartDialogue(line);
        }
    }
}
