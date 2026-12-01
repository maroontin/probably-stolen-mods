using System;
using System.Collections.Generic;
using System.Globalization;
using AdvancedUI.Api;

namespace AdvancedUIBridge
{
    /// <summary>
    /// AdvancedUI support for Dezimal's mods (owner, 2026-12-01). The only mod of the family that references
    /// AdvancedUI (tinyblack.advancedui.prototype, its sole prerequisite); the content mods never do.
    ///
    /// Contract (no assembly references, BCL types only):
    ///   - each content mod exposes `ModHelper.Expose(itsModId, "tooltipRows", Func&lt;GameItem, IList&lt;string[]&gt;&gt;)`;
    ///     a row is { kind, section, text, current, maximum }: kind "text" or "progress", section an AdvancedUI
    ///     content section id (status, attributes, contents, energy, progress, ...), current/maximum invariant
    ///     numbers (progress only). Null or an empty list: nothing for this item.
    ///   - this mod exposes `ModHelper.Expose("dezimalAdvancedUI", "active", Func&lt;bool&gt;)`. While it answers true
    ///     the content mods leave out their own plain tooltip lines, so nothing shows twice.
    /// The bridge turns every row into an AdvancedUI property in that section, in row order.
    /// </summary>
    public class BridgeMod : IMod
    {
        public const string ModId = "dezimalAdvancedUI";
        public const string RowsKey = "tooltipRows";
        public const string ActiveKey = "active";

        /// <summary>The family's mod ids, in the order their rows are added. A mod that is not installed, not running
        /// or exposes no rows is skipped.</summary>
        private static readonly string[] Family =
        {
            "naehrwerk", "foodPrinter", "naehrwerkMeatLab", "itemDuplicator", "schlichtSoehne", "niipkm",
        };

        private static readonly List<KeyValuePair<string, Func<GameItem, IList<string[]>>>> sources =
            new List<KeyValuePair<string, Func<GameItem, IList<string[]>>>>();
        private static bool sourcesFound;
        private static IDisposable registration;
        private static readonly IAUIPropertyRenderer Renderer = new RowRenderer();

        public void Init(ModManifest manifest) { }

        public void OnEnable()
        {
            ModHelper.Expose(ModId, ActiveKey, (Func<bool>)IsActive);
            ModHook.OnGameLoadedInit += OnGameLoaded;
            Register();
        }

        public void OnDisable()
        {
            ModHook.OnGameLoadedInit -= OnGameLoaded;
            ModHelper.Expose(ModId, ActiveKey, null);
            try { registration?.Dispose(); } catch (Exception e) { Warn("unregister failed: " + e.Message); }
            registration = null;
            sources.Clear();
            sourcesFound = false;
        }

        /// <summary>AdvancedUI draws the tooltips right now (its own setting can switch it off).</summary>
        private static bool IsActive()
        {
            try { return registration != null && AUIProperties.IsAvailable; }
            catch { return false; }
        }

        /// <summary>Each load: AdvancedUI drops all providers when it resets, and mods may have started late.
        /// Registering under the same id replaces the old entry.</summary>
        private static void OnGameLoaded()
        {
            sourcesFound = false;
            Register();
        }

        private static void Register()
        {
            try { registration = AUIProperties.Register(ModId, Build); }
            catch (Exception e) { registration = null; Warn("could not register with AdvancedUI: " + e.Message); }
        }

        private static void FindSources()
        {
            sources.Clear();
            foreach (string id in Family)
            {
                try
                {
                    var rows = ModHelper.Lookup<Func<GameItem, IList<string[]>>>(id, RowsKey);
                    if (rows != null) sources.Add(new KeyValuePair<string, Func<GameItem, IList<string[]>>>(id, rows));
                }
                catch (Exception e) { Warn("lookup of " + id + " failed: " + e.Message); }
            }
            sourcesFound = true;
            UnityEngine.Debug.Log("[" + ModId + "] tooltip rows from: " + (sources.Count == 0 ? "none" : string.Join(", ", sources.ConvertAll(s => s.Key))));
        }

        private static IEnumerable<AUIRenderableProperty> Build(GameItem item, AUIPropertyContext context)
        {
            if (item == null) return null;
            if (!sourcesFound) FindSources();
            List<AUIRenderableProperty> result = null;
            foreach (var source in sources)
            {
                IList<string[]> rows;
                try { rows = source.Value(item); }
                catch (Exception e) { Warn(source.Key + " rows failed: " + e.Message); continue; }
                if (rows == null) continue;
                for (int i = 0; i < rows.Count; i++)
                {
                    var data = ToData(rows[i]);
                    if (data == null) continue;
                    result ??= new List<AUIRenderableProperty>();
                    if (result.Count >= 64) return result;                             // AdvancedUI's per-provider limit
                    result.Add(new AUIRenderableProperty(source.Key + "." + i, data, Renderer,
                        section: rows[i][1], order: result.Count));
                }
            }
            return result;
        }

        /// <summary>A row as AdvancedUI property data; null for a malformed row.</summary>
        private static AUIPropertyData ToData(string[] row)
        {
            if (row == null || row.Length < 3 || string.IsNullOrEmpty(row[0]) || string.IsNullOrEmpty(row[1])) return null;
            string text = row[2] ?? "";
            if (row[0] == "progress")
                return new AUIPropertyData(("kind", "progress"), ("text", text),
                    ("current", Number(row, 3)), ("maximum", Math.Max(Number(row, 4), 1e-9)));
            return new AUIPropertyData(("kind", "text"), ("text", text));
        }

        private static double Number(string[] row, int index)
            => row.Length > index && double.TryParse(row[index], NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0;

        private static void Warn(string message) => UnityEngine.Debug.LogWarning("[" + ModId + "] " + message);

        private sealed class RowRenderer : IAUIPropertyRenderer
        {
            public AUIRenderableObject Build(AUIPropertyData data, AUIPropertyContext context)
            {
                string text = data.Text("text");
                if (data.Text("kind") == "progress")
                    return AUIElement.Progress(text, data.Number("current"), data.Number("maximum"));
                return AUIElement.TextBlock(text);
            }
        }
    }
}
