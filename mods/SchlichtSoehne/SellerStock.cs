using System;
using System.Collections.Generic;
using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// Visiting sellers bring Schlicht &amp; Söhne goods (owner, 2026-12-04).
    ///   Packages (owner, 2026-12-05: "about as often as the corresponding vanilla items"): whenever a seller lays out a
    ///   vanilla Chem Finisher product or a chemical supply crate, a package of the same kind comes with it (ChemistStock,
    ///   same chemicals and purity as Better Merchants' chemists), at most one per kind and visit, stolen if the vanilla
    ///   item is. So packages turn up exactly where and as often as those items do, whatever the seller: Caffeine Pills,
    ///   Birth Control Pills, Pink Alt Injectors bring a medicine; Dream Dust and Phanta Pills a drug; Nightmare Dust,
    ///   Zyanide Pills and Restricted Chemicals a restricted chemical; Common Chemicals a chemical. Orders the player paid
    ///   for (isOwend) bring none. Hook: PlayerStore.AddDirectSellingItemToTable(string, ...), which every vanilla seller
    ///   uses for these items.
    ///   Empty cases (owner, 2026-12-05): only the scavenger and thief household sellers, now and then (EmptyCaseChance,
    ///   10 % a visit by default): one case, picked by weight (CaseWeights). Hook: a postfix on the client factory wraps
    ///   the endAction that puts the stock on the counter (the last dialogue in the chain that has one); ours runs first.
    ///   Everyone else (the Water Trader and the Red Imp courier too) only brings cases with goods in them (Packing).
    /// </summary>
    internal static class SellerStock
    {
        public static ConfigEntry<float> PackageShare;

        /// <summary>Called from Init. Percent of matching vanilla offers that come with a package: 100 by default,
        /// 0 (none) to 100 (owner, 2026-12-05).</summary>
        public static void DefineOptions(ModConfig cfg)
        {
            PackageShare = cfg.Define("sellerPackageShare", 100f, "Shop", () => Common.L("sellerPackageShare"),
                0f, 100f, tooltip: () => Common.L("sellerPackageShareTip"));
        }

        /// <summary>Vanilla item laid out by a seller -> the group whose package comes with it.</summary>
        private static readonly Dictionary<string, Func<ChemistStock.Group>> Matching = new Dictionary<string, Func<ChemistStock.Group>>
        {
            ["caffeine_pill"] = () => ChemistStock.Medicine,
            ["birth_control_pill"] = () => ChemistStock.Medicine,
            ["pink_alt_injector"] = () => ChemistStock.Medicine,
            ["dream_dust"] = () => ChemistStock.Drug,
            ["fanta_pill"] = () => ChemistStock.Drug,
            ["nightmare_dust"] = () => ChemistStock.Restricted,
            ["zyanide_pill"] = () => ChemistStock.Restricted,
            ["restricted_chemical"] = () => ChemistStock.Restricted,
            ["common_chemical"] = () => ChemistStock.Chemical,
        };

        /// <summary>A seller lays out its whole stock in one frame: one package per group and frame.</summary>
        private static int frame = -1;
        private static readonly HashSet<ChemistStock.Group> offered = new HashSet<ChemistStock.Group>();
        private static bool adding;

        internal static void Accompany(string identifier, bool isOwend, bool isStolen)
        {
            if (adding || isOwend || identifier == null || !Matching.TryGetValue(identifier, out var group)) return;
            if (UnityEngine.Time.frameCount != frame) { frame = UnityEngine.Time.frameCount; offered.Clear(); }
            var g = group();
            if (!offered.Add(g)) return;
            if (!Roll(PackageShare == null ? 100f : PackageShare.Value)) return;
            var item = ChemistStock.Create(g);
            if (item == null) return;
            adding = true;
            try { PlayerStore.Instance.TryAddDirectSellingItemToTable(item, false, isStolen, false, 0); }
            finally { adding = false; }
        }

        internal static void Attach(StoreClient client, string who, Action offer)
        {
            try
            {
                Dialogue stock = null;
                for (var d = client?.mainDialogue; d != null; d = d.nextDialogue)
                    if (d.endAction != null) stock = d;
                if (stock == null) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] " + who + " has no stock action to add our goods to."); return; }
                Action previous = stock.endAction;
                stock.endAction = () =>
                {
                    try { offer(); }
                    catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] offer of " + who + " failed: " + e.Message); }
                    previous();
                };
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not hook " + who + ": " + e.Message); }
        }

        private static bool Roll(float percent) => RNG.Roll((int)Math.Round(Math.Max(0f, Math.Min(100f, percent))));

        /// <summary>Which empty case a household seller brings: each kind of case alike, its looks sharing its weight;
        /// the kraft Display Box only while the Nutrient Bar Dispenser runs.</summary>
        private static List<(string id, float weight)> CaseWeights()
        {
            var list = new List<(string, float)>
            {
                (Crates.DrinkCrate.Id, 0.5f), (Crates.DrinkCrateCream.Id, 0.5f),
                (Crates.BottleCrate.Id, 0.5f), (Crates.WaterCrate.Id, 0.5f),
                (Crates.PantryCrate.Id, 0.5f), (Crates.PantryCrateCream.Id, 0.5f),
                (Crates.SortingPack.Id, 0.5f), (Crates.SortingPackCream.Id, 0.5f),
            };
            if (Common.BarsOn) { list.Add((Crates.RationBox.Id, 0.5f)); list.Add((Crates.BarCarton.Id, 0.5f)); }
            else list.Add((Crates.RationBox.Id, 1f));
            return list;
        }

        internal static void Case(bool stolen)
        {
            if (!Roll(Common.EmptyCaseChance)) return;
            var list = CaseWeights();
            float total = 0f;
            foreach (var (_, w) in list) total += w;
            float pick = UnityEngine.Random.value * total;
            string id = list[list.Count - 1].id;
            foreach (var (i, w) in list) { if (pick < w) { id = i; break; } pick -= w; }
            PlayerStore.Instance.TryAddDirectSellingItemToTable(id, false, stolen, false, 0);
        }
    }

    [HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.AddDirectSellingItemToTable),
        new[] { typeof(string), typeof(bool), typeof(bool), typeof(bool), typeof(int) })]
    internal static class VanillaOfferPatch
    {
        private static void Postfix(string identifier, bool isOwend, bool isStolen)
        {
            try { SellerStock.Accompany(identifier, isOwend, isStolen); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] package with '" + identifier + "' failed: " + e.Message); }
        }
    }

    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateScavGenericSeller))]
    internal static class ScavSellerPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(string type, StoreClient __result)
        {
            if (type == "HOUSEHOLD_GOOD") SellerStock.Attach(__result, "the scavenger household seller", () => SellerStock.Case(false));
        }
    }

    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateThiefGenericSeller))]
    internal static class ThiefSellerPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(string type, StoreClient __result)
        {
            if (type == "HOUSEHOLD_GOOD") SellerStock.Attach(__result, "the thief household seller", () => SellerStock.Case(true));
        }
    }
}
