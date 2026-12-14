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
//     the table of its layout (.ctb: the style of its colour, its nearest index for a true
//     colour; .stb: its plot style), or its own colour, then grey, screened;
//   - the other modes: the colour of the layer of the object (State.cs); none (null), the
//     object keeps its own;
//   - an object on layer 0, or ByBlock, in a block (a block, a dimension, an xref) is set
//     ByBlock: it takes the colour its block reference is shown in;
//   - with Keep non-plotting layers (Settings.KeepNoPlot), an object on a layer that does not
//     plot keeps its own colour.
// An Mtext with colours in its text, a multileader and a table set the colours of their parts
// themselves, after SetAttributes: WorldDraw draws them in parts instead (Explode, an Mtext
// with its colour codes taken out), each part in the colour of the mode, as the object's own
// parts; an object it cannot draw so is left to AutoCAD. Nothing is set while a plot is made
// (Plotting, from BeginPlot to EndPlot, or a draw for a plot), nor for an object of no drawing
// (the copies a command drags, the parts drawn here).

using System;
using System.Text.RegularExpressions;
using System.Threading;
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
        public static long Painted, Parted;
        public static volatile string LastError;

        // The colour codes of an Mtext: \C<index>; and \c<true colour>; (not after a \\).
        internal static readonly Regex ColorCodes = new Regex(@"(?<!\\)((?:\\\\)*)\\[Cc]\d+;", RegexOptions.CultureInvariant);

        public override int SetAttributes(Drawable d, DrawableTraits traits)
        {
            int flags = base.SetAttributes(d, traits);
            if (Plotting) return flags;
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
                else if (p != null) Set(traits, p);
                else return flags;
                Interlocked.Increment(ref Painted);
            }
            catch (System.Exception ex) { LastError = ex.Message; }
            return flags;
        }

        // An object drawn in parts, each in the colour of the mode; false when it is left to
        // AutoCAD (its colour taken from its block reference, or its own).
        internal static bool DrawParts(Entity e, WorldDraw wd)
        {
            var mode = Settings.Mode;
            var s = State.ForDraw(e.Database);
            if (s == null) return false;
            var p = Target(e, s, mode, out bool byBlock);
            if (byBlock || p == null) return false;
            if (e is MText mt)
            {
                using (var c = (MText)mt.Clone())
                {
                    c.Contents = ColorCodes.Replace(mt.Contents, "$1");
                    if (p != null) c.Color = ColorOf(p);
                    wd.Geometry.Draw(c);
                }
                return true;
            }
            var own = Own(e, s, null);
            var parts = new DBObjectCollection();
            e.Explode(parts);
            try
            {
                foreach (DBObject o in parts)
                {
                    if (!(o is Entity part)) continue;
                    var q = mode == Mode.PlotStyle ? Plotted(part, s, s.TableOf(e.BlockId), own, PlotStyleOf(e, s)) : p;
                    if (part is MText pm)
                        pm.Contents = ColorCodes.Replace(pm.Contents ?? "", "$1");
                    if (q != null) part.Color = ColorOf(q);
                    wd.Geometry.Draw(part);
                }
            }
            finally { foreach (DBObject o in parts) o.Dispose(); }
            return true;
        }

        // The colour an object is shown in, null: its own; byBlock: it takes the colour of its
        // block reference.
        internal static Paint Target(Entity e, State s, Mode mode, out bool byBlock)
        {
            byBlock = false;
            var layer = s.LayerOf(e.LayerId);
            if (Settings.KeepNoPlot && layer != null && layer.NoPlot) return null;
            bool nested = !s.InLayout(e.BlockId);
            var col = e.EntityColor;
            if (nested && (e.LayerId == s.Layer0 || mode == Mode.PlotStyle && col.IsByBlock))
            {
                byBlock = true;
                return null;
            }
            if (mode != Mode.PlotStyle) return layer?.Paint;
            return Plotted(e, s, s.TableOf(e.BlockId), Own(e, s, null), PlotStyleOf(e, s));
        }

        // The own colour of an object (Aci 1 to 255 or -1, Rgb 0xRRGGBB): ByLayer its layer's,
        // ByBlock its parent's (top level: 7).
        static (int Aci, int Rgb) Own(Entity e, State s, (int Aci, int Rgb)? parent)
        {
            var col = e.EntityColor;
            if (col.IsByLayer)
            {
                var l = s.LayerOf(e.LayerId);
                return l != null ? (l.Aci, l.Rgb) : (7, 0xFFFFFF);
            }
            if (col.IsByBlock) return parent ?? (7, 0xFFFFFF);
            if (col.IsByAci) return (col.ColorIndex, Rgb(col.ColorIndex));
            return (-1, (col.Red << 16) | (col.Green << 8) | col.Blue);
        }

        static int Rgb(int aci) => EntityColor.LookUpRgb((byte)aci) & 0xFFFFFF;

        // The plot style name of an object: ByLayer its layer's (a .stb only).
        static string PlotStyleOf(Entity e, State s)
        {
            string ps;
            try { ps = e.PlotStyleName; } catch { return null; }
            return string.Equals(ps, "ByLayer", StringComparison.OrdinalIgnoreCase) ? s.LayerOf(e.LayerId)?.PlotStyle : ps;
        }

        // The colour an object (or a part of it, ByBlock: the colour of the object, own) plots
        // in with a table.
        static Paint Plotted(Entity e, State s, PlotStyleTable table, (int Aci, int Rgb) own, string plotStyle)
        {
            var c = e.Database == null ? Own(e, s, own) : own;
            PlotStyle style = null;
            if (table != null)
                style = table.ColorDependent
                    ? table.OfColor(c.Aci > 0 ? c.Aci : EntityColor.LookUpAci((byte)(c.Rgb >> 16), (byte)(c.Rgb >> 8), (byte)c.Rgb))
                    : table.OfName(plotStyle);
            return Modes.Plotted(style?.Rgb, c.Rgb, c.Aci == 7, style?.Grayscale ?? false, style?.Screen ?? 100);
        }

        static AcColor ColorOf(Paint p) => p.True ? AcColor.FromRgb(p.R, p.G, p.B) : AcColor.FromColorIndex(ColorMethod.ByAci, (short)p.Aci);

        static void Set(DrawableTraits traits, Paint p)
        {
            if (p.True)
                traits.TrueColor = new EntityColor(p.R, p.G, p.B);
            else
            {
                traits.Color = (short)p.Aci;
                traits.TrueColor = new EntityColor(ColorMethod.ByAci, (short)p.Aci);
            }
        }
    }

    // The objects that set the colours of their parts themselves (an Mtext, a multileader, a
    // table): drawn in parts (Paints.DrawParts). Added on their classes only, so that no other
    // object goes through a WorldDraw of the plugin.
    public class Parts : DrawableOverrule
    {
        public override bool WorldDraw(Drawable d, WorldDraw wd)
        {
            if (Paints.Plotting || wd.Context.IsPlotGeneration || Settings.Mode == Mode.ByLayer
                || !(d is Entity e) || e.Database == null
                || !(e is MLeader || e is Table || e is MText mt && Paints.ColorCodes.IsMatch(mt.Contents ?? "")))
                return base.WorldDraw(d, wd);
            try
            {
                if (Paints.DrawParts(e, wd)) { Interlocked.Increment(ref Paints.Parted); return true; }
            }
            catch (System.Exception ex) { Paints.LastError = ex.Message; }
            return base.WorldDraw(d, wd);
        }
    }
}
