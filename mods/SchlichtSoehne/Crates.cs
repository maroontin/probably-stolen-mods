using System;
using System.Collections.Generic;
using static SchlichtSoehne.Common;

namespace SchlichtSoehne
{
    /// <summary>
    /// Packing crates, modelled on the vanilla beer case (ContainerItemDirectory.BeerCase): an item with a content
    /// window whose inventory only accepts certain owned items. Space is the only limit.
    ///
    /// The window is a plain grid with room for `columns x rows` of the packed item (the vanilla item is measured once;
    /// its shape comes from its sprite): 8 cans or 8 standard rations, packed as tightly as the player likes.
    ///
    /// The crate's sprite shows what is inside, not where items lie in the window: each item gets one of the 8
    /// compartments in a fixed fill order (see Slot) and keeps it while it stays in the crate (see Places). Each item becomes a piece (the game's own
    /// can sprite, our pouch), composed by SpriteComposer between the crate and its front layer. Piece positions match
    /// art/make_art.py.
    /// </summary>
    internal sealed class Crates
    {

        /// <summary>
        /// A case takes any item of the sizes it is made for and nothing else (owner, 2026-12-05: by size, not by list),
        /// measured in the item's default orientation (GameItem.shape, before the player turns it), so a can (1x2)
        /// goes in the Can Carrier and a bar (2x1) in the Display Box although either turns into the other's shape.
        /// The exception: 3x1 items go in the Display Box lying or standing (1x3). Never an item that holds things
        /// (bags, machines, our own cases) or a gun (see MayHold). The named items alone are what sellers pack (Packing).
        /// </summary>
        // 1x2 and 2x1 go in both (owner, 2026-12-05): the carrier stands a 2x1 item up, the Display Box lays a 1x2 one down.
        private static readonly (int w, int h)[] CanSizes = { (1, 2), (2, 1) };
        private static readonly (int w, int h)[] FoodSizes = { (2, 1), (1, 2), (3, 1), (1, 3), (2, 2) };
        private static readonly (int w, int h)[] PantrySizes = { (2, 3), (3, 2), (2, 2) };
        // 1x3 too: the 450 ml water bottle (owner, 2026-12-05: every bottle); lying ones stood up.
        private static readonly (int w, int h)[] BottleSizes = { (1, 4), (4, 1), (1, 3), (3, 1), (2, 4), (4, 2) };
        // Every 1x1 item (owner, 2026-12-05: seeds, pills, our Ampoules and Vials, ammo ... size only).
        private static readonly (int w, int h)[] SortSizes = { (1, 1) };

        public static readonly Crates DrinkCrate = new Crates(
            id: "schlichtDrinkCrate", textPrefix: "drinkCrate", sharedText: "drinkCrate",
            // 12 cans (owner, 2026-12-05: the Display Box's size and inside, 5x3 cells, window 4x6; 8 cans, 4x3 up to 0.3.0),
            // standing in three rows of four (LayoutCans).
            probeId: "soda_red", fallbackW: 1, fallbackH: 2, columns: 4, rows: 3,
            // By size only (owner, 2026-12-05): every 1x2 item and every 2x1 one (stood up), nothing else.
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutCans, sizes: CanSizes, inheritTypes: true, shingleRows: 3, stackCols: 4, depthOf: _ => 1);

        /// <summary>The Can Carrier in cream carton with the teal band ("Söhne", owner 2026-12-05), like the Pantry Crate's
        /// two looks: same name, description and contents, its own flavour text.</summary>
        public static readonly Crates DrinkCrateCream = new Crates(
            id: "schlichtDrinkCrateCream", textPrefix: "drinkCrateCream", sharedText: "drinkCrate",
            probeId: "soda_red", fallbackW: 1, fallbackH: 2, columns: 4, rows: 3,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutCans, sizes: CanSizes, inheritTypes: true, shingleRows: 3, stackCols: 4, depthOf: _ => 1);

        /// <summary>The two food boxes (owner, 2026-12-05) are one design in two looks: item 5x3 cells (80x48), window 4x6
        /// (two 2x2 rations wide, three high), taking anything 2x1, 1x2, 3x1, 1x3 or 2x2, shown in two columns of six rows
        /// stacked back to front (LayoutFood). Item type: household good (owner, 2026-12-05), plus their contents' (InheritTypes).</summary>
        public static readonly Crates RationBox = new Crates(
            id: "schlichtRationBox", textPrefix: "rationBox", sharedText: "displayBox",
            probeId: "water_ration", fallbackW: 2, fallbackH: 2, columns: 2, rows: 3,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutFood, shingleRows: 6, inheritTypes: true, sizes: FoodSizes);

        public static readonly Crates BottleCrate = new Crates(
            id: "schlichtBottleCrate", textPrefix: "bottleCrate", sharedText: "bottleCase",
            // 8 bottles (1x4 cells each), window 4x8 (owner, 2026-12-05; 8x4 up to 0.3.0: 1.0.0 breaks saves, no
            // migration), item 5x4 cells (80x64). Both bottle cases take every bottle, glass and plastic; they differ only in look.
            probeId: "empty_beer_bottle", fallbackW: 1, fallbackH: 4, columns: 4, rows: 2,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutBottles, sizes: BottleSizes, inheritTypes: true);

