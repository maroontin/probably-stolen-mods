using System;
using System.Collections.Generic;
using HarmonyLib;
using static FoodPrinter.Common;

namespace FoodPrinter
{
    /// <summary>
    /// Coarse sieve (owner, 2026-11-28): a reusable filter for pitchers and other filter containers that strips
    /// Physical Contaminant out of dirty water. It CLOGS instead of wearing out and is CLEANED by emptying it.
    ///
    /// Filtering is the vanilla filter path (WaterHelper.HandleFilter, read from IL): a filter item has tag
    /// WATER_FILTER and int tag FILTER_SIZE_TAG and catches every liquid whose particle size is at least that size,
    /// spending durability per removal. Size 100 catches Physical Contaminant (100) and the 200s (plant matter,
    /// mushes, debris); microbes (50), organic waste (40), minerals (30) and everything finer pass.
    ///   - Clogging: durability is the capacity (Physical Contaminant: 2 durability per 1.5 ml; default 400, so ~300 ml).
    ///     At 0 the game lets everything through, like a clogged mesh.
    ///   - The caught liquid is not lost: a Harmony prefix/postfix on HandleFilter adds what was held back to
    ///     per-liquid int tags on the sieve (saved with the item).
    ///   - Cleaning: select the sieve and use it on a liquid container (the game's item-targets-item action, as
    ///     scrap metal uses it). The caught liquids are poured in as far as there is room, and the durability
    ///     comes back in the same proportion.
    /// </summary>
    internal static class CoarseSieve
    {
        public const string ItemId = "foodprinter_coarse_sieve";
        public const int FilterSize = 100;
        public const int DefaultDurability = 400;   // like the vanilla water filter: ~300 ml of Physical Contaminant per fill (setting sieve_durability)
        public const long Price = 30;          // reusable; the throwaway water filter costs 25
        private const string HeldPrefix = "FOODPRINTER_SIEVE_HELD_";

        public static GameItem Create()
        {
            var item = NewItem(ItemId);
            item.name = L("sieve_name");
            item.shortDescription = L("sieve_desc");
            item.flavorText = L("sieve_flavor");
            item.SetGameItemType("HOUSEHOLD_GOOD");
            item.SetGameItemType("FILTER");
            item.SetGameItemType("WATER_PURIFICATION_SUPPLY");
            item.ModifyTag("FILTER_SIZE_TAG", s => s.Enable().SetInt(FilterSize), false);
            item.SetValue(Price);
            item.EnableTag("WATER_FILTER", false);
            DurabilityHelper.InitItemWithDurabilityPricingMode2(item, Math.Max(1, FoodPrinterMod.SieveDurability?.Value ?? DefaultDurability), 1);
            AudioHelper.InitPlasticContainer(item);

            // Cleaning: select the sieve, then click a liquid container (same delegates as vanilla scrap metal).
            item.maySelectSlotItemFunc = (i, inv, slot) => true;
            item.canSelectSlotItemFunc = (i, inv, slot) => true;
            item.mayThisTargetItemFunc = CanEmptyInto;
            item.canThisTargetItemFunc = CanEmptyInto;
            item.onThisTargetItemFunc = EmptyInto;
            return item;
        }

        // ---------------------------------------------------------------- what the sieve holds

        private static string HeldTag(string liquidId) => HeldPrefix + liquidId.ToUpperInvariant();

        /// <summary>Liquids held back by the sieve, id -> µl.</summary>
        public static Dictionary<string, long> Held(GameItem sieve)
        {
            var d = new Dictionary<string, long>();
            if (sieve == null) return d;
            foreach (var liquid in Liquid.Liquids)
            {
                string tag = HeldTag(liquid.identifier);
                int ul = ReadInt(sieve, tag);
                if (ul > 0) d[liquid.identifier] = ul;
            }
            return d;
        }

        public static long HeldUl(GameItem sieve) => GameBridge.Volume(Held(sieve));

        private static void SetHeld(GameItem sieve, string liquidId, long ul)
            => WriteInt(sieve, HeldTag(liquidId), (int)Math.Max(0, Math.Min(int.MaxValue, ul)));

        /// <summary>Called from the HandleFilter patch: `caughtUl` of `liquidId` stayed in the sieve.</summary>
        internal static void Catch(GameItem sieve, string liquidId, int caughtUl)
        {
            if (caughtUl <= 0) return;
            SetHeld(sieve, liquidId, (long)ReadInt(sieve, HeldTag(liquidId)) + caughtUl);
        }

        // ---------------------------------------------------------------- cleaning

        private static bool CanEmptyInto(GameItem sieve, GameItem target)
            => sieve != null && target != null && target != sieve
               && target.IsTag("LIQUID_CONTAINER_TAG") && WaterHelper.GetFreeCapacity(target) > 0 && HeldUl(sieve) > 0;

        private static void EmptyInto(GameItem sieve, GameItem target)
        {
            try
            {
                var held = Held(sieve);
                long total = GameBridge.Volume(held);
                long room = WaterHelper.GetFreeCapacity(target);
                if (total <= 0 || room <= 0) return;
                double share = Math.Min(1.0, room / (double)total);   // as much as fits, every liquid in its share
                var poured = new Dictionary<string, long>();
                long pouredTotal = 0;
                foreach (var kv in held)
                {
                    long ul = share >= 1.0 ? kv.Value : (long)Math.Floor(kv.Value * share);
                    if (ul <= 0) continue;
                    poured[kv.Key] = ul;
                    pouredTotal += ul;
                    SetHeld(sieve, kv.Key, kv.Value - ul);
                }
                if (pouredTotal <= 0) return;
                GameBridge.AddLiquids(target, poured);
                // The mesh opens up again in the same proportion as it was emptied.
                int used = DurabilityHelper.GetMaxDurability(sieve) - DurabilityHelper.GetRealDurability(sieve);
                int back = pouredTotal >= total ? used : (int)Math.Round(used * (pouredTotal / (double)total));
                if (back > 0) DurabilityHelper.ChangeDurability(sieve, back);
                sieve.Validate();
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] emptying the sieve failed: " + e); }
        }

        public static string TooltipLine(GameItem sieve)
        {
            long ul = HeldUl(sieve);
            return ul > 0 ? L("tip_sieve_held", Nutrition.Ml(ul)) : null;
        }
    }

    /// <summary>
    /// Records what the coarse sieve holds back. HandleFilter(identifier, amount, source, filter) returns how much
    /// passes; the method overwrites `amount` while filtering, so the prefix keeps the original value.
    /// </summary>
    [HarmonyPatch(typeof(WaterHelper), nameof(WaterHelper.HandleFilter))]
    internal static class SieveFilterPatch
    {
        private static void Prefix(int amount, out int __state) => __state = amount;

        private static void Postfix(string identifier, GameItem filter, int __result, int __state)
        {
            try
            {
                if (filter == null || filter.identifier != CoarseSieve.ItemId) return;
                CoarseSieve.Catch(filter, identifier, __state - __result);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] sieve bookkeeping failed: " + e); }
        }
    }
}
