// Monitor.cs - AggioCad.Lineweights: the properties of the object under the cursor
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
// The Lineweight monitor (Agl-LineweightMonitor, (Agl:LineweightMonitor "Toggle")): while it
// is on, for the session, the object under the cursor shows a tooltip (the PointMonitor of
// each drawing) with what it is set to and what that gives, to see at a glance why a line is
// not shown as expected:
//   - its layer, colour, linetype, lineweight, transparency and, in a drawing of named plot
//     styles, its plot style: each as set on the object (ByLayer, ByBlock, a value), then the
//     value it takes, resolved as AutoCAD resolves it (in a block, layer 0 takes the layer of
//     the block reference and ByBlock its value; the blocks it is in are named first);
//   - with Scaled lineweights on: the pen of the plot style table (Plot style), the width it
//     is shown at in the current view and the scale, or why AutoCAD draws it, worked out as
//     Wide.cs draws it (Wide.Resolve, Wide.Style, Widths.Of); off, that AutoCAD shows the
//     lineweights in pixels (LWDISPLAY);
//   - with Display colors on: the colour it is shown in, asked of AggioCad.DisplayColors.dll
//     (Explain.Shown) by reflection, so that neither plugin needs the other (nothing when it
//     is not loaded).
// Read on the main thread, only while no command runs, with the objects opened for read; the
// tooltip of the last path is kept until the cursor moves to another object or the view, the
// settings or a layer change.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using AggioCad.Lineweights.Core;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;

namespace AggioCad.Lineweights
{
    public static class Monitor
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly HashSet<Editor> Watched = new HashSet<Editor>();
        static string _key, _text;          // the path, view and setting of the last tooltip, and its text
        static MethodInfo _shown;           // Explain.Shown of AggioCad.DisplayColors.dll, null when not loaded
        static bool _looked;
        public static long Shown;           // the tooltips shown, for (Agl:ScaledLineweights)
        public static volatile string LastError;

        // Whether the tooltip is shown, for the session.
        public static bool On { get; private set; }

        // Turns the tooltip on or off in every drawing open.
        public static void Set(bool on)
        {
            On = on;
            _key = null;
            foreach (Document doc in AcApp.DocumentManager) Watch(doc);
        }

        // Called for each drawing open and each drawing opened: adds or removes the tooltip.
        public static void Watch(Document doc)
        {
            try
            {
                var ed = doc?.Editor;
                if (ed == null) return;
                if (On && Watched.Add(ed)) ed.PointMonitor += OnPoint;
                else if (!On && Watched.Remove(ed)) ed.PointMonitor -= OnPoint;
            }
            catch (System.Exception ex) { LastError = ex.Message; }
        }

        // A drawing closed: its editor is no longer watched.
        public static void Forget(Document doc)
        {
            try { if (doc?.Editor != null) Watched.Remove(doc.Editor); } catch { }
        }

        // What it reads changed (a layer, a layout, a setting): the tooltip is worked out again.
        public static void Changed() => _key = null;

        // The cursor moved: the tooltip of the object under it.
        static void OnPoint(object sender, PointMonitorEventArgs e)
        {
            if (!On || !(sender is Editor ed)) return;
            try
            {
                if ((e.Context.History & PointHistoryBits.FromKeyboard) != 0 || !ed.IsQuiescent) return;
                var picked = e.Context.GetPickedEntities();
                if (picked == null || picked.Length == 0) return;
                var ids = picked[0].GetObjectIds();
                if (ids == null || ids.Length == 0) return;
                var vid = ed.CurrentViewportObjectId;
                string key = string.Join("/", ids.Select(Id)) + "|" + Id(vid) + "|" + Settings.On + Settings.PlotStyle;
                if (key != _key)
                {
                    _text = Of(ed.Document, ids, vid);
                    _key = key;
                }
                if (!string.IsNullOrEmpty(_text))
                {
                    e.AppendToolTipText(_text);
                    Shown++;
                }
            }
            catch (System.Exception ex) { LastError = ex.Message; _key = null; }
        }

