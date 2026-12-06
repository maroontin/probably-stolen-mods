using System;
using System.Collections.Generic;
using UnityEngine;

namespace SchlichtSoehne
{
    /// <summary>
    /// The crates' contents as the game's own sprite overlays (owner, 2026-12-01: vanilla first). A crate keeps its
    /// plain sprite; GameItem.getItemSpriteModifierForItemFunc hands the game a list of ItemSpriteModifiers (sprite,
    /// position from the item's top-left in pixels with y pointing up, priority, tint), which the game draws on top in
    /// priority order: the same system that draws the liquid in water bottles (WaterHelper.InitLiquidContainerItem).
    /// Nothing is composed into new textures and nothing extra is saved.
    ///
    /// Pieces: this mod's own sprites by name, "@itemId" (a vanilla item's own atlas sprite, placed by its solid
    /// pixels) or "@itemId#alu" (the same, recoloured to plain aluminium: the only piece built as a new texture, once).
    /// A bottle is drawn with its current sprite and its own overlays (its liquid), shifted to its place in the crate.
    /// </summary>
    internal static class SpriteComposer
    {
        private const string VanillaPrefix = "@";
        private const string AluSuffix = "#alu";

        private static LoadedMod mod;
        private static LoadedMod Mod => mod ?? (mod = ModLoader.Mods.Find(m => m.Manifest.ID == SchlichtMod.ModId));

        public static Dictionary<string, Sprite> ModSprites => Mod?.Sprites;

        /// <summary>A sprite and the box of its solid pixels (x0, top: offset of that box from the sprite's top-left).
        /// Layouts place the solid box; the overlay is shifted back by the offset.</summary>
        internal sealed class Piece
        {
            public Sprite Sprite;
            public int X0, Top, W, H;
        }

        /// <summary>One piece at its place: top-left of its solid box, counted from the crate's top-left (y down).
        /// `Layers`: an item whose own overlays (a bottle's liquid) are drawn with it.</summary>
        internal struct Placed
        {
            public Piece Piece;
            public int X, Y;
            public GameItem Layers;
            /// <summary>Depth: lower is drawn first (further back). Crates that stack items in rows set the row; the rest
            /// leave 0 and are drawn by Y, then X.</summary>
            public int Z;
        }

        // ---------------------------------------------------------------- pieces

        private static readonly Dictionary<string, Piece> byName = new Dictionary<string, Piece>();
        private static readonly Dictionary<Sprite, Piece> bySprite = new Dictionary<Sprite, Piece>();

        /// <summary>A piece by name (see the class summary); null if it cannot be built (logged once).</summary>
        public static Piece Get(string name)
        {
            if (name == null) return null;
            if (byName.TryGetValue(name, out var cached)) return cached;
            Piece result = null;
            try
            {
                if (name.StartsWith(VanillaPrefix))
                {
                    bool alu = name.EndsWith(AluSuffix);
                    string id = name.Substring(1, name.Length - 1 - (alu ? AluSuffix.Length : 0));
                    var s = VanillaSprite(id);
                    if (s != null) result = alu ? AluminiumPiece(s) : Opaque(s);
                }
                else if (Mod != null && Mod.Sprites.TryGetValue(name, out var own))
                    result = new Piece { Sprite = own, W = (int)own.rect.width, H = (int)own.rect.height };
                if (result == null) Debug.LogWarning("[SchlichtSoehne] no piece '" + name + "'");
            }
            catch (Exception e) { Debug.LogWarning("[SchlichtSoehne] could not build piece '" + name + "': " + e.Message); }
            byName[name] = result;                                       // also remembers failures: logged once
            return result;
        }