        public static readonly Crates WaterCrate = new Crates(
            id: "schlichtWaterCrate", textPrefix: "waterCrate", sharedText: "bottleCase",
            // Same size as the Deposit Crate: 8 x 750 ml or 450 ml, 16 x 250 ml or 4 x 2 l (two cells wide), full or empty.
            probeId: "bottled_water", fallbackW: 1, fallbackH: 4, columns: 4, rows: 2,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutBottles, sizes: BottleSizes, inheritTypes: true);

        /// <summary>The Bar Carton: the Ration Box in kraft, for the Nutrient Bar Dispenser's bars (`nutrient_bar_dispenser`).
        /// Registered always, so saved cartons load without that mod; only sold while it runs (Common.BarsOn).</summary>
        public static readonly Crates BarCarton = new Crates(
            id: "schlichtBarCarton", textPrefix: "barCarton", sharedText: "displayBox",
            probeId: "water_ration", fallbackW: 2, fallbackH: 2, columns: 2, rows: 3,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutFood, shingleRows: 6, inheritTypes: true, sizes: FoodSizes);

        /// <summary>The Pantry Crate (owner, 2026-12-05), in two looks like the Display Box (kraft "Schlicht", cream "Söhne"):
        /// item 5x4 cells (80x64), window 6x6, juice and milk cartons, cans of Peat and our Tins and Large Tins, standing in
        /// three columns six steps deep (LayoutPantry): a carton or a Large Tin takes three steps, a Tin or a Peat two;
        /// Instant Ramen (3x2, owner 2026-12-05) two steps and one and a half columns, two bowls side by side.</summary>
        private static int PantryDepth(GameItem item) => BaseSize(item).h >= 3 ? 3 : 2;              // 2x3 three steps, 2x2 and 3x2 two

        public static readonly Crates PantryCrate = new Crates(
            id: "schlichtPantryCrate", textPrefix: "pantryCrate", sharedText: "pantry",
            probeId: "processed_juice", fallbackW: 2, fallbackH: 3, columns: 3, rows: 2,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutPantry, shingleRows: 6, inheritTypes: true, stackCols: 3, depthOf: PantryDepth, sizes: PantrySizes);

        public static readonly Crates PantryCrateCream = new Crates(
            id: "schlichtPantryCrateCream", textPrefix: "pantryCrateCream", sharedText: "pantry",
            probeId: "processed_juice", fallbackW: 2, fallbackH: 3, columns: 3, rows: 2,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutPantry, shingleRows: 6, inheritTypes: true, stackCols: 3, depthOf: PantryDepth, sizes: PantrySizes);

        /// <summary>The Sorting Pack (owner, 2026-12-05), kraft "Schlicht" and cream "Söhne": item 3x2 cells (48x32), window
        /// 3x4, twelve 1x1 items in four tiers of three, each tier a step higher than the one in front (LayoutSorting).</summary>
        public static readonly Crates SortingPack = new Crates(
            id: "schlichtSortingPack", textPrefix: "sortingPack", sharedText: "sortingPack",
            probeId: "caffeine_pill", fallbackW: 1, fallbackH: 1, columns: 3, rows: 4,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutSorting, sizes: SortSizes, inheritTypes: true, shingleRows: 4, stackCols: 3, depthOf: _ => 1);

        public static readonly Crates SortingPackCream = new Crates(
            id: "schlichtSortingPackCream", textPrefix: "sortingPackCream", sharedText: "sortingPack",
            probeId: "caffeine_pill", fallbackW: 1, fallbackH: 1, columns: 3, rows: 4,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutSorting, sizes: SortSizes, inheritTypes: true, shingleRows: 4, stackCols: 3, depthOf: _ => 1);

        /// <summary>Cheap, like the beer case's empty value: the crate is packaging, the contents carry the value.</summary>
        private const long CrateValue = 4L;

        public readonly string Id;
        private readonly string textPrefix, probeId;
        private readonly string sharedText;                // name and description shared with another look (Display Box)
        private readonly int fallbackW, fallbackH, columns, rows;
        private readonly string[] itemTypes;
        private readonly Func<Crates, List<GameItem>, List<SpriteComposer.Placed>> layout;
        private readonly int[] ownOrder;
        private readonly int parts;
        private readonly int shingle;                      // > 0: two columns of this many rows, stacked back to front
        private readonly bool inheritTypes;
        private readonly int stackCols;                    // columns of a stacked case (Display Box 2, Pantry Crate 3)
        private readonly Func<GameItem, int> depthOf;      // steps an item takes in a stacked case (null: Display Box rules)
        private readonly (int w, int h)[] sizes;          // default-orientation sizes it takes besides its named items
        private int[] order => ownOrder ?? FillOrder;      // static arrays are set after the cases above: read late
        private (int w, int h) cell;
        private bool measured;

