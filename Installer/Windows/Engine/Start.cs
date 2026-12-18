// Start.cs - AggioCad.Windows: the controls of the Start page, and a window shown as a page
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
// Five controls, each filled from a table of the values (key/rows, null: not read yet, the
// rows are being read). Nothing here knows AutoCAD: StartPage.cs of the plugin gives the rows
// and does what they ask (open a drawing, pin it), the pictures tool of the docs (Shots\) draws
// the page on sample rows.
//
// <agl:PinnedItems x:Name="pin" Graph="act" CardWidth="340"/>: the cards of what is pinned, as
// wide as the row they fill (CardWidth at least), the fields of a row:
//   path, name, kind ("Drawing", "Sheet set" or "Project"), where (its folder, not shown: the
//   path is only in the tip of the card), time (not shown: the time of a pin is in the graph,
//   its card clicked), thumbnail (a .png file, "" none), missing ("1": not found), group (the
//   title of the sheet set or the name of the project of a drawing, "" none), colour (#RRGGBB:
//   the dot before it, the colour of its file tabs)
// A card clicked shows only its active time in the graph Graph (a sheet set or a project: the
// drawings of its folder; clicked again: all of it), marked while it does; double-clicked, it
// is opened (Opened: a drawing, a sheet set; Folder: a project). Its right-click menu: Open (a drawing, a sheet
// set), Show its active time, Show in folder (Folder), Unpin (Unpinned).
//
// <agl:ActivityGraph x:Name="act"/>: the active time of each day, as a grid of the weeks of
// the year (a square a day, darker for more), the rows: date (yyyy-MM-dd), Working seconds,
// drawing, Active seconds, Editing seconds, Active editing seconds, edits, plugin edits,
// objects added, objects erased (a row of 3 fields: Working only), group and colour (the sheet
// set or project of the drawing and its dot, as for the pins: the drawings of one listed under
// its line, with its total). The measure shown is picked in the pills over it (MeasureShown, one of
// Measures; MeasurePicked raised when the user picks one, to keep it), the count saved this
// session (SessionSaved, by measure) beside the total of a count. The last 12 months, or a year picked over it; a day clicked lists the drawings
// worked on that day under it (a month clicked over the grid: that month), the most recent
// month with time until then, by name (the path in its tip); a drawing of that list clicked
// raises Opened. It takes the width it is given, its squares as large as the card lets them
// (its grid fills it), the years at the right of its total.
//
// <agl:TemplateList x:Name="tpl"/>: the templates to start a drawing from, the fields of a row:
//   path, name, default ("1": the template of QNEW); one clicked raises New, Browse
//   templates... raises Browse.
//
// <agl:ProjectTasks x:Name="tsk"/>: a card for each project or sheet set pinned, with the bar
// of its tasks done and its tasks, the fields of a row:
//   project (its .apj or .dst), name, kind, id ("": the project without a task), done ("1"),
//   text, error (its tasks could not be read)
// A task checked raises Checked, deleted from its right-click menu Removed, typed in the box
// under them (Enter) Added.
//
// <agl:RecentDrawings x:Name="rec" Search="find" Count="cnt" Rows="2" TileWidth="150"/>: a tile
// for each drawing opened last, as wide as the row they fill (TileWidth at least), the fields
// of a row:
//   path, name, folder (not shown: the path is only in the tip of the tile), when (the text of
//   its date), thumbnail (a .png file, "" none: a sheet is drawn in its place), (unused: a
//   drawing whose file is not found is left out by the plugin), group, colour (its sheet set
//   or project and its dot, as for the pins; found by the search too)
// The tiles shown are filtered as the box Search is typed (every word in the name or the
// folder, accents and case ignored), Count says how many are shown (its Tag:
// "drawing,drawings"), Max shows only the first ones, Rows only the first rows. A tile clicked
// shows only its active time in the graph Graph (clicked again: all of it), double-clicked
// raises Opened (its path, false), its right-click menu opens it read-only (Opened, true),
// shows it in its folder (Folder) or pins it, its sheet set or its project (PinChoices, Pin),
// and gives it a picture of the user's choice (Preview: its path and "Picture", "Area" or
// "Own", HasPreview saying whether it has one already), as the cards of the pins do.
//
// Page.Of(window) takes the content of a window file to show it as a page (the Start page,
// inside the Start tab of AutoCAD), with the resources and the text settings of the window.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace AggioCad.Windows
{
    /// <summary>
    /// A control filled from the table key/rows of the values (View.Fill):
    /// </summary>
    public interface IShowsRows
    {
        void Attach(Func<string, FrameworkElement> find, List<string[]> rows);
    }

    /// <summary>
    /// A control whose cards are laid in columns picked by a ColumnChoice:
    /// </summary>
    public interface IColumns
    {
        int Columns { get; set; }
    }

    public static class Page
    {
        /// <summary>
        /// The content of the window w, out of it, in a border that takes its resources (its
        /// theme), its font and its background: what a window file shows as a page.
        /// </summary>
        public static Border Of(Window w)
        {
            var content = (UIElement)w.Content;
            w.Content = null;
            var page = new Border { Child = content, UseLayoutRounding = true, SnapsToDevicePixels = true };
            page.Resources = w.Resources;
            TextElement.SetFontFamily(page, w.FontFamily);
            TextElement.SetFontSize(page, w.FontSize);
            TextOptions.SetTextFormattingMode(page, TextFormattingMode.Display);
            page.SetResourceReference(Border.BackgroundProperty, "Dyl.Back");
            page.SetResourceReference(TextElement.ForegroundProperty, "Dyl.Text");

            // the size the file gives the page for its picture: the page takes the room it has
            if (content is FrameworkElement fe)
            {
                fe.Width = double.NaN;
                fe.Height = double.NaN;
            }

            return page;
        }
    }

    /// <summary>
    /// ---- the recent drawings ----
    /// </summary>
    public class RecentDrawings : ContentControl, IShowsRows, IColumns
    {
        public const string RowsSuffix = StartUi.RowsSuffix;

        public static readonly DependencyProperty SearchProperty = DependencyProperty.Register("Search", typeof(string), typeof(RecentDrawings));
        public static readonly DependencyProperty CountProperty = DependencyProperty.Register("Count", typeof(string), typeof(RecentDrawings));
        public static readonly DependencyProperty TileWidthProperty = DependencyProperty.Register("TileWidth", typeof(double), typeof(RecentDrawings), new PropertyMetadata(196.0));
        public static readonly DependencyProperty MaxProperty = DependencyProperty.Register("Max", typeof(int), typeof(RecentDrawings), new PropertyMetadata(0));
        public static readonly DependencyProperty RowsProperty = DependencyProperty.Register("Rows", typeof(int), typeof(RecentDrawings), new PropertyMetadata(0));
        public static readonly DependencyProperty GraphProperty = DependencyProperty.Register("Graph", typeof(string), typeof(RecentDrawings));
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register("Columns", typeof(int), typeof(RecentDrawings),
            new PropertyMetadata(0, (d, e) => ((RecentDrawings)d).Fit()));

        /// <summary>
        /// What a drawing can pin (the label of its menu item, the path, pinned already), given
        /// by the plugin; none: the drawing itself only.
        /// </summary>
        public Func<string, List<(string Label, string Path, bool Pinned)>> PinChoices;

        public Func<string, bool> HasPreview;

        private readonly WrapPanel _panel = new WrapPanel();
        private readonly TextBlock _empty = new TextBlock { Margin = new Thickness(2, 4, 0, 0), TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        private readonly List<Item> _items = new List<Item>();

        private ActivityGraph _graph;

        private int _perRow;

        /// <summary>
        /// The rows shown, to draw the tiles again only when they changed:
        /// </summary>
        private List<string[]> _rows;
        private TextBox _search;
        private TextBlock _count;

        public RecentDrawings()
        {
            Focusable = false;
            _empty.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            var stack = new StackPanel();
            stack.Children.Add(_empty);
            stack.Children.Add(_panel);
            Content = stack;

            // the tiles as wide as the column, TileWidth at least:
            _panel.Margin = new Thickness(0, 0, -10, 0);
            _panel.SizeChanged += (s, e) => Fit();
        }

        /// <summary>
        /// A drawing to open (its path, read-only), a drawing to show in its folder, a path to
        /// pin or unpin (Pin: its path, true to pin):
        /// </summary>
        public event Action<string, bool> Opened;

        public event Action<string> Folder;

        public event Action<string, bool> Pin;

        /// <summary>
        /// A picture chosen for a drawing (its path, then Picture, Area or Own), and whether it
        /// has one (given by the plugin):
        /// </summary>
        public event Action<string, string> Preview;

        public string Search { get => (string)GetValue(SearchProperty); set => SetValue(SearchProperty, value); }
        public string Count { get => (string)GetValue(CountProperty); set => SetValue(CountProperty, value); }
        public double TileWidth { get => (double)GetValue(TileWidthProperty); set => SetValue(TileWidthProperty, value); }
        public int Max { get => (int)GetValue(MaxProperty); set => SetValue(MaxProperty, value); }

        /// <summary>
        /// Rows of tiles shown at most (0: Max only), as many tiles in a row as fit:
        /// </summary>
        public int Rows { get => (int)GetValue(RowsProperty); set => SetValue(RowsProperty, value); }

        /// <summary>
        /// The graph a tile clicked shows the time of (an ActivityGraph):
        /// </summary>
        public string Graph { get => (string)GetValue(GraphProperty); set => SetValue(GraphProperty, value); }

        /// <summary>
        /// Tiles in a row (0: as many as fit at TileWidth), each as wide as a row divided by them:
        /// </summary>
        public int Columns { get => (int)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }

        /// <summary>
        /// The tiles of the rows (null: none yet, read), and the controls that filter them
        /// (find: a control of the window by its name):
        /// </summary>
        public void Attach(Func<string, FrameworkElement> find, List<string[]> rows)
        {
            var g = find(Graph ?? "") as ActivityGraph;
            if (g != _graph)
            {
                if (_graph != null) _graph.Scopes -= Mark;
                _graph = g;
                if (_graph != null) _graph.Scopes += Mark;
            }

            if (_search != null) _search.TextChanged -= OnSearch;
            _search = find(Search ?? "") as TextBox;
            _count = find(Count ?? "") as TextBlock;
            if (_search != null) _search.TextChanged += OnSearch;
            if (rows == null)
            {
                _rows = null;
                _items.Clear();
                _panel.Children.Clear();
                _empty.Text = "Reading the recent drawings...";
                _empty.Visibility = Visibility.Visible;
                if (_count != null) _count.Text = "";
                return;
            }

            if (_rows == null || !Same(_rows, rows))
            {
                _rows = rows.Select(r => (string[])r.Clone()).ToList();
                _items.Clear();
                _panel.Children.Clear();
                foreach (var r in rows)
                {
                    var it = new Item { Path = StartUi.F(r, 0), Hay = View.Fold(StartUi.F(r, 1) + "\n" + StartUi.F(r, 2) + "\n" + StartUi.F(r, 6)) };
                    it.Tile = Tile(it, StartUi.F(r, 1), StartUi.F(r, 2), StartUi.F(r, 3), StartUi.F(r, 4), StartUi.F(r, 6), StartUi.F(r, 7));
                    _items.Add(it);
                    _panel.Children.Add(it.Tile);
                }

                Fit();
                Mark();
            }

            Filter();
        }

        internal static bool Same(List<string[]> a, List<string[]> b) =>
            a.Count == b.Count && a.Zip(b, (x, y) => x.SequenceEqual(y)).All(t => t);

        /// <summary>
        /// A sheet set of the recent list (its time: the drawings of its folder):
        /// </summary>
        private static bool Dst(string path) => path.EndsWith(".dst", StringComparison.OrdinalIgnoreCase);

        private void Mark()
        {
            foreach (var it in _items)
                it.Tile.Tag = _graph != null && string.Equals(_graph.ScopePath, it.Path, StringComparison.OrdinalIgnoreCase) ? "sel" : null;
        }

        private void Fit()
        {
            int n = StartUi.FillRow(_panel, TileWidth, 10, (f, w) =>
            {
                if (f is Button b && b.Content is StackPanel sp && sp.Children.Count > 0 && sp.Children[0] is Border pic)
                    pic.Height = Math.Round((w - 16) / StartUi.PreviewAspect);
            }, Columns);
            if (n > 0 && n != _perRow) { _perRow = n; if (Rows > 0) Filter(); }
        }

        private void OnSearch(object sender, TextChangedEventArgs e) => Filter();

        private void Filter()
        {
            var words = View.Fold(_search?.Text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int shown = 0, max = Max > 0 ? Max : int.MaxValue;
            if (Rows > 0 && _perRow > 0) max = Math.Min(max, Rows * _perRow);
            foreach (var it in _items)
            {
                bool on = words.All(w => it.Hay.IndexOf(w, StringComparison.Ordinal) >= 0);
                if (on) shown++;
                it.Tile.Visibility = on && shown <= max ? Visibility.Visible : Visibility.Collapsed;
            }

            _empty.Text = _items.Count == 0 ? "No recent drawing." : "No drawing has this name.";
            _empty.Visibility = shown == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_count != null)
            {
                var forms = (_count.Tag as string ?? "drawing,drawings").Split(',');
                string word = shown == 1 || forms.Length < 2 ? forms[0] : forms[1];
                _count.Text = shown == _items.Count
                    ? shown.ToString(CultureInfo.InvariantCulture) + " " + word
                    : shown.ToString(CultureInfo.InvariantCulture) + " of " + _items.Count.ToString(CultureInfo.InvariantCulture) + " " + (forms.Length > 1 ? forms[1] : word);
            }
        }

        /// <summary>
        /// The tile of a drawing (a drawing whose file is gone is never given: the plugin
        /// leaves it out of the list):
        /// </summary>
        private Button Tile(Item it, string name, string folder, string when, string thumb, string group, string colour)
        {
            double w = TileWidth;
            var pic = new Border { Height = Math.Round((w - 16) / StartUi.PreviewAspect), CornerRadius = new CornerRadius(4), ClipToBounds = true };
            pic.SetResourceReference(Border.BackgroundProperty, "Dyl.Input");
            var img = StartUi.Thumb(thumb);
            pic.Child = img != null
                ? (UIElement)new Image { Source = img, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                : StartUi.Glyph(Dst(it.Path) ? "Sheet set" : "Drawing", 0.8);
            var title = StartUi.Title(name, null, 0, true);
            title.Margin = new Thickness(0, 6, 0, 0);
            var date = StartUi.Text(when, "Dyl.Muted", 11.5);
            var stack = new StackPanel();
            stack.Children.Add(pic);
            stack.Children.Add(title);
            if (StartUi.Group(group, colour) is FrameworkElement g) stack.Children.Add(g);
            stack.Children.Add(date);
            var b = new Button { Content = stack, Width = w, ToolTip = it.Path };
            b.SetResourceReference(StyleProperty, "Dyl.Tile");
            StartUi.ClickOrOpen(b, () => _graph?.ToggleScope(it.Path, name, Dst(it.Path)), () => Opened?.Invoke(it.Path, false));
            var menu = new ContextMenu();
            b.ContextMenu = menu;

            // its items made as it opens (what is pinned changes):
            b.ContextMenuOpening += (s, e) =>
            {
                menu.Items.Clear();
                menu.Items.Add(StartUi.MenuOf("Open", () => Opened?.Invoke(it.Path, false)));
                menu.Items.Add(StartUi.MenuOf("Open read-only", () => Opened?.Invoke(it.Path, true)));
                menu.Items.Add(StartUi.MenuOf("Show in folder", () => Folder?.Invoke(it.Path)));
                var pins = PinChoices?.Invoke(it.Path) ?? new List<(string, string, bool)> { ("Pin", it.Path, false) };
                if (pins.Count > 0) menu.Items.Add(new Separator());
                foreach (var p in pins)
                {
                    var (label, path, on) = p;
                    menu.Items.Add(StartUi.MenuOf(on ? "Un" + char.ToLowerInvariant(label[0]) + label.Substring(1) : label, () => Pin?.Invoke(path, !on)));
                }

                StartUi.PreviewItems(menu, it.Path, !Dst(it.Path), HasPreview, Preview);
            };
            return b;
        }

        private sealed class Item
        {
            public Button Tile;
            public string Path;
            public string Hay;
        }
    }

    /// <summary>
    /// ---- the pins ----
    /// </summary>
    public class PinnedItems : ContentControl, IShowsRows, IColumns
    {
        public static readonly DependencyProperty GraphProperty = DependencyProperty.Register("Graph", typeof(string), typeof(PinnedItems));
        public static readonly DependencyProperty CardWidthProperty = DependencyProperty.Register("CardWidth", typeof(double), typeof(PinnedItems), new PropertyMetadata(336.0));
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register("Columns", typeof(int), typeof(PinnedItems),
            new PropertyMetadata(0, (d, e) => ((PinnedItems)d).Fit()));

        public Func<string, bool> HasPreview;

        private readonly WrapPanel _panel = new WrapPanel();
        private readonly TextBlock _empty = new TextBlock { Margin = new Thickness(2, 0, 0, 10), TextWrapping = TextWrapping.Wrap };
        private readonly List<(Button Card, string Path)> _cards = new List<(Button, string)>();
        private List<string[]> _rows;
        private ActivityGraph _graph;

        public PinnedItems()
        {
            Focusable = false;
            _empty.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            var stack = new StackPanel();
            stack.Children.Add(_empty);
            stack.Children.Add(_panel);
            Content = stack;

            // the cards as wide as the column, CardWidth at least:
            _panel.Margin = new Thickness(0, 0, -10, 0);
            _panel.SizeChanged += (s, e) => Fit();
        }

        public event Action<string, bool> Opened;

        public event Action<string> Folder;

        public event Action<string> Unpinned;

        /// <summary>
        /// A picture chosen for a pin (as for the recent drawings):
        /// </summary>
        public event Action<string, string> Preview;

        public string Graph { get => (string)GetValue(GraphProperty); set => SetValue(GraphProperty, value); }
        public double CardWidth { get => (double)GetValue(CardWidthProperty); set => SetValue(CardWidthProperty, value); }

        /// <summary>
        /// Cards in a row (0: as many as fit at CardWidth), their pictures larger as they widen:
        /// </summary>
        public int Columns { get => (int)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }

        public void Attach(Func<string, FrameworkElement> find, List<string[]> rows)
        {
            var g = find(Graph ?? "") as ActivityGraph;
            if (g != _graph)
            {
                if (_graph != null) _graph.Scopes -= Mark;
                _graph = g;
                if (_graph != null) _graph.Scopes += Mark;
            }

            if (rows == null) { _empty.Text = ""; return; }
            if (_rows != null && RecentDrawings.Same(_rows, rows)) return;
            _rows = rows.Select(r => (string[])r.Clone()).ToList();
            _panel.Children.Clear();
            _cards.Clear();
            _empty.Text = rows.Count == 0 ? "Nothing pinned: right-click a recent drawing to pin it, its sheet set or its project, or Pin..." : "";
            _empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var r in rows)
            {
                var c = Card(StartUi.F(r, 0), StartUi.F(r, 1), StartUi.F(r, 2), StartUi.F(r, 3), StartUi.F(r, 4), StartUi.F(r, 5), StartUi.F(r, 6) == "1", StartUi.F(r, 7), StartUi.F(r, 8));
                _cards.Add((c, StartUi.F(r, 0)));
                _panel.Children.Add(c);
            }

            Fit();
            Mark();
        }

        private void Fit() => StartUi.FillRow(_panel, CardWidth, 10, (f, w) =>
        {
            if (f is Button b && b.Content is DockPanel d && d.Children.Count > 0 && d.Children[0] is Border pic)
            {
                pic.Width = Math.Max(58, Math.Min(200, Math.Round(w * 0.22)));
                pic.Height = Math.Round(pic.Width / StartUi.PreviewAspect);
            }
        }, Columns);

        /// <summary>
        /// The card of the scope of the graph marked:
        /// </summary>
        private void Mark()
        {
            foreach (var (card, path) in _cards)
                card.Tag = _graph != null && string.Equals(_graph.ScopePath, path, StringComparison.OrdinalIgnoreCase) ? "sel" : null;
        }

        private void Scope(string path, string name, string kind)
        {
            _graph?.ToggleScope(path, name, kind != "Drawing");
            Mark();
        }

        /// <summary>
        /// A card opened: a drawing, a sheet set (in the Sheet Set Manager), a project (its
        /// folder: no command opens one):
        /// </summary>
        private void Open(string path, string kind)
        {
            if (kind == "Project") Folder?.Invoke(path);
            else Opened?.Invoke(path, false);
        }

        private Button Card(string path, string name, string kind, string where, string time, string thumb, bool missing, string group, string colour)
        {
            var pic = new Border { Width = 58, Height = 36, CornerRadius = new CornerRadius(4), ClipToBounds = true, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Top };
            pic.SetResourceReference(Border.BackgroundProperty, "Dyl.Input");
            var img = StartUi.Thumb(thumb);
            pic.Child = img != null ? (UIElement)new Image { Source = img, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } : StartUi.Glyph(kind, 0.62);
            var title = StartUi.Title(name, "Dyl.Accent", 13, true);
            var badge = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(7, 0, 7, 1), Margin = new Thickness(8, 1, 0, 0), VerticalAlignment = VerticalAlignment.Top };
            badge.SetResourceReference(Border.BorderBrushProperty, "Dyl.BorderStrong");
            badge.Child = StartUi.Text(kind, "Dyl.Muted", 11);
            var top = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(badge, Dock.Right);
            top.Children.Add(badge);
            top.Children.Add(title);

            // its name and kind beside its picture, Not found under them when it is missing (its
            // time is in the graph, a click away: never on the card):
            var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            lines.Children.Add(top);
            if (StartUi.Group(group, colour) is FrameworkElement gl) lines.Children.Add(gl);
            if (missing)
            {
                var t = StartUi.Text("Not found", "Dyl.ErrorText", 11.5);
                t.Margin = new Thickness(0, 5, 0, 0);
                lines.Children.Add(t);
            }

            var dock = new DockPanel();
            DockPanel.SetDock(pic, Dock.Left);
            dock.Children.Add(pic);
            dock.Children.Add(lines);
            var b = new Button { Content = dock, Width = CardWidth, ToolTip = path, Opacity = missing ? 0.55 : 1, Padding = new Thickness(12, 10, 12, 10) };
            b.SetResourceReference(StyleProperty, "Dyl.Tile");
            StartUi.ClickOrOpen(b, () => Scope(path, name, kind), () => Open(path, kind));
            var menu = new ContextMenu();
            b.ContextMenu = menu;

            // its items made as it opens (a picture chosen changes Use its own preview):
            b.ContextMenuOpening += (s, e) =>
            {
                menu.Items.Clear();
                if (kind != "Project") menu.Items.Add(StartUi.MenuOf("Open", () => Opened?.Invoke(path, false), !missing));
                menu.Items.Add(StartUi.MenuOf("Show its active time", () => Scope(path, name, kind), _graph != null));
                menu.Items.Add(StartUi.MenuOf("Show in folder", () => Folder?.Invoke(path)));
                StartUi.PreviewItems(menu, path, !missing && kind == "Drawing", HasPreview, Preview);
                menu.Items.Add(new Separator());
                menu.Items.Add(StartUi.MenuOf("Unpin", () => Unpinned?.Invoke(path)));
            };
            return b;
        }
    }

    /// <summary>
    /// ---- the active time ----
    /// </summary>
    public class ActivityGraph : ContentControl, IShowsRows
    {
        /// <summary>
        /// The measures, in the order of their pills: name, what its total is of, what it counts.
        /// </summary>
        public static readonly string[] Measures = { "Active", "Working", "Active editing", "Editing", "Edits", "Plugin edits", "Added", "Erased" };

        private const double Cell = 11;
        private const double Pitch = 14;
        private const double Left = 30;
        private const double Top = 18;
        private const int GroupField = 10;
        private static readonly double[] Levels = { 1, 3600, 3 * 3600, 6 * 3600 };       // the seconds of a level 1 to 4
        private static readonly double[] EditLevels = { 1, 25, 100, 250 };              // the edits of a level 1 to 4
        private static readonly double[] ObjectLevels = { 1, 50, 250, 1000 };           // the objects of a level 1 to 4
        private static readonly double[] Opacities = { 0.32, 0.55, 0.78, 1.0 };

        /// <summary>
        /// the field of each measure in a row:
        /// </summary>
        private static readonly int[] Fields = { 3, 1, 5, 4, 6, 7, 8, 9 };

        private readonly TextBlock _total = StartUi.Text("", "Dyl.Heading", 14.5);
        private readonly TextBlock _legend;

        /// <summary>
        /// the row of the legend, as wide as the grid (its text wraps under it):
        /// </summary>
        private readonly DockPanel _legendRow;
        private readonly StackPanel _pills = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        private readonly TextBlock _all;
        private readonly Canvas _grid = new Canvas();
        private readonly StackPanel _years = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) };
        private readonly TextBlock _period = StartUi.Text("", "Dyl.Heading", 13, true);
        private readonly TextBlock _summary = StartUi.Text("", "Dyl.Muted", 12);
        private readonly StackPanel _list = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        private readonly StackPanel _details = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };

        /// <summary>
        /// The sheet sets and projects whose drawings are shown (by their name):
        /// </summary>
        private readonly HashSet<string> _open = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// the width of the card inside (the squares grow to fill it, Pitch at least):
        /// </summary>
        private double _avail;

        private string _measure = "Working";
        private Dictionary<string, double> _session = new Dictionary<string, double>();
        private List<Row> _rows = new List<Row>();
        private List<string[]> _raw;
        private int _year;                                // 0: the last 12 months
        private DateTime? _day;                           // the day picked, or the first of the month picked
        private bool _month;
        private string _scope;
        private string _scopeName;
        private bool _scopeFolder;

        public ActivityGraph()
        {
            Focusable = false;
            _all = StartUi.Link("Show all", () => SetScope(null, null, false));
            _all.Margin = new Thickness(12, 0, 0, 0);
            _all.VerticalAlignment = VerticalAlignment.Bottom;

            // the total, then at its right: Show all (a scope), the years
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            DockPanel.SetDock(_years, Dock.Right);
            DockPanel.SetDock(_all, Dock.Right);
            head.Children.Add(_years);
            head.Children.Add(_all);
            _total.VerticalAlignment = VerticalAlignment.Center;
            head.Children.Add(_total);

            // the measures, over the total:
            foreach (var m in Measures)
            {
                var b = new RadioButton { Content = m, Tag = m, IsChecked = m == _measure, Margin = new Thickness(0, 0, 6, 0), GroupName = "measures" + GetHashCode() };
                b.SetResourceReference(StyleProperty, "Dyl.PillSmall");
                b.Checked += (s, e) =>
                {
                    string picked = (string)((RadioButton)s).Tag;
                    if (picked == _measure) return;
                    _measure = picked;
                    Dispatcher.BeginInvoke(new Action(Draw));
                    MeasurePicked?.Invoke(picked);
                };
                _pills.Children.Add(b);
            }

            var legend = _legendRow = new DockPanel { Margin = new Thickness(Left, 6, 0, 0) };
            var scale = new StackPanel { Orientation = Orientation.Horizontal };
            scale.Children.Add(Small("Less", new Thickness(0, 0, 5, 0)));
            for (int l = 0; l <= 4; l++) scale.Children.Add(Square(l, new Thickness(0, 0, 3, 0)));
            scale.Children.Add(Small("More", new Thickness(2, 0, 0, 0)));
            DockPanel.SetDock(scale, Dock.Right);
            legend.Children.Add(scale);
            _legend = Small(Note(_measure), new Thickness(0, 0, 12, 0));
            _legend.TextWrapping = TextWrapping.Wrap;
            legend.Children.Add(_legend);

            // the card takes the width of the page, the grid fills it (in its middle):
            var inner = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            inner.Children.Add(_grid);
            inner.Children.Add(legend);
            var card = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 10, 10, 10) };
            card.SetResourceReference(Border.BorderBrushProperty, "Dyl.Border");
            card.SetResourceReference(Border.BackgroundProperty, "Dyl.Surface");
            card.Child = inner;
            card.SizeChanged += (s, e) =>
            {
                double a = e.NewSize.Width - 22;
                if (Math.Abs(a - _avail) > 1) { _avail = a; Dispatcher.BeginInvoke(new Action(Draw)); }
            };

            var stack = new StackPanel();
            stack.Children.Add(_pills);
            stack.Children.Add(head);
            stack.Children.Add(card);
            _details.Children.Add(_period);
            _details.Children.Add(_summary);
            _details.Children.Add(_list);
            stack.Children.Add(_details);
            Content = stack;
            Draw();
        }

        public event Action<string, bool> Opened;

        public event Action<string> MeasurePicked;

        /// <summary>
        /// The scope changed here (Show all): the pins mark their card again.
        /// </summary>
        public event Action Scopes;

        /// <summary>
        /// The measure shown (Working when unknown):
        /// </summary>
        public string MeasureShown
        {
            get
            {
                return _measure;
            }

            set
            {
                string m = Measures.FirstOrDefault(x => string.Equals(x, value, StringComparison.OrdinalIgnoreCase)) ?? "Working";
                if (m == _measure) return;
                _measure = m;
                foreach (var b in _pills.Children.OfType<RadioButton>()) b.IsChecked = (string)b.Tag == m;
                Draw();
            }
        }

        /// <summary>
        /// The counts saved this session, by measure, beside the total of a count:
        /// </summary>
        public Dictionary<string, double> SessionSaved
        {
            get
            {
                return _session;
            }

            set
            {
                value = value ?? new Dictionary<string, double>();
                bool same = value.Count == _session.Count && value.All(kv => _session.TryGetValue(kv.Key, out var v) && v == kv.Value);
                _session = value;
                if (!same && IsEdits) Draw();
            }
        }

        public string ScopePath => _scope;

        private bool IsEdits => IsCount(_measure);

        public void Attach(Func<string, FrameworkElement> find, List<string[]> rows)
        {
            if (rows == null || (_raw != null && RecentDrawings.Same(_raw, rows))) return;
            _raw = rows.Select(r => (string[])r.Clone()).ToList();
            _rows = new List<Row>();
            foreach (var r in rows)
            {
                if (!DateTime.TryParseExact(StartUi.F(r, 0), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) continue;
                var v = new double[GroupField];
                foreach (int f in Fields) v[f] = Num(r, f);
                var row = new Row { Day = d, V = v, Path = StartUi.F(r, 2), Group = StartUi.F(r, GroupField), Colour = StartUi.F(r, GroupField + 1) };
                if (v.Any(x => x > 0)) _rows.Add(row);
            }

            Draw();
        }

        /// <summary>
        /// Only the time of a drawing, or of the drawings of a folder (a sheet set, a project:
        /// the folder of its file and every folder under it); null: all of it.
        /// </summary>
        public void SetScope(string path, string name, bool folder)
        {
            _scope = path;
            _scopeName = name;
            _scopeFolder = folder;
            Draw();
            Scopes?.Invoke();
        }

        /// <summary>
        /// A card clicked: its time only, clicked again: all of it.
        /// </summary>
        public void ToggleScope(string path, string name, bool folder)
        {
            if (string.Equals(_scope, path, StringComparison.OrdinalIgnoreCase)) SetScope(null, null, false);
            else SetScope(path, name, folder);
        }

        /// <summary>
        /// a count, not a time; its unit (one, many):
        /// </summary>
        private static bool IsCount(string m) => Array.IndexOf(Measures, m) >= 4;

        private static (string One, string Many) Unit(string m) =>
            m == "Plugin edits" ? ("plugin edit", "plugin edits") : m == "Added" ? ("object added", "objects added")
            : m == "Erased" ? ("object erased", "objects erased") : ("edit", "edits");

        private static string Of(string m) =>
            m == "Active" ? "active time" : m == "Editing" ? "editing time" : m == "Active editing" ? "active editing time" : "working time";

        private static string Note(string m) =>
            m == "Active" ? "The mouse or the keyboard used in the last 15 seconds, each day. Counted even without a change or a save: see Active editing."
            : m == "Active editing" ? "Active time from a change to its save, kept when the drawing is saved, each day."
            : m == "Editing" ? "Working time from a change to its save, reading included, kept when the drawing is saved, each day."
            : m == "Edits" ? "The commands that changed a drawing, counted only when it is saved, each day. Plugin edits: the changes made without a command."
            : m == "Plugin edits" ? "The changes a plugin (the Assistant, a palette) made without a command, counted only when the drawing is saved, each day."
            : m == "Added" ? "The objects drawn, copied or inserted, counted only when the drawing is saved, each day."
            : m == "Erased" ? "The objects erased, counted only when the drawing is saved, each day."
            : "Includes reading: the probable time spent on the drawing, each day. Counted even without a change or a save: see Editing.";

        private static double Num(string[] r, int i) =>
            long.TryParse(StartUi.F(r, i), NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) && n > 0 ? n : 0;

        private static int Level(double s, double[] levels)
        {
            int l = 0;
            while (l < levels.Length && s >= levels[l]) l++;
            return l;
        }

        private static Rectangle Square(int level, Thickness margin, double size = Cell)
        {
            var r = new Rectangle { Width = size, Height = size, RadiusX = Math.Max(2, size / 6), RadiusY = Math.Max(2, size / 6), Margin = margin, VerticalAlignment = VerticalAlignment.Center };
            if (level == 0)
            {
                r.SetResourceReference(Shape.FillProperty, "Dyl.Hover");
            }
            else { r.SetResourceReference(Shape.FillProperty, "Dyl.Accent"); r.Opacity = Opacities[level - 1]; }
            return r;
        }

        private static TextBlock Small(string text, Thickness margin)
        {
            var t = StartUi.Text(text, "Dyl.Muted", 11);
            t.Margin = margin;
            t.VerticalAlignment = VerticalAlignment.Center;
            return t;
        }

        private double Value(Row r) => r.V[Fields[Math.Max(0, Array.IndexOf(Measures, _measure))]];

        /// <summary>
        /// A value as it is read: a time, or a count:
        /// </summary>
        private string Say(double v) => IsEdits ? Count(v) : StartUi.Dur(v);

        private string Count(double v)
        {
            long n = (long)v;
            var u = Unit(_measure);
            return n.ToString("N0", CultureInfo.InvariantCulture) + " " + (n == 1 ? u.One : u.Many);
        }

        private bool InScope(string p)
        {
            if (_scope == null) return true;
            if (!_scopeFolder) return string.Equals(p, _scope, StringComparison.OrdinalIgnoreCase);
            string dir = StartUi.Dir(_scope).TrimEnd('\\', '/') + "\\";
            return p.StartsWith(dir, StringComparison.OrdinalIgnoreCase);
        }

        private (DateTime From, DateTime To) Range()
        {
            var today = DateTime.Today;
            if (_year == 0) return (today.AddDays(-364), today);
            return (new DateTime(_year, 1, 1), new DateTime(_year, 12, 31) < today ? new DateTime(_year, 12, 31) : today);
        }

        private void Draw()
        {
            var (from, to) = Range();
            var rows = _rows.Where(r => InScope(r.Path)).ToList();
            var days = rows.Where(r => r.Day >= from && r.Day <= to && Value(r) > 0).GroupBy(r => r.Day).ToDictionary(g => g.Key, g => g.Sum(r => Value(r)));
            double total = days.Values.Sum();
            string when = _year == 0 ? "in the last year" : "in " + _year.ToString(CultureInfo.InvariantCulture);
            string what = IsEdits
                ? (total > 0 ? Count(total) + " " : "No " + Unit(_measure).Many + " ")
                : (total > 0 ? StartUi.Dur(total) + " of " + Of(_measure) + " " : "No " + Of(_measure) + " ");
            _total.Text = what + when + (_scope != null ? " in " + _scopeName : "")
                + (IsEdits && _scope == null ? " (" + Count(_session.TryGetValue(_measure, out var ss) ? ss : 0) + " saved this session)" : "");
            _legend.Text = Note(_measure);
            _all.Visibility = _scope != null ? Visibility.Visible : Visibility.Collapsed;
            DrawGrid(from, to, days);
            DrawYears();
            DrawDetails(rows, from, to);
        }

        private void DrawGrid(DateTime from, DateTime to, Dictionary<DateTime, double> days)
        {
            _grid.Children.Clear();

            // the columns: the weeks, Sunday first; the end of the year shown whole (a year past)
            DateTime end = _year == 0 ? to : new DateTime(_year, 12, 31);
            DateTime start = from.AddDays(-(int)from.DayOfWeek);
            int weeks = (int)((end - start).TotalDays / 7) + 1;

            // the squares as large as the width of the card lets them (the grid fills it):
            double pitch = _avail > 0 ? Math.Max(Pitch, Math.Min(32, Math.Floor((_avail - Left) / weeks))) : Pitch;
            double cell = Math.Round(pitch * 0.8);
            _grid.Width = Left + (weeks * pitch);
            _grid.Height = Top + (7 * pitch);
            _legendRow.Width = Math.Max(0, _grid.Width - Left);
            string[] wd = { "", "Mon", "", "Wed", "", "Fri", "" };
            for (int i = 0; i < 7; i++)
                if (wd[i].Length > 0) Place(Small(wd[i], new Thickness(0)), 0, Top + (i * pitch) - 2 + ((cell - Cell) / 2));
            double lastLabel = -100;
            for (int w = 0; w < weeks; w++)
            {
                for (int i = 0; i < 7; i++)
                {
                    var d = start.AddDays((w * 7) + i);
                    double x = Left + (w * pitch), y = Top + (i * pitch);
                    if (d.Day == 1 && d >= from && d <= end && x - lastLabel >= 3 * pitch)
                    {
                        var month = new DateTime(d.Year, d.Month, 1);
                        var lbl = StartUi.Link(d.ToString("MMM", CultureInfo.InvariantCulture), () => Pick(month, true), "Dyl.Muted");
                        lbl.FontSize = 11;
                        Place(lbl, x, 0);
                        lastLabel = x;
                    }

                    if (d < from || d > end) continue;
                    if (d > to) continue;
                    days.TryGetValue(d, out double s);
                    var sq = Square(Level(s, _measure == "Added" || _measure == "Erased" ? ObjectLevels : IsEdits ? EditLevels : Levels), new Thickness(0), cell);
                    sq.ToolTip = (s > 0 ? Say(s) + " on " : (IsEdits ? "No " + Unit(_measure).Many + " on " : "No " + Of(_measure) + " on ")) + d.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
                    sq.Cursor = Cursors.Hand;
                    var day = d;
                    sq.MouseLeftButtonUp += (a, b) => Pick(day, false);
                    if (_day == d && !_month) { sq.StrokeThickness = 1.2; sq.SetResourceReference(Shape.StrokeProperty, "Dyl.Text"); }
                    Place(sq, x, y);
                }
            }
        }

        private void Place(UIElement e, double x, double y)
        {
            Canvas.SetLeft(e, x);
            Canvas.SetTop(e, y);
            _grid.Children.Add(e);
        }

        private void Pick(DateTime day, bool month)
        {
            if (_day == day && _month == month)
            {
                _day = null;
            }
            else { _day = day; _month = month; }
            Draw();
        }

        private void DrawYears()
        {
            _years.Children.Clear();
            var years = _rows.Select(r => r.Day.Year).Distinct().OrderByDescending(y => y).ToList();
            if (years.Count == 0) return;
            _years.Children.Add(Year("Last year", 0));
            foreach (var y in years) _years.Children.Add(Year(y.ToString(CultureInfo.InvariantCulture), y));
        }

        private RadioButton Year(string text, int year)
        {
            var b = new RadioButton { Content = text, IsChecked = _year == year, Margin = new Thickness(6, 0, 0, 0), GroupName = "years" + GetHashCode() };
            b.SetResourceReference(StyleProperty, "Dyl.PillSmall");
            b.Checked += (s, e) => { if (_year != year) { _year = year; _day = null; Dispatcher.BeginInvoke(new Action(Draw)); } };
            return b;
        }

        /// <summary>
        /// The drawings of the day or the month picked, else of the last month with time:
        /// </summary>
        private void DrawDetails(List<Row> rows, DateTime from, DateTime to)
        {
            _list.Children.Clear();
            DateTime a, b;
            if (_day is DateTime d)
            {
                a = d;
                b = _month ? d.AddMonths(1).AddDays(-1) : d;
                _period.Text = _month ? d.ToString("MMMM yyyy", CultureInfo.InvariantCulture) : d.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture);
            }
            else
            {
                var last = rows.Where(r => r.Day >= from && r.Day <= to && Value(r) > 0).Select(r => r.Day).DefaultIfEmpty(DateTime.MinValue).Max();
                if (last == DateTime.MinValue) { _details.Visibility = Visibility.Collapsed; return; }
                a = new DateTime(last.Year, last.Month, 1);
                b = a.AddMonths(1).AddDays(-1);
                _period.Text = a.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            }

            _details.Visibility = Visibility.Visible;
            var by = rows.Where(r => r.Day >= a && r.Day <= b && Value(r) > 0).GroupBy(r => r.Path, StringComparer.OrdinalIgnoreCase)
                         .Select(g => (Path: g.Key, Seconds: g.Sum(r => Value(r)), Days: g.Select(r => r.Day).Distinct().Count(),
                                       Group: g.First().Group ?? "", Colour: g.First().Colour ?? ""))
                         .ToList();
            double total = by.Sum(x => x.Seconds);
            _summary.Text = by.Count == 0
                ? (IsEdits ? "No " + Unit(_measure).Many + "." : "No " + Of(_measure) + ".")
                : Say(total) + " in " + by.Count + (by.Count == 1 ? " drawing" : " drawings");

            // the drawings of a sheet set or a project under one line, its total (clicked: its
            // drawings shown under it), the others on their own, the most first:
            var items = by.GroupBy(x => x.Group, StringComparer.OrdinalIgnoreCase)
                          .SelectMany(g => g.Key.Length == 0
                              ? g.Select(x => (Group: "", Colour: "", Seconds: x.Seconds, Days: x.Days, Drawings: new[] { (x.Path, x.Seconds, x.Days) }.ToList()))
                              : new[]
                                {
                                    (Group: g.Key, Colour: g.First().Colour, Seconds: g.Sum(x => x.Seconds),
                                         Days: rows.Where(r => r.Day >= a && r.Day <= b && Value(r) > 0 && string.Equals(r.Group, g.Key, StringComparison.OrdinalIgnoreCase)).Select(r => r.Day).Distinct().Count(),
                                         Drawings: g.OrderByDescending(x => x.Seconds).Select(x => (x.Path, x.Seconds, x.Days)).ToList())
                                })
                          .OrderByDescending(x => x.Seconds).ToList();
            double most = items.Count > 0 ? items[0].Seconds : 1;
            foreach (var it in items.Take(8))
            {
                if (it.Group.Length == 0) { _list.Children.Add(Line(it.Drawings[0].Path, it.Seconds, it.Days, most, 0)); continue; }

                // (open when it is all the list holds: the graph scoped to it)
                bool single = items.Count == 1;
                bool open = single || _open.Contains(it.Group);
                var head = Line(null, it.Seconds, it.Days, most, 0);
                var key = it.Group;
                var title = new StackPanel { Orientation = Orientation.Horizontal, Cursor = Cursors.Hand, Background = Brushes.Transparent };
                var arrow = StartUi.Text(open ? "\u25BE" : "\u25B8", "Dyl.Muted", 11);
                arrow.Width = 12;
                arrow.VerticalAlignment = VerticalAlignment.Center;
                title.Children.Add(arrow);
                if (StartUi.Group(it.Group, it.Colour) is FrameworkElement grp)
                {
                    grp.Margin = new Thickness(0);
                    grp.VerticalAlignment = VerticalAlignment.Center;
                    if (grp is DockPanel dp) foreach (var t in dp.Children.OfType<TextBlock>()) { t.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Text"); t.FontSize = 12.5; t.FontWeight = FontWeights.SemiBold; }
                    title.Children.Add(grp);
                }

                title.Children.Add(Small("  " + it.Drawings.Count + (it.Drawings.Count == 1 ? " drawing" : " drawings"), new Thickness(0)));
                if (!single)
                {
                    title.ToolTip = open ? "Hide its drawings" : "Show its drawings";
                    title.MouseLeftButtonUp += (o, e) => { if (!_open.Remove(key)) _open.Add(key); Draw(); };
                }

                head.Children.Add(title);
                _list.Children.Add(head);
                if (open)
                    foreach (var dw in it.Drawings) _list.Children.Add(Line(dw.Path, dw.Seconds, dw.Days, most, 26));
            }

            if (items.Count > 8) _list.Children.Add(Small("... and " + (items.Count - 8) + " more", new Thickness(0, 4, 0, 0)));
        }

        /// <summary>
        /// A line of the list: its time (and days), a bar against the most, and the drawing
        /// (a link that opens it), indented under its sheet set or project; no drawing: the
        /// caller adds its title.
        /// </summary>
        private DockPanel Line(string path, double value, int days, double most, double indent)
        {
            var line = new DockPanel { Margin = new Thickness(indent, 4, 0, 0) };
            var bar = new Border { Width = 90, Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            bar.SetResourceReference(Border.BackgroundProperty, "Dyl.Hover");
            var fill = new Border { Width = Math.Max(4, 90 * value / Math.Max(1, most)), HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(3) };
            fill.SetResourceReference(Border.BackgroundProperty, "Dyl.Accent");
            if (indent > 0) fill.Opacity = 0.6;
            bar.Child = fill;
            var time = StartUi.Text(Say(value) + (_month || _day == null ? (days > 1 ? ", " + days + " days" : ", 1 day") : ""), "Dyl.Muted", 12);
            time.Width = 120;
            time.TextAlignment = TextAlignment.Right;
            DockPanel.SetDock(bar, Dock.Right);
            DockPanel.SetDock(time, Dock.Right);
            line.Children.Add(bar);
            line.Children.Add(time);
            if (path != null)
            {
                var name = StartUi.Link(StartUi.Name(path), () => Opened?.Invoke(path, false));
                name.ToolTip = path;
                line.Children.Add(name);
            }

            return line;
        }

        /// <summary>
        /// a row: its numbers by field (1, 3 to 9), its drawing, group and colour:
        /// </summary>
        private struct Row
        {
            public DateTime Day; public double[] V; public string Path;
public string Group;
public string Colour;
        }
    }

    // ---- the columns picked ----

    /// <summary>
    /// &lt;agl:ColumnChoice x:Name="pnc" Target="pin" Choices="1,2,3,4"/&gt;: the columns of the cards
    /// of Target (an IColumns), as small pills; its value the columns picked ("" or 0: as many
    /// as fit), given by the plugin, Picked raised when the user picks one (to keep it).
    /// </summary>
    public class ColumnChoice : ContentControl
    {
        public static readonly DependencyProperty TargetProperty = DependencyProperty.Register("Target", typeof(string), typeof(ColumnChoice));
        public static readonly DependencyProperty ChoicesProperty = DependencyProperty.Register("Choices", typeof(string), typeof(ColumnChoice), new PropertyMetadata("1,2,3,4"));

        private readonly StackPanel _pills = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        private IColumns _target;
        private int _value = -1;
        private string _built;

        public ColumnChoice()
        {
            Focusable = false;
            ToolTip = "Columns";
            Content = _pills;
        }

        public event Action<int> Picked;

        public string Target { get => (string)GetValue(TargetProperty); set => SetValue(TargetProperty, value); }
        public string Choices { get => (string)GetValue(ChoicesProperty); set => SetValue(ChoicesProperty, value); }

        public void Attach(Func<string, FrameworkElement> find, string value)
        {
            _target = find(Target ?? "") as IColumns;
            int.TryParse(value ?? "", NumberStyles.Integer, CultureInfo.InvariantCulture, out int n);
            Build();
            Set(n, false);
        }

        private void Build()
        {
            if (_built == Choices) return;
            _built = Choices;
            _pills.Children.Clear();
            var icon = StartUi.Text("Columns", "Dyl.Muted", 11.5);
            icon.VerticalAlignment = VerticalAlignment.Center;
            icon.Margin = new Thickness(0, 0, 2, 0);
            _pills.Children.Add(icon);
            foreach (var c in (Choices ?? "").Split(','))
            {
                if (int.TryParse(c.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0)
                {
                    var b = new RadioButton { Content = n.ToString(CultureInfo.InvariantCulture), Tag = n, Margin = new Thickness(4, 0, 0, 0), GroupName = "cols" + GetHashCode() };
                    b.SetResourceReference(StyleProperty, "Dyl.PillSmall");
                    b.Checked += (s, e) => Set((int)((RadioButton)s).Tag, true);
                    _pills.Children.Add(b);
                }
            }
        }

        private void Set(int n, bool picked)
        {
            if (n == _value && !picked) return;
            bool changed = n != _value;
            _value = n;
            foreach (var b in _pills.Children.OfType<RadioButton>()) b.IsChecked = (int)b.Tag == n;
            if (_target != null) _target.Columns = n;
            if (picked && changed) Picked?.Invoke(n);
        }
    }

    static partial class StartUi
    {
        /// <summary>
        /// The shape of every picture of a drawing on the page (its width / its height): the
        /// tiles and the cards are cut to it, a picture filling its frame (Previews.cs makes
        /// the pictures chosen in it, Frame.cs frames a picture of another shape):
        /// </summary>
        public const double PreviewAspect = 1.6;

        public const string RowsSuffix = "/rows";

        public static string F(string[] r, int k) => r.Length > k ? r[k] ?? "" : "";

        public static TextBlock Text(string text, string brush = null, double size = 0, bool bold = false)
        {
            var t = new TextBlock { Text = text ?? "", TextTrimming = TextTrimming.CharacterEllipsis };
            if (brush != null) t.SetResourceReference(TextBlock.ForegroundProperty, brush);
            if (size > 0) t.FontSize = size;
            if (bold) t.FontWeight = FontWeights.SemiBold;
            return t;
        }

        /// <summary>
        /// A card that shows (click) or opens (double click) what it is: the first click of a
        /// double click shows it, the second opens it; Enter opens it too.
        /// </summary>
        public static void ClickOrOpen(Button b, Action click, Action open)
        {
            b.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 1) click();
                else if (e.ClickCount == 2) open();
                if (e.ClickCount <= 2) { b.Focus(); e.Handled = true; }
            };
            b.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) { open(); e.Handled = true; } };
        }

        /// <summary>
        /// The sheet set or project of a drawing: a dot of its colour (#RRGGBB, as its file tabs)
        /// and its name; null when it has none:
        /// </summary>
        public static FrameworkElement Group(string name, string colour)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var line = new DockPanel { Margin = new Thickness(0, 3, 0, 0) };
            var dot = new System.Windows.Shapes.Ellipse { Width = 8, Height = 8, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            try { dot.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colour)); }
            catch { dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Dyl.Accent"); }
            DockPanel.SetDock(dot, Dock.Left);
            line.Children.Add(dot);
            line.Children.Add(Text(name, "Dyl.Muted", 11.5));
            return line;
        }

        /// <summary>
        /// A title that goes on a second line when it is too long for one (cut after the second):
        /// </summary>
        public static TextBlock Title(string text, string brush = null, double size = 0, bool bold = false)
        {
            var t = Text(text, brush, size, bold);
            t.TextWrapping = TextWrapping.Wrap;
            t.MaxHeight = Math.Ceiling((size > 0 ? size : 12) * 1.34 * 2) + 1;
            return t;
        }

        public static MenuItem MenuOf(string text, Action run, bool on = true)
        {
            var m = new MenuItem { Header = text, IsEnabled = on };
            m.Click += (s, e) => run();
            return m;
        }

        /// <summary>
        /// The items of a menu that give a drawing a picture of the user's choice: an image,
        /// the area of the drawing (area: a drawing found), or its own preview again:
        /// </summary>
        public static void PreviewItems(ContextMenu menu, string path, bool area, Func<string, bool> has, Action<string, string> run)
        {
            if (run == null) return;
            menu.Items.Add(new Separator());
            menu.Items.Add(MenuOf("Choose preview picture...", () => run(path, "Picture")));
            if (!path.EndsWith(".dst", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".apj", StringComparison.OrdinalIgnoreCase))
                menu.Items.Add(MenuOf("Set preview area...", () => run(path, "Area"), area));
            menu.Items.Add(MenuOf("Use its own preview", () => run(path, "Own"), has?.Invoke(path) == true));
        }

        /// <summary>
        /// A text that acts as a link (Accent, underlined under the mouse):
        /// </summary>
        public static TextBlock Link(string text, Action run, string brush = "Dyl.Accent")
        {
            var t = Text(text, brush);
            t.Cursor = Cursors.Hand;
            t.MouseEnter += (s, e) => t.TextDecorations = TextDecorations.Underline;
            t.MouseLeave += (s, e) => t.TextDecorations = null;
            t.MouseLeftButtonUp += (s, e) => { e.Handled = true; run(); };
            return t;
        }

        /// <summary>
        /// The picture of a .png file (read at once, the file left free), null when it cannot:
        /// </summary>
        public static ImageSource Thumb(string file)
        {
            if (string.IsNullOrEmpty(file) || !System.IO.File.Exists(file)) return null;
            try
            {
                var bi = new BitmapImage();
                bi.BeginInit();
                bi.CacheOption = BitmapCacheOption.OnLoad;
                bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bi.UriSource = new Uri(System.IO.Path.GetFullPath(file));
                bi.EndInit();
                bi.Freeze();
                return bi;
            }
            catch { return null; }
        }

        /// <summary>
        /// A drawing without a picture: a sheet with its corner folded, in the muted ink; a sheet
        /// set: three sheets; a project: a folder.
        /// </summary>
        public static UIElement Glyph(string kind, double scale = 1)
        {
            string data = kind == "Sheet set"
                ? "M 6,0 L 30,0 L 30,30 M 3,3 L 27,3 L 27,33 M 0,6 L 18,6 L 24,12 L 24,38 L 0,38 Z"
                : kind == "Project"
                ? "M 0,6 L 0,34 L 38,34 L 38,10 L 17,10 L 13,4 L 2,4 Z M 0,14 L 38,14"
                : "M 0,0 L 22,0 L 30,8 L 30,38 L 0,38 Z M 22,0 L 22,8 L 30,8";
            var p = new Path
            {
                Data = Geometry.Parse(data),
                StrokeThickness = 1.4,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 40 * scale, Height = 40 * scale,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(6 * scale),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            p.SetResourceReference(Shape.StrokeProperty, "Dyl.Muted");
            return p;
        }

        /// <summary>
        /// "3 h 05", "12 min", "&lt; 1 min":
        /// </summary>
        public static string Dur(double seconds)
        {
            long m = (long)Math.Round(seconds / 60);
            if (m < 1) return seconds > 0 ? "< 1 min" : "0 min";
            if (m < 60) return m + " min";
            return (m / 60) + " h " + (m % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The cards of a row as wide as it, all alike: as many as fit at their least width
        /// min, with a gap after each (the panel is given a margin of -gap on its right, so the
        /// last card of a row ends at the edge of the column); each card resized by size when
        /// given (a picture that follows its width). Gives how many fit in a row:
        /// columns &gt; 0: that many in a row, whatever their width.
        /// </summary>
        public static int FillRow(WrapPanel panel, double min, double gap, Action<FrameworkElement, double> size = null, int columns = 0)
        {
            double w = panel.ActualWidth;
            if (w <= 0) return 0;
            int n = columns > 0 ? columns : Math.Max(1, (int)Math.Floor(w / (min + gap)));
            double each = Math.Floor((w / n) - gap);
            foreach (UIElement c in panel.Children)
            {
                if (c is FrameworkElement f && Math.Abs(f.Width - each) > 0.5)
                {
                    f.Width = each;
                    size?.Invoke(f, each);
                }
            }

            return n;
        }

        /// <summary>
        /// The name of a drawing and its folder:
        /// </summary>
        public static string Name(string path)
        {
            try { return System.IO.Path.GetFileNameWithoutExtension(path); } catch { return path; }
        }

        public static string Dir(string path)
        {
            try { return System.IO.Path.GetDirectoryName(path) ?? ""; } catch { return ""; }
        }
    }

    /// <summary>
    /// ---- the templates ----
    /// </summary>
    public class TemplateList : ContentControl, IShowsRows
    {
        private readonly StackPanel _list = new StackPanel();

        private List<string[]> _rows;

        public TemplateList()
        {
            Focusable = false;
            var stack = new StackPanel();
            stack.Children.Add(_list);
            var more = StartUi.Link("Browse templates...", () => Browse?.Invoke());
            more.Margin = new Thickness(2, 8, 0, 0);
            stack.Children.Add(more);
            Content = stack;
        }

        /// <summary>
        /// A drawing to start from a template (its path), the templates to browse:
        /// </summary>
        public event Action<string> New;

        public event Action Browse;

        public void Attach(Func<string, FrameworkElement> find, List<string[]> rows)
        {
            if (rows == null || (_rows != null && RecentDrawings.Same(_rows, rows))) return;
            _rows = rows.Select(r => (string[])r.Clone()).ToList();
            _list.Children.Clear();
            if (rows.Count == 0) _list.Children.Add(StartUi.Text("No template in the template folder.", "Dyl.Muted", 12));
            foreach (var r in rows)
            {
                string path = StartUi.F(r, 0);
                var name = StartUi.Title(StartUi.F(r, 1));
                var line = new DockPanel();
                if (StartUi.F(r, 2) == "1")
                {
                    var tag = StartUi.Text("default", "Dyl.Muted", 11);
                    tag.VerticalAlignment = VerticalAlignment.Top;
                    tag.Margin = new Thickness(6, 1, 0, 0);
                    DockPanel.SetDock(tag, Dock.Right);
                    line.Children.Add(tag);
                }

                line.Children.Add(name);
                var b = new Button { Content = line, ToolTip = path, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 0, 2) };
                b.SetResourceReference(StyleProperty, "Dyl.Row");
                b.Click += (s, e) => New?.Invoke(path);
                _list.Children.Add(b);
            }
        }
    }

    /// <summary>
    /// ---- the tasks of the projects ----
    /// </summary>
    public class ProjectTasks : ContentControl, IShowsRows
    {
        private readonly StackPanel _cards = new StackPanel();

        private readonly TextBlock _empty = new TextBlock { TextWrapping = TextWrapping.Wrap };
        private List<string[]> _rows;

        public ProjectTasks()
        {
            Focusable = false;
            _empty.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            var stack = new StackPanel();
            stack.Children.Add(_empty);
            stack.Children.Add(_cards);
            Content = stack;
        }

        /// <summary>
        /// A task added (project, text), checked or not (project, id, done), deleted (project, id):
        /// </summary>
        public event Action<string, string> Added;

        public event Action<string, string, bool> Checked;

        public event Action<string, string> Removed;

        /// <summary>
        /// Its tasks kept with the project (project, true) or by the user (false):
        /// </summary>
        public event Action<string, bool> Shared;

        public void Attach(Func<string, FrameworkElement> find, List<string[]> rows)
        {
            if (rows == null || (_rows != null && RecentDrawings.Same(_rows, rows))) return;
            _rows = rows.Select(r => (string[])r.Clone()).ToList();
            _cards.Children.Clear();
            _empty.Text = rows.Count == 0 ? "Pin a project or a sheet set to keep its tasks here." : "";
            _empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var g in rows.GroupBy(r => StartUi.F(r, 0), StringComparer.OrdinalIgnoreCase))
            {
                _cards.Children.Add(Card(g.Key, StartUi.F(g.First(), 1), StartUi.F(g.First(), 2), StartUi.F(g.First(), 6),
                                         StartUi.F(g.First(), 7) == "1", g.Where(r => StartUi.F(r, 3).Length > 0).ToList()));
            }
        }

        private Border Card(string project, string name, string kind, string error, bool shared, List<string[]> tasks)
        {
            int done = tasks.Count(t => StartUi.F(t, 4) == "1");
            var stack = new StackPanel();
            var head = new DockPanel();
            var badge = StartUi.Text(shared ? kind + ", shared" : kind, "Dyl.Muted", 11);
            badge.ToolTip = shared ? "Its tasks are kept with the " + kind.ToLowerInvariant() + ": everyone who opens it sees them." : "Its tasks are kept on this computer.";
            badge.VerticalAlignment = VerticalAlignment.Top;
            badge.Margin = new Thickness(8, 2, 0, 0);
            DockPanel.SetDock(badge, Dock.Right);
            head.Children.Add(badge);
            var title = StartUi.Title(name, "Dyl.Heading", 13, true);
            title.ToolTip = project;
            head.Children.Add(title);
            stack.Children.Add(head);

            // the progress: the tasks done of all of them
            var bar = new Border { Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 8, 0, 0) };
            bar.SetResourceReference(Border.BackgroundProperty, "Dyl.Hover");
            var fill = new Border { CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left };
            fill.SetResourceReference(Border.BackgroundProperty, "Dyl.Accent");
            bar.Child = fill;
            double part = tasks.Count == 0 ? 0 : (double)done / tasks.Count;
            bar.SizeChanged += (s, e) => fill.Width = Math.Max(0, e.NewSize.Width * part);
            stack.Children.Add(bar);
            var count = StartUi.Text(tasks.Count == 0 ? "No task yet" : done + " of " + tasks.Count + " done" + (done == tasks.Count ? "" : ", " + (int)Math.Round(part * 100) + " %"), "Dyl.Muted", 11.5);
            count.Margin = new Thickness(0, 4, 0, 4);
            stack.Children.Add(count);
            if (error.Length > 0)
            {
                var err = StartUi.Text(error, "Dyl.ErrorText", 11.5);
                err.TextWrapping = TextWrapping.Wrap;
                stack.Children.Add(err);
            }

            // the tasks to do first, then those done
            foreach (var t in tasks.OrderBy(t => StartUi.F(t, 4) == "1" ? 1 : 0))
            {
                string id = StartUi.F(t, 3);
                bool on = StartUi.F(t, 4) == "1";
                var text = new TextBlock { Text = StartUi.F(t, 5), TextWrapping = TextWrapping.Wrap };
                if (on) { text.TextDecorations = TextDecorations.Strikethrough; text.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted"); }
                var cb = new CheckBox { Content = text, IsChecked = on, Margin = new Thickness(0, 3, 0, 0) };
                cb.Click += (s, e) => Checked?.Invoke(project, id, cb.IsChecked == true);
                var menu = new ContextMenu();
                menu.Items.Add(StartUi.MenuOf("Delete", () => Removed?.Invoke(project, id)));
                cb.ContextMenu = menu;
                stack.Children.Add(cb);
            }

            // the box to add one, its hint while it is empty:
            var add = new TextBox { Padding = new Thickness(4, 3, 4, 3) };
            var hint = StartUi.Text("Add a task, then Enter", "Dyl.Muted", 12);
            hint.Margin = new Thickness(7, 0, 0, 0);
            hint.VerticalAlignment = VerticalAlignment.Center;
            hint.IsHitTestVisible = false;
            add.TextChanged += (s, e) => hint.Visibility = add.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            var box = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            box.Children.Add(add);
            box.Children.Add(hint);
            add.KeyDown += (s, e) =>
            {
                if (e.Key != Key.Enter || string.IsNullOrWhiteSpace(add.Text)) return;
                e.Handled = true;
                string txt = add.Text.Trim();
                add.Text = "";
                Added?.Invoke(project, txt);
            };
            stack.Children.Add(box);
            var card = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 10, 12, 12), Margin = new Thickness(0, 0, 0, 10) };
            card.SetResourceReference(Border.BorderBrushProperty, "Dyl.Border");
            card.SetResourceReference(Border.BackgroundProperty, "Dyl.Surface");
            card.Child = stack;

            // where its tasks are kept, picked by its right-click menu:
            var where = new MenuItem { Header = "Keep tasks with the " + kind.ToLowerInvariant(), IsCheckable = true, IsChecked = shared };
            where.Click += (s, e) => Shared?.Invoke(project, !shared);
            card.ContextMenu = new ContextMenu { Items = { where } };
            return card;
        }
    }
}
