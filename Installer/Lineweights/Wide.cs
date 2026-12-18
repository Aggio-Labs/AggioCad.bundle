// Wide.cs - AggioCad.Lineweights: the curves drawn as a band of their plotted width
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
// A DrawableOverrule of the curves and hatches (the lines of their pattern). Its WorldDraw
// gives the draw to ViewportDraw (returns false), where the viewport is known, hence its
// scale: the curve is drawn there as a polyline
// of a constant width (an AcDbPolyline in memory, never added to the drawing), with the ends
// round as a lineweight plots (a filled circle at each end), unless the plot style says butt
// or square. What it cannot draw is given back to AutoCAD: the curve drawn again by itself,
// the overrule standing aside for it ([ThreadStatic] _native: AutoCAD may draw on several
// threads).

using System;
using System.Diagnostics;
using System.Threading;
using AggioCad.Diagnostics;
using AggioCad.Lineweights.Core;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.GraphicsInterface;
using Autodesk.AutoCAD.Runtime;
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;

namespace AggioCad.Lineweights
{
    public class Wide : DrawableOverrule
    {
        public static long Drawn;
        public static long Native;
        public static long Unknown;
        public static long Ticks;      // the time spent drawing wide (Stopwatch ticks)
        public static volatile string LastError;
        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        internal static readonly int Widened = Steps.Name("scaled lineweights: lines drawn wide");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs): the lines of a hatch pattern apart.
        /// </summary>
        internal static readonly int Hatched = Steps.Name("scaled lineweights: hatches drawn wide");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        internal static readonly int Read = Steps.Name("scaled lineweights: blocks and dimensions read");

        [ThreadStatic]
        private static bool _native;

        /// <summary>
        /// The polyline drawn, made again for each curve of the thread rather than created and
        /// destroyed for each (an AcDbPolyline in memory, never added to a drawing; AutoCAD
        /// copies what it is given before the draw returns).
        /// </summary>
        [ThreadStatic]
        private static Polyline _band;

        /// <summary>
        /// False when the object depends on a block reference that is not known (AutoCAD drew
        /// the block apart from its references): it is left to AutoCAD rather than drawn with
        /// the width of layer 0.
        /// </summary>
        public static bool Resolve(Entity e, State s, Props? outer, out Props p)
        {
            p = default;
            bool nested = !s.Spaces.Contains(e.BlockId);
            bool floating = nested && e.LayerId == s.LayerZero;
            var col = e.Color;
            int lw = (int)e.LineWeight;
            // The plot style name, only read where it is one (a drawing of named plot styles):
            string ps = s.ColorDependent ? null : Safe(e);
            bool byBlock = col.IsByBlock || lw == (int)LineWeight.ByBlock || string.Equals(ps, "ByBlock", StringComparison.OrdinalIgnoreCase);
            if (nested && outer == null && (floating || byBlock))
            {
                Interlocked.Increment(ref Unknown);
                return false;
            }

            p.Layer = floating && outer != null ? outer.Value.Layer : e.LayerId;
            s.Layers.TryGetValue(p.Layer, out var layer);
            p.Aci = col.IsByLayer ? layer?.Aci ?? 7
                  : col.IsByBlock ? outer?.Aci ?? 7
                  : col.IsByAci ? col.ColorIndex : -1;
            p.Lineweight = lw == (int)LineWeight.ByLayer ? layer?.Lineweight ?? -3
                         : lw == (int)LineWeight.ByBlock ? outer?.Lineweight ?? -3
                         : lw;
            p.PlotStyle = string.Equals(ps, "ByLayer", StringComparison.OrdinalIgnoreCase) ? layer?.PlotStyle
                        : string.Equals(ps, "ByBlock", StringComparison.OrdinalIgnoreCase) ? outer?.PlotStyle ?? "Normal"
                        : ps;
            return true;
        }

