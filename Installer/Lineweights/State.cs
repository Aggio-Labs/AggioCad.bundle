// State.cs - AggioCad.Lineweights: what the widths of a drawing are made from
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
// Kept by drawing, read once and again only when it changes (Plugin.cs drops it): the
// lineweight, colour and plot style of each layer, LWDEFAULT, MEASUREMENT, the annotation
// scale of the Model tab, the scale of each viewport of the layouts (1 for paper space itself)
// and the plot style table of each layout. A draw reads it and never opens an object.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AggioCad.Lineweights.Core;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Lineweights
{
    public sealed class State
    {
        /// <summary>
        /// The folders of the plot styles (Options &gt; Files), read on the main thread by the
        /// plugin: the COM of AutoCAD is not read from a draw.
        /// </summary>
        public static string[] Dirs = Array.Empty<string>();

        public readonly HashSet<ObjectId> Spaces = new HashSet<ObjectId>();   // the blocks of the layouts (Model, paper spaces)
        public readonly Dictionary<ObjectId, Layer> Layers = new Dictionary<ObjectId, Layer>();
        public readonly Dictionary<ObjectId, View> Views = new Dictionary<ObjectId, View>();
        public readonly Dictionary<ObjectId, string> Sheets = new Dictionary<ObjectId, string>();   // the plot style table of each layout
        public bool Metric;

        public ObjectId LayerZero;
        public bool ColorDependent;
        public int LwDefault = 25;
        public View Model = new View { Scale = 1 };
        private static readonly Dictionary<Database, State> Kept = new Dictionary<Database, State>();

        private static readonly Dictionary<string, (DateTime Time, PlotStyleTable Table)> Tables = new Dictionary<string, (DateTime, PlotStyleTable)>(StringComparer.OrdinalIgnoreCase);
        public static void ReadDirs()
        {
            try
            {
                dynamic prefs = AcApp.Preferences;
                string p = prefs.Files.PrinterStyleSheetPath;
                Dirs = (p ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            }
            catch { }
        }

        public static State Of(Database db)
        {
            lock (Kept)
            {
                if (Kept.TryGetValue(db, out var s)) return s;
                s = Read(db);
                Kept[db] = s;
                return s;
            }
        }

        public static void Drop(Database db) { lock (Kept) Kept.Remove(db); }

        /// <summary>
        /// Reads the drawing again and keeps what it read; true when a curve would be drawn
        /// otherwise than with what was kept (a regeneration is needed), false when nothing
        /// that changes a width changed (a layout made current, a viewport panned, the Model
        /// tab given back its annotation scale) or the drawing was not kept yet.
        /// </summary>
        public static bool Refresh(Database db)
        {
            var now = Read(db);
            lock (Kept)
            {
                bool had = Kept.TryGetValue(db, out var was);

                // In a layout CANNOSCALE is the one of the viewport made current, not the one of
                // the Model tab: the scale of the Model tab read there is kept.
                if (had && !db.TileMode) now.Model.Scale = was.Model.Scale;
                Kept[db] = now;
                return had && !SameWidths(was, now);
            }
        }

        public static void DropAll() { lock (Kept) Kept.Clear(); }

        /// <summary>
        /// Whether a viewport modified has another scale than the one kept (a pan in it is not
        /// worth a regeneration).
        /// </summary>
        public static bool ScaleChanged(Viewport vp)
        {
            lock (Kept)
            {
                if (!Kept.TryGetValue(vp.Database, out var s)) return false;
                if (!s.Views.TryGetValue(vp.ObjectId, out var v)) return true;

                // Paper space itself is always drawn at 1:1, whatever its CustomScale says:
                return !v.Paper && Math.Abs(v.Scale - ScaleOf(vp)) > 1e-12 * Math.Max(1, v.Scale);
            }
        }

        /// <summary>
        /// Whether a layer modified has another lineweight, colour or plot style than the one
        /// kept, or plots no more (or again) while the layers that do not plot have a lineweight
        /// of their own (a layer frozen or turned off is not worth a regeneration).
        /// </summary>
        public static bool LayerChanged(LayerTableRecord l)
        {
            lock (Kept)
            {
                if (!Kept.TryGetValue(l.Database, out var s)) return false;
                if (!s.Layers.TryGetValue(l.ObjectId, out var k)) return true;
                return k.Lineweight != (int)l.LineWeight || k.Aci != (l.Color.IsByAci ? l.Color.ColorIndex : -1)
                    || k.PlotStyle != Safe(() => l.PlotStyleName)
                    || (Settings.NoPlot != null && k.NoPlot != NoPlotOf(l));
            }
        }

        /// <summary>
        /// Whether a layout modified has another plot style table than the one kept.
        /// </summary>
        public static bool SheetChanged(Layout lay)
        {
            lock (Kept)
            {
                if (!Kept.TryGetValue(lay.Database, out var s)) return false;
                return !s.Sheets.TryGetValue(lay.ObjectId, out var name)
                    || !string.Equals(name, Safe(() => lay.CurrentStyleSheet), StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// The view a draw is made in: a viewport of a layout, else the Model tab.
        /// </summary>
        public View ViewOf(ObjectId viewport) =>
            !viewport.IsNull && Views.TryGetValue(viewport, out var v) ? v : Model;

        private static bool SameWidths(State a, State b)
        {
            if (a.Metric != b.Metric || a.ColorDependent != b.ColorDependent || a.LwDefault != b.LwDefault
                || a.LayerZero != b.LayerZero || !a.Spaces.SetEquals(b.Spaces) || !Same(a.Model, b.Model))
                return false;
            if (a.Layers.Count != b.Layers.Count) return false;
            foreach (var kv in a.Layers)
            {
                if (!b.Layers.TryGetValue(kv.Key, out var l)) return false;
                if (l.Lineweight != kv.Value.Lineweight || l.Aci != kv.Value.Aci || l.PlotStyle != kv.Value.PlotStyle
                    || (Settings.NoPlot != null && l.NoPlot != kv.Value.NoPlot)) return false;
            }

            // Each viewport as it is drawn (an unknown one is drawn as the Model tab):
            foreach (var id in a.Views.Keys) if (!Same(a.ViewOf(id), b.ViewOf(id))) return false;
            foreach (var id in b.Views.Keys) if (!Same(a.ViewOf(id), b.ViewOf(id))) return false;
            return true;
        }

        private static bool Same(View a, View b) =>
            ReferenceEquals(a.Table, b.Table) && Math.Abs(a.Scale - b.Scale) <= 1e-12 * Math.Max(1, a.Scale);

        private static double ScaleOf(Viewport vp) => vp.CustomScale > 0 ? 1 / vp.CustomScale : 1;

        private static State Read(Database db)
        {
            var s = new State
            {
                Metric = db.Measurement == MeasurementValue.Metric,
                LayerZero = db.LayerZero,
                ColorDependent = db.PlotStyleMode,
            };
            try { s.LwDefault = Convert.ToInt32(AcApp.GetSystemVariable("LWDEFAULT"), CultureInfo.InvariantCulture); } catch { }
            using (var tr = db.TransactionManager.StartOpenCloseTransaction())
            {
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                foreach (ObjectId id in lt)
                {
                    var l = (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    s.Layers[id] = new Layer
                    {
                        Lineweight = (int)l.LineWeight,
                        Aci = l.Color.IsByAci ? l.Color.ColorIndex : -1,
                        PlotStyle = Safe(() => l.PlotStyleName),
                        NoPlot = NoPlotOf(l),
                    };
                }

                var sc = db.Cannoscale;
                if (sc != null && sc.PaperUnits > 0) s.Model.Scale = sc.DrawingUnits / sc.PaperUnits;

                var layouts = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
                foreach (DBDictionaryEntry e in layouts)
                {
                    var lay = (Layout)tr.GetObject(e.Value, OpenMode.ForRead);
                    s.Sheets[lay.ObjectId] = lay.CurrentStyleSheet;
                    s.Spaces.Add(lay.BlockTableRecordId);
                    var table = Table(lay.CurrentStyleSheet);
                    if (lay.ModelType) { s.Model.Table = table; continue; }
                    var btr = (BlockTableRecord)tr.GetObject(lay.BlockTableRecordId, OpenMode.ForRead);
                    bool first = true;
                    foreach (ObjectId id in btr)
                    {
                        if (!id.ObjectClass.IsDerivedFrom(RXObject.GetClass(typeof(Viewport)))) continue;
                        var vp = (Viewport)tr.GetObject(id, OpenMode.ForRead);

                        // The first viewport of a layout is paper space itself, at 1:1.
                        bool paper = first || vp.Number == 1;
                        first = false;
                        s.Views[id] = new View { Scale = paper ? 1 : ScaleOf(vp), Table = table, Paper = paper };
                    }
                }

                tr.Commit();
            }

            return s;
        }

        private static string Safe(Func<string> f) { try { return f(); } catch { return null; } }

        /// <summary>
        /// Its Plot off, or Defpoints (never plotted).
        /// </summary>
        private static bool NoPlotOf(LayerTableRecord l) => !l.IsPlottable || Widths.NeverPlots(l.Name);

        /// <summary>
        /// The plot style table of a name (a .ctb or .stb of the plot styles folders), read
        /// again only when its file changed; null when it is not found or not read.
        /// </summary>
        private static PlotStyleTable Table(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string path = null;
            try
            {
                if (Path.IsPathRooted(name) && File.Exists(name))
                {
                    path = name;
                }
                else
                {
                    foreach (string d in Dirs)
                    {
                        string p = Path.Combine(d.Trim(), name);
                        if (File.Exists(p)) { path = p; break; }
                    }
                }

                if (path == null) return null;
                var time = File.GetLastWriteTimeUtc(path);
                lock (Tables)
                {
                    if (Tables.TryGetValue(path, out var t) && t.Time == time) return t.Table;
                    var table = PlotStyleTable.Read(path);
                    Tables[path] = (time, table);
                    return table;
                }
            }
            catch (System.Exception ex) { Wide.LastError = name + ": " + ex.Message; return null; }
        }

        public sealed class Layer { public int Lineweight; public int Aci; public string PlotStyle; public bool NoPlot; }

        public sealed class View { public double Scale; public PlotStyleTable Table; public bool Paper; }
    }
}