        /// <summary>An item as it looks right now (a bottle at its fill level, another mod's bar or cube); null if its
        /// sprite is not available. Other mods' items: the game keeps the mod's id in spriteAtlasPath and the sprite's
        /// name in spritePath (GameItem.SetSpriteAndShapeFromMod), so the sprite comes from that mod's loaded list.</summary>
        public static Piece ForItem(GameItem item)
        {
            if (item == null) return null;
            try
            {
                Sprite s;
                if (item.useSpriteFromMod)
                {
                    var owner = ModLoader.Mods.Find(m => m?.Manifest != null && m.Manifest.ID == item.spriteAtlasPath);
                    if (owner == null || owner.Sprites == null || !owner.Sprites.TryGetValue(item.spritePath ?? "", out s)) return null;
                }
                else s = RenderHandler.TryLoadFromAtlas(item.spriteAtlasPath, item.spritePath);
                return s == null ? null : Opaque(s);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SchlichtSoehne] could not read the sprite of '" + item.identifier + "': " + e.Message);
                return null;
            }
        }

        /// <summary>Size of a piece's solid box, for placing it; null if it cannot be built.</summary>
        public static (int w, int h)? Size(Piece p) => p == null || p.W == 0 ? ((int, int)?)null : (p.W, p.H);

        // ---------------------------------------------------------------- overlays

        /// <summary>The overlays for the placed pieces, drawn in list order (later on top), plus `front` over all.</summary>
        public static List<ItemSpriteModifier> Overlays(List<Placed> placed, Piece front)
        {
            var list = new List<ItemSpriteModifier>();
            if (front?.Sprite == null) return list;
            int bw = (int)front.Sprite.rect.width, bh = (int)front.Sprite.rect.height;   // = the crate's sprite
            int priority = 0;
            foreach (var p in placed)
            {
                if (p.Piece?.Sprite == null) continue;
                var at = new Vector2(p.X - p.Piece.X0, -(p.Y - p.Piece.Top));
                Add(list, p.Piece.Sprite, at, 0, false, priority++, false, Color.white, bw, bh);
                if (p.Layers == null) continue;
                bool isTurned = turnedFrom.TryGetValue(p.Piece.Sprite, out int srcW);       // the item's own sprite width
                List<ItemSpriteModifier> own = null;
                try { own = p.Layers.getItemSpriteModifierForItemFunc?.Invoke(p.Layers); }
                catch (Exception e) { Debug.LogWarning("[SchlichtSoehne] could not read the layers of '" + p.Layers.identifier + "': " + e.Message); }
                if (own == null) continue;
                foreach (var m in own)                                    // the bottle's liquid, moved with the bottle
                {
                    if (m.sprite == null) continue;
                    var sprite = m.sprite;
                    var pos = m.position;
                    if (isTurned)
                    {
                        // Turned like the piece (a quarter counter-clockwise): a layer at (dx, dt) from the item's top-left,
                        // ow wide, lands at (dt, srcW - dx - ow) in the turned sprite (y down).
                        if (m.orientation % 4 != 0 || m.isFlipped) continue;
                        int ow = (int)sprite.rect.width;
                        sprite = TurnSprite(sprite);
                        if (sprite == null) continue;
                        pos = new Vector2(-m.position.y, -(srcW - m.position.x - ow));
                    }
                    Add(list, sprite, at + pos, m.orientation, m.isFlipped, priority++, m.haveMask, m.color, bw, bh);
                }
            }
            if (list.Count > 0)
                list.Add(new ItemSpriteModifier(front.Sprite, Vector2.zero, 0, false, priority));
            return list;
        }

        /// <summary>
        /// Adds an overlay clipped to the crate's box (bw x bh): overlays are not clipped by the game, and the bottles'
        /// lower ends hang below the crate's edge (the front row is hidden behind the crate's front panel and would
        /// otherwise stick out under it). The clipped sprite is a smaller rect of the same texture, cached.
        /// </summary>
        private static void Add(List<ItemSpriteModifier> list, Sprite s, Vector2 at, int orientation, bool flipped,
            int priority, bool mask, Color color, int bw, int bh)
        {
            if (orientation % 4 == 0 && !flipped)                         // rotated/flipped layers: left as they are
            {
                int x = Mathf.RoundToInt(at.x), top = -Mathf.RoundToInt(at.y);
                int w = (int)s.rect.width, h = (int)s.rect.height;
                int cutL = Math.Max(0, -x), cutT = Math.Max(0, -top);
                int cutR = Math.Max(0, x + w - bw), cutB = Math.Max(0, top + h - bh);
                if (cutL + cutR >= w || cutT + cutB >= h) return;         // wholly outside the crate
                if (cutL + cutT + cutR + cutB > 0)
                {
                    s = Clip(s, cutL, cutT, cutR, cutB);
                    at = new Vector2(x + cutL, -(top + cutT));
                }
            }
            list.Add(new ItemSpriteModifier(s, at, orientation, flipped, priority, mask, color));
        }

