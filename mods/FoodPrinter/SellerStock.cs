using System;
using System.Collections.Generic;
using HarmonyLib;

namespace FoodPrinter
{
    /// <summary>
    /// Visiting food sellers bring a ZuFeSa now and then (owner, 2026-12-04): the scavenger and the thief food
    /// sellers (the thief's is stolen, like the rest of his stock). Same hook as the Item Duplicator's Smuggler offer:
    /// a postfix on the client factory wraps the endAction that puts the stock on the counter; ours runs first.
    /// The game's Merchant and spacer food clients only buy, so they bring nothing.
    /// A cube from a seller is a full 1x1 to 3x3 ZuFeSa of whatever the seller pressed it from: printed at the default
    /// utilisation, its ingredients contaminated by the same rolls as the representative's nutrient blocks.
    /// </summary>
    internal static class SellerStock
    {
        public static ConfigEntry<float> Chance;

        /// <summary>Called from Init. Percent per visit, 0.1x to 5x of 30, capped at 100.</summary>
        public static void DefineOptions(ModConfig cfg)
        {
            Chance = cfg.Define("sellerCubeChance", 30f, "Shop", () => Common.L("sellerCubeChance"),
                3f, 100f, tooltip: () => Common.L("sellerCubeChanceTip"));
        }

        /// <summary>Wraps the client's stock action (the last dialogue in the chain that has an endAction).</summary>
        internal static void Attach(StoreClient client, string who, Action offer)
        {
            try
            {
                Dialogue stock = null;
                for (var d = client?.mainDialogue; d != null; d = d.nextDialogue)
                    if (d.endAction != null) stock = d;
                if (stock == null) { UnityEngine.Debug.LogWarning("[FoodPrinter] " + who + " has no stock action to add cubes to."); return; }
                Action previous = stock.endAction;
                stock.endAction = () =>
                {
                    GameBridge.RunSafe(offer, "cube offer of " + who);
                    previous();
                };
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] could not hook " + who + ": " + e.Message); }
        }

        /// <summary>Rolls the chance once per visit and lays a cube on the counter.</summary>
        internal static void OfferCube(bool stolen)
        {
            float chance = Chance == null ? 30f : Chance.Value;
            if (!RNG.Roll((int)Math.Round(Math.Max(0f, Math.Min(100f, chance))))) return;
            var cube = SellerCube();
            if (cube != null) PlayerStore.Instance.TryAddDirectSellingItemToTable(cube, false, stolen, false, 0);
        }

        /// <summary>
        /// A full ZuFeSa, 1x1 (60 %), 2x2 (30 %) or 3x3 (10 %), printed the way a player would: each of the four tank
        /// slices from its own, separately contaminated batch (the representative's rolls, so some come clean and some
        /// dirty), at a random utilisation from 70 to 100 %. Grade, calories and value follow from that, as for a print.
        /// </summary>
        internal static GameItem SellerCube()
        {
            int r = RNG.GetRandomInt(1, 100);
            int side = r <= 60 ? 1 : r <= 90 ? 2 : 3;
            int units = side * side * side;
            int util = Nutrition.UtilMin + Nutrition.UtilStep * RNG.GetRandomInt(0, (Nutrition.UtilMax - Nutrition.UtilMin) / Nutrition.UtilStep);
            var kept = Nutrition.KeptUl(units);
            string[] ids = { Liquid.LIQUID_SUGAR, Liquid.LIQUID_PROTEIN, Liquid.LIQUID_FAT, Liquid.LIQUID_MINERAL };

            var contents = new Dictionary<string, long>();
            void Add(string id, long ul) { if (ul > 0) contents[id] = (contents.TryGetValue(id, out long had) ? had : 0) + ul; }
            for (int t = 0; t < ids.Length; t++)
            {
                var dirt = Contamination.Roll(kept[t], RepStock.DirtyChance.Value, RepStock.HeavyChance.Value, RepStock.BadChance.Value);
                long dirtUl = 0;
                foreach (var kv in dirt) { Add(kv.Key, kv.Value); dirtUl += kv.Value; }
                Add(ids[t], kept[t] - Math.Min(dirtUl, kept[t]));
            }

            var makeup = Nutrition.Analyse(contents, util, Nutrition.Recipe.ZuFeSa, DietExpansion.On);
            var cube = DirectoryMaster.Item(Cubes.IdFor(side), true);
            if (cube == null) return null;
            Cubes.Configure(cube, units, contents, makeup);
            cube.Validate();                                                   // as after printing
            return cube;
        }
    }

    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateScavGenericSeller))]
    internal static class ScavFoodSellerPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(string type, StoreClient __result)
        {
            if (type == "FOOD") SellerStock.Attach(__result, "the scavenger food seller", () => SellerStock.OfferCube(false));
        }
    }

    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateThiefGenericSeller))]
    internal static class ThiefFoodSellerPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(string type, StoreClient __result)
        {
            if (type == "FOOD") SellerStock.Attach(__result, "the thief food seller", () => SellerStock.OfferCube(true));
        }
    }
}
