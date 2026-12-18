// Plugin.cs - AggioCad.Lineweights: the lineweights shown at their plotted width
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
// Scaled lineweights (the Display window of Agl-Settings: DynalispScaledLineweights, Object or
// PlotStyle, applied while DynalispDisplayOn is 1; not set by default): the curves of
// a drawing (lines, arcs, circles, polylines, ellipses, splines, the lines of the patterns of
// the hatches, in blocks and xrefs too) are
// shown as a band of the width they plot at, in the units of the drawing, so the band grows
// and shrinks with the zoom as the drawing does, where LWDISPLAY shows a width in pixels.
//
//   - The width is the lineweight on paper times the scale (Core\Widths.cs): in the Model tab
//     the annotation scale (CANNOSCALE), in a viewport of a layout its own scale, in paper
//     space 1. The lineweight is the object's (ByLayer: its layer's, Default: LWDEFAULT), or,
//     with PlotStyle, the one of the plot style table of
//     the layout (.ctb by the colour, .stb by the plot style name), the object's when the
//     style says "Use object lineweight" (Core\PlotStyles.cs).
//     In a block, an object on layer 0 takes the layer of the block reference and ByBlock
//     its colour, lineweight and plot style, as when plotting (Context.cs).
//   - An object on layer 0 (DynalispScaledLineweightsLayer0) or on a layer that does not plot,
//     Defpoints too (DynalispScaledLineweightsNoPlot), may be shown at a lineweight chosen,
//     whatever its own or its pen (hundredths of mm; not set: as any other object).
//   - A DrawableOverrule of the curves (Wide.cs) does it; what it cannot draw (a curve out of
//     its plane, a polyline that has a width of its own, a lineweight of 0.00 mm) is drawn
//     by AutoCAD as before. It never acts while plotting (the plot style does the plot) nor
//     in a visual style other than 2D Wireframe.
//   - What it reads of a drawing (its layers, its viewports and their scales, the plot style
//     table of each layout) is kept by drawing (State.cs) and read again on the main thread,
//     when AutoCAD is idle, after a layer, a viewport or a layout was modified or CANNOSCALE,
//     LWDEFAULT, MEASUREMENT or PSTYLEMODE changed. The drawing is regenerated only when a
//     curve would be drawn wider or thinner (State.Refresh): switching between the Model tab
//     and a layout changes none, and is not followed by a regeneration.
//   - (Agl:ScaledLineweights "Explain" handle) says why an object is as wide as it is
//     (Explain.cs), for the Assistant.
//   - The Lineweight monitor (Agl-LineweightMonitor, (Agl:LineweightMonitor "Toggle"), for the
//     session, Escape turns it off): a box beside the cursor with the properties of the
//     object under it as set and as resolved, its pen and the width it is shown at
//     (Monitor.cs, Box.cs), on or off whatever the setting says.
//   - (Agl:ScaledLineweights "Off" "hatches") leaves a part to AutoCAD for the session, to
//     find what makes a drawing slow to show (hatches, blocks, xrefs, ends; "On" "all" gives
//     them back; Parts.cs).
//   - (Agl:ScaledLineweights) says what it does; (Agl:ScaledLineweights "Apply") reads the
//     settings again and regenerates the drawings (the current one now, the others when they
//     become current). The plugin reads its settings itself when it loads.
// Built for .NET 8 (AutoCAD 2025 and 2026) and .NET 10 (AutoCAD 2027 and later), see
// AggioCad.Lineweights.csproj.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using AggioCad.Diagnostics;
using AggioCad.Lineweights.Core;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.PlottingServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(AggioCad.Lineweights.Plugin))]
[assembly: CommandClass(typeof(AggioCad.Lineweights.Plugin))]

namespace AggioCad.Lineweights
{
    /// <summary>
    /// The settings (setenv / getenv: the FixedProfile\General key of the profile), read when
    /// the plugin loads and when the Lisp says they changed.
    /// </summary>
    public static class Settings
    {
        public static bool On { get; private set; }
        public static bool PlotStyle { get; private set; } // else the lineweight of the object

        /// <summary>
        /// The lineweight (hundredths of mm) of the objects on layer 0 and on the layers that do
        /// not plot, whatever their own or their pen; null: as any other object.
        /// </summary>
        public static int? Layer0 { get; private set; }
        public static int? NoPlot { get; private set; }