        // What an object resolves to, level by level of the blocks it is in.
        struct Level
        {
            public ObjectId Layer;
            public Color Color;
            public ObjectId Linetype;
            public LineWeight Lineweight;
            public Transparency Transparency;
            public string PlotStyle;
        }

        // The text of the tooltip of the object at the end of the path ids (the block references
        // it is in, from the outermost, then the object), seen in the viewport given.
        public static string Of(Document doc, ObjectId[] ids, ObjectId viewport)
        {
            var host = State.Of(doc.Database);
            var view = host.ViewOf(viewport);
            var sb = new StringBuilder();
            using (var tr = doc.Database.TransactionManager.StartOpenCloseTransaction())
            {
                Level? outer = null;
                Wide.Props? props = null;
                var blocks = new List<string>();
                Entity e = null;
                for (int i = 0; i < ids.Length; i++)
                {
                    e = tr.GetObject(ids[i], OpenMode.ForRead) as Entity;
                    if (e == null) return null;
                    var s = State.Of(e.Database);
                    bool nested = i > 0;
                    var lv = Resolve(tr, e, nested, outer);
                    if (i < ids.Length - 1)
                    {
                        if (e is BlockReference br) blocks.Add(BlockName(tr, br));
                        Wide.Props? p = Wide.Resolve(e, s, props, out var r) ? r : (Wide.Props?)null;
                        props = p;
                        outer = lv;
                        continue;
                    }
                    Head(sb, e, blocks);
                    Rows(sb, tr, e, nested, lv, outer);
                    Lineweights(sb, e, s, host, view, props);
                }
            }
            string shown = Colour(ids);
            if (shown != null) sb.Append("\nShown in: " + shown);
            return sb.ToString();
        }

        // The first line: its kind and the blocks it is in.
        static void Head(StringBuilder sb, Entity e, List<string> blocks)
        {
            sb.Append(e.GetRXClass().DxfName);
            if (blocks.Count > 0) sb.Append(" in " + string.Join(" > ", blocks));
        }

        // Each property as set on the object, then what it resolves to.
        static void Rows(StringBuilder sb, Transaction tr, Entity e, bool nested, Level lv, Level? outer)
        {
            bool floating = nested && e.LayerId == e.Database.LayerZero && outer != null;
            sb.Append("\nLayer: " + Name(tr, e.LayerId) + (floating ? " > " + Name(tr, lv.Layer) + " (of its block)" : ""));
            sb.Append("\nColor: " + AsSet(e.Color) + Then(e.Color.IsByLayer || e.Color.IsByBlock, Colour(lv.Color)));
            sb.Append("\nLinetype: " + e.Linetype + Then(IsBy(e.Linetype), Name(tr, lv.Linetype))
                + (Math.Abs(e.LinetypeScale - 1) > 1e-9 ? ", scale " + N(e.LinetypeScale) : ""));
            sb.Append("\nLineweight: " + Lw(e.LineWeight) + Then(IsBy(e.LineWeight), Lw(lv.Lineweight)));
            var t = Safe(() => e.Transparency);
            sb.Append("\nTransparency: " + Transp(t) + Then(t.IsByLayer || t.IsByBlock, Transp(lv.Transparency)));
            if (!e.Database.PlotStyleMode)
            {
                string ps = Safe(() => e.PlotStyleName);
                sb.Append("\nPlot style: " + (ps ?? "?") + Then(IsBy(ps), lv.PlotStyle ?? "?"));
            }
        }

