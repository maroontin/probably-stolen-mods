using System;
using System.Collections.Generic;
using System.Linq;

namespace ItemDuplicator
{
    /// <summary>
    /// The only file that touches game item / save / power internals.
    /// Every call below was read from Assembly-CSharp.dll (build of 2026-11-27); see the project notes.
    /// </summary>
    internal static class GameBridge
    {
        // ---------------------------------------------------------------- value

        /// <summary>
        /// Value of the item AND everything inside it, WITHOUT current market effects, so the copy cost does
        /// not change with store events, trade bonuses or the customer at the counter.
        /// Visits the item plus FindAllChildItems() once each, like GameItem.GetRefreshedValue(), so nothing is
        /// counted twice. Do NOT sum GetBaseValue() over children: GetBaseValue already includes child value
        /// through GetItemMiscValue(.., includeChildren: true), which would double count nested contents.
        /// It ignores stack counts, so the root's stack size is applied here.
        /// Falls back to GetRefreshedValue() (market effects included) if a helper is missing on an older build.
        /// </summary>
        public static long GetValue(GameItem item)
        {
            long v;
            try { v = MarketFreeValue(item); }
            catch (Exception) { v = item.GetRefreshedValue(); }
            return v * Math.Max(1, item.unitCount);
        }

        /// <summary>
        /// GetRefreshedValue() without its market part. Per node the game computes (GameItem.ComposeItemValue,
        /// AccumulateFeatureStages, both private; read from Assembly-CSharp.dll of 2026-11-29):
        ///   round(( max(0, base * (1 + innate/100)) * max(0, 1 + market/100)
        ///           + containerSale * max(0, 1 + (market - events)/100) + lateUnitValue ) * final)
        /// with base = GetComplexeItemValue() + unitValue, innate/market = summed GetCurrentValueMod() of the
        /// enabled Innate/Market-stage features, final = product of max(0, 1 + mod/100) over Final-stage
        /// features, and market also holding the active store events' modifiers for the item's tags.
        /// Here market and events are 0, and only lasting features count: Normale and Special. Event,
        /// Temporary, TemporaryBuying, TemporarySelling and ClientTemporary features are trade effects.
        /// Wear features of liquid containers are skipped when the container has a container price, as the game does.
        /// </summary>
        private static long MarketFreeValue(GameItem item)
        {
            var nodes = new List<GameItem>(item.FindAllChildItems() ?? new List<GameItem>()) { item };
            long total = 0;
            foreach (var node in nodes)
            {
                if (node == null) continue;
                long baseValue = node.GetComplexeItemValue() + node.unitValue;
                long innate = 0;
                double final = 1.0;
                if (node.itemFeatures != null)
                {
                    foreach (var f in node.itemFeatures)
                    {
                        if (f == null || f.isDisabled) continue;
                        if (f.featureType != ItemFeature.FeatureType.Normale && f.featureType != ItemFeature.FeatureType.Special) continue;
                        if (WaterHelper.IsShellWearFeature(f) && WaterHelper.GetContainerPrice(node) > 0) continue;
                        var stage = f.GetValueStage();
                        if (stage == ItemFeature.ValueStage.Innate) innate += f.GetCurrentValueMod();
                        else if (stage == ItemFeature.ValueStage.Final) final *= Math.Max(0.0, 1.0 + f.GetCurrentValueMod() / 100.0);
                        // ValueStage.Market: current market effect, left out on purpose
                    }
                }
                double value = (Math.Max(0.0, baseValue * (1.0 + innate / 100.0))
                                + WaterHelper.GetContainerSalePrice(node)
                                + node.lateUnitValue) * final;
                total += GameItem.CheckValueSafe((long)Math.Round(value));
            }
            return total;
        }

        // ---------------------------------------------------------------- energy

        /// <summary>
        /// Can the power source in the machine's battery slot supply `cost` energy right now?
        /// PowerHelper.CanDrawPowerSource is what the game's own machines use: it handles plain batteries,
        /// hypertech batteries and current converters (which supply on demand and hold no stored energy).
        /// </summary>
        public static bool CanAfford(GameItem battery, int cost)
            => battery != null && PowerHelper.CanDrawPowerSource(battery, cost);

