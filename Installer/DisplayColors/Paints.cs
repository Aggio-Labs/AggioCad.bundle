// Paints.cs - AggioCad.DisplayColors: the objects shown in the colour of the mode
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
// A DrawableOverrule of every entity of a drawing. SetAttributes lets the entity set its own
// colour, layer and linetype, then sets the colour of the mode in its place (Target):
//   - PlotStyle: the colour the object plots in (Modes.Plotted): the pen of its plot style in
//     the table of its layout (.ctb: the style of its colour; .stb: its plot style), or its
//     own colour, then grey, screened; an object in a true colour (r,g,b, its own or its
//     layer's) keeps it;
//   - the other modes: the colour of the layer of the object (State.cs); none (null), the
//     object keeps its own;
//   - an object on layer 0, or ByBlock, in a block (a block, a dimension, an xref) takes what
//     its block reference is shown with (Context, a stack of the references drawn): AutoCAD
//     would give it the colour of the reference in the drawing; a block drawn apart from its
//     references (not known) leaves it ByBlock;
//   - an object on layer 0 (top level, or in a block reference on layer 0), or on a layer that
//     does not plot (Plot off, or Defpoints), is shown as its rule says (Settings.Layer0,
//     Settings.NoPlot): the colour of the mode, its own, or a colour chosen; layer 0 first;
//   - a viewport of a layout is left to AutoCAD (IsApplicable): its border was drawn white
//     with the traits set, and AutoCAD draws it in the colour of its layer (Samuel, 2026-12-18).
// A text (an Mtext, a text, an attribute) sets its own colour when it draws, after
// SetAttributes, and a multileader, a leader and a table the colours of their parts (a leader
// draws its lines ByBlock, which AutoCAD resolves with its colour in the drawing): WorldDraw (Parts)
// draws a text as a copy in the colour of the mode (an Mtext without its colour codes), the
// others in parts (Explode), each part resolved as an object of the block. Nothing is set while a plot is made (Plotting, from BeginPlot to
// EndPlot, or a draw for a plot), nor for an object of no drawing
// (the copies a command drags, the parts drawn here).

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using AggioCad.Diagnostics;
using AggioCad.DisplayColors.Core;
using AggioCad.Lineweights.Core;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.GraphicsInterface;
using Autodesk.AutoCAD.Runtime;
using AcColor = Autodesk.AutoCAD.Colors.Color;
using Mode = AggioCad.DisplayColors.Core.Mode;

namespace AggioCad.DisplayColors
{
    public class Paints : DrawableOverrule
    {
        public static volatile bool Plotting;
        public static long Painted;
        public static long Parted;
        public static volatile string LastError;

        /// <summary>
        /// The colour codes of an Mtext: \C&lt;index&gt;; and \c&lt;true colour&gt;; (not after a \\).
        /// </summary>
        internal static readonly Regex ColorCodes = new Regex(@"(?<!\\)((?:\\\\)*)\\[Cc]\d+;", RegexOptions.CultureInvariant);

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        internal static readonly int Given = Steps.Name("display colors: colours given");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        internal static readonly int Redrawn = Steps.Name("display colors: texts drawn in parts");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        internal static readonly int Read = Steps.Name("display colors: blocks and dimensions read");

        /// <summary>
        /// Every object but a viewport: AutoCAD draws the border of a viewport white when its
        /// colour is set here, and in the colour of its layer when it is left alone.
        /// </summary>
        /// <param name="overruledSubject">The object drawn.</param>
        /// <returns>False for a viewport.</returns>
        public override bool IsApplicable(RXObject overruledSubject) =>
            !(overruledSubject is Autodesk.AutoCAD.DatabaseServices.Viewport);

        public override int SetAttributes(Drawable d, DrawableTraits traits)
        {
            int flags = base.SetAttributes(d, traits);
            if (Plotting) return flags;
            long t0 = Steps.Begin();
            try
            {
                if (!(d is Entity e) || e.Database == null) return flags;
                var mode = Settings.Mode;
                if (mode == Mode.ByLayer) return flags;
                var s = State.ForDraw(e.Database);
                if (s == null) return flags;
                var p = Target(e, s, mode, out bool byBlock);
                if (byBlock)
                {
                    traits.Color = 0;
                    traits.TrueColor = new EntityColor(ColorMethod.ByBlock, 0);
                }
                else if (p != null)
                {
                    Set(traits, p);
                }
                else
                {
                    return flags;
                }

                Interlocked.Increment(ref Painted);
            }
            catch (System.Exception ex) { LastError = ex.Message; }
            finally { Steps.End(Given, t0); }
            return flags;
        }

