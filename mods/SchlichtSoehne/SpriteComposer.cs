using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace SchlichtSoehne
{
    /// <summary>
    /// Builds item sprites at runtime: a base layer of this mod, pieces drawn on it in the given order, and the base's
    /// "Front" layer on top. Used by the crates to show their real contents.
    ///
    /// Pieces are either this mod's own sprites (by name) or vanilla item sprites, named "@itemId" (the item's sprite
    /// cut to its solid pixels, native size) or "@itemId#alu" (the same, recoloured to plain aluminium). Vanilla art is read from
    /// the game's atlas at runtime, nothing of it is shipped.
    ///
    /// Results are registered in this mod's own sprite table (LoadedMod.Sprites, a public dictionary the game reads for
    /// SetSpriteAndShapeFromMod and for drawing), under a key that fully describes them:
    ///     base~piece,x,y;piece,x,y;...      (x, y: top-left pixel of the piece, from the top-left of the base)
    /// So a key alone is enough to rebuild the sprite: the save file stores an item's sprite key, and after loading the
    /// game asks for it by name before the crate has recomposed anything (see ResolvePatch).
    /// </summary>
    internal static class SpriteComposer
    {
        public const char Separator = '~';
        private const string VanillaPrefix = "@";
        private const string AluSuffix = "#alu";

        /// <summary>Layered vanilla pieces: "@itemId|layer*RRGGBBAA|layer..." draws the item's own sprite with these
        /// layers on top (each tinted by its colour), the way the game draws a filled bottle (its liquid and highlight
        /// as ItemSpriteModifiers). Layers come from this atlas.</summary>
        private const char LayerSeparator = '|';
        private const string LayerAtlas = "Items/water_container3";

        private static LoadedMod mod;
        private static LoadedMod Mod => mod ?? (mod = ModLoader.Mods.Find(m => m.Manifest.ID == SchlichtMod.ModId));

        /// <summary>This mod's sprite table (null before the mod is loaded).</summary>
        public static Dictionary<string, Sprite> ModSprites => Mod?.Sprites;

        /// <summary>Key for `baseName` with `pieces` drawn in the given order. No pieces: the base itself.</summary>
        public static string Key(string baseName, IEnumerable<(string piece, int x, int y)> pieces)
        {
            var parts = pieces.Select(p => p.piece + "," + p.x + "," + p.y).ToList();
            return parts.Count == 0 ? baseName : baseName + Separator + string.Join(";", parts);
        }

        /// <summary>Makes sure the sprite for `key` exists; false if it cannot be built (the caller then keeps the base).</summary>
        public static bool Ensure(string key)
        {
            var m = Mod;
            if (m == null || key == null) return false;
            if (m.Sprites.ContainsKey(key)) return true;
            try
            {
                int sep = key.IndexOf(Separator);
                if (sep < 0) return false;                              // a plain sprite that is missing: nothing to build
                string baseName = key.Substring(0, sep);
                if (!m.Sprites.TryGetValue(baseName, out var baseSprite)) return false;

                int w = (int)baseSprite.rect.width, h = (int)baseSprite.rect.height;
                var px = Read(baseSprite);
                foreach (var part in key.Substring(sep + 1).Split(';'))
                {
                    var f = part.Split(',');
                    if (f.Length != 3) continue;
                    var piece = Piece(m, f[0]);
                    if (piece == null) continue;
                    Blit(px, w, h, piece.Value.px, piece.Value.w, piece.Value.h, int.Parse(f[1]), int.Parse(f[2]));
                }
                if (m.Sprites.TryGetValue(baseName + "Front", out var front))
                    Blit(px, w, h, Read(front), (int)front.rect.width, (int)front.rect.height, 0, 0);

                m.Sprites[key] = ToSprite(px, w, h);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SchlichtSoehne] could not compose sprite '" + key + "': " + e.Message);
                return false;
            }
        }

        // ---------------------------------------------------------------- pieces

        private static readonly Dictionary<string, (Color32[] px, int w, int h)?> pieces = new Dictionary<string, (Color32[], int, int)?>();

        private static (Color32[] px, int w, int h)? Piece(LoadedMod m, string name)
        {
            if (pieces.TryGetValue(name, out var cached)) return cached;
            (Color32[], int, int)? result = null;
            if (name.StartsWith(VanillaPrefix) && name.IndexOf(LayerSeparator) > 0)
                result = Layered(name);
            else if (name.StartsWith(VanillaPrefix))
            {
                bool alu = name.EndsWith(AluSuffix);
                string id = name.Substring(1, name.Length - 1 - (alu ? AluSuffix.Length : 0));
                var s = VanillaSprite(id);
                if (s != null)
                {
                    var (hp, hw, hh) = Crop(Read(s), (int)s.rect.width, (int)s.rect.height);
                    if (alu) Aluminium(hp);
                    result = (hp, hw, hh);
                }
            }
            else if (m.Sprites.TryGetValue(name, out var own))
                result = (Read(own), (int)own.rect.width, (int)own.rect.height);
            pieces[name] = result;                                      // also remembers failures: logged once
            return result;
        }

        /// <summary>A vanilla item's sprite with tinted layers on top (aligned top-left, like the game's modifiers at
        /// position 0,0), then cut to its solid pixels.</summary>
        private static (Color32[] px, int w, int h)? Layered(string name)
        {
            var parts = name.Split(LayerSeparator);
            var baseSprite = VanillaSprite(parts[0].Substring(1));
            if (baseSprite == null) return null;
            int w = (int)baseSprite.rect.width, h = (int)baseSprite.rect.height;
            var px = Read(baseSprite);
            for (int i = 1; i < parts.Length; i++)
            {
                var f = parts[i].Split('*');
                var layer = RenderHandler.TryLoadFromAtlas(LayerAtlas, f[0]);
                if (layer == null) continue;
                Color tint = Color.white;
                if (f.Length > 1) ColorUtility.TryParseHtmlString("#" + f[1], out tint);
                int lw = (int)layer.rect.width, lh = (int)layer.rect.height;
                var lp = Read(layer);
                for (int row = 0; row < lh && row < h; row++)          // top-left aligned: rows counted from the top
                    for (int col = 0; col < lw && col < w; col++)
                    {
                        var c = lp[(lh - 1 - row) * lw + col];
                        if (c.a < Solid) continue;
                        px[(h - 1 - row) * w + col] = new Color32((byte)(c.r * tint.r), (byte)(c.g * tint.g), (byte)(c.b * tint.b), 255);
                    }
            }
            return Crop(px, w, h);
        }

        /// <summary>Piece name for an item drawn with its current sprite modifiers (a bottle with its liquid), or the
        /// plain "@itemId" when it has none (an empty bottle).</summary>
        public static string LayeredName(GameItem item)
        {
            string name = VanillaPrefix + item.identifier;
            List<ItemSpriteModifier> mods = null;
            try { mods = item.getItemSpriteModifierForItemFunc?.Invoke(item); }
            catch (Exception e) { Debug.LogWarning("[SchlichtSoehne] could not read the layers of '" + item.identifier + "': " + e.Message); }
            if (mods == null) return name;
            foreach (var mod in mods)
                if (mod.sprite != null)
                    name += LayerSeparator + mod.sprite.name + "*" + ColorUtility.ToHtmlStringRGBA(mod.color);
            return name;
        }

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

        /// <summary>Pixels at or above this alpha count as solid. Vanilla sprites carry faint near-transparent pixels
        /// around the item; copied as they are, they punched see-through holes into the crate.</summary>
        private const byte Solid = 128;

        /// <summary>
        /// Cuts a sprite down to its solid pixels, native size, hard alpha. No scaling: the vanilla cans are about as
        /// wide as a carrier compartment already (Red Soda 12 px, Energy Drink 14 px), and scaling them down by a
        /// pixel or two dropped whole pixel columns (the lid broke). Same rule as art/make_art.py `crop`.
        /// </summary>
        private static (Color32[] px, int w, int h) Crop(Color32[] src, int sw, int sh)
        {
            int x0 = sw, y0 = sh, x1 = -1, y1 = -1;
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                    if (src[y * sw + x].a >= Solid)
                    {
                        if (x < x0) x0 = x; if (x > x1) x1 = x;
                        if (y < y0) y0 = y; if (y > y1) y1 = y;
                    }
            if (x1 < 0) return (new Color32[0], 0, 0);
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            var dst = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = src[(y0 + y) * sw + x0 + x];
                    dst[y * w + x] = c.a >= Solid ? new Color32(c.r, c.g, c.b, 255) : new Color32(0, 0, 0, 0);
                }
            return (dst, w, h);
        }

        /// <summary>Size of a piece (building it if needed), for placing it; null if it cannot be built.</summary>
        public static (int w, int h)? PieceSize(string name)
        {
            var m = Mod;
            if (m == null) return null;
            try
            {
                var p = Piece(m, name);
                return p == null || p.Value.w == 0 ? ((int, int)?)null : (p.Value.w, p.Value.h);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SchlichtSoehne] could not build piece '" + name + "': " + e.Message);
                return null;
            }
        }

        /// <summary>Reddish pixels become grey of the same brightness: the Red Soda as a plain aluminium can.</summary>
        private static void Aluminium(Color32[] px)
        {
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (c.a == 0 || c.r <= c.g + 24 || c.r <= c.b + 16) continue;
                int v = Math.Min(220, (c.r * 3 + c.g * 6 + c.b) / 10 + 40);
                px[i] = new Color32((byte)v, (byte)(v + 4), (byte)(v + 2), c.a);
            }
        }

        // ---------------------------------------------------------------- pixels

        /// <summary>A sprite's pixels (bottom row first, as Unity stores them). Works for atlas sprites too.</summary>
        internal static Color32[] Read(Sprite s)
        {
            var r = s.rect;
            int w = (int)r.width, h = (int)r.height;
            var cols = s.texture.GetPixels((int)r.x, (int)r.y, w, h);
            var px = new Color32[cols.Length];
            for (int i = 0; i < cols.Length; i++) px[i] = cols[i];
            return px;
        }

        /// <summary>Draws a piece over `dst` with its top-left at (x, y) counted from the top (textures count from the
        /// bottom). Pixel art: solid source pixels cover, everything fainter is skipped.</summary>
        private static void Blit(Color32[] dst, int w, int h, Color32[] src, int pw, int ph, int x, int y)
        {
            for (int row = 0; row < ph; row++)
            {
                int dy = h - 1 - (y + row), sy = ph - 1 - row;
                if (dy < 0 || dy >= h) continue;
                for (int col = 0; col < pw; col++)
                {
                    int dx = x + col;
                    if (dx < 0 || dx >= w) continue;
                    var c = src[sy * pw + col];
                    if (c.a >= Solid) dst[dy * w + dx] = c;
                }
            }
        }

        internal static Sprite ToSprite(Color32[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false);
            // Same pivot and pixels-per-unit as the mod loader gives item sprites.
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Rebuilds a composed sprite on demand when the game draws an item whose sprite key is not built yet (a crate
        /// just restored from a save). Runs before the lookup, so the game finds the sprite and never logs a miss.
        /// </summary>
        [HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.ResolveSpriteByName))]
        internal static class ResolvePatch
        {
            private static void Prefix(GameItemElement __instance, string name)
            {
                if (name == null || name.IndexOf(Separator) < 0) return;
                if (!__instance.useSpriteFromMod || __instance.spriteAtlasPath != SchlichtMod.ModId) return;
                Ensure(name);
            }
        }
    }
}