        /// <summary>
        /// Draws the energy through PowerHelper.DrawPowerSource, the game's own path: it deducts from
        /// batteries, makes a current converter supply the amount, and refreshes the battery sprite.
        /// Call CanAfford first.
        /// </summary>
        public static bool TryPay(GameItem battery, int cost)
        {
            if (cost <= 0) return true;
            return battery != null && PowerHelper.DrawPowerSource(battery, cost);
        }

        // ---------------------------------------------------------------- deep clone

        /// <summary>
        /// The per-item fix-ups PlayerStore.DecodeSaveItem runs after SaveManager.DecodeNodes, in the same
        /// order (labels and targets verified against the IL). Without them a decoded machine, lock,
        /// water container, etc. would be missing state the game normally restores on load.
        /// </summary>
        private static readonly (string label, Action<GameItem> step)[] LoadSteps =
        {
            ("module bay upgrade", MachineHelper.LoadUpgrade),
            ("water container sprite", SpriteHelper.UpdateWaterContainerSprite),
            ("lock item", GeneralHelper.LoadLockItem),
            ("edible produce", PlantTraitList.LoadEdibleProduce),
            ("taste feature", PlantTraitList.LoadTasteFeature),
            ("non-owned tool tag", GeneralHelper.LoadNonOwnedToolTag),
            ("important story item tag", GeneralHelper.LoadImportantStoryItemTag),
            ("hazardous waste tag", GeneralHelper.LoadHazardousWasteTag),
            ("scav token tag", ScavHelper.LoadScavTokenTag),
            ("locked container", LockHelper.LoadLockedContainer),
            ("broken machine", MachineBrokenHelper.LoadBrokenMachine),
            ("machine load", MachineHelper.OnLoad),
            ("turbo boost eligible tag", MachineTurboBoosterAdv.LoadTurboBoostEligibleTag),
            ("current converter load", CurrentConverterHelper.OnLoad),
            ("onLoaded", i => { var cb = i.onLoaded; if (cb != null) cb(i); }),
        };

        /// <summary>
        /// Exact copy of an item and everything it contains, using the game's own save round trip:
        /// SaveManager.EncodeNodes walks the whole item graph, DecodeNodes rebuilds it from the item
        /// factories and re-attaches children into the matching inventory slots. Then, in the game's own
        /// load order: fresh ids, the load fix-ups, and finally the item features.
        /// (GameItem.CloneLinked is NOT usable: it is shallow and throws for items with a content window.)
        /// Returns null on failure. Never modifies the source.
        /// </summary>
        public static GameItem DeepClone(GameItem source)
        {
            var featureList = PlayerStore.Instance.savedItemFeatureList;
            int featureMark = featureList.Count;
            GameItem copy;
            try
            {
                // EncodeNode appends every item feature to PlayerStore.savedItemFeatureList (a real save resets
                // that list first); remember the length so we can undo it afterwards.
                List<SaveItemNode> nodes = SaveManager.EncodeNodes(source);
                if (nodes == null || nodes.Count == 0) return null;

                // DecodeNodes returns the first node it decodes, so the root (uuid 0) must be first.
                nodes = nodes.OrderBy(n => n.uuid).ToList();

                copy = SaveManager.DecodeNodes(nodes);
            }
            finally
            {
                if (featureList.Count > featureMark)
                    featureList.RemoveRange(featureMark, featureList.Count - featureMark);
            }
            if (copy == null) return null;

            // Must come before anything else touches the copy's tags.
            foreach (var item in AllItems(copy)) UnshareTags(item);

            var pairs = AssignFreshIds(source, copy);

            var all = new List<GameItem> { copy };
            all.AddRange(copy.FindAllChildItems());
            foreach (var item in all)
                foreach (var (label, step) in LoadSteps)
                    RunStep(item, label, step);

            AttachFeatures(pairs);
            return copy;
        }

        private static List<GameItem> AllItems(GameItem root)
        {
            var list = new List<GameItem> { root };
            list.AddRange(root.FindAllChildItems());
            return list;
        }