        /// <summary>
        /// An object drawn in parts, each in the colour of the mode; false when it is left to
        /// AutoCAD (its colour taken from a block reference not known, or its own). A text is
        /// drawn as a copy in that colour (TextOf; an Mtext without its colour codes).
        /// </summary>
        internal static bool DrawParts(Entity e, WorldDraw wd)
        {
            var mode = Settings.Mode;
            var s = State.ForDraw(e.Database);
            if (s == null) return false;
            if (!Resolve(e, s, Context.Top, out var f)) return false;
            var p = PaintOf(f, s, s.TableOf(e.BlockId), mode);
            if (p == null) return false;
            if (e is MText mt)
            {
                using (var c = (MText)mt.Clone())
                {
                    c.Contents = ColorCodes.Replace(mt.Contents ?? "", "$1");
                    c.Color = ColorOf(p);
                    wd.Geometry.Draw(c);
                }

                return true;
            }

            if (e is DBText t)
            {
                using (var c = TextOf(t))
                {
                    if (c == null) return false;
                    if (c is MText cm) cm.Contents = ColorCodes.Replace(cm.Contents ?? "", "$1");
                    c.Color = ColorOf(p);
                    wd.Geometry.Draw(c);
                }

                return true;
            }

            // A multileader, a leader or a table in a block or an xref is left to AutoCAD: its parts
            // were drawn out of place through a viewport.
            if (!s.InLayout(e.BlockId)) return false;
            var table = s.TableOf(e.BlockId);
            var parts = new DBObjectCollection();
            e.Explode(parts);
            try
            {
                foreach (DBObject o in parts)
                {
                    if (!(o is Entity part)) continue;
                    var q = Resolve(part, s, f, out var pf) ? PaintOf(pf, s, table, mode) : p;
                    if (part is MText pm)
                        pm.Contents = ColorCodes.Replace(pm.Contents ?? "", "$1");
                    if (q != null) part.Color = ColorOf(q);
                    wd.Geometry.Draw(part);
                }
            }
            finally { foreach (DBObject o in parts) o.Dispose(); }
            return true;
        }

        /// <summary>
        /// False when the object depends on a block reference that is not known (AutoCAD drew
        /// the block apart from its references).
        /// </summary>
        internal static bool Resolve(Entity e, State s, Frame? outer, out Frame f)
        {
            f = default;
            bool nested = !s.InLayout(e.BlockId);
            bool floating = nested && e.LayerId == s.Layer0;
            var col = e.EntityColor;
            if (nested && outer == null && (floating || col.IsByBlock)) return false;
            if (floating)
            {
                var o = outer.Value;
                f.LayerPaint = o.LayerPaint;
                f.LayerAci = o.LayerAci;
                f.LayerRgb = o.LayerRgb;
                f.LayerPlotStyle = o.LayerPlotStyle;
                f.NoPlot = o.NoPlot;
                f.Zero = o.Zero;
            }
            else
            {
                var l = s.LayerOf(e.LayerId);
                f.LayerPaint = l?.Paint;
                f.LayerAci = l?.Aci ?? 7;
                f.LayerRgb = l?.Rgb ?? 0xFFFFFF;
                f.LayerPlotStyle = l?.PlotStyle;
                f.NoPlot = l?.NoPlot ?? false;
                f.Zero = e.LayerId == s.Layer0;
            }

            if (col.IsByLayer) { f.Aci = f.LayerAci; f.Rgb = f.LayerRgb; }
            else if (col.IsByBlock) { f.Aci = outer?.Aci ?? 7; f.Rgb = outer?.Rgb ?? 0xFFFFFF; }
            else if (col.IsByAci) { f.Aci = col.ColorIndex; f.Rgb = Rgb(col.ColorIndex); }
            else { f.Aci = -1; f.Rgb = (col.Red << 16) | (col.Green << 8) | col.Blue; }
            string ps = null;      // read for Plot style only (a .stb)
            if (Settings.Mode == Mode.PlotStyle)
                try { ps = e.PlotStyleName; } catch { ps = null; }
            f.PlotStyle = string.Equals(ps, "ByLayer", StringComparison.OrdinalIgnoreCase) ? f.LayerPlotStyle
                        : string.Equals(ps, "ByBlock", StringComparison.OrdinalIgnoreCase) ? outer?.PlotStyle ?? "Normal"
                        : ps;
            return true;
        }

