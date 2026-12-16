using System;
using System.Collections.Generic;
using HarmonyLib;
using static SchlichtSoehne.Common;

namespace SchlichtSoehne
{
    /// <summary>
    /// Schlicht &amp; Söhne packages (owner, 2026-12-03): the vanilla Chem Finisher packs whatever dry substance its
    /// container holds into one of eight sizes, 1 ml to 2 l. Everything runs on vanilla systems:
    ///   - One ChemFinisherRecipe per size in ChemFinisherRecipe.chemFinisherRecipes (the picker lists it by itself). The
    ///     finisher's own check (ChemFinisherRecipe.CanOutput) asks only for the volume and a dry container, never for
    ///     an ingredient, so every recipe takes any substance; its impurity is added as for every product.
    ///   - A chemical product like the vanilla pills and dusts (ChemicalHelper.InitChemItem soluble + blendable,
    ///     ChemicalProductHelper): dissolves on a liquid container, goes through the Blender.
    ///   - Main ingredient = the largest part of its content. After every grading (GradePatch) it becomes the product's
    ///     active ingredient, so the vanilla purity grade measures that ingredient's share, and the name follows it.
    ///   - Value by the vanilla product (owner): a Chem Finisher recipe of another product with the same active
    ///     ingredient (vanilla first, then other mods', e.g. Food Cubes' blocks) gives the value per ml (its base value /
    ///     its volume); the package also takes over that product's item types and contraband level, so a buyer or a
    ///     police check sees it like the product. No such product: the packaging's own small value, a material.
    /// Names, value and types are not saved by the game; item.onLoaded sets them again from the saved content, as the
    /// vanilla fish do (AquacultureHelper.UpdateNameAndSprite).
    /// </summary>
    internal static class Packages
    {
        internal sealed class Size
        {
            public string Id, Key, Audio;
            public int Ml;
            public long Packaging;                           // value of the empty container
            public int VolumeUl => Ml * 1000;
        }

        /// <summary>Sizes, smallest first. Ids and sprite names are the same; the shape comes from the sprite.</summary>
        public static readonly Size[] Sizes =
        {
            new Size { Id = "schlichtAmpoule",   Key = "packAmpoule",   Ml = 1,    Packaging = 1,  Audio = "glassVial" },
            new Size { Id = "schlichtVial",      Key = "packVial",      Ml = 10,   Packaging = 2,  Audio = "glassVial" },
            new Size { Id = "schlichtSampleJar", Key = "packSampleJar", Ml = 50,   Packaging = 3,  Audio = "plasticContainer" },
            new Size { Id = "schlichtFlatTin",   Key = "packFlatTin",   Ml = 100,  Packaging = 4,  Audio = "tinyMetal" },
            new Size { Id = "schlichtJar",       Key = "packJar",       Ml = 250,  Packaging = 6,  Audio = "plasticContainer" },
            new Size { Id = "schlichtTin",       Key = "packTin",       Ml = 500,  Packaging = 8,  Audio = "can" },
            new Size { Id = "schlichtLargeTin",  Key = "packLargeTin",  Ml = 1000, Packaging = 12, Audio = "can" },
            new Size { Id = "schlichtSack",      Key = "packSack",      Ml = 2000, Packaging = 16, Audio = "softPlastic" },
        };

        private static Size SizeOf(GameItem item)
        {
            if (item?.identifier == null) return null;
            foreach (var s in Sizes) if (s.Id == item.identifier) return s;
            return null;
        }

        public static bool Is(GameItem item) => SizeOf(item) != null;

        private static string SizeText(Size s) => s.Ml >= 1000 ? L("packSizeL", s.Ml / 1000) : L("packSizeMl", s.Ml);

        public static void Register(ModItemDirectory dir)
        {
            foreach (var s in Sizes)
            {
                var size = s;
                dir.Add(size.Id, () => Create(size));
            }
        }

