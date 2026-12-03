using System;
using System.Collections.Generic;

namespace FoodPrinter
{
    /// <summary>
    /// The ZuFeSa Handbook's two Nutrient Bars Diet Expansion pages ("dietKeto", "dietAlcohol"; authored in
    /// Books/foodprinter_handbook.json by art/book_diet_pages.py) are shown only while Diet Expansion runs (owner,
    /// 2026-12-03). The book is registered with all pages; this takes the two out of the registered book data while
    /// Diet Expansion is off and puts them back when it is on. Same way Diet Expansion adds its own pages to the
    /// dispenser's manual: PaperBookRegistry.Get(id).data on PaperBookRegistry.Changed, and a check on
    /// ModHook.OnPaperOpened that rebuilds an open book whose pages do not match.
    /// </summary>
    internal static class DietPages
    {
        private static readonly string[] Names = { "dietKeto", "dietAlcohol" };
        private static string BookId => PaperBookRegistry.FullId(FoodPrinterMod.ModId, FoodPrinterMod.HandbookId);

        /// <summary>The pages as read from the book file, kept while they are taken out.</summary>
        private static readonly Dictionary<string, PaperPageData> stash = new Dictionary<string, PaperPageData>();

        public static void Enable()
        {
            PaperBookRegistry.Changed += OnRegistryChanged;
            ModHook.OnPaperOpened += OnOpened;
            OnRegistryChanged();
        }

        public static void Disable()
        {
            PaperBookRegistry.Changed -= OnRegistryChanged;
            ModHook.OnPaperOpened -= OnOpened;
        }

        private static void OnRegistryChanged()
        {
            try { Sync(PaperBookRegistry.Get(BookId)?.data); }
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] handbook diet pages: " + e.Message); }
        }

        private static void OnOpened(string bookId, PaperUI ui)
        {
            if (bookId != BookId || ui == null || !ui.IsAlive) return;
            try { if (Sync(ui.Data)) ui.Rebuild(); }       // Rebuild fires OnPaperOpened again; Sync then changes nothing
            catch (Exception e) { UnityEngine.Debug.LogWarning("[FoodPrinter] handbook diet pages: " + e.Message); }
        }

        /// <summary>Makes the book's pages match Diet Expansion's state. True if the pages changed.</summary>
        private static bool Sync(PaperBookData data)
        {
            if (data?.pages == null) return false;
            foreach (var p in data.pages)                       // the file's copies are the newest (also after a reload)
                if (p != null && Array.IndexOf(Names, p.name) >= 0) stash[p.name] = p;
            bool on = DietExpansion.On, changed = false;
            foreach (string name in Names)
            {
                int at = data.pages.FindIndex(p => p?.name == name);
                if (!on && at >= 0) { data.pages.RemoveAt(at); changed = true; }
                else if (on && at < 0 && stash.TryGetValue(name, out var page)) { data.pages.Add(page); changed = true; }
            }
            return changed;
        }
    }
}
