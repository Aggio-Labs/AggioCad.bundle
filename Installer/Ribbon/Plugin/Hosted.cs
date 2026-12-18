// Hosted.cs - AggioCad.Ribbon: the WPF parts of AutoCAD that keep colours of their own (experiment)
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
// EXPERIMENT, not supported by Autodesk. Some parts of AutoCAD made in WPF do not draw with the
// two themes of Skin.cs but with a theme object of their own, made once from them: the file
// tabs (FileTabsColor of AcWindows.dll, a ThemeBase), a palette given its own theme
// (ThemeManager.OverridePaletteTheme). They kept the blue-greys of AutoCAD under the
// AggioCad Dark look. This file finds those themes in the windows of AutoCAD themselves:
// each WPF window of the process (PresentationSource.CurrentSources) is walked, and a theme is
// an Autodesk Freezable that is the source of a binding of a colour (Background, BorderBrush,
// Fill...), the data context of an element, a resource of it, or its OverridePaletteTheme,
// never the themes of Skin.cs or a part of them (they are filtered there). Each one found
// unfrozen goes through Skin.Filter, what it had kept to give it back; a colour the part sets
// again (UpdateUserPreferences) has its theme filtered again.
//
// The windows are walked again when their set changes (checked every 2 s); nothing is done
// while the interface is off or AutoCAD is light. (Agl:RibbonSkin "Hosted") writes a report
// to %TEMP%\AggioCad-Hosted.txt: the themes found and what still shows a blue-grey of AutoCAD
// (each WPF element and its source, each native window and how many of its pixels).

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Ribbon
{
    public static class Hosted
    {
        private const int Full = 30000;
        private const int Every = 2000;
        private const int Limit = 3;
        private const int MaxNodes = 60000;
        private static readonly Dictionary<object, Found> Themes = new(ReferenceEqualityComparer.Instance);

        /// <summary>
        /// The windows already walked: a new one (a palette opened) is walked at once, all of
        /// them again every 30 s at most when their number changed (a tree filled later).
        /// </summary>
        private static readonly HashSet<PresentationSource> Walked = new(ReferenceEqualityComparer.Instance);

        /// <summary>
        /// The colour properties whose binding source may be a theme, with the type that has
        /// each (Control.BackgroundProperty is the one of Panel, added to Control: its
        /// OwnerType says Panel, so it cannot tell which elements have it):
        /// </summary>
        private static readonly (Type Type, DependencyProperty Prop)[] Colours =
        {
            (typeof(Control), Control.BackgroundProperty), (typeof(Control), Control.BorderBrushProperty),
            (typeof(Control), Control.ForegroundProperty),
            (typeof(Border), Border.BackgroundProperty), (typeof(Border), Border.BorderBrushProperty),
            (typeof(Panel), Panel.BackgroundProperty),
            (typeof(TextBlock), TextBlock.BackgroundProperty), (typeof(TextBlock), TextBlock.ForegroundProperty),
            (typeof(Shape), Shape.FillProperty), (typeof(Shape), Shape.StrokeProperty)
        };

        // ---- the tabs ----

        /// <summary>
        /// The file tabs and the layout tabs (SwitchContentControl of AcWindows.dll) get their
        /// colour from the code of AutoCAD, in their Background (a value or a binding of its
        /// own, set again as their state changes: current, under the mouse), which the shapes
        /// of their template (a Rectangle, the Paths of the slanted sides) are bound to. Those
        /// shapes are given the colour of Background in the look, again each time Background
        /// changes (a ValueChanged handler); Background itself is left to AutoCAD, and the
        /// shapes get their binding back when it is turned off. The lists of tabs
        /// (SwitchItemsControl) are watched, so a tab added (a drawing opened) is found at once.
        /// </summary>
        private static readonly HashSet<Control> Tabbed = new(ReferenceEqualityComparer.Instance);

        private static readonly HashSet<Shape> TabShapes = new(ReferenceEqualityComparer.Instance);
        private static readonly Dictionary<Brush, Brush> TabMapped = new(ReferenceEqualityComparer.Instance);
        private static readonly HashSet<ItemsControl> Lists = new(ReferenceEqualityComparer.Instance);
        private static readonly HashSet<string> _tabTypes = new();
        private static bool _on;
        private static Look _look = Look.Dark;
        private static int _sources = -1;
        private static int _next;
        private static int _full;
        private static int _walked;
        private static int _ms;
        private static string _fail;
        private static int _tabFixed;

        /// <summary>
        /// The colour themes of AutoCAD in C++, read only, for (Agl:RibbonSkin "Hosted" "Colors"):
        /// CAcColorTheme of AdUi (from which the native themes and their controls take their
        /// colours) and AdColorTheme of AdApplicationFrame.dll (the title bar), each element
        /// from 0 until the call fails or Max: how many elements they have is not known.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate nint StaticFn();

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate uint ColorFn(nint self, int element);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int IntFn();

        private delegate bool EnumProc(nint h, nint l);

        public static string Status() =>
            _fail != null ? "hosted themes: " + _fail
            : (Themes.Count == 0 ? "hosted themes: none found"
            : "hosted themes " + string.Join(", ", Themes.Values.Select(f => f.Theme.GetType().Name + (f.Frozen ? " (frozen)" : " (" + f.Kept.Count + ")"))))
            + "; " + Tabbed.Count + " tabs, " + TabShapes.Count + " shapes recoloured"
            + (_tabTypes.Count > 0 ? " (Background: " + string.Join(", ", _tabTypes) + ")" : "");

        /// <summary>
        /// Run by Skin.OnIdle (once a second at most).
        /// </summary>
        public static void Apply(bool on, Look look)
        {
            try
            {
                if (!on)
                {
                    if (_on) Undo();
                    _on = false;
                    return;
                }

                if (_on && look != _look) Undo();
                bool first = !_on;
                _on = true;
                _look = look;
                if (!first && Environment.TickCount - _next < 0) return;
                _next = Environment.TickCount + (Skin.Settling ? 100 : Every);
                int n = PresentationSource.CurrentSources.Cast<object>().Count();
                if (first || n != _sources)
                {
                    bool all = first || Environment.TickCount - _full >= 0;
                    if (all) { Walked.Clear(); _full = Environment.TickCount + Full; }
                    _sources = n;
                    Work.Count("colours: the WPF windows walked (" + (all ? "all" : "the new ones") + ")");
                    Walk();
                }

                Keep();
            }
            catch (System.Exception ex) { _fail = ex.Message; Host.Log("hosted themes: " + ex.Message); }
        }

        public static List<string> Report(bool colours = false)
        {
            var r = new List<string>();
            if (colours)
            {
                r.Add("AggioCad - the colour themes of AutoCAD in C++ (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ")");
                try { Colours2(r); } catch (System.Exception ex) { r.Add("error: " + ex.Message); }
                r.Add("");
                try { CppThemes.Copies(r); } catch (System.Exception ex) { r.Add("copies, error: " + ex.Message); }
                return r;
            }

            r.Add("AggioCad - what keeps the blue-greys of AutoCAD (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ")");
            r.Add("look: " + _look.Name + ", on: " + _on + ", ribbon: " + Skin.Ribbon.Status() + ", palettes: " + Skin.Palettes.Status());
            r.Add(Status() + "; " + _walked + " elements walked in " + _ms + " ms");
            foreach (var f in Themes.Values)
                r.Add("  theme " + f.Theme.GetType().FullName + (f.Frozen ? " FROZEN" : ", " + f.Kept.Count + " colours, filtered again " + f.Again) + " - at " + f.Where);
            r.Add("");
            r.Add("");
            r.Add("WPF elements drawn in a blue-grey of AutoCAD (type path, property, colour, where the colour comes from):");
            int count = 0;
            foreach (var src in Sources())
            {
                string top = src.RootVisual.GetType().FullName;
                if (src is HwndSource hs) top += " [hwnd " + ClassOf(hs.Handle) + "]";
                var stack = new Stack<(DependencyObject, string)>();
                stack.Push((src.RootVisual, src.RootVisual.GetType().Name));
                int nodes = 0;
                while (stack.Count > 0 && nodes++ < MaxNodes && count < 400)
                {
                    var (d, path) = stack.Pop();
                    foreach (var (type, dp) in Colours)
                    {
                        if (!type.IsInstanceOfType(d)) continue;
                        object v;
                        try { v = d.GetValue(dp); } catch { continue; }
                        Color? c = v is SolidColorBrush sb ? sb.Color : v is GradientBrush gb && gb.GradientStops.Count > 0 ? gb.GradientStops[0].Color : null;
                        if (c == null || !Blue(c.Value)) continue;
                        string from;
                        try { from = DependencyPropertyHelper.GetValueSource(d, dp).BaseValueSource.ToString(); } catch { from = "?"; }
                        var b = BindingOperations.GetBindingExpression(d, dp);
                        if (b != null) from += ", binding " + b.ParentBinding?.Path?.Path + " of " + (b.ResolvedSource?.GetType().FullName ?? b.DataItem?.GetType().FullName ?? "?");
                        var rr = d.ReadLocalValue(dp);
                        if (rr != null && rr.GetType().Name.Contains("ResourceReference", StringComparison.Ordinal)) from += ", resource reference";
                        r.Add("  " + top + " : " + Trim(path) + "." + dp.Name + " " + Hex(c.Value) + " (" + from + ")" + (d is FrameworkElement fe && !string.IsNullOrEmpty(fe.Name) ? " name " + fe.Name : ""));
                        count++;
                    }

                    int n = 0;
                    try { n = d is Visual ? VisualTreeHelper.GetChildrenCount(d) : 0; } catch { }
                    for (int i = 0; i < n; i++)
                    {
                        var ch = VisualTreeHelper.GetChild(d, i);
                        stack.Push((ch, path + " > " + ch.GetType().Name));
                    }
                }
            }

            if (count == 0) r.Add("  none");
            r.Add("");
            r.Add("Windows of AutoCAD with pixels in a blue-grey of AutoCAD on the screen (class, size, pixels, WPF):");
            try { Pixels(r); } catch (System.Exception ex) { r.Add("  " + ex.Message); }
            r.Add("");
            r.Add("Native themes: elements that had a blue-grey of the title bar, the tabs or the lists of AutoCAD:");
            try { r.AddRange(NativeThemes.Holding(new uint[] { 0x332922, 0x53443B, 0x6E5A4E, 0x3B302A, 0x40342E }).Select(l => "  " + l)); }
            catch (System.Exception ex) { r.Add("  " + ex.Message); }
            r.Add("");
            r.Add("Functions exported about the colour theme of AutoCAD, and by AdApplicationFrame.dll (module: name):");
            try { Frame(r); } catch (System.Exception ex) { r.Add("  " + ex.Message); }
            r.Add("");
            r.Add("Web pages:");
            try { r.AddRange(WebPages.Report().Select(l => "  " + l)); } catch (System.Exception ex) { r.Add("  " + ex.Message); }
            return r;
        }

        // ---- the report ----

        /// <summary>
        /// A blue-grey of AutoCAD's dark theme (#222933, #2A303B, #3B4453, #4E5A6E: 215 to 220
        /// degrees, 17 to 20 %), not a grey of AggioCad Dark nor a blue of what is picked.
        /// </summary>
        internal static bool Blue(Color c)
        {
            Skin.ToHsl(c, out double h, out double s, out double l);
            return h >= 200 && h <= 235 && s >= 0.12 && s <= 0.32 && l >= 0.08 && l <= 0.5;
        }

        /// <summary>
        /// The themes of Skin.cs and their parts: never filtered here.
        /// </summary>
        private static HashSet<object> Skinned()
        {
            var set = new HashSet<object>(ReferenceEqualityComparer.Instance);
            foreach (var t in new[] { Skin.Ribbon, Skin.Palettes })
                foreach (var th in t.Themes()) Skin.Parts(th, set);
            return set;
        }

        private static bool IsTheme(object v) =>
            v is Freezable && v is not Brush && v is not Transform && v is not Geometry && v is not ImageSource
            && (v.GetType().Namespace ?? "").StartsWith("Autodesk", StringComparison.Ordinal);

        /// <summary>
        /// Each WPF window of AutoCAD walked: the themes it draws with, filtered.
        /// </summary>
        private static void Walk()
        {
            var sw = Stopwatch.StartNew();
            var skinned = Skinned();
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            int nodes = 0;

            // The dark theme given to the palettes that override theirs:
            try
            {
                var dark = Autodesk.Windows.Themes.OverridePaletteTheme.Dark;
                if (IsTheme(dark) && !skinned.Contains(dark) && seen.Add(dark)) Take(dark, "OverridePaletteTheme.Dark");
            }
            catch { }
            Walked.RemoveWhere(s => s.IsDisposed);
            foreach (var src in Sources().Where(Walked.Add).ToList())
            {
                Visit(src.RootVisual, src.RootVisual?.GetType().Name, (th, where) =>
                {
                    if (!skinned.Contains(th) && seen.Add(th)) Take(th, where);
                }, ref nodes);
            }

            _walked += nodes;
            _ms = (int)sw.ElapsedMilliseconds;
            _fail = null;
        }

        private static IEnumerable<PresentationSource> Sources() =>
            PresentationSource.CurrentSources.Cast<PresentationSource>().Where(s => s?.RootVisual != null && !s.IsDisposed);

        /// <summary>
        /// The tree of a window, each theme it holds given to found (with where it was found).
        /// </summary>
        private static void Visit(DependencyObject root, string top, Action<object, string> found, ref int nodes)
        {
            var stack = new Stack<DependencyObject>();
            if (root != null) stack.Push(root);
            while (stack.Count > 0 && nodes < MaxNodes)
            {
                var d = stack.Pop();
                nodes++;
                string where = top + " > " + d.GetType().Name;
                Tabs(d);
                foreach (var (type, dp) in Colours)
                {
                    if (!type.IsInstanceOfType(d)) continue;
                    foreach (var src in BindingSources(d, dp))
                        if (IsTheme(src)) found(src, where + "." + dp.Name);
                }

                if (d is FrameworkElement fe)
                {
                    if (IsTheme(fe.DataContext)) found(fe.DataContext, where + " (data context)");
                    if (fe.Resources != null && (fe.Resources.Count > 0 || fe.Resources.MergedDictionaries.Count > 0))
                    {
                        foreach (var v in Values(fe.Resources))
                            if (IsTheme(v)) found(v, where + " (resource)");
                    }
                }

                object over = null;
                try { over = Autodesk.Windows.Themes.ThemeManager.GetOverridePaletteTheme(d); } catch { }
                if (over is Autodesk.Windows.Themes.OverridePaletteTheme o)
                {
                    try { if (IsTheme(o.Theme)) found(o.Theme, where + " (OverridePaletteTheme)"); } catch { }
                }

                int n = 0;
                try { n = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetChildrenCount(d) : 0; } catch { }
                for (int i = 0; i < n; i++) stack.Push(VisualTreeHelper.GetChild(d, i));
            }
        }

        private static IEnumerable<object> BindingSources(DependencyObject d, DependencyProperty dp)
        {
            BindingExpressionBase b;
            try { b = BindingOperations.GetBindingExpressionBase(d, dp); } catch { yield break; }
            if (b is BindingExpression be) { if (be.ResolvedSource != null) yield return be.ResolvedSource; }
            else if (b is MultiBindingExpression mb)
            {
                foreach (var x in mb.BindingExpressions.OfType<BindingExpression>())
                {
                    if (x.ResolvedSource != null)
                    {
                        yield return x.ResolvedSource;
                    }
                    else if (b is PriorityBindingExpression pb)
                    {
                        foreach (var y in pb.BindingExpressions.OfType<BindingExpression>())
                    if (y.ResolvedSource != null) yield return y.ResolvedSource;
                    }
                }
            }
        }

        private static IEnumerable<object> Values(ResourceDictionary rd, int depth = 0)
        {
            var list = new List<object>();
            try { foreach (var k in rd.Keys) { try { list.Add(rd[k]); } catch { } } } catch { }
            if (depth < 3)
                foreach (var m in rd.MergedDictionaries) list.AddRange(Values(m, depth + 1));
            return list;
        }

        private static void Take(object th, string where)
        {
            if (Themes.TryGetValue(th, out var f)) return;
            f = new Found { Theme = th, Where = where };
            Themes[th] = f;
            if (!Skin.Unfrozen(th)) { f.Frozen = true; return; }
            Filter(f);
        }

        private static void Filter(Found f)
        {
            int from = f.Kept.Count;
            Skin.Filter(f.Theme, f.Kept, _look);
            for (int i = from; i < f.Kept.Count; i++)
            {
                object now = null;
                try { now = f.Kept[i].Prop.GetValue(f.Kept[i].Node); } catch { }
                f.Given.Add(now);
            }
        }

        /// <summary>
        /// A theme whose part set its colours again (the file tabs read them again when a
        /// drawing opens): what it set is filtered, past Limit given up (it would flicker).
        /// </summary>
        private static void Keep()
        {
            foreach (var f in Themes.Values)
            {
                if (f.Frozen || f.Again > Limit) continue;
                bool changed = false;
                for (int i = 0; i < f.Kept.Count && !changed; i++)
                {
                    object now = null;
                    try { now = f.Kept[i].Prop.GetValue(f.Kept[i].Node); } catch { }
                    changed = !ReferenceEquals(now, f.Given[i]) && !Equals(now, f.Given[i]);
                }

                if (!changed) continue;
                f.Again++;

                // What it holds now is AutoCAD's: kept as what it had, then filtered again.
                f.Kept.Clear();
                f.Given.Clear();
                Filter(f);
            }
        }

        private static void Tabs(DependencyObject d)
        {
            string n = d.GetType().Name;
            if (d is Control c && n == "SwitchContentControl" && Tabbed.Add(c))
            {
                DependencyPropertyDescriptor.FromProperty(Control.BackgroundProperty, typeof(Control))?.AddValueChanged(c, OnTab);
                c.Loaded += OnTabLoaded;
                Fix(c);
            }
            else if (d is ItemsControl ic && n == "SwitchItemsControl" && Lists.Add(ic))
            {
                ((INotifyCollectionChanged)ic.Items).CollectionChanged += OnList;
            }
        }

        private static void OnTab(object sender, EventArgs e) { if (sender is Control c) Work.Time("colours: a tab recoloured (its colour changed)", () => Fix(c)); }

        private static void OnTabLoaded(object sender, RoutedEventArgs e) { if (sender is Control c) Work.Time("colours: a tab recoloured (loaded)", () => Fix(c)); }

        private static void OnList(object sender, NotifyCollectionChangedEventArgs e)
        {
            var ic = Lists.FirstOrDefault(l => ReferenceEquals(l.Items, sender));
            if (ic == null) return;

            // Once the new tabs are made:
            ic.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                if (!_on) return;
                int nodes = 0;
                Work.Time("colours: the tabs walked (a tab added)", () => Visit(ic, "tabs", (th, where) => { }, ref nodes));
            }));
        }

        /// <summary>
        /// The shapes of the template of a tab bound to its Background, or given its colour:
        /// </summary>
        private static IEnumerable<Shape> Shapes(Control c)
        {
            var stack = new Stack<(DependencyObject, int)>();
            stack.Push((c, 0));
            while (stack.Count > 0)
            {
                var (d, depth) = stack.Pop();
                if (d is Shape sh && !ReferenceEquals(d, c))
                {
                    var be = BindingOperations.GetBindingExpression(sh, Shape.FillProperty);
                    if (TabShapes.Contains(sh) || (be?.ParentBinding?.Path?.Path == "Background" && (be.ResolvedSource == null || ReferenceEquals(be.ResolvedSource, c))))
                        yield return sh;
                }

                // Not into the content (the name of the drawing, its close button):
                if (depth >= 4 || d is ContentPresenter) continue;
                int k = 0;
                try { k = d is Visual ? VisualTreeHelper.GetChildrenCount(d) : 0; } catch { }
                for (int i = 0; i < k; i++) stack.Push((VisualTreeHelper.GetChild(d, i), depth + 1));
            }
        }

        private static void Fix(Control c)
        {
            if (!_on || !Tabbed.Contains(c)) return;
            var bg = c.Background;
            if (bg != null) _tabTypes.Add(bg.GetType().Name + " " + c.ReadLocalValue(Control.BackgroundProperty)?.GetType().Name);
            Brush m = null;
            if (bg != null && !TabMapped.TryGetValue(bg, out m))
            {
                m = MapTab(bg) ?? bg;
                TabMapped[bg] = m;
            }

            foreach (var sh in Shapes(c).ToList())
            {
                if (m == null) continue;
                if (!ReferenceEquals(sh.Fill, m)) sh.SetValue(Shape.FillProperty, m);
                if (TabShapes.Add(sh)) _tabFixed++;
            }
        }

        /// <summary>
        /// A brush of a tab in the look (a plain colour or a gradient), null when it stays:
        /// </summary>
        private static Brush MapTab(Brush b)
        {
            switch (b)
            {
                case SolidColorBrush sc:
                    var m = Skin.Map(sc.Color, _look);
                    if (m == sc.Color) return null;
                    var ns = new SolidColorBrush(m) { Opacity = sc.Opacity };
                    ns.Freeze();
                    return ns;
                case GradientBrush g:
                    var ng = g.Clone();
                    bool any = false;
                    foreach (var st in ng.GradientStops)
                    {
                        var mm = Skin.Map(st.Color, _look);
                        if (mm != st.Color) { st.Color = mm; any = true; }
                    }

                    if (!any) return null;
                    ng.Freeze();
                    return ng;
                default:
                    return null;
            }
        }

        private static void TabsBack()
        {
            foreach (var c in Tabbed)
            {
                DependencyPropertyDescriptor.FromProperty(Control.BackgroundProperty, typeof(Control))?.RemoveValueChanged(c, OnTab);
                c.Loaded -= OnTabLoaded;
            }

            // The shapes bound to Background again (their style gives the binding back):
            foreach (var sh in TabShapes) try { sh.ClearValue(Shape.FillProperty); } catch { }
            Tabbed.Clear();
            TabShapes.Clear();
            TabMapped.Clear();
            _tabFixed = 0;
            foreach (var ic in Lists) ((INotifyCollectionChanged)ic.Items).CollectionChanged -= OnList;
            Lists.Clear();
        }

        private static void Undo()
        {
            TabsBack();
            foreach (var f in Themes.Values)
            {
                foreach (var (node, prop, was) in Enumerable.Reverse(f.Kept))
                    try { prop.SetValue(node, was); } catch { }
            }

            Themes.Clear();
            Walked.Clear();
            _sources = -1;
        }

        private static string Hex(Color c) => "#" + c.R.ToString("X2", CultureInfo.InvariantCulture) + c.G.ToString("X2", CultureInfo.InvariantCulture) + c.B.ToString("X2", CultureInfo.InvariantCulture);

        private static void Colours2(List<string> r)
        {
            void One(string prefix, string getName, string colName, string darkName, int max)
            {
                ProcessModule mod = null;
                foreach (ProcessModule m in Process.GetCurrentProcess().Modules)
                    if (m.ModuleName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { mod = m; break; }
                if (mod == null) { r.Add(prefix + ": not loaded"); return; }
                var ex = new Dictionary<string, nint>();
                NativeThemes.Exports(mod.BaseAddress, ex, x => x == getName || x == colName || x == darkName);
                if (!ex.TryGetValue(getName, out var g) || !ex.TryGetValue(colName, out var c)) { r.Add(mod.ModuleName + ": functions not found"); return; }
                nint theme = Marshal.GetDelegateForFunctionPointer<StaticFn>(g)();
                r.Add(mod.ModuleName + ": current theme " + (theme == nint.Zero ? "none" : "found")
                    + (ex.TryGetValue(darkName, out var d) ? ", dark " + Marshal.GetDelegateForFunctionPointer<IntFn>(d)() : ""));
                if (theme == nint.Zero) return;
                var get = Marshal.GetDelegateForFunctionPointer<ColorFn>(c);
                var line = new StringBuilder();
                for (int e = 0; e < max; e++)
                {
                    uint v;
                    try { v = get(theme, e); }
                    catch (System.Exception x) { r.Add("  element " + e + ": " + x.GetType().Name + ", stopped"); break; }
                    var col = Color.FromRgb((byte)(v & 0xFF), (byte)((v >> 8) & 0xFF), (byte)((v >> 16) & 0xFF));
                    line.Append(e.ToString(CultureInfo.InvariantCulture).PadLeft(4) + " " + Hex(col) + (v >> 24 != 0 ? "/" + (v >> 24).ToString("X2", CultureInfo.InvariantCulture) : "   ") + (Blue(col) ? "*" : " "));
                    if (e % 8 == 7) { r.Add(line.ToString()); line.Clear(); }
                }

                if (line.Length > 0) r.Add(line.ToString());
            }

            r.Add("* = a blue-grey of AutoCAD");
            One("adui", "?GetCurrentTheme@CAcColorTheme@@SAAEBV1@XZ", "?GetRGBColor@CAcColorTheme@@QEBAKW4AcThemeElement@1@@Z",
                "?IsDarkTheme@CAcColorTheme@@SAHXZ", 400);
            r.Add("");
            One("AdApplicationFrame", "?GetCurrentTheme@AdColorTheme@@SAPEAV1@XZ", "?GetRGBColor@AdColorTheme@@UEBAKW4AdThemeElement@1@@Z",
                "-", 120);
        }

        /// <summary>
        /// The functions exported by the modules of AutoCAD whose name speaks of the frame
        /// (AdImpApplicationFrame draws the title bar in C++) and of its colours:
        /// </summary>
        private static void Frame(List<string> r)
        {
            int n = 0;
            foreach (ProcessModule m in Process.GetCurrentProcess().Modules)
            {
                var into = new Dictionary<string, nint>();
                try
                {
                    bool frame = m.ModuleName.StartsWith("AdApplicationFrame", StringComparison.OrdinalIgnoreCase)
                        || m.ModuleName.StartsWith("AdImp", StringComparison.OrdinalIgnoreCase);
                    NativeThemes.Exports(m.BaseAddress, into, x => frame
                        || x.Contains("ColorTheme", StringComparison.Ordinal) || x.Contains("ColourTheme", StringComparison.Ordinal) || x.Contains("ThemeColor", StringComparison.Ordinal)
                        || ((x.Contains("ApplicationFrame", StringComparison.Ordinal) || x.Contains("TitleBar", StringComparison.Ordinal)) && (x.Contains("Color", StringComparison.Ordinal) || x.Contains("Theme", StringComparison.Ordinal))));
                }
                catch { continue; }
                foreach (var k in into.Keys.OrderBy(k => k))
                {
                    if (n++ >= 500) { r.Add("  ..."); return; }
                    r.Add("  " + m.ModuleName + ": " + k);
                }
            }

            if (n == 0) r.Add("  none");
        }

        private static string Trim(string path)
        {
            var parts = path.Split(" > ");
            return parts.Length <= 6 ? path : parts[0] + " > ... > " + string.Join(" > ", parts.Skip(parts.Length - 5));
        }

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumProc f, nint l);

        [DllImport("user32.dll")]
        private static extern bool EnumChildWindows(nint p, EnumProc f, nint l);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(nint h, out uint pid);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(nint h);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(nint h, out RECT r);

        [DllImport("user32.dll")]
        private static extern nint GetParent(nint h);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(nint h, StringBuilder s, int n);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(nint h, StringBuilder s, int n);

        [DllImport("user32.dll")]
        private static extern nint GetDC(nint h);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(nint h, nint dc);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int i);

        [DllImport("gdi32.dll")]
        private static extern nint CreateCompatibleDC(nint dc);

        [DllImport("gdi32.dll")]
        private static extern nint CreateCompatibleBitmap(nint dc, int w, int h);

        [DllImport("gdi32.dll")]
        private static extern nint SelectObject(nint dc, nint o);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(nint d, int x, int y, int w, int h, nint s, int sx, int sy, int op);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(nint o);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(nint dc);

        [DllImport("gdi32.dll")]
        private static extern int GetDIBits(nint dc, nint bmp, uint start, uint lines, [Out] byte[] bits, ref BITMAPINFO bi, uint usage);

        private static string ClassOf(nint h) { var sb = new StringBuilder(256); return GetClassName(h, sb, 256) > 0 ? sb.ToString() : ""; }

        private static string TextOf(nint h) { var sb = new StringBuilder(128); return GetWindowText(h, sb, 128) > 0 ? sb.ToString() : ""; }

        private static void Pixels(List<string> r)
        {
            int vx = GetSystemMetrics(76), vy = GetSystemMetrics(77), vw = GetSystemMetrics(78), vh = GetSystemMetrics(79);
            byte[] bits = new byte[vw * vh * 4];
            nint sdc = GetDC(nint.Zero), mdc = CreateCompatibleDC(sdc), bmp = CreateCompatibleBitmap(sdc, vw, vh);
            bool read;
            try
            {
                var old = SelectObject(mdc, bmp);
                BitBlt(mdc, 0, 0, vw, vh, sdc, vx, vy, 0x00CC0020);
                SelectObject(mdc, old);
                var bi = new BITMAPINFO { Size = 40, Width = vw, Height = -vh, Planes = 1, BitCount = 32 };
                read = GetDIBits(mdc, bmp, 0, (uint)vh, bits, ref bi, 0) != 0;
            }
            finally { DeleteObject(bmp); DeleteDC(mdc); _ = ReleaseDC(nint.Zero, sdc); }
            if (!read) { r.Add("The screen could not be read (GetDIBits): no pixels counted."); return; }

            // Each pixel given to the last (deepest, topmost child) visible window of AutoCAD over it:
            uint pid = (uint)Process.GetCurrentProcess().Id;
            var wins = new List<(nint H, RECT R, int Depth)>();
            void Add(nint h, int depth)
            {
                if (!IsWindowVisible(h) || !GetWindowRect(h, out var rc) || rc.Right <= rc.Left || rc.Bottom <= rc.Top) return;
                wins.Add((h, rc, depth));
                EnumChildWindows(h, (c, _) => { if (GetParent(c) == h) Add(c, depth + 1); return true; }, nint.Zero);
            }

            var tops = new List<nint>();
            EnumWindows((h, l) => { _ = GetWindowThreadProcessId(h, out uint p); if (p == pid) tops.Add(h); return true; }, nint.Zero);

            // EnumWindows gives the topmost first: the last added wins, so the tops go in reverse.
            tops.Reverse();
            foreach (var h in tops) Add(h, 0);
            var counts = new Dictionary<nint, (int N, Dictionary<uint, int> Cols)>();

            // A grid of one pixel in 2 each way (a quarter of them), enough to find each part:
            for (int y = 0; y < vh; y += 2)
            {
                for (int x = 0; x < vw; x += 2)
                {
                    int i = ((y * vw) + x) * 4;
                    var c = Color.FromRgb(bits[i + 2], bits[i + 1], bits[i]);
                    if (!Blue(c)) continue;
                    int sx = x + vx, sy = y + vy;
                    nint owner = nint.Zero;
                    for (int k = wins.Count - 1; k >= 0; k--)
                    {
                        var w = wins[k].R;
                        if (sx >= w.Left && sx < w.Right && sy >= w.Top && sy < w.Bottom) { owner = wins[k].H; break; }
                    }

                    if (owner == nint.Zero) continue;
                    counts.TryGetValue(owner, out var e);
                    e.Cols ??= new Dictionary<uint, int>();
                    uint key = (uint)((c.R << 16) | (c.G << 8) | c.B);
                    e.Cols[key] = e.Cols.TryGetValue(key, out int m) ? m + 1 : 1;
                    e.N++;
                    counts[owner] = e;
                }
            }

            foreach (var (h, rc, depth) in wins)
            {
                if (!counts.TryGetValue(h, out var e) || e.N < 20) continue;
                var src = HwndSource.FromHwnd(h);
                string chain = ClassOf(h);
                for (nint p = GetParent(h); p != nint.Zero; p = GetParent(p)) chain = ClassOf(p) + " > " + chain;
                r.Add("  " + chain + " \"" + TextOf(h) + "\" " + (rc.Right - rc.Left) + "x" + (rc.Bottom - rc.Top) + " at " + rc.Left + "," + rc.Top
                    + ": " + (e.N * 4) + " px (" + string.Join(" ", e.Cols.OrderByDescending(kv => kv.Value).Take(4).Select(kv => "#" + kv.Key.ToString("X6", CultureInfo.InvariantCulture) + " " + (kv.Value * 4)))
                    + ")" + (src != null ? ", WPF " + src.RootVisual?.GetType().FullName : ""));
            }
        }

        /// <summary>
        /// ---- the windows on the screen ----
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
public int Top;
public int Right;
public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFO
        {
            public int Size;
            public int Width;
            public int Height; public short Planes;
public short BitCount; public int Compression;
public int SizeImage;
public int XPels;
public int YPels;
public int ClrUsed;
public int ClrImportant;
        }

        /// <summary>
        /// A theme found and filtered: what it had (to give it back) and what it was given.
        /// </summary>
        private sealed class Found
        {
            public readonly List<(object Node, PropertyInfo Prop, object Was)> Kept = new();
            public object Theme;
            public string Where;
            public readonly List<object> Given = new();
            public int Again;
            public bool Frozen;
        }
    }
}
