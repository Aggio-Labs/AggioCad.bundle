// ShapeTab.cs - AggioCad.Core.Data: the presets of Quick Shape, its window and what it gives back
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
// The presets of Quick Shape (Res\QuickShape.csv) as Apps\Draw\Agl-QuickShape.lsp reads them,
// and its window (Res\Agl-QuickShape.xaml, the tab Quick Shape of the Manager) as the preset
// engine of Remote\Agl-Presets.lsp ran it on the spec of Dyl:QuickShapeDlg, shown by
// AggioCad.Windows.dll (Agl:ShapeWindow) without the Lisp. What every preset window does is in
// PresetTab (with the aliases of a tool whose presets are commands); here the App part, each
// step named after the Lisp function it gives what of, checked by the witness files (sections
// qstab). The Lisp of the window (Dyl:QuickShapeDlg, Dyl:QuickShapeWinPrep,
// Dyl:QuickShapeWinVals, Dyl:QuickShapeDlgCheck) is gone, git keeps its code; the fix and the
// defaults stay in the Lisp, for the commands that draw a preset:
//   ShapeTab.Fix         Agl:QuickShapeFix                 a preset read, fixed
//   ShapeTab.Default     Agl:QuickShapeDefault             a default preset (DefsOf: *qs:defaults*)
//   ShapeTab.Open        Remote>>Dyl:PresetDialog          the presets read, the one shown
//   ShapeTab.Prep        Remote>>Dyl:PresetWinPrep and     the groups, the materials joined to
//                        Dyl:QuickShapeWinPrep             their Cut and Surface, the shapes,
//                                                          the layer keys
//   ShapeTab.More        Remote>>Dyl:PresetWinVals and     the Material list, its groups, the
//                        Dyl:QuickShapeWinVals             lists of the window
//   ShapeTab.ValueCheck  Dyl:QuickShapeDlgCheck            why a value is not valid
// What stays in the Lisp: the shapes of the libraries (blocks of drawings read with ObjectDBX,
// their names given), the layer keys (their names given), the units of the patterns of the
// previews, the names an alias cannot take and the commands of AutoCAD, the buttons that pick
// in the drawing, open a library or another window (the codes of Agl:QuickShapeTabCode), and
// the drawing of a preset (Draw).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AggioCad.Core.Data
{
    public sealed class ShapeTab : PresetTab
    {
        /// <summary>
        /// *qs:border*, *qs:view*: the first column of the border of a preset, the column of its
        /// view; the column of its material:
        /// </summary>
        public const int Border = 6;

        /// <summary>
        /// *qs:border*, *qs:view*: the first column of the border of a preset, the column of its
        /// view; the column of its material:
        /// </summary>
        public const int ViewCol = 17;

        /// <summary>
        /// *qs:border*, *qs:view*: the first column of the border of a preset, the column of its
        /// view; the column of its material:
        /// </summary>
        public const int MatCol = 3;

        /// <summary>
        /// The controls of the window and their column (Remote&gt;&gt;Dyl:PresetWinTiles): the name and
        /// the group, the tiles of *qs:tiles* (the scale, the shape, the view, then the border:
        /// its layer key and its linetype in upper case), the material last:
        /// </summary>
        public const string Tiles = "nam:2,grp:1,scl:5,shp:4,mvw:17,out:6:up,bco:7,bcv:8,blo:9,blt:10:up,bso:11,bsc:12,bwo:13,"
                                  + "bwt:14,bto:15,btr:16,mat:3";

        /// <summary>
        /// The default presets of *qs:defaults* (id group name material shape scale), before
        /// Default gives them their border:
        /// </summary>
        public static readonly string[][] DefRows =
        {
            new[] { "qs-Stud2x4", "Section", "Stud 2x4", "mt-WoodFrame", "Shapes|Stud-2x4", "1" },
            new[] { "qs-Stud2x6", "Section", "Stud 2x6", "mt-WoodFrame", "Shapes|Stud-2x6", "1" },
            new[] { "qs-Stud2x8", "Section", "Stud 2x8", "mt-WoodFrame", "Shapes|Stud-2x8", "1" },
            new[] { "qs-BrickModular", "Section", "Brick Modular", "mt-Brick", "Shapes|Brick-Modular", "1" },
            new[] { "qs-CMU8", "Section", "CMU 8 in", "mt-CMU", "Shapes|CMU-8", "1" },
            new[] { "qs-HSS4x4", "Section", "HSS 4x4x1/4", "mt-Steel", "Shapes|HSS-4x4-0.25", "1" },
        };

        /// <summary>
        /// The new preset of the window (new), before Default:
        /// </summary>
        public static readonly string[] NewRaw = { "", "", "New shape", "mt-Brick", "Shapes|Stud-2x4", "1" };

        /// <summary>
        /// *qs:views*: the views of a preset (the View list):
        /// </summary>
        public static readonly string[] Views = { "Cut", "Surface" };

        public readonly Shows.PatUnits Pats;

        /// <summary>
        /// *qs:new*, the new preset of the window: (Agl:QuickShapeDefault NewRaw):
        /// </summary>
        public string[] New;

        // ----- the window -----

        /// <summary>
        /// What the window is opened on besides PresetTab: the shapes of the libraries
        /// ("Library|Block", qs:shapes, Agl:QuickShapeList), the units of a pattern:
        /// </summary>
        public List<string> Shapes;

        /// <summary>
        /// What Prep makes besides the groups: the materials joined to their Cut (pst:mats) and to
        /// their Surface (pst:smats), the groups of the material Group list (mgr), the shapes of
        /// the Shape list (qs:refs: those of the libraries, then those used by a preset and not
        /// found), the layer keys (mt:keys):
        /// </summary>
        public List<string[]> Mats;

        /// <summary>
        /// What Prep makes besides the groups: the materials joined to their Cut (pst:mats) and to
        /// their Surface (pst:smats), the groups of the material Group list (mgr), the shapes of
        /// the Shape list (qs:refs: those of the libraries, then those used by a preset and not
        /// found), the layer keys (mt:keys):
        /// </summary>
        public List<string[]> SMats;

        public List<string> MatGroups;
        public List<string> Refs;
        public List<string> Keys;

        /// <summary>
        /// *qs:tiles*, in their order, the values the window checks:
        /// </summary>
        private static readonly (string, int)[] TileCols =
            new[] { ("scl", 5), ("shp", 4), ("mvw", ViewCol) }.Concat(Materials.BorderTilesAt(Border)).ToArray();

        private ShapeTab(Bundle b, Units u, List<string> defined, IEnumerable<string> shapes, Shows.PatUnits pats) : base(b, u, defined)
        {
            Shapes = (shapes ?? Enumerable.Empty<string>()).ToList();
            Pats = pats ?? (p => null);
        }

        public static PresetSpec Spec => Presets.QuickShape;
        public override PresetSpec Tool => Spec;
        public override string[] NewRow => New;
        protected override string Title => Spec.Title;
        protected override string Noun => "presets";
        protected override string TilesText => Tiles;
        protected override string Prefix => "4|*=QS-";

        protected override (string Key, int Col)[] Checks => TileCols;

        // ----- the presets read -----

        /// <summary>
        /// (Agl:QuickShapeFix row): 18 columns; its group as in the groups of the presets (any
        /// case), its view Cut or Surface (Materials.View), its material and view after
        /// Materials.Moved, its scale "1" when it is not a number greater than 0; a row of a file
        /// without the border columns (no outline key) the border of its material (else of a new
        /// material), the border checked as that of a material (Materials.Fix). Null when the
        /// Lisp reads the materials:
        /// </summary>
        public static string[] Fix(Bundle b, int dimzin, string[] row)
        {
            if (Materials.Both(b, dimzin) == null) return null;
            row = (string[])Csv.Fit(row, 18).Clone();
            row[1] = Groups.CaseOf(b, row[1], null);
            row[ViewCol] = Materials.View(row[ViewCol], row[1]);
            var (id, v) = Materials.MovedOf(b, dimzin, row[MatCol], row[ViewCol]);
            row[MatCol] = id;
            row[ViewCol] = v;
            if (!(Lisp.Distof(row[5]) is double s && s > 0)) row[5] = "1";
            if (row[Border] == "")
                row = Materials.BorderOf(row, Materials.GetAs(b, dimzin, row[MatCol], "Cut") ?? Materials.New, Border, null);
            Func<string, string> gc = g => Groups.CaseOf(b, g, null);
            return Materials.BorderOf(row, Materials.Fix(Materials.BorderPut(Materials.New, row, Border, null), dimzin, gc), Border, null);
        }

        /// <summary>
        /// (Agl:QuickShapeDefault row): a default preset, the border of its default material (its
        /// hatch preset as shipped, Materials.Defs), fixed:
        /// </summary>
        public static string[] Default(Bundle b, int dimzin, string[] row)
        {
            row = Csv.Fit(row, 18);
            var defs = Materials.Defs(b, dimzin);
            var m = defs != null ? Presets.Assoc(row[MatCol], defs) : null;
            return Fix(b, dimzin, Materials.BorderOf(row, m ?? Materials.New, Border, null));
        }

        /// <summary>
        /// *qs:defaults*: the default presets; null when the Lisp reads the materials:
        /// </summary>
        public static List<string[]> DefsOf(Bundle b, int dimzin)
        {
            if (Materials.Both(b, dimzin) == null) return null;
            return DefRows.Select(r => Default(b, dimzin, r)).ToList();
        }

        /// <summary>
        /// (Agl:QuickShapeRead): the presets read and fixed, the defaults missing added; null when
        /// the Lisp reads the materials:
        /// </summary>
        public static List<string[]> Read(Bundle b, int dimzin)
        {
            var defs = DefsOf(b, dimzin);
            return defs == null ? null : Presets.Read(b, Spec, defs, r => Fix(b, dimzin, r));
        }

        /// <summary>
        /// (Remote&gt;&gt;Dyl:PresetDialog "QuickShape" (Dyl:QuickShapeDlg)) up to the window: the presets
        /// read (Read), the one shown that of id select (else the one shown last, last, else the
        /// first), the Show group shw (the DynalispPresetShowQuickShape setting), the sort srt of
        /// the session, the aliases; the layer keys defined, the shapes of the libraries. null when
        /// the Lisp reads the materials (a materials file of DynALisp 1.1, a default file missing):
        /// </summary>
        public static ShapeTab Open(Bundle b, Units u, string select, int? last, string shw, string srt,
                                    List<string> defined, IEnumerable<string> shapes, Shows.PatUnits pats)
        {
            var lst = Read(b, u.Dimzin);
            if (lst == null) return null;
            var t = new ShapeTab(b, u, defined, shapes, pats);
            t.New = Default(b, u.Dimzin, NewRaw);
            t.Init(lst, DefsOf(b, u.Dimzin), select, last, shw, srt);
            return t;
        }

        /// <summary>
        /// The patterns of the materials joined to their Cut and to their Surface hatch presets
        /// (upper case, SOLID and none left out), whose units the Lisp gives for the previews of
        /// the Material list; null when the Lisp reads the materials:
        /// </summary>
        public static List<string> Patterns(Bundle b, int dimzin)
        {
            var both = Materials.Both(b, dimzin);
            if (both == null) return null;
            var res = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var m in both.Value.Rows)
            {
                foreach (var v in Views)
                {
                    string p = Lisp.StrCase(Shows.JoinAs(m, both.Value.Hatches, v)[3]);
                    if (p != "" && p != "SOLID") res.Add(p);
                }
            }

            return res.ToList();
        }

        /// <summary>
        /// (Remote&gt;&gt;Dyl:PresetWinPrep): the groups of the Group list, the materials
        /// (Remote&gt;&gt;Agl:MaterialReadViews), then (Dyl:QuickShapeWinPrep): the shapes of the Shape
        /// list, the layer keys (those defined, then those of the borders of the defaults and of
        /// the presets that are not, Remote&gt;&gt;Agl:MaterialDlgKeys):
        /// </summary>
        public override void Prep()
        {
            PrepGroups();
            var both = Materials.Both(B, U.Dimzin).Value;
            Mats = both.Rows.Select(m => Shows.JoinAs(m, both.Hatches, "Cut")).ToList();
            SMats = both.Rows.Select(m => Shows.JoinAs(m, both.Hatches, "Surface")).ToList();

            // (Remote>>Dyl:PresetDlgMatGrps: the groups of the materials, then the others the
            // materials have, any case)
            MatGroups = Groups.Of(B, "Material").ToList();
            foreach (var m in Mats)
                if (!MatGroups.Any(g => Lisp.SameCase(g, m[1]))) MatGroups.Add(m[1]);
            Refs = new List<string>(Shapes);
            foreach (var r in Lst)
                if (!Refs.Contains(r[4])) Refs.Add(r[4]);
            Keys = KeysOf(Defs.Concat(Lst).Select(r => Lisp.Nth(r, Border)));
        }

        /// <summary>
        /// A shape added to a library (code 3), the shapes read again by the Lisp:
        /// </summary>
        public void ShapesAre(IEnumerable<string> shapes) => Shapes = shapes.ToList();

        /// <summary>
        /// The values of Remote&gt;&gt;Dyl:PresetWinVals for a window with a material (the materials of
        /// the Material list: (id group name preview PATTERN) each, joined to their Surface too:
        /// its preview and its pattern), the column of the view, the material Group list, the
        /// rule of an outlined preview, then those of Dyl:QuickShapeWinVals (wvals): the shapes
        /// ("Library: Block", one no longer found marked missing), the views, the layer keys of
        /// the border (marked when not defined), the lineweights:
        /// </summary>
        protected override void More(List<WinVal> res)
        {
            res.Add(WinVal.S("pst/mat", MatCol.ToString(CultureInfo.InvariantCulture)));
            res.Add(WinVal.S("pst/matnoun", "material"));
            res.Add(WinVal.S("pst/matfree", "0"));
            res.Add(WinVal.R("pst/mats", Mats.Select((m, i) => new[]
            {
                m[0], Lisp.Nth(m, 1), Lisp.Nth(m, 2), Shows.Band("P", m, 1.0, U, Pats), Lisp.StrCase(Lisp.Nth(m, 3)),
                Shows.Band("P", SMats[i], 1.0, U, Pats), Lisp.StrCase(Lisp.Nth(SMats[i], 3)),
            })));
            res.Add(WinVal.S("pst/matview", ViewCol.ToString(CultureInfo.InvariantCulture)));
            res.Add(WinVal.L("mgr/list", MatGroups));
            res.Add(WinVal.S("pst/outline", "scl!="));
            res.Add(WinVal.L("shp/list", Refs.Select(s => Shapes.Contains(s) ? Sub(s) : Sub(s) + "   (missing shape)")));
            res.Add(WinVal.L("shp/vals", Refs));
            res.Add(WinVal.L("mvw/list", Views));
            res.Add(WinVal.L("mvw/vals", Views));
            res.Add(WinVal.L("out/list", Marked(Keys)));
            res.Add(WinVal.L("out/vals", Keys));
            res.Add(WinVal.L("bwt/list", Weights.Select(w => Lisp.Rtos(int.Parse(w, CultureInfo.InvariantCulture) / 100.0, 2, U.Dimzin) + " mm")));
            res.Add(WinVal.L("bwt/vals", Weights));
        }

        /// <summary>
        /// (Dyl:QuickShapeDlgCheck key val): a scale greater than 0, a shape of the libraries, the
        /// border as that of a material (Materials.DlgCheck):
        /// </summary>
        protected override string ValueCheck(string key, string val)
        {
            if (key == "scl" && !(Lisp.Distof(val) is double s && s > 0)) return "The scale must be a number greater than 0.";
            if (key == "shp" && !Shapes.Contains(val)) return "This shape is not in the libraries: pick another one.";
            if (Materials.BorderTiles.Any(x => x.Key == key)) return Materials.DlgCheck(key, val);
            return null;
        }

        /// <summary>
        /// (vl-string-subst ": " "|" s): its first "|" made ": ":
        /// </summary>
        private static string Sub(string s)
        {
            int i = s.IndexOf('|', StringComparison.Ordinal);
            return i < 0 ? s : s.Substring(0, i) + ": " + s.Substring(i + 1);
        }
    }
}
