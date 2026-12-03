using System;
using HarmonyLib;
using static Naehrwerk.Common;

namespace Naehrwerk
{
    /// <summary>
    /// Nährwerk AG as a phone contact (owner, 2026-11-28 15:57). Wild's "Nährwerk AG" upgrade hands over Nährwerk's
    /// business card; calling the number sends a representative the next day who sells the products of every
    /// installed Nährwerk machine mod.
    /// Built 1:1 like the Nutrient Bar Dispenser's Waste Management contact (NutrientBarDispenser.WasteContact):
    ///   - a StorePhoneClient under its number in PlayerStore.PhoneClientDict (saved with the game), its dialogue
    ///     found through PhoneClientList.DialogFuncs[dialogFuncId], its name through the "ClientName" table
    ///     (LocHelper.Get prefix below);
    ///   - phone states: Introduction (3) on the first call, then Regular (4); placing an order calls UseService
    ///     (Cooldown 5 for cooldownDuration days);
    ///   - the visitor is a StoreClient factory in StoreClientListDict.storeClientDict, queued with
    ///     PlayerStore.QueueFuturClient(id, 1) for the next day; like the Retired Farmer his dialogue's end action
    ///     puts the goods on the table at market value.
    /// Stock (no assembly reference between the mods): the game's loot registry, see "stock" below (CoreTable,
    /// StockTable); older machine mods' "itemId:percent" lists in their mod data (key "naehrwerkStock") still work.
    /// Every item is created with ItemSpawner.Spawn(itemId): a prebuilt item (PreBuiltItemHelper.preBuiltItems, e.g. a
    /// machine with its note inside) or else DirectoryMaster.Item(itemId, true); everything is branded Nährwerk AG.
    /// </summary>
    internal static class Representative
    {
        public const long Number = 62479;
        private const string DialogId = "naehrwerkPhone";
        private const string NameKey = "naehrwerkContactName";      // ClientName key (see NamePatch)
        public const string VisitorId = "naehrwerkRep";
        public const string CardId = "naehrwerkCard";
        private const int CooldownDays = 3;
        private const string Player = "PLAYER";

        public const string StockKey = "naehrwerkStock";

        private static string Name => L("repContactName");

        public static void Enable()
        {
            PhoneClientList.DialogFuncs[DialogId] = Answer;
            StoreClientListDict.storeClientDict[VisitorId] = CreateVisitor;
            ModHook.OnGameLoadedLate += EnsureContact;
        }

        public static void Disable()
        {
            ModHook.OnGameLoadedLate -= EnsureContact;
            PhoneClientList.DialogFuncs.Remove(DialogId);
            StoreClientListDict.storeClientDict.Remove(VisitorId);
        }

        /// <summary>Upgrade bought: the business card onto the table (owned, free) and the number answers.</summary>
        public static void Unlock()
        {
            EnsureContact();
            var card = DirectoryMaster.Item(CardId, true);
            if (card != null) PlayerStore.Instance?.AddDirectToWeightedTable(Brand(card), true);
            var contact = Contact();
            if (contact != null) contact.phoneState = (StorePhoneClient.PhoneState)3;   // Introduction
        }

        /// <summary>Dev menu: skip the cooldown.</summary>
        public static void ReadyToCall()
        {
            var contact = Contact();
            if (contact != null && (int)contact.phoneState == 5) contact.currentCooldown = 1;
        }

        private static StorePhoneClient Contact() => StorePhoneClient.GetPhoneClientByNumber(Number);

        /// <summary>The contact exists in every save once the upgrade is bought (OnGameLoadedLate, like the dispenser).</summary>
        private static void EnsureContact()
        {
            var dict = PlayerStore.Instance?.PhoneClientDict;
            if (dict == null) return;
            if (!dict.TryGetValue(Number, out var contact) || contact == null)
            {
                contact = new StorePhoneClient
                {
                    displayName = "Nährwerk AG",
                    cooldownDuration = CooldownDays,
                    dialogFuncId = DialogId,
                    phoneClientType = (StorePhoneClient.PhoneClientType)1,               // Supplier
                    locID = NameKey,
                };
                dict[Number] = contact;
            }
            contact.cooldownDuration = CooldownDays;
            if (NaehrwerkMod.IsUnlocked() && ((int)contact.phoneState == 1 || (int)contact.phoneState == 0))
                contact.phoneState = (StorePhoneClient.PhoneState)3;
        }

        // ---------------------------------------------------------------- phone

        private static Dialogue Answer(StorePhoneClient contact)
        {
            switch ((int)contact.phoneState)
            {
                case 3: return Introduction(contact);
                case 4: return Order(contact);
                case 5: return Cooldown(contact);
                default: return PhoneDialogList.BugDialog();
            }
        }