        private static readonly Dictionary<(int, int, int, int, int), Sprite> clipped = new Dictionary<(int, int, int, int, int), Sprite>();

        private static Sprite Clip(Sprite s, int l, int t, int r, int b)
        {
            var key = (s.GetInstanceID(), l, t, r, b);
            if (clipped.TryGetValue(key, out var done)) return done;
            var rect = s.rect;                                            // texture rect, y up: the bottom cut raises y
            var cut = new Rect(rect.x + l, rect.y + b, rect.width - l - r, rect.height - t - b);
            var result = Sprite.Create(s.texture, cut, new Vector2(0.5f, 0.5f), s.pixelsPerUnit);
            clipped[key] = result;
            return result;
        }

        // ---------------------------------------------------------------- building pieces

        /// <summary>The atlas sprite of a vanilla item, read from a throwaway instance.</summary>
        private static Sprite VanillaSprite(string id)
        {
            GameItem probe = null;
            try
            {
                probe = DirectoryMaster.Item(id);
                if (probe == null || probe.useSpriteFromMod) return null;
                var s = RenderHandler.TryLoadFromAtlas(probe.spriteAtlasPath, probe.spritePath);
                if (s == null) Debug.LogWarning("[SchlichtSoehne] no sprite for '" + id + "'");
                return s;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SchlichtSoehne] could not read the sprite of '" + id + "': " + e.Message);
                return null;
            }
            finally
            {
                try { probe?.Destroy(); } catch (Exception) { }
            }
        }

        /// <summary>Pixels at or above this alpha count as solid (vanilla sprites carry faint pixels around the item).</summary>
        private const byte Solid = 128;

        /// <summary>The sprite as it is, with the box of its solid pixels (cached per sprite).</summary>
        private static Piece Measure(Sprite s)
        {
            if (bySprite.TryGetValue(s, out var cached)) return cached;
            int sw = (int)s.rect.width, sh = (int)s.rect.height;
            var px = Read(s);
            int x0 = sw, y0 = sh, x1 = -1, y1 = -1;                       // y counted from the bottom, as Unity stores it
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                    if (px[y * sw + x].a >= Solid)
                    {
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
            var p = x1 < 0
                ? new Piece { Sprite = s }
                : new Piece { Sprite = s, X0 = x0, Top = sh - 1 - y1, W = x1 - x0 + 1, H = y1 - y0 + 1 };
            bySprite[s] = p;
            return p;
        }

        private static readonly Dictionary<Sprite, Piece> opaque = new Dictionary<Sprite, Piece>();

        /// <summary>
        /// A vanilla sprite with hard alpha (solid pixels fully opaque, the rest dropped), same size and solid box: the
        /// empty beer bottle's glass is half transparent, so the back row and the crate showed through the front
        /// bottles (the old composer did the same, art/make_art.py `crop`). Kept full size so a water bottle's liquid
        /// layers still line up. A new texture once per sprite (a water bottle has one per fill level).
        /// </summary>
        private static Piece Opaque(Sprite s)
        {
            if (opaque.TryGetValue(s, out var cached)) return cached;
            var m = Measure(s);
            Piece result = m;
            if (m.W > 0)
            {
                int sw = (int)s.rect.width, sh = (int)s.rect.height;
                var px = Read(s);
                bool changed = false;
                for (int i = 0; i < px.Length; i++)
                {
                    var c = px[i];
                    if (c.a == 0 || c.a == 255) continue;
                    px[i] = c.a >= Solid ? new Color32(c.r, c.g, c.b, 255) : new Color32(0, 0, 0, 0);
                    changed = true;
                }
                if (changed)
                    result = new Piece { Sprite = ToSprite(px, sw, sh), X0 = m.X0, Top = m.Top, W = m.W, H = m.H };
            }
            opaque[s] = result;
            return result;
        }

        /// <summary>
        /// The sprite cut to its solid pixels with hard alpha and reddish pixels turned to grey of the same brightness:
        /// the Red Soda as a plain aluminium can. A new texture, built once. No scaling (same rule as art/make_art.py).
        /// </summary>
        private static Piece AluminiumPiece(Sprite s)
        {
            var m = Measure(s);
            if (m.W == 0) return m;
            int sw = (int)s.rect.width, sh = (int)s.rect.height;
            var src = Read(s);
            var dst = new Color32[m.W * m.H];
            int bottom = sh - m.Top - m.H;                                // solid box's lowest row, from the bottom
            for (int y = 0; y < m.H; y++)
                for (int x = 0; x < m.W; x++)
                {
                    var c = src[(bottom + y) * sw + m.X0 + x];
                    if (c.a < Solid) { dst[y * m.W + x] = new Color32(0, 0, 0, 0); continue; }
                    if (c.r > c.g + 24 && c.r > c.b + 16)
                    {
                        int v = Math.Min(220, (c.r * 3 + c.g * 6 + c.b) / 10 + 40);
                        c = new Color32((byte)v, (byte)(v + 4), (byte)(v + 2), 255);
                    }
                    dst[y * m.W + x] = new Color32(c.r, c.g, c.b, 255);
                }
            return new Piece { Sprite = ToSprite(dst, m.W, m.H), W = m.W, H = m.H };
        }

        private static readonly Dictionary<Sprite, Piece> turned = new Dictionary<Sprite, Piece>();
        /// <summary>Turned sprite -> width of the sprite it was turned from (to turn its item's layers the same way).</summary>
        private static readonly Dictionary<Sprite, int> turnedFrom = new Dictionary<Sprite, int>();
        private static readonly Dictionary<Sprite, Sprite> turnedSprites = new Dictionary<Sprite, Sprite>();

        /// <summary>The piece turned a quarter counter-clockwise (its top to the left): the small water ration lying on
        /// its side in the Ration Box. A new texture once per sprite, measured again.</summary>
        public static Piece Turned(Piece p)
        {
            if (p?.Sprite == null) return null;
            if (turned.TryGetValue(p.Sprite, out var cached)) return cached;
            Piece result = null;
            var s = TurnSprite(p.Sprite);
            if (s != null)
            {
                result = Measure(s);
                turnedFrom[s] = (int)p.Sprite.rect.width;
            }
            turned[p.Sprite] = result;
            return result;
        }

        /// <summary>A sprite turned a quarter counter-clockwise, as a new texture (cached); null if it cannot be read.</summary>
        private static Sprite TurnSprite(Sprite sprite)
        {
            if (turnedSprites.TryGetValue(sprite, out var done)) return done;
            Sprite result = null;
            try
            {
                int w = (int)sprite.rect.width, h = (int)sprite.rect.height;
                var src = Read(sprite);
                var dst = new Color32[w * h];                             // h wide, w tall; rows bottom first
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        dst[x * h + (h - 1 - y)] = src[y * w + x];
                result = ToSprite(dst, h, w);
            }
            catch (Exception e) { Debug.LogWarning("[SchlichtSoehne] could not turn a sprite: " + e.Message); }
            turnedSprites[sprite] = result;
            return result;
        }

        internal static Color32[] Read(Sprite s)
        {
            var r = s.rect;
            int w = (int)r.width, h = (int)r.height;
            var cols = s.texture.GetPixels((int)r.x, (int)r.y, w, h);
            var px = new Color32[cols.Length];
            for (int i = 0; i < cols.Length; i++) px[i] = cols[i];
            return px;
        }

        internal static Sprite ToSprite(Color32[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false);
            // Same pivot and pixels-per-unit as the mod loader gives item sprites.
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
