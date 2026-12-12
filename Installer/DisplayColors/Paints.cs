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
// colour, layer and linetype, then sets the colour of the mode in its place:
//   - BlackWhite: colour 7 for every object;
//   - the other modes: the colour of the layer of the object (State.cs); none (null), the
//     object keeps its own;
//   - an object on layer 0 in a block (a block, a dimension, an xref) is set ByBlock: it takes
//     the colour its block reference is shown in, as it takes the layer of that reference
//     with ByLayer.
// Only the colour of the object is set: the colours an object gives the parts it draws (the
// colours of the text of an Mtext, of the cells of a table) are kept. Nothing is set while a
// plot is made (Plotting, from BeginPlot to EndPlot), nor for an object of no drawing (the
// copies a command drags).

using System;
using System.Threading;
using AggioCad.DisplayColors.Core;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.GraphicsInterface;
using Autodesk.AutoCAD.Runtime;
using Mode = AggioCad.DisplayColors.Core.Mode;

namespace AggioCad.DisplayColors
{
    public class Paints : DrawableOverrule
    {
        public static volatile bool Plotting;
        public static long Painted;
        public static volatile string LastError;

        public override int SetAttributes(Drawable d, DrawableTraits traits)
        {
            int flags = base.SetAttributes(d, traits);
            if (Plotting) return flags;
            try
            {
                if (!(d is Entity e) || e.Database == null) return flags;
                var mode = Settings.Mode;
                if (mode == Mode.ByLayer) return flags;
                var s = State.Find(e.Database);
                if (s == null && mode != Mode.BlackWhite) return flags;
                var layer = e.LayerId;
                if (mode == Mode.BlackWhite) Set(traits, Paint.White);
                else if (layer == s.Layer0 && !s.InLayout(e.BlockId))
                {
                    traits.Color = 0;
                    traits.TrueColor = new EntityColor(ColorMethod.ByBlock, 0);
                }
                else if (s.PaintOf(layer, out var p) && p != null) Set(traits, p);
                else return flags;
                Interlocked.Increment(ref Painted);
            }
            catch (System.Exception ex) { LastError = ex.Message; }
            return flags;
        }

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
}
