// Explain.cs - AggioCad.DisplayColors: the colour an object is shown in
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
// Shown(path, out rgb): what Display colors shows an object in, for the Lineweight monitor of
// AggioCad.Lineweights (Monitor.cs, its box), which calls it by reflection so that neither plugin needs
// the other. The path is the one AutoCAD gives for the object under the cursor: the block
// references it is in, from the outermost, then the object; each resolved as a draw resolves
// it (Paints.Resolve: layer 0 and ByBlock take what the reference is shown with). Main thread
// only; null while Display colors is off.

using System;
using System.Globalization;
using AggioCad.DisplayColors.Core;
using Autodesk.AutoCAD.DatabaseServices;
using Mode = AggioCad.DisplayColors.Core.Mode;

namespace AggioCad.DisplayColors
{
    public static class Explain
    {
        /// <summary>
        /// The colour the object at the end of the path is shown in, and why; null while off.
        /// rgb: that colour as 0xRRGGBB, -1 when it keeps its own.
        /// </summary>
        public static string Shown(ObjectId[] path, out int rgb)
        {
            rgb = -1;
            var mode = Settings.Mode;
            if (mode == Mode.ByLayer || path == null || path.Length == 0) return null;
            string by = " (Display colors: " + Name(mode) + ")";
            try
            {
                Paints.Frame? outer = null;
                using (var tr = path[0].Database.TransactionManager.StartOpenCloseTransaction())
                {
                    for (int i = 0; i < path.Length; i++)
                    {
                        if (!(tr.GetObject(path[i], OpenMode.ForRead) is Entity e)) return null;
                        var s = State.ForDraw(e.Database);
                        if (s == null) return "its own, the drawing is not read yet" + by;
                        if (!Paints.Resolve(e, s, outer, out var f)) return "its own, its block is not known" + by;
                        if (i < path.Length - 1) { outer = f; continue; }
                        if (e is Viewport) return "its own, a viewport keeps the colour AutoCAD gives it" + by;
                        var table = s.TableOf(e.BlockId);
                        if (mode == Mode.PlotStyle && table == null) return "its own, no plot style table for this tab (Not set)" + by;
                        string rule = f.Zero && Settings.Layer0.Kind != RuleKind.Mode ? "layer 0"
                                    : f.NoPlot && Settings.NoPlot.Kind != RuleKind.Mode ? "its layer does not plot" : null;
                        if (rule != null && (rule == "layer 0" ? Settings.Layer0 : Settings.NoPlot).Kind == RuleKind.Own)
                            return "its own, " + rule + by;
                        var p = Paints.PaintOf(f, s, table, mode);
                        if (p != null)
                        {
                            rgb = p.True ? (p.R << 16) | (p.G << 8) | p.B
                                 : p.Aci > 0 && p.Aci < 256 ? Autodesk.AutoCAD.Colors.EntityColor.LookUpRgb((byte)p.Aci) & 0xFFFFFF : -1;
                            return Text(p) + (rule != null ? ", " + rule : "") + by;
                        }

                        return (mode == Mode.PlotStyle ? "its own true color" : "its own, no color for its layer") + by;
                    }
                }
            }
            catch (System.Exception ex) { return "not read: " + ex.Message; }
            return null;
        }

        /// <summary>
        /// A mode as the Display window names it.
        /// </summary>
        private static string Name(Mode mode) =>
            mode == Mode.PlotStyle ? "Plot style" : mode == Mode.MajorGroup ? "Major group" : mode.ToString();

        /// <summary>
        /// A colour: its index, or r,g,b.
        /// </summary>
        private static string Text(Paint p) =>
            p.True ? string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", p.R, p.G, p.B)
                   : p.Aci.ToString(CultureInfo.InvariantCulture);
    }
}