        /// <summary>The item factory: an empty package (no content yet). The Chem Finisher fills it and grades it.</summary>
        private static GameItem Create(Size size)
        {
            var item = ItemDirectory.CreateEmptyItem(size.Id).SetSpriteAndShapeFromMod(SchlichtMod.ModId, size.Id);
            Track(item);
            switch (size.Audio)
            {
                case "glassVial": AudioHelper.InitGlassVial(item); break;
                case "plasticContainer": AudioHelper.InitPlasticContainer(item); break;
                case "tinyMetal": AudioHelper.InitTinyMetal(item); break;
                case "can": AudioHelper.InitAluminumCan(item); break;
                default: AudioHelper.InitSoftPlasticItem(item); break;
            }
            ChemicalHelper.InitChemItem(item, true, true);                     // soluble and blendable, like vanilla pills
            ChemicalProductHelper.InitChemicalProduct(item, "mineral");        // placeholder until it holds something
            // The label in the colour of the contents (owner, 2026-12-03), the way vanilla bottles show their liquid: an
            // overlay in light greys ({id}Label.png), tinted with the mix colour (WaterHelper.GetLiquidContainerColor).
            // Only the containers with a label have one; empty packages keep the plain cream label.
            item.getItemSpriteModifierForItemFunc = LabelOverlay;
            item.onLoaded += Refresh;
            Refresh(item);
            return item;
        }

        private static List<ItemSpriteModifier> LabelOverlay(GameItem item)
        {
            try
            {
                var sprites = SpriteComposer.ModSprites;
                if (sprites == null || MainIngredient(item) == null) return null;
                var color = MetaHelper.HexToColor(WaterHelper.GetLiquidContainerColor(item));
                // Dark mixes (brightness under 0.25, vanilla's "dark" threshold in Liquid.GetColorBase) would turn the
                // label black: they use the stronger-shaded {id}LabelDark and are lifted to a readable brightness,
                // keeping their hue and saturation.
                UnityEngine.Color.RGBToHSV(color, out float h, out float sat, out float v);
                string key = item.identifier + "Label";
                if (v < DarkThreshold)
                {
                    color = UnityEngine.Color.HSVToRGB(h, sat, DarkLift);
                    if (sprites.ContainsKey(key + "Dark")) key += "Dark";
                }
                if (!sprites.TryGetValue(key, out var label)) return null;
                return new List<ItemSpriteModifier> { new ItemSpriteModifier(label, UnityEngine.Vector2.zero, 0, false, 0, false, color) };
            }
            catch (Exception) { return null; }
        }

        private const float DarkThreshold = 0.25f, DarkLift = 0.4f;

        /// <summary>The largest part of the content (liquid id), or null for an empty package.</summary>
        public static string MainIngredient(GameItem item)
        {
            string best = null;
            int most = 0;
            foreach (var liquid in Liquid.Liquids)
            {
                int ul = item.GetTagReadonly(liquid.currentPart).GetInt();
                if (ul > most) { most = ul; best = liquid.identifier; }
            }
            return best;
        }

        /// <summary>Name, value, item types and contraband from the content. Safe to call any time.</summary>
        public static void Refresh(GameItem item)
        {
            var size = SizeOf(item);
            if (size == null) return;
            try
            {
                string main = MainIngredient(item);
                RefreshTexts(item);

                var reference = main == null ? null : Reference(main);
                long value = size.Packaging;
                if (reference != null)
                    value += (long)Math.Round(reference.ValuePerUl * ChemicalHelper.GetTotalVolume(item), MidpointRounding.AwayFromZero);
                item.unitValue = Math.Max(1, value);

                // Types: the reference product's, or a plain material. Earlier ones (content changed) are dropped first.
                foreach (var t in new List<string>(item.itemTypes ?? new List<string>())) item.RemoveGameItemType(t);
                if (reference != null) foreach (var t in reference.Types) item.SetGameItemType(t);
                else item.SetGameItemType("MATERIAL");
                // Kuon's medicines: an uncertified label and at least its uncertified contraband level (MedicineCrafting).
                int uncertified = reference == null ? -1 : MedicineCrafting.Level(main);
                int contraband = Math.Max(reference?.Contraband ?? 0, uncertified);
                if (contraband > 0) ContrabandHelper.InitContrabandItem(item, contraband);
                else if (item.IsTag("CONTRABAND_ITEM_TAG")) ContrabandHelper.RemoveContrabandStatus(item);
                MedicineCrafting.Apply(item, uncertified >= 0);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] package refresh failed: " + e.Message); }
        }

        /// <summary>Name, description and flavour in the current language. Cheap; called on every refresh, after the game
        /// has finished loading and before each tooltip.</summary>
        public static void RefreshTexts(GameItem item)
        {
            var size = SizeOf(item);
            if (size == null) return;
            string main = MainIngredient(item);
            string container = L(size.Key);
            item.name = main == null ? L("packEmptyName", container, SizeText(size))
                                     : L("packName", IngredientName(main), container, SizeText(size));
            item.shortDescription = L("packDesc");
            item.flavorText = L(size.Key + "Flavor");
        }

