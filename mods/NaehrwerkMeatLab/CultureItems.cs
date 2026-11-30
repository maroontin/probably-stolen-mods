using System;
using static NaehrwerkMeatLab.Common;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// Items around the Meat Culture Lab (owner, 2026-11-28 05:14):
    ///   - culture disks (recoloured vanilla DNA disk): go into the lab's input and set the size of the grown piece,
    ///     1x1 / 1x2 / 2x2 / 2x3 (rows x columns), in three tiers (owner, 2026-11-28 14:22): basic (wears out, one
    ///     point of durability per cell of every piece), self-renewing (wears the same but regenerates overnight, like
    ///     the advanced water filter) and hypertech (never wears);
    ///   - generic cultured flesh in those four sizes: what the lab grows without a culture module; counts as meat
    ///     for carnivores (FoodItemHelper.InitFoodItem isMeat), sells for less than the vanilla meat of that size;
    ///   - culture modules (recoloured vanilla farm module) for fish, rat, mystery meat and fat: cost performance,
    ///     but the lab grows the real vanilla product (from culture disks only); plus the high-tier meat recycler,
    ///     which feeds liquid meat 1:1 into cultured flesh.
    /// Only source: the Nährwerk AG representative (framework mod `naehrwerk`; this mod lists its stock in LabMod).
    /// </summary>
    internal static class CultureItems
    {
        public const string ModuleType = "MODULE_TYPE_MEAT_CULTURE";

        public static readonly string[] Sizes = { "1x1", "1x2", "2x2", "2x3" };
        public static readonly int[] Cells = { 1, 2, 4, 6 };                  // durability a piece of that size costs

        // Disk tiers: id part, price per size. Vanilla: plant DNA disk 140; water filter 25, advanced filter 350.
        public enum Tier { Basic = 0, Renewing = 1, Hypertech = 2 }
        private static readonly string[] TierPart = { "", "Renew", "Hyper" };       // in the item id and the text keys
        private static readonly long[][] DiskPrice =
        {
            new long[] { 90, 120, 160, 200 },
            new long[] { 360, 480, 640, 800 },
            new long[] { 1500, 2000, 2600, 3200 },
        };
        // 24 points: 24 nuggets, 12 strips, 6 slabs or 4 blocks per disk. The renewing disk regains 3 a night (an
        // eighth, like the advanced water filter's 50 of 400).
        public const int DiskDurability = 24;
        private const int RenewPerNight = 3;
        // Same footprint and calories as the vanilla mystery meat of that size (small morsel 140, morsel 275,
        // small raw meat 550, raw meat 1200), at a little over half its price (15, 30, 65, 159).
        public static readonly int[] FleshKcal = { 140, 275, 550, 1200 };
        private static readonly long[] FleshPrice = { 8, 16, 35, 90 };

        // Product modules (fish, rat, mystery, fat) and the high-tier meat recycler (owner, 2026-11-28 14:58): the
        // recycler takes meat slurry from the feed tank at 1 kcal per kcal of meat and grows cultured flesh; it does
        // not mix with the product modules.
        public const string Recycler = "recycler";
        public static readonly string[] ModuleKinds = { "fish", "rat", "mystery", "fat", Recycler };
        private static readonly int[] ModulePerformance = { -40, -25, -15, -50, 0 }; // before the lab's 0.5 ratio
        private static readonly long[] ModulePrice = { 450, 450, 450, 450, 2400 };
        private static readonly int[] ModuleTier = { 1, 1, 1, 1, 3 };

        public static string DiskId(Tier tier, int size) => "naehrwerkCultureDisk" + TierPart[(int)tier] + Sizes[size];
        public static string FleshId(int size) => "naehrwerkFlesh" + Sizes[size];
        public static string ModuleId(string kind) => "naehrwerkCultureModule" + Cap(kind);

        // Always create these through DirectoryMaster.Item(id, true): it marks the item owned and gives it a unique id
        // (calling the factories directly left spawned disks and modules "not owned", owner 2026-11-28).
        public static void Register(ModItemDirectory dir)
        {
            for (int i = 0; i < Sizes.Length; i++)
            {
                int s = i;
                foreach (Tier t in Enum.GetValues(typeof(Tier)))
                {
                    var tier = t;
                    dir.Add(DiskId(tier, s), () => CreateDisk(tier, s));
                }
                dir.Add(FleshId(s), () => CreateFlesh(s));
            }
            foreach (var kind in ModuleKinds)
            {
                string k = kind;
                dir.Add(ModuleId(k), () => CreateModule(k));
            }
        }

        private static GameItem CreateDisk(Tier tier, int size)
        {
            string k = TierPart[(int)tier];
            var item = NewItem(DiskId(tier, size));
            item.name = L("diskName" + k, Sizes[size]);
            item.shortDescription = L("diskDesc" + k, Sizes[size], DiskDurability / Cells[size]);
            item.flavorText = L("diskFlavor" + k);
            item.unitValue = DiskPrice[(int)tier][size];
            AudioHelper.InitTinyItem(item);
            if (tier == Tier.Basic)
                DurabilityHelper.InitItemWithDurabilityPricingMode2(item, DiskDurability, 1);   // like the water filter
            else if (tier == Tier.Renewing)
            {
                DurabilityHelper.InitItemWithDurability(item, DiskDurability);                // like the advanced filter
                item.onCycleEndSlotItemFunc = (i, inv, slot) => DurabilityHelper.ChangeDurability(i, RenewPerNight);
            }
            return item;
        }

        /// <summary>A culture disk's size index and tier; size -1 if the item is no culture disk.</summary>
        public static int DiskSize(GameItem item, out Tier tier)
        {
            string id = item?.identifier;
            foreach (Tier t in Enum.GetValues(typeof(Tier)))
                for (int i = 0; i < Sizes.Length; i++)
                    if (id == DiskId(t, i)) { tier = t; return i; }
            tier = Tier.Basic;
            return -1;
        }

        public static int DiskSize(GameItem item) => DiskSize(item, out _);

        /// <summary>Pieces a disk can still grow now (int.MaxValue for hypertech).</summary>
        public static int DiskPiecesLeft(GameItem disk)
        {
            int size = DiskSize(disk, out var tier);
            if (size < 0) return 0;
            if (tier == Tier.Hypertech) return int.MaxValue;
            return DurabilityHelper.GetRealDurability(disk) / Cells[size];
        }

        /// <summary>Wears a disk for one grown piece. A basic disk that is used up is destroyed; returns true then.</summary>
        public static bool WearDisk(GameItem disk)
        {
            int size = DiskSize(disk, out var tier);
            if (size < 0 || tier == Tier.Hypertech) return false;
            DurabilityHelper.ChangeDurability(disk, -Cells[size]);
            if (tier != Tier.Basic || DurabilityHelper.GetRealDurability(disk) > 0) return false;
            disk.Destroy();
            return true;
        }

        private static GameItem CreateFlesh(int size)
        {
            var item = NewItem(FleshId(size));
            item.name = L("fleshName" + Sizes[size]);
            item.shortDescription = L("fleshDesc");
            item.flavorText = L("fleshFlavor");
            AudioHelper.InitFoodAudio(item);
            item.unitValue = FleshPrice[size];
            item.SetGameItemType("FOOD");
            FoodItemHelper.InitFoodItem(item, FleshKcal[size], false, true);      // meat: carnivores eat it
            return item;
        }

        private static GameItem CreateModule(string kind)
        {
            int k = Array.IndexOf(ModuleKinds, kind);
            var item = NewItem(ModuleId(kind));
            item.name = L("moduleName" + Cap(kind));
            item.shortDescription = L("moduleDesc");
            item.unitValue = ModulePrice[k];
            // Like the vanilla hydroponic modules: a machine (ship) module of its own type with a performance cost
            // and an effect line.
            ModuleHelper.InitModuleItem(item, ModuleType, ModulePerformance[k], 0, 0, true, L("moduleEffect" + Cap(kind)), ModuleTier[k]);
            return item;
        }

        public static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>The product kind of a culture module (from its id), or null.</summary>
        public static string ModuleKind(GameItem item)
        {
            string id = item?.identifier;
            foreach (var kind in ModuleKinds)
                if (id == ModuleId(kind)) return kind;
            return null;
        }
    }
}