        public static void Read()
        {
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey;
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(root + @"\FixedProfile\General"))
                {
                    // Object or PlotStyle (Display of Agl-Settings), applied while Display is on:
                    string k = key?.GetValue("DynalispScaledLineweights") as string;
                    On = (k == "Object" || k == "PlotStyle") && (key?.GetValue("DynalispDisplayOn") as string) == "1";
                    PlotStyle = k == "PlotStyle";
                    Layer0 = Widths.Chosen(key?.GetValue("DynalispScaledLineweightsLayer0") as string);
                    NoPlot = Widths.Chosen(key?.GetValue("DynalispScaledLineweightsNoPlot") as string);
                }
            }
            catch { On = false; }
        }
    }

    public class Plugin : IExtensionApplication
    {
        private static readonly HashSet<Document> Stale = new HashSet<Document>();          // regenerated when idle
        private static Wide _overrule;
        private static Context _context;
        private static bool _added;
        private static string _error;
        private static readonly Dictionary<Database, string> Checks = new Dictionary<Database, string>();   // read again when idle, regenerated only if a width changed
        private static readonly int Regenerated = Steps.Name("scaled lineweights: idle check and regeneration");
        private static long _regens;
        private static long _checked;
        private static string _lastRegen;
        private static PlotReactorManager _plots;
        private static volatile bool _plotting;
        private static bool _idle;
        private static (bool On, bool PlotStyle, int? Layer0, int? NoPlot)? _applied;
        private static readonly int Changed = Steps.Name("scaled lineweights: layers, layouts and viewports changed");

        /// <summary>
        /// (Agl:ScaledLineweights): what the plugin does. (Agl:ScaledLineweights "Apply"): the
        /// settings were just changed, read them again and regenerate the drawings.
        /// </summary>
        [LispFunction("Agl:ScaledLineweights")]
        public static object ScaledLineweights(ResultBuffer args)
        {
            string what = null;
            if (args != null)
                foreach (TypedValue tv in args) { what = tv.Value as string; break; }
            if (string.Equals(what, "Apply", StringComparison.OrdinalIgnoreCase)) Apply();
            bool on = string.Equals(what, "On", StringComparison.OrdinalIgnoreCase);
            if (on || string.Equals(what, "Off", StringComparison.OrdinalIgnoreCase))
            {
                string part = null;
                int i = 0;
                foreach (TypedValue tv in args) if (i++ == 1) part = tv.Value as string;
                if (!Parts.Set(part ?? "", on)) return "Not a part: " + (part ?? "(none)") + " (hatches, blocks, xrefs, ends or all)";
                lock (Stale) foreach (Document doc in AcApp.DocumentManager) Stale.Add(doc);
                _lastRegen = "a part turned " + (on ? "on" : "off");
                Later();
            }

            if (string.Equals(what, "Explain", StringComparison.OrdinalIgnoreCase))
            {
                string handle = null;
                int i = 0;
                foreach (TypedValue tv in args) if (i++ == 1) handle = tv.Value as string;
                try { return Explain.Of(handle ?? ""); }
                catch (System.Exception ex) { return "Could not explain: " + ex.Message; }
            }

            return Status();
        }

        public void Initialize()
        {
            Steps.Publish("scaled lineweights");
            try
            {
                Monitor.Restore();
                AcApp.BeginQuit += (s, e) => Monitor.Restore();
                AcApp.SystemVariableChanged += OnSysVar;
                AcApp.DocumentManager.DocumentActivated += OnActivated;
                AcApp.DocumentManager.DocumentCreated += (s, e) => { Watch(e.Document); Monitor.Watch(e.Document); Parts.ReadDocs(); };
                AcApp.DocumentManager.DocumentToBeDestroyed += (s, e) =>
                {
                    Parts.ReadDocs(e.Document);
                    Monitor.Forget(e.Document);
                    lock (Stale) Stale.Remove(e.Document);
                    lock (Checks) Checks.Remove(e.Document.Database);
                };
                foreach (Document doc in AcApp.DocumentManager) Watch(doc);
                Parts.ReadDocs();
                _plots = new PlotReactorManager();
                _plots.BeginPlot += (s, e) => _plotting = true;
                _plots.EndPlot += (s, e) => _plotting = false;
                Apply();
            }
            catch (System.Exception ex) { _error = ex.Message; }
        }

        public void Terminate() => Monitor.Restore();

        /// <summary>
        /// (Agl:LineweightMonitor): "on" or "off". "Toggle", "On" or "Off" turns the box of
        /// the object under the cursor on or off first (Monitor.cs).
        /// </summary>
        [LispFunction("Agl:LineweightMonitor")]
        public static object LineweightMonitor(ResultBuffer args)
        {
            string what = null;
            if (args != null)
                foreach (TypedValue tv in args) { what = tv.Value as string; break; }
            if (string.Equals(what, "Toggle", StringComparison.OrdinalIgnoreCase)) Monitor.Set(!Monitor.On);
            else if (string.Equals(what, "On", StringComparison.OrdinalIgnoreCase)) Monitor.Set(true);
            else if (string.Equals(what, "Off", StringComparison.OrdinalIgnoreCase)) Monitor.Set(false);
            return Monitor.On ? "on" : "off";
        }

        private static string Status()
        {
            if (_error != null) return "not added: " + _error;
            string monitor = Monitor.On ? "; Lineweight monitor on, " + Monitor.Shown + " objects read"
                + (Monitor.LastError != null ? ", last error: " + Monitor.LastError : "") : "";
            if (!Settings.On) return "off" + monitor;
            double s = (double)Wide.Ticks / Stopwatch.Frequency;
            return "on: " + (Settings.PlotStyle ? "plot style" : "object") + " lineweights, "
                + (Settings.Layer0 is int z ? "layer 0 at " + (z / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + " mm, " : "")
                + (Settings.NoPlot is int n ? "non-plotting layers at " + (n / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + " mm, " : "")
                + Wide.Drawn + " curves drawn wide in " + s.ToString("0.00", CultureInfo.InvariantCulture) + " s, "
                + Wide.Native + " left to AutoCAD (" + Wide.Unknown + " in a block drawn apart from its references), "
                + _regens + " regenerations asked" + (_lastRegen != null ? " (last: " + _lastRegen + ")" : "")
                + ", " + _checked + " changes that needed none"
                + Parts.Said()
                + (Wide.LastError != null ? ", last error: " + Wide.LastError : "") + monitor;
        }

        /// <summary>
        /// Adds or removes the overrule as the setting says, and regenerates every drawing when
        /// what they show changed.
        /// </summary>
        private static void Apply()
        {
            Settings.Read();
            State.ReadDirs();
            try
            {
                if (Settings.On && !_added)
                {
                    _overrule ??= new Wide();
                    Overrule.AddOverrule(RXObject.GetClass(typeof(Curve)), _overrule, false);
                    Overrule.AddOverrule(RXObject.GetClass(typeof(Hatch)), _overrule, false);
                    _overrule.SetCustomFilter();
                    _context ??= new Context();
                    Overrule.AddOverrule(RXObject.GetClass(typeof(BlockReference)), _context, false);
                    Overrule.AddOverrule(RXObject.GetClass(typeof(Dimension)), _context, false);
                    Overrule.AddOverrule(RXObject.GetClass(typeof(MLeader)), _context, false);
                    _context.SetCustomFilter();
                    Overrule.Overruling = true;
                    _added = true;
                }
                else if (!Settings.On && _added)
                {
                    Overrule.RemoveOverrule(RXObject.GetClass(typeof(Curve)), _overrule);
                    Overrule.RemoveOverrule(RXObject.GetClass(typeof(Hatch)), _overrule);
                    Overrule.RemoveOverrule(RXObject.GetClass(typeof(BlockReference)), _context);
                    Overrule.RemoveOverrule(RXObject.GetClass(typeof(Dimension)), _context);
                    Overrule.RemoveOverrule(RXObject.GetClass(typeof(MLeader)), _context);
                    _added = false;
                }

                _error = null;
            }
            catch (System.Exception ex) { _error = ex.Message; }
            State.DropAll();
            Monitor.Changed();
            var now = (Settings.On, Settings.PlotStyle, Settings.Layer0, Settings.NoPlot);
            bool changed = _applied == null ? Settings.On : !_applied.Value.Equals(now) && (Settings.On || _applied.Value.On);
            _applied = now;
            if (!changed) return;
            lock (Stale) foreach (Document doc in AcApp.DocumentManager) Stale.Add(doc);
            _lastRegen = "the setting";
            Later();
        }

        /// <summary>
        /// The objects whose change changes the widths: noted only (a type looked up), the
        /// drawing read again and regenerated when AutoCAD is idle.
        /// </summary>
        private static void Watch(Document doc)
        {
            try { doc.Database.ObjectModified += OnModified; } catch { }
        }

        private static void OnModified(object sender, ObjectEventArgs e)
        {
            var o = e.DBObject;
            if (!_added)
            {
                // Read again by the Lineweight monitor only, which needs no regeneration:
                if (Monitor.On && (o is LayerTableRecord || o is Layout || o is Viewport) && sender is Database d)
                {
                    State.Drop(d);
                    Monitor.Changed();
                }

                return;
            }

            if (!(o is LayerTableRecord || o is Layout || o is Viewport)) return;
            long t0 = Steps.Begin();
            try
            {
                if (Monitor.On && o is LayerTableRecord) Monitor.Changed();
                if (o is LayerTableRecord l && State.LayerChanged(l)) Check(sender as Database, "a layer");
                else if (o is Layout lay && State.SheetChanged(lay)) Check(sender as Database, "a layout");
                else if (o is Viewport vp && State.ScaleChanged(vp)) Check(sender as Database, "a viewport");
            }
            finally { Steps.End(Changed, t0); }
        }

        private static void OnSysVar(object sender, Autodesk.AutoCAD.ApplicationServices.SystemVariableChangedEventArgs e)
        {
            string n = e.Name?.ToUpperInvariant();
            if (!_added)
            {
                if (Monitor.On && (n == "CANNOSCALE" || n == "LWDEFAULT" || n == "MEASUREMENT" || n == "PSTYLEMODE"))
                {
                    var d = AcApp.DocumentManager.MdiActiveDocument;
                    if (d != null) State.Drop(d.Database);
                    Monitor.Changed();
                }

                return;
            }

            if (n == "CANNOSCALE" || n == "LWDEFAULT" || n == "MEASUREMENT" || n == "PSTYLEMODE")
            {
                var doc = AcApp.DocumentManager.MdiActiveDocument;

                // CANNOSCALE follows the viewport made current in a layout: only the Model tab
                // shows it.
                if (n == "CANNOSCALE" && doc != null && doc.Database.TileMode == false) return;
                if (doc != null) Check(doc.Database, n);
            }
        }

        /// <summary>
        /// A change that may change the widths: the drawing is read again when AutoCAD is idle,
        /// and regenerated only when a width did change. Switching between the Model tab and a
        /// layout modifies the layouts and viewports and gives CANNOSCALE back: none of it
        /// changes a width, and a regeneration of every viewport froze AutoCAD for a second or
        /// two in a drawing of many xrefs.
        /// </summary>
        private static void Check(Database db, string why)
        {
            if (db == null) return;
            lock (Checks) Checks[db] = why;
            Later();
        }

        private static void OnActivated(object sender, DocumentCollectionEventArgs e)
        {
            bool stale;
            lock (Stale) stale = e.Document != null && Stale.Contains(e.Document);
            if (!stale && e.Document != null) lock (Checks) stale = Checks.ContainsKey(e.Document.Database);
            if (stale) Later();
        }

        private static void Later()
        {
            if (_idle) return;
            _idle = true;
            AcApp.Idle += OnIdle;
        }

        /// <summary>
        /// The current drawing, if it was noted, is read again and regenerated (all its
        /// viewports: the widths of the others are kept by AutoCAD until then).
        /// </summary>
        private static void OnIdle(object sender, EventArgs e)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;

            // Never while a plot or its preview is made, nor while a command runs: a
            // regeneration there broke the preview (a title block drawn twice, the layout left
            // empty). The work waits for the next idle moment after it.
            if (doc != null && (_plotting || !doc.Editor.IsQuiescent)) return;
            AcApp.Idle -= OnIdle;
            _idle = false;
            if (doc == null) return;
            bool forced, check;
            string why;
            lock (Stale) forced = Stale.Remove(doc);
            lock (Checks) { check = Checks.TryGetValue(doc.Database, out why); Checks.Remove(doc.Database); }
            if (!forced && !check) return;
            long t0 = Steps.Begin();
            try
            {
                bool changed = _added && State.Refresh(doc.Database);
                Monitor.Changed();
                if (!forced)
                {
                    if (!changed) { _checked++; return; }
                    _lastRegen = why;
                }

                _regens++;
                dynamic acad = doc.GetAcadDocument();
                acad.Regen(1);     // acAllViewports
            }
            catch (System.Exception ex) { Wide.LastError = ex.Message; }
            finally { Steps.End(Regenerated, t0); }
        }
    }
}