        private static void EndCall() => PhoneUIManager.Instance?.OnPhoneDialogEnd(true);

        /// <summary>First call: who Nährwerk is; the first representative is sent right away.</summary>
        private static Dialogue Introduction(StorePhoneClient contact)
        {
            var first = new Dialogue();
            first.SetText(Name, L("repIntro1"))
                .NextDialogue().SetText(Name, L("repIntro2"))
                .NextDialogue().SetText(Name, L("repIntro3"))
                .NextDialogue().SetText(Player, LocHelper.GetLocalizedDialoguePhone("caulson_intro6", Array.Empty<object>()))
                .NextDialogue().SetText(Name, L("repIntro4"))
                .SetEndAction(() =>
                {
                    EndCall();
                    contact.phoneState = (StorePhoneClient.PhoneState)4;
                    contact.UseService();
                    PlayerStore.Instance?.QueueFuturClient(VisitorId, 1);
                });
            return first;
        }

        /// <summary>Regular call: send a representative, or hang up.</summary>
        private static Dialogue Order(StorePhoneClient contact)
        {
            var greet = new Dialogue();
            var ask = new Dialogue();
            var order = new Dialogue();
            var quit = new Dialogue();
            order.SetText(Player, L("repCallOrder"));
            quit.SetText(Player, LocHelper.GetLocalizedDialoguePhone("end_call", Array.Empty<object>()));
            ask.SetText(Name, L("repCall2"));
            greet.SetText(Name, L("repCall1")).SetNextDialogue(ask);
            ask.AddChoice(DirectoryMaster.Item("$", true), "", "", order, () =>
            {
                contact.UseService();
                PlayerStore.Instance?.QueueFuturClient(VisitorId, 1);
                order.NextDialogue().SetText(Name, L("repCallReady")).SetEndAction(EndCall);
            }, null);
            ask.AddChoice(DirectoryMaster.Item("$", true), "", "", quit, () =>
            {
                quit.NextDialogue().SetText(Name, LocHelper.GetLocalizedDialoguePhone("goodbye", Array.Empty<object>())).SetEndAction(EndCall);
            }, null);
            return PhoneUIManager.Instance != null && PhoneUIManager.Instance.isQuickDialCall ? ask : greet;
        }

        private static Dialogue Cooldown(StorePhoneClient contact)
        {
            var first = new Dialogue();
            first.SetText(Name, L("repCooldown1"))
                .NextDialogue().SetText(Name, L("repCooldown2", contact.currentCooldown))
                .NextDialogue().SetText(Player, LocHelper.GetLocalizedDialoguePhone("caulson_cooldown5", Array.Empty<object>()))
                .SetEndAction(EndCall);
            return first;
        }

        // ---------------------------------------------------------------- the visit

