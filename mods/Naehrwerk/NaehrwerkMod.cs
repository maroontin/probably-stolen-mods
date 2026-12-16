using System;
using static Naehrwerk.Common;

namespace Naehrwerk
{
    /// <summary>
    /// Nährwerk AG framework (owner, 2026-11-28 17:21): the company shared by the Nährwerk machine mods.
    ///   - manufacturer "Nährwerk AG" for items with manufacturer id "naehrwerk" (source-routes.json, shown by AdvancedUI);
    ///   - Wild's network upgrade "Nährwerk AG" after Upper Levels Waste Management: the business card and the
    ///     phone contact (Representative);
    ///   - the representative, who sells what each installed Nährwerk mod lists (Representative.Stock);
    ///   - the logo (Textures/Paper/naehrwerkLogo for title pages, art/logo) and the representatives' portraits.
    /// Machine mods do not reference this assembly; they only use its ids (see Representative for the stock list).
    /// </summary>
    public class NaehrwerkMod : IMod
    {
        public const string ModId = "naehrwerk";

        // The Nutrient Bar Dispenser's second network upgrade; ours sits right after it on the same card
        // ("Introduction"): NetworkUpgradeLayout.PlaceCard chains an upgrade behind its prerequisite within a card.
        private const string WasteManagementUpgrade = "NB_WASTE_MANAGEMENT";
        public const string ContactUpgrade = "naehrwerkContact";
        private const int ContactUpgradeCost = 300;

        /// <summary>Weighted rolls from the stock table per representative visit (see Representative).</summary>
        public static ConfigEntry<int> RepRolls;

        public void Init(ModManifest manifest)
        {
            ModSettingsMenu.Join(manifest);           // OwnlyMe's shared Mod Settings window (ModSettingsMenu.cs)
            var cfg = ModHelper.GetConfig(ModId);
            // Labels are lazy: GetLocalized is not safe in Init.
            RepRolls = cfg.Define("repRolls", 6, "Nährwerk representative", () => L("optRepRolls"), 0, 30, () => L("optRepRollsTip"));   // 0 (machines and manuals only) to 5x
        }

        public void OnEnable()
        {
            if (InGame) RegisterUpgrade();          // in the main menu PlayerStore cannot be built yet (NRE in its ctor)
            ModHook.OnGameLoadedInit += RegisterUpgrade;
            ModHook.OnDifficultyApplied += RegisterUpgradeForNewGame;
            SettingsSliders.Notes["repRolls"] = v => Representative.HaulNote((int)Math.Round(v));   // the haul's spread next to the value
            Representative.Enable();
            Representative.RegisterTables();        // before the machine mods (this mod is their prerequisite) add entries
            MerchantTables.Register(ModId, "market");   // Better Merchants: opt out of its auto-stock (see MerchantTables)
            // Developer-only (F9 dev menu, needs dev.txt), like the dispenser's Waste Management entries.
            ModHelper.AddDebugFunction(ModId, "Modding", "Nährwerk: contact unlocked",
                () => { NetworkUpgrade.MarkUnlockedSilently(ContactUpgrade); Representative.Unlock(); }, false);
            ModHelper.AddDebugFunction(ModId, "Modding", "Nährwerk: ready to call", Representative.ReadyToCall, false);
        }

        public void OnDisable()
        {
            ModSettingsMenu.Leave();
            ModHook.OnGameLoadedInit -= RegisterUpgrade;
            ModHook.OnDifficultyApplied -= RegisterUpgradeForNewGame;
            Representative.Disable();
            ModHelper.RemoveNetworkUpgrades(ModId);
            ModHelper.RemoveDebugFunctions(ModId);
        }

        /// <summary>A game is running (the shop scene exists). OnEnable also runs in the main menu, where touching
        /// PlayerStore.Instance throws while building it.</summary>
        internal static bool InGame => EmporiumEntry.Instance != null;

        public static bool IsUnlocked() => ModHelper.IsNetworkUpgradeUnlocked(ContactUpgrade);

        private static void RegisterUpgrade()
        {
            try
            {
                ModHelper.AddNetworkUpgrade(ModId, ContactUpgrade, ContactUpgradeCost, "Introduction",
                    () => L("netTitle"), () => L("netDesc"),
                    OnUnlocked, null, ModId + ":naehrwerkNetIcon", new[] { WasteManagementUpgrade }, 0, null, null, false);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[Naehrwerk] Could not register the network upgrade: " + e); }
        }

        private static void RegisterUpgradeForNewGame(string difficultyId) => RegisterUpgrade();

        private static void OnUnlocked()
        {
            try { Representative.Unlock(); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[Naehrwerk] unlock failed: " + e); }
        }
    }
}