        private Crates(string id, string textPrefix, string probeId, int fallbackW, int fallbackH, int columns, int rows,
            string[] itemTypes,
            Func<Crates, List<GameItem>, List<SpriteComposer.Placed>> layout, int[] order = null, int parts = 2,
            int shingleRows = 0, bool inheritTypes = false, string sharedText = null, int stackCols = 2,
            Func<GameItem, int> depthOf = null, (int w, int h)[] sizes = null)
        {
            this.sharedText = sharedText; this.stackCols = stackCols; this.depthOf = depthOf; this.sizes = sizes;
            ownOrder = order; this.parts = parts; shingle = shingleRows; this.inheritTypes = inheritTypes;
            if (shingleRows > 0)                                       // compartments 0.., used in this order
            {
                ownOrder = new int[shingleRows * stackCols];
                for (int i = 0; i < ownOrder.Length; i++) ownOrder[i] = i;
            }
            Id = id; this.textPrefix = textPrefix; this.probeId = probeId;
            this.fallbackW = fallbackW; this.fallbackH = fallbackH; this.columns = columns; this.rows = rows;
            this.itemTypes = itemTypes; this.layout = layout;
        }

        private int GridW => cell.w * columns;
        private int GridH => cell.h * rows;

        private bool Accepts(GameItem item)
        {
            if (item == null) return false;
            if (!Packing.Busy && !GeneralHelper.IsItemOwned(item)) return false;   // owned only, like the beer case (not while packing an offer)
            return TakesKind(item);
        }

        /// <summary>Whether this case takes this kind of item, owned or not: any item of its sizes, in its default orientation.</summary>
        internal bool TakesKind(GameItem item)
        {
            if (sizes == null || item == null || !MayHold(item)) return false;
            return Array.IndexOf(sizes, BaseSize(item)) >= 0;
        }

        /// <summary>An item's size in cells in its default orientation (its shape before turning); (0, 0) if unknown.</summary>
        internal static (int w, int h) BaseSize(GameItem item) =>
            item?.shape == null ? (0, 0) : (item.shape.width, item.shape.height);

        /// <summary>Items the size rule never takes: anything with a window of its own (bags, boxes, machines, our cases)
        /// and guns. Bottles and other liquid containers are the exception (owner, 2026-12-05): a wine bottle's window
        /// holds only its liquid.</summary>
        private static bool MayHold(GameItem item) =>
            (item.contentWindow == null || IsGlass(item) || item.IsTag("LIQUID_CONTAINER_TAG")) && !item.IsTag("ADV_GUN_TAG")
            && (item.identifier == null || !IsCase(item.identifier));

        /// <summary>Whether this id is one of the Schlicht &amp; Söhne cases.</summary>
        internal static bool IsCase(string id) => Array.Exists(All, c => c.Id == id);

        // ---------------------------------------------------------------- contents -> sprite pieces

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>
        /// The compartments are numbered from 1 (odd: front row, even: back row, left to right) and filled in the
        /// crate's order (FillOrder for the 8-compartment cases), which for those spreads the contents over both rows
        /// and both ends; the first item always lands in the front where it can be seen. Returns (column, row) with
        /// row 0 = back.
        /// </summary>
        private (int col, int row) Slot(int n)
        {
            // Stacked cases (Ration Box, Bar Carton; owner, 2026-12-05): the front row first, left then right, then
            // the row behind it. Row 0 is the back row.
            if (shingle > 0) { n = Clamp(n, 0, shingle * stackCols - 1); return (n % stackCols, shingle - 1 - n / stackCols); }
            int compartment = order[Clamp(n, 0, order.Length - 1)];
            return ((compartment - 1) / 2, compartment % 2 == 1 ? 1 : 0);
        }

        private static readonly int[] FillOrder = { 1, 8, 4, 3, 6, 5, 7, 2 };

        /// <summary>
        /// Tag on a packed item holding its place in the picture: fill index * parts + part (part: which share of the
        /// compartment a small item takes: halves for small rations and 250 ml bottles, quarters for small cubes).
        /// Items keep their place while they stay in the crate (also across saves), so adding or taking out one item
        /// never moves the others. Cleared when the item leaves the crate.
        /// </summary>
        private const string PlaceTag = "schlichtPlace";
        internal const string PlaceTagName = PlaceTag;

        /// <summary>Takes the place tag off an item completely. Disabling is not enough: a disabled tag keeps its value
        /// in the item's tag list, so two bottles from different compartments no longer count as the same item for
        /// mods that compare every tag (Item Drawer: "schlichtPlace differs (4 / 2)").</summary>
        internal static void Unplace(GameItem item)
        {
            if (item == null) return;
            item.state?.dict?.Remove(PlaceTag);
            item.modifiedState?.dict?.Remove(PlaceTag);
        }

        /// <summary>Every Schlicht &amp; Söhne case.</summary>
        internal static Crates[] All => new[] { DrinkCrate, DrinkCrateCream, RationBox, BottleCrate, WaterCrate, BarCarton, PantryCrate, PantryCrateCream,
            SortingPack, SortingPackCream };