        /// <summary>The representative: a selling client with the suppliers' markup (owner, 2026-11-28 20:02), i.e. the
        /// vanilla feature "premiumBuy" in clientItemFeatureBuying, as StoreClientList.CreateSupplier does: 50 % times
        /// the difficulty's supplierMarkupMultiplier (ItemFeatureList.PremiumBuy / SupplierMarkup).</summary>
        private static StoreClient CreateVisitor()
        {
            var client = new StoreClient();
            client.identifier = VisitorId;
            client.nonShootable = true;
            client.displayName = L("repName");
            client.spriteName = PickSprite();
            StoreClientFactionSetup.InitUpperLevelCitizen(client);
            client.clientIntent = (StoreClient.ClientIntent)2;
            client.clientItemFeatureBuying.Add("premiumBuy");                            // supplier markup (difficulty)
            ModHelper.SetClientSource(client, NaehrwerkMod.ModId);
            client.mainDialogue.SetText(client.displayName, L("rep1"))
                .NextDialogue().SetText(client.displayName, L("rep2"))
                .SetEndAction(LayOutStock);
            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        // Own portraits (owner, 2026-11-28 16:07 / 16:26): 4 male + 4 female, recoloured vanilla lab and medical staff in Nährwerk
        // colours (art/rep_sprites.py), 288x211 like the vanilla client sprites. Client portraits are looked up by
        // name in SpriteDict.Instance.spriteDictionary, so ours are added there as sprites with the vanilla pivot
        // (centre) and 100 px per unit, built from the mod's loaded textures (LoadedMod.Textures, key "Items/<name>").
        // Lab and medical staff, 4 male + 4 female (owner kept this one of three trial sets, 2026-11-28 16:26):
        // Textures/Items/naehrwerkRepM0..M3, naehrwerkRepF0..F3.
        private static readonly string[] SpriteKeys = BuildKeys("naehrwerkRep");

        private static string[] BuildKeys(params string[] prefixes)
        {
            var keys = new System.Collections.Generic.List<string>();
            foreach (var p in prefixes)
                foreach (var g in new[] { "M", "F" })
                    for (int i = 0; i < 4; i++) keys.Add(p + g + i);
            return keys.ToArray();
        }

        /// <summary>The loader keys Textures/Items files as "Items/&lt;name&gt;" (ModLoader.LoadTextures) and also makes an
        /// item sprite under the bare name; take the texture from whichever is there.</summary>
        private static UnityEngine.Texture2D FindTexture(LoadedMod mod, string key)
        {
            if (mod.Textures != null)
            {
                if (mod.Textures.TryGetValue("Items/" + key, out var t) && t != null) return t;
                if (mod.Textures.TryGetValue(key, out t) && t != null) return t;
            }
            if (mod.Sprites != null && mod.Sprites.TryGetValue(key, out var sp) && sp != null) return sp.texture;
            return null;
        }

        private static string PickSprite()
        {
            try
            {
                var dict = SpriteDict.Instance?.spriteDictionary;
                var mod = ModLoader.Mods.Find(m => m?.Manifest != null && string.Equals(m.Manifest.ID, NaehrwerkMod.ModId, StringComparison.OrdinalIgnoreCase));
                if (dict != null && mod != null)
                    foreach (var key in SpriteKeys)
                        if (!dict.ContainsKey(key) && FindTexture(mod, key) is UnityEngine.Texture2D tex)
                        {
                            tex.filterMode = UnityEngine.FilterMode.Point;
                            dict[key] = UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0, 0, tex.width, tex.height),
                                new UnityEngine.Vector2(0.5f, 0.5f), 100f);
                        }
                var have = Array.FindAll(SpriteKeys, k => dict != null && dict.ContainsKey(k));
                if (have.Length > 0) return have[UnityEngine.Random.Range(0, have.Length)];
                UnityEngine.Debug.LogWarning("[Naehrwerk] representative portraits not found (mod " + (mod == null ? "missing" : "found")
                    + ", sprite list " + (dict == null ? "missing" : "found") + "); using a vanilla face");
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[Naehrwerk] representative sprites failed: " + e.Message); }
            return SpriteDict.GetRandomUpperSpriteName();                               // fallback: a vanilla upper-level face
        }

        // ---------------------------------------------------------------- stock (game's loot registry)

        /// <summary>
        /// The representative's stock lives in the game's loot registry (owner, 2026-12-01: vanilla first, and vanilla
        /// weighted rolls), like the vanilla vendors that roll tables (Food Surplus trader, Petty Thief):
        ///   - CoreTable: brought on every visit, one each (the machines and their manuals; like the Food Surplus
        ///     trader's guaranteed processed meat). Weights do not matter here.
        ///   - StockTable: rolled by weight, RepRolls times on an average visit (normally distributed, see Haul;
        ///     owner, 2026-12-02) (ModHelper.RollLootTable, which also fires
        ///     ModHook.OnLootRolled for other mods), repeats allowed, like the Hypertech Smuggler's five picks.
        /// Machine mods only add entries (ModHelper.AddLootEntry under their own mod id; a weight of 0 is a
        /// RemoveLootEntry). Only this mod registers the tables: the registry refuses empty tables, so each is
        /// registered with a placeholder that is removed right away (Remove keeps the table). This mod is the machine
        /// mods' prerequisite, so its journal entries come first.
        /// Older machine mods only write the "itemId:percent" list into their mod data (StockKey): those lists are still
        /// rolled the old way for every mod that has no entry in the tables.
        /// </summary>
        public const string CoreTable = "naehrwerkRepCore";
        public const string StockTable = "naehrwerkRepStock";
        private const string Placeholder = "naehrwerkRepPlaceholder";
        private static bool tablesRegistered;

