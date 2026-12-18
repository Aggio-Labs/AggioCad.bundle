// QuickDrawTab.cs - AggioCad.Core.Data: the presets of Quick Draw, its window and what it gives back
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
// The presets of Quick Draw (Res\QuickDraw.csv) as Apps\Draw\Agl-QuickDraw.lsp reads them, and
// its window (Res\Agl-QuickDraw.xaml, the tab Quick Draw of the Manager) as the preset engine of
// Remote\Agl-Presets.lsp ran it on the spec of Dyl:QuickDrawDlg, shown by AggioCad.Windows.dll
// (Agl:QuickDrawWindow) without the Lisp. What every preset window does is in PresetTab (with
// the aliases of a tool whose presets are commands); here the App part, each step named after
// the Lisp function it gives what of, checked by the witness files (sections qdtab):
//   QuickDrawTab.Fix         Agl:QuickDrawFix                 a preset read, fixed
//   QuickDrawTab.Default     Agl:QuickDrawDefault             a default preset (DefsOf: *qd:defaults*)
//   QuickDrawTab.Open        Remote>>Dyl:PresetDialog          the presets read, the one shown
//   QuickDrawTab.Prep        Remote>>Dyl:PresetWinPrep and     the groups, the materials joined to
//                            Dyl:QuickDrawWinPrep              their Cut and Surface, the layer
//                                                              keys, the assemblies sorted and
//                                                              what is shown of each one
//   QuickDrawTab.Rows        Dyl:QuickDrawWinExtra             the columns the window adds
//   QuickDrawTab.More        Remote>>Dyl:PresetWinVals and     the Material list, its groups, the
//                            Dyl:QuickDrawWinVals              lists of the window
//   QuickDrawTab.ValueCheck  Dyl:QuickDrawDlgCheck             why a value is not valid
//   QuickDrawTab.RowCheck    Dyl:QuickDrawDlgRowCheck          why a preset is not valid
// What stays in the Lisp: the layer keys (their names given), the units of the patterns of the
// previews, the names an alias cannot take and the commands of AutoCAD, the windows opened from
// this one (Band Settings, Border Settings, Hatch Settings, Assembly Presets, Materials, Preset
// Groups: the codes of Agl:QuickDrawTabCode), the migration of the assemblies of an older file
// (Agl:QuickDrawAsmMigrate, before the window opens), and the drawing of a preset (Draw). What is
// shown of the assemblies when the C# cannot make it (a drawing whose lengths are not decimal,
// the assemblies read by the Lisp) is given by the Lisp (Agl:QuickDrawTabAsms, status -1).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AggioCad.Core.Data
{
    public sealed class QuickDrawTab : PresetTab
    {
        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int MatCol = 3;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int Method = 4;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int Override = 5;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int Justify = 7;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int Border = 17;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int NoBorder = 28;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int AsmOn = 37;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int AsmCol = 38;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int BandOn = 41;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int Hatch = 42;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int NoHatch = 53;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int ViewCol = 54;

        /// <summary>
        /// The columns of a preset: its material, its method, Override, the border (*qd:border*,
        /// No border *qd:noborder*), Assembly on and its assembly preset (*qd:layerscol*), Custom
        /// band settings (*qd:bandon*), the hatch (*qd:hatch*, No hatch *qd:nohatch*), the view
        /// (*qd:view*); a row of the file has 55 columns:
        /// </summary>
        public const int Cols55 = 55;

        /// <summary>
        /// *qd:behaviors*: the behaviors of a preset, its column and that of the same value in a
        /// material (*mt:behaviortiles*):
        /// </summary>
        public static readonly (string Key, int Col, int Mat)[] Behaviors =
        {
            ("mth", 4, 33), ("mwd", 6, 34), ("mjs", 7, 35), ("msd", 8, 36), ("msw", 9, 37), ("mfc", 10, 38),
            ("mor", 11, 39), ("mof", 12, 40), ("mgp", 13, 43), ("mgo", 14, 44), ("moa", 16, 46),
            ("men", 29, 51), ("mex", 30, 52), ("mea", 31, 53), ("mco", 32, 54), ("mml", 33, 55), ("mlt", 34, 56),
            ("mjo", 35, 57), ("mht", 36, 58),
            ("mas", 37, 59),
            ("meo", 39, 61), ("mcn", 40, 62),
        };

        /// <summary>
        /// *mt:layerscol*: the assembly in a material:
        /// </summary>
        private const int MatLayers = 60;

        /// <summary>
        /// *qd:subtiles*: the behaviors set in the Band Settings window, not tiles of this one:
        /// </summary>
        private static readonly string[] SubTiles = { "mht", "men", "mex", "mea", "mco", "mml", "mlt", "mjo", "meo", "mcn", "msw", "mfc", "mor", "moa", "mof" };

        /// <summary>
        /// *qd:tiles*: the tiles of the window and their column, in their order (the behaviors, the
        /// border, the view), the values the window checks:
        /// </summary>
        private static readonly (string Key, int Col)[] TileCols =
            Behaviors.Where(x => !SubTiles.Contains(x.Key)).Select(x => (x.Key, x.Col))
                     .Concat(Materials.BorderTilesAt(Border)).Concat(new[] { ("mvw", ViewCol) }).ToArray();

        /// <summary>
        /// The controls of the window and their column (Remote&gt;&gt;Dyl:PresetWinTiles): the name and
        /// the group, the tiles of *qd:tiles* (the layer key and the linetype of the border in
        /// upper case), the material, then those of wtiles (Has a border and Has a hatch inverted,
        /// Custom band settings, the assembly preset, the columns of Dyl:QuickDrawWinExtra):
        /// </summary>
        public static readonly string Tiles =
            string.Join(",", new[] { "nam:2", "grp:1" }
                .Concat(TileCols.Select(x => x.Key + ":" + x.Col + (x.Key == "out" || x.Key == "blt" ? ":up" : "")))
                .Concat(new[] { "mat:3", "hbr:28:inv,hha:53:inv,mbs:41,mak:38,mei:56,mwl:57,mld:59,hbi:60,hhi:61" }));

        /// <summary>
        /// The default presets of *qd:defrows* (id group name material method), before Default
        /// gives them the behaviors and the border of their material:
        /// </summary>
        public static readonly string[][] DefRows =
        {
            new[] { "qd-Demolition", "Phase", "Demolition", "mt-Demolition", "" },
            new[] { "qd-NotInContract", "Phase", "Not In Contract", "mt-NotInContract", "" },
            new[] { "qd-Existing", "Phase", "Existing", "mt-Existing", "" },
            new[] { "qd-Concrete", "Section", "Concrete", "mt-Concrete", "" },
            new[] { "qd-LightweightConcrete", "Section", "Lightweight Concrete", "mt-LightweightConcrete", "" },
            new[] { "qd-Mortar", "Section", "Mortar", "mt-Mortar", "" },
            new[] { "qd-Brick", "Section", "Brick", "mt-Brick", "" },
            new[] { "qd-Stone", "Section", "Stone", "mt-Stone", "" },
            new[] { "qd-CMU", "Section", "CMU", "mt-CMU", "" },
            new[] { "qd-Firebrick", "Section", "Firebrick", "mt-Firebrick", "" },
            new[] { "qd-Marble", "Section", "Marble", "mt-Marble", "" },
            new[] { "qd-Grout", "Section", "Grout", "mt-Grout", "" },
            new[] { "qd-Iron", "Section", "Iron", "mt-Iron", "" },
            new[] { "qd-Steel", "Section", "Steel", "mt-Steel", "" },
            new[] { "qd-Bronze", "Section", "Bronze", "mt-Bronze", "" },
            new[] { "qd-Lead", "Section", "Lead", "mt-Lead", "" },
            new[] { "qd-Aluminium", "Section", "Aluminium", "mt-Aluminium", "" },
            new[] { "qd-Plywood", "Section", "Plywood", "mt-Plywood", "" },
            new[] { "qd-WoodPlank", "Section", "Wood Plank", "mt-WoodPlank", "" },
            new[] { "qd-WoodFrame", "Section", "Wood Frame", "mt-WoodFrame", "" },
            new[] { "qd-Particleboard", "Section", "Particleboard", "mt-Particleboard", "" },
            new[] { "qd-Hardboard", "Section", "Hardboard", "mt-Hardboard", "" },
            new[] { "qd-Plastic", "Section", "Plastic", "mt-Plastic", "" },
            new[] { "qd-LooseInsulation", "Section", "Loose Insulation", "mt-LooseInsulation", "" },
            new[] { "qd-SprayInsulation", "Section", "Spray Insulation", "mt-SprayInsulation", "" },
            new[] { "qd-RigidInsulation", "Section", "Rigid Insulation", "mt-RigidInsulation", "" },
            new[] { "qd-Gypsum", "Section", "Gypsum", "mt-Gypsum", "" },
            new[] { "qd-Plaster", "Section", "Plaster", "mt-Plaster", "" },
            new[] { "qd-CompactedSoil", "Section", "Compacted Soil", "mt-CompactedSoil", "" },
            new[] { "qd-Topsoil", "Section", "Topsoil", "mt-Topsoil", "" },
            new[] { "qd-UndisturbedSoil", "Section", "Undisturbed Soil", "mt-UndisturbedSoil", "" },
            new[] { "qd-Sand", "Section", "Sand", "mt-Sand", "" },
            new[] { "qd-Asphalt", "Section", "Asphalt", "mt-Asphalt", "" },
            new[] { "qd-Gravel", "Section", "Gravel", "mt-Gravel", "" },
            new[] { "qd-CrushedStone", "Section", "Crushed Stone", "mt-CrushedStone", "" },
        };

        /// <summary>
        /// The new preset of the window (new), before it is fixed:
        /// </summary>
        public static readonly string[] NewRaw = { "", "", "New preset", "mt-Brick", "" };

        /// <summary>
        /// *mt:methods* and *mt:justify*: the labels of their keys (Materials.Methods,
        /// Materials.Justify), for the lists of the window:
        /// </summary>
        public static readonly string[] MethodLabels =
            {
                "Polyline", "Rectangle", "Circle", "Polygon", "Ellipse", "Shrinkwrap", "Pick internal points", "Select closed objects", "Linear", "Offset", "Replace hatches"
            };

        public static readonly string[] JustifyLabels = { "Ask when drawn", "Center", "Edge", "Load-bearing layers" };

        // ----- the window -----

        /// <summary>
        /// The units of a pattern (Remote&gt;&gt;Agl:MaterialPatUnits, from the Lisp):
        /// </summary>
        public readonly Shows.PatUnits Pats;

        public string[] New;

        /// <summary>
        /// The assemblies of the window, sorted, and found by id (Agl:QuickDrawAsmGet: as it is
        /// written, else in any case); those the Lisp gave (null: made by the C#):
        /// </summary>
        public List<Asm> Asms;

        public List<string[]> LispAsms;

        /// <summary>
        /// What Prep makes besides the groups: the materials joined to their Cut (pst:mats) and to
        /// their Surface (pst:smats), the groups of the material Group list (mgr), the layer keys
        /// (mt:keys):
        /// </summary>
        public List<string[]> Mats;

        /// <summary>
        /// What Prep makes besides the groups: the materials joined to their Cut (pst:mats) and to
        /// their Surface (pst:smats), the groups of the material Group list (mgr), the layer keys
        /// (mt:keys):
        /// </summary>
        public List<string[]> SMats;

        public List<string> MatGroups;
        public List<string> Keys;

        /// <summary>
        /// *qd:hatchnew*: the hatch of a preset of an older file, without it (columns 42 to 53):
        /// </summary>
        private static readonly string[] HatchNew = new[] { "" }.Concat(Materials.Extra.Take(10)).Concat(new[] { "0" }).ToArray();

        private Dictionary<string, Asm> asmExact;
        private Dictionary<string, Asm> asmUpper;

        private QuickDrawTab(Bundle b, Units u, List<string> defined, Shows.PatUnits pats) : base(b, u, defined)
        {
            Pats = pats ?? (p => null);
        }

        public static PresetSpec Spec => Presets.QuickDraw;
        public override PresetSpec Tool => Spec;
        public override string[] NewRow => New;
        protected override string Title => Spec.Title;
        protected override string Noun => "presets";
        protected override string TilesText => Tiles;
        protected override string Prefix => "4|Polyline=PL-|*=QD-";

        protected override (string Key, int Col)[] Checks => TileCols;

        // (Agl:QuickDrawFix row): 55 columns; its view Cut or Surface, its material and view after
        // Materials.Moved; one gap (13, the metric gap 15 of an older file when it has none);
        // its group as in the groups of the presets; its method a key of *qd:modes* ("" else); a
        // preset of an older file drawn with the behaviors of its material (Override not "1")
        // given them, its own method kept; a preset without border columns the border of its
        // material; its behaviors and border checked as those of a material (Materials.Fix);
        // then its band (BandFix) and its hatch (HatchFix). Null when the Lisp reads the
        // materials:
        public static string[] Fix(Bundle b, int dimzin, string[] row)
        {
            if (Materials.Both(b, dimzin) == null) return null;
            var r = Pad(row);
            r[ViewCol] = Materials.View(r[ViewCol], r[1]);
            var (id, v) = Materials.MovedOf(b, dimzin, r[MatCol], r[ViewCol]);
            r[MatCol] = id;
            r[ViewCol] = v;
            if ((r[13] ?? "").Trim(' ') == "") r[13] = r[15];
            r[15] = "";
            r[1] = Groups.CaseOf(b, r[1], null);
            r[Method] = Materials.Methods.FirstOrDefault(k => Lisp.StrCase(k) == Lisp.StrCase(r[Method] ?? "")) ?? "";
            if (r[Override] != "1")
            {
                string m = r[Override] != "0" ? r[Method] : "";
                r = OverrideOf(r, true, Materials.GetAs(b, dimzin, r[MatCol], "Cut"));
                if (m != "") r = Lisp.Subst(r, Method, m);
            }

            if (r[Border] == "") r = Materials.BorderOf(r, Materials.GetAs(b, dimzin, r[MatCol], "Cut") ?? Materials.New, Border, NoBorder);
            Func<string, string> gc = g => Groups.CaseOf(b, g, null);
            r = From(r, Materials.Fix(MatRaw(Materials.New, r), dimzin, gc));
            return HatchFix(BandFix(r));
        }

        /// <summary>
        /// (Agl:QuickDrawDefault row): a default preset, the behaviors and the border of its default
        /// material (Materials.Defs: its hatch preset as shipped), fixed:
        /// </summary>
        public static string[] Default(Bundle b, int dimzin, string[] row)
        {
            var defs = Materials.Defs(b, dimzin);
            return Fix(b, dimzin, OverrideOf(Pad(row), true, defs != null ? Presets.Assoc(row[MatCol], defs) : null));
        }

        /// <summary>
        /// *qd:defaults*: the default presets; null when the Lisp reads the materials:
        /// </summary>
        public static List<string[]> DefsOf(Bundle b, int dimzin)
        {
            if (Materials.Both(b, dimzin) == null) return null;
            return DefRows.Select(r => Default(b, dimzin, r)).ToList();
        }

        /// <summary>
        /// (Agl:QuickDrawRead): the presets read and fixed, the defaults missing added; null when
        /// the Lisp reads the materials:
        /// </summary>
        public static List<string[]> Read(Bundle b, int dimzin)
        {
            var defs = DefsOf(b, dimzin);
            return defs == null ? null : Presets.Read(b, Spec, defs, r => Fix(b, dimzin, r));
        }

        /// <summary>
        /// The new preset of the window ((new ...) of Dyl:QuickDrawDlg): the behaviors of a new
        /// preset, fixed:
        /// </summary>
        public static string[] NewOf(Bundle b, int dimzin) => Fix(b, dimzin, OverrideOf(Pad(NewRaw), true, null));

        /// <summary>
        /// (Agl:QuickDrawNatKey str): in upper case, its numbers padded with zeros to 8 digits, so
        /// W2a comes before W10a:
        /// </summary>
        public static string NatKey(string str)
        {
            var sb = new System.Text.StringBuilder();
            var num = new System.Text.StringBuilder();
            void Flush()
            {
                if (num.Length > 0) sb.Append('0', Math.Max(0, 8 - num.Length)).Append(num);
                num.Clear();
            }

            foreach (char c in Lisp.StrCase(str ?? ""))
            {
                if (c >= '0' && c <= '9')
                {
                    num.Append(c);
                }
                else
                {
                    Flush();
                    sb.Append(c);
                }
            }

            Flush();
            return sb.ToString();
        }

        /// <summary>
        /// (Agl:QuickDrawAsmSorted) and (Agl:QuickDrawAsmShows): the assemblies read (Assemblies.Read,
        /// in the units of the drawing) sorted by group and name (NatKey, ordinal; vl-sort-i gives
        /// the later of two equal keys first), with what is shown of each one (Shows.All); null
        /// when the Lisp makes them (see the header):
        /// </summary>
        public static List<Asm> AsmsOf(Bundle b, Units u, Shows.PatUnits pats)
        {
            if (u.Lunits != 2) return null;
            var read = Assemblies.Read(b, u.Factor, u.Dimzin);
            var pl = Shows.Patterns(b, u);
            if (read == null || pl == null) return null;
            var shows = Shows.All(b, u, pl.ToDictionary(p => p, p => pats?.Invoke(p), StringComparer.Ordinal));
            if (shows == null || shows.Count != read.Count) return null;
            var keys = read.Select(a => NatKey(a[1] + "\t" + a[2])).ToArray();
            return Enumerable.Range(0, read.Count)
                             .OrderBy(i => keys[i], StringComparer.Ordinal).ThenByDescending(i => i)
                             .Select(i => new Asm
                             {
                                 Id = read[i][0], Name = read[i][2],
                                 Bearing = Assemblies.Layers(read[i][3]).Any(l => l.Bearing == "1"),
                                 Show = shows[i].Skip(1).ToArray(),
                             })
                             .ToList();
        }

        /// <summary>
        /// The same given by the Lisp (Agl:QuickDrawTabAsms): (id name bearing layers width preview
        /// description) each, sorted:
        /// </summary>
        public static List<Asm> AsmsFrom(IEnumerable<string[]> rows) =>
            rows.Where(r => r.Length > 0).Select(r => new Asm
            {
                Id = r[0], Name = Lisp.Nth(r, 1) ?? "", Bearing = Lisp.Nth(r, 2) == "1",
                Show = new[] { Lisp.Nth(r, 3) ?? "", Lisp.Nth(r, 4) ?? "", Lisp.Nth(r, 5) ?? "", Lisp.Nth(r, 6) ?? "" },
            }).ToList();

        /// <summary>
        /// True when the C# makes what is shown of the assemblies (else the Lisp gives it):
        /// </summary>
        public static bool AsmsByCore(Bundle b, Units u, Shows.PatUnits pats) => AsmsOf(b, u, pats) != null;

        /// <summary>
        /// (Remote&gt;&gt;Dyl:PresetDialog "QuickDraw" (Dyl:QuickDrawDlg)) up to the window: the presets
        /// read (Read), the one shown that of id select (else the one shown last, last, else the
        /// first), the Show group shw (the DynalispPresetShowQuickDraw setting), the sort srt of the
        /// session, the aliases; the layer keys defined; the assemblies the Lisp gives (lispAsms,
        /// null: made here). null when the Lisp reads the materials (a materials file of DynALisp
        /// 1.1, a default file missing):
        /// </summary>
        public static QuickDrawTab Open(Bundle b, Units u, string select, int? last, string shw, string srt,
                                        List<string> defined, Shows.PatUnits pats, List<string[]> lispAsms = null)
        {
            var lst = Read(b, u.Dimzin);
            if (lst == null) return null;
            var t = new QuickDrawTab(b, u, defined, pats) { LispAsms = lispAsms };
            t.New = NewOf(b, u.Dimzin);
            t.Init(lst, DefsOf(b, u.Dimzin), select, last, shw, srt);
            return t;
        }

        /// <summary>
        /// The patterns of the materials joined to their Cut and Surface hatch presets (those of the
        /// Material list), whose units the Lisp gives; those of the assemblies are given by
        /// Agl:AsmPats (Shows.Patterns). null when the Lisp reads the materials:
        /// </summary>
        public static List<string> Patterns(Bundle b, int dimzin) => ShapeTab.Patterns(b, dimzin);

        /// <summary>
        /// The assemblies given by the Lisp, when the C# cannot make them:
        /// </summary>
        public void AsmsAre(List<string[]> rows) => LispAsms = rows;

        /// <summary>
        /// (Remote&gt;&gt;Dyl:PresetWinPrep) and (Dyl:QuickDrawWinPrep): the groups, the materials, the
        /// layer keys (those defined, then those of the borders of the defaults and of the presets
        /// that are not), the assemblies (made again: they may have been edited in the Assembly
        /// Presets window):
        /// </summary>
        public override void Prep()
        {
            PrepGroups();
            var both = Materials.Both(B, U.Dimzin).Value;
            Mats = both.Rows.Select(m => Shows.JoinAs(m, both.Hatches, "Cut")).ToList();
            SMats = both.Rows.Select(m => Shows.JoinAs(m, both.Hatches, "Surface")).ToList();
            MatGroups = Groups.Of(B, "Material").ToList();
            foreach (var m in Mats)
                if (!MatGroups.Any(g => Lisp.SameCase(g, m[1]))) MatGroups.Add(m[1]);
            Keys = KeysOf(Defs.Concat(Lst).Select(r => Lisp.Nth(r, Border)));
            AsmsMake();
        }

        public override List<string[]> Rows(IEnumerable<string[]> lst)
        {
            if (asmExact == null) AsmsMake();
            return lst.Select(r => r.Concat(Extra(r)).ToArray()).ToList();
        }

        /// <summary>
        /// (Dyl:QuickDrawDlgRowCheck r), after the check of its values: a preset draws a hatch or
        /// a border (but an assembly: its layers have their own); Load-bearing layers is the line
        /// of an assembly that has a load-bearing layer (Linear):
        /// </summary>
        public override string RowCheck(string[] r)
        {
            if (base.RowCheck(r) is string m) return m;
            bool asm = AsmP(r);
            if (NoHatchP(r) && Lisp.Nth(r, NoBorder) == "1" && !asm)
                return "it has neither a hatch nor a border: check Has a hatch or Has a border.";
            string meth = Lisp.Nth(r, Method);
            if (Lisp.Nth(r, Justify) == "Structural" && (meth == "Linear" || meth == "")
                && !(asm && (AsmOf(Lisp.Nth(r, AsmCol))?.Bearing ?? false)))
            {
                return asm
                        ? "its assembly has no load-bearing layer: check Load-bearing on its layers in the Assembly Presets window, or pick another Justification."
                        : "Load-bearing layers is the line of an assembly: check Assembly, or pick another Justification.";
            }

            return null;
        }

        /// <summary>
        /// The values of Remote&gt;&gt;Dyl:PresetWinVals for a window with a material (the materials of
        /// the Material list, joined to their Surface too), the column of the view, the material
        /// Group list, the preview of an assembly (pst/spec), its outline and its blank, then those
        /// of Dyl:QuickDrawWinVals (wvals): the assembly presets (one a preset has that no longer
        /// exists marked missing) and what is shown of each one (pst/follow), the methods, the
        /// justifications, the layer keys of the border, the lineweights, the views:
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
            res.Add(WinVal.S("pst/spec", "58"));
            res.Add(WinVal.S("pst/specby", "mas,mth=Linear|Offset|"));
            res.Add(WinVal.S("pst/outline", "hbr,!mas;hbr,mth!=Linear|Offset|"));
            res.Add(WinVal.S("pst/blank", "!hha,mth!=Replace"));
            if (asmExact == null) AsmsMake();
            var ids = Asms.Select(a => a.Id).ToList();
            var ups = new HashSet<string>(ids.Select(Lisp.StrCase), StringComparer.Ordinal);
            var miss = new List<string>();
            foreach (var r in Lst)
            {
                string v = Lisp.Nth(r, AsmCol) ?? "";
                if (v != "" && !v.Contains(':', StringComparison.Ordinal) && ups.Add(Lisp.StrCase(v))) miss.Add(v);
            }

            res.Add(WinVal.L("mak/list", Asms.Select(a => a.Name).Concat(miss.Select(v => v + "   (missing assembly)"))));
            res.Add(WinVal.L("mak/vals", ids.Concat(miss)));
            res.Add(WinVal.S("pst/follow", "38:55,57,58,59"));
            res.Add(WinVal.R("pst/follow/rows", Asms.Select(a => new[] { a.Id }.Concat(a.Show).ToArray())
                                                    .Concat(miss.Select(v => new[] { v }.Concat(NoAsm()).ToArray()))));
            res.Add(WinVal.L("mth/list", new[] { "Ask when drawn" }.Concat(MethodLabels)));
            res.Add(WinVal.L("mth/vals", new[] { "" }.Concat(Materials.Methods)));
            res.Add(WinVal.L("mjs/list", JustifyLabels));
            res.Add(WinVal.L("mjs/vals", Materials.Justify));
            res.Add(WinVal.L("out/list", Marked(Keys)));
            res.Add(WinVal.L("out/vals", Keys));
            res.Add(WinVal.L("bwt/list", Weights.Select(w => Lisp.Rtos(int.Parse(w, CultureInfo.InvariantCulture) / 100.0, 2, U.Dimzin) + " mm")));
            res.Add(WinVal.L("bwt/vals", Weights));
            res.Add(WinVal.L("mvw/list", ShapeTab.Views));
            res.Add(WinVal.L("mvw/vals", ShapeTab.Views));
        }

        /// <summary>
        /// (Dyl:QuickDrawDlgCheck key val): as the values of a material (Materials.DlgCheck):
        /// </summary>
        protected override string ValueCheck(string key, string val) => Materials.DlgCheck(key, val);

        // ----- the presets read -----

        /// <summary>
        /// (Agl:QuickDrawPad row): at least 55 columns (a copy: the rows read are shared):
        /// </summary>
        private static string[] Pad(string[] row)
        {
            var r = new List<string>(row);
            while (r.Count < Cols55) r.Add("");
            return r.ToArray();
        }

        /// <summary>
        /// (Agl:QuickDrawMatRaw mat r): the material mat with the behaviors and the border of the
        /// preset r in its columns:
        /// </summary>
        private static string[] MatRaw(string[] mat, string[] r)
        {
            var m = (string[])mat.Clone();
            foreach (var x in Behaviors)
                if (x.Mat < m.Length) m[x.Mat] = Lisp.Nth(r, x.Col);
            if (m.Length > MatLayers) m[MatLayers] = Lisp.Nth(r, AsmCol);
            return Materials.BorderPut(m, r, Border, NoBorder);
        }

        /// <summary>
        /// (Agl:QuickDrawFrom r mat): the preset r with the behaviors and the border of mat:
        /// </summary>
        private static string[] From(string[] r, string[] mat)
        {
            var res = (string[])r.Clone();
            foreach (var x in Behaviors)
                if (x.Col < res.Length) res[x.Col] = Lisp.Nth(mat, x.Mat);
            if (res.Length > AsmCol) res[AsmCol] = Lisp.Nth(mat, MatLayers);
            return Materials.BorderOf(res, mat, Border, NoBorder);
        }

        /// <summary>
        /// (Agl:QuickDrawOverride r ovr mat): behaviors of its own (those of mat, else of a new
        /// preset), Override "1"; ovr false: Override "0":
        /// </summary>
        private static string[] OverrideOf(string[] r, bool ovr, string[] mat) =>
            Lisp.Subst(From(r, ovr && mat != null ? mat : Materials.New), Override, ovr ? "1" : "0");

        /// <summary>
        /// (Agl:QuickDrawHatchFix row): a preset without its hatch columns the key and the
        /// properties of its material, a hatch; the key in upper case:
        /// </summary>
        private static string[] HatchFix(string[] r)
        {
            r = (string[])r.Clone();
            if (r[NoHatch] != "0" && r[NoHatch] != "1")
                for (int i = 0; i < HatchNew.Length; i++) r[Hatch + i] = HatchNew[i];
            r[Hatch] = Lisp.StrCase((r[Hatch] ?? "").Trim(' '));
            return r;
        }

        /// <summary>
        /// (Agl:QuickDrawBandFix row): Custom band settings "1" or "0", its ends and corners on the
        /// same; a preset of an older file, without it, gets it on when its band was not drawn as
        /// the defaults, the ends or corners it did not have of its own set to the defaults:
        /// </summary>
        private static string[] BandFix(string[] r)
        {
            r = (string[])r.Clone();
            bool on;
            if (r[BandOn] == "0" || r[BandOn] == "1")
            {
                on = r[BandOn] == "1";
            }
            else
            {
                on = r[39] == "1" || r[40] == "1" || r[36] == "Origin" || r[9] == "1" || r[11] == "1";
                if (on && r[39] != "1")
                {
                    r[29] = "Square";
                    r[30] = "";
                    r[31] = "45";
                }

                if (on && r[40] != "1")
                {
                    r[32] = "Mitered";
                    r[33] = "4";
                    r[34] = "First";
                    r[35] = "Interrupted";
                }
            }

            r[BandOn] = r[39] = r[40] = on ? "1" : "0";
            return r;
        }

        /// <summary>
        /// (Dyl:QuickDrawAsmDlgAssembly-p r): drawn as an assembly (Linear, Offset or a method asked,
        /// Assembly checked):
        /// </summary>
        private static bool AsmP(string[] r)
        {
            string m = Lisp.Nth(r, Method);
            return (m == "Linear" || m == "Offset" || m == "") && Lisp.Nth(r, AsmOn) == "1";
        }

        /// <summary>
        /// (Agl:QuickDrawNoHatch-p r): drawn without hatch (No hatch, not Replace hatches):
        /// </summary>
        private static bool NoHatchP(string[] r) => Lisp.Nth(r, NoHatch) == "1" && Lisp.Nth(r, Method) != "Replace";

        private static string[] Sub(string[] r, int start, int n) => Enumerable.Range(start, n).Select(i => Lisp.Nth(r, i)).ToArray();

        private void AsmsMake()
        {
            Asms = LispAsms != null ? AsmsFrom(LispAsms) : AsmsOf(B, U, Pats) ?? new List<Asm>();
            asmExact = new Dictionary<string, Asm>(StringComparer.Ordinal);
            asmUpper = new Dictionary<string, Asm>(StringComparer.Ordinal);

            // (the first one read wins: the assemblies in the order they are read)
            IEnumerable<Asm> order = Asms;
            if (LispAsms == null)
            {
                var read = Assemblies.Read(B, U.Factor, U.Dimzin);
                var pos = read == null ? null : read.Select((a, i) => (a[0], i)).GroupBy(x => x.Item1, StringComparer.Ordinal)
                                                    .ToDictionary(g => g.Key, g => g.First().i, StringComparer.Ordinal);
                if (pos != null) order = Asms.OrderBy(a => pos.TryGetValue(a.Id, out var i) ? i : int.MaxValue);
            }

            foreach (var a in order)
            {
                if (!asmExact.ContainsKey(a.Id)) asmExact[a.Id] = a;
                var up = Lisp.StrCase(a.Id);
                if (!asmUpper.ContainsKey(up)) asmUpper[up] = a;
            }
        }

        /// <summary>
        /// (Agl:QuickDrawAsmRow v) and (Agl:QuickDrawAsmShow a): what is shown of the assembly v (an
        /// id, or the layers themselves in a preset of an older file) and whether a layer of it is
        /// load-bearing; null for none:
        /// </summary>
        private (string[] Show, bool Bearing)? AsmOf(string v)
        {
            if (string.IsNullOrEmpty(v)) return null;
            if (v.Contains(':', StringComparison.Ordinal))
            {
                var a = Assemblies.Fix(new[] { "", "", "", v }, Assemblies.Defs(B), g => Groups.CaseOf(B, g, null));
                var s = Shows.Of(B, U, Pats, a);
                return (s ?? NoAsm(), Assemblies.Layers(a[3]).Any(l => l.Bearing == "1"));
            }

            if (asmExact == null) AsmsMake();
            if (asmExact.TryGetValue(v, out var x) || asmUpper.TryGetValue(Lisp.StrCase(v), out x)) return (x.Show, x.Bearing);
            return null;
        }

        /// <summary>
        /// (Agl:QuickDrawAsmShow nil): an assembly of no layers:
        /// </summary>
        private string[] NoAsm() => new[] { "No layers", Lisp.NumP(0.0, 4, U.Dimzin), "", "" };

        /// <summary>
        /// (Dyl:QuickDrawPropsText k v): a layer key k and the properties it overrides (10 values)
        /// as a summary: MED, Color 1, Lineweight 0.35 mm:
        /// </summary>
        private string PropsText(string k, string[] v)
        {
            var res = new List<string> { k };
            foreach (var (i, label) in new[] { (0, "Color "), (2, "Linetype "), (4, "Linetype scale "), (6, "Lineweight "), (8, "Transparency ") })
                if (Lisp.Nth(v, i) == "1")
                    res.Add(label + (i == 6 ? Lisp.Rtos(Shows.Atoi(Lisp.Nth(v, 7) ?? "0") / 100.0, 2, U.Dimzin) + " mm" : Lisp.Nth(v, i + 1) ?? ""));
            return string.Join(", ", res);
        }

        /// <summary>
        /// (Dyl:QuickDrawBorderText r), (Dyl:QuickDrawHatchText r):
        /// </summary>
        private string BorderText(string[] r) => PropsText(Lisp.Nth(r, Border) ?? "", Sub(r, Border + 1, 10));

        private string HatchText(string[] r)
        {
            string k = Lisp.Nth(r, Hatch) ?? "";
            return PropsText(k != "" ? k : "From material", Sub(r, Hatch + 1, 10));
        }

        /// <summary>
        /// (Dyl:QuickDrawWinExtra r): the columns 55 to 61 the window shows after those of a preset:
        /// what the layers of its assembly are, the ends and corners of its band (MaterialBandText
        /// of its material drawn with Custom band settings on: its own, Square and Mitered for an
        /// assembly), the width of its layers, their preview, their description, the summary of
        /// its border and of its hatch:
        /// </summary>
        private string[] Extra(string[] r)
        {
            var s = AsmOf(Lisp.Nth(r, AsmCol))?.Show ?? NoAsm();
            bool asm = AsmP(r);
            string band = (asm ? "Square" : Lisp.Nth(r, 29)) + ", " + (asm ? "Mitered" : Lisp.Nth(r, 32));
            return new[] { s[0], band, s[1], s[2], s[3], BorderText(r), HatchText(r) };
        }

        // ----- the assemblies -----

        /// <summary>
        /// An assembly preset as the window lists it: its id, its name, whether a layer is
        /// load-bearing, and what is shown of it (Agl:QuickDrawAsmShow: what its layers are, their
        /// width, its preview, its description):
        /// </summary>
        public sealed class Asm
        {
            public string Id;
            public string Name;
            public bool Bearing;
            public string[] Show;
        }
    }
}