        // The lineweight that Scaled lineweights draws, its pen and the width shown.
        static void Lineweights(StringBuilder sb, Entity e, State s, State host, State.View view, Wide.Props? outer)
        {
            if (!Settings.On)
            {
                sb.Append("\nScaled lineweights off: AutoCAD shows the lineweight in pixels (LWDISPLAY "
                    + Convert.ToString(AcApp.GetSystemVariable("LWDISPLAY"), Inv) + ").");
                return;
            }
            string type = e.GetRXClass().DxfName;
            if (e is Dimension || e is MLeader || e is BlockReference)
            {
                sb.Append("\nShown: its lines wide, each with its own lineweight (ByBlock: this one).");
                return;
            }
            if (!(e is Line || e is Arc || e is Circle || e is Polyline || e is Ellipse || e is Spline || e is Hatch))
            {
                sb.Append("\nShown by AutoCAD: Scaled lineweights draws lines, arcs, circles, polylines, ellipses, splines and hatch patterns.");
                return;
            }
            if (e is Hatch h && (h.IsSolidFill || h.IsGradient || h.PatternName == "SOLID"
                                 || h.BackgroundColor != null && h.BackgroundColor.ColorMethod != ColorMethod.None))
            {
                sb.Append("\nShown by AutoCAD: a fill.");
                return;
            }
            if (!Wide.Resolve(e, s, outer, out var p))
            {
                sb.Append("\nShown by AutoCAD: its block reference is not known.");
                return;
            }
            var style = Wide.Style(p, s, view.Table);
            double mm;
            if (view.Table?.Millimetres(style) is double pen)
            {
                mm = pen;
                sb.Append("\nPen: " + N(pen) + " mm (" + style.Name + " of the plot style table)");
            }
            else
            {
                mm = Widths.Millimetres(p.Lineweight) ?? Widths.Millimetres(s.LwDefault) ?? 0.25;
                if (Settings.PlotStyle)
                    sb.Append("\nPen: " + (view.Table == null ? "no plot style table found, its lineweight"
                        : style != null ? style.Name + " says Use object lineweight" : "none in the table for it, its lineweight")
                        + " (" + N(mm) + " mm)");
            }
            double w = Widths.Of(mm, view.Scale, host.Metric);
            if (w <= 0) { sb.Append("\nShown by AutoCAD: 0 mm, the thinnest line."); return; }
            if (e is Curve c)
                using (var pl = Wide.Shape(c, w))
                    if (pl == null)
                    {
                        sb.Append("\nShown by AutoCAD: " + (c is Polyline ? "a polyline with a width of its own." : "not flat in its plane."));
                        return;
                    }
            sb.Append("\nShown: " + N(w) + " units wide (" + N(mm) + " mm" + (host.Metric ? "" : " = " + N(mm / 25.4) + " in")
                + " x scale " + N(view.Scale) + (e is Hatch ? ", each line of the pattern" : "") + ")");
        }

        // AutoCAD's rules: in a block, layer 0 takes the layer of the block reference, ByBlock
        // its value; ByLayer the value of the layer taken. Top level, ByBlock is white,
        // Continuous, the default lineweight, opaque and the Normal plot style.
        static Level Resolve(Transaction tr, Entity e, bool nested, Level? outer)
        {
            var lv = new Level();
            lv.Layer = nested && outer != null && e.LayerId == e.Database.LayerZero ? outer.Value.Layer : e.LayerId;
            var layer = Safe(() => tr.GetObject(lv.Layer, OpenMode.ForRead) as LayerTableRecord);
            var col = e.Color;
            lv.Color = col.IsByLayer ? layer?.Color ?? Color.FromColorIndex(ColorMethod.ByAci, 7)
                     : col.IsByBlock ? outer?.Color ?? Color.FromColorIndex(ColorMethod.ByAci, 7) : col;
            lv.Linetype = IsBy(e.Linetype) ? string.Equals(e.Linetype, "ByLayer", StringComparison.OrdinalIgnoreCase)
                ? layer?.LinetypeObjectId ?? ObjectId.Null : outer?.Linetype ?? e.Database.ContinuousLinetype : e.LinetypeId;
            lv.Lineweight = e.LineWeight == LineWeight.ByLayer ? layer?.LineWeight ?? LineWeight.ByLineWeightDefault
                          : e.LineWeight == LineWeight.ByBlock ? outer?.Lineweight ?? LineWeight.ByLineWeightDefault : e.LineWeight;
            var t = Safe(() => e.Transparency);
            lv.Transparency = t.IsByLayer ? layer?.Transparency ?? new Transparency((byte)255)
                            : t.IsByBlock ? outer?.Transparency ?? new Transparency((byte)255) : t;
            string ps = Safe(() => e.PlotStyleName);
            lv.PlotStyle = string.Equals(ps, "ByLayer", StringComparison.OrdinalIgnoreCase) ? Safe(() => layer?.PlotStyleName)
                         : string.Equals(ps, "ByBlock", StringComparison.OrdinalIgnoreCase) ? outer?.PlotStyle ?? "Normal" : ps;
            return lv;
        }

