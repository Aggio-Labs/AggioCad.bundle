// State.cs - AggioCad.DisplayColors: the colours of the layers and the plot styles of a drawing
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
// Kept by drawing, read on the main thread (Plugin.cs) when the mode is applied, a layer added
// or changed, a layout changed or made current: for each layer the colour it is shown in by a
// mode of layers (null: its own), its own colour, plot style and whether it plots; layer 0;
// the blocks of the layouts (Model and the paper spaces) and the plot style table of each
// layout, and of the one current (Plot style mode). A draw (Paints.cs) only looks them up and
// never opens an object.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using AggioCad.DisplayColors.Core;
using AggioCad.Lineweights.Core;
using Autodesk.AutoCAD.DatabaseServices;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.DisplayColors
{
    public sealed class State
    {
        /// <summary>
        /// The state of the drawing current, set by the plugin on the main thread: the table of
        /// the objects of an xref.
        /// </summary>
        public static volatile State Active;

        /// <summary>
        /// The folders of the plot styles (Options &gt; Files), read on the main thread by the
        /// plugin: the COM of AutoCAD is not read from a draw.
        /// </summary>
        public static string[] Dirs = Array.Empty<string>();

        public static string Missing;      // the last table not found, for (Agl:DisplayColors)
        public ObjectId Layer0;
        /// <summary>
        /// The drawing open an xref is drawn in, null for a drawing open: every object of an xref
        /// is in a block (its insert), and plots with the table of the drawing open.
        /// </summary>
        public State Host;

        public ObjectId ModelSpace;
        public PlotStyleTable Current;     // the table of the layout current (Model or a layout)
        private static readonly Dictionary<Database, State> Kept = new Dictionary<Database, State>();

        private static readonly Dictionary<string, (DateTime Time, PlotStyleTable Table)> Tables =
            new Dictionary<string, (DateTime, PlotStyleTable)>(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<ObjectId, Layer> _layers = new ConcurrentDictionary<ObjectId, Layer>();

        /// <summary>
        /// The layouts, replaced whole when they change (a draw reads the ones it finds).
        /// </summary>
        private ConcurrentDictionary<ObjectId, PlotStyleTable> _sheets = new ConcurrentDictionary<ObjectId, PlotStyleTable>();

        private ConcurrentDictionary<ObjectId, bool> _layouts = new ConcurrentDictionary<ObjectId, bool>();
        private string _sheetsKey = "";            // the names of the tables, to see one changed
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

        /// <summary>
        /// The state of a drawing, read when it is not kept: on the main thread only.
        /// </summary>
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

        /// <summary>
        /// The state kept, null when the drawing was not read yet.
        /// </summary>
        public static State Find(Database db)
        {
            lock (Kept) return Kept.TryGetValue(db, out var s) ? s : null;
        }

        public static void Drop(Database db) { if (db != null) lock (Kept) Kept.Remove(db); }

        public static void DropAll() { lock (Kept) Kept.Clear(); }

        /// <summary>
        /// The state of the drawing of an object: a drawing open, or an xref (its objects are in
        /// the database of the xref); null when it was not read. A draw never reads a drawing (a
        /// drawing being opened or an xref being loaded may be drawn): the plugin reads them when
        /// AutoCAD is idle.
        /// </summary>
        public static State ForDraw(Database db) => db == null ? null : Find(db);

        /// <summary>
        /// A layer added or modified: worked out again. What changed in a layer that was known
        /// and that changes what its objects are shown in (they must be regenerated), null when
        /// nothing did: with a mode of layers only its colour of the mode, with Plot style its
        /// colour and plot style; with a rule for the layers that do not plot, its Plot.
        /// </summary>
        public static string LayerChanged(LayerTableRecord l)
        {
            var s = Find(l.Database);
            if (s == null) return null;
            Layer n;
            try { n = Of(l); } catch { return null; }
            s._layers.TryGetValue(l.ObjectId, out var k);
            if (k != null && n.PlotStyle == null) n.PlotStyle = k.PlotStyle;   // not readable now
            s._layers[l.ObjectId] = n;
            if (k == null) return null;
            bool plotStyle = Settings.Mode == Mode.PlotStyle;
            string what = k.Name != n.Name && !plotStyle ? "name" : null;
            if (what == null && !Same(k.Paint, n.Paint)) what = "colour of the mode";
            if (what == null && plotStyle && (k.Aci != n.Aci || k.Rgb != n.Rgb)) what = "colour";
            if (what == null && plotStyle && !string.Equals(k.PlotStyle, n.PlotStyle, StringComparison.OrdinalIgnoreCase)) what = "plot style";
            if (what == null && Settings.NoPlot.Kind != RuleKind.Mode && k.NoPlot != n.NoPlot) what = "plot";
            return what == null ? null : "layer " + n.Name + " " + what;
        }

        // A layout added, modified, erased or made current, checked when AutoCAD is idle: the
        // layouts are read again in place (the drawing stays painted). True only when the tables
        // its objects plot with changed (Plot style: the drawing must be regenerated); never
        // for a mode of layers, nor for a switch between layouts of the same table.
        public static bool LayoutChanged(Database db)
        {
            var s = Find(db);
            if (s == null) return false;
            string key;
            try { key = SheetsKey(db); } catch { return false; }
            if (key == s._sheetsKey) return false;
            var n = new State();
            try
            {
                using (var tr = db.TransactionManager.StartOpenCloseTransaction())
                {
                    ReadLayouts(db, tr, n);
                    tr.Commit();
                }
            }
            catch { return false; }
            bool changed = !ReferenceEquals(n.Current, s.Current) || !SameSheets(s._sheets, n._sheets);
            s._layouts = n._layouts;
            s._sheets = n._sheets;
            s.Current = n.Current;
            s._sheetsKey = key;
            return changed;
        }

        /// <summary>
        /// The xrefs of a drawing (their objects are in their own database), nested ones too,
        /// those not read yet (loaded or reloaded since): on the main thread only.
        /// Returns how many were read.
        /// </summary>
        public static int ReadXrefs(Database db, State host = null)
        {
            host ??= Find(db);
            if (host == null) return 0;
            int read = 0;
            foreach (var x in Xrefs(db))
            {
                if (ReferenceEquals(x, db)) continue;
                try
                {
                    if (Find(x) is State known) { read += ReadXrefs(x, known); continue; }
                    var xs = Of(x);     // reads its own xrefs too
                    xs.Host ??= host.Host ?? host;
                    read++;
                }
                catch { }
            }

            return read;
        }

        /// <summary>
        /// A layer, null when it is not known.
        /// </summary>
        public Layer LayerOf(ObjectId layer) => _layers.TryGetValue(layer, out var l) ? l : null;

        /// <summary>
        /// Whether an object of the block id is drawn in a layout (not in a block).
        /// </summary>
        public bool InLayout(ObjectId block) => Host == null && _layouts.ContainsKey(block);

        /// <summary>
        /// The plot style table an object of the block id plots with: its own layout's for an
        /// object of a paper space, else the one of the layout current (the model space is
        /// plotted by the layout it is seen in).
        /// </summary>
        public PlotStyleTable TableOf(ObjectId block) =>
            Host != null ? (Active ?? Host).Current : block != ModelSpace && _sheets.TryGetValue(block, out var t) ? t : Current;

        private static bool SameSheets(ConcurrentDictionary<ObjectId, PlotStyleTable> a, ConcurrentDictionary<ObjectId, PlotStyleTable> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var kv in a)
                if (!b.TryGetValue(kv.Key, out var t) || !ReferenceEquals(t, kv.Value)) return false;
            return true;
        }

        private static Layer Of(LayerTableRecord l)
        {
            var c = l.Color;
            string ps = null;
            try { ps = l.PlotStyleName; } catch { }
            return new Layer
            {
                Name = l.Name,
                Paint = Modes.Of(Settings.Mode, l.Name, Settings.Colors),
                Aci = c.IsByAci ? c.ColorIndex : -1,
                Rgb = (c.ColorValue.R << 16) | (c.ColorValue.G << 8) | c.ColorValue.B,
                PlotStyle = ps,
                NoPlot = !l.IsPlottable || Modes.NeverPlots(l.Name),
            };
        }

        private static bool Same(Paint a, Paint b) =>
            a == null ? b == null : b != null && a.Aci == b.Aci && a.R == b.R && a.G == b.G && a.B == b.B;

        /// <summary>
        /// The block of the layout current and the name of the table of each layout.
        /// </summary>
        private static string SheetsKey(Database db)
        {
            var parts = new List<string> { db.TileMode ? "Model" : "Paper" };
            using (var tr = db.TransactionManager.StartOpenCloseTransaction())
            {
                var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                parts.Add(H(bt[BlockTableRecord.PaperSpace]));
                var layouts = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
                foreach (DBDictionaryEntry e in layouts)
                {
                    var lay = (Layout)tr.GetObject(e.Value, OpenMode.ForRead);
                    parts.Add(H(lay.BlockTableRecordId) + "=" + lay.CurrentStyleSheet);
                }

                tr.Commit();
            }

            return string.Join("|", parts);
        }

        private static string H(ObjectId id) => id.Handle.Value.ToString(CultureInfo.InvariantCulture);

        private static State Read(Database db)
        {
            var s = new State { Layer0 = db.LayerZero };
            s._sheetsKey = SheetsKey(db);
            using (var tr = db.TransactionManager.StartOpenCloseTransaction())
            {
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                foreach (ObjectId id in lt)
                    s._layers[id] = Of((LayerTableRecord)tr.GetObject(id, OpenMode.ForRead));
                ReadLayouts(db, tr, s);
                tr.Commit();
            }

            ReadXrefs(db, s);
            return s;
        }

        private static List<Database> Xrefs(Database db)
        {
            var list = new List<Database>();
            try
            {
                using (var tr = db.TransactionManager.StartOpenCloseTransaction())
                {
                    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    foreach (ObjectId id in bt)
                    {
                        var b = (BlockTableRecord)tr.GetObject(id, OpenMode.ForRead);
                        if (!b.IsFromExternalReference || !b.IsResolved) continue;
                        var x = b.GetXrefDatabase(false);
                        if (x != null) list.Add(x);
                    }

                    tr.Commit();
                }
            }
            catch { }
            return list;
        }

        /// <summary>
        /// The layouts of a drawing, and with Plot style the table each one plots with.
        /// </summary>
        private static void ReadLayouts(Database db, Transaction tr, State s)
        {
            var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            s.ModelSpace = bt[BlockTableRecord.ModelSpace];
            var paper = bt[BlockTableRecord.PaperSpace];
            bool plotStyle = Settings.Mode == Mode.PlotStyle;
            var layouts = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
            foreach (DBDictionaryEntry e in layouts)
            {
                var lay = (Layout)tr.GetObject(e.Value, OpenMode.ForRead);
                s._layouts[lay.BlockTableRecordId] = true;
                if (!plotStyle) continue;
                var table = Table(lay.CurrentStyleSheet);
                if (table != null) s._sheets[lay.BlockTableRecordId] = table;
                if (lay.ModelType ? db.TileMode : !db.TileMode && lay.BlockTableRecordId == paper) s.Current = table;
            }
        }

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

                if (path == null) { Missing = name; return null; }
                var time = File.GetLastWriteTimeUtc(path);
                lock (Tables)
                {
                    if (Tables.TryGetValue(path, out var t) && t.Time == time) return t.Table;
                    var table = PlotStyleTable.Read(path);
                    Tables[path] = (time, table);
                    return table;
                }
            }
            catch (System.Exception ex) { Paints.LastError = name + ": " + ex.Message; return null; }
        }

        public sealed class Layer
        {
            public string Name;
            public Paint Paint;        // the colour of a mode of layers, null: its own
            public int Aci;            // its colour: 1 to 255, or -1 for a true colour
            public int Rgb;            // its colour as 0xRRGGBB
            public string PlotStyle;
            public bool NoPlot;        // its Plot off, or Defpoints (never plotted)
        }
    }
}
