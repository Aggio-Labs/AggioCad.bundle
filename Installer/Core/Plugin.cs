// Plugin.cs - AggioCad.Core: the Lisp functions of the core of DynALisp in .NET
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
// The data files of DynALisp (the layer keys, the materials, the hatch presets, the presets,
// the assemblies...) are read here once per session of AutoCAD and kept for every drawing
// (Data\Store.cs), read again only when one changed. Without this plugin, each drawing read and
// divided them again in Lisp. Agl:CsvRead and Agl:CsvHead (Remote\Agl-Sub.lsp)
// call these functions when they are defined, and read the file themselves when they are not:
//
//   (Agl:Data path n)
//     The rows of the CSV file at path, its header excluded, each one cut or padded with "" to
//     n cells trimmed of their spaces, as Agl:CsvRead gives them: ((cell ...) ...);
//     nil when the file does not exist or has no row. Without n, each row as it is.
//
//   (Agl:DataHead path)
//     The names of the header of the file at path, as Agl:CsvHead gives them; nil when
//     the file does not exist or is empty.
//
//   (Agl:DataCols path i ...)
//     The rows of the file as Agl:Data gives them, each with only its cells i ... (counted
//     from 0, "" for a cell it does not have): the 4 columns the startup reads of the 9 of
//     StartupSuite.csv, the names and descriptions left in .NET. nil as Agl:Data.
//
//   (Agl:DataDrop [path])
//     Forgets the file at path (every file without path): its writers call it, so a file
//     written twice in the same instant is read again all the same. T.
//
//   (Agl:AsmDefs contents)
//     The default assemblies of Quick Draw, fixed, as Agl:QuickDrawAsmDefs gives them (the
//     bundle whose Contents folder is contents, *agl:contents): ((id group name ...) ...); nil
//     for none.
//
//   (Agl:AsmRead contents factor dimzin)
//     The assemblies read and fixed, the defaults missing added, their thicknesses in
//     millimetres in the units of the drawing (factor: the drawing units in a millimetre,
//     Agl:QuickDrawAsmFactor; dimzin: DIMZIN, which rtos follows), as
//     Agl:QuickDrawAsmReadAll gives them; nil when the Lisp reads them itself (a layer of an
//     older file made of a Quick Draw preset, see Data\Assemblies.cs) or there are none.
//
//   (Agl:HatchDefs contents dimzin)
//     The default hatch presets fixed, as Remote>>Agl:HatchPresetDefs gives them (dimzin:
//     DIMZIN, which rtos follows); nil when the Lisp reads them itself (the default file
//     missing, see Data\Materials.cs).
//
//   (Agl:MatDefs contents)
//     The default materials fixed, as Remote>>Agl:MaterialRowDefs gives them; nil as
//     Agl:HatchDefs.
//
//   (Agl:MatBoth contents dimzin)
//     The hatch presets and the materials read and fixed, the defaults missing added, as
//     Remote>>Agl:MaterialBoth gives them: (hatch-presets materials); nil when the Lisp reads
//     them itself (a materials file of DynALisp 1.1 to split, see Data\Materials.cs).
//
//   (Agl:AsmPats contents cannoscale measurement insunits lunits luprec dimzin)
//     The patterns of the hatch presets (upper case, SOLID left out) whose units
//     Agl:AsmShows needs, found by the Lisp (Remote>>Agl:MaterialPatUnits); the system
//     variables of the drawing (CANNOSCALEVALUE, MEASUREMENT, INSUNITS, LUNITS, LUPREC,
//     DIMZIN). nil when the Lisp makes what is shown itself (see Data\Shows.cs).
//
//   (Agl:AsmShows contents cannoscale measurement insunits lunits luprec dimzin [pattern units file] ...)
//     What the Quick Draw window shows of each assembly read (Agl:AsmRead, in its order), as
//     Agl:QuickDrawAsmShow gives it: ((id layers width preview description) ...); then, for
//     each pattern of Agl:AsmPats, its units ("Imperial", "Metric", "" when no file defines
//     it) and its file. nil as Agl:AsmPats.
//
//   (Agl:AsmTabPats contents dimzin)
//     The patterns of the materials (upper case, SOLID left out) whose units the Assembly
//     Presets window needs for the previews of its Material list, found by the Lisp
//     (Remote>>Agl:MaterialPatUnits) and given to Agl:AsmWindow (AggioCad.Windows.dll). nil
//     when the Lisp reads the materials (see Data\AsmTab.cs).
//
//   (Agl:PresetTabPats contents dimzin key [found ...])
//     The patterns (upper case, SOLID left out) whose units the Hatch Presets window (key
//     "HatchPreset": those of its Pattern list, made of the patterns found on the support path,
//     found), the Materials window ("Material": those of the hatch presets, for their
//     previews), the Quick Shape window ("QuickShape": those of the materials joined to their
//     Cut and Surface hatch presets, for the previews of its Material list) or the Quick Draw
//     window ("QuickDraw": the same; those of the assemblies are given by Agl:AsmPats) needs,
//     found by the Lisp (Remote>>Agl:MaterialPatUnits) and given to Agl:HatchWindow,
//     Agl:MatWindow, Agl:ShapeWindow or Agl:QuickDrawWindow (AggioCad.Windows.dll). nil when the
//     Lisp reads the materials (see Data\HatchTab.cs, Data\MatTab.cs, Data\ShapeTab.cs,
//     Data\QuickDrawTab.cs).
//
//   (Agl:CatalogTools contents)
//     The ids of the tools of the palettes of the tool catalogs (Data\Catalog.cs: AggioCad,
//     then the user's own layer), each once, in the order of the palettes: the tools whose
//     previews the Lisp makes for the tool palette (Agl-ToolPalette); nil for none.
//
//   (Agl:CatalogRun contents id [size])
//     How the Lisp draws the tool id of the catalogs, or the component id (a cp- id: a
//     component drawn again at another size, Agl:ComponentSize); size: the name of a size of
//     its component, else the size of the tool, else its first:
//       ("component" method preset ((index value) ...) name size component layout): the preset
//         of Quick Draw or Quick Shape (method "QuickDraw" or "QuickShape") whose row gets each
//         value at its index (Catalog.Overrides: the material of the component, the columns
//         of the size), the id of the component, then how its pieces are placed: nil one at a
//         time, else (layout (column . value) ...), ("Row" ("Spacing" . "400") ("Joint" .
//         "10")), ("Ends"), ("Surface") (Catalog.Layouts, Catalog.LayoutValues);
//       ("preset" method preset nil name "" nil nil): the preset as it is;
//       ("command" command nil nil name "" nil nil), ("block" target ...), ("hatch" target ...).
//     nil when the catalogs have no such tool, or its component or method is not found.
//
//   (Agl:CatalogComponents contents)
//     The ids of the components of the catalogs (every layer, those deleted left out): those
//     whose previews the Lisp makes for the Components tab of the Manager; nil for none.
//
//   (Agl:CatalogSizes contents component)
//     The names of the sizes of the component (a cp- id), nil when it has none or is not found.
//
//   (Agl:CatalogProblems contents)
//     What is wrong in the catalogs (Catalog.Problems), for the command line; nil for none.
//
//   (Agl:DataInfo)
//     What the plugin did in this session, for Agl-Diagnostics: (("Files" . n) ("Reads" . n)
//     ("Hits" . n) ("ReadMs" . ms)), the files kept, the reads of a file, the calls given a
//     file kept, the time spent reading.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using AggioCad.Core.Data;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;