        /// <summary>
        /// The colour of the mode of what an object is shown with, null: its own; on layer 0 or
        /// on a layer that does not plot, as its rule says.
        /// </summary>
        internal static Paint PaintOf(Frame f, State s, PlotStyleTable table, Mode mode)
        {
            // No plot style table for the tab, or not found: its own colour, as Not set (Samuel,
            // 2026-12-17; PlotStyleCheck.cs of AggioCad.Windows says so), layer 0 and the
            // layers that do not plot too:
            if (mode == Mode.PlotStyle && table == null) return null;
            var rule = f.Zero && Settings.Layer0.Kind != RuleKind.Mode ? Settings.Layer0
                     : f.NoPlot ? Settings.NoPlot : Rule.ByMode;
            if (rule.Kind != RuleKind.Mode) return rule.Of(null);
            if (mode != Mode.PlotStyle) return f.LayerPaint;
            if (f.Aci <= 0) return null;   // a true colour (its own or its layer's) is kept
            PlotStyle style = table.ColorDependent ? table.OfColor(f.Aci) : table.OfName(f.PlotStyle);
            return Modes.Plotted(style?.Rgb, f.Rgb, f.Aci == 7, style?.Grayscale ?? false, style?.Screen ?? 100);
        }

        /// <summary>
        /// The colour an object is shown in, null: its own; byBlock: its block reference is not
        /// known, it takes the colour AutoCAD gives it.
        /// </summary>
        internal static Paint Target(Entity e, State s, Mode mode, out bool byBlock)
        {
            byBlock = false;
            if (!Resolve(e, s, Context.Top, out var f))
            {
                byBlock = true;
                return null;
            }

            return PaintOf(f, s, s.TableOf(e.BlockId), mode);
        }

        /// <summary>
        /// An annotative object is drawn at the annotation scale of each viewport: a copy or its
        /// parts (of no drawing, or at the scale of its own drawing) would be drawn out of place
        /// and at another size, in an xref above all: it is left to AutoCAD.
        /// </summary>
        internal static bool Annotative(Entity e)
        {
            try { return e.Annotative == AnnotativeStates.True; } catch { return true; }
        }

        /// <summary>
        /// A copy of a text, of no drawing, to draw in another colour: a text as a clone; an
        /// attribute as a new text of the same properties (a clone of an attribute stays tied to
        /// its block reference), its Mtext for a multiline one; null for an attribute not shown
        /// and for an attribute definition (left to AutoCAD).
        /// </summary>
        private static Entity TextOf(DBText t)
        {
            if (t is AttributeDefinition) return null;
            if (!(t is AttributeReference a)) return t.GetType() == typeof(DBText) ? (Entity)t.Clone() : null;
            if (a.Invisible) return null;
            if (a.IsMTextAttribute) return a.MTextAttribute;
            var c = new DBText
            {
                Normal = a.Normal,
                Thickness = a.Thickness,
                TextStyleId = a.TextStyleId,
                Height = a.Height,
                WidthFactor = a.WidthFactor,
                Oblique = a.Oblique,
                Rotation = a.Rotation,
                IsMirroredInX = a.IsMirroredInX,
                IsMirroredInY = a.IsMirroredInY,
                HorizontalMode = a.HorizontalMode,
                VerticalMode = a.VerticalMode,
                TextString = a.TextString,
            };
            c.Position = a.Position;
            if (a.HorizontalMode != TextHorizontalMode.TextLeft || a.VerticalMode != TextVerticalMode.TextBase)
                c.AlignmentPoint = a.AlignmentPoint;
            return c;
        }

        private static int Rgb(int aci) => EntityColor.LookUpRgb((byte)aci) & 0xFFFFFF;

