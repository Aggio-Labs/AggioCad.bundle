// ComponentTab.cs - AggioCad.Core.Data: the components of the catalogs, their tab of the Manager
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
// The Components tab of the Manager (Res\Agl-Components.xaml, shown by AggioCad.Windows.dll with
// Agl:ComponentWindow), AggioCad's Detail Component Manager: the components of the catalogs
// (Catalog.cs, every layer read) as the presets of a preset window (PresetTab: the list, New,
// Copy, Delete, the resets run in the window), each one a row of the window:
//
//    0 Id            cp-..., given once saved
//    1 Group         a group of the materials (MaterialGroups.csv)
//    2 Name
//    3 Preset        the preset it draws, "<Method>:<preset id>" (QuickShape:qs-Stud2x4)
//    4 Material      the material put over the preset ("": that of the preset)
//    5 MasterFormat  its number, optional
//    6 Keywords      found by the search of the tool palette
//    7 Description
//    8 Sizes         its sizes, a row on each line, its columns divided by tabs (the list of
//                    rows of the window, agl:Win.RowsIn): the name of the size, the value of
//                    the column of 9, the other columns it changes ("Col=value;Col=value")
//    9 SizeColumn    the column of the preset its sizes change (Shape, Width...)
//   10 Layout        how its pieces are placed: "" one at a time, Row, Ends, Surface
//                    (Catalog.Layouts)
//   11 the preview of the component (its first size, given by the Lisp: ctx specs), read only
//   12 the catalog it comes from (AggioCad, User), read only
//
// The defaults (Reset) are the components of the layers under the user's own: what the user
// changed is written to the user's layer only (Catalog.PutRow, PutSizes), a component of a
// layer under it put back as it is there by taking its row out (ResetRow), deleted by a row
// Hidden 1 (HideRow), a component of the user's own deleted by taking its row out.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AggioCad.Core.Data
{
    public sealed class ComponentTab : PresetTab
    {
        public const int PresetCol = 3, MaterialCol = 4, SizesCol = 8, SizeColCol = 9, LayoutCol = 10, SpecCol = 11, SourceCol = 12;

        /// <summary>
        /// The columns of a component in the window (the file has Method and Preset apart, and
        /// its sizes in a file of their own: see the top of this file).
        /// </summary>
        public static readonly PresetSpec Spec = new PresetSpec
        {
            Key = "Components", File = Catalog.ComponentFile, Default = "CP-*", Groups = "Material", Title = "Components",
            Header = new[] { "Id", "Group", "Name", "Preset", "Material", "MasterFormat", "Keywords", "Description", "Sizes", "SizeColumn", "Layout" },
        };

        /// <summary>
        /// The controls of the window and their column.
        /// </summary>
        public const string Tiles = "nam:2,grp:1,cpr:3,cmt:4,cmf:5,ckw:6,cds:7,szc:9,clo:10,csr:12";

        /// <summary>
        /// The columns a size may change, offered in the Size column list (with those the
        /// components already change).
        /// </summary>
        public static readonly string[] SizeColumns = { "Shape", "Scale", "Width", "Material", "Spacing", "Joint" };

        /// <summary>
        /// The layouts of the Layout list, and their labels.
        /// </summary>
        public static readonly string[] LayoutLabels = { "One at a time", "Row along a line", "One at each end", "Zones picked" };

        private readonly Dictionary<string, string> _specs;
        private Catalog _cat;

        /// <summary>
        /// What Prep makes: the presets a component may draw ("Method:id", and their labels),
        /// the materials (ids and labels), the size columns.
        /// </summary>
        public List<string> Targets, TargetLabels, MatIds, MatLabels, SizeCols;

        private ComponentTab(Bundle b, Units u, Dictionary<string, string> specs) : base(b, u, null)
        {
            _specs = specs ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        public override PresetSpec Tool => Spec;

        /// <summary>
        /// The folder of the user's own catalog, where what the user changes is written.
        /// </summary>
        public string UserFolder => (_cat ?? Catalog.Read(B, Catalog.SourcesOf(B, Array.Empty<(string, string)>()))).Sources.First(s => s.User).Folder;

        public override string[] NewRow => new[] { "", "", "New component", "QuickShape:qs-Stud2x4", "", "", "", "", "", "Shape", "" };

        protected override string GroupKind => "Material";

        protected override string Title => "Components";

        protected override string Noun => "components";

        protected override string TilesText => Tiles;

        protected override int NCols => Cols;

        /// <summary>
        /// The catalogs read, their components made into rows, the one shown that of id select
        /// (else the one shown last, last, else the first); specs the preview of each component
        /// (its id, the spec of its first size), made by the Lisp.
        /// </summary>
        public static ComponentTab Open(Bundle b, Units u, string select, int? last, string shw, string srt, Dictionary<string, string> specs)
        {
            var t = new ComponentTab(b, u, specs);
            t._cat = Catalog.Read(b, Catalog.SourcesOf(b, Array.Empty<(string, string)>()));
            var below = Catalog.Read(b, t._cat.Sources.Where(s => !s.User).ToList());
            t.Init(t._cat.Components.Select(RowOf).ToList(), below.Components.Select(RowOf).ToList(), select, last, shw, srt);
            return t;
        }

        /// <summary>
        /// A component as a row of the window (the columns of Spec).
        /// </summary>
        public static string[] RowOf(Component c)
        {
            string col = c.Sizes.SelectMany(s => s.Values).Select(v => v.Column).FirstOrDefault()
                         ?? (string.Equals(c.Method, "QuickDraw", StringComparison.OrdinalIgnoreCase) ? "Width" : "Shape");
            var lines = c.Sizes.Select(s => string.Join("\t", new[]
            {
                Clean(s.Name),
                Clean(s[col] ?? ""),
                Clean(string.Join(";", s.Values.Where(v => !string.Equals(v.Column, col, StringComparison.OrdinalIgnoreCase)).Select(v => v.Column + "=" + v.Value))),
            }));
            return new[]
            {
                c.Id, c.Group, c.Name, c.Method + ":" + c.Preset, c.Material, c.MasterFormat, c.Keywords, c.Description,
                string.Join("\n", lines), col, c.Layout,
            };
        }

        /// <summary>
        /// The sizes of a row of the window (its columns 8 and 9).
        /// </summary>
        public static List<ComponentSize> SizesOf(string[] r)
        {
            string col = Lisp.Nth(r, SizeColCol) ?? "";
            var res = new List<ComponentSize>();
            foreach (var line in (Lisp.Nth(r, SizesCol) ?? "").Split('\n'))
            {
                if (line.Trim().Length == 0) continue;
                var c = line.TrimEnd('\r').Split('\t');
                var s = new ComponentSize { Name = c[0].Trim() };
                if (col.Length > 0 && c.Length > 1 && c[1].Trim().Length > 0) s.Values.Add((col, c[1].Trim()));
                if (c.Length > 2)
                {
                    foreach (var p in c[2].Split(';'))
                    {
                        int k = p.IndexOf('=', StringComparison.Ordinal);
                        if (k <= 0) continue;
                        string pc = p.Substring(0, k).Trim();
                        if (!string.Equals(pc, col, StringComparison.OrdinalIgnoreCase)) s.Values.Add((pc, p.Substring(k + 1).Trim()));
                    }
                }

                res.Add(s);
            }

            return res;
        }

        /// <summary>
        /// The method and the preset id of a row ("QuickShape:qs-Stud2x4"), null when it names none.
        /// </summary>
        public static (string Method, string Preset)? TargetOf(string[] r) =>
            Catalog.PresetOf(new Tool { Target = Lisp.Nth(r, PresetCol) ?? "" });

        /// <summary>
        /// The groups, the presets of Quick Shape and Quick Draw a component may draw, the
        /// materials, the columns of the sizes.
        /// </summary>
        public override void Prep()
        {
            PrepGroups();
            Targets = new List<string>();
            TargetLabels = new List<string>();
            void Add(string method, string title, List<string[]> rows)
            {
                foreach (var p in rows ?? new List<string[]>())
                {
                    Targets.Add(method + ":" + p[0]);
                    TargetLabels.Add(title + ": " + Lisp.Nth(p, 2));
                }
            }

            Add("QuickShape", "Quick Shape", ShapeTab.Read(B, U.Dimzin));
            Add("QuickDraw", "Quick Draw", QuickDrawTab.Read(B, U.Dimzin));
            foreach (var r in Lst.Concat(Defs))
            {
                string v = Lisp.Nth(r, PresetCol) ?? "";
                if (v.Length > 0 && !Targets.Contains(v))
                {
                    Targets.Add(v);
                    TargetLabels.Add(v + "   (missing preset)");
                }
            }

            MatIds = new List<string> { "" };
            MatLabels = new List<string> { "Material of the preset" };
            var both = Materials.Both(B, U.Dimzin);
            if (both != null)
            {
                foreach (var m in both.Value.Rows)
                {
                    MatIds.Add(m[0]);
                    MatLabels.Add(Lisp.Nth(m, 1) + ": " + Lisp.Nth(m, 2));
                }
            }

            foreach (var r in Lst)
            {
                string m = Lisp.Nth(r, MaterialCol) ?? "";
                if (m.Length > 0 && !MatIds.Contains(m))
                {
                    MatIds.Add(m);
                    MatLabels.Add(m + "   (missing material)");
                }
            }

            SizeCols = SizeColumns.ToList();
            foreach (var r in Lst.Concat(Defs))
            {
                string c = Lisp.Nth(r, SizeColCol) ?? "";
                if (c.Length > 0 && !SizeCols.Contains(c, StringComparer.OrdinalIgnoreCase)) SizeCols.Add(c);
            }
        }

        /// <summary>
        /// Each component with its preview and the catalog it comes from.
        /// </summary>
        public override List<string[]> Rows(IEnumerable<string[]> lst) =>
            lst.Select(r =>
            {
                var res = new string[Cols + 2];
                for (int i = 0; i < Cols; i++) res[i] = Lisp.Nth(r, i) ?? "";
                res[SpecCol] = _specs.TryGetValue(res[0], out var sp) ? sp : "";
                res[SourceCol] = _cat?.ComponentOf(res[0])?.Source ?? "";
                return res;
            }).ToList();

        /// <summary>
        /// A component is valid when its preset is a preset of Quick Shape or Quick Draw, its
        /// sizes have a name each, never twice, and change columns of that preset.
        /// </summary>
        public override string RowCheck(string[] r)
        {
            var tg = TargetOf(r);
            if (tg == null) return "Pick the preset it draws.";
            var spec = Catalog.SpecOf(tg.Value.Method);
            string layout = Catalog.LayoutOf(Lisp.Nth(r, LayoutCol));
            var lay = Catalog.Layouts.FirstOrDefault(x => string.Equals(x.Layout, layout, StringComparison.OrdinalIgnoreCase));
            if (lay.Layout == null) return "Pick how its pieces are placed.";
            if (lay.Method != null && !string.Equals(lay.Method, tg.Value.Method, StringComparison.OrdinalIgnoreCase))
                return "This layout draws a preset of " + Catalog.SpecOf(lay.Method).Title + ".";
            bool row = string.Equals(layout, "Row", StringComparison.OrdinalIgnoreCase);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in SizesOf(r))
            {
                if (s.Name.Length == 0) return "Each size needs a name.";
                if (!names.Add(s.Name)) return "Two sizes are named " + s.Name + ".";
                foreach (var (col, _) in s.Values)
                {
                    if (row && Catalog.IndexOf(Catalog.LayoutColumns, col) >= 0) continue;
                    if (Catalog.IndexOf(spec.Header, col) < 0 || col.Equals("Id", StringComparison.OrdinalIgnoreCase)
                        || col.Equals("Group", StringComparison.OrdinalIgnoreCase) || col.Equals("Name", StringComparison.OrdinalIgnoreCase))
                        return "A size of a " + spec.Title + " preset cannot change " + col + ".";
                }
            }

            return null;
        }

        /// <summary>
        /// The components changed written to the user's layer (see the top of this file): true
        /// once written, false when a file cannot be, null when nothing changed.
        /// </summary>
        public override bool? Write()
        {
            var ids = new HashSet<string>(Lst.Concat(Lst0).Select(r => Lisp.StrCase(r[0])).Where(x => x.Length > 0), StringComparer.Ordinal);
            Lst = Lst.Select(r =>
            {
                if (r[0] != "") return r;
                string camel = Presets.Camel(Lisp.Nth(r, 2));
                string bas = Catalog.ComponentPrefix + (camel != "" ? camel : "Component"), id = bas;
                int i = 1;
                while (ids.Contains(Lisp.StrCase(id))) id = bas + (++i).ToString(CultureInfo.InvariantCulture);
                ids.Add(Lisp.StrCase(id));
                return Lisp.Subst(r, 0, id);
            }).ToList();
            if (Lst.Count == Lst0.Count && Lst.Zip(Lst0, Same).All(x => x)) return null;

            string folder = UserFolder;
            bool ok = true;
            foreach (var r in Lst)
            {
                var was = Lst0.FirstOrDefault(x => x[0] == r[0]);
                if (was != null && Same(was, r)) continue;
                var def = Defs.FirstOrDefault(x => x[0] == r[0]);
                if (def != null && Same(def, r))
                {
                    ok &= Catalog.ResetRow(B, folder, Catalog.ComponentFile, Catalog.ComponentHeader, r[0]);
                    ok &= Catalog.PutSizes(B, folder, r[0], null);
                    continue;
                }

                var tg = TargetOf(r);
                var cells = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Id"] = r[0], ["Group"] = r[1], ["Name"] = r[2],
                    ["Method"] = tg?.Method ?? "", ["Preset"] = tg?.Preset ?? "",
                    ["Material"] = Lisp.Nth(r, MaterialCol) ?? "", ["MasterFormat"] = Lisp.Nth(r, 5) ?? "",
                    ["Keywords"] = Lisp.Nth(r, 6) ?? "", ["Description"] = Lisp.Nth(r, 7) ?? "",
                    ["Layout"] = Catalog.LayoutOf(Lisp.Nth(r, LayoutCol)), ["Hidden"] = "",
                };
                ok &= Catalog.PutRow(B, folder, Catalog.ComponentFile, Catalog.ComponentHeader, cells);
                ok &= Catalog.PutSizes(B, folder, r[0], SizesOf(r));
            }

            foreach (var r in Lst0.Where(x => x[0] != "" && !Lst.Any(y => y[0] == x[0])))
            {
                if (Defs.Any(x => x[0] == r[0])) ok &= Catalog.HideRow(B, folder, Catalog.ComponentFile, Catalog.ComponentHeader, r[0]);
                else ok &= Catalog.ResetRow(B, folder, Catalog.ComponentFile, Catalog.ComponentHeader, r[0]);
                if (!Defs.Any(x => x[0] == r[0])) ok &= Catalog.PutSizes(B, folder, r[0], null);
            }

            Lst0 = Lst;
            return ok;
        }

        /// <summary>
        /// The lists of the window: the presets, the materials, the size columns; the preview
        /// column and the new size of the list of sizes.
        /// </summary>
        protected override void More(List<WinVal> res)
        {
            res.Add(WinVal.S("pst/spec", SpecCol.ToString(CultureInfo.InvariantCulture)));
            res.Add(WinVal.S("pst/specby", ""));
            res.Add(WinVal.L("cpr/list", TargetLabels));
            res.Add(WinVal.L("cpr/vals", Targets));
            res.Add(WinVal.L("cmt/list", MatLabels));
            res.Add(WinVal.L("cmt/vals", MatIds));
            res.Add(WinVal.L("szc/list", SizeCols));
            res.Add(WinVal.L("clo/list", LayoutLabels));
            res.Add(WinVal.L("clo/vals", Catalog.Layouts.Select(x => x.Layout)));
            res.Add(WinVal.R("szl/new", new[] { new[] { "New size", "", "" } }));
        }

        /// <summary>
        /// A cell of a size: no tab, no new line (they divide the cells and the rows).
        /// </summary>
        private static string Clean(string s) => (s ?? "").Replace("\t", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
    }
}
