using System;
using System.Collections.Generic;

namespace FoodPrinter
{
    /// <summary>
    /// Vanilla sugar, starch, protein and fat have no colour of their own: Liquid's constructor default is "67aaa5",
    /// the same teal as water. WaterHelper.GetLiquidContainerColor mixes Liquid.color weighted by amount x
    /// colorMultiplier, so giving these four their own colours makes containers show them (owner, 2026-11-28).
    /// Colours are the ones the handbook and cubes use. The liquid list is built once (Liquid's static constructor),
    /// so we set the colours when a game loads and put the originals back when the mod is disabled.
    /// </summary>
    internal static class LiquidColors
    {
        private static readonly (string id, string hex)[] Colors =
        {
            ("sugar", "d5d2b8"),     // cream
            ("starch", "c9bf9a"),    // pale beige
            ("protein", "a4715d"),   // tan
            ("fat", "c09766"),       // gold
        };

        private static readonly Dictionary<string, string> originals = new Dictionary<string, string>();

        public static void Apply()
        {
            try
            {
                foreach (var (id, hex) in Colors)
                {
                    var liquid = Liquid.GetLiquidFromId(id);
                    if (liquid == null) continue;
                    if (!originals.ContainsKey(id)) originals[id] = liquid.color;
                    liquid.color = hex;
                }
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] could not set liquid colours: " + e); }
        }

        public static void Restore()
        {
            try
            {
                foreach (var kv in originals)
                {
                    var liquid = Liquid.GetLiquidFromId(kv.Key);
                    if (liquid != null) liquid.color = kv.Value;
                }
                originals.Clear();
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] could not restore liquid colours: " + e); }
        }
    }
}