[assembly: CommandClass(typeof(AggioCad.Core.Plugin))]

namespace AggioCad.Core
{
    public class Plugin
    {
        /// <summary>
        /// The files read in the encoding of (open file "r") of AutoLISP: the ANSI code page of
        /// Windows (MBCS), the one the Lisp side reads and writes them in (a file with a byte
        /// order mark in that of its mark, Csv.ReadFile):
        /// </summary>
        private static readonly Encoding ansi = Ansi();
        private static readonly Store store = new Store(ansi);

        /// <summary>
        /// The bundles read, by their Contents folder (the witness points the Lisp at others):
        /// </summary>
        private static readonly Dictionary<string, Bundle> bundles = new Dictionary<string, Bundle>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// The bundle of the Contents folder contents, kept for the session (the files it reads
        /// shared by every drawing); also the bundle of the windows of AggioCad.Windows.dll that
        /// read the data (Agl:AsmWindow):
        /// </summary>
        public static Bundle BundleOf(object contents)
        {
            if (!(contents is string c) || c == "") return null;
            if (!bundles.TryGetValue(c, out var b)) bundles[c] = b = new Bundle(c, ",", ansi, store);
            return b;
        }

        [LispFunction("Agl:Data")]
        public ResultBuffer Data(ResultBuffer args)
        {
            var a = Args(args);
            if (a.Count < 1 || !(a[0] is string path)) return null;
            int n = a.Count > 1 ? Int(a[1]) : -1;
            var t = store.Get(path);
            if (t == null || t.Rows.Count == 0) return null;
            var rb = new List<TypedValue>((t.Rows.Count * ((n < 0 ? (t.Header?.Length ?? 0) : n) + 2)) + 2);
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var row in t.Rows)
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                foreach (var cell in n < 0 ? row : Csv.Fit(row, n))
                    rb.Add(new TypedValue((int)LispDataType.Text, cell));
                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }

            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:DataHead")]
        public ResultBuffer DataHead(ResultBuffer args)
        {
            var a = Args(args);
            if (a.Count < 1 || !(a[0] is string path)) return null;
            var t = store.Get(path);
            if (t == null || t.Header == null) return null;
            var rb = new List<TypedValue>(t.Header.Length + 2);
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var cell in t.Header) rb.Add(new TypedValue((int)LispDataType.Text, cell));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:DataCols")]
        public ResultBuffer DataCols(ResultBuffer args)
        {
            var a = Args(args);
            if (a.Count < 2 || !(a[0] is string path)) return null;
            var cols = new List<int>();
            for (int i = 1; i < a.Count; i++) cols.Add(Int(a[i]));
            var t = store.Get(path);
            if (t == null || t.Rows.Count == 0) return null;
            var rb = new List<TypedValue>((t.Rows.Count * (cols.Count + 2)) + 2);
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var row in t.Rows)
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                foreach (var c in cols)
                    rb.Add(new TypedValue((int)LispDataType.Text, c >= 0 && c < row.Length ? row[c] : ""));
                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }

            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:DataDrop")]
        public object DataDrop(ResultBuffer args)
        {
            var a = Args(args);
            store.Drop(a.Count > 0 ? a[0] as string : null);
            return true;
        }

        [LispFunction("Agl:AsmDefs")]
        public ResultBuffer AsmDefs(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            return b == null ? null : Rows(Assemblies.Defs(b));
        }

        [LispFunction("Agl:AsmRead")]
        public ResultBuffer AsmRead(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            if (b == null || a.Count < 3 || !(Real(a[1]) is double f)) return null;
            return Rows(Assemblies.Read(b, f, Int(a[2])));
        }

        [LispFunction("Agl:HatchDefs")]
        public ResultBuffer HatchDefs(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            return b == null || a.Count < 2 ? null : Rows(Materials.HatchDefs(b, Int(a[1])));
        }

        [LispFunction("Agl:MatDefs")]
        public ResultBuffer MatDefs(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            return b == null ? null : Rows(Materials.RowDefs(b));
        }

        [LispFunction("Agl:MatBoth")]
        public ResultBuffer MatBoth(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            var both = b == null || a.Count < 2 ? null : Materials.Both(b, Int(a[1]));
            if (both == null) return null;
            var (hps, mats) = both.Value;
            var rb = new List<TypedValue>(((hps.Count + mats.Count) * 66) + 6);
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            AddRows(rb, hps);
            AddRows(rb, mats);
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:AsmPats")]
        public ResultBuffer AsmPats(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            var u = UnitsOf(a, 1);
            var pats = b == null || u == null ? null : Shows.Patterns(b, u);
            if (pats == null) return null;
            var rb = new List<TypedValue>(pats.Count + 2);
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var p in pats) rb.Add(new TypedValue((int)LispDataType.Text, p));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:AsmTabPats")]
        public ResultBuffer AsmTabPats(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            var pats = b == null || a.Count < 2 ? null : AsmTab.Patterns(b, Int(a[1]));
            if (pats == null) return null;
            var rb = new List<TypedValue>(pats.Count + 2);
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var p in pats) rb.Add(new TypedValue((int)LispDataType.Text, p));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:PresetTabPats")]
        public ResultBuffer PresetTabPats(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            string key = a.Count > 2 ? a[2] as string : null;
            List<string> pats = null;
            if (b != null && a.Count > 1)
            {
                if (key == "HatchPreset") pats = HatchTab.Patterns(b, Int(a[1]), a.Skip(3).OfType<string>());
                else if (key == "Material") pats = MatTab.Patterns(b, Int(a[1]));
                else if (key == "QuickShape") pats = ShapeTab.Patterns(b, Int(a[1]));
                else if (key == "QuickDraw") pats = QuickDrawTab.Patterns(b, Int(a[1]));
            }

            if (pats == null) return null;
            var rb = new List<TypedValue>(pats.Count + 2);
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var p in pats) rb.Add(new TypedValue((int)LispDataType.Text, p));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:AsmShows")]
        public ResultBuffer AsmShows(ResultBuffer args)
        {
            var a = Args(args);
            var b = BundleOf(a.Count > 0 ? a[0] : null);
            var u = UnitsOf(a, 1);
            if (b == null || u == null) return null;
            var pats = new Dictionary<string, (string Units, string File)?>(StringComparer.Ordinal);
            for (int i = 7; i + 2 < a.Count; i += 3)
            {
                string p = a[i] as string, units = a[i + 1] as string, file = a[i + 2] as string;
                if (p != null) pats[p] = string.IsNullOrEmpty(units) ? null : ((string, string)?)(units, file ?? "");
            }

            return Rows(Shows.All(b, u, pats));
        }

        /// <summary>
        /// The catalogs of the bundle b: AggioCad, then the user's own layer (the office
        /// catalogs come with the Library of a later step):
        /// </summary>
        public static Catalog CatalogOf(Bundle b) =>
            b == null ? null : Catalog.Read(b, Catalog.SourcesOf(b, Array.Empty<(string, string)>()));

        [LispFunction("Agl:CatalogTools")]
        public ResultBuffer CatalogTools(ResultBuffer args)
        {
            var a = Args(args);
            var cat = CatalogOf(BundleOf(a.Count > 0 ? a[0] : null));
            if (cat == null) return null;
            var ids = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in cat.Palettes)
                foreach (var t in cat.ToolsOf(p))
                    if (seen.Add(t.Id)) ids.Add(t.Id);
            if (ids.Count == 0) return null;
            var rb = new List<TypedValue> { new TypedValue((int)LispDataType.ListBegin) };
            foreach (var id in ids) rb.Add(new TypedValue((int)LispDataType.Text, id));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:CatalogRun")]
        public ResultBuffer CatalogRun(ResultBuffer args)
        {
            var a = Args(args);
            var cat = CatalogOf(BundleOf(a.Count > 0 ? a[0] : null));
            if (cat == null || a.Count < 2 || !(a[1] is string id)) return null;
            // A component id: drawn as a tool of that component with no size of its own.
            var t = cat.ToolOf(id);
            var comp = t == null ? cat.ComponentOf(id) : null;
            if (comp != null) t = new Tool { Kind = "component", Target = comp.Id, Name = comp.Name };
            if (t == null) return null;
            string kind = t.Kind.ToLowerInvariant(), method = null, preset = null, size = "", cid = null, layout = null;
            List<(int Index, string Value)> over = null;
            List<(string Column, string Value)> lays = null;
            switch (kind)
            {
                case "component":
                    var c = cat.ComponentOf(t.Target);
                    var spec = c == null ? null : Catalog.SpecOf(c.Method);
                    if (spec == null) return null;
                    string want = a.Count > 2 && a[2] is string sz && sz.Length > 0 ? sz : t.Size;
                    var s = c.SizeOf(want) ?? c.SizeOf("");
                    method = Catalog.Methods.First(m => string.Equals(m.Method, c.Method, StringComparison.OrdinalIgnoreCase)).Method;
                    preset = c.Preset;
                    size = s?.Name ?? "";
                    cid = c.Id;
                    over = Catalog.Overrides(spec.Header, c, s);
                    layout = c.Layout.Length > 0 ? c.Layout : null;
                    lays = Catalog.LayoutValues(c, s);
                    break;
                case "preset":
                    var p = Catalog.PresetOf(t);
                    if (p == null) return null;
                    (method, preset) = p.Value;
                    break;
                default:
                    method = t.Target;
                    break;
            }
            var rb = new List<TypedValue> { new TypedValue((int)LispDataType.ListBegin) };
            void Text(string v)
            {
                if (v == null) rb.Add(new TypedValue((int)LispDataType.Nil));
                else rb.Add(new TypedValue((int)LispDataType.Text, v));
            }
            Text(kind);
            Text(method);
            Text(preset);
            if (over == null || over.Count == 0) rb.Add(new TypedValue((int)LispDataType.Nil));
            else
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                foreach (var (i, v) in over)
                {
                    rb.Add(new TypedValue((int)LispDataType.ListBegin));
                    rb.Add(new TypedValue((int)LispDataType.Int32, i));
                    rb.Add(new TypedValue((int)LispDataType.Text, v));
                    rb.Add(new TypedValue((int)LispDataType.ListEnd));
                }
                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }
            Text(t.Name);
            Text(size);
            Text(cid);
            if (layout == null) rb.Add(new TypedValue((int)LispDataType.Nil));
            else
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                Text(layout);
                foreach (var (col, v) in lays)
                {
                    rb.Add(new TypedValue((int)LispDataType.ListBegin));
                    Text(col);
                    Text(v);
                    rb.Add(new TypedValue((int)LispDataType.DottedPair));
                }
                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:CatalogComponents")]
        public ResultBuffer CatalogComponents(ResultBuffer args)
        {
            var a = Args(args);
            var cat = CatalogOf(BundleOf(a.Count > 0 ? a[0] : null));
            if (cat == null || cat.Components.Count == 0) return null;
            var rb = new List<TypedValue> { new TypedValue((int)LispDataType.ListBegin) };
            foreach (var c in cat.Components) rb.Add(new TypedValue((int)LispDataType.Text, c.Id));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:CatalogSizes")]
        public ResultBuffer CatalogSizes(ResultBuffer args)
        {
            var a = Args(args);
            var cat = CatalogOf(BundleOf(a.Count > 0 ? a[0] : null));
            var c = cat == null || a.Count < 2 || !(a[1] is string id) ? null : cat.ComponentOf(id);
            if (c == null || c.Sizes.Count == 0) return null;
            var rb = new List<TypedValue> { new TypedValue((int)LispDataType.ListBegin) };
            foreach (var s in c.Sizes) rb.Add(new TypedValue((int)LispDataType.Text, s.Name));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:CatalogProblems")]
        public ResultBuffer CatalogProblems(ResultBuffer args)
        {
            var a = Args(args);
            var cat = CatalogOf(BundleOf(a.Count > 0 ? a[0] : null));
            if (cat == null || cat.Problems.Count == 0) return null;
            var rb = new List<TypedValue> { new TypedValue((int)LispDataType.ListBegin) };
            foreach (var p in cat.Problems) rb.Add(new TypedValue((int)LispDataType.Text, p));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return Result(rb);
        }

        [LispFunction("Agl:DataInfo")]
        public ResultBuffer DataInfo(ResultBuffer args)
        {
            var rb = new ResultBuffer();
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            Pair(rb, "Files", store.Files);
            Pair(rb, "Reads", store.Reads);
            Pair(rb, "Hits", store.Hits);
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)LispDataType.Text, "ReadMs"));
            rb.Add(new TypedValue((int)LispDataType.Double, Math.Round(store.ReadMs, 1)));
            rb.Add(new TypedValue((int)LispDataType.DottedPair));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return rb;
        }

        [DllImport("kernel32.dll")]
        private static extern int GetACP();

        private static Encoding Ansi()
        {
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                return Encoding.GetEncoding(GetACP());
            }
            catch (System.Exception)
            {
                return Encoding.Latin1;
            }
        }

        /// <summary>
        /// The system variables of the drawing, from the argument i on (see Data\Shows.cs):
        /// </summary>
        private static Units UnitsOf(List<object> a, int i) => a.Count < i + 6 ? null : new Units
        {
            CannoScale = Real(a[i]),
            Measurement = Int(a[i + 1]),
            Insunits = Int(a[i + 2]),
            Lunits = Int(a[i + 3]),
            Luprec = Int(a[i + 4]),
            Dimzin = Int(a[i + 5]),
        };

        /// <summary>
        /// A list of rows as the Lisp gets it, nil for none:
        /// </summary>
        private static ResultBuffer Rows(List<string[]> rows)
        {
            if (rows == null || rows.Count == 0) return null;
            var rb = new List<TypedValue>((rows.Count * 17) + 2);
            AddRows(rb, rows);
            return Result(rb);
        }

        /// <summary>
        /// The rows added to rb as one list (nil for none):
        /// </summary>
        private static void AddRows(List<TypedValue> rb, List<string[]> rows)
        {
            if (rows == null || rows.Count == 0)
            {
                rb.Add(new TypedValue((int)LispDataType.Nil));
                return;
            }

            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            foreach (var row in rows)
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                foreach (var cell in row) rb.Add(new TypedValue((int)LispDataType.Text, cell ?? ""));
                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }

            rb.Add(new TypedValue((int)LispDataType.ListEnd));
        }

        private static void Pair(ResultBuffer rb, string key, int value)
        {
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)LispDataType.Text, key));
            rb.Add(new TypedValue((int)LispDataType.Int32, value));
            rb.Add(new TypedValue((int)LispDataType.DottedPair));
        }

        /// <summary>
        /// The ResultBuffer of the values, made at once from their array, never with an Add for
        /// each value (a chain of resbufs grown one by one): the 735 rows of 9 cells of the
        /// Startup Suite given that way took longer than dividing the file in Lisp:
        /// </summary>
        private static ResultBuffer Result(List<TypedValue> values)
        {
            return new ResultBuffer(values.ToArray());
        }

        /// <summary>
        /// The arguments of a call, the atoms only (a string, a number, null for nil):
        /// </summary>
        private static List<object> Args(ResultBuffer args)
        {
            var res = new List<object>();
            if (args == null) return res;
            foreach (TypedValue tv in args)
                res.Add((LispDataType)tv.TypeCode == LispDataType.Nil ? null : tv.Value);
            return res;
        }

        /// <summary>
        /// The arguments of a call as they are written, a list given as a List&lt;object&gt; (its
        /// atoms a string, a number, null for nil):
        /// </summary>
        private static List<object> Tree(ResultBuffer args)
        {
            var root = new List<object>();
            if (args == null) return root;
            var stack = new Stack<List<object>>();
            var cur = root;
            foreach (TypedValue tv in args)
            {
                switch ((LispDataType)tv.TypeCode)
                {
                    case LispDataType.ListBegin:
                        var l = new List<object>();
                        cur.Add(l);
                        stack.Push(cur);
                        cur = l;
                        break;
                    case LispDataType.ListEnd:
                    case LispDataType.DottedPair:
                        if (stack.Count > 0) cur = stack.Pop();
                        break;
                    case LispDataType.Nil:
                        cur.Add(null);
                        break;
                    default:
                        cur.Add(tv.Value);
                        break;
                }
            }

            return root;
        }

        private static double? Real(object o)
        {
            switch (o)
            {
                case short s: return s;
                case int i: return i;
                case double d: return d;
                default: return null;
            }
        }

        private static int Int(object o)
        {
            switch (o)
            {
                case short s: return s;
                case int i: return i;
                case double d: return (int)d;
                default: return -1;
            }
        }
    }
}