        private static AcColor ColorOf(Paint p) => p.True ? AcColor.FromRgb(p.R, p.G, p.B) : AcColor.FromColorIndex(ColorMethod.ByAci, (short)p.Aci);

        private static void Set(DrawableTraits traits, Paint p)
        {
            if (p.True)
            {
                traits.TrueColor = new EntityColor(p.R, p.G, p.B);
            }
            else
            {
                traits.Color = (short)p.Aci;
                traits.TrueColor = new EntityColor(ColorMethod.ByAci, (short)p.Aci);
            }
        }

        /// <summary>
        /// What an object is shown with, as AutoCAD resolves it: an object on layer 0 in a block
        /// takes the layer of its block reference, ByBlock its colour (the block reference
        /// resolved the same way in the block that holds it, Context.Top). Top level, ByBlock is
        /// white and the Normal plot style.
        /// </summary>
        public struct Frame
        {
            public Paint LayerPaint;   // the colour of the mode of its layer, null: its own
            public int LayerAci;
            public int LayerRgb;
            public string LayerPlotStyle;
            public bool NoPlot;        // its layer does not plot
            public bool Zero;          // its layer is layer 0 (in a block: the one it takes)
            public int Aci;
            public int Rgb;       // its colour: Aci 1 to 255 or -1, Rgb 0xRRGGBB
            public string PlotStyle;
        }
    }

    /// <summary>
    /// The objects that set their own colours when they draw (a text, an Mtext, an attribute, a
    /// multileader, a leader, a table): drawn as a copy or in parts (Paints.DrawParts). Added on
    /// their classes only, so that no other object goes through a WorldDraw of the plugin.
    /// </summary>
    public class Parts : DrawableOverrule
    {
        public override bool WorldDraw(Drawable d, WorldDraw wd)
        {
            if (Paints.Plotting || wd.Context.IsPlotGeneration || Settings.Mode == Mode.ByLayer
                || !(d is Entity e) || e.Database == null || Paints.Annotative(e)
                || !(e is MLeader || e is Leader || e is Table
                     || (e is DBText && Settings.Texts == 2)
                     || (e is MText mt && (Settings.Texts >= 1 || Paints.ColorCodes.IsMatch(mt.Contents ?? "")))))
                return base.WorldDraw(d, wd);
            long t0 = Steps.Begin();
            try
            {
                if (Paints.DrawParts(e, wd)) { Interlocked.Increment(ref Paints.Parted); return true; }
            }
            catch (System.Exception ex) { Paints.LastError = ex.Message; }
            finally { Steps.End(Paints.Redrawn, t0); }
            return base.WorldDraw(d, wd);
        }
    }

    /// <summary>
    /// A block reference or a dimension drawn: what it is shown with is noted while its objects
    /// draw (a stack, by thread), so that an object on layer 0 or ByBlock in it takes its colour
    /// of the mode (not the one AutoCAD gives ByBlock, its colour in the drawing).
    /// </summary>
    public class Context : DrawableOverrule
    {
        [ThreadStatic]
        private static List<Paints.Frame?> _stack;

        public static Paints.Frame? Top => _stack != null && _stack.Count > 0 ? _stack[_stack.Count - 1] : null;

        public override bool WorldDraw(Drawable d, WorldDraw wd)
        {
            Push(d as Entity);
            try { return base.WorldDraw(d, wd); }
            finally { Pop(); }
        }

        public override void ViewportDraw(Drawable d, ViewportDraw vd)
        {
            Push(d as Entity);
            try { base.ViewportDraw(d, vd); }
            finally { Pop(); }
        }

        private static void Push(Entity e)
        {
            _stack ??= new List<Paints.Frame?>();
            Paints.Frame? f = null;
            long t0 = Steps.Begin();
            try
            {
                var s = e?.Database != null && !Paints.Plotting ? State.ForDraw(e.Database) : null;
                if (s != null && Paints.Resolve(e, s, Top, out var r)) f = r;
            }
            catch (System.Exception ex) { Paints.LastError = ex.Message; }
            finally { Steps.End(Paints.Read, t0); }
            _stack.Add(f);
        }

        private static void Pop()
        {
            if (_stack != null && _stack.Count > 0) _stack.RemoveAt(_stack.Count - 1);
        }
    }
}
