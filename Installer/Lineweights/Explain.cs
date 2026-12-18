// Explain.cs - AggioCad.Lineweights: why an object is shown as wide as it is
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
// (Agl:ScaledLineweights "Explain" handle): a text that says, for an object of the current
// drawing, what Scaled lineweights draws and why: the setting, the scale of the current view,
// the plot style table, then each curve (those of a block or a dimension, grouped when alike)
// with its layer, its colour and lineweight and where they come from (ByLayer, ByBlock, layer
// 0 of a block), the pen of the table, the scale of the blocks it is in and the width drawn,
// or why it is left to AutoCAD. Read by the Assistant (explain_lineweights of
// Remote\Agl-Assistant.lsp), so a person can ask why a line is thick. Main thread only.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AggioCad.Lineweights.Core;
using Autodesk.AutoCAD.DatabaseServices;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;

namespace AggioCad.Lineweights
{
    public static class Explain
    {
        private const int MaxRows = 40;
        private const int MaxDepth = 8;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Of(string handle)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return "No drawing is open.";
            var db = doc.Database;
            var sb = new StringBuilder();
            sb.AppendLine("Scaled lineweights: " + (Settings.On ? "on" : "off")
                + ", lineweights from " + (Settings.PlotStyle ? "the plot style table (the object's when the style says Use object lineweight)" : "the objects (ByLayer: the layer)")
                + "; LWDISPLAY " + Convert.ToString(AcApp.GetSystemVariable("LWDISPLAY"), Inv) + ".");
            if (!Settings.On) sb.AppendLine("While it is off, AutoCAD shows the lineweights in pixels (LWDISPLAY), whatever the scale.");

            var s = State.Of(db);
            var vid = doc.Editor.CurrentViewportObjectId;
            var view = s.ViewOf(vid);
            string where = db.TileMode ? "the Model tab, annotation scale " + (db.Cannoscale?.Name ?? "?")
                : view == s.Model ? "the Model tab" : view.Scale == 1 && s.Views.TryGetValue(vid, out _) ? "paper space (1:1)" : "a viewport of a layout";
            sb.AppendLine("Current view: " + where + ", 1 paper " + (s.Metric ? "mm" : "inch") + " = "
                + N(view.Scale) + " drawing units, so 1 mm of lineweight = " + N(Widths.Of(1, view.Scale, s.Metric)) + " drawing units.");
            sb.AppendLine("Plot style table: " + (view.Table == null ? "none found: in Plot style, AutoCAD shows the lineweights there, as Not set"
                : (view.Table.ColorDependent ? "colour-dependent (.ctb), the pen of each colour" : "named (.stb), the style of each object")) + ".");

            long h;
            if (!long.TryParse(handle, NumberStyles.HexNumber, Inv, out h) || !db.TryGetObjectId(new Handle(h), out var id) || id.IsErased)
                return sb.AppendLine("No object of handle " + handle + " in this drawing.").ToString();

            var rows = new Dictionary<string, int>();
            var order = new List<string>();
            using (var tr = db.TransactionManager.StartOpenCloseTransaction())
            {
                var e = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (e == null) return sb.AppendLine("Handle " + handle + " is not an object of a space.").ToString();
                sb.AppendLine("Object " + handle + ": " + e.GetRXClass().DxfName + " on layer " + e.Layer + ".");
                Walk(tr, e, s, view, null, 1, "", 0, rows, order);
                tr.Commit();
            }

            int shown = 0;
            foreach (var r in order)
            {
                if (shown++ == MaxRows) { sb.AppendLine("... " + (order.Count - MaxRows) + " more kinds of curves."); break; }
                sb.AppendLine((rows[r] > 1 ? rows[r] + " x " : "") + r);
            }

            if (order.Count == 0) sb.AppendLine("No curve in it: Scaled lineweights draws lines, arcs, circles, polylines, ellipses and splines; the rest is shown by AutoCAD.");
            return sb.ToString();
        }

