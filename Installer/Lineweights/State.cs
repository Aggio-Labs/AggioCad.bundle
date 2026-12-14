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
        public sealed class Layer { public int Lineweight; public int Aci; public string PlotStyle; }
        public sealed class View { public double Scale; public PlotStyleTable Table; }

        public bool Metric;
        public ObjectId LayerZero;
        public readonly HashSet<ObjectId> Spaces = new HashSet<ObjectId>();   // the blocks of the layouts (Model, paper spaces)
        public bool ColorDependent;
        public int LwDefault = 25;
        public readonly Dictionary<ObjectId, Layer> Layers = new Dictionary<ObjectId, Layer>();
        public readonly Dictionary<ObjectId, View> Views = new Dictionary<ObjectId, View>();
        public View Model = new View { Scale = 1 };
        public readonly Dictionary<ObjectId, string> Sheets = new Dictionary<ObjectId, string>();   // the plot style table of each layout

        static readonly Dictionary<Database, State> Kept = new Dictionary<Database, State>();
        static readonly Dictionary<string, (DateTime Time, PlotStyleTable Table)> Tables = new Dictionary<string, (DateTime, PlotStyleTable)>(StringComparer.OrdinalIgnoreCase);

        // The folders of the plot styles (Options > Files), read on the main thread by the
        // plugin: the COM of AutoCAD is not read from a draw.
        public static string[] Dirs = Array.Empty<string>();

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
        public static void DropAll() { lock (Kept) Kept.Clear(); }

        // Whether a viewport modified has another scale than the one kept (a pan in it is not
        // worth a regeneration).
        public static bool ScaleChanged(Viewport vp)
        {
            lock (Kept)
            {
                if (!Kept.TryGetValue(vp.Database, out var s)) return false;
                if (!s.Views.TryGetValue(vp.ObjectId, out var v)) return true;
                return Math.Abs(v.Scale - ScaleOf(vp)) > 1e-12 * Math.Max(1, v.Scale);
            }
        }

        // Whether a layer modified has another lineweight, colour or plot style than the one
        // kept (a layer frozen or turned off is not worth a regeneration).
        public static bool LayerChanged(LayerTableRecord l)
        {
            lock (Kept)
            {
                if (!Kept.TryGetValue(l.Database, out var s)) return false;
                if (!s.Layers.TryGetValue(l.ObjectId, out var k)) return true;
                return k.Lineweight != (int)l.LineWeight || k.Aci != (l.Color.IsByAci ? l.Color.ColorIndex : -1)
                    || k.PlotStyle != Safe(() => l.PlotStyleName);
            }
        }

        // Whether a layout modified has another plot style table than the one kept.
        public static bool SheetChanged(Layout lay)
        {
            lock (Kept)
            {
                if (!Kept.TryGetValue(lay.Database, out var s)) return false;
                return !s.Sheets.TryGetValue(lay.ObjectId, out var name)
                    || !string.Equals(name, Safe(() => lay.CurrentStyleSheet), StringComparison.OrdinalIgnoreCase);
            }
        }

        // The view a draw is made in: a viewport of a layout, else the Model tab.
        public View ViewOf(ObjectId viewport) =>
            !viewport.IsNull && Views.TryGetValue(viewport, out var v) ? v : Model;

        static double ScaleOf(Viewport vp) => vp.CustomScale > 0 ? 1 / vp.CustomScale : 1;

        static State Read(Database db)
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
                        s.Views[id] = new View { Scale = paper ? 1 : ScaleOf(vp), Table = table };
                    }
                }
                tr.Commit();
            }
            return s;
        }

        static string Safe(Func<string> f) { try { return f(); } catch { return null; } }

        // The plot style table of a name (a .ctb or .stb of the plot styles folders), read
        // again only when its file changed; null when it is not found or not read.
        static PlotStyleTable Table(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string path = null;
            try
            {
                if (Path.IsPathRooted(name) && File.Exists(name)) path = name;
                else
                    foreach (string d in Dirs)
                    {
                        string p = Path.Combine(d.Trim(), name);
                        if (File.Exists(p)) { path = p; break; }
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
    }
}