        /// <summary>Whether an item sits directly in one of the Schlicht &amp; Söhne cases.</summary>
        internal static bool InCase(GameItem item)
        {
            if (item?.parentInventory == null) return false;
            var owner = GraphUtils.FindParentType<GameItem>(item.parentInventory);
            return owner != null && Array.Exists(All, c => c.Id == owner.identifier);
        }

        private static bool IsHalf(GameItem item) => item.identifier == "water_ration_small" || item.identifier == "mini_bottle";

        /// <summary>Items that take only a share of a compartment (see PlaceTag). In the Can Carrier a 250 ml bottle
        /// takes a compartment of its own, like a can.</summary>
        private bool IsPart(GameItem item) => layout != LayoutCans && (IsHalf(item) || IsUpright(item));

        /// <summary>Items that fill a whole column of the picture, front and back compartment (the 2 l bottle and Nudka,
        /// owner 2026-12-05: two window cells wide, so the window itself holds four).</summary>
        private bool IsDouble(GameItem item) => item.identifier == "large_bottled_water" || item.identifier == "nudka"
            || (IsBottleCase && (BaseSize(item) == (2, 4) || BaseSize(item) == (4, 2)));   // any 2x4 item, like the 2 l bottle

        private bool IsBottleCase => Id == "schlichtBottleCrate" || Id == "schlichtWaterCrate";

        /// <summary>2x2 items in the food boxes take two rows of the picture: their place and the row behind it (two 2x1
        /// bars deep): rations, the Galaxy Blend pouch, the Cat Chocolate Bar. Two small rations share those rows as halves.</summary>
        private bool IsTall(GameItem item) => shingle > 0 && (item.identifier == "water_ration" || item.identifier == "water_ration_small"
            || item.identifier == "galaxy_blend" || item.identifier == "cat_bar" || BaseSize(item) == (2, 2));   // any 2x2 item

        /// <summary>Rows (steps) an item takes in a stacked case: its place and the ones behind it.</summary>
        private int Steps(GameItem item) => shingle <= 0 ? 1 : depthOf != null ? depthOf(item) : IsUpright(item) ? 3 : IsTall(item) ? 2 : 1;

        /// <summary>The Li-Eat Snack Bar (3x1) in the Display Box (owner, 2026-12-05): it stands upright, as the window
        /// holds it turned (1x3): half a column wide and three rows deep, so two share a column and the box shows eight.</summary>
        /// <summary>Instant Ramen in the Pantry Crate: a bowl one and a half columns wide, from the left (column 0 and the
        /// left half of column 1) or from the right (column 2 and the right half of column 1), as the window holds two
        /// side by side.</summary>
        private bool IsBowl(GameItem item) => shingle > 0 && stackCols == 3 && (item.identifier == "cup_noodle" || BaseSize(item) == (3, 2));

        private bool IsUpright(GameItem item) => shingle > 0 && depthOf == null
            && (item.identifier == "li_eat_snackbar" || BaseSize(item) == (3, 1) || BaseSize(item) == (1, 3));   // any 3x1 item

        private int Full => (1 << parts) - 1;

        /// <summary>Fill index of the other compartment in the same column (front and back).</summary>
        private int Partner(int n)
        {
            int c = order[Clamp(n, 0, order.Length - 1)];
            return Array.IndexOf(order, c % 2 == 1 ? c + 1 : c - 1);
        }

        /// <summary>The second compartment an item takes besides its own (-1: none; past the end: no room).</summary>
        private bool Free(int[] taken, GameItem item, int n, int need)
        {
            if (n < 0 || n >= taken.Length) return false;
            bool bowl = IsBowl(item);
            if (bowl && n % stackCols == 1) return false;              // a bowl starts at the left or the right column
            for (int k = 0; k < Steps(item); k++)                      // its place and the steps behind it, same share
            {
                int m = n + k * stackCols;
                if (m >= taken.Length || (taken[m] & need) != 0) return false;
                if (bowl && (taken[BowlHalf(m).cell] & BowlHalf(m).bit) != 0) return false;
            }
            if (IsDouble(item)) return taken[Partner(n)] == 0;
            return true;
        }

        /// <summary>The half of the middle column a bowl at this place takes: the left half from the left, the right from the right.</summary>
        private (int cell, int bit) BowlHalf(int m) => m % stackCols == 0 ? (m + 1, 1) : (m - 1, 2);

        private void Take(int[] taken, GameItem item, int n, int need)
        {
            for (int k = 0; k < Steps(item); k++)
            {
                int m = n + k * stackCols;
                taken[m] |= need;
                if (IsBowl(item)) taken[BowlHalf(m).cell] |= BowlHalf(m).bit;
            }
            if (IsDouble(item)) taken[Partner(n)] = Full;
        }

        private int Need(GameItem item, int part) => IsPart(item) ? 1 << part : Full;