        private static void Walk(Transaction tr, Entity e, State s, State.View view, Wide.Props? outer, double scale, string path, int depth,
            Dictionary<string, int> rows, List<string> order)
        {
            if (depth > MaxDepth) return;
            switch (e)
            {
                case BlockReference br:
                {
                    var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
                    string name = btr.IsAnonymous && br.IsDynamicBlock
                        ? ((BlockTableRecord)tr.GetObject(br.DynamicBlockTableRecord, OpenMode.ForRead)).Name : btr.Name;
                    if (btr.IsFromExternalReference) { Add("Xref " + name + ": its objects are read in the xref, not here.", rows, order); return; }
                    Wide.Resolve(br, s, outer, out var p);
                    var f = br.ScaleFactors;
                    double k = scale * Math.Sqrt(Math.Abs(f.X * f.Y));
                    string sub = path + "block " + name + (Math.Abs(k - 1) > 1e-9 ? " (scale " + N(k) + ")" : "") + " > ";
                    foreach (ObjectId cid in btr)
                        if (tr.GetObject(cid, OpenMode.ForRead) is Entity child) Walk(tr, child, s, view, p, k, sub, depth + 1, rows, order);
                    return;
                }

                case Dimension dim:
                {
                    if (dim.DimBlockId.IsNull) return;
                    Wide.Resolve(dim, s, outer, out var p);
                    var btr = (BlockTableRecord)tr.GetObject(dim.DimBlockId, OpenMode.ForRead);
                    foreach (ObjectId cid in btr)
                        if (tr.GetObject(cid, OpenMode.ForRead) is Entity child) Walk(tr, child, s, view, p, scale, path + "dimension > ", depth + 1, rows, order);
                    return;
                }

                case MLeader ml:
                {
                    if (ml.ContentType != ContentType.BlockContent || ml.BlockContentId.IsNull) return;
                    Wide.Resolve(ml, s, outer, out var p);
                    Context.Content(ml, s, 1, ref p);
                    var btr = (BlockTableRecord)tr.GetObject(ml.BlockContentId, OpenMode.ForRead);
                    double k = scale * p.Content;
                    p.ContentBlock = ObjectId.Null;
                    string sub = path + "multileader block " + btr.Name + (Math.Abs(k - 1) > 1e-9 ? " (scale " + N(k) + ")" : "") + " > ";
                    foreach (ObjectId cid in btr)
                        if (tr.GetObject(cid, OpenMode.ForRead) is Entity child) Walk(tr, child, s, view, p, k, sub, depth + 1, rows, order);
                    return;
                }

                case Curve c:
                    Add(path + Row(tr, c, s, view, outer, scale), rows, order);
                    return;
                case Hatch h:
                    Add(path + Row(tr, h, s, view, outer, scale), rows, order);
                    return;
            }

            if (depth == 0) Add(e.GetRXClass().DxfName + ": not a curve, shown by AutoCAD.", rows, order);
        }

