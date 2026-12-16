using System;
using System.Globalization;
using HarmonyLib;
using TMPro;

namespace NaehrwerkMeatLab
{
    /// <summary>
    /// The game's mod settings window (ModConfigWindow) draws a ranged number as a bare slider: no value, no way to
    /// make small changes. For this mod's own settings only (every one of our mods carries its own copy of this file,
    /// apart from the namespace and ModId; no shared assembly):
    ///   - RowPatch builds the row like the game's own Options sliders (OptionsWindow, GameOptionRegistry.Slider with
    ///     valueText): name label with the tooltip icon, flexible space, the value as a right-aligned label 56 wide
    ///     ("value_" + key), then the slider, here with a "−" button before it and a "+" after it (owner, 2026-12-03).
    ///     The slider keeps its element id (the key), so the window's Apply/Reset (ReadWidget/WriteWidget) still find it.
    ///   - ValuePatch keeps the value label current, and an optional note (see Notes) as a second line under the name.
    ///     Dragging, the buttons, Reset and Apply all go through Slider.onValueChanged.
    ///   - HostedRow: in the Mod Settings window (ModSettingsMenu.cs, whichever mod's copy runs it) the page adds its own
    ///     number before every slider; ours is already there, so the added one is hidden.
    /// One click changes the value's second digit (160 → 150/170, 2 → 1.9/2.1, 40 → 39/41), at least 1 for whole numbers.
    /// </summary>
    internal static class SettingsSliders
    {
        private const string ModId = "naehrwerkMeatLab";
        private const float SliderWidth = 224f;     // ModConfigWindow.SLIDER_WIDTH
        private const float ButtonWidth = 34f;
        private const float ValueWidth = 56f;       // the game's Options window

        /// <summary>Optional note shown under a slider's name, by setting key: e.g. the spread around an average
        /// ("mostly 3 to 5, range 1 to 7"). Filled by the mod in OnEnable; the function gets the slider's value.</summary>
        internal static readonly System.Collections.Generic.Dictionary<string, Func<float, string>> Notes
            = new System.Collections.Generic.Dictionary<string, Func<float, string>>();

        /// <summary>The note in brackets, or "" when the setting has none. Cached per value: the text of a note only
        /// depends on the value, and a slider passes the same values again and again while it is dragged.</summary>
        private static readonly System.Collections.Generic.Dictionary<string, string> noteCache
            = new System.Collections.Generic.Dictionary<string, string>();

        private static string Note(ConfigEntry e, float v)
        {
            try
            {
                if (!Notes.TryGetValue(e.Key, out var note)) return "";
                string key = e.Key + "|" + v.ToString("0.##", CultureInfo.InvariantCulture);
                if (!noteCache.TryGetValue(key, out string text)) noteCache[key] = text = "(" + note(v) + ")";
                return text;
            }
            catch { return ""; }
        }

        private static bool Ours(string modId) => string.Equals(modId, ModId, StringComparison.OrdinalIgnoreCase);

        private static bool IsSlider(ConfigEntry e) =>
            e != null && e.HasRange && (e.ValueType == typeof(int) || e.ValueType == typeof(float));

        private static string Label(ConfigEntry e)
        {
            try { return e.Label?.Invoke() ?? e.Key; } catch { return e.Key; }
        }

        private static string ValueText(float v, bool whole)
            => whole ? Math.Round(v).ToString(CultureInfo.InvariantCulture) : v.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>Step for one click: a tenth of the value's leading digit's place.</summary>
        private static float Step(float v, bool whole)
        {
            double a = Math.Abs(v);
            double step = a < 1e-6 ? 0.1 : Math.Pow(10, Math.Floor(Math.Log10(a)) - 1);
            if (whole) step = Math.Max(1, Math.Round(step));
            return (float)step;
        }

        private static void Nudge(CustomUIElement el, int dir, bool whole)
        {
            var s = el?.slider;
            if (s == null) return;
            float v = s.value;
            // going down from a round number (100 → 90 would skip 99..91): take the step of the value just below
            float step = Step(dir < 0 ? v - Step(v, whole) * 0.01f : v, whole);
            double next = Math.Round((v + dir * step) / step) * step;
            s.value = (float)Math.Max(s.minValue, Math.Min(s.maxValue, next));   // fires onValueChanged
        }