        /// <summary>
        /// Place (fill index, part) of every item. Kept places are reused; new items take the first free place in fill
        /// order (a small item first fills a free share of a part-used compartment; a 2 l bottle needs a free column).
        /// Only if something does not fit everything is placed anew, whole columns first: the window's space matches
        /// the picture's, so placed that way everything fits.
        /// </summary>
        private List<(GameItem item, int n, int part)> Places(List<GameItem> items, bool anew = false)
        {
            int count = order.Length;
            var result = new List<(GameItem, int, int)>();
            var taken = new int[count];              // per compartment: bit per share (halves or quarters), Full = whole
            var open = new List<GameItem>();
            foreach (var item in items)
            {
                int n = -1, part = 0;
                if (item.IsTag(PlaceTag))
                {
                    int v = item.GetTagReadonly(PlaceTag).GetInt();
                    n = v / parts; part = v % parts;
                }
                int need = Need(item, part);
                if (Free(taken, item, n, need)) { Take(taken, item, n, need); result.Add((item, n, part)); }
                else open.Add(item);
            }
            // Whole columns first (2 l bottles), then the deepest stacked items, else window order.
            var ordered = open.FindAll(i => IsDouble(i));
            var rest = open.FindAll(i => !IsDouble(i));
            for (int steps = shingle; steps >= 1; steps--)                 // deepest first, bowls first among equals
            {
                ordered.AddRange(rest.FindAll(i => IsBowl(i) && Math.Max(1, Math.Min(shingle, Steps(i))) == steps));
                ordered.AddRange(rest.FindAll(i => !IsBowl(i) && Math.Max(1, Math.Min(shingle, Steps(i))) == steps));
            }
            if (shingle <= 0) ordered.AddRange(rest);
            foreach (var item in ordered)
            {
                int n = -1, part = 0;
                if (IsDouble(item))
                {
                    for (int k = 0; k < count && n < 0; k++)
                        if (Free(taken, item, k, Full)) n = k;
                }
                else if (IsPart(item))
                {
                    for (int k = 0; k < count && n < 0; k++)       // a part-used compartment first
                        if (taken[k] != 0 && taken[k] != Full)
                            for (int p = 0; p < parts && n < 0; p++)
                                if (Free(taken, item, k, 1 << p)) { n = k; part = p; }
                    for (int k = 0; k < count && n < 0; k++)
                        if (taken[k] == 0 && Free(taken, item, k, 1)) n = k;
                }
                else
                    for (int k = 0; k < count && n < 0; k++)
                        if (Free(taken, item, k, Full)) n = k;
                if (n < 0)
                {
                    if (anew) continue;                             // already placed anew: no room in the picture
                    foreach (var it in items) Unplace(it);
                    return Places(items, true);                     // tags cleared: placed anew, in window order
                }
                Take(taken, item, n, Need(item, part));
                item.ModifyTag(PlaceTag, t => t.Enable().SetInt(n * parts + part), true);
                result.Add((item, n, part));
            }
            return result;
        }

        /// <summary>Cans: one per compartment, three rows of four from the front row back (Slot), at native size, centred
        /// in the compartment; an item shorter than the tallest vanilla can sits half the difference lower, so it does not
        /// float. A lying (2x1) item is stood up.</summary>
        private static List<SpriteComposer.Placed> LayoutCans(Crates c, List<GameItem> items)
        {
            var result = new List<SpriteComposer.Placed>();
            foreach (var (item, n, _) in c.Places(items))
            {
                var (col, row) = c.Slot(n);                                 // row 0 = back
                // Every item with its own sprite and layers (liquid, labels), other mods' items too.
                var piece = SpriteComposer.ForItem(item) ?? SpriteComposer.Get("@" + item.identifier);
                if (piece == null) continue;
                if (piece.W > piece.H) piece = SpriteComposer.Turned(piece) ?? piece;   // a lying item stood up
                var (w, h) = SpriteComposer.Size(piece) ?? (CarrierPitch - 2, TallestCan);
                // Rounded down like the art script (Python //).
                int x = CarrierLeft + CarrierPitch * Clamp(col, 0, 3) + (int)Math.Floor((CarrierPitch - w) / 2.0);
                int y = CanRowY[Clamp(row, 0, 2)] + Math.Max(0, TallestCan - h) / 2;
                result.Add(new SpriteComposer.Placed { Piece = piece, X = x, Y = y, Z = row, Layers = item });
            }
            return result;
        }

        /// <summary>The Sorting Pack: three columns, four tiers from the front back (Slot), each item at native size centred
        /// in its column and standing on its tier's floor, so small pills show above the lip and seed packets behind
        /// them peek out at the top.</summary>
        private static List<SpriteComposer.Placed> LayoutSorting(Crates c, List<GameItem> items)
        {
            var result = new List<SpriteComposer.Placed>();
            foreach (var (item, n, _) in c.Places(items))
            {
                var (col, row) = c.Slot(n);                                 // row 0 = back
                var piece = SpriteComposer.ForItem(item) ?? SpriteComposer.Get("@" + item.identifier);
                if (piece == null) continue;
                var (w, h) = SpriteComposer.Size(piece) ?? (SortPitch, 16);
                int x = SortLeft + SortPitch * Clamp(col, 0, 2) + (int)Math.Floor((SortPitch - w) / 2.0);
                int y = SortFloorY[Clamp(row, 0, 3)] - h;
                result.Add(new SpriteComposer.Placed { Piece = piece, X = x, Y = y, Z = row, Layers = item });
            }
            return result;
        }

