// Parts.cs - AggioCad.Lineweights: the parts of Scaled lineweights turned off for a test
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
// A part turned off is left to AutoCAD, for the session only, to find what makes a drawing
// slow to show (the first display of a layout, 2026-12-18):
//
//   (Agl:ScaledLineweights "Off" "hatches")   the lines of the hatch patterns
//   (Agl:ScaledLineweights "Off" "blocks")    the objects inside blocks (xrefs not counted)
//   (Agl:ScaledLineweights "Off" "xrefs")     the objects of the xrefs
//   (Agl:ScaledLineweights "Off" "ends")      the round ends (the bands end square)
//   (Agl:ScaledLineweights "On" "all")        every part again ("On" "hatches"... one part)
//
// A part left to AutoCAD is decided in WorldDraw, so AutoCAD keeps its graphics as it does
// without the plugin (an object drawn in ViewportDraw is drawn again in each viewport, and a
// block that holds one is drawn again at each of its references).

using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.GraphicsInterface;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Lineweights
{
    /// <summary>
    /// The parts of Scaled lineweights turned off for the session, each left to AutoCAD.
    /// </summary>
    public static class Parts
    {
        /// <summary>
        /// The lines of the hatch patterns.
        /// </summary>
        public const int Hatches = 1;

        /// <summary>
        /// The objects inside blocks (xrefs not counted).
        /// </summary>
        public const int Blocks = 2;

        /// <summary>
        /// The objects of the xrefs.
        /// </summary>
        public const int Xrefs = 4;

        /// <summary>
        /// The round ends of the bands.
        /// </summary>
        public const int Ends = 8;

        /// <summary>
        /// The parts turned off (Hatches, Blocks, Xrefs, Ends).
        /// </summary>
        public static volatile int Off;

        private static readonly (string Name, int Flag)[] Names =
        {
            ("hatches", Hatches), ("blocks", Blocks), ("xrefs", Xrefs), ("ends", Ends),
        };

        /// <summary>
        /// The drawings open (an object of another database is of an xref): a copy replaced
        /// whole, read by the draws of any thread.
        /// </summary>
        private static volatile Database[] _docs = Array.Empty<Database>();

        /// <summary>
        /// Turns a part off or on ("all": every part); false when the name is not a part.
        /// </summary>
        public static bool Set(string name, bool on)
        {
            int flag = 0;
            if (string.Equals(name, "all", StringComparison.OrdinalIgnoreCase)) flag = Hatches | Blocks | Xrefs | Ends;
            foreach (var (n, f) in Names)
                if (string.Equals(name, n, StringComparison.OrdinalIgnoreCase)) flag = f;
            if (flag == 0) return false;
            Off = on ? Off & ~flag : Off | flag;
            return true;
        }

        /// <summary>
        /// The parts turned off, for the status ("" for none).
        /// </summary>
        public static string Said()
        {
            var l = new List<string>();
            foreach (var (n, f) in Names) if ((Off & f) != 0) l.Add(n);
            return l.Count == 0 ? "" : ", parts left to AutoCAD: " + string.Join(", ", l);
        }

        /// <summary>
        /// The drawings open, read again when one opens or closes (main thread).
        /// </summary>
        public static void ReadDocs(Document closing = null)
        {
            var l = new List<Database>();
            foreach (Document doc in AcApp.DocumentManager)
                if (doc != closing) l.Add(doc.Database);
            _docs = l.ToArray();
        }

        /// <summary>
        /// True when the object is of a part turned off: AutoCAD draws it (from WorldDraw).
        /// </summary>
        public static bool Left(Drawable d)
        {
            int off = Off;
            if (off == 0) return false;
            if ((off & Hatches) != 0 && d is Hatch) return true;
            if ((off & (Blocks | Xrefs)) == 0 || !(d is Entity e)) return false;
            var db = e.Database;
            if ((off & Xrefs) != 0 && Array.IndexOf(_docs, db) < 0) return true;
            return (off & Blocks) != 0 && !State.Of(db).Spaces.Contains(e.BlockId);
        }
    }
}
