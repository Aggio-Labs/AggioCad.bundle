// Gallery.cs - AggioCad.Windows: a gallery of tiles, each a hatch preview and its name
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
// <agl:Gallery x:Name="gal" Group="grp" Pills="pills" Recent="Recent" Kinds="kinds"
//              Methods="mths" Search="find" Count="cnt"/>:
// its items are the list of its key (gal/list), one a tile, its fields divided by tabs:
//   name, group, spec (see HatchTile), rank (optional: 1 for the item used last, 2 the one
//   before...), kind (a pill of Kinds), methods (the values of the methods it can be drawn
//   with, divided by commas, "" for Ask when drawn), default (its method), edit (what its
//   right-click menu edits, see EditText: "" none)
// The tiles shown are filtered in the window itself, with no call to the Lisp:
//   Group   the ComboBox of the groups (its first item, All: every group), the value the Lisp
//           gets back; it may be hidden (Visibility="Collapsed") when the pills show it
//   Pills   a Panel the gallery fills with a pill (Dyl.Pill) for each group of that ComboBox
//           that has tiles, All first: a pill picked picks its group
//   Recent  the group of the ComboBox that shows the items with a rank, the last used first
//           (its pill only when there are some)
//   Kinds   a Panel the gallery fills with a pill for All and each kind of its list <key>/kinds
//           (given as "gal/kinds/list"); it filters the tiles with the group
//   Search  the TextBox of the text typed (in the name or the group, any case)
//   Count   the TextBlock saying how many are shown (its Tag: "preset,presets")
//   Scale   the ComboBox of the drawing scales the tiles are shown at, its drawing scale
//           for each of its items in the list <key>/scales (given as "gal/scales/list":
//           1:50 -> "50"): the hatches that follow the drawing scale are shown at the one
//           picked (HatchTile.DrawScale), as soon as it is picked, with no call to the Lisp
//   Sort    the ComboBox of the order of the tiles, in the window itself: its first item the
//           tiles used last first (by rank), then the others in the order of the list; its
//           second by name; its third by kind (in the order of the kinds), then group and
//           name. The Recent group always shows the last used first.
// A tile clicked is selected: the key gets its index ("-1": none), and the Panel named by
// Methods a pill for each method of the tile (the list <key>/methods, given as
// "gal/methods/list": "value<TAB>label<TAB>tooltip", in their order), its default method picked; the method picked is the value of the key
// "<key>.method". A tile double-clicked closes the window with its index and its method: the
// status 1, or the Win.Close of the gallery; with DrawOnMethod="True", a pill of a method
// clicked does the same (the Quick Draw Gallery: picking a method draws); with
// DrawOnClick="True", a tile clicked once does (the Quick Shape tab of the Gallery: its
// presets have no method). Two galleries can share one window, each its own Group, Pills,
// Count and Win.Close, the one of the tab picked shown (Win.VisibleBy): they may share the
// Search and the Scale.
// EditText="Edit hatch preset" EditClose="3": a tile right-clicked has a menu of that one
// item, greyed out when its edit field is empty; clicked, it closes the window with the index
// of the tile and the status EditClose (the Quick Draw Gallery: the Manager opened on the
// hatch preset of the tile).
// The Search box has the keyboard focus as the window opens, so the name of a preset can be
// typed at once (FocusSearch, once, when the window is first active).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace AggioCad.Windows
{
    public class Gallery : ContentControl
    {
        public static readonly DependencyProperty GroupProperty = DependencyProperty.Register("Group", typeof(string), typeof(Gallery));
        public static readonly DependencyProperty PillsProperty = DependencyProperty.Register("Pills", typeof(string), typeof(Gallery));
        public static readonly DependencyProperty RecentProperty = DependencyProperty.Register("Recent", typeof(string), typeof(Gallery));
        public static readonly DependencyProperty KindsProperty = DependencyProperty.Register("Kinds", typeof(string), typeof(Gallery));
        public static readonly DependencyProperty MethodsProperty = DependencyProperty.Register("Methods", typeof(string), typeof(Gallery));
        public static readonly DependencyProperty SearchProperty = DependencyProperty.Register("Search", typeof(string), typeof(Gallery));
        public static readonly DependencyProperty CountProperty = DependencyProperty.Register("Count", typeof(string), typeof(Gallery));
        public static readonly DependencyProperty ScaleProperty = DependencyProperty.Register("Scale", typeof(string), typeof(Gallery));
        public static readonly DependencyProperty SortProperty = DependencyProperty.Register("Sort", typeof(string), typeof(Gallery));

        public static readonly DependencyProperty DrawOnMethodProperty = DependencyProperty.Register("DrawOnMethod", typeof(bool), typeof(Gallery));

        public static readonly DependencyProperty DrawOnClickProperty = DependencyProperty.Register("DrawOnClick", typeof(bool), typeof(Gallery));

        public static readonly DependencyProperty EditTextProperty = DependencyProperty.Register("EditText", typeof(string), typeof(Gallery));

        public static readonly DependencyProperty EditCloseProperty = DependencyProperty.Register("EditClose", typeof(int), typeof(Gallery), new PropertyMetadata(3));

        public static readonly DependencyProperty TileWidthProperty = DependencyProperty.Register("TileWidth", typeof(double), typeof(Gallery), new PropertyMetadata(150.0));

        private static readonly StringComparison Ic = StringComparison.CurrentCultureIgnoreCase;
        private readonly WrapPanel _panel = new WrapPanel();
        private readonly List<Item> _items = new List<Item>();
        private readonly List<RadioButton> _pills = new List<RadioButton>();
        private readonly List<RadioButton> _kinds = new List<RadioButton>();
        private List<string[]> _methods = new List<string[]>();
        private ComboBox _group;
        private ComboBox _scale;
        private ComboBox _sort;
        private List<string> _kindOrder = new List<string>();
        private string _order;
        private List<double> _scales = new List<double>();
        private TextBox _search;
        private TextBlock _count;
        private Panel _mths;
        private string _kind;
        private Item _sel;
        private string _method = "";

        private bool _focused;

        public Gallery()
        {
            Focusable = false;
            Content = new ScrollViewer
            {
                Content = _panel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false,
                Padding = new Thickness(0, 0, 4, 0),
            };
            Loaded += (a, b) => FocusSearch();
        }

        /// <summary>
        /// A tile selected (its index, -1 none) or its method picked (its value):
        /// </summary>
        public event Action<int, string> Selected;

        /// <summary>
        /// A tile double-clicked: its index and its method:
        /// </summary>
        public event Action<int, string> Picked;

        /// <summary>
        /// The item of the right-click menu of a tile clicked: its index:
        /// </summary>
        public event Action<int> Edit;

        public string Sort { get => (string)GetValue(SortProperty); set => SetValue(SortProperty, value); }
        public string Scale { get => (string)GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }

        public bool DrawOnMethod { get => (bool)GetValue(DrawOnMethodProperty); set => SetValue(DrawOnMethodProperty, value); }

        public bool DrawOnClick { get => (bool)GetValue(DrawOnClickProperty); set => SetValue(DrawOnClickProperty, value); }

        public string EditText { get => (string)GetValue(EditTextProperty); set => SetValue(EditTextProperty, value); }

        public int EditClose { get => (int)GetValue(EditCloseProperty); set => SetValue(EditCloseProperty, value); }

        public string Group { get => (string)GetValue(GroupProperty); set => SetValue(GroupProperty, value); }
        public string Pills { get => (string)GetValue(PillsProperty); set => SetValue(PillsProperty, value); }
        public string Recent { get => (string)GetValue(RecentProperty); set => SetValue(RecentProperty, value); }
        public string Kinds { get => (string)GetValue(KindsProperty); set => SetValue(KindsProperty, value); }
        public string Methods { get => (string)GetValue(MethodsProperty); set => SetValue(MethodsProperty, value); }
        public string Search { get => (string)GetValue(SearchProperty); set => SetValue(SearchProperty, value); }
        public string Count { get => (string)GetValue(CountProperty); set => SetValue(CountProperty, value); }
        public double TileWidth { get => (double)GetValue(TileWidthProperty); set => SetValue(TileWidthProperty, value); }

        /// <summary>
        /// The tiles of the items, and the controls that filter them (find: a control of the
        /// window by its name; list: a list given by the Lisp, by its key):
        /// </summary>
        internal void Attach(Func<string, FrameworkElement> find, Func<string, IList<string>> list)
        {
            var items = list(Name);
            _panel.Children.Clear();
            _items.Clear();
            _sel = null;
            _method = "";
            for (int i = 0; i < (items?.Count ?? 0); i++)
            {
                var f = (items[i] ?? "").Split('\t');
                string F(int k) => f.Length > k ? f[k] : "";
                int.TryParse(F(3), NumberStyles.Integer, CultureInfo.InvariantCulture, out int rank);
                var it = new Item
                {
                    Name = F(0), Group = F(1), Index = i, Rank = rank > 0 ? rank : 0, Kind = F(4),
                    Methods = f.Length > 5 ? f[5].Split(',') : new string[0], Default = F(6), Edit = F(7),
                };
                it.Tile = Tile(it, F(2));
                it.Hatch = (HatchTile)((StackPanel)it.Tile.Content).Children[0];
                _items.Add(it);
                _panel.Children.Add(it.Tile);
            }

            _methods = (list(Name + "/methods") ?? new List<string>()).Select(m => (m ?? "").Split('\t')).ToList();
            if (_group != null) _group.SelectionChanged -= OnFilter;
            if (_sort != null) _sort.SelectionChanged -= OnFilter;
            _sort = find(Sort ?? "") as ComboBox;
            if (_sort != null) _sort.SelectionChanged += OnFilter;
            _kindOrder = (list(Name + "/kinds") ?? new List<string>()).ToList();
            _order = null;
            if (_scale != null) _scale.SelectionChanged -= OnScale;
            _scale = find(Scale ?? "") as ComboBox;
            _scales = (list(Name + "/scales") ?? new List<string>())
                .Select(s => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0).ToList();
            if (_scale != null) _scale.SelectionChanged += OnScale;
            OnScale(null, null);
            if (_search != null) _search.TextChanged -= OnFilter;
            _group = find(Group ?? "") as ComboBox;
            _search = find(Search ?? "") as TextBox;
            _count = find(Count ?? "") as TextBlock;
            _mths = find(Methods ?? "") as Panel;
            if (_group != null) _group.SelectionChanged += OnFilter;
            if (_search != null) _search.TextChanged += OnFilter;
            MakePills(find(Pills ?? "") as Panel);
            MakeKinds(find(Kinds ?? "") as Panel, list(Name + "/kinds"));
            ShowMethods();
            Filter();
        }

        /// <summary>
        /// The tile of the item i selected (as the Lisp gives it, a sample: -1 none):
        /// </summary>
        internal void SelectIndex(int i) => Select(i >= 0 && i < _items.Count ? _items[i] : null);

        /// <summary>
        /// The Search box given the keyboard focus, once, when the window is active (now, or
        /// as soon as it is: a dialog is activated before its content is loaded), after the
        /// layout of the window (Fit.cs wraps it in a ScrollViewer) at the priority of input:
        /// </summary>
        private void FocusSearch()
        {
            var w = Window.GetWindow(this);
            if (_focused || w == null) return;
            void Go()
            {
                if (_focused || _search == null || !_search.IsVisible || !_search.IsEnabled) return;
                _focused = true;
                _search.Focus();
                Keyboard.Focus(_search);
                _search.SelectAll();
            }

            void Later() => Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, (Action)Go);
            if (w.IsActive) { Later(); return; }
            EventHandler act = null;
            act = (a, b) => { w.Activated -= act; Later(); };
            w.Activated += act;
        }

        private RadioButton Pill(string text, string group, Action picked, string tip = null, string style = "Dyl.Pill")
        {
            var p = new RadioButton { Content = text, GroupName = group, ToolTip = string.IsNullOrEmpty(tip) ? null : tip };
            p.SetResourceReference(StyleProperty, style);
            p.Checked += (s, e) => picked();
            return p;
        }

        private string Gname(string what) => what + GetHashCode().ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// A pill for All, for each group with tiles, and for the recent items when there are
        /// some, in the order of the ComboBox (the groups of the Preset Groups window):
        /// </summary>
        private void MakePills(Panel host)
        {
            _pills.Clear();
            if (host == null || _group == null) return;
            host.Children.Clear();
            for (int i = 0; i < _group.Items.Count; i++)
            {
                string g = _group.Items[i] as string ?? "";
                bool has = i == 0
                           || (IsRecent(g) ? _items.Any(x => x.Rank > 0) : _items.Any(x => string.Equals(x.Group, g, Ic)));
                if (!has) continue;
                int idx = i;
                var p = Pill(g, Gname("pills"), () => { if (_group.SelectedIndex != idx) _group.SelectedIndex = idx; });
                p.Tag = idx;
                _pills.Add(p);
                host.Children.Add(p);
            }
        }

        /// <summary>
        /// A pill for All and for each kind, in the order of its list (each one, even without a
        /// tile, so the kinds read the same in every group):
        /// </summary>
        private void MakeKinds(Panel host, IList<string> kinds)
        {
            _kinds.Clear();
            _kind = null;
            if (host == null) return;
            host.Children.Clear();
            var all = new List<string> { null };
            all.AddRange(kinds ?? new List<string>());
            if (all.Count < 2) return;
            foreach (var k in all)
            {
                string kind = k;
                var p = Pill(k ?? "All", Gname("kinds"), () => { _kind = kind; Filter(); });
                p.Tag = kind;
                _kinds.Add(p);
                host.Children.Add(p);
            }

            _kinds[0].IsChecked = true;
        }

        private bool IsRecent(string g) => !string.IsNullOrEmpty(Recent) && string.Equals(g, Recent, Ic);

        private Button Tile(Item it, string spec)
        {
            var hatch = new HatchTile { Spec = spec, Height = 74, Radius = 5 };
            hatch.SetResourceReference(HatchTile.InkProperty, "Dyl.Text");
            hatch.SetResourceReference(HatchTile.FillProperty, "Dyl.Input");
            hatch.SetResourceReference(HatchTile.LabelBackProperty, "Dyl.Surface");
            var title = new TextBlock { Text = it.Name, Margin = new Thickness(2, 7, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var sub = new TextBlock { Text = it.Group, Margin = new Thickness(2, 1, 0, 0), FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            var stack = new StackPanel();
            stack.Children.Add(hatch);
            stack.Children.Add(title);
            stack.Children.Add(sub);
            var b = new Button { Content = stack, Width = TileWidth, ToolTip = it.Name };
            b.SetResourceReference(StyleProperty, "Dyl.Tile");

            // a tile clicked is selected (DrawOnClick: drawn), double-clicked drawn:
            b.Click += (s, e) => { Select(it); if (DrawOnClick) Picked?.Invoke(it.Index, _method); };
            b.MouseDoubleClick += (s, e) => { if (e.ChangedButton == MouseButton.Left && !DrawOnClick) { Select(it); Picked?.Invoke(it.Index, _method); } };
            if (!string.IsNullOrEmpty(EditText))
            {
                var m = new MenuItem { Header = EditText, IsEnabled = !string.IsNullOrEmpty(it.Edit) };
                m.Click += (s, e) => { Select(it); Edit?.Invoke(it.Index); };
                b.ContextMenu = new ContextMenu();
                b.ContextMenu.Items.Add(m);

                // the tile right-clicked is the one selected, as in a list:
                b.ContextMenuOpening += (s, e) => Select(it);
            }

            return b;
        }

        /// <summary>
        /// The tile selected (null: none), its default method picked:
        /// </summary>
        private void Select(Item it)
        {
            if (it == _sel) return;
            if (_sel != null) _sel.Tile.Tag = null;
            _sel = it;
            if (_sel != null) _sel.Tile.Tag = "sel";
            _method = _sel == null ? "" : _sel.Methods.Contains(_sel.Default) ? _sel.Default : _sel.Methods.FirstOrDefault() ?? "";
            ShowMethods();
            Selected?.Invoke(_sel?.Index ?? -1, _method);
        }

        /// <summary>
        /// The pills of the methods of the tile selected, its method picked:
        /// </summary>
        private void ShowMethods()
        {
            if (_mths == null) return;
            _mths.Children.Clear();
            if (_sel == null) return;
            foreach (var m in _methods.Where(m => _sel.Methods.Contains(m[0])))
            {
                string val = m[0];
                var p = Pill(m.Length > 1 ? m[1] : val, Gname("mths"), () =>
                {
                    if (_method == val) return;
                    _method = val;
                    Selected?.Invoke(_sel?.Index ?? -1, _method);
                }, m.Length > 2 ? m[2] : null, "Dyl.PillSmall");
                p.IsChecked = val == _method;

                // a method clicked draws the tile with it (its pill checked or not):
                if (DrawOnMethod) p.Click += (s, e) => { var it = _sel; if (it == null) return; _method = val; Picked?.Invoke(it.Index, val); };
                _mths.Children.Add(p);
            }
        }

        private void OnFilter(object sender, EventArgs e) => Filter();

        /// <summary>
        /// The items in the order sort (see Sort): 0 the used last first, then the order of the
        /// list; 1 by name; 2 by kind (in the order of the kinds, the others after), group, name:
        /// </summary>
        private IEnumerable<Item> Ordered(int sort)
        {
            var cmp = StringComparer.CurrentCultureIgnoreCase;
            switch (sort)
            {
                case 1:
                    return _items.OrderBy(x => x.Name, cmp).ThenBy(x => x.Index);
                case 2:
                    return _items.OrderBy(x => KindRank(x.Kind)).ThenBy(x => x.Kind, cmp).ThenBy(x => x.Group, cmp)
                                 .ThenBy(x => x.Name, cmp).ThenBy(x => x.Index);
                default:
                    return _items.Where(x => x.Rank > 0).OrderBy(x => x.Rank).Concat(_items.Where(x => x.Rank == 0));
            }
        }

        private int KindRank(string kind)
        {
            int i = _kindOrder.FindIndex(k => string.Equals(k, kind, Ic));
            return i < 0 ? int.MaxValue : i;
        }

        /// <summary>
        /// The tiles shown at the drawing scale picked (none: as their Spec says):
        /// </summary>
        private void OnScale(object sender, EventArgs e)
        {
            int i = _scale?.SelectedIndex ?? -1;
            double ds = i >= 0 && i < _scales.Count ? _scales[i] : 0;
            foreach (var it in _items) it.Hatch.DrawScale = ds > 0 ? ds : 0;
        }

        private void Filter()
        {
            int sel = _group?.SelectedIndex ?? -1;
            string grp = sel > 0 ? _group.SelectedItem as string : null;
            bool recent = grp != null && IsRecent(grp);
            foreach (var p in _pills) p.IsChecked = (int)p.Tag == Math.Max(sel, 0);

            // The order of the tiles (the Recent group: the last used first), the tiles placed
            // again only when it changes:
            int sort = recent ? 0 : Math.Max(_sort?.SelectedIndex ?? 0, 0);
            string order = sort.ToString(CultureInfo.InvariantCulture);
            if (order != _order)
            {
                _order = order;
                _panel.Children.Clear();
                foreach (var it in Ordered(sort)) _panel.Children.Add(it.Tile);
            }

            string text = (_search?.Text ?? "").Trim();
            int n = 0;
            foreach (var t in _items)
            {
                bool show = (grp == null || (recent ? t.Rank > 0 : string.Equals(grp, t.Group, Ic)))
                            && (_kind == null || string.Equals(_kind, t.Kind, Ic))
                            && (text.Length == 0 || t.Name.IndexOf(text, Ic) >= 0 || t.Group.IndexOf(text, Ic) >= 0);
                t.Tile.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (show) n++;
            }

            // A tile hidden is no longer selected:
            if (_sel != null && _sel.Tile.Visibility != Visibility.Visible) Select(null);

            // "preset,presets": the Tag of the count, the word for one and for several:
            if (_count != null)
            {
                var words = ((_count.Tag as string) ?? "item,items").Split(',');
                _count.Text = n.ToString(CultureInfo.CurrentCulture) + " " + (n == 1 ? words[0] : words[words.Length - 1]).Trim();
            }
        }

        private sealed class Item
        {
            public Button Tile;
            public HatchTile Hatch;
            public string Name;
            public string Group;
            public string Kind;
            public string Default;
            public string Edit;
            public string[] Methods;
            public int Index;
            public int Rank;
        }
    }
}