        /// <summary>
        /// The curves and the hatches drawn wide, of a drawing only (not the copies a command
        /// drags).
        /// </summary>
        public override bool IsApplicable(RXObject o) =>
            Settings.On && (o is Line || o is Arc || o is Circle || o is Polyline || o is Ellipse || o is Spline || o is Hatch)
            && ((DBObject)o).Database != null;

        public override bool WorldDraw(Drawable d, WorldDraw wd)
        {
            if (_native || wd.Context.IsPlotGeneration || wd.RegenType != RegenType.StandardDisplay || Parts.Left(d) || Plain(d))
                return base.WorldDraw(d, wd);
            return false;      // drawn by ViewportDraw
        }

        /// <summary>
        /// An object AutoCAD draws in any viewport, known in WorldDraw: a solid or gradient
        /// hatch, one with a background colour, a polyline with a width of its own. Drawn there,
        /// AutoCAD keeps its graphics for every viewport and every reference of its block.
        /// </summary>
        private static bool Plain(Drawable d)
        {
            try
            {
                if (d is Hatch h)
                {
                    if (h.IsSolidFill || h.IsGradient || (h.PatternType == HatchPatternType.PreDefined && h.PatternName == "SOLID")) return true;
                    var bg = h.BackgroundColor;
                    return bg != null && bg.ColorMethod != Autodesk.AutoCAD.Colors.ColorMethod.None;
                }

                if (d is Polyline p)
                {
                    if (p.ConstantWidth != 0) return true;
                    int n = p.NumberOfVertices;
                    for (int i = 0; i < n; i++)
                        if (p.GetStartWidthAt(i) != 0 || p.GetEndWidthAt(i) != 0) return true;
                }
            }
            catch { }
            return false;
        }

        public override void ViewportDraw(Drawable d, ViewportDraw vd)
        {
            if (_native) { base.ViewportDraw(d, vd); return; }
            bool done = false;
            long t0 = Stopwatch.GetTimestamp(), s0 = Steps.Begin();
            try { done = d is Hatch h ? DrawHatch(h, vd) : Draw((Curve)d, vd); }
            catch (System.Exception ex) { LastError = ex.Message; }
            finally { Steps.End(d is Hatch ? Hatched : Widened, s0); }
            Interlocked.Add(ref Ticks, Stopwatch.GetTimestamp() - t0);
            if (done) { Interlocked.Increment(ref Drawn); return; }
            Interlocked.Increment(ref Native);
            _native = true;
            try { vd.Geometry.Draw(d); }
            finally { _native = false; }
        }

        /// <summary>
        /// The scale of the blocks an object is drawn in (all their transforms): the mean of how
        /// much they stretch two directions of its plane; 1 at the top level.
        /// </summary>
        internal static double BlockScale(Matrix3d m, Vector3d n)
        {
            if (m.IsEqualTo(Matrix3d.Identity)) return 1;
            var u = n.GetPerpendicularVector().GetNormal();
            var v = n.CrossProduct(u).GetNormal();
            double k = Math.Sqrt(u.TransformBy(m).Length * v.TransformBy(m).Length);
            return k > 1e-12 ? k : 1;
        }

        /// <summary>
        /// The scale the transform lacks for an object of the block owner, drawn in a transform
        /// of scale actual, under the frame f of the stack.
        /// </summary>
        internal static double Lack(Props? f, ObjectId owner, double actual)
        {
            if (f == null) return 1;
            var t = f.Value;
            double lack = t.Lack > 0 ? t.Lack : 1;
            if (!t.ContentBlock.IsNull && t.ContentBlock == owner && t.Content > 0
                && Math.Abs(actual - t.Outer) <= 1e-6 * Math.Max(1, t.Outer))
                return lack * t.Content;
            return lack;
        }

