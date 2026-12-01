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
        public static readonly Crates DrinkCrate = new Crates(
            id: "schlichtDrinkCrate", textPrefix: "drinkCrate",
            probeId: "soda_red", fallbackW: 1, fallbackH: 2, columns: 4, rows: 2,    // 8 cans, item 4x3 cells (sprite 64x48)
            acceptedIds: new[] { "soda_red", "energy_drink" },
            // Other mods' cans: vanilla gives every aluminium can AudioHelper.InitAluminumCan, which sets this sound.
            acceptExtra: item => item.soundSelect == "soda_open",
            itemTypes: new[] { "TREAT", "BREVAGE" },
            layout: LayoutCans);

        public static readonly Crates RationBox = new Crates(
            id: "schlichtRationBox", textPrefix: "rationBox",
            probeId: "water_ration", fallbackW: 2, fallbackH: 2, columns: 4, rows: 2,  // 8 standard, item 4x3 cells (64x48)
            acceptedIds: new[] { "water_ration", "water_ration_small" },
            acceptExtra: null,
            itemTypes: new[] { "WATER_RATION" },
            layout: LayoutPouches);

        public static readonly Crates BottleCrate = new Crates(
            id: "schlichtBottleCrate", textPrefix: "bottleCrate",
            // Like the Red Imp beer case: 8 bottles (1x4 cells each) side by side, window 8x4, item 5x4 cells (80x64).
            probeId: "empty_beer_bottle", fallbackW: 1, fallbackH: 4, columns: 8, rows: 1,
            acceptedIds: new[] { "empty_beer_bottle" },
            acceptExtra: IsEmptyWineBottle,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutBottles);

        public static readonly Crates WaterCrate = new Crates(
            id: "schlichtWaterCrate", textPrefix: "waterCrate",
            // Same size as the Deposit Crate: 8 x 750 ml or 450 ml, or 16 x 250 ml, full or empty.
            probeId: "bottled_water", fallbackW: 1, fallbackH: 4, columns: 8, rows: 1,
            acceptedIds: new[] { "bottled_water", "small_bottled_water", "mini_bottle" },
            acceptExtra: null,
            itemTypes: new[] { "HOUSEHOLD_GOOD" },
            layout: LayoutWater);

        /// <summary>A wine bottle with no liquid in it and nothing in its ingredient slots. Reads the liquid tags with
        /// long-standing calls (GetTagReadonly().GetInt(), not ReadTagInt: older game builds).</summary>
        private static bool IsEmptyWineBottle(GameItem item)
        {
            if (item.identifier != "wine_bottle") return false;
            foreach (var liquid in Liquid.Liquids)
                if (item.IsTag(liquid.currentPart) && item.GetTagReadonly(liquid.currentPart).GetInt() > 0) return false;
            var inside = item.FindAllChildItems();
            return inside == null || inside.Count == 0;
        }

        /// <summary>Cheap, like the beer case's empty value: the crate is packaging, the contents carry the value.</summary>
        private const long CrateValue = 4L;

        public readonly string Id;
        private readonly string textPrefix, probeId;
        private readonly int fallbackW, fallbackH, columns, rows;
        private readonly HashSet<string> acceptedIds;
        private readonly Func<GameItem, bool> acceptExtra;
        private readonly string[] itemTypes;
        private readonly Func<Crates, List<GameItem>, List<(string piece, int x, int y)>> layout;
        private (int w, int h) cell;
        private bool measured;

        private Crates(string id, string textPrefix, string probeId, int fallbackW, int fallbackH, int columns, int rows,
            string[] acceptedIds, Func<GameItem, bool> acceptExtra, string[] itemTypes,
            Func<Crates, List<GameItem>, List<(string piece, int x, int y)>> layout)
        {
            Id = id; this.textPrefix = textPrefix; this.probeId = probeId;
            this.fallbackW = fallbackW; this.fallbackH = fallbackH; this.columns = columns; this.rows = rows;
            this.acceptedIds = new HashSet<string>(acceptedIds);
            this.acceptExtra = acceptExtra; this.itemTypes = itemTypes; this.layout = layout;
        }

        private int GridW => cell.w * columns;
        private int GridH => cell.h * rows;

        private bool Accepts(GameItem item)
        {
            if (item == null || !GeneralHelper.IsItemOwned(item)) return false;   // owned only, like the beer case
            if (item.identifier != null && acceptedIds.Contains(item.identifier)) return true;
            return acceptExtra != null && acceptExtra(item);
        }

        // ---------------------------------------------------------------- contents -> sprite pieces

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>
        /// The 8 compartments are numbered 1 to 8 (odd: front row, even: back row, left to right) and filled in the
        /// order of FillOrder, which spreads the contents over both rows and both ends; the first item always lands
        /// in the front where it can be seen. Returns (column, row) with row 0 = back.
        /// </summary>
        private static (int col, int row) Slot(int n)
        {
            int compartment = FillOrder[Clamp(n, 0, FillOrder.Length - 1)];
            return ((compartment - 1) / 2, compartment % 2 == 1 ? 1 : 0);
        }

        private static readonly int[] FillOrder = { 1, 8, 4, 3, 6, 5, 7, 2 };

        /// <summary>
        /// Tag on a packed item holding its place in the picture: fill index * 2 + half (half: 0 left, 1 right; only
        /// small rations use the right half). Items keep their place while they stay in the crate (also across saves),
        /// so adding or taking out one item never moves the others. Cleared when the item leaves the crate.
        /// </summary>
        private const string PlaceTag = "schlichtPlace";

        private static bool IsHalf(GameItem item) => item.identifier == "water_ration_small" || item.identifier == "mini_bottle";

        /// <summary>
        /// Place (fill index, half) of every item. Kept places are reused; new items take the first free place in fill
        /// order (a small ration first fills the free half of a half-used compartment). Only if something does not fit
        /// (all compartments half-used and a standard ration comes in) everything is placed anew.
        /// </summary>
        private static List<(GameItem item, int n, int half)> Places(List<GameItem> items, bool anew = false)
        {
            int count = FillOrder.Length;
            var result = new List<(GameItem, int, int)>();
            var taken = new int[count];              // per compartment: 0 free, 1 left half, 2 right half, 3 full
            var open = new List<GameItem>();
            foreach (var item in items)
            {
                int n = -1, half = 0;
                if (item.IsTag(PlaceTag))
                {
                    int v = item.GetTagReadonly(PlaceTag).GetInt();
                    n = v >> 1; half = v & 1;
                }
                int need = !IsHalf(item) ? 3 : half == 0 ? 1 : 2;
                if (n >= 0 && n < count && (taken[n] & need) == 0) { taken[n] |= need; result.Add((item, n, half)); }
                else open.Add(item);
            }
            foreach (var item in open)
            {
                int n = -1, half = 0;
                if (IsHalf(item))
                {
                    for (int k = 0; k < count && n < 0; k++)       // pair up with a half-used compartment first
                        if (taken[k] == 1 || taken[k] == 2) { n = k; half = taken[k] == 1 ? 1 : 0; }
                    for (int k = 0; k < count && n < 0; k++)
                        if (taken[k] == 0) n = k;
                }
                else
                    for (int k = 0; k < count && n < 0; k++)
                        if (taken[k] == 0) n = k;
                if (n < 0)
                {
                    if (anew) continue;                             // already placed anew: no room in the picture
                    foreach (var it in items) it.DisableTag(PlaceTag, true);
                    return Places(items, true);                     // tags cleared: placed anew, in window order
                }
                taken[n] |= !IsHalf(item) ? 3 : half == 0 ? 1 : 2;
                item.ModifyTag(PlaceTag, t => t.Enable().SetInt(n * 2 + half), true);
                result.Add((item, n, half));
            }
            return result;
        }

        /// <summary>Cans: one per compartment, in fill order. The pieces are the game's own can sprites at native size
        /// (about a compartment wide), centred in the compartment; a can shorter than the tallest vanilla one sits half
        /// the difference lower, so it does not float. Other mods' cans show as an aluminium Red Soda.</summary>
        private static List<(string piece, int x, int y)> LayoutCans(Crates c, List<GameItem> items)
        {
            var result = new List<(string, int, int)>();
            foreach (var (item, n, _) in Places(items))
            {
                var (col, row) = Slot(n);
                string piece = item.identifier == "soda_red" || item.identifier == "energy_drink"
                    ? "@" + item.identifier : "@soda_red#alu";
                var (w, h) = SpriteComposer.PieceSize(piece) ?? (CompartmentPitch - 1, TallestCan);
                // Rounded down like the art script (Python //): a 14 px can in the 13 px compartment starts 1 px left.
                int x = FirstDivider + 1 + CompartmentPitch * col + (int)Math.Floor((CompartmentPitch - 1 - w) / 2.0);
                int y = (row == 0 ? CanBackY : CanFrontY) + Math.Max(0, TallestCan - h) / 2;
                result.Add((piece, x, y));
            }
            return result;
        }

        // Carrier geometry, = CARRIERS[8] in art/make_art.py: compartment walls at FirstDivider + k * CompartmentPitch.
        private const int FirstDivider = 4, CompartmentPitch = 14;
        private const int CanBackY = 2, CanFrontY = 16;                   // back row above the divider, front row in front of it
        private const int TallestCan = 30;                                // Energy Drink: 14 x 30 px

        /// <summary>The carrier's divider with the handle tab and grip hole: drawn after the back row, before the front row.</summary>
        private const string CarrierMid = "schlichtDrinkCrateMid";

        /// <summary>Rations: compartments in fill order (= art/make_art.py POUCH_*). A standard ration fills one;
        /// small ones go two to a compartment, left and right.</summary>
        private const int PouchFirst = 4, PouchPitch = 14, PouchBackY = 5, PouchFrontY = 19, SmallOffset = 7;

        private static List<(string piece, int x, int y)> LayoutPouches(Crates c, List<GameItem> items)
        {
            var result = new List<(string, int, int)>();
            foreach (var (item, n, half) in Places(items))
            {
                var (col, row) = Slot(n);
                int x = PouchFirst + 1 + PouchPitch * col, y = row == 0 ? PouchBackY : PouchFrontY;
                if (IsHalf(item)) result.Add(("schlichtPouchSmall", x + SmallOffset * half, y));
                else result.Add(("schlichtPouch", x, y));
            }
            return result;
        }

        /// <summary>Bottles: two rows of four in the vanilla beer case's neck columns (= art/make_art.py BOTTLE_*), the
        /// game's own bottle sprites at native size, shorter bottles half the height difference lower.</summary>
        private static readonly int[] BottleX = { 10, 25, 40, 54 };
        private const int BottleBackY = 0, BottleFrontY = 9, TallestBottle = 60;

        private static List<(string piece, int x, int y)> LayoutBottles(Crates c, List<GameItem> items)
        {
            var result = new List<(string, int, int)>();
            foreach (var (item, n, _) in Places(items))
            {
                var (col, row) = Slot(n);
                string piece = item.identifier == "wine_bottle" ? "@wine_bottle" : "@empty_beer_bottle";
                var (w, h) = SpriteComposer.PieceSize(piece) ?? (16, TallestBottle);
                int x = BottleX[Clamp(col, 0, BottleX.Length - 1)] + (int)Math.Floor((16 - w) / 2.0);
                int y = (row == 0 ? BottleBackY : BottleFrontY) + Math.Max(0, TallestBottle - h) / 2;
                result.Add((piece, x, y));
            }
            return result;
        }

        /// <summary>Water bottles: like the Deposit Crate's bottles, each drawn with its current liquid (the game's own
        /// layers); two 250 ml bottles share a compartment, staggered (= art/make_art.py water_pos).</summary>
        private const int TallestWater = 59;
        private static readonly (int dx, int dy)[] SmallPair = { (-2, 0), (3, 7) };

        private static List<(string piece, int x, int y)> LayoutWater(Crates c, List<GameItem> items)
        {
            var result = new List<(string, int, int)>();
            foreach (var (item, n, half) in Places(items))
            {
                var (col, row) = Slot(n);
                string piece = SpriteComposer.LayeredName(item);
                var (w, h) = SpriteComposer.PieceSize(piece) ?? (14, TallestWater);
                var (dx, dy) = IsHalf(item) ? SmallPair[half] : (0, 0);
                int x = BottleX[Clamp(col, 0, BottleX.Length - 1)] + (int)Math.Floor((16 - w) / 2.0) + dx;
                int y = (row == 0 ? BottleBackY : BottleFrontY) + Math.Max(0, TallestWater - h) / 2 + dy;
                result.Add((piece, x, y));
            }
            return result;
        }

        private string SpriteKey(GameInventory inv, GameItem leaving)
        {
            var items = new List<GameItem>();
            foreach (var child in inv.childItems)
                if (child != null && child != leaving) items.Add(child);
            var pieces = layout(this, items);
            if (pieces.Count == 0) return Id;
            // Back row first, then left to right; the carrier's handle layer goes between its rows.
            pieces.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            if (this == DrinkCrate)
            {
                int front = pieces.FindIndex(p => p.y >= CanFrontY);
                pieces.Insert(front < 0 ? pieces.Count : front, (CarrierMid, 0, 0));
            }
            return SpriteComposer.Key(Id, pieces);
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
            var size = SpriteComposer.ModSprites != null && SpriteComposer.ModSprites.TryGetValue(Id, out var baseSprite)
                ? ((int)baseSprite.rect.width / 16, (int)baseSprite.rect.height / 16) : (0, 0);
            if (size.Item1 > 0 && size.Item2 > 0) crate.SetShape(new GridShapeBuilder(size.Item1, size.Item2).SetDataFill(1));
            crate.name = L(textPrefix + "Name");
            crate.shortDescription = L(textPrefix + "Desc");
            crate.flavorText = L(textPrefix + "Flavor");
            crate.unitValue = CrateValue;
            foreach (var t in itemTypes) crate.SetGameItemType(t);
            crate.EnableTag("PRE_CONTAINER_TAG");
            AudioHelper.InitCartonBox(crate);

            inv.mayInventoryAddItemFunc = (item, _) => Accepts(item);

            // `leaving`: the remove callback may run while the item is still listed; it must not be drawn.
            void Refresh(GameItem leaving)
            {
                string key = SpriteKey(inv, leaving);
                if (!SpriteComposer.Ensure(key)) key = Id;      // composing failed: show the empty crate
                // The picture only, redrawn right away (the game's own call for this: lamps, hoppers). SetSprite alone
                // just marks it changed and waits for the next redraw, which only came when the crate was moved.
                // The footprint stays as set above.
                try { crate.SetSpriteQuick(SchlichtMod.ModId, key); }
                catch (Exception) { crate.SetSprite(SchlichtMod.ModId, key); }   // no on-screen element yet
            }
            inv.onSlotAddItemEndFunc += (item, parent, slot) => Refresh(null);
            if (this == WaterCrate)
                // A bottle's liquid can change while it stays in the crate (pouring): redraw when the picture changed.
                crate.onOneSecondItemFunc += (i, parent, slot) =>
                {
                    string key = SpriteKey(inv, null);
                    if (key != crate.spritePath) Refresh(null);
                };
            inv.onSlotRemoveItemEndFunc += (item, parent, slot) =>
            {
                item?.DisableTag(PlaceTag, true);              // its compartment is free again; elsewhere it is unplaced
                Refresh(item);
            };
            return crate;
        }
    }
}