        // The colour Display colors shows it in, null when it is off or not loaded.
        static string Colour(ObjectId[] ids)
        {
            if (!_looked)
            {
                _looked = true;
                var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "AggioCad.DisplayColors");
                _shown = a?.GetType("AggioCad.DisplayColors.Explain")?.GetMethod("Shown", BindingFlags.Public | BindingFlags.Static);
            }
            if (_shown == null) { _looked = false; return null; }
            try { return _shown.Invoke(null, new object[] { ids }) as string; }
            catch (System.Exception ex) { LastError = ex.Message; return null; }
        }

        // "block <name>" or "xref <name>" (a dynamic block by its own name).
        static string BlockName(Transaction tr, BlockReference br)
        {
            var btr = Safe(() => tr.GetObject(br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord, OpenMode.ForRead) as BlockTableRecord);
            return (btr?.IsFromExternalReference == true ? "xref " : "block ") + (btr?.Name ?? "?");
        }

        // The name of a layer or a linetype.
        static string Name(Transaction tr, ObjectId id)
        {
            if (id.IsNull) return "?";
            var o = Safe(() => tr.GetObject(id, OpenMode.ForRead));
            return o is SymbolTableRecord r ? r.Name : "?";
        }

        // A colour as set, and as resolved.
        static string AsSet(Color c) => c.IsByLayer ? "ByLayer" : c.IsByBlock ? "ByBlock" : Colour(c);

        static string Colour(Color c)
        {
            if (c == null) return "?";
            if (c.IsByAci) return c.ColorIndex.ToString(Inv);
            if (c.HasColorName) return c.ColorName + " (" + c.BookName + ")";
            if (c.IsByColor) return string.Format(Inv, "{0},{1},{2}", c.Red, c.Green, c.Blue);
            return c.ColorNameForDisplay;
        }

        // A lineweight in mm, ByLayer, ByBlock or Default (LWDEFAULT).
        static string Lw(LineWeight lw)
        {
            if (lw == LineWeight.ByLayer) return "ByLayer";
            if (lw == LineWeight.ByBlock) return "ByBlock";
            if (lw == LineWeight.ByLineWeightDefault)
            {
                int d = 25;
                try { d = Convert.ToInt32(AcApp.GetSystemVariable("LWDEFAULT"), Inv); } catch { }
                return "Default (" + N(d / 100.0) + " mm)";
            }
            return Widths.Millimetres((int)lw) is double mm ? N(mm) + " mm" : ((int)lw).ToString(Inv);
        }

        // A transparency in percent (0 to 90), ByLayer or ByBlock.
        static string Transp(Transparency t) =>
            t.IsByLayer ? "ByLayer" : t.IsByBlock ? "ByBlock" : t.IsByAlpha
                ? ((int)Math.Round((255 - t.Alpha) * 100 / 255.0)).ToString(Inv) : "0";

        // Whether a value is taken from the layer or the block reference.
        static bool IsBy(string v) =>
            string.Equals(v, "ByLayer", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "ByBlock", StringComparison.OrdinalIgnoreCase);

        static bool IsBy(LineWeight lw) => lw == LineWeight.ByLayer || lw == LineWeight.ByBlock;

        // " > value" after a value taken from the layer or the block reference.
        static string Then(bool by, string value) => by ? " > " + value : "";

        // An object id as a key of the last tooltip.
        static string Id(ObjectId id) => id.OldIdPtr.ToInt64().ToString(Inv);

        // A number as the tooltip writes it.
        static string N(double v) => v.ToString(Math.Abs(v) >= 100 ? "0.#" : "0.####", Inv);

        // A property that may throw (a proxy, an object being modified): default then.
        static T Safe<T>(Func<T> f) { try { return f(); } catch { return default; } }
    }
}
