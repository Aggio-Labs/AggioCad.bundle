// Skin.cs - AggioCad.Ribbon: the ribbon and palettes of AutoCAD in the dark of DynALisp (experiment)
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
// EXPERIMENT, not supported by Autodesk. AutoCAD lets a user pick only its Dark or Light theme
// (COLORTHEME). Its interface takes its colours from two theme objects, each a target here:
//   - Ribbon: ComponentManager.CurrentTheme (AdWindows.dll, Autodesk.Internal.Windows.Theme):
//     the brushes of the ribbon, its tabs and panels (Ribbon, Ribbon.MainTab), the application
//     menu and the frame, which the controls of the ribbon are bound to.
//   - Palettes: PaletteSettings.CurrentTheme of ThemeManager (AdUiPalettes.dll,
//     Autodesk.Windows.Palettes.PaletteTheme): the colours of the palettes made in WPF (Layer
//     Properties, QuickCalc...), and of the status bar, the file tabs, the command line and the
//     menus; with them, the native themes of the palettes written in C++ (Properties), found
//     in AutoCAD by NativeThemes.cs.
// While a target is on and AutoCAD is in its dark theme, every colour of its theme goes through
// a filter (Map): the greys and blue-greys of the surfaces take the hue of the DynALisp windows
// (Installer\Windows\Engine\Session.cs) and get darker, the light ones (the texts) take their
// hue, the saturated ones (the blue of what is picked) and the icons stay as they are.
//
// The theme is put in a copy made current, so AutoCAD tells every part drawn from it (the
// title bar keeps its own copy of the colours, read when a theme is made current); changed in
// place when AutoCAD takes the copy back twice, and it is not frozen. Turned off, the colours it had are given back.
// Everything is done when AutoCAD is idle with no command running (Host.OnIdle), at most once
// a second; anything not found (another version of AdWindows) leaves the ribbon as it is and
// says why in (Agl:RibbonSkin).
//
// On while Display is on in Agl-Settings (DynalispDisplayOn) and its Interface
// (DynalispInterface) is one of the looks below (AggioCad Dark, Midnight, Blueprint, Forest,
// Ember, Plum; DynALisp Dark, DynALisp Neutral and DynALisp, the former names of the first two, still read),
// read here from the registry when the
// plugin loads, and again when the Lisp side calls (Agl:RibbonSkin) after the settings are
// saved; the former Palettes and Ribbon settings (DynalispPaletteColors, DynalispRibbonColors)
// are read in its place while it is not set. The WPF parts with a theme of their own (the
// file tabs) follow by Hosted.cs, the themes in C++ (the native lists, the title bar) by
// CppThemes.cs.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Windows;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Ribbon
{
    public static class Skin
    {
        public static readonly SkinTarget Ribbon = new SkinTarget("ribbon", "DynalispRibbonColors",
            () => ComponentManager.CurrentTheme,
            t => ComponentManager.CurrentTheme = (Autodesk.Internal.Windows.Theme)t);

        public static readonly SkinTarget Palettes = new SkinTarget("palettes", "DynalispPaletteColors",
            () => Autodesk.Windows.Themes.ThemeManager.PaletteSettings.CurrentTheme,
            t => Autodesk.Windows.Themes.ThemeManager.PaletteSettings.CurrentTheme = (Autodesk.Windows.Palettes.PaletteTheme)t);

        /// <summary>
        /// A colour more saturated than this is a colour, not a grey: it stays.
        /// </summary>
        private const double Grey = 0.35;

        /// <summary>
        /// A colour lighter than this is a text or a light line: it only takes the hue.
        /// </summary>
        private const double Light = 0.6;
        private const int Fast = 20000;

        private static readonly SkinTarget[] Targets = { Ribbon, Palettes };

        /// <summary>
        /// What was done when, from the time the plugin loaded (Agl:RibbonSkin "Timeline"):
        /// each status that changed, the idle gaps longer than 300 ms, the main window shown.
        /// </summary>
        private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
        private static readonly List<string> Timeline = new();
        private static readonly Dictionary<string, string> LastStatus = new();

        private static bool _due = true;
        private static int _next = Environment.TickCount;

        /// <summary>
        /// How often the colours are checked: every 100 ms for 20 s after the plugin loads, the
        /// settings are read again, COLORTHEME changes or a drawing is opened (the palettes,
        /// the tabs and their themes are made one after the other then, and each would show the
        /// blue-greys of AutoCAD for a second or two), once a second after that (Hosted.cs and
        /// CppThemes.cs every 2 s).
        /// </summary>
        private static int _fastUntil = Environment.TickCount + Fast;

        /// <summary>
        /// While Settling, a timer of the dispatcher calls OnIdle too: AutoCAD raises no Idle
        /// while it opens the first drawing and runs its startup (the Lisp of the drawings), the
        /// time its palettes and tabs are made, and each stayed in the blue-greys of AutoCAD
        /// until then.
        /// </summary>
        private static System.Windows.Threading.DispatcherTimer _timer;
        private static long _lastTick = -1;
        private static bool _shown;

        /// <summary>
        /// Every colour of the theme through Map; keep (in place): where to remember what it was.
        /// Returns how many were changed.
        /// The look the filter puts the colours in, while a theme is filtered:
        /// </summary>
        private static Look _look = Look.Dark;

        public static bool Settling => Environment.TickCount - _fastUntil < 0;

        public static void Mark(string what)
        {
            if (Timeline.Count < 400) Timeline.Add(Clock.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture).PadLeft(7) + " ms  " + what);
        }

        public static List<string> TimelineReport() => new List<string>(Timeline);

        public static void Settle()
        {
            _fastUntil = Environment.TickCount + Fast;
            if (_timer != null && !_timer.IsEnabled && !Work.IsOff("timers")) _timer.Start();
        }

        /// <summary>
        /// The timer stopped or started again (Agl:RibbonWork "Off" "timers"):
        /// </summary>
        public static void Timer(bool on) { if (on) _timer?.Start(); else _timer?.Stop(); }

        /// <summary>
        /// Applied again at the next idle (a part turned off or on, Work.cs):
        /// </summary>
        public static void Due() { _due = true; _next = Environment.TickCount; }

        public static void Start()
        {
            Read();
            AcApp.SystemVariableChanged += (s, e) =>
            {
                if (string.Equals(e.Name, "COLORTHEME", StringComparison.OrdinalIgnoreCase)) { _due = true; Settle(); }
            };
            AcApp.DocumentManager.DocumentCreated += (s, e) => { Mark("drawing opened"); Settle(); };
            Mark("plugin loaded");
            try
            {
                _timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Normal)
                { Interval = TimeSpan.FromMilliseconds(100) };

                // Stopped once settled (it ticked 10 times a second for nothing after that), started
                // again by Settle:
                _timer.Tick += (s, e) =>
                {
                    if (!Settling) { _timer.Stop(); return; }
                    Work.Count("colours: timer of the first 20 s");
                    Tick("timer");
                };
                _timer.Start();
            }
            catch (System.Exception ex) { Mark("timer: " + ex.Message); }

            // A dark cover over AutoCAD until the ribbon and the palettes are in the look (Cover.cs):
            if (Palettes.Wanted && Dark()) Cover.Show(Palettes.Look);

            // At once, as the plugin loads with AutoCAD: the palettes and the ribbon are drawn
            // in the colours of DynALisp from the start, never first in those of AutoCAD.
            Tick("load");
        }

        /// <summary>
        /// The settings, from the registry (setenv / getenv: FixedProfile\General):
        /// </summary>
        public static void Read()
        {
            bool on = Env("DynalispDisplayOn") == "1";

            // The Interface of Display (DynalispInterface) colours them all; before it, the
            // Ribbon and the Palettes were each a setting of their own (still read, until saved).
            string ifc = new[] { "DynalispInterface", Palettes.Setting, Ribbon.Setting }
                .Select(Env).FirstOrDefault(v => !string.IsNullOrEmpty(v));
            foreach (var t in Targets)
            {
                var look = Look.Of(ifc);
                t.Wanted = on && look != null;
                if (look != null) t.Look = look;
            }

            _due = true;
            _next = Environment.TickCount;
            Settle();
        }

        public static bool Dark()
        {
            try { return Convert.ToInt32(AcApp.GetSystemVariable("COLORTHEME"), CultureInfo.InvariantCulture) == 0; }
            catch { return true; }
        }

        /// <summary>
        /// Run by Host.OnIdle: the skin put on, kept on (AutoCAD makes another theme current when
        /// COLORTHEME changes or the ribbon is made again) or taken off, once a second at most
        /// (every 100 ms while Settling).
        /// </summary>
        public static void OnIdle() => Tick("idle");

        /// <summary>
        /// The theme and every part of it, for Hosted.cs: they are filtered here, never there.
        /// </summary>
        public static void Parts(object node, HashSet<object> into)
        {
            if (node == null || !into.Add(node)) return;
            foreach (var p in Props(node))
            {
                object v;
                try { v = p.GetValue(node); } catch { continue; }
                if (v is Freezable && IsPart(v.GetType())) Parts(v, into);
            }
        }

        /// <summary>
        /// A copy of a theme, of its own type, or null: the Theme of the ribbon, frozen while
        /// AutoCAD starts, clones into a RibbonTheme, which ComponentManager.CurrentTheme does
        /// not take; a new Theme given its values, even part by part, drew the quick access
        /// toolbar and the InfoCenter light (tried twice in AutoCAD 2027: their colours are not
        /// in properties a copy reaches), so the target waits until AutoCAD makes a theme current
        /// that can be changed in place (about 3 s after it starts).
        /// </summary>
        public static object CopyOf(object cur)
        {
            var c = ((Freezable)cur).Clone();
            return cur.GetType().IsInstanceOfType(c) ? c : null;
        }

        public static bool Unfrozen(object theme)
        {
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            return Unfrozen(theme, seen);
        }

        public static int Filter(object theme, List<(object, PropertyInfo, object)> keep, Look look)
        {
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            var was = _look;
            _look = look;
            try { return Filter(theme, keep, seen); }
            finally { _look = was; }
        }

        // ---- the filter ----

        /// <summary>
        /// A colour of AutoCAD's dark theme in the dark of the DynALisp windows: a grey (not
        /// saturated) takes their hue; a dark one gets darker; a saturated one stays.
        /// </summary>
        public static Color Map(Color c) => Map(c, _look);

        public static Color Map(Color c, Look look)
        {
            if (c.A == 0) return c;
            ToHsl(c, out double h, out double s, out double l);
            if (s > Grey && l > 0.08 && l < 0.92) return c;
            if (l < Light) l *= look.Darker;
            return FromHsl(c.A, look.Hue, Math.Min(Math.Max(s, look.MinSat), look.MaxSat), l);
        }

        public static double Lightness(Color c) { ToHsl(c, out _, out _, out double l); return l; }

        internal static void ToHsl(Color c, out double h, out double s, out double l)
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

        private static void Timed(string name, Action step)
        {
            long t0 = Clock.ElapsedMilliseconds;
            Work.Time("colours: " + name, step);
            long d = Clock.ElapsedMilliseconds - t0;
            if (d > 50) Mark(name + " took " + d + " ms");
        }

        private static void Track(string name, Func<string> status)
        {
            string s;
            try { s = status(); } catch (System.Exception ex) { s = "error: " + ex.Message; }
            if (LastStatus.TryGetValue(name, out var was) && was == s) return;
            LastStatus[name] = s;
            Mark(name + ": " + s);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool IsWindowVisible(nint hwnd);

        private static string Env(string name)
        {
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey;
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(root + @"\FixedProfile\General");
                return key?.GetValue(name) as string;
            }
            catch { return null; }
        }

        private static void Tick(string from)
        {
            long now = Clock.ElapsedMilliseconds;
            if (from == "idle")
            {
                if (_lastTick >= 0 && now - _lastTick > 300 && Timeline.Count < 400) Mark("no idle for " + (now - _lastTick) + " ms");
                _lastTick = now;
            }

            if (!_shown)
            {
                try { if (AcApp.MainWindow != null && IsWindowVisible(AcApp.MainWindow.Handle)) { _shown = true; Mark("main window shown (" + from + ")"); } } catch { }
            }

            if (Cover.Shown) Cover.Check(Ribbon.Done && Palettes.Done);
            if (!_due && !Targets.Any(t => t.Busy)) return;
            if (Environment.TickCount - _next < 0) return;
            _next = Environment.TickCount + (Settling ? 100 : 1000);
            _due = false;
            bool on = Palettes.Wanted && Dark();

            // Each part turned off for a test (Work.cs) gives its colours back:
            bool On(string part) => on && !Work.IsOff(part);

            // Each step timed for the Timeline (one of more than 50 ms is marked); the title bar
            // and the lists of the palettes first, the cheapest and most seen:
            // The themes in C++ of the native lists and buttons and of the title bar:
            Timed("C++", () => CppThemes.Apply(On("cpp"), Palettes.Look));

            // The palettes written in C++ (Properties), by their native themes:
            Timed("native", () => NativeThemes.Apply(On("native"), Palettes.Look));
            foreach (var t in Targets) Timed(t.Name, t.Apply);

            // The WPF parts with a theme of their own (the file tabs):
            Timed("hosted", () => Hosted.Apply(On("hosted"), Palettes.Look));

            // The web pages (Start), by a script in their browser:
            Timed("web", () => WebPages.Apply(On("web"), Palettes.Look));
            if (Timeline.Count < 400)
            {
                Track("ribbon", Ribbon.Status);
                Track("palettes", Palettes.Status);
                Track("native", NativeThemes.Status);
                Track("hosted", Hosted.Status);
                Track("C++", CppThemes.Status);
            }
        }

        // ---- the walk of the theme ----

        /// <summary>
        /// The parts of a theme are Freezable objects of Autodesk (RibbonTheme, TabTheme,
        /// ApplicationMenuTheme...); their colours are its Brush and Color properties.
        /// </summary>
        private static bool IsPart(Type t) =>
            typeof(Freezable).IsAssignableFrom(t) && !typeof(Brush).IsAssignableFrom(t)
            && (t.Namespace ?? "").StartsWith("Autodesk", StringComparison.Ordinal);

        private static IEnumerable<PropertyInfo> Props(object node) =>
            node.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0);

        private static bool Unfrozen(object node, HashSet<object> seen)
        {
            if (node == null || !seen.Add(node)) return true;
            if (node is Freezable f && f.IsFrozen) return false;
            foreach (var p in Props(node))
            {
                if (IsPart(p.PropertyType))
                {
                    object v;
                    try { v = p.GetValue(node); } catch { continue; }
                    if (!Unfrozen(v, seen)) return false;
                }
            }

            return true;
        }

        private static int Filter(object node, List<(object, PropertyInfo, object)> keep, HashSet<object> seen)
        {
            if (node == null || !seen.Add(node)) return 0;
            int n = 0;
            foreach (var p in Props(node))
            {
                object v;
                try { v = p.GetValue(node); } catch { continue; }
                if (v == null) continue;
                if (IsPart(p.PropertyType) || (v is Freezable && IsPart(v.GetType()))) { n += Filter(v, keep, seen); continue; }
                if (!p.CanWrite || p.SetMethod == null || !p.SetMethod.IsPublic) continue;
                object nv = v is Brush b ? MapBrush(b) : v is Color c ? Map(c) : null;
                if (nv == null || Equals(nv, v)) continue;
                try
                {
                    p.SetValue(node, nv);
                    keep?.Add((node, p, v));
                    n++;
                }
                catch { }
            }

            return n;
        }

        private static Brush MapBrush(Brush b)
        {
            switch (b)
            {
                case SolidColorBrush s:
                    var c = Map(s.Color);
                    if (c == s.Color) return null;
                    var ns = new SolidColorBrush(c) { Opacity = s.Opacity };
                    ns.Freeze();
                    return ns;
                case GradientBrush g:
                    var ng = g.Clone();
                    bool any = false;
                    foreach (var stop in ng.GradientStops)
                    {
                        var m = Map(stop.Color);
                        if (m != stop.Color) { stop.Color = m; any = true; }
                    }

                    if (!any) return null;
                    ng.Freeze();
                    return ng;
                default:
                    return null;    // images and drawings: left as they are
            }
        }

        private static Color FromHsl(byte a, double h, double s, double l)
        {
            double q = l < 0.5 ? l * (1 + s) : l + s - (l * s), p = (2 * l) - q;
            double k = h / 360;
            static double Ch(double p, double q, double t)
            {
                if (t < 0) t += 1;
                if (t > 1) t -= 1;
                if (t < 1.0 / 6) return p + ((q - p) * 6 * t);
                if (t < 0.5) return q;
                if (t < 2.0 / 3) return p + ((q - p) * ((2.0 / 3) - t) * 6);
                return p;
            }

            static byte B(double v) => (byte)Math.Round(Math.Clamp(v, 0, 1) * 255);
            return Color.FromArgb(a, B(Ch(p, q, k + (1.0 / 3))), B(Ch(p, q, k)), B(Ch(p, q, k - (1.0 / 3))));
        }
    }

    /// <summary>
    /// The Lisp function of the skin (see LangCommands: a static class cannot hold it).
    /// </summary>
    public class SkinCommands
    {
        /// <summary>
        /// (Agl:RibbonSkin ["Palettes"]): reads the settings again, applies or removes the skin
        /// the next time AutoCAD is idle, and returns what it does with the ribbon (or the
        /// palettes): "DynALisp (57 colours)", "off", "waiting for the dark theme", "not found:
        /// ..." (Agl-Settings, Agl-Diagnostics).
        /// </summary>
        [LispFunction("Agl:RibbonSkin")]
        public static object RibbonSkin(ResultBuffer args)
        {
            try
            {
                Skin.Read();
                FileTabs.Read();
                string which = args?.AsArray().Select(v => v.Value as string).FirstOrDefault(v => v != null);
                if (string.Equals(which, "Web", StringComparison.OrdinalIgnoreCase))
                {
                    var wb = new ResultBuffer();

                    // "Detail": what AutoCAD gives to reach its browser, long, in a text file of %TEMP%:
                    if (args.AsArray().Any(v => string.Equals(v.Value as string, "Detail", StringComparison.OrdinalIgnoreCase)))
                    {
                        string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AggioCad-Web.txt");
                        var lines = WebPages.Report(true);
                        System.IO.File.WriteAllLines(file, lines);
                        return file + " (" + lines.Count + " lines)";
                    }

                    foreach (var line in WebPages.Report()) wb.Add(new TypedValue((int)LispDataType.Text, line));
                    return wb;
                }

                if (string.Equals(which, "Timeline", StringComparison.OrdinalIgnoreCase))
                {
                    // What was done when since the plugin loaded, in a text file of %TEMP%:
                    string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AggioCad-Timeline.txt");
                    var lines = Skin.TimelineReport();
                    lines.Insert(0, "AggioCad - the colours of the interface, what was done when (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ")");
                    System.IO.File.WriteAllLines(file, lines);
                    return file + " (" + lines.Count + " lines)";
                }

                if (string.Equals(which, "Hosted", StringComparison.OrdinalIgnoreCase))
                {
                    // What still shows the blue-greys of AutoCAD, long, in a text file of %TEMP%:
                    string file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AggioCad-Hosted.txt");

                    // "Push": the current CAcColorTheme given to the native themes (an experiment):
                    if (args.AsArray().Any(v => string.Equals(v.Value as string, "Push", StringComparison.OrdinalIgnoreCase)))
                        return CppThemes.Push();

                    // "Colors": the colour themes of AutoCAD in C++, read only:
                    var lines = Hosted.Report(args.AsArray().Any(v => string.Equals(v.Value as string, "Colors", StringComparison.OrdinalIgnoreCase)));
                    System.IO.File.WriteAllLines(file, lines);
                    return file + " (" + lines.Count + " lines)";
                }

                if (string.Equals(which, "Native", StringComparison.OrdinalIgnoreCase))
                {
                    // What was found of the native palettes, one string each (a diagnostic);
                    // "Search" first searches every module for the names of the themes:
                    bool Arg(string a) => args.AsArray().Any(v => string.Equals(v.Value as string, a, StringComparison.OrdinalIgnoreCase));
                    if (Arg("Search")) NativeThemes.Search();
                    var rb = new ResultBuffer();
                    rb.Add(new TypedValue((int)LispDataType.Text, "ribbon: " + Skin.Ribbon.Status() + ", " + Skin.Ribbon.Again + " themes made current again"));
                    rb.Add(new TypedValue((int)LispDataType.Text, "palettes: " + Skin.Palettes.Status() + ", " + Skin.Palettes.Again + " themes made current again"));
                    foreach (var line in NativeThemes.Report(Arg("Exports"))) rb.Add(new TypedValue((int)LispDataType.Text, line));
                    return rb;
                }

                if (!string.Equals(which, "Palettes", StringComparison.OrdinalIgnoreCase)) return Skin.Ribbon.Status();
                string st = Skin.Palettes.Status();
                return Skin.Palettes.Wanted && Skin.Dark() ? st + "; " + NativeThemes.Status() + "; " + CppThemes.Status() : st;
            }
            catch (System.Exception ex) { return "error: " + ex.Message; }
        }
    }

    /// <summary>
    /// One theme object of AutoCAD put in the colours of DynALisp: how to get it and make
    /// another one current, the setting that turns it on, and what it changed.
    /// </summary>
    public sealed class SkinTarget
    {
        public readonly string Name;
        public readonly string Setting;
        public bool Wanted;

        /// <summary>
        /// The look chosen (AggioCad Dark, Midnight...), and the one the theme was put in:
        /// </summary>
        public Look Look = Look.Dark;

        /// <summary>
        /// The themes AutoCAD made current again after one was put in the colours of DynALisp:
        /// past Limit, AutoCAD fights back (they would flicker), and the target gives up.
        /// </summary>
        public int Again;

        /// <summary>
        /// A copy of the theme made current even when it is not frozen, until AutoCAD made
        /// another one current CopyTries times:
        /// </summary>
        public bool Copy = true;

        private const int Limit = 5;
        private const int CopyTries = 2;
        private readonly Func<object> _get;
        private readonly Action<object> _set;

        /// <summary>
        /// The theme changed in place: (object, property, value it had), to give them back.
        /// </summary>
        private readonly List<(object Node, PropertyInfo Prop, object Was)> _changed = new();

        private Look _applied;
        private string _fail;
        private object _inPlace;        // the theme changed in place
        private object _copy;
        private object _orig;    // the copy made current, and the theme it was made from
        private int _count;             // the colours changed
        private bool _gaveUp;
        private bool _waiting;

        public SkinTarget(string name, string setting, Func<object> get, Action<object> set)
        {
            Name = name; Setting = setting; _get = get; _set = set;
        }

        public bool Busy => Wanted || _inPlace != null || _copy != null;

        /// <summary>
        /// In the look (or not wanted, given up, AutoCAD light): the cover can be taken away.
        /// </summary>
        public bool Done => !Wanted || Work.IsOff("themes") || _gaveUp || !Skin.Dark() || ((_inPlace != null || _copy != null) && _applied == Look);

        /// <summary>
        /// The themes this target changed or made current, and the one a copy was made from
        /// (Hosted.cs leaves them to it):
        /// </summary>
        public IEnumerable<object> Themes() => new[] { _inPlace, _copy, _orig, Current() }.Where(t => t != null);

        public string Status()
        {
            if (!Wanted) return "off";
            if (_gaveUp) return "given up: AutoCAD made " + Again + " other themes current";
            if (_fail != null) return "not found: " + _fail;
            if (!Skin.Dark()) return "waiting for the dark theme";
            if (_waiting && _inPlace == null && _copy == null) return "waiting: its theme is frozen and cannot be copied";
            if (_inPlace != null) return Look.Name + " (" + _count + " colours)";
            if (_copy != null) return Look.Name + " (" + _count + " colours, copy of the theme)";
            return Look.Name + " (on the next idle)";
        }

        public void Apply()
        {
            try { Run(); }
            catch (System.Exception ex) { _fail = ex.Message; Host.Log(Name + " colours: " + ex.Message); }
        }

        private object Current()
        {
            try { return _get(); }
            catch (System.Exception ex) { _fail = ex.Message; return null; }
        }

        private void Run()
        {
            object cur = Current();
            if (cur == null) { _fail ??= Name + " theme"; return; }
            _fail = null;
            if (Wanted && Skin.Dark() && !Work.IsOff("themes"))
            {
                bool same = ReferenceEquals(cur, _inPlace) || ReferenceEquals(cur, _copy);
                if (_gaveUp || (same && _applied == Look)) return;

                // Another theme made current by AutoCAD (or another look chosen): the former
                // one given back first.
                if (!same && (_inPlace != null || _copy != null)) Again++;
                Undo();
                if (same) cur = Current();
                if (Again > Limit) { _gaveUp = true; Host.Log(Name + " colours: given up, " + Again + " themes made current"); return; }

                // A copy made current when it may be: AutoCAD tells every part drawn from the
                // theme that it changed (the title bar of AutoCAD keeps its own copy of the
                // colours, read when a theme is made current); in place when AutoCAD made
                // another theme current again too often (it takes the copy back).
                // (a theme that cannot be copied, the one of the ribbon: in place when it may be)
                object copy = null;
                bool unfrozen = Skin.Unfrozen(cur);
                if (!(unfrozen && !(Copy && Again < CopyTries)))
                {
                    copy = Skin.CopyOf(cur);
                    if (copy == null && !unfrozen) { _waiting = true; return; }
                }

                _waiting = false;
                if (copy == null)
                {
                    _count = Skin.Filter(cur, _changed, Look);
                    _inPlace = cur;
                    _applied = Look;
                }
                else
                {
                    _count = Skin.Filter(copy, null, Look);
                    _applied = Look;
                    _orig = cur;
                    _copy = copy;
                    _set(copy);
                }
            }
            else { Undo(); _gaveUp = false; Again = 0; }
        }

        /// <summary>
        /// The colours given back: the theme changed in place, or the theme the copy was made
        /// from made current again (when AutoCAD has not made another one current since).
        /// </summary>
        private void Undo()
        {
            foreach (var (node, prop, was) in Enumerable.Reverse(_changed))
                try { prop.SetValue(node, was); } catch { }
            _changed.Clear();
            _inPlace = null;
            if (_copy != null)
            {
                if (ReferenceEquals(Current(), _copy)) _set(_orig);
                _copy = null;
                _orig = null;
            }

            _count = 0;
        }
    }

    /// <summary>
    /// A look the greys of AutoCAD are put in: the value of the setting (Ribbon, Palettes), the
    /// hue and saturation the greys take, and how much darker the surfaces get.
    /// </summary>
    public sealed class Look
    {
        /// <summary>
        /// AggioCad Dark, the default: a neutral grey, no hue, the panels near 17 % (#2C2C2C),
        /// beside a model space almost black (#121212). Formerly DynALisp Dark, and DynALisp Neutral before it.
        /// </summary>
        public static readonly Look Dark = new Look("AggioCad Dark", new[] { "DynALisp Dark", "DynALisp Neutral" }, 0, 0, 0, 0.62);

        /// <summary>
        /// Midnight: the blue-grey of the dark DynALisp windows (#252A32, #313844: 217 degrees,
        /// 10 to 16 %), darker: AutoCAD's dark panels (a lightness of about 28 %) near 20 %.
        /// Formerly DynALisp.
        /// </summary>
        public static readonly Look Midnight = new Look("Midnight", new[] { "DynALisp" }, 217, 0.10, 0.16, 0.70);

        // The same in a hue of their own, more saturated so they tell apart at a glance:
        // Blueprint, the navy of old blueprints; Forest, a fir green; Ember, a warm charcoal;
        // Plum, an aubergine.
        public static readonly Look Blueprint = new Look("Blueprint", null, 212, 0.40, 0.45, 0.70);

        public static readonly Look Forest = new Look("Forest", null, 152, 0.22, 0.28, 0.66);
        public static readonly Look Ember = new Look("Ember", null, 22, 0.24, 0.32, 0.66);
        public static readonly Look Plum = new Look("Plum", null, 285, 0.22, 0.28, 0.66);
        public readonly string Name;
        public readonly string[] Was;
        public readonly double Hue;
        public readonly double MinSat;
        public readonly double MaxSat;
        public readonly double Darker;

        private static readonly Look[] All = { Dark, Midnight, Blueprint, Forest, Ember, Plum };

        private Look(string name, string[] was, double hue, double minSat, double maxSat, double darker)
        {
            Name = name; Was = was ?? new string[0]; Hue = hue; MinSat = minSat; MaxSat = maxSat; Darker = darker;
        }

        /// <summary>
        /// The look of a value of the setting (its name, or the name it had before), null for
        /// any other (not set, off):
        /// </summary>
        public static Look Of(string name) => string.IsNullOrEmpty(name) ? null : All.FirstOrDefault(l => l.Name == name || l.Was.Contains(name));
    }
}