        /// <summary>The ingredient's name in the current language: the game's own text (Mechanic table, liquid_{id}), read
        /// now rather than Liquid.displayName, which the game localizes once at start-up. Liquids without such a text
        /// (other mods') keep their displayName.</summary>
        private static string IngredientName(string liquidId)
        {
            try
            {
                string text = LocHelper.GetLocalizedMechanic("liquid_" + liquidId);
                if (!string.IsNullOrEmpty(text) && !LocHelper.TryParseMissingTranslation(text, out _, out _)
                    && text != "liquid_" + liquidId)
                    return text;
            }
            catch (Exception) { }
            var liquid = Liquid.GetLiquidFromId(liquidId);
            return string.IsNullOrEmpty(liquid?.displayName) ? liquidId : liquid.displayName;
        }

        // ---------------------------------------------------------------- texts after loading
        //
        // On the first load after starting the game, items are rebuilt (factory, onLoaded) while the selected language is
        // still loading, so texts came out in the system language (owner, 2026-12-03: German names on first load). The
        // texts are therefore set again once the game has loaded, and before every tooltip.

        private static readonly List<WeakReference<GameItem>> live = new List<WeakReference<GameItem>>();

        private static void Track(GameItem item)
        {
            if (live.Count > 256) live.RemoveAll(w => !w.TryGetTarget(out _));
            live.Add(new WeakReference<GameItem>(item));
        }

        public static void RefreshAllTexts()
        {
            live.RemoveAll(w => !w.TryGetTarget(out _));
            foreach (var w in live)
                if (w.TryGetTarget(out var item))
                    try { RefreshTexts(item); } catch (Exception) { }
        }

        /// <summary>Value, types and labels of every live package again (a setting changed).</summary>
        public static void RefreshAll()
        {
            live.RemoveAll(w => !w.TryGetTarget(out _));
            foreach (var w in live)
                if (w.TryGetTarget(out var item)) Refresh(item);
        }

        public static void OnTooltip(RichTextBuilder builder, GameItem item)
        {
            if (Is(item)) try { EnsureReferences(); RefreshTexts(item); } catch (Exception) { }
        }

