// LayerKeys.cs - AggioCad.Core.Data: the layer keys, as Remote\Agl-LayerKey.lsp reads them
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
// The layer keys of LayerKeys.csv (Resources\Res, its user copy), read and cleaned as
// Remote>>Agl:LayerKeyRead does, and what a key gives in a drawing (its layer in the active
// phase, its colour, its lineweight), for the reactors in C# (Auto layer keys, Auto-phase).
// Checked against AutoCAD by the witness (Tests\Witness, Reactors.txt). A key is a row of 9
// cells: key layer color linetype lineweight plot description aec keepcolor.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace AggioCad.Core.Data
{
    public static class LayerKeys
    {
        public static readonly string[] Header = { "Key", "Layer", "Color", "Linetype", "Lineweight", "Plot", "Description", "Aec", "KeepColor" };

        /// <summary>
        /// *lk:aec*: the keys of the layer key styles of AutoCAD Architecture (7 cells):
        /// </summary>
        public static readonly string[][] Aec =
        {
            new[] { "ANNDTOBJ", "G-Detl-Iden", "31", "CONTINUOUS", "0.25", "1", "Detail marks" },
            new[] { "ANNELKEY", "G-Elev-Iden", "151", "CONTINUOUS", "0.25", "1", "Elevation marks" },
            new[] { "ANNELOBJ", "G-Elev-Line", "141", "CONTINUOUS", "0.25", "0", "Elevation Definition Lines" },
            new[] { "ANNMASK", "G-Anno-Mask", "170", "CONTINUOUS", "0.18", "1", "Aec Masking Objects" },
            new[] { "ANNMATCH", "G-Anno-Matc", "214", "CONTINUOUS", "0.70", "1", "Match Lines" },
            new[] { "ANNOBJ", "G-Anno-Note", "231", "CONTINUOUS", "0.25", "1", "Notes, leaders, etc." },
            new[] { "ANNREV", "G-Anno-Revs", "71", "CONTINUOUS", "0.25", "1", "Revisions" },
            new[] { "ANNSXKEY", "G-Sect-Iden", "191", "CONTINUOUS", "0.25", "1", "Section marks" },
            new[] { "ANNSXOBJ", "G-Sect-Line", "181", "CONTINUOUS", "0.18", "0", "Section lines" },
            new[] { "ANNSYMOBJ", "G-Anno-Symb", "131", "CONTINUOUS", "0.25", "1", "Annotation marks" },
            new[] { "APPL", "A-Appl", "11", "CONTINUOUS", "0.25", "1", "Appliances" },
            new[] { "CASE", "A-Case", "31", "CONTINUOUS", "0.25", "1", "Casework" },
            new[] { "CASENO", "A-Case-Iden", "31", "CONTINUOUS", "0.25", "1", "Casework tags" },
            new[] { "CEILGRID", "A-Clng-Grid", "72", "CONTINUOUS", "0.50", "1", "Ceiling grids" },
            new[] { "CEILOBJ", "A-Clng", "13", "CONTINUOUS", "0.50", "1", "Ceiling objects" },
            new[] { "CHASE", "A-Wall-Chas", "91", "CONTINUOUS", "0.25", "1", "Chases" },
            new[] { "COGO", "AS-Ctrl", "7", "CONTINUOUS", "0.18", "1", "Control Points" },
            new[] { "COLUMN", "S-Cols", "112", "CONTINUOUS", "0.50", "1", "Columns" },
            new[] { "COMMUN", "T-Comm", "130", "CONTINUOUS", "0.18", "1", "Communication" },
            new[] { "CONTROL", "T-Ctrl", "230", "CONTINUOUS", "0.18", "1", "Control systems" },
            new[] { "CWLAYOUT", "A-Glaz-Curt", "52", "CONTINUOUS", "0.50", "1", "Curtain Walls" },
            new[] { "CWUNIT", "A-Glaz-Curt-Unit", "51", "CONTINUOUS", "0.25", "1", "Curtain Wall Units" },
            new[] { "DIMLINE", "G-Anno-Dims", "211", "CONTINUOUS", "0.25", "1", "Dimensions" },
            new[] { "DIMMAN", "G-Anno-Dims", "211", "CONTINUOUS", "0.25", "1", "Dimensions (AutoCAD points)" },
            new[] { "DISPTHEME", "G-Anno-Them", "52", "CONTINUOUS", "0.50", "1", "Display Theme Legends" },
            new[] { "DOOR", "A-Door", "31", "CONTINUOUS", "0.25", "1", "Doors" },
            new[] { "DOORNO", "A-Door-Iden", "31", "CONTINUOUS", "0.25", "1", "Door tags" },
            new[] { "DRAINAGE", "P-Pipe-Dran", "150", "CONTINUOUS", "0.18", "1", "Drainage" },
            new[] { "ELEC", "E-Elec", "71", "CONTINUOUS", "0.25", "1", "Electrical" },
            new[] { "ELECNO", "E-Elec-Iden", "31", "CONTINUOUS", "0.25", "1", "Electrical tags" },
            new[] { "ELEV", "G-Elev", "111", "CONTINUOUS", "0.50", "1", "Elevations" },
            new[] { "ELEVAT", "A-Evtr", "172", "CONTINUOUS", "0.35", "1", "Elevators" },
            new[] { "ELEVHIDE", "G-Elev", "111", "CONTINUOUS", "0.50", "1", "Elevations (2D)" },
            new[] { "EQUIP", "G-Eqpm", "71", "CONTINUOUS", "0.25", "1", "Equipment" },
            new[] { "EQUIPNO", "G-Eqpm-Iden", "31", "CONTINUOUS", "0.25", "1", "Equipment tags" },
            new[] { "FINCEIL", "A-Clng-Iden", "31", "CONTINUOUS", "0.25", "1", "Ceiling tags" },
            new[] { "FINFLOOR", "A-Flor-Iden", "31", "CONTINUOUS", "0.25", "1", "Finish tags" },
            new[] { "FIRE", "F-Eqpm", "91", "CONTINUOUS", "0.25", "1", "Fire system equip." },
            new[] { "FURN", "I-Furn", "30", "CONTINUOUS", "0.18", "1", "Furniture" },
            new[] { "FURNNO", "I-Furn-Iden", "31", "CONTINUOUS", "0.25", "1", "Furniture tags" },
            new[] { "G-DS-ANNO-STD-NON_PLOTTABLE_OBJECTS", "G-Anno-Stnd-Nplt", "140", "CONTINUOUS", "0.18", "0", "General Annotation Layer Key: Non-Plottable Objects" },
            new[] { "G-DS-ANNO-STD-NON_PLOTTABLE_OBJECTS_SCREEN", "G-Anno-Stnd-Nplt-Scrn", "8", "CONTINUOUS", "0.18", "0", "General Annotation Layer Key: Non-Plottable Screened Objects" },
            new[] { "GRIDBUB", "S-Grid-Iden", "31", "CENTER", "0.25", "1", "Plan grid bubbles" },
            new[] { "GRIDLINE", "S-Grid", "191", "CENTER", "0.25", "1", "Column Grids" },
            new[] { "HIDDEN", "G-Detl-Hidd", "1", "HIDDEN2", "0.18", "1", "Hidden lines" },
            new[] { "LAYGRID", "G-Grid-Nplt", "200", "DASHED", "0.18", "0", "Layout grids" },
            new[] { "LIGHTCLG", "E-Lite-Clng", "193", "CONTINUOUS", "0.50", "1", "Ceiling lighting" },
            new[] { "LIGHTW", "E-Lite-Wall", "53", "CONTINUOUS", "0.50", "1", "Wall lighting" },
            new[] { "MASS ELEM", "MASS ELEM", "7", "CONTINUOUS", "Default", "1", "Massing elements" },
            new[] { "MASSGRPS", "G-Mass-Grps", "13", "CONTINUOUS", "0.50", "1", "Massing groups" },
            new[] { "MASSSLCE", "G-Mass-Slce", "51", "DASHED", "0.25", "1", "Massing Slices" },
            new[] { "OPENING", "A-Wall-Open", "31", "CONTINUOUS", "0.25", "1", "Wall openings" },
            new[] { "PEOPLE", "A-Elev-Pepl", "30", "CONTINUOUS", "0.18", "1", "People" },
            new[] { "PFIXT", "P-Fixt", "131", "CONTINUOUS", "0.25", "1", "Plumbing fixtures" },
            new[] { "PLANTS", "L-Site-Plnt", "71", "CONTINUOUS", "0.25", "1", "Plants - outdoor" },
            new[] { "PLANTSI", "I-Furn-Plnt", "70", "CONTINUOUS", "0.18", "1", "Plants - indoor" },
            new[] { "POLYGON", "G-Poly", "110", "CONTINUOUS", "0.50", "1", "AEC Polygons" },
            new[] { "POWER", "E-Wire-Powr", "113", "CONTINUOUS", "0.50", "1", "Electrical power" },
            new[] { "PRCL", "AS-Prop", "7", "CONTINUOUS", "0.18", "1", "Property" },
            new[] { "PRK-SYM", "C-Site-Prkg", "70", "CONTINUOUS", "0.18", "1", "Parking symbols" },
            new[] { "RBFINISHID", "G-Spce-Stnd-Iden", "31", "CONTINUOUS", "0.25", "1", "Room Book Layer Key: Finish ID's" },
            new[] { "RBQUANTITYID", "G-Spce-Stnd-Iden", "31", "CONTINUOUS", "0.25", "1", "Room Book Layer Key: Quantity ID's" },
            new[] { "ROOF", "A-Roof", "132", "CONTINUOUS", "0.35", "1", "Rooflines" },
            new[] { "ROOFSLAB", "A-Roof-Slab", "12", "CONTINUOUS", "0.35", "1", "Roof Slabs" },
            new[] { "ROOMNO", "A-Area-Room-Iden", "31", "CONTINUOUS", "0.25", "1", "Room tags" },
            new[] { "SCHEDOBJ", "G-Schd", "231", "CONTINUOUS", "0.25", "1", "Schedule tables" },
            new[] { "SEATNO", "I-Furn-Iden", "31", "CONTINUOUS", "0.25", "1", "Seating tags" },
            new[] { "SECT", "G-Sect", "73", "CONTINUOUS", "0.50", "1", "Miscellaneous sections" },
            new[] { "SECTHIDE", "G-Sect", "73", "CONTINUOUS", "0.50", "1", "Sections (2D)" },
            new[] { "SITE", "C-Site", "91", "CONTINUOUS", "0.25", "1", "Site" },
            new[] { "SLAB", "A-Slab", "192", "CONTINUOUS", "0.35", "1", "Slabs" },
            new[] { "SPACENO", "G-Area-Spce-Iden", "31", "CONTINUOUS", "0.25", "1", "Space numbers" },
            new[] { "SPACEOBJ", "G-Area-Spce", "52", "CONTINUOUS", "0.50", "1", "Spaces" },
            new[] { "STAIR", "A-Flor-Strs", "31", "CONTINUOUS", "0.25", "1", "Stairs" },
            new[] { "STAIRH", "A-Flor-Strs-Hral", "11", "CONTINUOUS", "0.25", "1", "Stair handrails" },
            new[] { "STRUCTBEAM", "S-Beam", "72", "CONTINUOUS", "0.50", "1", "Structural Beams" },
            new[] { "STRUCTBEAMIDEN", "S-Beam-Iden", "31", "CONTINUOUS", "0.25", "1", "Structural Beam Tags" },
            new[] { "STRUCTBRACE", "S-Cols-Brcg", "92", "DASHED", "0.35", "1", "Structural Braces" },
            new[] { "STRUCTBRACEIDEN", "S-Cols-Brcg-Iden", "31", "CONTINUOUS", "0.25", "1", "Structural Brace Tags" },
            new[] { "STRUCTCOLS", "S-Cols", "112", "CONTINUOUS", "0.50", "1", "Structural Columns" },
            new[] { "STRUCTCOLSIDEN", "S-Cols-Iden", "31", "CONTINUOUS", "0.25", "1", "Structural Column Tags" },
            new[] { "SWITCH", "E-Devc-Swch", "11", "CONTINUOUS", "0.25", "1", "Electrical switches" },
            new[] { "TINN", "AS-Tinn", "7", "CONTINUOUS", "0.18", "1", "Triangulated irregular network" },
            new[] { "TITSCALE", "G-Anno-Titl-Scal", "231", "CONTINUOUS", "0.25", "1", "Graphical Scales" },
            new[] { "TITTEXT", "G-Anno-Ttlb", "213", "CONTINUOUS", "0.50", "1", "Border and title block" },
            new[] { "TITTEXT-DWG", "G-Anno-Titl-Text", "233", "CONTINUOUS", "0.50", "1", "Drawing title text" },
            new[] { "TOILACC", "P-Flor-Spcl", "90", "CONTINUOUS", "0.18", "1", "Arch. specialties" },
            new[] { "TOILNO", "P-Flor-Fixt-Iden", "31", "CONTINUOUS", "0.25", "1", "Toilet tags" },
            new[] { "TOPO", "AS-Topo", "7", "CONTINUOUS", "0.18", "1", "Topography" },
            new[] { "UTIL", "C-Site-Util", "91", "CONTINUOUS", "0.25", "1", "Site utilities" },
            new[] { "VEHICLES", "C-Site-Vhcl", "30", "CONTINUOUS", "0.18", "1", "Vehicles" },
            new[] { "VIEWPORT", "G-View-Nplt", "140", "CONTINUOUS", "0.18", "0", "Sheet View viewports" },
            new[] { "WALL", "A-Wall", "113", "CONTINUOUS", "0.50", "1", "Walls" },
            new[] { "WALLFIRE", "F-Wall-Fire-Patt", "152", "DASHED", "0.35", "1", "Fire wall patterning" },
            new[] { "WALLNO", "A-Anno-Wall-Iden", "31", "CONTINUOUS", "0.25", "1", "Wall tags" },
            new[] { "WIND", "A-Glaz", "51", "CONTINUOUS", "0.25", "1", "Windows" },
            new[] { "WINDASSEM", "A-Glaz-Assm", "71", "CONTINUOUS", "0.25", "1", "Window Assemblies" },
            new[] { "WINDNO", "A-Glaz-Iden", "31", "CONTINUOUS", "0.25", "1", "Window tags" },
            new[] { "ZONE", "G-Area-Zone", "52", "CONTINUOUS", "0.50", "1", "Zones" },
            new[] { "ZONENO", "G-Area-Zone-Iden", "31", "CONTINUOUS", "0.25", "1", "Zone tags" },
        };

        /// <summary>
        /// *lk:defaults*: the keys of DynALisp, then those of Aec (aec "1", keepcolor "0"):
        /// </summary>
        public static readonly string[][] Defaults = new[]
        {
            new[] { "FINE", "A-Detl-Fine", "1", "CONTINUOUS", "0.18", "1", "Detail: Fine Lines", "0", "0" },
            new[] { "THIN", "A-Detl-Thin", "2", "CONTINUOUS", "0.25", "1", "Detail: Thin Lines", "0", "0" },
            new[] { "MED", "A-Detl-Medm", "3", "CONTINUOUS", "0.35", "1", "Detail: Medium Lines", "0", "0" },
            new[] { "WIDE", "A-Detl-Wide", "4", "CONTINUOUS", "0.50", "1", "Detail: Wide Lines", "0", "0" },
            new[] { "XLINE", "A-Detl-XFin", "8", "CONTINUOUS", "0.13", "1", "Detail: Extra Fine Lines", "0", "0" },
            new[] { "HATCH", "A-Detl-Patt", "8", "CONTINUOUS", "0.18", "1", "Detail: Texture Or Hatch Patterns", "0", "0" },
            new[] { "G-DS-ANNO-STD-BACKGROUND_SCREEN", "A-Detl-Scrn", "254", "CONTINUOUS", "0.18", "1", "Detail: Screening Of Coordination Objects And Backgrounds", "0", "0" },
            new[] { "MATREGION", "A-Detl-Matl-Nplt", "8", "CONTINUOUS", "0.18", "0", "Detail: Material Regions Without Hatch", "0", "0" },
            new[] { "SIMZONE", "G-Anno-Simu-Nplt", "30", "DASHED", "0.18", "0", "Simulation: Simulation Zones", "0", "0" },
            new[] { "SIMCLIMATE", "G-Anno-Clim-Nplt", "151", "CONTINUOUS", "0.18", "0", "Simulation: Climate Zones", "0", "0" },
            new[] { "SIMISOTHERM", "A-Detl-Isot", "150", "CONTINUOUS", "0.18", "1", "Simulation: Isotherms", "0", "0" },
            new[] { "SIMDEWPOINT", "A-Detl-Dewp", "6", "CONTINUOUS", "0.35", "1", "Simulation: Dew Point Line", "0", "0" },
            new[] { "SIMCONDENSATION", "A-Detl-Cond", "6", "CONTINUOUS", "0.18", "1", "Simulation: Condensation", "0", "0" },
        }.Concat(Aec.Select(a => a.Concat(new[] { "1", "0" }).ToArray())).ToArray();

        /// <summary>
        /// *lk:weights*: the lineweights a key can have:
        /// </summary>
        public static readonly string[] Weights =
        {
            "Default", "0.00", "0.05", "0.09", "0.13", "0.15", "0.18", "0.20", "0.25", "0.30", "0.35", "0.40",
            "0.50", "0.53", "0.60", "0.70", "0.80", "0.90", "1.00", "1.06", "1.20", "1.40", "1.58", "2.00", "2.11"
        };

        /// <summary>
        /// *lk:removed*: keys no longer used, dropped when read:
        /// </summary>
        public static readonly string[] Removed = { "G_DS_ANNO_STD_ANNOTATION_SCREEN" };

        /// <summary>
        /// *lk:file*: the default file (read from its user copy when there is one):
        /// </summary>
        public static string File(Bundle b) => Path.Combine(b.Res, "LayerKeys.csv");

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyWeight str): the item of Weights of a lineweight cell, "Default"
        /// when it is none:
        /// </summary>
        public static string Weight(string str)
        {
            var mm = Lisp.Distof(str);
            if (mm == null) return "Default";
            foreach (var w in Weights.Skip(1))
                if (Math.Abs(mm.Value - Lisp.Distof(w).Value) <= 1e-6) return w;
            return "Default";
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyFix row): a row of the file cleaned, null when its key or layer
        /// is not a valid name, or its key is no longer used:
        /// </summary>
        public static string[] Fix(string[] row)
        {
            string key = Lisp.Nth(row, 0), lay = Lisp.Nth(row, 1);
            int aci = Lisp.Atoi(Lisp.Nth(row, 2));
            if (!(key != "" && Lisp.Snvalid(key) && lay != "" && Lisp.Snvalid(lay) && !Removed.Contains(Lisp.StrCase(key))))
                return null;
            string ltp = Lisp.Nth(row, 3);
            return new[]
            {
                Lisp.StrCase(key),
                lay,
                (aci >= 1 && aci <= 255 ? aci : 7).ToString(CultureInfo.InvariantCulture),
                ltp == "" ? "CONTINUOUS" : Lisp.StrCase(ltp),
                Weight(Lisp.Nth(row, 4)),
                Lisp.Nth(row, 5) == "0" ? "0" : "1",
                Lisp.Nth(row, 6),
                Aec.Any(a => a[0] == Lisp.StrCase(key)) ? "1" : "0",
                Lisp.Nth(row, 8) == "1" ? "1" : "0"
            };
        }

        /// <summary>
        /// The keys of rows (Agl:CsvRead of the file, 9 cells each): each row cleaned,
        /// the first of a key kept, then the default keys missing from them:
        /// </summary>
        public static List<string[]> Of(IEnumerable<string[]> rows)
        {
            var res = new List<string[]>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var x in rows)
            {
                var r = Fix(x);
                if (r != null && seen.Add(r[0])) res.Add(r);
            }

            foreach (var d in Defaults)
                if (seen.Add(d[0])) res.Add(d);
            return res;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyRead): the keys of the file of b:
        /// </summary>
        public static List<string[]> Read(Bundle b) => Of(b.Rows(b.UserFile(File(b)), 9));

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyGet key): the key of that name (any case), null when none:
        /// </summary>
        public static string[] Get(List<string[]> keys, string key) =>
            keys.FirstOrDefault(r => r[0] == Lisp.StrCase(key));

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyLw rec): its lineweight as AutoCAD keeps it, hundredths of a
        /// millimetre, -3 for Default:
        /// </summary>
        public static int Lw(string[] rec) =>
            rec[4] == "Default" ? -3 : (int)Math.Floor(0.5 + (100 * Lisp.Distof(rec[4]).Value));

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyKeepColor lay): the colour of the key whose layer is lay when it
        /// keeps its colour in every phase, null otherwise:
        /// </summary>
        public static int? KeepColor(List<string[]> keys, string lay)
        {
            foreach (var r in keys)
                if (r[8] == "1" && Lisp.SameCase(lay, r[1])) return Lisp.Atoi(r[2]);
            return null;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyOfLayer base): the key whose layer is base, null when none:
        /// </summary>
        public static string[] OfLayer(List<string[]> keys, string bas) =>
            keys.FirstOrDefault(r => Lisp.SameCase(bas, r[1]));

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyName rec): its layer, in the phase while auto-phase is on and
        /// the drawing has one (A-Detl-Thin-E):
        /// </summary>
        public static string Name(string[] rec, bool auto, string phase) =>
            auto && phase != null ? rec[1] + "-" + phase : rec[1];

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyInDrawing rec): the key as its layer is in the drawing, in the
        /// phase with its colour (the colour of the key when it keeps it):
        /// </summary>
        public static string[] InDrawing(string[] rec, bool auto, string phase)
        {
            string lay = Name(rec, auto, phase);
            if (lay == rec[1]) return rec;
            var res = Lisp.Subst(rec, 1, lay);
            return Lisp.Subst(res, 2, rec[8] == "1" ? rec[2] : Phases.Color(Lisp.Atoi(rec[2]), null, phase).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyPhased): the layers of the keys, in capitals:
        /// </summary>
        public static List<string> Phased(List<string[]> keys) => keys.Select(r => Lisp.StrCase(r[1])).ToList();
    }
}
