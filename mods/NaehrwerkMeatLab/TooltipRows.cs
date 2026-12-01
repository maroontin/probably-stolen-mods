using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// Tooltip lines as rows, so the same lines can go to the plain game tooltip or to AdvancedUI.
    /// Contract with the bridge mod `dezimalAdvancedUI` (no assembly reference, see its BridgeMod): this mod exposes
    /// `tooltipRows` (Func&lt;GameItem, IList&lt;string[]&gt;&gt;, row = { kind, section, text, current, maximum }); while the
    /// bridge's `active` answers true, AdvancedUI shows the rows and the plain lines are left out.
    /// The file is the same in every mod of the family apart from the namespace.
    /// </summary>
    internal sealed class TooltipRows
    {
        public readonly List<string[]> Rows = new List<string[]>();

        /// <summary>A text line in an AdvancedUI section (status, attributes, contents, energy, progress, ...).</summary>
        public void Line(string section, string text)
        {
            if (!string.IsNullOrEmpty(text)) Rows.Add(new[] { "text", section, text });
        }

        /// <summary>A progress bar with its text line underneath (AdvancedUI: one progress element).</summary>
        public void Progress(string section, string text, double current, double maximum)
            => Rows.Add(new[] { "progress", section, text ?? "",
                current.ToString("R", CultureInfo.InvariantCulture), maximum.ToString("R", CultureInfo.InvariantCulture) });

        /// <summary>The rows as plain game tooltip lines (the look the mod always had).</summary>
        public void Render(RichTextBuilder b, Action<string> line, Action<float> bar)
        {
            foreach (var row in Rows)
            {
                if (row[0] == "progress")
                {
                    double cur = double.Parse(row[3], CultureInfo.InvariantCulture), max = double.Parse(row[4], CultureInfo.InvariantCulture);
                    bar(max > 0 ? (float)Math.Min(1.0, cur / max) : 0f);
                }
                line(row[2]);
            }
        }
    }

    /// <summary>The service side of the contract. Every call into ModHelper's service API sits in its own method:
    /// on a game build without it (older than 100-Rev16?) only that call fails, and the mod keeps its plain lines.</summary>
    internal static class AdvancedUISupport
    {
        private const string BridgeId = "dezimalAdvancedUI";
        private const string RowsKey = "tooltipRows";
        private static Func<bool> active;
        private static bool looked;

        public static void Enable(string modId, Func<GameItem, IList<string[]>> rows)
        {
            try { Expose(modId, rows); }
            catch (Exception e) { UnityEngine.Debug.Log("[" + modId + "] no AdvancedUI rows on this game build: " + e.Message); }
        }

        public static void Disable(string modId)
        {
            try { Expose(modId, null); } catch { }
            Forget();
        }

        /// <summary>Look the bridge up again (each game load; it may have been switched on or off).</summary>
        public static void Forget() { active = null; looked = false; }

        /// <summary>AdvancedUI draws this tooltip with our rows, so the plain lines must stay out.</summary>
        public static bool BridgeActive()
        {
            if (!looked)
            {
                looked = true;
                try { active = LookupActive(); } catch { active = null; }
            }
            try { return active != null && active(); }
            catch { return false; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Expose(string modId, Func<GameItem, IList<string[]>> rows) => ModHelper.Expose(modId, RowsKey, rows);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Func<bool> LookupActive() => ModHelper.Lookup<Func<bool>>(BridgeId, "active");
    }
}