        private static string Row(Transaction tr, Entity c, State s, State.View view, Wide.Props? outer, double scale)
        {
            string type = c.GetRXClass().DxfName;
            if (!(c is Line || c is Arc || c is Circle || c is Polyline || c is Ellipse || c is Spline || c is Hatch))
                return type + " on layer " + c.Layer + ": shown by AutoCAD (Scaled lineweights does not draw this kind of curve).";
            if (c is Hatch h && (h.IsSolidFill || h.IsGradient || h.PatternName == "SOLID"
                                 || (h.BackgroundColor != null && h.BackgroundColor.ColorMethod != Autodesk.AutoCAD.Colors.ColorMethod.None)))
                return type + " " + h.PatternName + " on layer " + c.Layer + ": a fill, shown by AutoCAD.";
            if (!Wide.Resolve(c, s, outer, out var p))
                return type + " on layer " + c.Layer + ": shown by AutoCAD (its block reference is unknown).";
            s.Layers.TryGetValue(p.Layer, out var layer);
            string layerName = Name(tr, p.Layer);
            bool floated = p.Layer != c.LayerId;
            var sb = new StringBuilder(type + " on layer " + c.Layer + (floated ? " (layer 0 of a block: takes the layer " + layerName + " of the block reference)" : ""));

            var col = c.Color;
            sb.Append(", colour " + (p.Aci > 0 ? p.Aci.ToString(Inv) : "true colour")
                + (col.IsByLayer ? " (ByLayer, of layer " + layerName + ")" : col.IsByBlock ? " (ByBlock, of the block reference)" : ""));
            int lw = (int)c.LineWeight;
            sb.Append(", lineweight " + Lw(p.Lineweight, s)
                + (lw == (int)LineWeight.ByLayer ? " (ByLayer, of layer " + layerName + ")" : lw == (int)LineWeight.ByBlock ? " (ByBlock, of the block reference)" : lw == (int)LineWeight.ByLineWeightDefault ? " (Default: LWDEFAULT)" : ""));

            if (Settings.PlotStyle && view.Table == null)
                return sb.Append("; this tab has no plot style table, or it is not found: shown by AutoCAD, as Not set.").ToString();
            var style = Wide.Style(p, s, view.Table);
            double? pen = view.Table?.Millimetres(style);
            double mm;
            if (Wide.Chosen(p, s) is double chosen)
            {
                mm = chosen;
                sb.Append("; " + (p.Layer == s.LayerZero ? "layer 0" : "a layer that does not plot") + ", shown at the lineweight chosen for it: " + N(mm) + " mm");
            }
            else if (pen is double t)
            {
                mm = t;
                sb.Append("; plotted with the pen " + style.Name + " of the plot style table: " + N(t) + " mm");
            }
            else
            {
                mm = Widths.Millimetres(p.Lineweight) ?? Widths.Millimetres(s.LwDefault) ?? 0.25;
                sb.Append(style != null ? "; its plot style " + style.Name + " says Use object lineweight: " + N(mm) + " mm"
                    : Settings.PlotStyle && view.Table != null ? "; no style of the table for it, its own lineweight: " + N(mm) + " mm"
                    : "; " + N(mm) + " mm");
            }

            double w = Widths.Of(mm, view.Scale, s.Metric);
            if (w <= 0) return sb.Append(", 0 mm: shown by AutoCAD as the thinnest line.").ToString();
            if (c is Curve cv)
            {
                using (var pl = Wide.Shape(cv, w))
                    if (pl == null) return sb.Append("; shown by AutoCAD (" + (c is Polyline ? "a polyline with a width of its own" : "not flat in its plane") + ").").ToString();
            }

            sb.Append(" x scale " + N(view.Scale) + " = " + N(w) + " drawing units wide" + (c is Hatch ? " (each line of the pattern)" : ""));
            if (Math.Abs(scale - 1) > 1e-9) sb.Append(", " + N(w / scale) + " in the units of its block (scale " + N(scale) + ")");
            return sb.Append(".").ToString();
        }

        private static string Lw(int lw, State s) =>
            Widths.Millimetres(lw) is double mm ? N(mm) + " mm" : "Default (" + N(Widths.Millimetres(s.LwDefault) ?? 0.25) + " mm)";

        private static string Name(Transaction tr, ObjectId layer)
        {
            try { return ((LayerTableRecord)tr.GetObject(layer, OpenMode.ForRead)).Name; }
            catch { return "?"; }
        }

        private static string N(double v) => v.ToString(Math.Abs(v) >= 100 ? "0.#" : "0.####", Inv);

        private static void Add(string row, Dictionary<string, int> rows, List<string> order)
        {
            if (rows.ContainsKey(row))
            {
                rows[row]++;
            }
            else { rows[row] = 1; order.Add(row); }
        }
    }
}
