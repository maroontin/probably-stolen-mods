using System;
using System.Collections.Generic;

namespace FoodPrinter
{
    /// <summary>
    /// Liquid and battery internals for the printer, the sieve and the lab. Every call was read from
    /// Assembly-CSharp.dll (build of 2026-11-27) and from how the Nutrient Bar Dispenser presses bars.
    /// </summary>
    internal static class GameBridge
    {
        // ---------------------------------------------------------------- liquids

        /// <summary>
        /// All liquids in a container (id -> µl). A container keeps one int tag per liquid (Liquid.currentPart, µl);
        /// WaterHelper.GetLiquidParts returns them in Liquid.Liquids order. The volume is their sum.
        /// </summary>
        public static Dictionary<string, long> Parts(GameItem container)
        {
            var d = new Dictionary<string, long>();
            if (container == null || !container.IsTag("LIQUID_CONTAINER_TAG")) return d;
            int[] parts = WaterHelper.GetLiquidParts(container);
            for (int j = 0; j < parts.Length && j < Liquid.Liquids.Count; j++)
                if (parts[j] > 0) d[Liquid.Liquids[j].identifier] = parts[j];
            return d;
        }

        public static long Volume(Dictionary<string, long> parts)
        {
            long v = 0;
            foreach (var x in parts.Values) v += x;
            return v;
        }

        private static void SetUl(GameItem container, string liquidId, long ul)
        {
            // Same as the dispenser's Slush.Set: enable the part tag and set it, skipping validation until Refresh.
            int v = (int)Math.Max(0, Math.Min(int.MaxValue, ul));
            container.ModifyTag(Liquid.GetCurrentPartFromId(liquidId), s => s.Enable().SetInt(v), true);
        }

        /// <summary>After changing parts: price/purity feature, water sprite and validation, as the dispenser does after pressing.</summary>
        private static void Refresh(GameItem container)
        {
            WaterFeatureHelper.OnLiquidContainerPourOutOf(container);
            WaterFeatureHelper.UpdateWaterFeature(container, false);
            SpriteHelper.UpdateWaterContainerSprite(container);
            container.Validate();
        }

        /// <summary>Empties a container without refreshing it (a vanilla bottle may come with water in it).</summary>
        public static void ClearLiquids(GameItem container)
        {
            foreach (var id in Parts(container).Keys) SetUl(container, id, 0);
        }

        /// <summary>Removes up to the given amounts (id -> µl) from a container and refreshes it.</summary>
        public static void TakeLiquids(GameItem container, Dictionary<string, long> take)
        {
            if (container == null) return;
            var parts = Parts(container);
            bool changed = false;
            foreach (var kv in take)
            {
                if (kv.Value <= 0 || !parts.TryGetValue(kv.Key, out long have) || have <= 0) continue;
                SetUl(container, kv.Key, Math.Max(0, have - kv.Value));
                changed = true;
            }
            if (changed) RunSafe(() => Refresh(container), "refresh feed tank");
        }

        /// <summary>Adds liquids (id -> µl) to a container through the game's own WaterHelper.AddLiquid (owner,
        /// 2026-12-01: vanilla first), which also mixes the temperature, then refreshes it like the dispenser does
        /// (price/purity feature, validation). Callers plan within the container's capacity. On a game build without
        /// AddLiquid the part tags are set directly, as before.</summary>
        public static void AddLiquids(GameItem container, Dictionary<string, long> add)
        {
            foreach (var kv in add)
            {
                if (kv.Value <= 0) continue;
                int amount = (int)Math.Min(int.MaxValue, kv.Value);
                try { VanillaAddLiquid(container, kv.Key, amount); }
                catch (MissingMethodException)
                {
                    Parts(container).TryGetValue(kv.Key, out long have);
                    SetUl(container, kv.Key, have + amount);
                }
            }
            RunSafe(() => Refresh(container), "refresh container");
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void VanillaAddLiquid(GameItem container, string liquidId, int amount)
            => WaterHelper.AddLiquid(container, liquidId, amount);

        /// <summary>
        /// A proportional slice of a container: `drawUl` of its total, every liquid in its own share.
        /// `keepUl` of that slice (also every liquid in its share) is returned for the cube; the rest is waste.
        /// With apply = false nothing is changed (used for the preview).
        /// </summary>
        public static void Slice(GameItem container, long drawUl, long keepUl, Dictionary<string, long> cube, bool apply)
        {
            var parts = Parts(container);
            long total = Volume(parts);
            if (total <= 0 || drawUl <= 0) return;
            drawUl = Math.Min(drawUl, total);
            keepUl = Math.Min(keepUl, drawUl);
            foreach (var kv in parts)
            {
                long take = (long)Math.Round(kv.Value * (double)drawUl / total);
                take = Math.Min(kv.Value, take);
                long keep = (long)Math.Round(take * (double)keepUl / drawUl);
                if (keep > 0) { cube.TryGetValue(kv.Key, out long v); cube[kv.Key] = v + keep; }
                if (apply && take > 0) SetUl(container, kv.Key, kv.Value - take);
            }
            if (apply) RunSafe(() => Refresh(container), "refresh tank");
        }

        // ---------------------------------------------------------------- energy

        /// <summary>
        /// PowerHelper.CanDrawPowerSource / DrawPowerSource are the game's own one-shot path: they handle
        /// plain batteries, hypertech batteries and current converters, and refresh the battery sprite.
        /// </summary>
        public static bool CanAfford(GameItem battery, int cost)
            => cost <= 0 || (battery != null && PowerHelper.CanDrawPowerSource(battery, cost));

        public static bool Pay(GameItem battery, int cost)
            => cost <= 0 || (battery != null && PowerHelper.DrawPowerSource(battery, cost));

        // ---------------------------------------------------------------- misc

        public static void RunSafe(Action a, string what)
        {
            try { a(); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] " + what + " failed: " + e); }
        }
    }
}