        // = sorting_pack in art/make_art.py: inside x 3..44 in three 14 px columns, tier floors from the back.
        private const int SortLeft = 3, SortPitch = 14;
        private static readonly int[] SortFloorY = { 16, 19, 22, 25 };

        // Carrier geometry, = can_carrier in art/make_art.py (owner, 2026-12-05: no dividers, grips in the end panels):
        // four 16 px columns from x 8, rows 9 px apart.
        private const int CarrierLeft = 9, CarrierPitch = 15;          // the Display Box's inside, x 9..69
        private static readonly int[] CanRowY = { 0, 9, 18 };             // back, middle, front
        private const int TallestCan = 30;                                // Energy Drink: 14 x 30 px


        /// <summary>
        /// Bottles, for both bottle cases (owner, 2026-12-05: every case takes every bottle): two rows of four in the
        /// vanilla beer case's neck columns (= art/make_art.py BOTTLE_*), at native size, shorter bottles half the
        /// height difference lower.
        ///   - Glass (beer and wine, full or empty): the game's own sprites, wine with its liquid, centred on the column.
        ///   - Plastic water bottles: drawn with their current liquid (the game's own layers); two 250 ml bottles share
        ///     a compartment, staggered; a 2 l bottle or a Nudka takes a whole column, spread evenly between the side walls and
        ///     staggered back/front (= art/make_art.py water_pos, large_pos).
        /// </summary>
        private static readonly int[] BottleX = { 10, 25, 40, 54 };
        private const int BottleBackY = 0, BottleFrontY = 9, TallestBottle = 60, TallestWater = 59;
        private const int InsideLeft = 10, InsideRight = 69;            // inside of the side walls (front layer x 7-9, 70-72)
        private static readonly (int dx, int dy)[] SmallPair = { (-2, 0), (3, 7) };

        internal static bool IsGlass(GameItem item) => item.identifier == "empty_beer_bottle" || item.identifier == "wine_bottle"
            || item.IsTag("RED_IMP_BEER_TAG");

        private static List<SpriteComposer.Placed> LayoutBottles(Crates c, List<GameItem> items)
        {
            var result = new List<SpriteComposer.Placed>();
            foreach (var (item, n, half) in c.Places(items))
            {
                var (col, row) = c.Slot(n);
                int x0 = BottleX[Clamp(col, 0, BottleX.Length - 1)];
                if (IsGlass(item))
                {
                    // Its sprite as it looks now (a wine bottle with its liquid layers); other mods' beers with their
                    // own art show as a Red Imp Beer.
                    var glass = SpriteComposer.ForItem(item) ?? SpriteComposer.Get(item.IsTag("RED_IMP_BEER_TAG") ? "@red_beer" : "@" + item.identifier);
                    var (gw, gh) = SpriteComposer.Size(glass) ?? (16, TallestBottle);
                    result.Add(new SpriteComposer.Placed { Piece = glass, X = x0 + (int)Math.Floor((16 - gw) / 2.0),
                        Y = (row == 0 ? BottleBackY : BottleFrontY) + Math.Max(0, TallestBottle - gh) / 2,
                        Layers = item.identifier == "wine_bottle" ? item : null });
                    continue;
                }
                if (c.IsDouble(item)) row = col % 2 == 0 ? 0 : 1;             // 2 l: staggered back/front, so neighbours overlap like a packed crate
                var piece = SpriteComposer.ForItem(item) ?? SpriteComposer.Get("@" + item.identifier);
                if (piece == null) continue;
                if (piece.W > piece.H) piece = SpriteComposer.Turned(piece) ?? piece;   // a lying item stood up
                var (w, h) = SpriteComposer.Size(piece) ?? (14, TallestWater);
                var (dx, dy) = IsHalf(item) ? SmallPair[half] : (0, 0);
                int x = x0 + (int)Math.Floor((16 - w) / 2.0) + dx;
                if (c.IsDouble(item))                                       // 2 l: spread evenly between the side walls
                    x = InsideLeft + (int)Math.Round(Clamp(col, 0, 3) * Math.Max(0, InsideRight - InsideLeft + 1 - w) / 3.0);
                int y = (row == 0 ? BottleBackY : BottleFrontY) + Math.Max(0, TallestWater - h) / 2 + dy;
                result.Add(new SpriteComposer.Placed { Piece = piece, X = x, Y = y, Layers = item });   // with its liquid
            }
            return result;
        }

        /// <summary>
        /// The food boxes (owner, 2026-12-05): the items' own sprites (bars from their mod, see SpriteComposer.ForItem) at
        /// full size, lying in two 30 px columns of six rows, stacked back to front 5 px per row (= art/make_art.py
        /// food_box). A bar takes one row; a 2x2 item takes two, as it comes (not turned), as deep as
        /// two bars; two small rations share the two rows, one behind the other; Li-Eat Snack Bars stand upright, two
        /// side by side in a column, three rows deep, the back ones 8 px higher. Pieces are centred in their column.
        /// </summary>
        private const int FoodLeft = 9, FoodPitch = 31, FoodLaneW = 30, FoodTop = 2, FoodStep = 5, UprightBlock = 8;