        [HarmonyPatch(typeof(ModConfigWindow), "BuildEntry")]                   // private: by name
        internal static class RowPatch
        {
            static bool Prefix(CustomUIBuilder b, ModConfig config, ConfigEntry entry)
            {
                if (b == null || config == null || !Ours(config.ModId) || !IsSlider(entry)) return true;
                try
                {
                    string text = Label(entry);
                    if (entry.Tooltip != null)
                    {
                        string link = "modcfg:" + config.ModId + ":" + entry.Key;
                        TMPIconHover.CustomLinks[link] = entry.Tooltip;
                        text += " <link=\"" + link + "\"><sprite name=\"info\" tint=1></link>";
                    }
                    bool whole = entry.ValueType == typeof(int);
                    float initial = Convert.ToSingle(entry.BoxedValue, CultureInfo.InvariantCulture);
                    CustomUIElement slider = null;
                    b.BeginRow(4f, UnityEngine.TextAnchor.MiddleLeft);
                    b.AddLabel(text, "label_" + entry.Key);
                    b.AddFlexibleSpace();
                    b.AddLabel(ValueText(initial, whole), "value_" + entry.Key);       // as in the game's Options window
                    var value = b.Last;
                    value.SetFixedWidth(ValueWidth);
                    if (value.text != null)
                    {
                        value.text.alignment = TextAlignmentOptions.Right;
                        value.text.enableWordWrapping = false;
                        value.text.overflowMode = TextOverflowModes.Overflow;
                    }
                    b.AddButton("−", () => Nudge(slider, -1, whole), "minus_" + entry.Key);
                    var minus = b.Last;
                    minus.SetFixedWidth(ButtonWidth);
                    b.AddSlider(entry.Min, entry.Max, initial, null, whole, entry.Key);
                    slider = b.Last;
                    slider.SetFixedWidth(SliderWidth);
                    if (slider.root != null && minus.root != null)
                    {
                        var hosted = slider.root.AddComponent<HostedRow>();
                        hosted.before = minus.root.transform;
                    }
                    b.AddButton("+", () => Nudge(slider, 1, whole), "plus_" + entry.Key);
                    b.Last.SetFixedWidth(ButtonWidth);
                    b.End();
                    return false;
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogWarning("[" + ModId + "] settings row '" + entry.Key + "': " + e.Message);
                    return true;                     // the game's own row (a half-built row would be worse, but rare)
                }
            }
        }

        /// <summary>On our slider: hides whatever was put between the "−" button and the slider. The Mod Settings window
        /// takes the rows over right after the settings window is built, in the same frame, so one look is enough.</summary>
        internal sealed class HostedRow : UnityEngine.MonoBehaviour
        {
            internal UnityEngine.Transform before;

            private void LateUpdate()
            {
                enabled = false;
                var row = transform.parent;
                if (row == null || before == null || before.parent != row) return;
                for (int i = before.GetSiblingIndex() + 1; i < transform.GetSiblingIndex(); i++)
                    row.GetChild(i).gameObject.SetActive(false);
            }
        }

        [HarmonyPatch(typeof(ModConfigWindow), nameof(ModConfigWindow.Open))]
        internal static class ValuePatch
        {
            static void Postfix(LoadedMod mod, CustomUIWindow __result)
            {
                if (__result == null || mod?.Manifest == null || !Ours(mod.Manifest.ID)) return;
                var config = ModConfig.Find(ModId);
                if (config == null) return;
                foreach (var entry in config.Entries)
                {
                    try { ShowValue(__result, entry); }
                    catch (Exception e) { UnityEngine.Debug.LogWarning("[" + ModId + "] slider value for '" + entry?.Key + "': " + e.Message); }
                }
            }

            private static void ShowValue(CustomUIWindow window, ConfigEntry entry)
            {
                if (!IsSlider(entry)) return;
                var slider = window.Get(entry.Key)?.slider;
                var value = window.Get("value_" + entry.Key);
                var label = window.Get("label_" + entry.Key);
                if (slider == null || value == null || label == null) return;
                bool whole = entry.ValueType == typeof(int) || slider.wholeNumbers;
                string nameAndIcon = label.GetText() ?? "";
                bool hasNote = Notes.ContainsKey(entry.Key);
                string lastValue = null, lastNote = null;
                // Only rewrite a label when its text changes: every rewrite makes the window lay itself out again.
                Action<float> show = v =>
                {
                    string text = ValueText(v, whole);
                    if (text != lastValue) { lastValue = text; value.SetText(text); }
                    if (!hasNote) return;
                    string note = Note(entry, v);
                    if (note == lastNote) return;
                    lastNote = note;
                    // the note as a second line under the name (owner, 2026-12-02); the line height is pinned so the
                    // two lines sit at their normal distance
                    label.SetText(note.Length > 0 ? "<line-height=100%>" + nameAndIcon + "\n" + note : nameAndIcon);
                };
                show(slider.value);
                slider.onValueChanged.AddListener(v => show(v));
            }
        }
    }
}