        /// <summary>
        /// The lineweight chosen for what an object plots with, in mm, whatever its own or its
        /// pen: on layer 0 (the layer it takes, in a block) or on a layer that does not plot
        /// (Settings.Layer0, Settings.NoPlot; layer 0 first); null: none chosen.
        /// </summary>
        internal static double? Chosen(Props p, State s)
        {
            if (Settings.Layer0 is int z && p.Layer == s.LayerZero) return z / 100.0;
            if (Settings.NoPlot is int n && s.Layers.TryGetValue(p.Layer, out var l) && l.NoPlot) return n / 100.0;
            return null;
        }

        /// <summary>
        /// The plot style of what an object plots with in a table: by its colour in a .ctb, by
        /// its plot style name in a .stb; null for none (no table, a true colour, a name the
        /// table does not have).
        /// </summary>
        internal static PlotStyle Style(Props p, State s, PlotStyleTable table)
        {
            if (table == null || !Settings.PlotStyle) return null;
            if (table.ColorDependent) return p.Aci > 0 && p.Aci < 256 ? table.OfColor(p.Aci) : null;
            return table.OfName(p.PlotStyle);
        }

        /// <summary>
        /// The polyline of a curve, of a constant width w, or null when it cannot be drawn so:
        /// into made again when given (not to dispose then), else a new one.
        /// </summary>
        internal static Polyline Shape(Curve c, double w, Polyline into = null)
        {
            switch (c)
            {
                case Line l:
                {
                    if (Math.Abs(l.StartPoint.Z - l.EndPoint.Z) > 1e-9) return null;
                    var pl = Make(into, Vector3d.ZAxis, l.StartPoint.Z);
                    pl.AddVertexAt(0, new Point2d(l.StartPoint.X, l.StartPoint.Y), 0, w, w);
                    pl.AddVertexAt(1, new Point2d(l.EndPoint.X, l.EndPoint.Y), 0, w, w);
                    return pl;
                }

                case Arc a:
                {
                    var m = Matrix3d.WorldToPlane(a.Normal);
                    var p0 = a.StartPoint.TransformBy(m);
                    var p1 = a.EndPoint.TransformBy(m);
                    var pl = Make(into, a.Normal, p0.Z);
                    pl.AddVertexAt(0, new Point2d(p0.X, p0.Y), Math.Tan(a.TotalAngle / 4), w, w);
                    pl.AddVertexAt(1, new Point2d(p1.X, p1.Y), 0, w, w);
                    return pl;
                }

                case Circle ci:
                {
                    var m = Matrix3d.WorldToPlane(ci.Normal);
                    var o = ci.Center.TransformBy(m);
                    var pl = Make(into, ci.Normal, o.Z);
                    pl.AddVertexAt(0, new Point2d(o.X - ci.Radius, o.Y), 1, w, w);
                    pl.AddVertexAt(1, new Point2d(o.X + ci.Radius, o.Y), 1, w, w);
                    pl.Closed = true;
                    return pl;
                }

                case Polyline p:
                {
                    // A polyline that has a width of its own plots at that width: AutoCAD
                    // draws it.
                    if (p.ConstantWidth != 0) return null;
                    int n = p.NumberOfVertices;
                    for (int i = 0; i < n; i++)
                        if (p.GetStartWidthAt(i) != 0 || p.GetEndWidthAt(i) != 0) return null;
                    var pl = Make(into, p.Normal, p.Elevation);
                    for (int i = 0; i < n; i++)
                        pl.AddVertexAt(i, p.GetPoint2dAt(i), p.GetBulgeAt(i), w, w);
                    pl.Closed = p.Closed;
                    return pl;
                }

                case Ellipse _:
                case Spline _:
                {
                    if (!c.IsPlanar) return null;
                    var normal = c.GetPlane().Normal;
                    var m = Matrix3d.WorldToPlane(normal);
                    double t0 = c.StartParam, t1 = c.EndParam;
                    int count = c is Spline sp ? Math.Min(400, Math.Max(48, sp.NumControlPoints * 12)) : 96;
                    bool closed = c.Closed;
                    int last = closed ? count - 1 : count;
                    Polyline pl = null;
                    for (int i = 0; i <= last; i++)
                    {
                        var q = c.GetPointAtParameter(t0 + ((t1 - t0) * i / count)).TransformBy(m);
                        pl ??= Make(into, normal, q.Z);
                        pl.AddVertexAt(i, new Point2d(q.X, q.Y), 0, w, w);
                    }

                    if (pl != null) pl.Closed = closed;
                    return pl;
                }
            }

            return null;
        }

