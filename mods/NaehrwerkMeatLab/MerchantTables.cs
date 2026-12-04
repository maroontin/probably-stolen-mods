using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// Better Merchants (`better_merchants`, Workshop 3834518042, by Erodenn) opens night shops and fills them with
    /// other mods' items by item type ("auto-stock"), made with the bare item factory: our packages and nutrient
    /// blocks came out empty, and machines skipped the sellers they belong to. Its documented opt-out: a mod that
    /// registers a loot table named `better_merchants.stock.&lt;slot&gt;.&lt;modId&gt;` is curated, so none of its items is
    /// auto-stocked and only its own tables decide what sells there (weight 1000 = one copy a night, less is a chance).
    /// Plain loot tables in the game's registry: no reference to that mod, and without it the tables are never read.
    /// On a game build without the registry nothing happens. The file is the same in every mod apart from the namespace.
    /// </summary>
    internal static class MerchantTables
    {
        private const string Prefix = "better_merchants.stock.";
        private const string Placeholder = "merchantTablesPlaceholder";

        private static readonly HashSet<string> registered = new HashSet<string>();
        private static readonly Dictionary<string, float> written = new Dictionary<string, float>();
        private static bool missing;

        public static string TableId(string slot, string modId) => Prefix + slot + "." + modId;

        /// <summary>Registers the (empty) table once per session; the registry keeps it until the game closes.
        /// The registry refuses empty registrations, so it is created with a placeholder that is removed again.</summary>
        public static void Register(string modId, string slot)
        {
            string table = TableId(slot, modId);
            if (missing || registered.Contains(table)) return;
            try { RegisterNow(modId, table); registered.Add(table); }
            catch (MissingMethodException) { missing = true; }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[" + modId + "] could not register '" + table + "': " + e.Message); }
        }

        /// <summary>Sets one item's weight in this mod's table for a shop (0 takes it out). Writes only changes.</summary>
        public static void Set(string modId, string slot, string itemId, float weight)
        {
            Register(modId, slot);
            if (missing) return;
            string table = TableId(slot, modId);
            string key = table + "|" + itemId;
            bool had = written.TryGetValue(key, out float last) && last > 0f;
            if (had ? last == weight : weight <= 0f) return;
            try
            {
                if (weight <= 0f) Remove(modId, table, itemId);
                else if (had) Weight(modId, table, itemId, weight);
                else Add(modId, table, itemId, weight);
                written[key] = weight;
            }
            catch (MissingMethodException) { missing = true; }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[" + modId + "] merchant table entry '" + itemId + "' failed: " + e.Message); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RegisterNow(string modId, string table)
        {
            ModHelper.RegisterLootTable(modId, table, (Placeholder, 1f));
            ModHelper.RemoveLootEntry(modId, table, Placeholder);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Add(string modId, string table, string itemId, float weight) => ModHelper.AddLootEntry(modId, table, itemId, weight);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Weight(string modId, string table, string itemId, float weight) => ModHelper.SetLootWeight(modId, table, itemId, weight);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Remove(string modId, string table, string itemId) => ModHelper.RemoveLootEntry(modId, table, itemId);
    }
}