        /// <summary>Once the game has loaded (every mod's recipes are in): the reference table, then the texts.</summary>
        public static void OnLoadedLate()
        {
            try { EnsureReferences(); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not build the package references: " + e.Message); }
            RefreshAllTexts();
        }

        // ---------------------------------------------------------------- reference product (value and types)

        internal sealed class Ref
        {
            public double ValuePerUl;
            public List<string> Types = new List<string>();
            public int Contraband;
        }

        private static readonly Dictionary<string, Ref> refs = new Dictionary<string, Ref>();
        private static int refsBuiltFor = -1;                                 // recipe count the cache was built for
        private static bool buildingRefs;

        /// <summary>The first other Chem Finisher product with this active ingredient (vanilla recipes come first in
        /// the list). Only reads the table EnsureReferences built: Refresh runs inside the GradeProduct postfix, and
        /// creating an item there (DirectoryMaster.Item, which other mods patch to grade the new item: Kuon's medicine
        /// crafting) made recursion guards report GradeProduct -> Item -> GradeProduct as a possible loop.</summary>
        private static Ref Reference(string ingredient)
            => refs.TryGetValue(ingredient, out var cached) ? cached : SupplyReagent(ingredient);

        /// <summary>
        /// Builds the reference table when it is missing or other mods added or removed recipes since: every other
        /// product is read once from a throwaway instance, then every live package gets its value and types again.
        /// Called after loading, for a new game, before a package's tooltip and wherever packages are made or looked up
        /// outside a grading; never from Refresh or the GradeProduct postfix (see Reference).
        /// </summary>
        public static void EnsureReferences()
        {
            var list = ChemFinisherRecipe.chemFinisherRecipes;
            if (list == null || buildingRefs || refsBuiltFor == list.Count) return;
            buildingRefs = true;
            try
            {
                refs.Clear();
                // Our tablet recipes (Tablets) only when no other product has the ingredient, so mineral packages keep
                // the price of another mod's product (Food Cubes' mineral block) where there is one.
                var candidates = list.FindAll(r => r != null && !Tablets.IsTabletRecipe(r.identifier));
                candidates.AddRange(list.FindAll(r => r != null && Tablets.IsTabletRecipe(r.identifier)));
                foreach (var recipe in candidates)
                {
                    string ingredient = recipe.activeIngredientId;
                    if (string.IsNullOrEmpty(ingredient) || recipe.requiredVolume <= 0 || refs.ContainsKey(ingredient)) continue;
                    if (IsOurRecipe(recipe.identifier)) continue;
                    GameItem probe = null;
                    try
                    {
                        probe = DirectoryMaster.Item(recipe.identifier, false);
                        if (probe == null || probe.unitValue <= 0) continue;
                        var found = new Ref { ValuePerUl = (double)probe.unitValue / recipe.requiredVolume };
                        if (probe.itemTypes != null)
                            foreach (var t in probe.itemTypes) if (t != "CONTRABAND") found.Types.Add(t);
                        if (probe.IsTag("CONTRABAND_ITEM_TAG"))
                            found.Contraband = Math.Max(1, probe.GetTagReadonly("CONTRABAND_LEVEL").GetInt());
                        refs[ingredient] = found;
                    }
                    catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not read '" + recipe.identifier + "': " + e.Message); }
                    finally { try { probe?.Destroy(); } catch (Exception) { } }
                }
                refsBuiltFor = list.Count;
            }
            finally { buildingRefs = false; }
            RefreshAll();
        }

        /// <summary>Public view of the reference: value per µl, item types, contraband level (null: none).</summary>
        internal static Ref ReferenceOf(string ingredient)
        {
            if (ingredient == null) return null;
            EnsureReferences();
            return Reference(ingredient);
        }

        /// <summary>
        /// The reagents of the vanilla chemical supplies (MaterialDirectory: Common Chemical Supplies, value 50, unpack
        /// into 2 x 175 ml alcohol, 150 ml lipobond agent, 250 ml acid, 250 ml base = 1 l; Restricted Chemical Supplies,
        /// value 100, contraband 2, into 2 x 250 ml fanta precursor (methylol and stabilizing agent) and 250 ml reducing
        /// agent = 750 ml). No Chem Finisher product has them as active ingredient, so a package of one is priced, typed
        /// and classed like its supply crate per ml (owner, 2026-12-04). The crate's price is for chemicals as pure as its
        /// bottles (2 to 8 % impurity, PreBuildChemHelper.SetImpurity: Pharma Grade), so the price per ml is divided by
        /// Pharma Grade's +85 %: a Pharma Grade package then holds as much value per ml as the crate.
        /// </summary>
        private const double PharmaFactor = 1.85;
        internal static readonly string[] CommonReagents = { "acid", "base", "lipobond_agent" };
        internal static readonly string[] RestrictedReagents = { "methylol", "stabilizing_agent", "reducing_agent" };

        private static Ref SupplyReagent(string ingredient)
        {
            bool common = Array.IndexOf(CommonReagents, ingredient) >= 0;
            if (!common && Array.IndexOf(RestrictedReagents, ingredient) < 0) return null;
            var r = new Ref { ValuePerUl = (common ? 50.0 / 1000000 : 100.0 / 750000) / PharmaFactor, Contraband = common ? 0 : 2 };
            r.Types.Add("CHEMICAL_SUPPLIES");
            return r;
        }

        private static bool IsOurRecipe(string id)
        {
            foreach (var s in Sizes) if (s.Id == id) return true;
            return false;
        }

        /// <summary>After every grading (the Chem Finisher grades each product it presses; DissolveInto and the Blender
        /// leave packages alone): make the main ingredient the active one, grade again by it, then name and value.</summary>
        [HarmonyPatch(typeof(ChemicalProductHelper), nameof(ChemicalProductHelper.GradeProduct))]
        internal static class GradePatch
        {
            private static void Postfix(GameItem item)
            {
                if (!Is(item)) return;
                try
                {
                    string main = MainIngredient(item);
                    if (main != null && item.GetTagReadonly("ACTIVATE_INGREDIENT_TAG").GetString() != main)
                    {
                        item.ModifyTag("ACTIVATE_INGREDIENT_TAG", t => t.Enable().SetString(main));
                        ChemicalProductHelper.GradeProduct(item);              // runs this postfix again, now settled
                        return;
                    }
                    if (main != null && MixPartner.TryGetValue(main, out string partner)) GradeAsOne(item, main, partner);
                    Refresh(item);
                    if (item is GameItemElement element) element.HandleInnateModSprite();   // label colour, as for bottles
                }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] package grading failed: " + e.Message); }
            }
        }

