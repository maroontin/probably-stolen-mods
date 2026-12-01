using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// This mod's entries in the Nährwerk AG representative's stock tables, which the framework mod `naehrwerk`
    /// registers in the game's loot registry (see its Representative): CoreTable = brought on every visit,
    /// StockTable = rolled by weight. Only entries are added here (under this mod's id); a weight of 0 removes the
    /// entry, because the registry refuses weights of 0. Each entry is written only when it changed, so the
    /// registry's journal does not grow with every load. On a game build without the registry nothing happens here
    /// and the framework rolls the old mod data list instead.
    /// The file is the same in every Nährwerk machine mod apart from the namespace.
    /// </summary>
    internal static class StockTables
    {
        public const string CoreTable = "naehrwerkRepCore";
        public const string StockTable = "naehrwerkRepStock";

        private static readonly Dictionary<string, float> written = new Dictionary<string, float>();
        private static bool missing;

        public static void Set(string modId, string table, string itemId, float weight)
        {
            if (missing) return;
            string key = table + "|" + itemId;
            if (written.TryGetValue(key, out float last) ? last == weight : weight <= 0f) return;   // unchanged, or never added
            try
            {
                if (weight > 0f) Add(modId, table, itemId, weight);
                else Remove(modId, table, itemId);
                written[key] = weight;
            }
            catch (MissingMethodException) { missing = true; }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[" + modId + "] stock table entry '" + itemId + "' failed: " + e.Message); }
        }

        /// <summary>Write every entry again on the next Set (each game load): should an entry ever have been recorded
        /// before the framework registered its tables, the registry dropped it, and a later Add restores it.</summary>
        public static void Reset() => written.Clear();

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Add(string modId, string table, string itemId, float weight) => ModHelper.AddLootEntry(modId, table, itemId, weight);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Remove(string modId, string table, string itemId) => ModHelper.RemoveLootEntry(modId, table, itemId);
    }
}