        /// <summary>
        /// The width of an object in the viewport drawn (in the units it is drawn in), 0 when it
        /// is left to AutoCAD; style: the plot style it plots with, null for none.
        /// </summary>
        private static double Width(Entity e, Vector3d normal, ViewportDraw vd, out PlotStyle style)
        {
            style = null;
            var s = State.Of(e.Database);

            // The view of the viewport, from the drawing it belongs to (an object of an xref
            // is of the drawing of the xref, the viewport of the drawing open):
            var vid = vd.ViewportObjectId;
            var host = !vid.IsNull && vid.Database != null && vid.Database != e.Database ? State.Of(vid.Database) : s;
            var view = host.ViewOf(vid);

            // Plot style, but the tab has no plot style table, or it is not found: shown as Not
            // set, by AutoCAD (Samuel, 2026-12-17; PlotStyleCheck.cs of AggioCad.Windows says so):
            if (Settings.PlotStyle && view.Table == null) return 0;
            if (!Resolve(e, s, Context.Top, out var p)) return 0;
            style = Style(p, s, view.Table);
            double mm = Chosen(p, s)
                      ?? (view.Table != null && view.Table.Millimetres(style) is double t ? t
                      : Widths.Millimetres(p.Lineweight) ?? Widths.Millimetres(s.LwDefault) ?? 0.25);
            double w = Widths.Of(mm, view.Scale, host.Metric);
            if (w <= 0) return 0;

            // In a block inserted at a scale (a symbol, a tag, an annotative block), the object
            // is drawn in the coordinates of the block: its width is divided by that scale.
            double k = BlockScale(vd.Geometry.ModelToWorldTransform, normal);
            w /= k * Lack(Context.Top, e.BlockId, k);
            return w > 0 && !double.IsNaN(w) && !double.IsInfinity(w) ? w : 0;
        }

        private static bool Draw(Curve c, ViewportDraw vd)
        {
            double w = Width(c, NormalOf(c), vd, out var style);
            if (w <= 0) return false;

            var pl = Shape(c, w, _band ??= new Polyline());
            if (pl == null || pl.NumberOfVertices < 2) return false;
            int n = pl.NumberOfVertices;
            vd.Geometry.Polyline(pl, 0, pl.Closed ? n : n - 1);

            // The round ends of a lineweight plotted (butt and square left square):
            bool round = (Parts.Off & Parts.Ends) == 0 && (style == null || style.EndStyle >= 2);
            if (round && !pl.Closed)
            {
                var traits = vd.SubEntityTraits;
                var fill = traits.FillType;
                traits.FillType = FillType.FillAlways;
                vd.Geometry.Circle(pl.GetPoint3dAt(0), w / 2, pl.Normal);
                vd.Geometry.Circle(pl.GetPoint3dAt(n - 1), w / 2, pl.Normal);
                traits.FillType = fill;
            }

            return true;
        }

