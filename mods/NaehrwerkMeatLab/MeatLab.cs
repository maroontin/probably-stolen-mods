using System;
using System.Collections.Generic;
using static NaehrwerkMeatLab.Common;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// Nährwerk AG Meat Culture Lab (owner, 2026-11-28). Built like the vanilla Hydroponic System (MachineHydroponic):
    /// power | modules | feed tank | sample input | output | note, modules through MachineHelper.SetupModuleBay with
    /// the hydroponic's ratios, status and progress in the machine's tooltip and on the sample (like the growing seed).
    /// Sprite: the wide Aquaculture System recoloured (art/make_art.py, culture_lab), 4x3 cells; the picture follows
    /// the state (empty tank / plain broth / broth with meat chunks while growing).
    ///
    /// Growth runs once per night (onCycleEndSlotItemFunc, called from PlayerStore.EndNight for owned items):
    ///   - CURRENT_PROCESSING_SPEED_TAG kcal of meat per night (base KcalPerNight; Performance modules raise it);
    ///   - feed: a fixed draw from the feed tank, of which only plant matter, water and minerals in the recipe's
    ///     ratio are used, the rest poured back (see PlanFeed); Quality modules save feed;
    ///   - power: the machine's drawn power once per night of growth (setting; Efficiency modules lower it);
    ///   - with too little feed the night's growth shrinks in proportion; no power, no growth;
    ///   - progress is counted in kcal, so swapping the sample only changes the target;
    ///   - the night's growth covers as many pieces as it can; finished pieces go to the output; if it is full the
    ///     piece waits and the rest of the night's feed stays in the tank.
    /// Input: culture disk (size, wears per piece) or raw meat sample (2-3 pieces, then spent). With a disk the
    /// culture modules pick the product; a meat sample always grows cultured flesh (owner, 2026-11-28 14:58). The
    /// meat recycler module also feeds meat slurry from the tank 1:1 into the meat (PlanFeed).
    /// Panel order is the save order: not released yet, so it may still change until the first release.
    /// </summary>
    internal static class MeatLab
    {
        public const string ItemId = "naehrwerkMeatLab";
        public const string KitId = "naehrwerkMeatLabKit";              // the lab as sold: tank and note inside (stock)
        public const long Price = 1800;
        public const int KcalPerNight = 400;
        public const int DefaultEnergyPerNight = 50;
        private const int ModuleRatio = 2;                                   // "0.5 Ratio", as on the hydroponic
        private const string ModuleBayShape = "10000010001000001110000010001000001";   // the hydroponic's bay, 7 wide

        // Progress and state live in the vanilla progress-machine tags (MachineProgressHelper), so the game draws
        // "Working" + progress bar + (kcal/target) itself and AdvancedUI files it under Progress (owner, 2026-12-01:
        // use the vanilla systems). Current = kcal grown towards the next piece, target = the piece's kcal.
        private const string ProgressTag = "MACHINE_PROGRESS_CURRENT_TAG";
        private const string TargetTag = "MACHINE_PROGRESS_TARGET_TAG";
        private const string StateTag = "MACHINE_STATE_TAG";
        private const string LegacyProgressTag = "naehrwerkLabKcal";  // progress up to 1.0.1; moved on first read
        private const string StatusTag = "naehrwerkLabStatus";      // last night's result (Status)
        private const string GrownTag = "naehrwerkLabGrown";        // kcal grown last night
        private const string PiecesTag = "naehrwerkLabPieces";      // pieces finished last night
        private const string LookTag = "naehrwerkLabLook";          // which picture (Look)

        private enum Status { None = 0, Grew = 1, Harvested = 2, NoSample = 3, NoFeed = 4, NoEnergy = 5, Full = 6, Conflict = 7, SampleSpent = 8, DiskWorn = 9 }
        private enum Look { Empty = 0, Broth = 1, Growing = 2 }
        private static readonly string[] LookNames = { "Empty", "Broth", "Growing" };

        private const RenderHandler.ColorPalette BarColor = (RenderHandler.ColorPalette)8035658;   // the hydroponic's
        private const RenderHandler.ColorPalette BarBack = (RenderHandler.ColorPalette)4212545;

        // ---------------------------------------------------------------- what grows
        // The input sets the size (culture disk 1x1 / 1x2 / 2x2 / 2x3; a meat sample grows its own size: small morsel
        // 1x1, morsel 1x2, small raw meat 2x2, raw meat 2x3); a culture module sets the product. Without one: Nährwerk's generic cultured flesh.
        private static readonly string[] Mystery = { "small_morsel", "morsel", "small_raw_meat", "raw_meat" };
        private static readonly string[] Fish = { "tiny_fish_fillet", "small_fish_fillet", "fish_fillet", "large_fish_fillet" };
        private static readonly int[] FishKcal = { 100, 200, 400, 900 };                // AquacultureItems
        private const string FatId = "fat_meat";                                       // only one size: 2x2, 1250 kcal
        private const int FatKcal = 1250;

        private struct Product { public string Id; public int Kcal; public bool Rat; public string Kind; }

        /// <summary>Size index the input asks for, or -1.</summary>
        private static int SizeOf(GameItem input)
        {
            if (input == null) return -1;
            int meat = Array.IndexOf(Mystery, input.identifier);              // small morsel, morsel, small raw, raw
            if (meat >= 0) return meat;
            return CultureItems.DiskSize(input);
        }

        // A raw meat sample is a living culture only for a while (owner, 2026-11-28 13:34): it yields 2 or 3 pieces
        // (rolled when first used), then it is spent and gone. Culture disks never run out.
        private const string SampleUsedTag = "naehrwerkSampleUsed";
        private const string SampleMaxTag = "naehrwerkSampleMax";

        private static bool IsMeatSample(GameItem input) => input != null && CultureItems.DiskSize(input) < 0 && SizeOf(input) >= 0;

        private static int SampleMax(GameItem sample)
        {
            int max = ReadInt(sample, SampleMaxTag);
            if (max <= 0) { max = RNG.Roll(50) ? 3 : 2; WriteInt(sample, SampleMaxTag, max); }
            return max;
        }

        /// <summary>Counts one finished piece against the input: a meat sample's 2-3 pieces, a disk's durability
        /// (CultureItems.WearDisk). True when the input is now gone (spent sample or used-up basic disk).</summary>
        private static bool UseInput(GameItem input)
        {
            if (CultureItems.DiskSize(input) >= 0) return CultureItems.WearDisk(input);
            if (!IsMeatSample(input)) return false;
            int used = ReadInt(input, SampleUsedTag) + 1;
            if (used < SampleMax(input)) { WriteInt(input, SampleUsedTag, used); return false; }
            input.Destroy();
            return true;
        }

        /// <summary>Whether the input can grow one more piece now (a worn renewing disk waits to regenerate).</summary>
        private static bool InputReady(GameItem input) => CultureItems.DiskSize(input) < 0 || CultureItems.DiskPiecesLeft(input) > 0;

        /// <summary>The culture module in the bay: its kind, null for none, "" when two different ones conflict.</summary>
        private static string ModuleKind(GameGridInventory modules)
        {
            string found = null;
            if (modules == null) return null;
            foreach (var m in modules.childItems)
            {
                string k = CultureItems.ModuleKind(m);
                if (k == null) continue;
                if (found != null && found != k) return "";
                found = k;
            }
            return found;
        }

        /// <summary>What the lab grows from this input with these modules; Id null when nothing (no input, conflict).
        /// A meat sample and the recycler always give cultured flesh; product modules work only with a disk.</summary>
        private static Product What(GameItem input, GameGridInventory modules)
        {
            int size = SizeOf(input);
            string kind = ModuleKind(modules);
            if (size < 0 || kind == "") return new Product { Kind = kind };
            switch (IsMeatSample(input) ? null : kind)
            {
                case "fish": return new Product { Id = Fish[size], Kcal = FishKcal[size], Kind = kind };
                case "rat": return new Product { Id = Mystery[size], Kcal = CultureItems.FleshKcal[size], Rat = true, Kind = kind };
                case "mystery": return new Product { Id = Mystery[size], Kcal = CultureItems.FleshKcal[size], Kind = kind };
                case "fat": return new Product { Id = FatId, Kcal = FatKcal, Kind = kind };
                default: return new Product { Id = CultureItems.FleshId(size), Kcal = CultureItems.FleshKcal[size], Kind = kind };
            }
        }

        private static readonly Dictionary<string, string> NameCache = new Dictionary<string, string>();
        private static string ProductName(Product p)
        {
            if (p.Id == null) return "";
            string key = p.Id + (p.Rat ? "#rat" : "");
            if (!NameCache.TryGetValue(key, out var n))
            {
                var item = DirectoryMaster.Item(p.Id, true);
                n = item != null ? item.name : p.Id;
                item?.Destroy();
                if (p.Rat) n = L("labRatPrefix", n);
                NameCache[key] = n;
            }
            return n;
        }

        // ---------------------------------------------------------------- feed
        // Each night the lab draws a fixed volume of solution from the feed tank (DrawUlPerKcal per kcal of its
        // nightly speed: 1 l at 400 kcal), every liquid in its share. From that draw it uses plant matter, water and
        // minerals in the recipe's ratio and pours the rest back (owner, 2026-11-28 06:08): nothing but the recipe
        // reaches the meat, but a dirty or watery tank means less usable feed per draw, so slower growth (caffeine
        // and narcotics are no different from any other contaminant). Recipe per kcal of meat: 4/3 ml plant matter, 2/3 ml water, 1/12 ml minerals
        // (~25 % efficiency: plant matter has 3 kcal per ml); Quality modules divide it.
        private const double DrawUlPerKcal = 2500;
        private const double PlantKcalPerMl = 3;                       // plant matter, as the dispenser counts it
        private static readonly string[] RecipeIds = { "plant_matter", "water", "mineral" };
        private static readonly double[] RecipeUlPerKcal = { 4000.0 / 3.0, 2000.0 / 3.0, 1000.0 / 12.0 };

        private static double FeedFactor(GameItem machine) => 1.0 + Math.Max(0, ModuleHelper.GetAjustedQuality(machine)) / 100.0;
        private static long RecipeUl(int i, int kcal, GameItem machine) => (long)Math.Ceiling(kcal * RecipeUlPerKcal[i] / FeedFactor(machine));
        private static long DrawUl(GameItem machine) => (long)Math.Round(Speed(machine) * DrawUlPerKcal);

        // Meat recycler (owner, 2026-11-28 14:58): the Nutrient Bar Dispenser's meat slurries in the draw (meat, rat
        // meat, fish meat; 4 kcal per ml) stand in for plant matter and are used first, each kcal one kcal of meat;
        // water and minerals are still needed for every kcal (owner, 15:06). Quality modules do not change the 1:1.
        private static readonly string[] MeatLiquids = { "nb_meat", "nb_rat_meat", "nb_fish_meat" };
        private const int MeatKcalPerMl = 4;                                  // the dispenser's BarMath for its meats

        private static bool Recycles(GameItem machine)
            => ModuleKind(MachineHelper.GetBodyStorage(machine, PanelModules) as GameGridInventory) == CultureItems.Recycler;

        /// <summary>One night's feed: kcal it can grow (at most want, of it MeatKcal from slurry) and what leaves the tank.</summary>
        private sealed class FeedPlan
        {
            public int Kcal, MeatKcal;
            public long Drawn;
            public readonly Dictionary<string, long> Take = new Dictionary<string, long>();
        }

        private static FeedPlan PlanFeed(GameItem machine, GameItem feed, int want)
        {
            var plan = new FeedPlan();
            var tank = GameBridge.Parts(feed);
            long total = GameBridge.Volume(tank);
            if (total <= 0 || want <= 0) return plan;
            long draw = Math.Min(total, DrawUl(machine));
            plan.Drawn = draw;
            double share = draw / (double)total;
            double InDraw(string id) => tank.TryGetValue(id, out long have) ? have * share : 0;
            double PerKcal(int i) => RecipeUlPerKcal[i] / FeedFactor(machine);

            // Calories: liquid meat 1:1 (recycler only) plus plant matter by the recipe.
            double meat = 0;
            if (Recycles(machine))
                foreach (var id in MeatLiquids) meat += InDraw(id) * MeatKcalPerMl / 1000.0;
            double kcal = Math.Min(want, meat + InDraw(RecipeIds[0]) / PerKcal(0));
            // Water and minerals: needed for every kcal, from meat or plant matter alike.
            for (int i = 1; i < RecipeIds.Length; i++) kcal = Math.Min(kcal, InDraw(RecipeIds[i]) / PerKcal(i));
            plan.Kcal = (int)Math.Floor(Math.Max(0, kcal));
            if (plan.Kcal <= 0) return plan;

            plan.MeatKcal = (int)Math.Min(plan.Kcal, Math.Floor(meat));          // liquid meat is used first
            int plant = plan.Kcal - plan.MeatKcal;
            if (plan.MeatKcal > 0)
                foreach (var id in MeatLiquids)
                    if (tank.TryGetValue(id, out long have) && have > 0)
                        plan.Take[id] = Math.Min(have, (long)Math.Ceiling(have * share * plan.MeatKcal / meat));
            tank.TryGetValue(RecipeIds[0], out long plantHave);
            if (plant > 0) plan.Take[RecipeIds[0]] = Math.Min(plantHave, RecipeUl(0, plant, machine));
            for (int i = 1; i < RecipeIds.Length; i++)
            {
                tank.TryGetValue(RecipeIds[i], out long have);
                plan.Take[RecipeIds[i]] = Math.Min(have, RecipeUl(i, plan.Kcal, machine));
            }
            return plan;
        }

        public static int EnergyPerNight => Math.Max(0, LabMod.EnergyPerNight?.Value ?? DefaultEnergyPerNight);

        /// <summary>kcal of meat per night: the progress machine's current speed (modules applied).</summary>
        private static int Speed(GameItem machine)
        {
            int v = ReadInt(machine, "CURRENT_PROCESSING_SPEED_TAG");
            return v > 0 ? v : KcalPerNight;
        }

        // Slots, found from the window by panel index like the hydroponic's GetWaterSlot; works for loaded and
        // cloned labs too. Panel order (= save order): power, modules, feed, input, output, note.
        private const int PanelPower = 0, PanelModules = 1, PanelFeed = 2, PanelInput = 3;
        private sealed class Parts { public GameSlotInventory Battery, Feed, Sample; public GameGridInventory Modules; }
        private static Parts Get(GameItem machine)
        {
            var p = new Parts
            {
                Battery = MachineHelper.GetBodyStorage(machine, PanelPower) as GameSlotInventory,
                Modules = MachineHelper.GetBodyStorage(machine, PanelModules) as GameGridInventory,
                Feed = MachineHelper.GetBodyStorage(machine, PanelFeed) as GameSlotInventory,
                Sample = MachineHelper.GetBodyStorage(machine, PanelInput) as GameSlotInventory,
            };
            return p.Battery != null && p.Feed != null && p.Sample != null ? p : null;
        }

        public static GameItem Create()
        {
            var battery = new GameSlotInventory();
            var modules = new GameGridInventory(ModuleBayShape, 7);
            // Built-in feed tank like the Aquaculture System's water tank: only our tank fits, and it stays in.
            var feed = new GameSlotInventory();
            feed.mayInventoryRemoveItemFunc = (item, inv) => item == null || item.identifier != TankId;
            var sample = new GameSlotInventory();
            sample.SetBackgroundFadeSprite("Items/items_food", "raw_meat", 0.5f, 0.5f);
            var output = new GameGridInventory(9, 6);
            output.mayInventoryAddItemFunc = (item, inv) => false;                    // output only
            var note = new GameSlotInventory();
            MachineHelper.SetupManualSlot(note);

            var window = MachineHelper.CreateMachineryWindow(true, new[]
            {
                MachineHelper.PowerPanel(battery),
                MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_hydroponic_label_module"), modules, "module", true),
                MachineHelper.Panel(L("labelFeed"), feed, "water", true),
                MachineHelper.Panel(L("labelSample"), sample, "seed", true),
                MachineHelper.Panel(L("labelOutput"), output, "output", true),
                MachineHelper.NotePanel(note),
            });

            var machine = NewItem(ItemId).SetContentWindow(window);
            machine.name = L("labName");
            machine.shortDescription = L("labDesc");
            machine.flavorText = L("labFlavor");
            machine.unitValue = Price;
            machine.EnableTag("CONTAINER_TAG", false);
            machine.EnableTag("STANDARD_MACHINE_TAG", false);
            MachineHelper.SetupBatterySlot(battery, machine);
            feed.mayInventoryAddItemFunc = (item, inv) => item.identifier == TankId && GeneralHelper.IsItemOwned(machine, item);
            sample.mayInventoryAddItemFunc = (item, inv) => SizeOf(item) >= 0 && GeneralHelper.IsItemOwned(machine, item);
            feed.SetBackgroundFadeSprite(TankAtlas, TankSprite, 0.5f, 0.5f);
            // Same machinery as the hydroponic: drawn power (Efficiency), progress speed (Performance), quality.
            MachineryHelper.InitMachinery(machine, EnergyPerNight, false);
            MachineProgressHelper.InitProgressTypeMachine(machine, KcalPerNight, true);   // vanilla progress tooltip
            WriteInt(machine, "MACHINE_PERFORMANCE_RATIO_INT", ModuleRatio);
            WriteInt(machine, "MACHINE_QUALITY_RATIO_INT", ModuleRatio);

            void Refresh() => UpdateLook(machine);
            MachineHelper.SetupModuleBay(modules, machine, Refresh, new[] { "MODULE_TYPE_UNIVERSAL", CultureItems.ModuleType });
            // One kind of culture module at a time: a culture module of another kind is refused (the recycler blocks
            // the product modules and the other way round; owner, 2026-11-28 14:58).
            var bayAllows = modules.mayInventoryAddItemFunc;
            modules.mayInventoryAddItemFunc = (item, inv) =>
            {
                if (bayAllows != null)
                    foreach (Func<GameItem, GameInventory, bool> f in bayAllows.GetInvocationList())
                        if (!f(item, inv)) return false;
                string kind = CultureItems.ModuleKind(item), have = kind == null ? null : ModuleKind(modules);
                return kind == null || have == null || have == kind;
            };

            // Once per night: grow, harvest.
            machine.onCycleEndSlotItemFunc = (item, inv, slot) =>
            {
                try { Grow(machine, sample.childItem, feed.childItem, battery, modules, output); }
                catch (Exception e) { UnityEngine.Debug.LogWarning("[NaehrwerkMeatLab] lab night failed: " + e); }
                Refresh();
            };
            machine.onOneSecondItemFunc = (i, inv, slot) => Refresh();
            machine.onLoaded += loaded => Refresh();
            sample.onSlotAddItemEndFunc += (i, inv, slot) => Refresh();
            sample.onSlotRemoveItemEndFunc += (i, inv, slot) => Refresh();
            feed.onSlotAddItemEndFunc += (i, inv, slot) => Refresh();
            feed.onSlotRemoveItemEndFunc += (i, inv, slot) => Refresh();

            Refresh();
            return machine;
        }

        /// <summary>Picture state: empty without liquid in the feed tank, meat chunks while a culture is running.</summary>
        private static void UpdateLook(GameItem machine)
        {
            try
            {
                var p = Get(machine);
                if (p == null) return;
                int target = What(p.Sample.childItem, p.Modules).Kcal, progress = Progress(machine);
                SyncProgressDisplay(machine, target);
                var status = (Status)ReadInt(machine, StatusTag);
                bool liquid = GameBridge.Volume(GameBridge.Parts(p.Feed.childItem)) > 0;
                bool growing = liquid && target > 0 && progress < target
                    && (status == Status.Grew || status == Status.Harvested || (status == Status.None && progress > 0));
                // Only touch the item when the picture actually changes, and quietly (see Common.WriteInt).
                int look = (int)(!liquid ? Look.Empty : growing ? Look.Growing : Look.Broth);
                if (ReadInt(machine, LookTag, -1) != look) WriteInt(machine, LookTag, look, quiet: true);
                ApplySprite(machine);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[NaehrwerkMeatLab] lab refresh failed: " + e.Message); }
        }

        /// <summary>Kcal grown towards the next piece. Labs saved with 1.0.1 or older kept it in their own tag: moved over once.</summary>
        private static int Progress(GameItem machine)
        {
            if (machine.IsTag(LegacyProgressTag))
            {
                int old = ReadInt(machine, LegacyProgressTag);
                machine.DisableTag(LegacyProgressTag);
                WriteInt(machine, ProgressTag, old, quiet: true);
            }
            return ReadInt(machine, ProgressTag);
        }

        /// <summary>Target and state for the vanilla progress tooltip: "Working" while a culture is in (the target
        /// follows the sample and modules), "Ready" without one. Written only on change, and quietly (see WriteInt).
        /// Also switches the vanilla tooltip on for labs saved with 1.0.1 or older.</summary>
        private static void SyncProgressDisplay(GameItem machine, int target)
        {
            if (!machine.IsTag("PROGRESS_TYPE_DEFAULT_TOOLTIP")) machine.EnableTag("PROGRESS_TYPE_DEFAULT_TOOLTIP", false);
            int shown = Math.Max(0, target);
            if (ReadInt(machine, TargetTag, -1) != shown) WriteInt(machine, TargetTag, shown, quiet: true);
            string state = target > 0 ? "STATE_WORKING" : "STATE_READY";
            if (MachineProgressHelper.GetMachineState(machine) != state)
                machine.ModifyTag(StateTag, t => t.Enable().SetString(state), true);
        }

        /// <summary>What stops the lab right now (like the hydroponic's grow status), or null if it can grow.</summary>
        private static string LiveStatus(GameItem machine, Parts p)
        {
            var what = What(p.Sample.childItem, p.Modules);
            if (what.Kind == "") return L("labStateConflict");
            int target = what.Kcal;
            if (target <= 0) return L("labStateNoSample");
            if (!InputReady(p.Sample.childItem)) return L("labStateDiskWorn");
            if (Progress(machine) >= target) return L("labStateFull");
            bool fed = PlanFeed(machine, p.Feed.childItem, Speed(machine)).Kcal > 0;
            bool powered = MachineHelper.CanPower(machine, p.Battery);
            if (!fed && !powered) return L("labStateNoFeedPower");
            if (!fed) return L("labStateNoFeed");
            if (!powered) return L("labStateNoPower");
            return null;
        }

        /// <summary>Tooltip lines: on the lab (problems, tonight's needs, last night; the game draws its progress) and
        /// on its sample (progress bar, like the growing seed).</summary>
        internal static void AddTooltip(RichTextBuilder b, GameItem item)
        {
            GameItem machine = null;
            bool onSample = false;
            if (item.identifier == ItemId) machine = item;
            else if (SizeOf(item) >= 0)
            {
                var parent = item.parentInventory?.GetParentItem();
                if (parent != null && parent.identifier == ItemId) { machine = parent; onSample = true; }
            }
            var p = machine != null ? Get(machine) : null;
            if (p == null) return;
            var what = What(p.Sample.childItem, p.Modules);
            int target = what.Kcal, progress = Progress(machine);
            if (!onSample)
            {
                // While it grows, the game's own "Working" line and bar say it; only problems get a line.
                string live = LiveStatus(machine, p);
                if (live != null) TipLine(b, L("labTipStatus", live));
            }
            if (what.Id != null) TipLine(b, L("labTipProduct", ProductName(what)));
            var input = p.Sample.childItem;
            if (IsMeatSample(input))
            {
                int max = ReadInt(input, SampleMaxTag);
                int left = (max > 0 ? max : 2) - ReadInt(input, SampleUsedTag);
                TipLine(b, max > 0 ? L("labTipSampleLeft", left) : L("labTipSampleFresh"));
            }
            else if (CultureItems.DiskSize(input, out var tier) >= 0)
                TipLine(b, tier == CultureItems.Tier.Hypertech ? L("labTipDiskUnlimited")
                    : L(tier == CultureItems.Tier.Renewing ? "labTipDiskRenewing" : "labTipDiskLeft", CultureItems.DiskPiecesLeft(input)));
            if (target > 0 && onSample)                                                   // the lab has the vanilla bar
            {
                b.AddProgressBar(Math.Min(1f, progress / (float)target), 10, BarColor, BarBack, null, " ", true, false);
                TipLine(b, L("labTipProgress", Math.Min(progress, target), target));
            }
            if (onSample) return;
            // Quality modules: how much of the plant matter's energy ends up in the meat (3 kcal per ml of plant matter).
            TipLine(b, L("labTipConversion", (int)Math.Round(100.0 * FeedFactor(machine) / (RecipeUlPerKcal[0] / 1000.0 * PlantKcalPerMl))));
            if (Recycles(machine)) TipLine(b, L("labTipConversionMeat"));
            if (target > 0 && progress < target)
            {
                var plan = PlanFeed(machine, p.Feed.childItem, Speed(machine));
                TipLine(b, L("labTipTonight", plan.Kcal, (plan.Drawn / 1000.0).ToString("0.#")));
                if (plan.MeatKcal > 0) TipLine(b, L("labTipTonightMeat", plan.MeatKcal));
            }
            string last = StatusLine((Status)ReadInt(machine, StatusTag), ReadInt(machine, GrownTag), ReadInt(machine, PiecesTag));
            if (last.Length > 0) TipLine(b, last);
        }

        /// <summary>Sprite for the lab's state (wide layout; the game rotates it with the item).</summary>
        private static string SpriteKey(GameItem machine)
            => ItemId + LookNames[Math.Max(0, Math.Min(2, ReadInt(machine, LookTag)))];

        /// <summary>Swap the picture only (not the shape).</summary>
        private static void ApplySprite(GameItem machine)
        {
            try
            {
                string key = SpriteKey(machine);
                if (machine.useSpriteFromMod && machine.spritePath == key && machine.spriteAtlasPath == LabMod.ModId) return;
                machine.useSpriteFromMod = true;
                machine.SetSpriteQuick(LabMod.ModId, key);
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[NaehrwerkMeatLab] lab sprite failed: " + e.Message); }
        }

        private static string StatusLine(Status s, int grown, int pieces)
        {
            switch (s)
            {
                case Status.Grew: return L("labStatusGrew", grown);
                case Status.Harvested: return L("labStatusHarvested", grown, pieces);
                case Status.NoSample: return L("labStatusNoSample");
                case Status.NoFeed: return L("labStatusNoFeed");
                case Status.NoEnergy: return L("labStatusNoEnergy");
                case Status.Full: return L("labStatusFull");
                case Status.Conflict: return L("labStatusConflict");
                case Status.SampleSpent: return L("labStatusSampleSpent", grown, pieces);
                case Status.DiskWorn: return L("labStatusDiskWorn", grown, pieces);
                default: return "";
            }
        }

        /// <summary>
        /// One night: the night's growth (speed, limited by the feed in the draw) is spread over as many pieces as it
        /// covers (owner, 2026-11-28 13:28: small disks yield several chunks a night). Each finished piece goes to
        /// the output; when the output is full the rest of the night is not grown and its feed stays in the tank.
        /// </summary>
        private static void Grow(GameItem machine, GameItem sample, GameItem feed, GameSlotInventory battery,
                                 GameGridInventory modules, GameGridInventory output)
        {
            var what = What(sample, modules);
            int target = what.Kcal;
            int progress = Progress(machine);
            WriteInt(machine, GrownTag, 0);
            WriteInt(machine, PiecesTag, 0);
            if (what.Kind == "") { WriteInt(machine, StatusTag, (int)Status.Conflict); return; }
            if (target <= 0) { WriteInt(machine, StatusTag, (int)Status.NoSample); return; }

            // A finished piece still waiting for room comes first; no room, no growth. A worn disk grows nothing.
            int pieces = 0;
            if (progress >= target)
            {
                if (!Harvest(what, output)) { WriteInt(machine, StatusTag, (int)Status.Full); return; }
                progress = 0;
                pieces++;
                if (UseInput(sample)) { Finish(machine, 0, 0, pieces, Status.SampleSpent); return; }
            }
            if (!InputReady(sample)) { Finish(machine, progress, 0, pieces, Status.DiskWorn); return; }

            var plan = PlanFeed(machine, feed, Speed(machine));
            int budget = plan.Kcal;
            if (budget <= 0) { Finish(machine, progress, 0, pieces, Status.NoFeed); return; }
            if (!MachineHelper.TryDrawCyclePower(machine, battery)) { Finish(machine, progress, 0, pieces, Status.NoEnergy); return; }

            int grown = 0;
            bool full = false, spent = false, worn = false;
            while (budget > 0)
            {
                int step = Math.Min(budget, target - progress);
                progress += step; budget -= step; grown += step;
                if (progress < target) break;
                if (!Harvest(what, output)) { full = true; break; }          // the finished piece waits
                progress = 0;
                pieces++;
                if (UseInput(sample)) { spent = true; break; }                // sample or basic disk used up
                if (!InputReady(sample)) { worn = true; break; }               // renewing disk needs a rest
            }

            // Only the feed for what actually grew leaves the tank; the rest of the draw goes back.
            if (grown > 0) GameBridge.TakeLiquids(feed, PlanFeed(machine, feed, grown).Take);
            MachineHelper.OnMachineActioned(machine, modules);                 // module wear / on-use effects
            Finish(machine, progress, grown, pieces,
                spent ? Status.SampleSpent : worn ? Status.DiskWorn : full ? Status.Full : pieces > 0 ? Status.Harvested : Status.Grew);
        }

        private static void Finish(GameItem machine, int progress, int grown, int pieces, Status status)
        {
            WriteInt(machine, ProgressTag, progress);
            WriteInt(machine, GrownTag, grown);
            WriteInt(machine, PiecesTag, pieces);
            WriteInt(machine, StatusTag, (int)status);
        }

        /// <summary>A fresh piece of the product into the output.</summary>
        private static bool Harvest(Product what, GameGridInventory output)
        {
            var meat = DirectoryMaster.Item(what.Id, true);
            if (meat == null) return false;
            if (what.Rat) meat.ModifyTag("MEAT_TYPE_TAG", t => t.Enable().SetString("ANIMAL_RAT"), false);  // as butchered rats
            return PlaceInOutput(output, meat);
        }

        // ---------------------------------------------------------------- built-in feed tank
        // Like the RAS water tank (MachineRAS.CreateWaterTank): its own liquid container item, sold inside the
        // machine and locked in its slot. The 6 l water jug's sprite, but 25 l: exactly one batch of the ideal
        // 16:8:1 solution (16 l plant matter, 8 l water, 1 l minerals).
        public const string TankId = "naehrwerkLabTank";
        private const string TankAtlas = "Items/water_container4";
        private const string TankSprite = "xl";
        public const int TankMl = 25000;

        public static GameItem CreateTank()
        {
            var tank = ItemDirectory.CreateEmptyItem(TankId).SetSpriteAndShape(TankAtlas, TankSprite);   // id first: container setup reads it
            tank.name = L("labTankName");
            tank.shortDescription = L("labTankDesc");
            WaterHelper.InitLiquidContainerItem(tank, TankMl, 0, false, false, false, true, 4);
            tank.unitValue = 0;
            tank.EnableTag("IMPORTANT_TAG", false);
            AudioHelper.InitPlasticContainer(tank);
            return Brand(tank);
        }

        /// <summary>The lab as sold: its built-in feed tank and its quick guide (prebuilt item for the representative, dev menu).</summary>
        public static GameItem CreateWithNote()
        {
            var lab = DirectoryMaster.Item(ItemId, true);
            if (lab == null) return null;
            var feed = MachineHelper.GetBodyStorage(lab, PanelFeed) as GameSlotInventory;
            if (feed != null) GraphUtils.TryAcceptAllOrDestroy(feed, DirectoryMaster.Item(TankId, true), "meat lab sold with tank");
            GraphUtils.TryAcceptAll(lab, Note("labNote"), -1);
            return lab;
        }
    }
}
