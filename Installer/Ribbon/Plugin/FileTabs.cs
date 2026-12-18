// FileTabs.cs - AggioCad.Ribbon: a band of colour on the file tabs, by project or sheet set (experiment)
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
// EXPERIMENT, not supported by Autodesk. The file tabs of AutoCAD (FILETAB) are a WPF control
// of AcWindows.dll (Autodesk.AutoCAD.UserControls.DocumentSwitchControl, internal): its tabs
// are the items of its ItemsControl tabDrawings (and of MoreControl, the list of the tabs that
// do not fit), each a WindowData; a drawing is a DrawingWindowData, whose Doc is its Document.
// No API gives them: the control is found among the WPF windows of AutoCAD by the name of its
// type, the items read by the names of their properties. Each tab of a drawing of a project
// gets a thin bar of the colour of its project just left of its title, slanted as the side of
// the tab (the tabs of the list: down their left side), always shown: an element of DynALisp
// added over the grid of the tab (or an adorner), which changes nothing of the control, nor its
// size, nor any element of its template. Anything not found (another version of AcWindows)
// leaves the tabs as they are and is said by (Agl:RibbonFileTabs).
//
// The project of a drawing is found from the folder of the drawing up, as the Lisp side finds it:
//   - Project: the first folder holding a .apj (Project Navigator of AutoCAD Architecture),
//     Remote>>Agl:RevProject of Remote\Agl-Revisions.lsp;
//   - Sheet set: the first folder holding a .dst, Local>>Dyl:FindSheetSetDir of
//     Apps\Utilities\Dyl-OpenFolder.lsp.
// Change them together. A drawing in neither (or never saved) has no band.
//
// Each project keeps its colour for the session: the colour of its name in the palette (the
// same project, the same colour, every day and on every computer), the next one free when
// another project open has it.
//
// On while Display is on in Agl-Settings (DynalispDisplayOn) and its File tabs
// (DynalispFileTabColors) is Project or Sheet set, read here from the registry when the plugin
// loads and again when the Lisp side calls (Agl:RibbonFileTabs) or (Agl:RibbonSkin). Done when
// AutoCAD is idle (Host.OnIdle), twice a second at most; turned off, every band is removed.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using AggioCad.Shared;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Ribbon
{
    public static class FileTabs
    {
        /// <summary>
        /// "Project" or "Sheet set", null while off:
        /// </summary>
        public static string Mode;

        private const double Wide = 2;         // the band, in pixels

        private const double Gap = 4;          // between the band and the title

        /// <summary>
        /// The colours of the projects: saturated, readable on the dark and the light tabs, the
        /// orange and the teal of the logo first.
        /// Also in StartPage.cs of AggioCad.Windows.dll (the dots of the Start page), which calls
        /// ColourIndex by reflection: change them together.
        /// </summary>
        private static readonly Color[] Palette =
        {
            Color.FromRgb(0xF2, 0x8C, 0x28),  // orange
            Color.FromRgb(0x1F, 0xB5, 0xA8),  // teal
            Color.FromRgb(0x3D, 0x8E, 0xF0),  // blue
            Color.FromRgb(0xA0, 0x66, 0xD3),  // purple
            Color.FromRgb(0xE8, 0xC5, 0x47),  // yellow
            Color.FromRgb(0x5C, 0xB8, 0x5C),  // green
            Color.FromRgb(0xE2, 0x5D, 0x8E),  // pink
            Color.FromRgb(0xD9, 0x44, 0x3A),  // red
        };

        private static readonly Brush[] Brushes = Palette.Select(c => { var b = new SolidColorBrush(c); b.Freeze(); return (Brush)b; }).ToArray();

        /// <summary>
        /// The bands shown: the tab (the container of its item) and its band.
        /// </summary>
        private static readonly Dictionary<FrameworkElement, Band> Shown = new(ReferenceEqualityComparer.Instance);

        // ---- the projects ----

        /// <summary>
        /// The project of each folder (the path of its .apj or .dst, "" for none), until the
        /// mode or the drawings open change:
        /// </summary>
        private static readonly Dictionary<string, string> Folders = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The colour of each project for the session (its index in Palette), and the projects
        /// of the tabs at the last pass:
        /// </summary>
        private static readonly Dictionary<string, int> Colours = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The own colour of each project, kept on this computer (User\Start\Colours.csv,
        /// "Colour;File", the index in Palette and the .apj or .dst), so a project keeps it from
        /// one session to the next and the Start page shows it too. A project seen the first time
        /// takes the colour the fewest projects have, the colour of its name first among them:
        /// two projects take the same colour only once each colour is taken. Read again when the
        /// file changed (another session of AutoCAD).
        /// </summary>
        private static readonly Dictionary<string, int> Own = new(StringComparer.OrdinalIgnoreCase);

        private static string _fail;
        private static int _tabs;
        private static int _colours;
        private static bool _hidden;           // the file tabs not shown (FILETABSTATE 0)
        private static bool _due = true;
        private static bool _waiting = true;   // the mode changed, not applied yet
        private static int _next = Environment.TickCount;
        private static int _nextFind = Environment.TickCount;
        private static FrameworkElement _ctl;  // the DocumentSwitchControl
        private static string _docsSeen = "";
        private static HashSet<string> _open = new(StringComparer.OrdinalIgnoreCase);
        private static DateTime _ownStamp = DateTime.MinValue;

        public static void Start() => Read();

        /// <summary>
        /// The settings, from the registry (setenv / getenv: FixedProfile\General):
        /// </summary>
        public static void Read()
        {
            string m = Env("DynalispDisplayOn") == "1" ? Env("DynalispFileTabColors") : null;
            string mode = m == "Project" || m == "Sheet set" ? m : null;
            if (mode != Mode) { Folders.Clear(); _fail = null; _waiting = true; }
            Mode = mode;
            _due = true;
            _next = Environment.TickCount;
        }

        public static string Status()
        {
            if (Mode == null) return "off";
            if (_fail != null) return "not found: " + _fail;
            if (_waiting) return Mode + " (on the next idle)";
            if (_hidden) return Mode + " (the file tabs are hidden: FILETAB shows them)";
            return Mode + " (" + _tabs + " tabs, " + _colours + " colours)"
                + (KeptFile.Refused.Count > 0 ? "; colours of the projects not kept: Colours.csv of a newer format, left as it is" : "");
        }

        /// <summary>
        /// AutoCAD idle: the bands shown again, twice a second at most (the tabs change with no
        /// event: a drawing opened, saved under another name, a tab dragged...).
        /// </summary>
        public static void OnIdle()
        {
            if (Mode == null && Shown.Count == 0) { _due = false; return; }
            if (!_due && Environment.TickCount - _next < 0) return;
            _due = false;
            _next = Environment.TickCount + 500;
            try { Apply(); }
            catch (System.Exception ex) { _fail = ex.GetType().Name + ": " + ex.Message; }
            _waiting = false;
        }

        /// <summary>
        /// The colour of a project (its index in Palette) for the Start page of AggioCad.Windows.dll,
        /// which calls it by reflection: the colour of its tabs while it is open, else its own.
        /// </summary>
        public static int ColourIndex(string project)
        {
            if (string.IsNullOrEmpty(project)) return -1;
            if (_open.Contains(project) && Colours.TryGetValue(project, out int k)) return k;
            return Kept(project);
        }

        /// <summary>
        /// A side of the tab in the coordinates of on: (x at the top, x at the bottom, top, bottom).
        /// The tab of AutoCAD 2027 is a grid of a Rectangle (its body) and Paths 10 px wide (the
        /// slanted separators of the tabs, / ): the side is the leftmost leaning edge of its
        /// shapes as tall as the tab nearly; a straight side (x the same) when none leans.
        /// </summary>
        public static (double, double, double, double) LeftEdge(FrameworkElement on, FrameworkElement tab, Size size)
        {
            (double, double, double, double)? best = null;
            try
            {
                foreach (var sh in Below(tab).OfType<System.Windows.Shapes.Shape>())
                {
                    if (sh.Visibility != System.Windows.Visibility.Visible || sh.ActualHeight < size.Height * 0.6) continue;
                    var geo = sh.RenderedGeometry?.GetFlattenedPathGeometry();
                    if (geo == null || geo.IsEmpty()) continue;
                    var to = sh.TransformToVisual(on);
                    var pts = new List<Point>();
                    foreach (var f in geo.Figures)
                    {
                        pts.Add(to.Transform(f.StartPoint));
                        foreach (var seg in f.Segments)
                        {
                            if (seg is PolyLineSegment pl) foreach (var pt in pl.Points) pts.Add(to.Transform(pt));
                            else if (seg is LineSegment ls) pts.Add(to.Transform(ls.Point));
                        }
                    }

                    if (pts.Count < 2) continue;
                    double top = pts.Min(q => q.Y), bot = pts.Max(q => q.Y);
                    if (bot - top < size.Height * 0.6) continue;
                    double xt = pts.Where(q => q.Y - top < 1.5).Min(q => q.X);
                    double xb = pts.Where(q => bot - q.Y < 1.5).Min(q => q.X);
                    if (Math.Abs(xt - xb) < 1) continue;
                    if (best == null || Math.Min(xt, xb) < Math.Min(best.Value.Item1, best.Value.Item2))
                        best = (xt, xb, top, bot);
                }
            }
            catch { }
            return best ?? (0, 0, 0, size.Height);
        }

        /// <summary>
        /// The left of the title of the tab in the coordinates of on, NaN when it has none, or of
        /// what is shown just before it: the padlock of a drawing opened read-only or locked by
        /// another user (an Image beside the title), so that the band goes before the padlock, as
        /// before the title of the other tabs, never between them. Only what stands left of the
        /// title and right of the side of the tab, never the close button (a ButtonBase).
        /// </summary>
        public static double TextLeft(FrameworkElement on, FrameworkElement tab)
        {
            try
            {
                TextBlock title = null;
                foreach (var v in Below(tab))
                    if (v is TextBlock t && t.IsVisible && !string.IsNullOrWhiteSpace(t.Text) && t.ActualWidth > 0) { title = t; break; }
                if (title == null) return double.NaN;
                double tx = title.TransformToVisual(on).Transform(new Point(0, 0)).X;
                var (xt, xb, _, _) = LeftEdge(on, tab, on.RenderSize);
                double side = Math.Min(xt, xb);
                double left = tx;
                foreach (var e in Before(title, tab))
                {
                    double x = e.TransformToVisual(on).Transform(new Point(0, 0)).X;
                    if (x + e.ActualWidth <= tx + 1 && x >= side - 1 && x < left) left = x;
                }

                return left;
            }
            catch { }
            return double.NaN;
        }

        // ---- the diagnostic ----

        /// <summary>
        /// What AutoCAD gives of its file tabs: the control, its lists, each tab with its drawing
        /// and its project, then the tree of the control (types, names, sizes) for a version of
        /// AutoCAD whose tabs are not found.
        /// </summary>
        public static List<string> Report()
        {
            var lines = new List<string>
            {
                "AggioCad file tabs - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                "Status: " + Status(),
                "AutoCAD: " + Safe(() => AcApp.GetSystemVariable("ACADVER")) + ", FILETAB " + Safe(() => AcApp.GetSystemVariable("FILETABSTATE")),
            };
            _nextFind = Environment.TickCount;
            lines.Add("Own colours: " + Safe(() => { Kept(""); return Own.Count + " projects in " + OwnFile(); }));
            lines.AddRange(KeptFile.Report());
            var ctl = Control();
            int sources = 0;
            foreach (PresentationSource src in PresentationSource.CurrentSources)
            {
                sources++;
                lines.Add("WPF window: " + (src?.RootVisual?.GetType().FullName ?? "(none)"));
            }

            lines.Add(sources + " WPF windows");
            if (ctl == null) { lines.Add("DocumentSwitchControl: not found"); return lines; }
            lines.Add("DocumentSwitchControl: " + ctl.GetType().AssemblyQualifiedName);
            lines.Add("Adorner layer above it: " + (AdornerLayer.GetAdornerLayer(ctl) != null ? "yes" : "no"));
            foreach (var (list, side) in Lists(ctl))
            {
                lines.Add("");
                lines.Add("List " + (list.Name ?? "") + " (" + list.GetType().Name + "), " + list.Items.Count + " items" + (side ? ", the drop-down list" : ""));
                foreach (var item in list.Items)
                {
                    var tab = list.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement;
                    var doc = DocOf(item);
                    string title = Safe(() => item.GetType().GetProperty("Title")?.GetValue(item));
                    lines.Add("  " + item.GetType().Name + " \"" + title + "\"" +
                              ", drawing: " + (doc != null ? Safe(() => doc.Name) : "-") +
                              ", project: " + (doc != null && Mode != null ? (ProjectOf(doc) ?? "-") : "-") +
                              ", tab: " + (tab == null ? "-" : tab.GetType().Name + " " + Size(tab) +
                                           (AdornerLayer.GetAdornerLayer(tab) != null ? ", adorner layer" : ", no adorner layer") +
                                           (Shown.TryGetValue(tab, out var bd) ? ", band: " + bd.How : "") +
                                           ", side " + Edge(tab) + ", title at " + Math.Round(TextLeft(tab, tab), 1)));
                }
            }

            lines.Add("");
            lines.Add("Tree:");
            Tree(ctl, 0, lines);
            return lines;
        }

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

        /// <summary>
        /// ---- the control of the file tabs ----
        /// </summary>
        private static bool Hidden()
        {
            try { return Convert.ToInt32(AcApp.GetSystemVariable("FILETABSTATE"), CultureInfo.InvariantCulture) == 0; }
            catch { return false; }
        }

        /// <summary>
        /// Found among the WPF windows of AutoCAD by the name of its type, then kept while it is
        /// shown; looked for again every 5 seconds at most while it is not found (FILETAB off).
        /// </summary>
        private static FrameworkElement Control()
        {
            if (_ctl != null && PresentationSource.FromVisual(_ctl) != null) return _ctl;
            _ctl = null;
            if (Environment.TickCount - _nextFind < 0) return null;
            _nextFind = Environment.TickCount + 5000;
            foreach (PresentationSource src in PresentationSource.CurrentSources)
            {
                var found = Find(src?.RootVisual, v => v.GetType().Name == "DocumentSwitchControl", 0);
                if (found is FrameworkElement fe) return _ctl = fe;
            }

            return null;
        }

        private static DependencyObject Find(DependencyObject node, Func<DependencyObject, bool> test, int depth)
        {
            if (node == null || depth > 60) return null;
            if (test(node)) return node;
            if (!(node is Visual) && !(node is System.Windows.Media.Media3D.Visual3D)) return null;
            int n = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < n; i++)
            {
                var r = Find(VisualTreeHelper.GetChild(node, i), test, depth + 1);
                if (r != null) return r;
            }

            return null;
        }

        /// <summary>
        /// Its lists of tabs: the tabs shown (tabDrawings) and the tabs that do not fit
        /// (MoreControl, a drop-down list), by their names, else every ItemsControl in it.
        /// </summary>
        private static List<(ItemsControl List, bool Side)> Lists(FrameworkElement ctl)
        {
            var res = new List<(ItemsControl, bool)>();
            if (ctl.FindName("tabDrawings") is ItemsControl tabs) res.Add((tabs, false));
            if (ctl.FindName("MoreControl") is ItemsControl more) res.Add((more, true));
            if (res.Count == 0)
            {
                var first = Find(ctl, v => v is ItemsControl ic && ic.Items.Cast<object>().Any(IsWindow), 0) as ItemsControl;
                if (first != null) res.Add((first, false));
            }

            return res;
        }

        private static bool IsWindow(object item)
        {
            for (var t = item?.GetType(); t != null; t = t.BaseType)
                if (t.Name == "WindowData") return true;
            return false;
        }

        /// <summary>
        /// The drawing of a tab (DrawingWindowData.Doc), null for another tab (the Start tab):
        /// </summary>
        private static Document DocOf(object item)
        {
            try { return item?.GetType().GetProperty("Doc", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(item) as Document; }
            catch { return null; }
        }

        /// <summary>
        /// The project of a drawing (the path of its .apj or .dst), null when it has none:
        /// </summary>
        private static string ProjectOf(Document doc)
        {
            string name;
            try { name = doc?.Name; } catch { return null; }
            if (string.IsNullOrEmpty(name) || !Path.IsPathRooted(name)) return null;
            string dir = Path.GetDirectoryName(name);
            if (dir == null) return null;
            if (!Folders.TryGetValue(dir, out string key))
            {
                key = "";
                string pattern = Mode == "Project" ? "*.apj" : "*.dst";
                for (var d = dir; !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d))
                {
                    string hit = null;
                    try { hit = Directory.EnumerateFiles(d, pattern).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).FirstOrDefault(); }
                    catch { }
                    if (hit != null) { key = hit; break; }
                }

                Folders[dir] = key;
            }

            return key == "" ? null : key;
        }

        /// <summary>
        /// The colours of the projects open, in the order of their tabs: a project already open
        /// keeps its colour; one that appears takes the colour it had this session, else its own
        /// colour (Kept), or the next one free when another project open has it.
        /// </summary>
        private static Dictionary<string, int> Assign(List<string> projects)
        {
            var res = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in projects.Distinct(StringComparer.OrdinalIgnoreCase))
                if (_open.Contains(p) && Colours.TryGetValue(p, out int k)) res[p] = k;
            foreach (var p in projects.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (res.ContainsKey(p)) continue;
                int want = Colours.TryGetValue(p, out int had) ? had : Kept(p);
                int pick = want;
                for (int i = 0; i < Palette.Length; i++)
                {
                    int c = (want + i) % Palette.Length;
                    if (!res.ContainsValue(c)) { pick = c; break; }
                }

                res[p] = pick;
                Colours[p] = pick;
            }

            _open = new HashSet<string>(res.Keys, StringComparer.OrdinalIgnoreCase);
            return res;
        }

        private static string OwnFile()
        {
            string dir = Path.GetDirectoryName(typeof(FileTabs).Assembly.Location) ?? ".";
            for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
            {
                if (File.Exists(Path.Combine(d.FullName, "PackageContents.xml")))
                    return Path.Combine(d.FullName, "User", "Start", "Colours.csv");
            }

            return null;
        }

        private static int Kept(string project)
        {
            int hash = (int)(Hash(Path.GetFileNameWithoutExtension(project ?? "")) % (uint)Palette.Length);
            string file = null;
            try
            {
                file = OwnFile();
                var stamp = file != null && File.Exists(file) ? File.GetLastWriteTimeUtc(file) : DateTime.MinValue;
                if (stamp != _ownStamp)
                {
                    Own.Clear();
                    if (stamp != DateTime.MinValue)
                    {
                        foreach (var line in File.ReadAllLines(file).Skip(1))
                        {
                            int i = line.IndexOf(';', StringComparison.Ordinal);
                            if (i > 0 && int.TryParse(line.Substring(0, i), out int c) && c >= 0 && c < Palette.Length)
                                Own[line.Substring(i + 1)] = c;
                        }
                    }

                    _ownStamp = stamp;
                }
            }
            catch { }
            if (string.IsNullOrEmpty(project)) return -1;     // the file read only (the report)
            if (Own.TryGetValue(project, out int had)) return had;
            var used = new int[Palette.Length];
            foreach (var c in Own.Values) used[c]++;
            int pick = hash;
            for (int i = 0; i < Palette.Length; i++)
            {
                int c = (hash + i) % Palette.Length;
                if (used[c] < used[pick]) pick = c;
            }

            Own[project] = pick;
            try
            {
                // Written only in a format this code knows (a newer one is left as it is: the
                // colour then kept for this session):
                if (file != null && KeptFile.Writable(file, "Colour;File"))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    var lines = new List<string> { "Colour;File" };
                    lines.AddRange(Own.OrderBy(o => o.Key, StringComparer.OrdinalIgnoreCase).Select(o => o.Value + ";" + o.Key));
                    File.WriteAllLines(file, lines);
                    _ownStamp = File.GetLastWriteTimeUtc(file);
                }
            }
            catch { }
            return pick;
        }

        /// <summary>
        /// FNV-1a of the name in lower case: the same on every computer and in every session.
        /// </summary>
        private static uint Hash(string s)
        {
            uint h = 2166136261;
            foreach (char ch in (s ?? "").ToLowerInvariant()) { h ^= ch; h *= 16777619; }
            return h;
        }

        /// <summary>
        /// ---- the bands ----
        /// </summary>
        private static void Apply()
        {
            // The file tabs hidden (FILETABCLOSE): nothing to colour, nothing wrong, and no
            // window of AutoCAD searched for them.
            _hidden = Mode != null && Hidden();
            var ctl = Mode == null || _hidden ? null : Control();
            var keep = new HashSet<FrameworkElement>(ReferenceEqualityComparer.Instance);
            _tabs = 0; _colours = 0;
            if (_hidden) _fail = null;
            else if (Mode != null && ctl == null) _fail = "the file tabs of AutoCAD";
            if (ctl != null)
            {
                _fail = null;
                var lists = Lists(ctl);
                if (lists.Count == 0) _fail = "the list of the file tabs";

                // The drawings open changed: their folders are looked at again.
                string docs = string.Join("|", AcApp.DocumentManager.Cast<Document>().Select(d => { try { return d.Name; } catch { return ""; } }));
                if (docs != _docsSeen) { Folders.Clear(); _docsSeen = docs; }
                var tabs = new List<(FrameworkElement Tab, string Project, bool Side)>();
                foreach (var (list, side) in lists)
                    foreach (var item in list.Items)
                    {
                        if (!IsWindow(item)) continue;
                        var tab = list.ItemContainerGenerator.ContainerFromItem(item) as FrameworkElement;
                        if (tab == null) continue;
                        tabs.Add((tab, ProjectOf(DocOf(item)), side));
                    }

                var colours = Assign(tabs.Where(t => t.Project != null && !t.Side).Select(t => t.Project)
                                         .Concat(tabs.Where(t => t.Project != null && t.Side).Select(t => t.Project)).ToList());
                _colours = colours.Count;
                foreach (var (tab, project, side) in tabs)
                {
                    if (project == null) continue;
                    if (Show(tab, Brushes[colours[project]], side)) { keep.Add(tab); _tabs++; }
                }
            }

            // The bands of the tabs gone, or of a drawing no longer in a project:
            foreach (var tab in Shown.Keys.Where(t => !keep.Contains(t)).ToList())
            {
                Shown[tab].Remove();
                Shown.Remove(tab);
            }
        }

        /// <summary>
        /// The band of a tab, shown or given its colour; false when it cannot be shown.
        /// </summary>
        private static bool Show(FrameworkElement tab, Brush fill, bool side)
        {
            if (Shown.TryGetValue(tab, out var band))
            {
                if (band.Attached()) { band.Set(fill, side); return true; }
                band.Remove();
                Shown.Remove(tab);
            }

            band = Band.On(tab, fill, side);
            if (band == null) return false;
            Shown[tab] = band;
            return true;
        }

        /// <summary>
        /// The band, drawn on an element over the tab (on): a thin bar just left of the title of
        /// the tab, slanted as the left side of the tab (the first shape of the tab whose left
        /// edge leans), from its top to its bottom; down the left side of a tab of the list.
        /// Never hit by the mouse, so the tab is clicked, dragged and closed as before.
        /// </summary>
        private static void Draw(DrawingContext dc, FrameworkElement on, FrameworkElement tab, Brush fill, bool side)
        {
            var size = on.RenderSize;
            if (fill == null || size.Width <= 0 || size.Height <= 0) return;
            if (side) { dc.DrawRectangle(fill, null, new Rect(0, 0, Math.Min(Wide, size.Width), size.Height)); return; }
            var (xt, xb, yt, yb) = LeftEdge(on, tab, size);
            double tx = TextLeft(on, tab);

            // The slant of the side (its x at the top less its x at the bottom), the bar put just
            // left of the title with it: the side found may be the one at the right of the tab.
            double lean = xt - xb;
            double top = double.IsNaN(tx) ? Math.Max(xt, xb) + 4 : tx - Gap - Wide;
            double bot = top - lean;
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(new Point(bot, yb), true, true);
                c.LineTo(new Point(bot + Wide, yb), false, false);
                c.LineTo(new Point(top + Wide, yt), false, false);
                c.LineTo(new Point(top, yt), false, false);
            }

            g.Freeze();
            dc.DrawGeometry(fill, null, g);
        }

        /// <summary>
        /// What may stand before the title: the images of the tab, and the other elements of the
        /// panel of the title, shown and not empty, never a button or what it holds.
        /// </summary>
        private static IEnumerable<FrameworkElement> Before(TextBlock title, FrameworkElement tab)
        {
            var seen = new HashSet<FrameworkElement>();
            var list = new List<FrameworkElement>();
            foreach (var v in Below(tab))
                if (v is System.Windows.Controls.Image im) list.Add(im);
            if (VisualTreeHelper.GetParent(title) is Panel panel)
            {
                foreach (UIElement c in panel.Children)
                    if (c is FrameworkElement fe && !ReferenceEquals(fe, title)) list.Add(fe);
            }

            foreach (var e in list)
            {
                if (e.IsVisible && e.ActualWidth > 0 && e.ActualHeight > 0 && !InButton(e, tab) && seen.Add(e))
                    yield return e;
            }
        }

        private static bool InButton(DependencyObject node, FrameworkElement tab)
        {
            for (var n = node; n != null && !ReferenceEquals(n, tab); n = VisualTreeHelper.GetParent(n))
                if (n is System.Windows.Controls.Primitives.ButtonBase) return true;
            return false;
        }

        /// <summary>
        /// The elements of the tab, from the tab down (never the bands of DynALisp):
        /// </summary>
        private static IEnumerable<DependencyObject> Below(DependencyObject node)
        {
            if (node == null || node is Overlay) yield break;
            yield return node;
            if (!(node is Visual)) yield break;
            int n = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < n; i++)
                foreach (var d in Below(VisualTreeHelper.GetChild(node, i))) yield return d;
        }

        private static void Tree(DependencyObject node, int depth, List<string> lines)
        {
            if (node == null || depth > 25 || lines.Count > 4000) return;
            string name = node is FrameworkElement fe && !string.IsNullOrEmpty(fe.Name) ? " #" + fe.Name : "";
            string dc = node is FrameworkElement f2 && f2.DataContext != null ? " [" + f2.DataContext.GetType().Name + "]" : "";
            string extra = node is Border b ? " border " + b.BorderThickness + " " + b.BorderBrush : "";
            lines.Add(new string(' ', depth * 2) + node.GetType().Name + name + (node is FrameworkElement f3 ? " " + Size(f3) : "") + dc + extra);
            if (!(node is Visual)) return;
            int n = VisualTreeHelper.GetChildrenCount(node);
            for (int i = 0; i < n; i++) Tree(VisualTreeHelper.GetChild(node, i), depth + 1, lines);
        }

        private static string Edge(FrameworkElement tab)
        {
            var (xt, xb, yt, yb) = LeftEdge(tab, tab, tab.RenderSize);
            return "(" + Math.Round(xb, 1) + "," + Math.Round(yb, 1) + ")-(" + Math.Round(xt, 1) + "," + Math.Round(yt, 1) + ")";
        }

        private static string Size(FrameworkElement e) => Math.Round(e.ActualWidth) + "x" + Math.Round(e.ActualHeight);

        private static string Safe(Func<object> f)
        {
            try { return Convert.ToString(f(), CultureInfo.InvariantCulture); } catch (System.Exception ex) { return "(" + ex.GetType().Name + ")"; }
        }

        // The band of a tab, in this order:
        //   - an element of DynALisp (Overlay) added over the content of the first grid of the tab
        //     that is always shown (not a part shown only under the mouse): the band stays
        //     whatever the mouse does, and takes no room;
        //   - else an adorner over the tab (Strip), when the tab has an adorner layer above it;
        //   - else none: never an element of the template recoloured (the first border of the tab
        //     of AutoCAD 2027 is its close button, shown only under the mouse).
        private sealed class Band
        {
            private readonly FrameworkElement _tab;
            private Overlay _over;
            private Grid _grid;
            private Strip _strip;
            private AdornerLayer _layer;

            /// <summary>
            /// The colour, and the band drawn again, only when what it is drawn from changed (its
            /// colour, the size of the tab, the place of its title): a band drawn again twice a
            /// second made WPF lay out the file tabs again during a pan or a zoom.
            /// </summary>
            private string _key;

            private Band(FrameworkElement tab) { _tab = tab; }

            public string How => _over != null ? "grid" : _strip != null ? "adorner" : "-";

            public static Band On(FrameworkElement tab, Brush fill, bool side)
            {
                var b = new Band(tab);
                var grid = HostGrid(tab);
                if (grid != null)
                {
                    b._grid = grid;
                    b._over = new Overlay(tab) { Fill = fill, Side = side };
                    Grid.SetRowSpan(b._over, Math.Max(1, grid.RowDefinitions.Count));
                    Grid.SetColumnSpan(b._over, Math.Max(1, grid.ColumnDefinitions.Count));
                    Panel.SetZIndex(b._over, 10000);
                    grid.Children.Add(b._over);
                    return b;
                }

                var layer = AdornerLayer.GetAdornerLayer(tab);
                if (layer != null)
                {
                    b._layer = layer;
                    b._strip = new Strip(tab) { Fill = fill, Side = side };
                    layer.Add(b._strip);
                    return b;
                }

                return null;
            }

            /// <summary>
            /// Still on its tab (the tab made again from its template, the tab bar again):
            /// </summary>
            public bool Attached()
            {
                if (_over != null)
                {
                    return ReferenceEquals(VisualTreeHelper.GetParent(_over), _grid) && IsAncestor(_tab, _grid)
                           && PresentationSource.FromVisual(_over) != null;
                }

                return _layer != null && ReferenceEquals(AdornerLayer.GetAdornerLayer(_tab), _layer)
                       && (_layer.GetAdorners(_tab)?.Contains(_strip) ?? false);
            }

            public void Set(Brush fill, bool side)
            {
                FrameworkElement on = (FrameworkElement)_over ?? _strip;
                if (on == null) return;
                string key;
                try { key = RuntimeHelpers.GetHashCode(fill) + "|" + side + "|" + on.RenderSize + "|" + TextLeft(on, _tab).ToString("0.0", CultureInfo.InvariantCulture); }
                catch { key = null; }
                if (key != null && key == _key) return;
                _key = key;
                if (_over != null) { _over.Fill = fill; _over.Side = side; _over.InvalidateVisual(); return; }
                _strip.Fill = fill; _strip.Side = side; _strip.InvalidateVisual();
            }

            public void Remove()
            {
                try { if (_over != null) _grid?.Children.Remove(_over); } catch { }
                try { if (_strip != null) _layer?.Remove(_strip); } catch { }
            }

            /// <summary>
            /// The first grid of the tab (from the tab down) as wide as the tab nearly, always
            /// shown: it and every element between it and the tab visible and opaque (a part of
            /// the template shown only under the mouse is hidden or transparent otherwise).
            /// </summary>
            private static Grid HostGrid(FrameworkElement tab)
            {
                var queue = new Queue<(DependencyObject, int)>();
                queue.Enqueue((tab, 0));
                while (queue.Count > 0)
                {
                    var (node, depth) = queue.Dequeue();
                    if (node is UIElement u && (u.Visibility != System.Windows.Visibility.Visible || u.Opacity < 0.99)) continue;
                    if (node is Grid g && g.ActualWidth >= tab.ActualWidth * 0.8 && g.ActualHeight >= tab.ActualHeight * 0.6) return g;
                    if (depth >= 8 || !(node is Visual)) continue;
                    int n = VisualTreeHelper.GetChildrenCount(node);
                    for (int i = 0; i < n; i++) queue.Enqueue((VisualTreeHelper.GetChild(node, i), depth + 1));
                }

                return null;
            }

            private static bool IsAncestor(DependencyObject up, DependencyObject node)
            {
                for (var n = node; n != null; n = VisualTreeHelper.GetParent(n))
                    if (ReferenceEquals(n, up)) return true;
                return false;
            }
        }

        /// <summary>
        /// The band as an element of the tab:
        /// </summary>
        private sealed class Overlay : FrameworkElement
        {
            public Brush Fill;
            public bool Side;
            private readonly FrameworkElement _tab;

            public Overlay(FrameworkElement tab)
            {
                _tab = tab;
                IsHitTestVisible = false;
                Focusable = false;
                HorizontalAlignment = HorizontalAlignment.Stretch;
                VerticalAlignment = VerticalAlignment.Stretch;
            }

            protected override void OnRender(DrawingContext dc) => Draw(dc, this, _tab, Fill, Side);
        }

        /// <summary>
        /// The band as an adorner of the tab:
        /// </summary>
        private sealed class Strip : Adorner
        {
            public Brush Fill;
            public bool Side;

            public Strip(UIElement tab) : base(tab)
            {
                IsHitTestVisible = false;
                IsClipEnabled = true;
            }

            protected override void OnRender(DrawingContext dc) => Draw(dc, this, (FrameworkElement)AdornedElement, Fill, Side);
        }
    }

    /// <summary>
    /// The Lisp function of the file tabs (see LangCommands: a static class cannot hold it).
    /// </summary>
    public class FileTabCommands
    {
        /// <summary>
        /// (Agl:RibbonFileTabs ["Tree"]): reads the settings again, shows or removes the bands the
        /// next time AutoCAD is idle, and returns what it does: "Project (5 tabs, 2 colours)",
        /// "off", "not found: ...". "Tree": what AutoCAD gives of its file tabs, in a text file
        /// of %TEMP% (a diagnostic, for another version of AutoCAD).
        /// </summary>
        [LispFunction("Agl:RibbonFileTabs")]
        public static object RibbonFileTabs(ResultBuffer args)
        {
            try
            {
                FileTabs.Read();
                string which = args?.AsArray().Select(v => v.Value as string).FirstOrDefault(v => v != null);
                if (string.Equals(which, "Tree", StringComparison.OrdinalIgnoreCase))
                {
                    string file = Path.Combine(Path.GetTempPath(), "AggioCad-FileTabs.txt");
                    var lines = FileTabs.Report();
                    File.WriteAllLines(file, lines);
                    return file + " (" + lines.Count + " lines)";
                }

                return FileTabs.Status();
            }
            catch (System.Exception ex) { return "error: " + ex.Message; }
        }
    }
}