        /// <summary>
        /// The lines of the pattern of a hatch, each a band of its width, butt-ended (a dot of
        /// the pattern a round dot). A solid fill, a gradient or a hatch with a background colour
        /// is left to AutoCAD, which draws its fill.
        /// </summary>
        private static bool DrawHatch(Hatch h, ViewportDraw vd)
        {
            if (h.IsSolidFill || h.IsGradient || (h.PatternType == HatchPatternType.PreDefined && h.PatternName == "SOLID")) return false;
            try { if (h.BackgroundColor != null && h.BackgroundColor.ColorMethod != Autodesk.AutoCAD.Colors.ColorMethod.None) return false; }
            catch { }
            var normal = h.Normal;
            double w = Width(h, normal, vd, out _);
            if (w <= 0) return false;
            int n = h.NumberOfHatchLines;
            if (n <= 0) return false;
            var traits = vd.SubEntityTraits;
            var m = Matrix3d.PlaneToWorld(normal);
            double z = h.Elevation;
            var pl = Fresh(_band ??= new Polyline(), normal, z);
            pl.AddVertexAt(0, Point2d.Origin, 0, w, w);
            pl.AddVertexAt(1, new Point2d(1, 0), 0, w, w);
            for (int i = 0; i < n; i++)
            {
                using var l = h.GetHatchLineDataAt(i);
                var a = l.StartPoint;
                var b = l.EndPoint;
                if (a.GetDistanceTo(b) < w * 1e-3)
                {
                    var fill = traits.FillType;
                    traits.FillType = FillType.FillAlways;
                    vd.Geometry.Circle(new Point3d(a.X, a.Y, z).TransformBy(m), w / 2, normal);
                    traits.FillType = fill;
                    continue;
                }

                pl.SetPointAt(0, a);
                pl.SetPointAt(1, b);
                vd.Geometry.Polyline(pl, 0, 1);
            }

            return true;
        }

        private static string Safe(Entity e) { try { return e.PlotStyleName; } catch { return null; } }

        private static Polyline New(Vector3d normal, double elevation) =>
            new Polyline { Normal = normal, Elevation = elevation, Plinegen = true };

        private static Polyline Make(Polyline into, Vector3d normal, double elevation) =>
            into == null ? New(normal, elevation) : Fresh(into, normal, elevation);

        /// <summary>
        /// The polyline of the thread, emptied and set to the plane given.
        /// </summary>
        private static Polyline Fresh(Polyline pl, Vector3d normal, double elevation)
        {
            pl.Reset(false, 0);
            pl.Closed = false;
            pl.ConstantWidth = 0;
            pl.Normal = normal;
            pl.Elevation = elevation;
            pl.Plinegen = true;
            return pl;
        }

        /// <summary>
        /// The normal of a curve, read from the curve itself where it has one (GetPlane makes a
        /// plane to throw away at each draw).
        /// </summary>
        private static Vector3d NormalOf(Curve c)
        {
            try
            {
                return c switch
                {
                    Line _ => Vector3d.ZAxis,
                    Arc a => a.Normal,
                    Circle ci => ci.Normal,
                    Polyline p => p.Normal,
                    Ellipse el => el.Normal,
                    _ => c.GetPlane().Normal,
                };
            }
            catch { return Vector3d.ZAxis; }
        }

        /// <summary>
        /// What an object plots with, as AutoCAD resolves it: in a block, an object on layer 0
        /// takes the layer of the block reference, ByBlock its colour, lineweight or plot style
        /// (the block reference resolved the same way in the block that holds it). Top level,
        /// ByBlock is white, the default lineweight and the Normal plot style.
        /// </summary>
        public struct Props
        {
            public ObjectId Layer;
            public int Aci;            // 1 to 255, -1 for a true colour
            public int Lineweight;     // hundredths of mm, or -3 (Default)
            public string PlotStyle;

            /// <summary>
            /// The scale the transform of the draw lacks (0: none). A multileader draws the
            /// block of its content itself: ContentBlock is that block, Outer the scale of the
            /// transform the multileader is drawn in, Content the scale of its block (its block
            /// scale times its overall scale), counted only when the transform does not hold it.
            /// </summary>
            public double Lack;
            public ObjectId ContentBlock;
            public double Outer;
            public double Content;
        }
    }
}