        private static List<SpriteComposer.Placed> LayoutFood(Crates c, List<GameItem> items)
        {
            var result = new List<SpriteComposer.Placed>();
            foreach (var (item, n, half) in c.Places(items))
            {
                var (col, row) = c.Slot(n);                     // a ration's front row; it lies on this one and the one behind
                var own = SpriteComposer.ForItem(item) ?? SpriteComposer.Get("@" + item.identifier);
                if (own == null) continue;
                // By the item's cells, not its art: a 1x2 item lies down, a 2x2 one keeps its orientation (owner,
                // 2026-12-05), a 1x3 or 3x1 one stands up.
                bool upright = c.IsUpright(item);
                var (bw, bh) = BaseSize(item);
                var piece = upright ? (own.W > own.H ? SpriteComposer.Turned(own) : own)
                    : bh > bw ? SpriteComposer.Turned(own) : own;
                // A Flat Tin with its tinted label, items taken for their size with their own layers (turned with the
                // piece, see SpriteComposer.Overlays).
                var layers = item;
                if (piece == null) continue;
                int lane = FoodLeft + FoodPitch * Clamp(col, 0, 1);
                if (upright)
                {
                    int back = Math.Max(0, row - 2), halfW = FoodLaneW / 2;
                    result.Add(new SpriteComposer.Placed { Piece = piece,
                        X = lane + (half == 0 ? 0 : halfW) + Math.Max(0, (halfW - piece.W) / 2),
                        Y = FoodTop + (int)Math.Round(back * UprightBlock / 3.0), Z = back, Layers = layers });
                    continue;
                }
                // Tall: a standard ration from the row behind; small ones, the first in the front row, the second behind it.
                int top = c.Steps(item) > 1 && !(IsHalf(item) && half == 0) ? row - 1 : row;
                result.Add(new SpriteComposer.Placed { Piece = piece,
                    X = lane + Math.Max(0, (FoodLaneW - piece.W) / 2),
                    Y = FoodTop + FoodStep * Math.Max(0, top), Z = top, Layers = layers });
            }
            return result;
        }

        /// <summary>
        /// The Pantry Crate: the items' own sprites, upright, in three 26 px columns 22 px apart (they overlap a little,
        /// packed tight), six steps deep (= art/make_art.py pantry_crate); cartons and Large Tins take three steps, Tins
        /// and Peat two. The steps are spread by the item's height (owner, 2026-12-05): the backmost item starts at the
        /// top, the front one ends on the same line whatever its size, so short ones leave no gap at the front (cartons
        /// 4 px per step, Tins 6). Our Tins with their tinted label.
        /// </summary>
        private const int PantryLeft = 5, PantryRight = 74, PantryPitch = 22, PantryLaneW = 26, PantryTop = 2, PantryBottom = 56;
        private const int BowlDrop = 3;

        private static List<SpriteComposer.Placed> LayoutPantry(Crates c, List<GameItem> items)
        {
            var result = new List<SpriteComposer.Placed>();
            foreach (var (item, n, _) in c.Places(items))
            {
                var (col, row) = c.Slot(n);                         // its front step
                var piece = SpriteComposer.ForItem(item) ?? SpriteComposer.Get("@" + item.identifier);
                if (piece == null) continue;
                int steps = c.Steps(item), back = Math.Max(0, row - (steps - 1));
                int spread = Math.Max(0, PantryBottom - piece.H - PantryTop);       // from the back to the front place
                int x = PantryLeft + PantryPitch * Clamp(col, 0, 2) + (int)Math.Floor((PantryLaneW - piece.W) / 2.0);
                int y = PantryTop + (int)Math.Round(back * spread / (double)Math.Max(1, c.shingle - steps));
                if (c.IsBowl(item))                                     // against its side wall; the right bowl 3 px lower
                {
                    x = col == 0 ? PantryLeft : PantryRight + 1 - piece.W;
                    if (col != 0) y += BowlDrop;
                }
                result.Add(new SpriteComposer.Placed { Piece = piece, X = x, Y = y, Z = row,
                    Layers = item });
            }
            return result;
        }