        /// <summary>
        /// Substances that only come together (owner, 2026-12-04): the vanilla Fanta Precursor is methylol and
        /// stabilizing agent half and half (PreBuildChemHelper.CreateFantaPrecusorBottle). A package of it is graded by
        /// both together, as one ingredient, instead of by the main one's half share (which made it Cut Product).
        /// </summary>
        internal static readonly Dictionary<string, string> MixPartner = new Dictionary<string, string>
        {
            ["methylol"] = "stabilizing_agent",
            ["stabilizing_agent"] = "methylol",
        };

        /// <summary>The vanilla grading (ChemicalProductHelper.GradeProduct: purity tag and grade by the same
        /// thresholds), with the share of main and partner together.</summary>
        private static void GradeAsOne(GameItem item, string main, string partner)
        {
            int total = ChemicalHelper.GetTotalVolume(item);
            int part = item.GetTagReadonly(Liquid.GetCurrentPartFromId(partner)).GetInt();
            if (total <= 0 || part <= 0) return;
            double ratio = 100.0 * (item.GetTagReadonly(Liquid.GetCurrentPartFromId(main)).GetInt() + (long)part) / total;
            item.ModifyTag("CHEMICAL_PRODUCT_PURITY_TAG", t => t.Enable().SetDouble(ratio));
            ChemicalProductHelper.SetPurityFeature(item,
                ratio >= 99.0 ? ItemConditionList.CreateLabPure() :
                ratio >= 90.0 ? ItemConditionList.CreatePharmaGrade() :
                ratio >= 80.0 ? ItemConditionList.CreateNearPharma() :
                ratio >= 60.0 ? ItemConditionList.CreateStreetStandard() :
                ratio >= 45.0 ? ItemConditionList.CreateCutProduct() :
                ratio >= 30.0 ? ItemConditionList.CreateJunkGrade() : ItemConditionList.CreateStarchGrade());
        }

        // ---------------------------------------------------------------- Chem Finisher recipes

        private static readonly List<ChemFinisherRecipe> added = new List<ChemFinisherRecipe>();

        /// <summary>Adds the eight recipes (once; display names refreshed each time). Called from game-load hooks:
        /// GetLocalized is not safe in OnEnable.</summary>
        public static void AddRecipes()
        {
            try
            {
                var list = ChemFinisherRecipe.chemFinisherRecipes;
                if (list == null) return;
                foreach (var s in Sizes)
                {
                    string id = s.Id;
                    var recipe = list.Find(r => r != null && r.identifier == id);
                    if (recipe == null)
                    {
                        recipe = new ChemFinisherRecipe
                        {
                            identifier = id,
                            requiredVolume = s.VolumeUl,
                            isRequireDry = true,                               // like every vanilla recipe (owner: dry only)
                            activeIngredientId = "",                           // any: the main ingredient decides
                                                                               // ("" rather than null for other mods' lookups)
                        };
                        list.Add(recipe);
                        added.Add(recipe);
                    }
                    recipe.displayName = L("packRecipe", L(s.Key), SizeText(s));
                }
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[SchlichtSoehne] could not add the Chem Finisher recipes: " + e.Message); }
        }

        public static void RemoveRecipes()
        {
            try { foreach (var r in added) ChemFinisherRecipe.chemFinisherRecipes?.Remove(r); }
            catch (Exception) { }
            added.Clear();
        }

        // ---------------------------------------------------------------- dev menu

        /// <summary>A package of the given size filled with `parts` (liquid id -> share in percent), graded.</summary>
        public static GameItem Spawn(Size size, params (string id, int percent)[] parts)
        {
            var ul = new Dictionary<string, int>();
            foreach (var (id, percent) in parts) ul[id] = (int)((long)size.VolumeUl * percent / 100);
            return SpawnUl(size, ul);
        }

        /// <summary>A package of the given size filled with `parts` (liquid id -> µl), graded.</summary>
        public static GameItem SpawnUl(Size size, Dictionary<string, int> parts)
        {
            EnsureReferences();
            var item = DirectoryMaster.Item(size.Id, true);                    // owned, like a pressed one
            ChemicalHelper.RemoveAllLiquid(item);
            foreach (var kv in parts)
                if (kv.Value > 0) ChemicalHelper.SetChemContentUL(item, kv.Key, kv.Value);
            ChemicalProductHelper.GradeProduct(item);
            return item;
        }
    }
}