        /// <summary>
        /// TagSystem.Clone() only copies the dictionary, not the TagState objects in it, so after the save
        /// round trip the copy (state and modifiedState) still shares its TagStates with the original.
        /// Liquid amounts, charges, etc. live in those tags: emptying a copied jug emptied the original.
        /// Give the copy its own TagStates (TagState.Clone is a real copy).
        /// </summary>
        private static void UnshareTags(GameItem item)
        {
            item.state = CopyTags(item.state);
            item.modifiedState = CopyTags(item.modifiedState);
        }

        private static TagSystem CopyTags(TagSystem old)
        {
            if (old == null) return null;
            var t = new TagSystem();
            foreach (var kv in old.dict) t.dict[kv.Key] = kv.Value.Clone();
            return t;
        }

        private static void RunStep(GameItem item, string label, Action<GameItem> step)
        {
            try { step(item); }
            catch (Exception e)
            {
                // Developer-only log, not player-facing. Mirrors the game's own guarded load steps.
                UnityEngine.Debug.LogError("[ItemDuplicator] load step '" + label + "' failed for a copy: " + e);
            }
        }

        /// <summary>
        /// Decode keeps each item's uniqueId, so the copy would share ids (and feature links, hopper links,
        /// storage registrations...) with the original. Give every copied item that has an id a fresh one,
        /// and remember which source item it mirrors (matched by the shared old id) for the features.
        /// </summary>
        private static List<(GameItem copy, GameItem source)> AssignFreshIds(GameItem source, GameItem copy)
        {
            var sourceItems = new List<GameItem> { source };
            sourceItems.AddRange(source.FindAllChildItems());
            var copyItems = new List<GameItem> { copy };
            copyItems.AddRange(copy.FindAllChildItems());

            var sourceById = new Dictionary<int, GameItem>();
            foreach (var s in sourceItems)
                if (s.uniqueId != 0 && !sourceById.ContainsKey(s.uniqueId)) sourceById[s.uniqueId] = s;

            var pairs = new List<(GameItem, GameItem)>();
            foreach (var c in copyItems)
            {
                int oldId = c.uniqueId;
                if (oldId == 0 || !sourceById.TryGetValue(oldId, out var s)) continue;
                c.uniqueId = 0;
                c.GetUniqueID(); // lazily allocates a fresh id from PlayerStore, as for any new item
                pairs.Add((c, s));
            }
            return pairs;
        }

        /// <summary>
        /// Features live outside the item (PlayerStore.savedItemFeatureList, linked by parentItemUniqueId).
        /// PlayerStore.LoadGame does RemoveAllFeature() then adds the saved features directly (not through
        /// AddItemFeature, which runs activation side effects); do the same with clones of the source's.
        /// </summary>
        private static void AttachFeatures(List<(GameItem copy, GameItem source)> pairs)
        {
            foreach (var (c, s) in pairs)
            {
                c.RemoveAllFeature();
                foreach (var f in s.itemFeatures)
                {
                    var fc = CloneFeature(f);
                    fc.parentItemUniqueId = c.uniqueId;
                    c.itemFeatures.Add(fc);
                }
            }
        }

        /// <summary>
        /// Every instance field of ItemFeature (read from the game's IL). Copied by name through ModReflect,
        /// the sanctioned helper for reaching private members of the game's own types.
        /// </summary>
        private static readonly string[] FeatureMembers =
        {
            "featureType", "valueStage", "parentItemUniqueId", "identifier", "category",
            "publicDisplay", "actualDisplay", "removedByTool", "valueModifier", "initiallyShown",
            "isFeatureExposed", "isExposing", "isFeatureMatch", "isFeatureDiscovered",
            "fakeCondition", "realCondition", "useCondition", "usePreExposeValue",
            "preExposeValueModifier", "isExposable", "isPublicHidden", "customIntValue1", "isDisabled",
        };

        /// <summary>
        /// ItemFeature has no Clone(); copy its instance members by name with ModReflect (no capability needed).
        /// ItemCondition references are shared with the original (they are definitions, not per-item state).
        /// </summary>
        private static ItemFeature CloneFeature(ItemFeature f)
        {
            var c = new ItemFeature();
            foreach (var name in FeatureMembers)
                ModReflect.Set(c, name, ModReflect.Get(f, name));
            return c;
        }
    }
}
