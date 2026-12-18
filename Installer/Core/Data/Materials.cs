// Materials.cs - AggioCad.Core.Data: the materials and the hatch presets, read and fixed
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
// The materials (Res\Materials.csv) and the hatch presets (Res\HatchPresets.csv) as
// Remote\Agl-Materials.lsp reads them. Each function gives what the Lisp function it is named
// after gives, step for step:
//   Materials.Fix        Remote>>Agl:MaterialFix         a row of the hatch presets, fixed
//   Materials.RowFix     Remote>>Agl:MaterialRowFix      a row of the materials, fixed
//   Materials.Widths     Remote>>Agl:MaterialWidths      the widths of the Linear method
//   Materials.HatchDefs  Remote>>Agl:HatchPresetDefs     the default hatch presets
//   Materials.RowDefs    Remote>>Agl:MaterialRowDefs     the default materials
//   Materials.OldP       Remote>>Agl:MaterialOld-p       a materials file of DynALisp 1.1
//   Materials.Both       Remote>>Agl:MaterialBoth        the hatch presets and the materials
//   Materials.GetAs      Remote>>Agl:MaterialGetAs       a material joined to a hatch preset
//   Materials.Defs       Remote>>Agl:MaterialDefs        the default materials, joined
//   Materials.View       Remote>>Agl:MaterialView        the view of a preset, Cut or Surface
//   Materials.MovedOf    Remote>>Agl:MaterialMoved       a material renamed or folded
//   Materials.BorderPut  Remote>>Agl:MaterialBorderPut   the border of a preset in a material
//   Materials.BorderOf   Remote>>Agl:MaterialBorderOf    the border of a material in a preset
//   Materials.DlgCheck   Remote>>Agl:MaterialDlgCheck    why a value of a preset window is not valid
// What the Lisp has in its code and the C# does not is left to the Lisp, which then reads the
// files itself (null): the defaults of the code (*hp:defaults*, *mt:defaults*) when a default
// file is missing, the split of a materials file of DynALisp 1.1 (Remote>>Agl:MaterialMigrate,
// which writes both files). A material of an older file in the group Section or Elevation
// that is not a group of the materials gets the group of its default in *mt:defaults*
// (CodeGroups, the ids and groups of that list, checked against the Lisp by the tests).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AggioCad.Core.Data
{
    public static class Materials
    {
        /// <summary>
        /// *lk:nomaterial* (Remote\Agl-LayerKey.lsp): the layer keys kept for compatibility only:
        /// </summary>
        public const string NoMaterial = "G-DS-ANNO-STD-*";

        /// <summary>
        /// *mt:extra*: the default values of the columns 12 to 63 of a hatch preset:
        /// </summary>
        public static readonly string[] Extra =
        {
            "0", "7", "0", "CONTINUOUS", "0", "1", "0", "25", "0", "50",
            "0", "7", "0", "254", "0", "13", "0", "50",
            "1", "0", "0",
            "", "", "Center", "",
            "0", "1", "0", "0",
            "0", "253",
            "", "0", "",
            "0",
            "0", "CONTINUOUS", "0", "1",
            "Square", "", "45", "Mitered", "4", "First", "Interrupted", "Line",
            "0", "",
            "", "",
            "Drafting",
        };

        /// <summary>
        /// The keys of *mt:methods*, *mt:justify*, *mt:ends*, *mt:corners*, *mt:laps*,
        /// *mt:joints* and *mt:hatchmodes*, in their order:
        /// </summary>
        public static readonly string[] Methods = { "Polyline", "Rectangle", "Circle", "Polygon", "Ellipse", "Shrinkwrap", "Pick", "Select", "Linear", "Offset", "Replace" };

        public static readonly string[] Justify = { "Ask", "Center", "Edge", "Structural" };
        public static readonly string[] Ends = { "Ask", "Square", "Open", "Extended", "Round", "Angled" };
        public static readonly string[] Corners = { "Ask", "Mitered", "Beveled", "Round", "Lapped" };
        public static readonly string[] Laps = { "First", "Second" };
        public static readonly string[] Joints = { "Interrupted", "Uninterrupted" };
        public static readonly string[] HatchModes = { "Line", "Origin" };

        /// <summary>
        /// *mt:toggles*: the on/off columns:
        /// </summary>
        public static readonly int[] Toggles = { 9, 10, 12, 14, 16, 18, 20, 22, 24, 26, 28, 30, 31, 32, 37, 39, 41, 44, 47, 49, 59 };

        /// <summary>
        /// The id and group of each material of *mt:defaults* (Remote\Agl-Materials.lsp), in its
        /// order: the group a material of an older file in the group Section or Elevation gets:
        /// </summary>
        public static readonly (string Id, string Group)[] CodeGroups =
        {
            ("mt-Demolition", "Phase"), ("mt-NotInContract", "Phase"), ("mt-Existing", "Phase"),
            ("mt-Concrete", "Concrete"), ("mt-LightweightConcrete", "Concrete"), ("mt-Mortar", "Concrete"),
            ("mt-Brick", "Masonry"), ("mt-Stone", "Masonry"), ("mt-CMU", "Masonry"),
            ("mt-Firebrick", "Masonry"), ("mt-Marble", "Masonry"), ("mt-Grout", "Concrete"),
            ("mt-Iron", "Metal"), ("mt-Steel", "Metal"), ("mt-Bronze", "Metal"), ("mt-Lead", "Metal"),
            ("mt-Aluminium", "Metal"), ("mt-Plywood", "Wood"), ("mt-WoodPlank", "Wood"),
            ("mt-WoodFrame", "Wood"), ("mt-Particleboard", "Wood"), ("mt-Hardboard", "Wood"),
            ("mt-Plastic", "Generic"), ("mt-LooseInsulation", "Insulation"),
            ("mt-SprayInsulation", "Insulation"), ("mt-RigidInsulation", "Insulation"),
            ("mt-ExtrudedPolystyrene", "Insulation"), ("mt-ExpandedPolystyrene", "Insulation"),
            ("mt-Polyisocyanurate", "Insulation"), ("mt-Gypsum", "Board"), ("mt-Plaster", "Finish"),
            ("mt-CompactedSoil", "Site"), ("mt-Topsoil", "Site"), ("mt-UndisturbedSoil", "Site"),
            ("mt-Sand", "Site"), ("mt-Asphalt", "Site"), ("mt-Gravel", "Site"), ("mt-CrushedStone", "Site"),
            ("mt-Birch", "Wood"), ("mt-Oak", "Wood"), ("mt-MapleAsh", "Wood"), ("mt-WhiteCedar", "Wood"),
            ("mt-YellowCypress", "Wood"), ("mt-WhiteSpruce", "Wood"), ("mt-WhitePine", "Wood"),
            ("mt-LodgepolePine", "Wood"), ("mt-RedPine", "Wood"), ("mt-Hemlock", "Wood"),
            ("mt-WesternHemlock", "Wood"), ("mt-DouglasFirLarch", "Wood"), ("mt-AmabilisFir", "Wood"),
            ("mt-OSB", "Wood"), ("mt-AsphaltFiberboard", "Board"), ("mt-GypsumSheathing", "Board"),
            ("mt-FoilFiberboard", "Board"), ("mt-CementBoard", "Board"),
            ("mt-ExpandedPolystyrene1", "Insulation"), ("mt-ExpandedPolystyrene3", "Insulation"),
            ("mt-ExpandedPolystyrene4", "Insulation"), ("mt-MineralWoolBoard", "Insulation"),
            ("mt-PhenolicFoam", "Insulation"), ("mt-InsulatingFiberboard", "Insulation"),
            ("mt-StrawBoard", "Insulation"), ("mt-WoodFiberBatt", "Insulation"), ("mt-Perlite", "Insulation"),
            ("mt-SprayPolyurethane1", "Insulation"), ("mt-SprayPolyurethane2", "Insulation"),
            ("mt-SprayedAsbestos", "Insulation"), ("mt-CMU90", "Masonry"), ("mt-CMU140", "Masonry"),
            ("mt-CMU190", "Masonry"), ("mt-CMU240", "Masonry"), ("mt-CMU290", "Masonry"),
            ("mt-CMU190Perlite", "Masonry"), ("mt-CMU140Vermiculite", "Masonry"),
            ("mt-CMU190Vermiculite", "Masonry"), ("mt-CMU240Vermiculite", "Masonry"),
            ("mt-CMU290Vermiculite", "Masonry"), ("mt-ConcreteBrick", "Masonry"), ("mt-Sandstone", "Masonry"),
            ("mt-Stucco", "Finish"), ("mt-WoodShingles", "Finish"), ("mt-WoodShinglesDouble", "Finish"),
            ("mt-WoodSiding", "Finish"), ("mt-HardboardSiding", "Finish"), ("mt-FiberCementSiding", "Finish"),
            ("mt-LapSiding", "Finish"), ("mt-LapSidingInsulated", "Finish"), ("mt-LapSidingFoil", "Finish"),
            ("mt-RollRoofing", "Roofing"), ("mt-Bitumen", "Roofing"), ("mt-AsphaltShingles", "Roofing"),
            ("mt-BuiltUpRoof", "Roofing"), ("mt-WoodShingleRoof", "Roofing"), ("mt-Slate", "Roofing"),
            ("mt-CementPlaster", "Finish"), ("mt-LDF", "Wood"), ("mt-MDF", "Wood"), ("mt-HDF", "Wood"),
            ("mt-Terrazzo", "Finish"), ("mt-CarpetFibrous", "Finish"), ("mt-CarpetRubber", "Finish"),
            ("mt-CorkTile", "Finish"), ("mt-HardwoodFloor", "Finish"), ("mt-ResilientFlooring", "Finish"),
            ("mt-AirWall13", "Air"), ("mt-AirWall20", "Air"), ("mt-AirCeiling13", "Air"),
            ("mt-AirCeiling40", "Air"), ("mt-AirFloor13", "Air"), ("mt-AirFloor20", "Air"),
            ("mt-AirFloor40", "Air"), ("mt-AirFloor90", "Air"), ("mt-GypsumTypeX", "Board"),
            ("mt-GypsumSandPlaster", "Finish"), ("mt-AbsorptiveMaterial", "Insulation"),
            ("mt-ResilientChannel", "Metal"), ("mt-SteelFurring", "Metal"), ("mt-HollowCoreSlab", "Concrete"),
            ("mt-GypsumConcrete", "Concrete"), ("mt-SteelDeck", "Metal"), ("mt-Void", "Air")
        };

        /// <summary>
        /// *mt:new*: a new material (the optional settings off, associative), and the material of
        /// a preset whose material no longer exists (the border and behaviors of a new preset):
        /// </summary>
        public static readonly string[] New =
            new[] { "", "", "New material", "ANSI31", "1.0", "1.0", "0", "THIN", "HATCH", "1", "0", "1" }.Concat(Extra).ToArray();

        /// <summary>
        /// *mt:moved*: the materials renamed or folded into another one (old id, new id, view):
        /// </summary>
        public static readonly (string Old, string New, string View)[] Moved = { ("cu-ModularBrick", "mt-Brick", "Surface") };

        /// <summary>
        /// *mt:bordertiles*: the controls of the border of a preset and the column of their value in
        /// a material (No border, 31, is not one of them):
        /// </summary>
        public static readonly (string Key, int Col)[] BorderTiles =
        {
            ("out", 7), ("bco", 12), ("bcv", 13), ("blo", 14), ("blt", 15), ("bso", 16), ("bsc", 17), ("bwo", 18), ("bwt", 19),
            ("bto", 20), ("btr", 21),
        };

        private static readonly Dictionary<string, string> codeGroups = CodeGroups.GroupBy(x => x.Id, StringComparer.Ordinal)
                                                                          .ToDictionary(g => g.Key, g => g.First().Group, StringComparer.Ordinal);

        public static PresetSpec HatchSpec => Presets.HatchPreset;
        public static PresetSpec Spec => Presets.Material;

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialWidths str): the numbers of str divided by commas, each greater
        /// than 0; null when it is empty or one is not:
        /// </summary>
        public static double[] Widths(string str)
        {
            if (str == null || str.Trim(' ') == "") return null;
            var lst = str.Split(',').Select(x => Lisp.Distof(x.Trim(' '))).ToArray();
            return lst.All(v => v is double d && d > 0) ? lst.Select(v => v.Value).ToArray() : null;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialFix row): a row of the hatch presets fixed (64 columns), groupCase
        /// the case of a group of the presets (Remote&gt;&gt;Agl:GroupCase), dimzin DIMZIN (the scale of
        /// a row set for another drawing scale is written with rtos):
        /// </summary>
        public static string[] Fix(string[] row, int dimzin, Func<string, string> groupCase)
        {
            // (a copy: the rows read are shared, never changed)
            var r = new List<string>(row);
            while (r.Count < 12) r.Add("");
            while (r.Count < 64) r.Add(Extra[r.Count - 12]);
            row = r.ToArray();
            row[63] = Lisp.StrCase(row[63]) == "MODEL" ? "Model" : "Drafting";
            if (row[63] == "Model") row[9] = row[10] = "0";
            if (row[60].Contains(':', StringComparison.Ordinal)) row[60] = Assemblies.LayersStr(Assemblies.Layers(row[60]));
            foreach (var (i, keys) in new[] { (51, Ends), (54, Corners), (56, Laps), (57, Joints), (58, HatchModes) })
                row[i] = KeyOf(row[i], keys) ?? Ex(i);
            if (!Num(row[52], v => v >= 0)) row[52] = "";
            if (!Num(row[53], v => v >= -80 && v <= 80)) row[53] = "45";
            if (!Num(row[55], v => v >= 1)) row[55] = "4";
            if (row[61] != "0" && row[61] != "1") row[61] = EndsDefault(row) ? "0" : "1";
            if (row[62] != "0" && row[62] != "1") row[62] = CornersDefault(row) ? "0" : "1";
            foreach (var i in new[] { 43, 45 })
                if (!Num(row[i], v => v >= 0)) row[i] = "";
            if (row[43] == "") row[43] = row[45];
            row[45] = "";
            if (!Assemblies.ScaleP(row[38])) row[38] = "1";
            foreach (var i in new[] { 40, 46 })
                if (Lisp.Distof(row[i]) == null) row[i] = "0";
            row[33] = KeyOf(row[33], Methods) ?? "";
            if (Widths(row[34]) == null) row[34] = "";
            if (Lisp.StrCase(row[35]) == "LEFT" || Lisp.StrCase(row[35]) == "RIGHT") row[35] = "Edge";
            row[35] = KeyOf(row[35], Justify) ?? "Center";
            if (!(Digits4(row[36]) && int.Parse(row[36], CultureInfo.InvariantCulture) is int n && n >= 3 && n <= 1024)) row[36] = "";
            row[1] = groupCase(row[1]);
            foreach (var i in new[] { 3, 7, 8, 15, 48 }) row[i] = Lisp.StrCase(row[i]);
            foreach (var i in new[] { 7, 8 })
                if (Lisp.Wcmatch(Lisp.StrCase(row[i]), NoMaterial)) row[i] = "HATCH";
            foreach (var i in Toggles) row[i] = row[i] == "1" ? "1" : "0";
            if (Assemblies.ScaleP(row[11]) && Lisp.Distof(row[11]) is double sr && sr != 1.0 && row[10] == "1"
                && Assemblies.ScaleP(row[4]))
                row[4] = Lisp.NumP(Lisp.Distof(row[4]).Value / sr, 6, dimzin);
            row[11] = "1";
            if (!Assemblies.ScaleP(row[4])) row[4] = "1";
            row[5] = "";
            foreach (var i in new[] { 13, 15, 17, 19, 21, 23, 25, 27, 29, 42, 48, 50 })
                if (row[i] == "") row[i] = Ex(i);
            return row;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialRowFix row): a row of the materials fixed (10 columns); a default
        /// material of an older file in the group of the presets it had (Section, Elevation), not
        /// a group of the materials, in its default group (its id as written, CodeGroups); its group
        /// as in the groups of the materials (any case), each value of its data a number greater
        /// than 0 (a decimal comma read as a point), else "":
        /// </summary>
        public static string[] RowFix(Bundle b, string[] row)
        {
            // (a copy: the rows read are shared, never changed)
            row = (string[])Csv.Fit(row, 10).Clone();
            string g = Lisp.StrCase(row[1]);
            if ((g == "SECTION" || g == "ELEVATION")
                && !Groups.Of(b, "Material").Any(x => Lisp.StrCase(x) == g)
                && codeGroups.TryGetValue(row[0], out var dg))
                row[1] = dg;
            row[1] = Groups.CaseOf(b, row[1], "Material");
            foreach (var i in new[] { 5, 6, 7, 8, 9 })
            {
                string v = row[i].Replace(',', '.');
                row[i] = Num(v, d => d > 0) ? v : "";
            }

            return row;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:HatchPresetDefs): the default hatch presets fixed; null when the default
        /// file is missing or has none (the defaults of the code, *hp:defaults*):
        /// </summary>
        public static List<string[]> HatchDefs(Bundle b, int dimzin)
        {
            Func<string, string> gc = g => Groups.CaseOf(b, g, null);
            return Presets.DefsOf(b, HatchSpec, r => Fix(r, dimzin, gc), null);
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialRowDefs): the default materials fixed; null as HatchDefs (the
        /// defaults of the code, *mt:defaults*):
        /// </summary>
        public static List<string[]> RowDefs(Bundle b)
        {
            var raw = Presets.DefsOf(b, Spec, null, null);
            return raw?.Select(r => RowFix(b, r)).ToList();
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialOld-p): true when the user copy of the materials file is a file of
        /// DynALisp 1.1 and older (Pattern in column 3 of its header):
        /// </summary>
        public static bool OldP(Bundle b)
        {
            string def = Presets.Default(b, Spec), fle = b.UserFile(def);
            if (string.Equals(fle, def, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(fle)) return false;
            return Lisp.StrCase(Lisp.Nth(b.Head(fle), 3) ?? "") == "PATTERN";
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialBoth): the hatch presets and the materials read, fixed and
        /// cleaned, the defaults missing from the files added (Remote&gt;&gt;Agl:PresetRead); null when
        /// the Lisp reads them (see the header). Kept while none of the files changed:
        /// </summary>
        public static (List<string[]> Hatches, List<string[]> Rows)? Both(Bundle b, int dimzin)
        {
            string stamp = Presets.Stamps(b) + "|" + dimzin;
            if (b.Reads.TryGetValue("Materials", out var o) && o is Kept k && k.Stamp == stamp) return k.Both;
            (List<string[]>, List<string[]>)? res = null;
            var hdefs = HatchDefs(b, dimzin);
            var mdefs = RowDefs(b);
            var rows = Presets.Csv(b, Spec);
            if (!OldP(b) && hdefs != null && mdefs != null)
            {
                Func<string, string> gc = g => Groups.CaseOf(b, g, null);
                res = (Read(HatchSpec, Presets.Csv(b, HatchSpec).Select(r => Fix(r, dimzin, gc)), hdefs),
                       Read(Spec, rows.Select(r => RowFix(b, r)), mdefs));
            }

            b.Reads["Materials"] = new Kept { Stamp = stamp, Both = res };
            return res;
        }

        // (Remote>>Agl:MaterialGetAs id v): the material id (as written) joined to its hatch preset
        // for the view v, among the materials read, else the default ones; null when it no longer
        // exists, or when the Lisp reads the materials:
        public static string[] GetAs(Bundle b, int dimzin, string id, string v)
        {
            var both = Both(b, dimzin);
            if (both == null) return null;
            var m = Presets.Assoc(id, both.Value.Rows) ?? Presets.Assoc(id, RowDefs(b) ?? new List<string[]>());
            return m == null ? null : Shows.JoinAs(m, both.Value.Hatches, v);
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialDefs): the default materials joined to the default hatch presets
        /// (their Cut); null when a default file is missing:
        /// </summary>
        public static List<string[]> Defs(Bundle b, int dimzin)
        {
            var hps = HatchDefs(b, dimzin);
            var rows = RowDefs(b);
            return hps == null || rows == null ? null : rows.Select(m => Shows.Join(m, hps)).ToList();
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialView v grp): the view of a preset, "Cut" or "Surface" (any case,
        /// spaces around); an older preset without it, "Surface" in the group Elevation:
        /// </summary>
        public static string View(string v, string grp)
        {
            v = Lisp.StrCase((v ?? "").Trim(' '));
            if (v == "SURFACE") return "Surface";
            if (v == "CUT") return "Cut";
            return Lisp.StrCase(grp ?? "") == "ELEVATION" ? "Surface" : "Cut";
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialMoved id v): the material and the view of a preset after Moved, the
        /// same when its material still exists:
        /// </summary>
        public static (string Id, string View) MovedOf(Bundle b, int dimzin, string id, string v)
        {
            foreach (var x in Moved)
                if (x.Old == id) return GetAs(b, dimzin, id, "Cut") == null ? (x.New, x.View) : (id, v);
            return (id, v);
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialBorderTiles start): the same controls, their columns those of a
        /// preset whose border starts at start:
        /// </summary>
        public static (string Key, int Col)[] BorderTilesAt(int start) => BorderTiles.Select((x, i) => (x.Key, start + i)).ToArray();

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialBorderPut mat r start nob): the material mat with the border of the
        /// preset r (from its column start; its No border at nob, null: always a border):
        /// </summary>
        public static string[] BorderPut(string[] mat, string[] r, int start, int? nob)
        {
            var res = (string[])mat.Clone();
            for (int i = 0; i < BorderTiles.Length; i++)
                if (BorderTiles[i].Col < res.Length) res[BorderTiles[i].Col] = Lisp.Nth(r, start + i);
            if (res.Length > 31) res[31] = nob is int n ? Lisp.Nth(r, n) : "0";
            return res;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialBorderOf r mat start nob): the preset r with the border of mat:
        /// </summary>
        public static string[] BorderOf(string[] r, string[] mat, int start, int? nob)
        {
            var res = (string[])r.Clone();
            for (int i = 0; i < BorderTiles.Length; i++)
                if (start + i < res.Length) res[start + i] = Lisp.Nth(mat, BorderTiles[i].Col);
            if (nob is int n && n < res.Length) res[n] = Lisp.Nth(mat, 31);
            return res;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialDlgCheck key val): why the value val of the control key of a
        /// preset window (the border, the hatch, the behaviors) is not valid, null when it is:
        /// </summary>
        public static string DlgCheck(string key, string val)
        {
            val ??= "";
            bool Is(Func<double, bool> ok) => Lisp.Distof(val) is double d && ok(d);
            switch (key)
            {
                case "out":
                case "hat":
                    if (val == "") return "The layer key cannot be empty.";
                    break;
                case "simp":
                    if (!Is(d => d > 0)) return "The scale must be a number greater than 0.";
                    break;
                case "bcv":
                case "hcl":
                case "hbg":
                case "hxb":
                    if (PresetTab.ColorParse(val) == null)
                        return "A color is an AutoCAD color number 1-255 or r,g,b (0-255 each), or use the open button beside it.";
                    break;
                case "blt":
                case "hlt":
                    if (val == "") return "The linetype cannot be empty.";
                    break;
                case "bsc":
                case "hsc":
                    if (!Assemblies.ScaleP(val)) return "The linetype scale must be a number greater than 0.";
                    break;
                case "btr":
                case "htr":
                    if (!(val.Length >= 1 && val.Length <= 2 && val.All(c => c >= '0' && c <= '9') && int.Parse(val, CultureInfo.InvariantCulture) <= 90))
                        return "The transparency must be a whole number from 0 to 90.";
                    break;
                case "mwd":
                    if (val != "" && Widths(val) == null)
                        return "Widths must be numbers greater than 0, divided by commas (empty: the last width used).";
                    break;
                case "mfc":
                    if (!Assemblies.ScaleP(val)) return "The width factor must be a number greater than 0.";
                    break;
                case "mgp":
                    if (val != "" && !Is(d => d >= 0)) return "The gap tolerance must be a number, 0 or more (empty: asked when drawn).";
                    break;
                case "mof":
                    if (!Is(d => true)) return "The origin Y offset must be a number (0: on the line).";
                    break;
                case "moa":
                    if (!Is(d => true)) return "The origin X offset must be a number (0: at the start of the segment).";
                    break;
                case "msd":
                    if (val != "" && !(Digits4(val) && int.Parse(val, CultureInfo.InvariantCulture) is int n && n >= 3 && n <= 1024))
                        return "The number of sides must be a whole number from 3 to 1024 (empty: asked when drawn).";
                    break;
                case "ang":
                    if (!Is(d => true)) return "The angle must be a number.";
                    break;
                case "mex":
                    if (val != "" && !Is(d => d >= 0)) return "The extension must be a number, 0 or more (empty: half the width).";
                    break;
                case "mea":
                    if (!Is(d => d >= -80 && d <= 80)) return "The end angle must be a number from -80 to 80 (0: square).";
                    break;
                case "mml":
                    if (!Is(d => d >= 1)) return "The miter limit must be a number, 1 or more (x the width).";
                    break;
            }

            return null;
        }

        private static string Ex(int i) => Extra[i - 12];

        /// <summary>
        /// (car (vl-some ... keys)): the key of keys that is s in any case, null for none:
        /// </summary>
        private static string KeyOf(string s, string[] keys) => keys.FirstOrDefault(k => Lisp.StrCase(k) == Lisp.StrCase(s));

        private static bool Num(string s, Func<double, bool> ok) => Lisp.Distof(s) is double v && ok(v);

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialEndsDefault-p row):
        /// </summary>
        private static bool EndsDefault(string[] row) =>
            Lisp.StrCase(row[51]) == "SQUARE" && row[52] == "" && Lisp.Distof(row[53]) is double v && Math.Abs(v - 45.0) <= 1e-9;

        /// <summary>
        /// (Remote&gt;&gt;Agl:MaterialCornersDefault-p row):
        /// </summary>
        private static bool CornersDefault(string[] row) =>
            Lisp.StrCase(row[54]) == "MITERED" && Lisp.Distof(row[55]) is double v && Math.Abs(v - 4.0) <= 1e-9
            && Lisp.StrCase(row[56]) == "FIRST" && Lisp.StrCase(row[57]) == "INTERRUPTED";

        /// <summary>
        /// (wcmatch s "#,##,###,####"): 1 to 4 digits:
        /// </summary>
        private static bool Digits4(string s) => s.Length >= 1 && s.Length <= 4 && s.All(c => c >= '0' && c <= '9');

        /// <summary>
        /// (Remote&gt;&gt;Agl:PresetRead key defs fix) on rows already fixed:
        /// </summary>
        private static List<string[]> Read(PresetSpec s, IEnumerable<string[]> rows, List<string[]> defs)
        {
            var lst = Presets.Clean(s, rows, defs);
            var ids = new HashSet<string>(lst.Select(r => r[0]), StringComparer.Ordinal);
            foreach (var d in defs) if (!ids.Contains(d[0])) lst.Add(d);
            return lst;
        }

        private sealed class Kept
        {
            public string Stamp;
            public (List<string[]>, List<string[]>)? Both;
        }
    }
}
