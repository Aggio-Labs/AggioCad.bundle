// Pages.cs - AggioCad.Windows: a window of pages, picked in a side bar, and searched
// Copyright (C) 2026  Samuel Martineau
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.
//
// A window of many sections (the Settings window) shows them a page at a time, as the
// settings of a browser: a side bar lists its pages, a search box finds a setting in all of
// them, and the page shown scrolls. Its window file says it with these properties:
//
//   agl:Win.Page="overrides"    on a RadioButton of the side bar (Dyl.SideItem, its icon its
//                               Tag): shows that page; on a GroupBox: a section of that page
//   agl:Win.Page="*"            on a RadioButton of the side bar: the main page, every section
//                               of every page one under the other, in the order of the side
//                               bar, each page under its name (Dyl.PageHead)
//   agl:Win.Search="1"          on a TextBox without a name (Dyl.Search): finds what is typed in
//                               the sections of every page
//   agl:Win.PageTitle="..."     on a TextBlock: the name of the page shown (the label of its
//                               item), this text while a search is shown
//
// The first page of the side bar (the main page, when the window has one) is shown when the
// window opens (the value win/page when the caller gives it: the page shown last, to open it
// again there; the page shown is left in win/page). A search shows, from every page, the sections that
// hold every word typed (accents and case ignored, as Win.Filter), whole: in their title,
// their rows and descriptions (Dyl.Desc), or their hints (the tooltip of a row, or of the
// GroupBox, moved to its title, shown on hover). The words found are marked; a row (or a
// title) found only by its hint has its label marked whole. Each section shows the name of its
// page before its title, each item of the side bar the number of its sections found (the items
// without any faded). Clicking an item of the side bar leaves the search for its page.
// The search box has the keyboard focus when the window opens; Ctrl+F puts it back there.
//
// The rules of the window (Win.VisibleBy) still hold on the sections and their rows: the
// pages only hide what the rules show (Apply, called at the end of View.Refresh).

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace AggioCad.Windows
{
    internal sealed class PagesView
    {
        /// <summary>
        /// The main page: every section, one page under the other.
        /// </summary>
        private const string All = "*";

        private readonly View _view;

        private readonly List<RadioButton> _items;
        private readonly List<Section> _sections = new List<Section>();
        /// <summary>
        /// the name of each page above its first section, shown on the main page:
        /// </summary>
        private readonly Dictionary<string, TextBlock> _heads = new Dictionary<string, TextBlock>(StringComparer.Ordinal);

        private readonly TextBox _search;
        private readonly List<TextBlock> _titles;
        private readonly Dictionary<RadioButton, (TextBlock Label, Border Badge, TextBlock Count)> _parts =
            new Dictionary<RadioButton, (TextBlock, Border, TextBlock)>();
        /// <summary>
        /// the texts marked by a search, with what they were:
        /// </summary>
        private readonly Dictionary<FrameworkElement, object> _marked = new Dictionary<FrameworkElement, object>();

        private string _page;
        private string[] _words = new string[0];
        private bool _busy;
        private PagesView(View view, List<RadioButton> items, List<FrameworkElement> all)
        {
            _view = view;
            _items = items;
            _search = all.OfType<TextBox>().FirstOrDefault(t => Win.GetSearch(t) == "1");
            _titles = all.OfType<TextBlock>().Where(t => Win.GetPageTitle(t) != null).ToList();
            foreach (var r in items)
            {
                // the label of the item, then the number of sections a search finds there:
                var label = new TextBlock { Text = r.Content as string ?? "", VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                var count = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                count.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.AccentText");
                var badge = new Border { CornerRadius = new CornerRadius(8), MinWidth = 18, Height = 16, Padding = new Thickness(5, 0, 5, 0), Margin = new Thickness(8, 0, 0, 0), Child = count, Visibility = Visibility.Collapsed };
                badge.SetResourceReference(Border.BackgroundProperty, "Dyl.Accent");
                var dp = new DockPanel { LastChildFill = true };
                DockPanel.SetDock(badge, Dock.Right);
                dp.Children.Add(badge);
                dp.Children.Add(label);
                r.Content = dp;
                r.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                _parts[r] = (label, badge, count);
                r.Checked += (a, b) => { if (!_busy) Pick(Win.GetPage(r)); };

                // an item clicked while a search is shown leaves it for its page:
                r.PreviewMouseLeftButtonDown += (a, b) => { if (_words.Length > 0) { b.Handled = true; Pick(Win.GetPage(r)); } };
            }

            foreach (var g in all.OfType<GroupBox>().Where(g => Win.GetPage(g) != null)) _sections.Add(Read(g));
            foreach (var r in items.Where(r => Win.GetPage(r) != All))
            {
                string page = Win.GetPage(r);
                var s = _sections.FirstOrDefault(x => x.Page == page);
                if (s == null || _heads.ContainsKey(page) || !(LogicalTreeHelper.GetParent(s.Box) is Panel body)) continue;
                var head = new TextBlock { Text = _parts[r].Label.Text, Visibility = Visibility.Collapsed };
                head.SetResourceReference(FrameworkElement.StyleProperty, "Dyl.PageHead");
                body.Children.Insert(body.Children.IndexOf(s.Box), head);
                _heads[page] = head;
            }

            if (_search != null) _search.TextChanged += (a, b) => Find(_search.Text);
            view.Window.PreviewKeyDown += (a, e) =>
            {
                if (_search != null && e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    e.Handled = true;
                    _search.Focus();
                    _search.SelectAll();
                }
            };
            FocusSearch(view.Window);

            // (the page asked by the caller, win/page: the pictures of the docs)
            string first = Win.GetPage(items[0]);
            if (view.Session.Values.TryGetValue("win/page", out string asked) && items.Any(r => Win.GetPage(r) == asked))
                first = asked;
            Pick(first);
        }

        /// <summary>
        /// A window of pages: one RadioButton at least with a Win.Page.
        /// </summary>
        internal static PagesView Of(View view, IEnumerable<FrameworkElement> all)
        {
            var list = all.ToList();
            var items = list.OfType<RadioButton>().Where(r => Win.GetPage(r) != null).ToList();
            return items.Count == 0 ? null : new PagesView(view, items, list);
        }

        /// <summary>
        /// The page or the search on the sections, after the rules (View.Refresh):
        /// </summary>
        internal void Apply()
        {
            Unmark();
            bool searching = _words.Length > 0;
            bool main = !searching && _page == All;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var found = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var s in _sections)
            {
                bool rule = Rule(s.Box);
                foreach (var row in s.Rows)
                    foreach (var e in row) e.Visibility = Rule(e) ? Visibility.Visible : Visibility.Collapsed;

                // a section found is shown whole, the words found marked in it:
                bool hit = searching && Holds(s.Heads.Concat(s.Rows.Where(r => Rule(r[0])).SelectMany(r => r)));
                bool shown = rule && (searching ? hit : main || s.Page == _page);
                if (shown) seen.Add(s.Page);
                s.Box.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
                s.Crumb.Visibility = searching ? Visibility.Visible : Visibility.Collapsed;
                s.Crumb.Text = PageName(s.Page) + "  ›";
                if (shown && searching)
                {
                    found[s.Page] = found.TryGetValue(s.Page, out int n) ? n + 1 : 1;
                    MarkPart(s.Heads);
                    foreach (var row in s.Rows.Where(r => r[0].Visibility == Visibility.Visible)) MarkPart(row);
                }
            }

            foreach (var kv in _heads)
                kv.Value.Visibility = main && seen.Contains(kv.Key) ? Visibility.Visible : Visibility.Collapsed;
            foreach (var r in _items)
            {
                var (_, badge, count) = _parts[r];
                int n = Win.GetPage(r) == All ? found.Values.Sum() : found.TryGetValue(Win.GetPage(r), out int m) ? m : 0;
                badge.Visibility = searching && n > 0 ? Visibility.Visible : Visibility.Collapsed;
                count.Text = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
                r.Opacity = searching && n == 0 ? 0.45 : 1;
            }

            foreach (var t in _titles)
                t.Text = searching ? (found.Count > 0 ? Win.GetPageTitle(t) : "Nothing found") : PageName(_page);
        }

        /// <summary>
        /// The page of an element (a section drawn alone by Shots), shown:
        /// </summary>
        internal void ShowOf(FrameworkElement e)
        {
            for (DependencyObject o = e; o != null; o = LogicalTreeHelper.GetParent(o) ?? VisualTreeHelper.GetParent(o))
                if (o is GroupBox g && Win.GetPage(g) is string p) { Pick(p); return; }
        }

        private static bool Named(FrameworkElement e) => !string.IsNullOrEmpty(e.Name);

        /// <summary>
        /// The hint of a row on its labels only, never over its lists and boxes: shown once the
        /// mouse has stayed a second on the text, even while the row is greyed out. A switch keeps
        /// it (its label is its own):
        /// </summary>
        private static void HintOnLabels(FrameworkElement row)
        {
            if (row is ContentControl) { Hint(row); return; }
            var labels = Labels(row).ToList();
            if (labels.Count == 0) { Hint(row); return; }
            foreach (var t in labels) { t.ToolTip = row.ToolTip; Hint(t); }
            row.ToolTip = null;
        }

        private static IEnumerable<TextBlock> Labels(FrameworkElement e)
        {
            foreach (var c in LogicalTreeHelper.GetChildren(e).OfType<FrameworkElement>())
            {
                if (c is TextBlock t) { if (!Named(t) && !Desc(t)) yield return t; continue; }
                if (c is Panel) foreach (var k in Labels(c)) yield return k;
            }
        }

        private static void Hint(FrameworkElement e)
        {
            ToolTipService.SetShowOnDisabled(e, true);
            ToolTipService.SetInitialShowDelay(e, 1000);
        }

        private static bool Desc(FrameworkElement e) =>
            e is TextBlock t && ReferenceEquals(t.Style, t.TryFindResource("Dyl.Desc"));

        /// <summary>
        /// The texts of an element as the user reads them: its labels and descriptions, the
        /// labels of its switches and buttons, its hint (its tooltip); never what a list holds or
        /// a box was given:
        /// </summary>
        private static IEnumerable<string> Texts(FrameworkElement e) => Texts(e, true);

        private static IEnumerable<string> Texts(FrameworkElement e, bool tips)
        {
            if (tips && e.ToolTip is string tip) yield return tip;
            switch (e)
            {
                case TextBlock t: yield return t.Text; yield break;
                case ComboBox _: case TextBox _: case ListBox _: yield break;
                case ContentControl c when c.Content is string s: yield return s.Replace("_", "", StringComparison.Ordinal); yield break;
            }

            foreach (var c in LogicalTreeHelper.GetChildren(e).OfType<FrameworkElement>())
                foreach (var s in Texts(c, tips)) yield return s;
        }

        /// <summary>
        /// The search box given the keyboard focus once the window is shown and active, so a
        /// search can be typed at once (as in the Gallery):
        /// </summary>
        private void FocusSearch(Window w)
        {
            if (_search == null || w == null) return;
            bool done = false;
            void Go()
            {
                if (done || !_search.IsVisible || !_search.IsEnabled) return;
                done = true;
                _search.Focus();
                Keyboard.Focus(_search);
            }

            void Later() => _search.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, (Action)Go);
            _search.IsVisibleChanged += (a, b) => { if (_search.IsVisible && w.IsActive) Later(); };
            w.Activated += (a, b) => Later();
            if (w.IsActive) Later();
        }

        /// <summary>
        /// A section: its title (its header, the texts of a header that holds a switch), its rows:
        /// </summary>
        private Section Read(GroupBox g)
        {
            var s = new Section { Box = g, Page = Win.GetPage(g) };
            s.Crumb = new TextBlock { FontWeight = FontWeights.Normal, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Visibility = Visibility.Collapsed };
            s.Crumb.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            switch (g.Header)
            {
                case string h:
                    var title = new TextBlock { Text = h, VerticalAlignment = VerticalAlignment.Center };
                    var sp = new StackPanel { Orientation = Orientation.Horizontal };
                    sp.Children.Add(s.Crumb);
                    sp.Children.Add(title);
                    g.Header = sp;
                    s.Heads.Add(title);
                    break;
                case Panel hp:
                    var first = hp.Children.OfType<TextBlock>().FirstOrDefault();
                    int at = first != null ? hp.Children.IndexOf(first) : hp.Children.Count;
                    if (hp is DockPanel) DockPanel.SetDock(s.Crumb, Dock.Left);
                    hp.Children.Insert(at, s.Crumb);
                    s.Heads.AddRange(hp.Children.OfType<TextBlock>().Where(t => t != s.Crumb && string.IsNullOrEmpty(t.Name)));
                    break;
            }

            // the hint of the section (the ToolTip of its GroupBox) on its title, so the hints of its
            // rows are not hidden by it:
            if (g.ToolTip != null && s.Heads.FirstOrDefault() is TextBlock head)
            {
                head.ToolTip = g.ToolTip;
                g.ToolTip = null;
                Hint(head);
            }

            // (the rows of a StackPanel in the section, the settings a switch greys out, are
            // rows of the section)
            List<FrameworkElement> row = null;
            void Rows(Panel body)
            {
                foreach (var c in body.Children.OfType<FrameworkElement>())
                {
                    if (c is StackPanel inner && inner.Orientation == Orientation.Vertical) { Rows(inner); continue; }

                    // the description of the section, before its first row, is part of its title:
                    if (row == null && Desc(c)) { s.Heads.Add(c); continue; }
                    if (row != null && Desc(c)) { row.Add(c); continue; }
                    if (c.ToolTip != null) HintOnLabels(c);
                    row = new List<FrameworkElement> { c };
                    s.Rows.Add(row);
                }
            }

            if (g.Content is Panel body) Rows(body);
            return s;
        }

        /// <summary>
        /// ---- The page shown, the search ----
        /// </summary>
        private void Pick(string page)
        {
            _page = page;

            // (the page shown, for the caller that opens the window again on it: win/page)
            _view.Session.Values["win/page"] = page;
            _busy = true;
            try { foreach (var r in _items) r.IsChecked = Win.GetPage(r) == page; }
            finally { _busy = false; }
            if (_search != null && _search.Text.Length > 0) _search.Text = "";  // (Find shows the page)
            else Show();
        }

        private void Find(string text)
        {
            _words = View.Fold(text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            _busy = true;
            try { foreach (var r in _items) r.IsChecked = _words.Length == 0 && Win.GetPage(r) == _page; }
            finally { _busy = false; }
            Show();
        }

        private void Show()
        {
            Apply();

            // the page shown from its top:
            var sv = Scroller();
            sv?.ScrollToTop();
        }

        private ScrollViewer Scroller()
        {
            if (_sections.Count == 0) return null;
            for (DependencyObject o = _sections[0].Box; o != null; o = LogicalTreeHelper.GetParent(o))
                if (o is ScrollViewer sv) return sv;
            return null;
        }

        private string PageName(string page) =>
            _items.Where(r => Win.GetPage(r) == page).Select(r => _parts[r].Label.Text).FirstOrDefault() ?? "";

        private bool Rule(FrameworkElement e) => !(Win.GetVisibleBy(e) is string vb) || _view.Holds(vb);

        /// <summary>
        /// Every word typed in the texts of the elements:
        /// </summary>
        private bool Holds(IEnumerable<FrameworkElement> es)
        {
            string hay = string.Join("\n", es.SelectMany(Texts).Select(View.Fold));
            return _words.All(w => hay.IndexOf(w, StringComparison.Ordinal) >= 0);
        }

        // ---- The words found, marked ----

        /// <summary>
        /// The words found in a row (or the title of a section) marked; when they are only in its
        /// hint (its tooltip), its label marked whole:
        /// </summary>
        private void MarkPart(List<FrameworkElement> part)
        {
            bool seen = part.SelectMany(e => Texts(e, false)).Any(t => Hits(t).Any());
            if (seen) { foreach (var e in part) Mark(e); return; }
            if (!part.SelectMany(Texts).Any(t => Hits(t).Any())) return;
            foreach (var e in part)
                if (MarkWhole(e)) return;
        }

        /// <summary>
        /// The first text of an element, its label, marked whole:
        /// </summary>
        private bool MarkWhole(FrameworkElement e)
        {
            switch (e)
            {
                case TextBlock t when !string.IsNullOrEmpty(t.Text) && (!Named(t) || Desc(t)):
                    if (_marked.ContainsKey(t)) return true;
                    _marked[t] = t.Text;
                    Fill(t, t.Text, true);
                    return true;
                case ComboBox _: case TextBox _: case ListBox _:
                    return false;
                case ContentControl c when c.Content is string s && !(c is Button):
                    _marked[c] = s;
                    var tb = new TextBlock();
                    Fill(tb, s.Replace("_", "", StringComparison.Ordinal), true);
                    c.Content = tb;
                    return true;
            }

            foreach (var k in LogicalTreeHelper.GetChildren(e).OfType<FrameworkElement>().ToList())
                if (MarkWhole(k)) return true;
            return false;
        }

        private void Mark(FrameworkElement e)
        {
            switch (e)
            {
                case TextBlock t when !Named(t) || Desc(t):
                    MarkText(t, t.Text);
                    break;
                case ComboBox _: case TextBox _: case ListBox _:
                    break;
                case ContentControl c when c.Content is string s && !(c is Button):
                    if (!Hits(s).Any()) break;
                    _marked[c] = s;
                    var tb = new TextBlock();
                    Fill(tb, s.Replace("_", "", StringComparison.Ordinal));
                    c.Content = tb;
                    break;
                default:
                    foreach (var k in LogicalTreeHelper.GetChildren(e).OfType<FrameworkElement>().ToList()) Mark(k);
                    break;
            }
        }

        private void MarkText(TextBlock t, string text)
        {
            if (string.IsNullOrEmpty(text) || !Hits(text).Any() || _marked.ContainsKey(t)) return;
            _marked[t] = text;
            Fill(t, text);
        }

        private void Fill(TextBlock t, string text, bool whole = false)
        {
            var hits = whole ? new List<(int, int)> { (0, text.Length) } : Hits(text).OrderBy(h => h.Item1).ToList();
            t.Inlines.Clear();
            int at = 0;
            foreach (var (start, end) in hits)
            {
                if (start < at) { at = Math.Max(at, end); continue; }
                if (start > at) t.Inlines.Add(new Run(text.Substring(at, start - at)));
                var run = new Run(text.Substring(start, end - start));
                run.SetResourceReference(TextElement.BackgroundProperty, "Dyl.Mark");
                t.Inlines.Add(run);
                at = end;
            }

            if (at < text.Length) t.Inlines.Add(new Run(text.Substring(at)));
        }

        /// <summary>
        /// Where each word typed is in a text (start, end in the text), its folded letters mapped
        /// back to the letters of the text:
        /// </summary>
        private IEnumerable<(int, int)> Hits(string text)
        {
            var folded = new System.Text.StringBuilder();
            var from = new List<int>();
            for (int i = 0; i < text.Length; i++)
            {
                string f = View.Fold(text[i].ToString());
                foreach (char ch in f) { folded.Append(ch); from.Add(i); }
            }

            string hay = folded.ToString();
            foreach (var w in _words)
            {
                for (int k = hay.IndexOf(w, StringComparison.Ordinal); k >= 0; k = hay.IndexOf(w, k + w.Length, StringComparison.Ordinal))
                    yield return (from[k], from[k + w.Length - 1] + 1);
            }
        }

        private void Unmark()
        {
            foreach (var kv in _marked)
            {
                if (kv.Key is TextBlock t) t.Text = (string)kv.Value;
                else if (kv.Key is ContentControl c) c.Content = kv.Value;
            }

            _marked.Clear();
        }

        private sealed class Section
        {
            public GroupBox Box;
            public string Page;
            public TextBlock Crumb;
            public List<FrameworkElement> Heads = new List<FrameworkElement>();

            /// <summary>
            /// its rows, each with the descriptions that follow it:
            /// </summary>
            public List<List<FrameworkElement>> Rows = new List<List<FrameworkElement>>();
        }
    }
}
