using System;
using HarmonyLib;

namespace SchlichtSoehne
{
    /// <summary>
    /// Visiting sellers bring Schlicht &amp; Söhne goods now and then (owner, 2026-12-04). Same hook as the Water Trader
    /// (WaterTraderStock.cs): a postfix on the client factory wraps the endAction that puts the stock on the counter
    /// (the last dialogue in the chain that has one); ours runs first. Thieves' and the Shady Pharmacist's goods are
    /// stolen, like the rest of their stock. The game's Merchant only buys, so he brings nothing.
    ///   Packages (ChemistStock, same chemicals and purity as Better Merchants' chemists), one roll per group:
    ///     Lower Level Chemist: chemicals, and restricted chemicals and drugs when he carries contraband;
    ///     rare Lower Level Chemist: chemicals, restricted chemicals, drugs; Shady Pharmacist: medicines, drugs;
    ///     scavenger med seller: medicines; thief med seller: medicines, drugs;
    ///     chem courier: chemicals, restricted chemicals; pharma courier: medicines (paid couriers only).
    ///   Cases: the scavenger and thief household sellers and the Junker, one case at the trader chance.
    /// </summary>
    internal static class SellerStock
    {
        public static ConfigEntry<float> PackageChance;

        /// <summary>Called from Init. Percent per group and visit, 0.1x to 5x of 30, capped at 100.</summary>
        public static void DefineOptions(ModConfig cfg)
        {
            PackageChance = cfg.Define("sellerPackageChance", 30f, "Shop", () => Common.L("sellerPackageChance"),
                3f, 100f, tooltip: () => Common.L("sellerPackageChanceTip"));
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

        internal static void Packages(bool stolen, params ChemistStock.Group[] groups)
        {
            foreach (var g in groups)
            {
                if (!Roll(PackageChance == null ? 30f : PackageChance.Value)) continue;
                var item = ChemistStock.Create(g);
                if (item != null) PlayerStore.Instance.TryAddDirectSellingItemToTable(item, false, stolen, false, 0);
            }
        }

        private static readonly string[] CaseIds = { Crates.DrinkCrate.Id, Crates.RationBox.Id, Crates.BottleCrate.Id, Crates.WaterCrate.Id };

        internal static void Case(bool stolen)
        {
            if (!Roll(Common.TraderChance)) return;
            PlayerStore.Instance.TryAddDirectSellingItemToTable(CaseIds[RNG.GetRandomInt(0, CaseIds.Length - 1)], false, stolen, false, 0);
        }
    }

    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateScavGenericSeller))]
    internal static class ScavSellerPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(string type, StoreClient __result)
        {
            if (type == "MEDICAL") SellerStock.Attach(__result, "the scavenger med seller", () => SellerStock.Packages(false, ChemistStock.Medicine));
            else if (type == "HOUSEHOLD_GOOD") SellerStock.Attach(__result, "the scavenger household seller", () => SellerStock.Case(false));
        }
    }

    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateThiefGenericSeller))]
    internal static class ThiefSellerPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(string type, StoreClient __result)
        {
            if (type == "MEDICAL") SellerStock.Attach(__result, "the thief med seller", () => SellerStock.Packages(true, ChemistStock.Medicine, ChemistStock.Drug));
            else if (type == "HOUSEHOLD_GOOD") SellerStock.Attach(__result, "the thief household seller", () => SellerStock.Case(true));
        }
    }

    [HarmonyPatch(typeof(StoreClientList), nameof(StoreClientList.CreateJunker))]
    internal static class JunkerPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(StoreClient __result) => SellerStock.Attach(__result, "the Junker", () => SellerStock.Case(false));
    }

    [HarmonyPatch(typeof(StoreClientList), nameof(StoreClientList.CreateJunkerSellOnly))]
    internal static class JunkerSellOnlyPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(StoreClient __result) => SellerStock.Attach(__result, "the Junker (selling only)", () => SellerStock.Case(false));
    }

    [HarmonyPatch(typeof(StoreClientList), nameof(StoreClientList.CreateShadyPharmacist))]
    internal static class ShadyPharmacistPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(StoreClient __result)
            => SellerStock.Attach(__result, "the Shady Pharmacist", () => SellerStock.Packages(true, ChemistStock.Medicine, ChemistStock.Drug));
    }

    [HarmonyPatch(typeof(StoreClientList), nameof(StoreClientList.CreateLowerLevelChemist), new[] { typeof(bool) })]
    internal static class LowerLevelChemistPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(bool carryContraband, StoreClient __result)
            => SellerStock.Attach(__result, "the Lower Level Chemist", () =>
            {
                if (carryContraband) SellerStock.Packages(false, ChemistStock.Chemical, ChemistStock.Restricted, ChemistStock.Drug);
                else SellerStock.Packages(false, ChemistStock.Chemical);
            });
    }

    [HarmonyPatch(typeof(StoreClientList), nameof(StoreClientList.CreateRareLowerLevelChemist))]
    internal static class RareChemistPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(StoreClient __result)
            => SellerStock.Attach(__result, "the rare Lower Level Chemist",
                () => SellerStock.Packages(false, ChemistStock.Chemical, ChemistStock.Restricted, ChemistStock.Drug));
    }

    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateCourrierChem))]
    internal static class ChemCourierPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(StoreClient __result)
            => SellerStock.Attach(__result, "the chem courier", () => SellerStock.Packages(false, ChemistStock.Chemical, ChemistStock.Restricted));
    }

    [HarmonyPatch(typeof(StoreClientListSupplier), nameof(StoreClientListSupplier.CreateCourrierPharma))]
    internal static class PharmaCourierPatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(StoreClient __result)
            => SellerStock.Attach(__result, "the pharma courier", () => SellerStock.Packages(false, ChemistStock.Medicine));
    }
}