        /// <summary>Once per session (the registry keeps its journal until the game closes).</summary>
        public static void RegisterTables()
        {
            if (tablesRegistered) return;
            try { RegisterTablesNow(); tablesRegistered = true; }
            catch (MissingMethodException) { UnityEngine.Debug.Log("[Naehrwerk] no loot registry on this game build: stock from mod data only"); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[Naehrwerk] could not register the stock tables: " + e.Message); }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void RegisterTablesNow()
        {
            foreach (var table in new[] { CoreTable, StockTable })
            {
                ModHelper.RegisterLootTable(NaehrwerkMod.ModId, table, (Placeholder, 1f));
                ModHelper.RemoveLootEntry(NaehrwerkMod.ModId, table, Placeholder);
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static System.Collections.Generic.List<LootEntry> Entries(string table) => ModHelper.GetLootEntries(table);

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static string RollStock() => ModHelper.RollLootTable(StockTable);

        /// <summary>Spawns, brands and lays out one item; false if the id is unknown.</summary>
        private static bool Offer(string itemId, string from)
        {
            var item = ItemSpawner.Spawn(itemId);
            if (item == null) { UnityEngine.Debug.LogWarning("[Naehrwerk] stock item '" + itemId + "' of " + from + " not found"); return false; }
            Sell(Brand(item));
            return true;
        }

        /// <summary>
        /// How many items a visit rolls (owner, 2026-12-02, same rule as the NIIPKM Lab Assistant): the setting is the
        /// average and the count is normally distributed around it, with a standard deviation of a quarter of the
        /// average (6 -> mostly 5 to 7), rounded and kept between 1 and twice the average minus 1 (symmetric limits,
        /// so the average stays the average).
        /// </summary>
        private static int Haul(int average)
        {
            if (average <= 0) return 0;
            // Box-Muller: two uniform numbers make one normally distributed one.
            double u1 = Math.Max(1e-9, UnityEngine.Random.value), u2 = UnityEngine.Random.value;
            double normal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
            int count = (int)Math.Round(average + normal * Spread(average), MidpointRounding.AwayFromZero);
            return Math.Max(HaulMin, Math.Min(HaulMax(average), count));
        }

        private const int HaulMin = 1;
        private static int HaulMax(int average) => 2 * average - 1;
        /// <summary>Standard deviation of the haul.</summary>
        private static double Spread(int average) => average / 4.0;

        /// <summary>The haul's spread for the settings window, shown after the slider's value: "mostly" is one
        /// standard deviation either side of the average (about two visits in three), the range is three.</summary>
        public static string HaulNote(int average)
        {
            if (average <= 0) return L("optRepRollsNone");
            double sd = Spread(average);
            int lo = Math.Max(HaulMin, (int)Math.Ceiling(average - sd)), hi = Math.Min(HaulMax(average), (int)Math.Floor(average + sd));
            int min = Math.Max(HaulMin, (int)Math.Ceiling(average - 3 * sd)), max = Math.Min(HaulMax(average), (int)Math.Floor(average + 3 * sd));
            return min == max ? L("optRepRollsAlways", min) : L("optRepRollsSpread", lo, hi, min, max);
        }

        /// <summary>Lays out the stock: the guaranteed items, the weighted rolls, then the old lists (see above).</summary>
        private static void LayOutStock()
        {
            int offered = 0;
            var inTables = new System.Collections.Generic.HashSet<string>();
            if (tablesRegistered)
            {
                try
                {
                    foreach (var e in Entries(CoreTable))
                    {
                        if (e?.sourceModId != null) inTables.Add(e.sourceModId);
                        if (e != null && e.weight > 0f && Offer(e.id, e.sourceModId ?? CoreTable)) offered++;
                    }
                    foreach (var e in Entries(StockTable))
                        if (e?.sourceModId != null) inTables.Add(e.sourceModId);
                    if (inTables.Count > 0)
                    {
                        int rolls = Haul(NaehrwerkMod.RepRolls.Value);
                        for (int i = 0; i < rolls; i++)
                        {
                            string id = RollStock();
                            if (id == null) break;                                  // nothing with a positive weight
                            if (Offer(id, StockTable)) offered++;
                        }
                    }
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[Naehrwerk] stock tables failed: " + e); }
            }

            foreach (var mod in ModLoader.Mods)
            {
                try
                {
                    string id = mod?.Manifest?.ID;
                    if (string.IsNullOrEmpty(id) || !mod.IsEnabled || inTables.Contains(id)) continue;
                    string list = ModHelper.GetModData(id, StockKey, null);
                    if (string.IsNullOrEmpty(list)) continue;
                    foreach (var entry in list.Split(','))
                    {
                        var parts = entry.Trim().Split(':');
                        if (parts.Length == 0 || parts[0].Length == 0) continue;
                        int percent = parts.Length > 1 && int.TryParse(parts[1], out int p) ? p : 100;
                        if (percent < 100 && !RNG.Roll(percent)) continue;
                        if (Offer(parts[0], id)) offered++;
                    }
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[Naehrwerk] stock of a mod failed: " + e); }
            }
            if (offered == 0) UnityEngine.Debug.LogWarning("[Naehrwerk] the representative has nothing to sell: no Nährwerk machine mod is installed");
        }

        /// <summary>The contact's name in the phone list: the game looks up locID in its "ClientName" table, which
        /// mods cannot extend (same patch as the dispenser's WasteContactName).</summary>
        [HarmonyPatch(typeof(LocHelper), "Get", typeof(string), typeof(string), typeof(object[]))]   // private in the game: by name
        internal static class NamePatch
        {
            static bool Prefix(string __0, string __1, ref string __result)
            {
                if (__1 != NameKey || __0 != "ClientName") return true;
                __result = L("repContactName");
                return false;
            }
        }
    }
}