        /// <summary>The overlays showing what is in the crate (null when empty). `leaving`: an item the remove callback
        /// still lists, which must not be drawn.</summary>
        private List<ItemSpriteModifier> Overlays(GameInventory inv, GameItem leaving)
        {
            var items = new List<GameItem>();
            foreach (var child in inv.childItems)
                if (child != null && child != leaving) items.Add(child);
            var pieces = layout(this, items);
            if (pieces.Count == 0) return null;
            // Back row first, then left to right.
            pieces.Sort((a, b) => a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            return SpriteComposer.Overlays(pieces, SpriteComposer.Get(Id + "Front"));
        }

        /// <summary>What the overlays show, to redraw only when it changed (water bottles: their sprite and liquid).</summary>
        private static string Signature(List<ItemSpriteModifier> mods)
        {
            if (mods == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var m in mods)
                sb.Append(m.sprite != null ? m.sprite.GetInstanceID() : 0).Append(',').Append(m.position.x).Append(',')
                  .Append(m.position.y).Append(',').Append(m.color).Append(';');
            return sb.ToString();
        }

        /// <summary>Every case takes its contents' item types (owner, 2026-12-05: the food boxes first, then all cases),
        /// the way the game's ammo box takes its rounds' (GameItem.TransferGameItemTypeFrom): all of them, for a mix, on
        /// top of the case's own (household good).</summary>
        private void InheritTypes(GameItem crate, GameInventory inv, GameItem leaving)
        {
            var types = new List<string>(itemTypes);
            foreach (var child in inv.childItems)
                if (child != null && child != leaving)
                    foreach (var t in child.GetGameItemType())
                        if (!types.Contains(t)) types.Add(t);
            crate.RemoveAllGameItemType();
            foreach (var t in types) crate.SetGameItemType(t);
        }

        // ---------------------------------------------------------------- item

        public GameItem Create()
        {
            if (!measured)
            {
                cell = MeasureVanilla(probeId, fallbackW, fallbackH);
                measured = true;
                UnityEngine.Debug.Log("[SchlichtSoehne] " + Id + ": '" + probeId + "' is " + cell.w + "x" + cell.h
                    + " cells, window " + GridW + "x" + GridH);
            }

            var (window, inv) = DirectoryUtils.CreateInventoryWindow(GridW, GridH);
            var crate = ItemDirectory.CreateEmptyItem(Id)       // id first: container setup reads it
                .SetContentWindow(window)
                .SetSpriteAndShapeFromMod(SchlichtMod.ModId, Id);
            // A fixed footprint: the full sprite size. Mod sprites get their shape from each cell's centre pixel, and the
            // Deposit Crate's top row is empty above the rim (the vanilla case averages over the cell, so it stays 5x4).
            var size = SpriteSize();
            if (size.w > 0 && size.h > 0) crate.SetShape(new GridShapeBuilder(size.w, size.h).SetDataFill(1));
            // Looks of one case (Display Box, Pantry Crate, Can Carrier, Bottle Case; owner, 2026-12-05) share name and
            // description; each has its own flavour text.
            crate.name = L((sharedText ?? textPrefix) + "Name");
            crate.shortDescription = L((sharedText ?? textPrefix) + "Desc");
            crate.flavorText = L(textPrefix + "Flavor");
            crate.unitValue = CrateValue;
            foreach (var t in itemTypes) crate.SetGameItemType(t);
            crate.EnableTag("PRE_CONTAINER_TAG");
            // Sounds: the carrier and the ration box are cardboard; the Deposit and Water Bottle Cases sound like the vanilla
            // beer case, which sets no sound of its own (owner, 2026-12-03).
            if (this != BottleCrate && this != WaterCrate) AudioHelper.InitCartonBox(crate);

            inv.mayInventoryAddItemFunc = (item, _) => Accepts(item);

            // The contents as the game's own sprite overlays (see SpriteComposer). The game asks for them whenever it
            // draws the crate; they are computed on content changes and handed out from here.
            List<ItemSpriteModifier> overlays = null;
            string shown = "";
            crate.getItemSpriteModifierForItemFunc = _ => overlays;

            // `leaving`: the remove callback may run while the item is still listed; it must not be drawn.
            void Refresh(GameItem leaving)
            {
                if (inheritTypes) InheritTypes(crate, inv, leaving);
                try { overlays = Overlays(inv, leaving); }
                catch (Exception e) { overlays = null; UnityEngine.Debug.LogWarning("[SchlichtSoehne] crate overlays failed: " + e.Message); }
                shown = Signature(overlays);
                // Redrawn right away, the way the game refreshes a water bottle's liquid (SpriteHelper.UpdateWaterContainerSprite).
                if (crate is GameItemElement element) element.HandleInnateModSprite();
            }
            inv.onSlotAddItemEndFunc += (item, parent, slot) => Refresh(null);
            if (this == WaterCrate || this == BottleCrate)
                // A bottle's liquid can change while it stays in the crate (pouring): redraw when the picture changed.
                crate.onOneSecondItemFunc += (i, parent, slot) =>
                {
                    try { if (Signature(Overlays(inv, null)) != shown) Refresh(null); }
                    catch (Exception) { }
                };
            inv.onSlotRemoveItemEndFunc += (item, parent, slot) =>
            {
                Unplace(item);                                 // its compartment is free again; elsewhere it is unplaced
                Refresh(item);
            };
            crate.onLoaded += loaded =>
            {
                // Development saves from before 0.2 kept a composed sprite key ("crate~pieces"): back to the plain crate.
                if (loaded.spritePath != null && loaded.spritePath.IndexOf('~') >= 0) loaded.SetSprite(SchlichtMod.ModId, Id);
                Refresh(null);
            };
            return crate;
        }

        /// <summary>The case's footprint in cells: its sprite's size (0, 0 if not loaded).</summary>
        private (int w, int h) SpriteSize() =>
            SpriteComposer.ModSprites != null && SpriteComposer.ModSprites.TryGetValue(Id, out var baseSprite)
                ? ((int)baseSprite.rect.width / 16, (int)baseSprite.rect.height / 16) : (0, 0);
    }
}
