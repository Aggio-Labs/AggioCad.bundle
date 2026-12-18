// Session.cs - AggioCad.Windows: shows a window file (.xaml) on the values of the Lisp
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
// A session is one call of (Agl:Window file values): the values given by the Lisp, kept by
// key while the window and its sub-windows are open, then given back.
//
//   Values  key -> value, as get_tile / set_tile of DCL: "1" / "0" for a checkbox, the
//           index of the item picked for a list ("0"), the text of a text box or a text
//   Lists   key -> the items of a list (start_list / add_list)
//   Off     the keys greyed out by the Lisp (mode_tile 1), whatever their rules
//   Tips    key -> the tooltip of its control (key/tip), shown while it is greyed out too
//   Rows    key -> rows of strings (a table: the presets of a preset window, see Presets.cs,
//           the rows of a list edited in the window, see Rows.cs);
//           those named in OutRows are given back to the Lisp with the values
//
// The value win/title, when the Lisp gives it, is the title of the next window shown in
// place of the Title of its file (the Preset Groups window on the groups of the materials:
// Material Groups), then dropped.
//
// A control takes the value of its key when the window opens, and puts its value back
// each time it changes, so the rules (Win.EnabledBy, Win.VisibleBy) and the sub-windows
// see it at once. A sub-window (Win.Open) works on the same values: its Cancel puts back
// the values it had when it opened. No AutoCAD here: Bridge.cs shows the first window
// over AutoCAD (ShowRoot), the pictures tool of the docs renders them (Shots\).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Xaml;
using System.Xml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace AggioCad.Windows
{
    /// <summary>
    /// The look of the windows: the styles of Theme.xaml (embedded, read once) and the Dyl.*
    /// brushes of the light or the dark theme of AutoCAD (COLORTHEME 1 or 0), its blue for
    /// what is picked. A dark window also gets the dark title bar of Windows. Under the
    /// AggioCad Dark interface (Agl-Settings &gt; Display), the dark windows are in its neutral
    /// greys, as the ribbon and the palettes around them.
    /// </summary>
    public static class Theme
    {
        /// <summary>
        /// The look of the Interface of Agl-Settings &gt; Display (AggioCad Dark, Midnight,
        /// Blueprint, Forest, Ember, Plum), null while it is not set: read by Bridge.cs at each
        /// window ("AggioCad Dark" in Shots: the pictures of the docs are in AggioCad Dark).
        /// </summary>
        public static Func<string> LookOf;

        /// <summary>
        /// Dark: the grey blue of the palettes of AutoCAD (and of Midnight); light: its light greys.
        /// </summary>
        private static readonly Dictionary<string, string> DarkColors = new Dictionary<string, string>
        {
            ["Back"] = "#252A32", ["Surface"] = "#313844", ["Border"] = "#3C4452", ["BorderStrong"] = "#4C5566",
            ["Text"] = "#E6EAF0", ["Heading"] = "#FFFFFF", ["Muted"] = "#A3ADBC", ["Disabled"] = "#6E7889",
            ["Hover"] = "#434C5B", ["Pressed"] = "#525D71", ["Input"] = "#2A3039", ["InputBorder"] = "#4C5566",
            ["Accent"] = "#0696D7", ["AccentHover"] = "#22A9E8", ["AccentText"] = "#FFFFFF", ["ErrorText"] = "#FF8F85",
            ["TitleBar"] = "#1E2229", ["TitleText"] = "#E6EAF0", ["ButtonBack"] = "#3A4250",
        };

        /// <summary>
        /// Dark under AggioCad Dark: the same colours without their hue, a fifth darker (the
        /// palettes of AutoCAD go from #3B4453 to #2C2C2C under it: a card #2F2F2F sits by
        /// them); the texts keep their lightness, the blue of what is picked and the red stay.
        /// </summary>
        private static readonly Dictionary<string, string> NeutralColors = new Dictionary<string, string>
        {
            ["Back"] = "#232323", ["Surface"] = "#2F2F2F", ["Border"] = "#383838", ["BorderStrong"] = "#474747",
            ["Text"] = "#EBEBEB", ["Heading"] = "#FFFFFF", ["Muted"] = "#AFAFAF", ["Disabled"] = "#7B7B7B",
            ["Hover"] = "#3F3F3F", ["Pressed"] = "#4D4D4D", ["Input"] = "#272727", ["InputBorder"] = "#474747",
            ["Accent"] = "#0696D7", ["AccentHover"] = "#22A9E8", ["AccentText"] = "#FFFFFF", ["ErrorText"] = "#FF8F85",
            ["TitleBar"] = "#1C1C1C", ["TitleText"] = "#EBEBEB", ["ButtonBack"] = "#373737",
        };

        private static readonly Dictionary<string, string> LightColors = new Dictionary<string, string>
        {
            ["Back"] = "#E9ECEF", ["Surface"] = "#FFFFFF", ["Border"] = "#D5DAE0", ["BorderStrong"] = "#B9C1CB",
            ["Text"] = "#1F2933", ["Heading"] = "#111820", ["Muted"] = "#5F6B7A", ["Disabled"] = "#A3ACB8",
            ["Hover"] = "#EDF1F5", ["Pressed"] = "#DEE5EC", ["Input"] = "#FFFFFF", ["InputBorder"] = "#B9C1CB",
            ["Accent"] = "#0696D7", ["AccentHover"] = "#0784BD", ["AccentText"] = "#FFFFFF", ["ErrorText"] = "#B42318",
            ["TitleBar"] = "#FFFFFF", ["TitleText"] = "#1F2933", ["ButtonBack"] = "#FFFFFF",
        };

        /// <summary>
        /// The dark colours of a look: AggioCad Dark its neutral greys; the others the greys of
        /// DarkColors in their hue and saturation, the darker ones darker still by a factor (the
        /// texts keep their lightness and little of the hue, the blue of what is picked and the
        /// red stay); no look, the grey blue of AutoCAD.
        /// </summary>
        private static readonly Dictionary<string, (double Hue, double Sat, double Darker)> Tints = new Dictionary<string, (double, double, double)>
        {
            ["Midnight"] = (217, 0.16, 0.88),
            ["Blueprint"] = (212, 0.42, 0.90),
            ["Forest"] = (152, 0.26, 0.85),
            ["Ember"] = (22, 0.28, 0.85),
            ["Plum"] = (285, 0.26, 0.85),
        };

        private static readonly Dictionary<string, Dictionary<string, string>> Tinted = new Dictionary<string, Dictionary<string, string>>();

        private static ResourceDictionary _styles;

        public static string Look()
        {
            try { return LookOf?.Invoke(); }
            catch { return null; }
        }

        /// <summary>
        /// The dark windows take the neutral greys: the Interface is AggioCad Dark.
        /// </summary>
        public static bool Neutral() => Look() == "AggioCad Dark";

        /// <summary>
        /// The Dyl.* brushes of a theme:
        /// </summary>
        public static ResourceDictionary Brushes(bool dark)
        {
            var d = new ResourceDictionary();
            var colors = !dark ? LightColors : DarkOf(Look());
            foreach (var kv in colors)
            {
                var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(kv.Value));
                b.Freeze();
                d["Dyl." + kv.Key] = b;
            }

            // The hatches of the sketches (Dyl.Sketch.* of Theme.xaml): lines of the muted
            // ink, at 45 and -45 degrees, as the sketches of the docs:
            var ink = (Color)ColorConverter.ConvertFromString(colors["Muted"]);
            d["Dyl.HatchA"] = Hatch(ink, 45);
            d["Dyl.HatchB"] = Hatch(ink, -45);

            // The words a search found (Pages.cs), in the blue of what is picked, see through:
            var accent = (Color)ColorConverter.ConvertFromString(colors["Accent"]);
            var mark = new SolidColorBrush(Color.FromArgb(dark ? (byte)0x66 : (byte)0x40, accent.R, accent.G, accent.B));
            mark.Freeze();
            d["Dyl.Mark"] = mark;
            return d;
        }

        public static void Apply(Window w, bool dark)
        {
            w.Resources.MergedDictionaries.Insert(0, Styles());
            w.Resources.MergedDictionaries.Insert(0, Brushes(dark));

            // a window without title bar, see through (AllowsTransparency: the Quick Draw
            // Gallery): its own content paints its background:
            if (w.AllowsTransparency) w.Background = System.Windows.Media.Brushes.Transparent;
            else w.SetResourceReference(Control.BackgroundProperty, "Dyl.Back");
            w.SetResourceReference(Control.ForegroundProperty, "Dyl.Text");
            w.FontFamily = new FontFamily("Segoe UI");
            w.FontSize = 12.5;
            TextOptions.SetTextFormattingMode(w, TextFormattingMode.Display);
            w.UseLayoutRounding = true;
            w.SnapsToDevicePixels = true;
            if (w.ReadLocalValue(Window.SizeToContentProperty) == DependencyProperty.UnsetValue) w.SizeToContent = SizeToContent.WidthAndHeight;
            if (w.ReadLocalValue(Window.ResizeModeProperty) == DependencyProperty.UnsetValue) w.ResizeMode = ResizeMode.NoResize;
            w.ShowInTaskbar = false;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if (dark) w.SourceInitialized += (a, b) => DarkTitleBar(w);
        }

        /// <summary>
        /// The styles and brushes of a theme given to an element that is not a window (the
        /// tool palette, hosted by a palette set of AutoCAD, ToolPalette.cs): replaced when the
        /// theme changes, so it is given again each time it is shown:
        /// </summary>
        public static void ApplyTo(Panel e, bool dark)
        {
            e.Resources.MergedDictionaries.Clear();
            e.Resources.MergedDictionaries.Add(Styles());
            e.Resources.MergedDictionaries.Add(Brushes(dark));
            e.SetResourceReference(Panel.BackgroundProperty, "Dyl.Back");
            e.SetResourceReference(TextElement.ForegroundProperty, "Dyl.Text");
            TextElement.SetFontFamily(e, new FontFamily("Segoe UI"));
            TextElement.SetFontSize(e, 12.5);
            TextOptions.SetTextFormattingMode(e, TextFormattingMode.Display);
            e.UseLayoutRounding = true;
            e.SnapsToDevicePixels = true;
        }

        private static Dictionary<string, string> DarkOf(string look)
        {
            if (look == "AggioCad Dark") return NeutralColors;
            if (look == null || !Tints.TryGetValue(look, out var t)) return DarkColors;
            lock (Tinted)
            {
                if (Tinted.TryGetValue(look, out var done)) return done;
                var d = new Dictionary<string, string>();
                foreach (var kv in DarkColors)
                {
                    if (kv.Key.StartsWith("Accent", StringComparison.Ordinal) || kv.Key == "ErrorText") { d[kv.Key] = kv.Value; continue; }
                    var c = (Color)ColorConverter.ConvertFromString(kv.Value);
                    ToHsl(c, out _, out double sat, out double l);
                    if (l < 0.6) { l *= t.Darker; sat = t.Sat; }
                    else
                    {
                        sat = Math.Min(sat, 0.12);
                    }

                    d[kv.Key] = FromHsl(t.Hue, sat, l);
                }

                return Tinted[look] = d;
            }
        }

        private static void ToHsl(Color c, out double h, out double s, out double l)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2;
            double d = max - min;
            if (d < 1e-9) { h = 0; s = 0; return; }
            s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
            if (max == r) h = ((g - b) / d) + (g < b ? 6 : 0);
            else if (max == g) h = ((b - r) / d) + 2;
            else h = ((r - g) / d) + 4;
            h *= 60;
        }

        private static string FromHsl(double h, double s, double l)
        {
            double q = l < 0.5 ? l * (1 + s) : l + s - (l * s), p = (2 * l) - q, k = h / 360;
            double Ch(double t)
            {
                if (t < 0) t += 1;
                if (t > 1) t -= 1;
                if (t < 1.0 / 6) return p + ((q - p) * 6 * t);
                if (t < 0.5) return q;
                if (t < 2.0 / 3) return p + ((q - p) * ((2.0 / 3) - t) * 6);
                return p;
            }

            int B(double v) => (int)Math.Round(Math.Max(0, Math.Min(1, v)) * 255);
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", B(Ch(k + (1.0 / 3))), B(Ch(k)), B(Ch(k - (1.0 / 3))));
        }

        private static ResourceDictionary Styles()
        {
            if (_styles != null) return _styles;
            using (var s = typeof(Theme).Assembly.GetManifestResourceStream("AggioCad.Windows.Theme.xaml"))
                _styles = (ResourceDictionary)WpfXamlReader.Load(s);
            return _styles;
        }

        private static Brush Hatch(Color ink, double angle)
        {
            var pen = new Pen(new SolidColorBrush(ink), 0.8);
            var tile = new Rect(0, 0, 7, 7);
            var b = new DrawingBrush(new GeometryDrawing(null, pen, new LineGeometry(new Point(3.5, -1), new Point(3.5, 8))))
            {
                TileMode = TileMode.Tile,
                Viewport = tile, ViewportUnits = BrushMappingMode.Absolute,
                Viewbox = tile, ViewboxUnits = BrushMappingMode.Absolute,
                Transform = new RotateTransform(angle),
            };
            b.Freeze();
            return b;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int value, int size);

        /// <summary>
        /// The dark title bar of Windows 10 (20H1) and 11; nothing in an older Windows:
        /// </summary>
        private static void DarkTitleBar(Window w)
        {
            try
            {
                var hwnd = new WindowInteropHelper(w).Handle;
                int on = 1;
                if (DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)) != 0)
                    _ = DwmSetWindowAttribute(hwnd, 19, ref on, sizeof(int));  // (else the title bar stays light)
            }
            catch { }
        }
    }

    public sealed class Session
    {
        /// <summary>
        /// A window file: its root is a Window. The agl: prefix (clr-namespace:AggioCad.Windows,
        /// no assembly) is this assembly, wherever AutoCAD loaded it from. A window of a module
        /// of the user written before AggioCad names it clr-namespace:DynALisp.Windows, the
        /// namespace of DynALisp.Windows.dll: read as the same one.
        /// </summary>
        public const string FormerNamespace = "clr-namespace:DynALisp.Windows\"";

        /// <summary>
        /// The color window of AutoCAD (agl:Win.PickColor), given by the plugin: the color of
        /// the box (1 to 255, r,g,b or empty) and the window over which it shows, the color
        /// picked (null: none, Cancel). Null without AutoCAD (Shots): the button does nothing.
        /// </summary>
        public static Func<string, Window, string> ColorPicker;

        public readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string>> Lists = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        public readonly HashSet<string> Off = new HashSet<string>(StringComparer.Ordinal);
        public readonly Dictionary<string, List<string[]>> Rows = new Dictionary<string, List<string[]>>(StringComparer.Ordinal);
        public readonly HashSet<string> OutRows = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// key -&gt; the tooltip of its control (key/tip of the Lisp), shown even while it is greyed
        /// out (why it is: a button of the Settings window without a drawing):
        /// </summary>
        public readonly Dictionary<string, string> Tips = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// The dark theme of AutoCAD (COLORTHEME 0), the light one else:
        /// </summary>
        public bool Dark;

        /// <summary>
        /// Shows the first window (over AutoCAD); ShowDialog when null:
        /// </summary>
        public Func<Window, bool?> ShowRoot;

        /// <summary>
        /// The windows shown fit the screen, and those with lists can be resized (Fit.cs),
        /// where they were left kept in Places (Bridge.cs; none: always at their size):
        /// </summary>
        public bool FitToScreen;
        public IPlaces Places;

        /// <summary>
        /// A word to the user on a value picked (the key and the value of the control), shown in
        /// the error text: "" clears it, null: nothing to say on that control (the plot style
        /// table of Plot style, SettingsWindow.cs):
        /// </summary>
        public Func<string, string, string> Note;

        /// <summary>
        /// The docs of a window: "docs/&lt;page&gt;" -&gt; what opens it (the address on the docs
        /// website, or a file), given by the Lisp (Agl:WinShow), as Agl:DocsTarget finds it:
        /// </summary>
        public static string DocsKey(string page) => "docs/" + (page ?? "");

        public static Window Load(string path, bool dark)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Window file not found: " + path, path);
            object root;
            var text = File.ReadAllText(path);
            if (text.Contains(FormerNamespace, StringComparison.Ordinal))
                text = text.Replace(FormerNamespace, "clr-namespace:AggioCad.Windows\"", StringComparison.Ordinal);
            using (var xml = XmlReader.Create(new StringReader(text)))
            using (var reader = new XamlXmlReader(xml, WpfXamlReader.GetWpfSchemaContext(),
                       new XamlXmlReaderSettings { LocalAssembly = typeof(Session).Assembly }))
                root = WpfXamlReader.Load(reader);
            var w = root as Window;
            if (w == null) throw new InvalidDataException("Not a window (its root must be a Window): " + path);
            Theme.Apply(w, dark);
            return w;
        }

        public static void OpenTarget(string target)
        {
            if (string.IsNullOrEmpty(target)) return;
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }

        /// <summary>
        /// Shows the window file path, then its sub-windows as they are opened. Returns the
        /// number of the button that closed it: 0 Cancel (or the window closed), 1 OK / Save,
        /// or its Win.Close.
        /// </summary>
        public int Show(string path) => Show(path, null);

        /// <summary>
        /// The window of path on the values, not shown yet (the pictures tool renders it):
        /// </summary>
        public View Open(string path) => Open(path, null);

        internal int ShowSub(string path, Window owner)
        {
            var before = new Dictionary<string, string>(Values, StringComparer.Ordinal);

            // (the rows of a list of rows too, each row copied: Rows.cs edits them)
            var rows = Rows.ToDictionary(kv => kv.Key, kv => kv.Value.Select(r => (string[])r.Clone()).ToList(), StringComparer.Ordinal);
            int status = Show(path, owner);
            if (status == 0)
            {
                Values.Clear();
                foreach (var kv in before) Values[kv.Key] = kv.Value;
                Rows.Clear();
                foreach (var kv in rows) Rows[kv.Key] = kv.Value;
            }

            return status;
        }

        private int Show(string path, Window owner)
        {
            var view = Open(path, owner);

            // a window of several tabs is kept at the one place, whatever its tab (Tabs.cs):
            string place = view.Window.Content is TabHost host ? host.Place : Path.GetFileNameWithoutExtension(path);
            if (FitToScreen) Fit.Attach(view.Window, place, Places);

            // (shown once drawn, never white, Reveal.cs)
            Reveal.Attach(view.Window);
            if (owner != null)
            {
                view.Window.Owner = owner;
                view.Window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                view.Window.ShowDialog();
                return view.Status;
            }

            if (ShowRoot != null) ShowRoot(view.Window);
            else view.Window.ShowDialog();
            return view.Status;
        }

        private View Open(string path, Window owner)
        {
            var w = Load(path, Dark);
            if (Values.TryGetValue("win/title", out string title) && !string.IsNullOrEmpty(title))
            {
                w.Title = title;
                Values.Remove("win/title");
            }

            var view = new View(this, w, Path.GetDirectoryName(Path.GetFullPath(path)));
            view.Fill();

            // the tabs of a window of several tools (the Manager), when the Lisp gives them:
            if (owner == null) TabHost.Wrap(view, this);
            return view;
        }
    }

    /// <summary>
    /// A window open on the values of its session:
    /// </summary>
    public sealed class View
    {
        public readonly Window Window;

        /// <summary>
        /// The preset editor of a preset window (its list named "lst", the rows pst/rows):
        /// </summary>
        internal PresetEditor Presets;

        /// <summary>
        /// The list of rows edited in the window (a ListBox with Win.Rows, Rows.cs):
        /// </summary>
        internal RowsEditor Rows;

        /// <summary>
        /// The list of the Startup Suite window (its list named "lst", the rows ste/rows, Suite.cs):
        /// </summary>
        internal SuiteEditor Suite;

        /// <summary>
        /// The pages of a window of pages, its side bar and its search (Pages.cs):
        /// </summary>
        internal PagesView Pages;

        /// <summary>
        /// A window that stays open when a button that needs the Lisp is clicked (a window
        /// without a modal loop, the Manager: Modeless, Tabs.cs): true when it took the button
        /// (the window is not closed):
        /// </summary>
        internal Func<int, bool> Intercept;

        private readonly Session _s;
        private readonly string _dir;
        private readonly List<FrameworkElement> _all = new List<FrameworkElement>();
        /// <summary>
        /// The lists and texts that follow the item picked in the list l (Win.ItemsBy="l"): the
        /// row i of their table key/by (given by the Lisp) while the item i of l is the first one
        /// selected, their own items (key/list) or text while none is; a list keeps the indexes
        /// selected (the sheets of a project, what each one has of the revision picked). l can
        /// be a drop-down (a ComboBox: the units of the pattern picked), followed each time the
        /// rules are read again (Refresh), since a preset window sets it quietly:
        /// </summary>
        private readonly Dictionary<string, object> _byOwn = new Dictionary<string, object>();

        private bool _noted;            // the error text shows a Note
        private bool _filling;
        private bool _closed;

        internal View(Session s, Window w, string dir)
        {
            _s = s;
            _dir = dir;
            Window = w;
            Collect(w);
            foreach (var fe in _all) Wire(fe);
            w.AddHandler(System.Windows.Documents.Hyperlink.RequestNavigateEvent, new System.Windows.Navigation.RequestNavigateEventHandler(Navigate));
            w.Closed += (a, b) => _closed = true;

            // F1 opens its docs page, as Open Docs (a window without buttons has it too):
            w.PreviewKeyDown += (a, e) =>
            {
                if (e.Key != System.Windows.Input.Key.F1 || Docs() == null) return;
                e.Handled = true;
                try { Session.OpenTarget(Docs()); } catch (Exception x) { Error("Unable to open the docs: " + x.Message); }
            };

            // a window without title bar is moved by dragging its background:
            if (w.WindowStyle == WindowStyle.None)
                w.MouseLeftButtonDown += (a, e) => { try { w.DragMove(); } catch (InvalidOperationException) { } };
        }

        public int Status { get; private set; }

        internal Session Session => _s;

        /// <summary>
        /// The controls from the values (a control without a value gives its own to the values,
        /// so the Lisp gets every key back), then the rules:
        /// </summary>
        public void Fill()
        {
            if (Presets == null && _s.Rows.ContainsKey(PresetEditor.RowsKey) && Find("lst") is ListBox)
                Presets = new PresetEditor(this);
            if (Rows == null && _all.FirstOrDefault(RowsEditor.Is) is ListBox rl)
                Rows = new RowsEditor(this, rl, _all);
            if (Suite == null && _s.Rows.ContainsKey(SuiteEditor.RowsKey) && Find("lst") is ListBox)
                Suite = new SuiteEditor(this);
            if (Pages == null) Pages = PagesView.Of(this, _all);
            _filling = true;
            try
            {
                foreach (var fe in _all.Where(Named))
                {
                    // the controls of the presets, filled by the editor:
                    if (Presets != null && Presets.Owns(fe.Name)) continue;
                    if (Rows != null && Rows.Owns(fe.Name)) continue;
                    if (Suite != null && Suite.Owns(fe.Name)) continue;
                    bool has = _s.Values.TryGetValue(fe.Name, out string v);
                    switch (fe)
                    {
                        case ToggleButton t:
                            if (has) t.IsChecked = v == "1";
                            else _s.Values[t.Name] = t.IsChecked == true ? "1" : "0";
                            break;
                        case Selector c:
                            if (_s.Lists.TryGetValue(c.Name, out var items)) c.ItemsSource = items;
                            if (c is ListBox pl && (pl.SelectionMode != SelectionMode.Single || !Owned(pl.Name)))
                            {
                                if (has) SelectList(pl, v);
                                else _s.Values[c.Name] = ListValue(pl);
                            }
                            else if (has && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
                            {
                                c.SelectedIndex = i >= 0 && i < c.Items.Count ? i : -1;
                            }

                            if (c is ListBox lb && lb.SelectedItem != null) lb.ScrollIntoView(lb.SelectedItem);
                            else if (!has) _s.Values[c.Name] = c.SelectedIndex.ToString(CultureInfo.InvariantCulture);
                            break;

                        // A list shown only, never picked (the cards of the Start page): its
                        // items (key/list), in the template of its file:
                        case ItemsControl ic:
                            if (_s.Lists.TryGetValue(ic.Name, out var shown)) ic.ItemsSource = shown;
                            break;
                        case TextBox x:
                            if (has) x.Text = v ?? "";
                            else _s.Values[x.Name] = x.Text;
                            break;
                        case TextBlock tb:
                            if (has) tb.Text = v ?? "";
                            break;

                        // A button named by the Lisp (the answers of a question): its label.
                        // Its value stays the Lisp's (a button gives no value back):
                        case Button b when b.GetType() == typeof(Button):
                            if (has && !string.IsNullOrEmpty(v)) b.Content = v;
                            break;

                        // The columns picked for the cards of the Start page (Start.cs), its value:
                        case ColumnChoice cc:
                            cc.Attach(Find, has ? v : null);
                            break;

                        // A frame placed on a picture (Frame.cs): its value the file, the part
                        // kept given back as <key>/crop:
                        case PictureFrame pf:
                            pf.Attach(has ? v : null, c => _s.Values[pf.Name + "/crop"] = c);
                            break;

                        // The controls of the Start page (Start.cs: the pins, the active time,
                        // the recent drawings), the table key/rows (none yet: being read):
                        case IShowsRows sr:
                            sr.Attach(Find, _s.Rows.TryGetValue(fe.Name + StartUi.RowsSuffix, out var shownRows) ? shownRows : null);
                            break;
                        case Gallery g:
                            g.Attach(Find, k => _s.Lists.TryGetValue(k, out var l) ? l : null);

                            // A tile selected when it opens (a sample), else none:
                            int.TryParse(has ? v : "-1", NumberStyles.Integer, CultureInfo.InvariantCulture, out int gi);
                            _s.Values[g.Name] = "-1";
                            _s.Values[g.Name + ".method"] = "";
                            if (gi >= 0) { g.SelectIndex(gi); _s.Values[g.Name] = gi.ToString(CultureInfo.InvariantCulture); }
                            break;
                    }
                }
            }
            finally { _filling = false; }
            foreach (var fe in _all.Where(Named))
            {
                if (_s.Tips.TryGetValue(fe.Name, out string tip))
                {
                    fe.ToolTip = tip;
                    ToolTipService.SetShowOnDisabled(fe, true);
                }
            }

            // The lists filtered by a text given (Win.Filter), once both are filled:
            var before = _all.OfType<ListBox>().ToDictionary(b => b, b => b.SelectedItem);
            Quiet(() =>
            {
                foreach (var x in _all.OfType<TextBox>().Where(t => Win.GetFilter(t) != null)) Filter(x);
            });

            // a list whose item picked the filter hid shows the one it picked instead:
            foreach (var kv in before)
                if (!Equals(kv.Key.SelectedItem, kv.Value) && Named(kv.Key) && !Owned(kv.Key.Name)) FillFrom(kv.Key);
            foreach (var l in _all.OfType<ListBox>().Where(b => Named(b))) Count(l);
            foreach (var l in _all.OfType<ListBox>().Where(b => Named(b) && !Owned(b.Name)))
                _s.Values[l.Name] = ListValue(l);
            Presets?.Fill();
            Rows?.Fill();
            Suite?.Fill();
            foreach (var l in _all.OfType<ListBox>().Where(b => Named(b))) Follow(l);
            Refresh();
        }

        /// <summary>
        /// Enabled and shown from the values (Win.EnabledBy, Win.VisibleBy, Session.Off):
        /// </summary>
        public void Refresh()
        {
            foreach (var c in _all.OfType<ComboBox>().Where(b => Named(b))) Follow(c);
            foreach (var fe in _all)
            {
                bool off = Named(fe) && _s.Off.Contains(fe.Name);
                string eb = Win.GetEnabledBy(fe);
                if (fe is Button b && b.Name == "docs") fe.IsEnabled = Docs() != null;
                else if (off || eb != null) fe.IsEnabled = !off && Holds(eb);
                string vb = Win.GetVisibleBy(fe);
                if (vb != null) fe.Visibility = Holds(vb) ? Visibility.Visible : Visibility.Collapsed;
            }

            Presets?.Refresh();
            Rows?.Refresh();
            Suite?.Refresh();
            Pages?.Apply();
        }

        /// <summary>
        /// The value of a plain list, as get_tile of a DCL list_box: the index of its item
        /// picked ("-1": none), or for a list of several (SelectionMode Extended or Multiple)
        /// the indexes of the items selected divided by spaces ("0 3 5", "" none); while a
        /// text box filters it (Win.Filter), the indexes in all its items:
        /// </summary>
        internal static string ListValue(ListBox l)
        {
            var src = l.ItemsSource as System.Collections.IList;
            bool filtered = src != null && System.Windows.Data.CollectionViewSource.GetDefaultView(src)?.Filter != null;
            if (l.SelectionMode == SelectionMode.Single)
            {
                if (!filtered) return l.SelectedIndex.ToString(CultureInfo.InvariantCulture);
                return (l.SelectedItem == null ? -1 : src.IndexOf(l.SelectedItem)).ToString(CultureInfo.InvariantCulture);
            }

            var all = filtered ? src : (System.Collections.IList)l.Items;
            return string.Join(" ", l.SelectedItems.Cast<object>().Select(o => all.IndexOf(o)).Where(i => i >= 0)
                                          .OrderBy(i => i).Select(i => i.ToString(CultureInfo.InvariantCulture)));
        }

        /// <summary>
        /// A text in upper case without its accents, its ligatures as two letters (as
        /// dic:fold of the dictionaries): "Équarri" and "equarri" are the same:
        /// </summary>
        internal static string Fold(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in (s ?? "").Normalize(System.Text.NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                switch (ch)
                {
                    case '\u0153': case '\u0152': sb.Append("OE"); break;
                    case '\u00E6': case '\u00C6': sb.Append("AE"); break;
                    default: sb.Append(char.ToUpperInvariant(ch)); break;
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// "rea,!lkk": every key on ("1"), or off with !; "mth=Linear|Offset|": the value of the
        /// key is one of these (here also "", nothing), "mth!=Origin": none of them; the parts
        /// divided by "," must all hold, the rules divided by ";" are alternatives (one is
        /// enough). The value of a key is given by get:
        /// </summary>
        internal static bool Holds(string rule, Func<string, string> get)
        {
            if (string.IsNullOrWhiteSpace(rule)) return true;
            foreach (var alt in rule.Split(';'))
                if (alt.Trim().Length > 0 && All(alt, get)) return true;
            return false;
        }

        /// <summary>
        /// A value checked by Win.Check: its kinds divided by ";", all of them true (number,
        /// positive, integer, min=0, max=90, text: not empty, plain: without ; , or ",
        /// widths: numbers greater than 0 divided by commas, color: an AutoCAD color 1-255 or
        /// r,g,b), or empty when one of them is "empty" ("empty;integer;min=3": nothing, or a
        /// whole number of 3 or more):
        /// </summary>
        internal static bool Valid(string kind, string text)
        {
            text = (text ?? "").Trim();
            var kinds = (kind ?? "").Split(';').Select(k => k.Trim()).Where(k => k.Length > 0).ToList();
            if (text.Length == 0 && kinds.Contains("empty")) return true;
            foreach (var k in kinds)
            {
                double d;
                bool num = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out d);
                switch (k)
                {
                    case "empty": break;
                    case "text": if (text.Length == 0) return false; break;
                    case "plain": if (text.IndexOfAny(new[] { ';', ',', '"' }) >= 0) return false; break;

                    // a name of a symbol table (a layer, a layer key), as snvalid takes it:
                    case "name": if (text.Length == 0 || text.Length > 255 || text.IndexOfAny("<>/\\\":;?*|,=`".ToCharArray()) >= 0) return false; break;
                    case "integer": if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)) return false; break;
                    case "number": if (!num) return false; break;
                    case "positive": if (!num || d <= 0) return false; break;
                    case "widths":
                        foreach (var w in text.Split(','))
                            if (!double.TryParse(w.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double x) || x <= 0) return false;
                        break;
                    case "color": if (!Color(text)) return false; break;
                    default:
                        if (k.StartsWith("min=", StringComparison.Ordinal) || k.StartsWith("max=", StringComparison.Ordinal))
                        {
                            if (!num || !double.TryParse(k.Substring(4), NumberStyles.Float, CultureInfo.InvariantCulture, out double lim)) return false;
                            if (k[1] == 'i' ? d < lim : d > lim) return false;
                        }

                        break;
                }
            }

            return true;
        }

        internal FrameworkElement Find(string key) => _all.FirstOrDefault(e => e.Name == key);

        /// <summary>
        /// Opens the window file beside this one over it, on the values (see Session.ShowSub):
        /// </summary>
        internal int OpenSub(string file) => _s.ShowSub(Path.Combine(_dir, file), Window);

        /// <summary>
        /// Sets controls without their change being taken as the user's:
        /// </summary>
        internal void Quiet(Action a)
        {
            bool was = _filling;
            _filling = true;
            try { a(); }
            finally { _filling = was; }
        }

        /// <summary>
        /// A rule of the values (Win.EnabledBy, Win.VisibleBy):
        /// </summary>
        internal bool Holds(string rule) => Holds(rule, Stored);

        /// <summary>
        /// The value of a key as a rule reads it: "1" / "0" for a checkbox, the text of a text
        /// box, the value stored for the item picked in a list that has its values (key/vals,
        /// given by the Lisp: the values of the items of key/list), else its index:
        /// </summary>
        internal string Stored(string key)
        {
            if (!_s.Values.TryGetValue(key, out string v)) return null;
            if (_s.Lists.TryGetValue(key + "/vals", out var vals))
                return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) && i >= 0 && i < vals.Count ? vals[i] : null;
            return v;
        }

        // Closes the window with status (its values checked first, unless it is 0, Cancel;
        // then before, Tabs.cs). False when a value is not valid (the window stays open):
        internal bool CloseWith(int status, Action before = null)
        {
            if (status != 0 && !Checks()) return false;
            Status = status;
            before?.Invoke();

            // a window left open, its button given to the Lisp (the Manager, Modeless):
            if (status != 0 && Intercept != null && Intercept(status)) return true;

            // a Cancel button has closed it already (IsCancel):
            if (!_closed) Window.Close();
            return true;
        }

        /// <summary>
        /// The message in the text named "error", or a message box when the window has none:
        /// </summary>
        internal void Error(string msg)
        {
            if (Find("error") is TextBlock tb) { tb.Text = msg; tb.Visibility = msg == "" ? Visibility.Collapsed : Visibility.Visible; }
            else if (msg != "")
            {
                MessageBox.Show(Window, msg, Window.Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static bool Named(FrameworkElement fe) => !string.IsNullOrEmpty(fe.Name);

        /// <summary>
        /// Selects the items of a plain list from its value (see ListValue):
        /// </summary>
        private static void SelectList(ListBox l, string v)
        {
            // the indexes are those of all its items, while a search filters it too:
            var all = l.ItemsSource as System.Collections.IList ?? l.Items;
            var view = l.ItemsSource != null ? System.Windows.Data.CollectionViewSource.GetDefaultView(l.ItemsSource) : null;
            var items = (v ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                                 .Select(x => int.TryParse(x, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) ? i : -1)
                                 .Where(i => i >= 0 && i < all.Count).Select(i => all[i])
                                 .Where(o => view == null || view.Contains(o)).ToList();
            if (l.SelectionMode == SelectionMode.Single) { l.SelectedItem = items.Count > 0 ? items[0] : null; return; }
            l.SelectedItems.Clear();
            foreach (var o in items) l.SelectedItems.Add(o);
        }

        private static ScrollViewer ScrollerOf(DependencyObject d)
        {
            if (d is ScrollViewer sv) return sv;
            for (int k = 0; k < System.Windows.Media.VisualTreeHelper.GetChildrenCount(d); k++)
                if (ScrollerOf(System.Windows.Media.VisualTreeHelper.GetChild(d, k)) is ScrollViewer s) return s;
            return null;
        }

        /// <summary>
        /// The item of a list that holds o (an element of its template), null when o is not
        /// in an item (its scroll bar):
        /// </summary>
        private static DependencyObject Item(DependencyObject o)
        {
            while (o != null && !(o is ListBoxItem))
                o = o is Visual || o is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o);
            return o;
        }

        private static IEnumerable<string> Keys(string list) =>
            list.Split(',').Select(k => k.Trim()).Where(k => k.Length > 0);

        private static bool All(string rule, Func<string, string> get)
        {
            foreach (var k in Keys(rule))
            {
                int ne = k.IndexOf("!=", StringComparison.Ordinal), eq = k.IndexOf('=', StringComparison.Ordinal);
                if (ne > 0 || eq > 0)
                {
                    bool not = ne > 0;
                    string key = k.Substring(0, not ? ne : eq).Trim();
                    var set = k.Substring(not ? ne + 2 : eq + 1).Split('|').Select(x => x.Trim());
                    bool @in = set.Contains(get(key) ?? "", StringComparer.OrdinalIgnoreCase);
                    if (@in == not) return false;
                }
                else
                {
                    bool not = k.StartsWith("!", StringComparison.Ordinal);
                    bool on = get(not ? k.Substring(1) : k) == "1";
                    if (on == not) return false;
                }
            }

            return true;
        }

        /// <summary>
        /// An AutoCAD color: 1 to 255, or r,g,b (0 to 255 each), as Remote&gt;&gt;Agl:MaterialColorParse:
        /// </summary>
        private static bool Color(string text)
        {
            var f = text.Split(',');
            if (f.Length != 1 && f.Length != 3) return false;
            foreach (var x in f)
            {
                string t = x.Trim();
                if (t.Length == 0 || t.Length > 3 || !t.All(char.IsDigit)) return false;
                int n = int.Parse(t, CultureInfo.InvariantCulture);
                if (n > 255 || (f.Length == 1 && n < 1)) return false;
            }

            return true;
        }

        /// <summary>
        /// A link of the window (a Hyperlink and its NavigateUri, in the template of a list:
        /// the docs page of a change of What's New) opens what it names, the window staying
        /// open, as Open Docs:
        /// </summary>
        private void Navigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            e.Handled = true;
            try { Session.OpenTarget(e.Uri?.OriginalString); }
            catch (Exception x) { Error("Unable to open the link: " + x.Message); }
        }

        /// <summary>
        /// Every element of the window (its logical tree: what the file holds):
        /// </summary>
        private void Collect(DependencyObject o)
        {
            if (o is FrameworkElement fe) _all.Add(fe);
            foreach (var c in LogicalTreeHelper.GetChildren(o))
                if (c is DependencyObject d) Collect(d);
        }

        private void Wire(FrameworkElement fe)
        {
            switch (fe)
            {
                case ToggleButton t when Named(t):
                    t.Checked += (a, b) => Changed(t.Name, "1", t);
                    t.Unchecked += (a, b) => Changed(t.Name, "0", t);
                    break;
                case ComboBox c when Named(c):
                    c.SelectionChanged += (a, b) => Changed(c.Name, c.SelectedIndex.ToString(CultureInfo.InvariantCulture), c);
                    break;
                case ListBox l when Named(l):
                    l.SelectionChanged += (a, b) =>
                    {
                        if (Owned(l.Name)) { Changed(l.Name, l.SelectedIndex.ToString(CultureInfo.InvariantCulture), l); Follow(l); return; }
                        if (!_filling) FillFrom(l);
                        Changed(l.Name, ListValue(l), l);
                        Follow(l);
                    };

                    // An item clicked scrolls another list to the same item (Win.Jump):
                    if (Win.GetJump(l) != null)
                    {
                        l.SelectionChanged += (a, b) =>
                        {
                            int i = l.SelectedIndex;
                            if (i < 0) return;
                            Jump(Win.GetJump(l), i);
                            l.Dispatcher.BeginInvoke(new Action(() => l.SelectedIndex = -1));
                        };
                    }

                    // An item double-clicked closes the window (Win.Close: Run, OK):
                    if (Win.GetClose(l) != null)
                    {
                        l.MouseDoubleClick += (a, e) =>
                        {
                            if (!(Item(e.OriginalSource as DependencyObject) is ListBoxItem)) return;
                            if (Win.GetCloseBy(l) is string cb && !Holds(cb)) return;
                            int.TryParse(Win.GetClose(l), NumberStyles.Integer, CultureInfo.InvariantCulture, out int st);
                            e.Handled = true;
                            CloseWith(st);
                        };
                    }

                    break;
                case TextBox x when Named(x):
                    x.TextChanged += (a, b) => { Filter(x); Changed(x.Name, x.Text, x); };

                    // a box that catches a shortcut (Win.Shortcut, Shortcut.cs):
                    if (Win.GetShortcut(x) == "1") ShortcutBox.Wire(x, m => Error(m ?? ""), () => Find(x.Name + "Note") as TextBlock);
                    break;
                case Button b:
                    b.Click += (a, e) => Click(b);
                    break;
                case Gallery g when Named(g):
                    g.Selected += (i, m) => { _s.Values[g.Name + ".method"] = m; Changed(g.Name, i.ToString(CultureInfo.InvariantCulture), g); };
                    g.Picked += (i, m) => { _s.Values[g.Name + ".method"] = m; Pick(g, i); };
                    g.Edit += i => Pick(g, i, g.EditClose);
                    break;
            }
        }

        /// <summary>
        /// A key run by an editor of the window (presets, rows, Startup Suite):
        /// </summary>
        private bool Owned(string key) =>
            (Presets != null && Presets.Owns(key)) || (Rows != null && Rows.Owns(key)) || (Suite != null && Suite.Owns(key));

        /// <summary>
        /// A button that selects items of a list (Win.Selects): "lst:*" all of them, "lst:"
        /// none, "lst:@key" the indexes held by the value of key:
        /// </summary>
        private void Selects(string s)
        {
            int c = s.IndexOf(':', StringComparison.Ordinal);
            if (c < 0 || !(Find(s.Substring(0, c)) is ListBox l)) return;
            string what = s.Substring(c + 1);
            string v;
            if (what == "*")
            {
                var all = l.ItemsSource as System.Collections.IList ?? l.Items;
                v = string.Join(" ", Enumerable.Range(0, all.Count).Select(i => i.ToString(CultureInfo.InvariantCulture)));
            }
            else if (what.StartsWith("@", StringComparison.Ordinal))
            {
                _s.Values.TryGetValue(what.Substring(1), out v);
            }
            else
            {
                v = what;
            }

            SelectList(l, v);
            l.Focus();
        }

        /// <summary>
        /// The list key scrolled to its item i, at its top (Win.Jump):
        /// </summary>
        private void Jump(string key, int i)
        {
            if (!(Find(key) is ListBox t) || i < 0 || i >= t.Items.Count) return;
            t.ScrollIntoView(t.Items[i]);
            t.UpdateLayout();
            if (t.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement c && ScrollerOf(t) is ScrollViewer sv)
            {
                if (sv.CanContentScroll) { sv.ScrollToVerticalOffset(i); return; }
                double y = c.TransformToAncestor(sv).Transform(new Point(0, 0)).Y;
                sv.ScrollToVerticalOffset(sv.VerticalOffset + y);
            }
        }

        /// <summary>
        /// The text boxes a list fills with the columns of its item picked (Win.Fills="var:0,
        /// val:1": the item divided by tabs), as the action of a DCL list_box did:
        /// </summary>
        private void FillFrom(ListBox l)
        {
            string fills = Win.GetFills(l);
            if (string.IsNullOrEmpty(fills) || !(l.SelectedItem is string item)) return;
            var f = item.Split('\t');
            foreach (var part in Keys(fills))
            {
                int c = part.IndexOf(':', StringComparison.Ordinal);
                if (c < 1 || !int.TryParse(part.Substring(c + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) continue;
                string v = n >= 0 && n < f.Length ? f[n] : "";
                switch (Find(part.Substring(0, c)))
                {
                    case TextBox x: x.Text = v; break;
                    case TextBlock tb: tb.Text = v; _s.Values[tb.Name] = v; break;

                    // a list: its items the field divided by commas, the first one picked:
                    case ComboBox cb:
                        var items = v.Split(',').Select(i => i.Trim()).Where(i => i.Length > 0).ToList();
                        Quiet(() => { cb.ItemsSource = items; cb.SelectedIndex = items.Count > 0 ? 0 : -1; });
                        _s.Lists[cb.Name] = items;
                        _s.Values[cb.Name] = cb.SelectedIndex.ToString(CultureInfo.InvariantCulture);
                        break;
                }
            }
        }

        // A text box that filters a list as it is typed (Win.Filter="lst:0,2": its items whose
        // columns 0 or 2 hold each word typed, accents and case ignored; "lst": the whole item;
        // "lst:4;ind:5": the columns 5 in place of 4 while the checkbox ind is on). The text
        // naming the list in its Win.CountOf shows how many are listed (Win.CountText):
        private void Filter(TextBox x)
        {
            string spec = Win.GetFilter(x);
            if (string.IsNullOrEmpty(spec)) return;
            var parts = spec.Split(';');
            int c = parts[0].IndexOf(':', StringComparison.Ordinal);
            string key = c > 0 ? parts[0].Substring(0, c) : parts[0];
            if (!(Find(key) is ListBox l) || !(l.ItemsSource is System.Collections.IList src)) return;
            string cols = c > 0 ? parts[0].Substring(c + 1) : null;
            foreach (var alt in parts.Skip(1))
            {
                int ac = alt.IndexOf(':', StringComparison.Ordinal);
                if (ac > 0 && _s.Values.TryGetValue(alt.Substring(0, ac).Trim(), out string on) && on == "1") cols = alt.Substring(ac + 1);
            }

            var idx = cols == null ? null : Keys(cols).Select(k => int.TryParse(k, out int n) ? n : -1).Where(n => n >= 0).ToList();
            var words = Fold(x.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var view = System.Windows.Data.CollectionViewSource.GetDefaultView(src);

            // the items selected that the new filter keeps stay selected (a Reset of the view
            // clears the selection of the list):
            var kept = l.SelectedItems.Cast<object>().ToList();
            if (words.Length == 0)
            {
                view.Filter = null;
            }
            else
            {
                view.Filter = o =>
            {
                // (a list of rows, Rows.cs: its columns as the list shows them)
                string s = o as string ?? (o is RowItem ri ? string.Join("\t", Enumerable.Range(0, ri.V.Length).Select(n => ri[n])) : "");
                string hay = idx == null ? Fold(s) : string.Join("\n", idx.Select(n => { var f = s.Split('\t'); return n < f.Length ? Fold(f[n]) : ""; }));
                return words.All(w => hay.IndexOf(w, StringComparison.Ordinal) >= 0);
            };
            }

            var still = kept.Where(o => view.Contains(o)).ToList();
            if (still.Count > 0 && !still.SequenceEqual(l.SelectedItems.Cast<object>()))
            {
                if (l.SelectionMode == SelectionMode.Single)
                {
                    l.SelectedItem = still[0];
                }
                else { l.SelectedItems.Clear(); foreach (var o in still) l.SelectedItems.Add(o); }
            }

            if (l.SelectedItem == null && l.Items.Count > 0) l.SelectedIndex = 0;
            if (l.SelectedItem != null) l.ScrollIntoView(l.SelectedItem);
            Count(l);
        }

        /// <summary>
        /// The texts that count the items of the list l listed (Win.CountOf="lst", Win.CountText
        /// "{0} of {1} words": those listed, all of them):
        /// </summary>
        private void Count(ListBox l)
        {
            foreach (var tb in _all.OfType<TextBlock>().Where(t => Win.GetCountOf(t) == l.Name))
            {
                int all = l.ItemsSource is System.Collections.ICollection col ? col.Count : l.Items.Count;
                string fmt = Win.GetCountText(tb) ?? "{0} of {1}";
                tb.Text = string.Format(CultureInfo.InvariantCulture, fmt, l.Items.Count, all);
                _s.Values[tb.Name] = tb.Text;
            }
        }

        /// <summary>
        /// A tile of a gallery double-clicked: its index, then the window closes (status 1, or
        /// the Win.Close of the gallery):
        /// A tile of the gallery g picked: the window closed with its index and the status of
        /// the Win.Close of the gallery (1 without), or edit (the item of its right-click menu):
        /// </summary>
        private void Pick(Gallery g, int index, int edit = 0)
        {
            _s.Values[g.Name] = index.ToString(CultureInfo.InvariantCulture);
            int status = 1;
            string close = Win.GetClose(g);
            if (edit != 0) status = edit;
            else if (close != null) int.TryParse(close, NumberStyles.Integer, CultureInfo.InvariantCulture, out status);
            Status = status;
            if (Intercept != null && Intercept(status)) return;
            if (!_closed) Window.Close();
        }

        private void Changed(string key, string value, FrameworkElement from)
        {
            if (_filling) return;
            _s.Values[key] = value;

            // a checkbox that changes the columns a text box filters (Win.Filter "...;ind:5"):
            if (from is ToggleButton)
                foreach (var x in _all.OfType<TextBox>().Where(t => (Win.GetFilter(t) ?? "").Contains(";" + key + ":", StringComparison.Ordinal))) Filter(x);
            Presets?.Changed(key);
            Rows?.Changed(key);
            if (_s.Note != null)
            {
                string n = null;
                try { n = _s.Note(key, value); } catch { }
                if (n != null && (n != "" || _noted)) { Error(n); _noted = n != ""; }
            }

            Suite?.Changed(key);

            // A checkbox turned on turns off the ones it excludes (one answer at most):
            string ex = Win.GetExcludes(from);
            if (value == "1" && !string.IsNullOrEmpty(ex))
            {
                foreach (var k in Keys(ex))
                {
                    _s.Values[k] = "0";
                    if (Find(k) is ToggleButton t) { _filling = true; t.IsChecked = false; _filling = false; }
                }
            }

            Refresh();

            // A list picked that closes the window (Win.Close on a ComboBox: the Lisp shows it
            // again on the item picked, as the action of a DCL popup_list):
            if (from is ComboBox && Win.GetClose(from) is string cl
                && int.TryParse(cl, NumberStyles.Integer, CultureInfo.InvariantCulture, out int cs))
                CloseWith(cs);
        }

        private void Follow(Selector l)
        {
            var targets = _all.Where(e => Named(e) && Win.GetItemsBy(e) == l.Name).ToList();
            if (targets.Count == 0) return;
            int i = l is ListBox lb
                ? (lb.SelectedItems.Count == 0 ? -1 : lb.SelectedItems.Cast<object>().Select(o => lb.Items.IndexOf(o)).Where(n => n >= 0).DefaultIfEmpty(-1).Min())
                : l.SelectedIndex;
            foreach (var t in targets)
            {
                _s.Rows.TryGetValue(t.Name + "/by", out var by);
                string[] row = by != null && i >= 0 && i < by.Count ? by[i] : null;
                switch (t)
                {
                    case ListBox tl:
                        if (!_byOwn.ContainsKey(t.Name))
                            _byOwn[t.Name] = _s.Lists.TryGetValue(t.Name, out var own) ? own : new List<string>();
                        var items = row != null ? row.ToList() : (List<string>)_byOwn[t.Name];
                        if (tl.ItemsSource is List<string> cur && cur.SequenceEqual(items)) break;
                        string sel = ListValue(tl);
                        Quiet(() => { tl.ItemsSource = items; SelectList(tl, sel); });
                        _s.Lists[t.Name] = items;
                        _s.Values[t.Name] = ListValue(tl);
                        Count(tl);
                        break;
                    case TextBlock tb:
                        if (!_byOwn.ContainsKey(t.Name)) _byOwn[t.Name] = tb.Text ?? "";
                        tb.Text = row != null ? (row.Length > 0 ? row[0] : "") : (string)_byOwn[t.Name];
                        _s.Values[t.Name] = tb.Text;
                        break;
                }
            }
        }

        private string Docs()
        {
            _s.Values.TryGetValue(Session.DocsKey(Win.GetDocs(Window)), out string t);
            return string.IsNullOrEmpty(t) ? null : t;
        }

        private void Click(Button b)
        {
            if (b.Name == "docs") { try { Session.OpenTarget(Docs()); } catch (Exception e) { Error("Unable to open the docs: " + e.Message); } return; }
            if (Presets != null && Presets.Click(b)) { Refresh(); return; }
            if (Rows != null && Rows.Click(b)) { Refresh(); return; }
            if (Suite != null && Suite.Click(b)) { Refresh(); return; }
            string sel = Win.GetSelects(b);
            if (sel != null) { Selects(sel); return; }
            string pick = Win.GetPickColor(b);
            if (pick != null)
            {
                // the color window of AutoCAD (given by the plugin), the color put in the box:
                if (Session.ColorPicker != null && Find(pick) is TextBox box)
                {
                    string col = null;
                    try { col = Session.ColorPicker(box.Text, Window); }
                    catch (Exception e) { Error("Unable to show the color window: " + e.Message); }
                    if (col != null) box.Text = col;
                }

                return;
            }

            string all = Win.GetSetAll(b);
            if (all != null)
            {
                foreach (var t in _all.OfType<ToggleButton>().Where(Named).Where(t => t.IsEnabled)) t.IsChecked = all == "1";
                return;
            }

            string open = Win.GetOpen(b);
            if (open != null)
            {
                _s.ShowSub(Path.Combine(_dir, open), Window);
                Fill();
                return;
            }

            string close = Win.GetClose(b);
            int status;
            if (close != null) int.TryParse(close, NumberStyles.Integer, CultureInfo.InvariantCulture, out status);
            else if (b.IsDefault) status = 1;
            else if (b.IsCancel) status = 0;
            else return;
            CloseWith(status);
        }

        /// <summary>
        /// The text boxes checked (Win.Check) before the window closes:
        /// </summary>
        private bool Checks()
        {
            if (Presets != null) return Presets.Check() && (Rows == null || Rows.Check());
            if (Rows != null && !Rows.Check()) return false;
            foreach (var x in _all.OfType<TextBox>())
            {
                if (Rows != null && Rows.Owns(x.Name)) continue;
                string kind = Win.GetCheck(x);
                if (kind == null || !x.IsEnabled || Valid(kind, x.Text)) continue;
                Error(Win.GetCheckMessage(x) ?? "This value is not valid.");
                x.Focus();
                x.SelectAll();
                return false;
            }

            Error("");
            return true;
        }
    }
}
