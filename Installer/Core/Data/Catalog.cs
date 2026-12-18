// Catalog.cs - AggioCad.Core.Data: the tool catalogs (palettes, tools, components and their sizes)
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
// What the tool palette, the Gallery and the Components and Library tabs of the Manager show:
// AggioCad's own replacement of the Tool Palettes, the Detail Component Manager and the Content
// Browser of AutoCAD Architecture (Conventions\Catalogs.md). A catalog is a folder of CSV files,
// never a database:
//   Catalog.csv       its name, publisher, version, language (one row)
//   Palettes.csv      Id;Group;Name;Order;Tools          the tools of a palette, ids joined by |
//   Tools.csv         Id;Name;Kind;Target;Size;Layer;Scale;Description
//   Components.csv    Id;Group;Name;Method;Preset;Material;MasterFormat;Keywords;Description;Layout
//   Sizes\<id>.csv    Name;<column>...                   the sizes of component <id>
// Its cells are read by the name of their column (any case, any order), never by their place: a
// column added later is read by the code that knows it and kept by the code that does not, and
// a column missing is "".
//
// A component is a preset of a drawing tool (Quick Shape, Quick Draw) with a table of sizes: a
// size is the columns of the preset it changes (the Shape of a stud 2x6, the Width of a board),
// put over the row of the preset when it is drawn (Catalog.Apply). Its Layout says how its pieces
// are placed (Catalog.Layouts): one at a time (""), a row of them along a line (Row: Spacing, the
// distance from one to the next, else their length and Joint, the gap between them, columns of
// its sizes), one at each end of a line (Ends), or a zone picked and filled (Surface, a preset of
// Quick Draw drawn with Pick, in its Surface view).
//
// The catalogs read are layered, the later ones over the earlier ones (Catalog.Read): the catalog
// of AggioCad (Res\Catalogs\AggioCad, read only), the catalogs of the office (a network folder or
// a git repository, in the order the user lists them), then the user's own layer, the copy of the
// AggioCad catalog under User (Bundle.UserPath). A row whose id a later layer has again is
// replaced, whole, by that row; a row of a later layer whose Hidden is 1 hides it. The sizes of a
// component are those of the last layer that has its Sizes file, whole.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace AggioCad.Core.Data
{
    // A catalog folder read as one layer:
    public sealed class CatalogSource
    {
        public string Name;         // shown in the Library ("AggioCad", "Office", "User")
        public string Folder;
        public bool User;           // the user's own layer, the one written to
    }

    // A row of a catalog file, its cells by the name of their column:
    public class CatalogItem
    {
        public string Id = "", Name = "", Group = "";
        public string Source = "";  // the name of the layer it was read from
        public string[] Header = Array.Empty<string>();
        public string[] Row = Array.Empty<string>();

        // The cell of column col (any case), "" when the file has no such column:
        public string this[string col]
        {
            get
            {
                int i = Catalog.IndexOf(Header, col);
                return i >= 0 && i < Row.Length ? Row[i] : "";
            }
        }

        internal virtual void Load()
        {
            Id = this["Id"];
            Name = this["Name"];
            Group = this["Group"];
        }
    }

    public sealed class Palette : CatalogItem
    {
        public int Order;
        public List<string> Tools = new List<string>();

        internal override void Load()
        {
            base.Load();
            Order = int.TryParse(this["Order"], NumberStyles.Integer, CultureInfo.InvariantCulture, out int o) ? o : 0;
            Tools = Catalog.Ids(this["Tools"]);
        }
    }

    public sealed class Tool : CatalogItem
    {
        public string Kind = "", Target = "", Size = "", Layer = "", Scale = "", Description = "";

        internal override void Load()
        {
            base.Load();
            Kind = this["Kind"];
            Target = this["Target"];
            Size = this["Size"];
            Layer = this["Layer"];
            Scale = this["Scale"];
            Description = this["Description"];
        }
    }

    // A size of a component: its name and the columns of the preset it changes:
    public sealed class ComponentSize
    {
        public string Name = "";
        public List<(string Column, string Value)> Values = new List<(string, string)>();

        public string this[string col]
        {
            get
            {
                foreach (var v in Values) if (string.Equals(v.Column, col, StringComparison.OrdinalIgnoreCase)) return v.Value;
                return null;
            }
        }
    }

    public sealed class Component : CatalogItem
    {
        public string Method = "", Preset = "", Material = "", MasterFormat = "", Keywords = "", Description = "", Layout = "";
        public List<ComponentSize> Sizes = new List<ComponentSize>();
        public string SizesSource = "";

        internal override void Load()
        {
            base.Load();
            Method = this["Method"];
            Preset = this["Preset"];
            Material = this["Material"];
            MasterFormat = this["MasterFormat"];
            Keywords = this["Keywords"];
            Description = this["Description"];
            Layout = Catalog.LayoutOf(this["Layout"]);
        }

        // The size named name (any case), the first one when name is empty, null when it has none:
        public ComponentSize SizeOf(string name)
        {
            if (string.IsNullOrEmpty(name)) return Sizes.Count > 0 ? Sizes[0] : null;
            foreach (var s in Sizes) if (string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)) return s;
            return null;
        }
    }

    public sealed class Catalog
    {
        // The files of a catalog:
        public const string CatalogFile = "Catalog.csv", PaletteFile = "Palettes.csv", ToolFile = "Tools.csv",
            ComponentFile = "Components.csv", SizesFolder = "Sizes";

        // The headers AggioCad writes (a file may have more columns, kept):
        public static readonly string[] CatalogHeader = { "Name", "Publisher", "Version", "Language" };
        public static readonly string[] PaletteHeader = { "Id", "Group", "Name", "Order", "Tools", "Hidden" };
        public static readonly string[] ToolHeader = { "Id", "Name", "Kind", "Target", "Size", "Layer", "Scale", "Description", "Hidden" };
        public static readonly string[] ComponentHeader =
            { "Id", "Group", "Name", "Method", "Preset", "Material", "MasterFormat", "Keywords", "Description", "Layout", "Hidden" };

        // How the pieces of a component are placed (its Layout), and the method each one needs:
        //   ""        one piece at a time, as its method draws it
        //   Row       pieces of Quick Shape in a row along a line: one each Spacing, else each
        //             length of the piece plus its Joint (columns of its sizes, not of the preset)
        //   Ends      a piece of Quick Shape at each end of a line, the second one turned back
        //   Surface   a preset of Quick Draw drawn with Pick (a point in each zone), in its
        //             Surface view
        public static readonly (string Layout, string Method)[] Layouts =
        {
            ("", null), ("Row", "QuickShape"), ("Ends", "QuickShape"), ("Surface", "QuickDraw"),
        };

        // The columns of a size that are not columns of the preset: how the pieces of a Row are
        // spaced:
        public static readonly string[] LayoutColumns = { "Spacing", "Joint" };

        // The kinds of tools, what their Target names:
        //   component  a component id (cp-), its Size the size drawn ("" for the first one)
        //   preset     a preset of a drawing tool, <Tool>:<id> ("QuickDraw:qd-Brick")
        //   command    a command line, as typed ("Pst-MaterialAssign")
        //   block      a block of a drawing, <file>|<block>, the file relative to the catalog
        //   hatch      a hatch preset id (hp-)
        public static readonly string[] Kinds = { "component", "preset", "command", "block", "hatch" };

        // The drawing tools a component is drawn with, and the spec of their presets:
        public static readonly (string Method, PresetSpec Spec)[] Methods =
        {
            ("QuickShape", Presets.QuickShape),
            ("QuickDraw", Presets.QuickDraw),
        };

        // The id prefixes: a palette, a tool, a component:
        public const string PalettePrefix = "pl-", ToolPrefix = "tl-", ComponentPrefix = "cp-";

        public List<CatalogSource> Sources = new List<CatalogSource>();
        public List<Palette> Palettes = new List<Palette>();
        public List<Tool> Tools = new List<Tool>();
        public List<Component> Components = new List<Component>();

        // What is wrong with the catalogs read (a tool of a palette that does not exist...), one
        // line each, for Agl-Diagnostics and the Library:
        public List<string> Problems = new List<string>();

        // The folder of the catalog of AggioCad, under Res:
        public static string DefaultFolder(Bundle b) => Path.Combine(b.Res, "Catalogs", "AggioCad");

        // The layers to read: the catalog of AggioCad, the catalogs of the office (name, folder; a
        // folder that does not exist is left out), then the user's layer (its copy under User):
        public static List<CatalogSource> SourcesOf(Bundle b, IEnumerable<(string Name, string Folder)> office)
        {
            string def = DefaultFolder(b);
            var res = new List<CatalogSource> { new CatalogSource { Name = "AggioCad", Folder = def } };
            if (office != null)
                foreach (var (name, folder) in office)
                    if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                        res.Add(new CatalogSource { Name = string.IsNullOrEmpty(name) ? Path.GetFileName(folder.TrimEnd('\\', '/')) : name, Folder = folder });
            res.Add(new CatalogSource { Name = "User", Folder = b.UserPath(def), User = true });
            return res;
        }

        // The catalogs of these layers read and layered (see the top of this file):
        public static Catalog Read(Bundle b, IList<CatalogSource> sources)
        {
            var cat = new Catalog { Sources = sources.ToList() };
            var palettes = new Layered<Palette>();
            var tools = new Layered<Tool>();
            var comps = new Layered<Component>();
            var sizes = new Dictionary<string, (List<ComponentSize> Rows, string Source)>(StringComparer.OrdinalIgnoreCase);
            foreach (var src in sources)
            {
                if (string.IsNullOrEmpty(src.Folder) || !Directory.Exists(src.Folder)) continue;
                cat.Layer(b, src, PaletteFile, palettes);
                cat.Layer(b, src, ToolFile, tools);
                cat.Layer(b, src, ComponentFile, comps);
                string dir = Path.Combine(src.Folder, SizesFolder);
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir, "*.csv").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
                {
                    var t = b.Read(f);
                    if (t?.Header == null) continue;
                    sizes[Path.GetFileNameWithoutExtension(f)] = (SizesOf(t), src.Name);
                }
            }
            cat.Palettes = palettes.Items().OrderBy(p => p.Order).ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
            cat.Tools = tools.Items();
            cat.Components = comps.Items();
            foreach (var c in cat.Components)
                if (sizes.TryGetValue(c.Id, out var s)) { c.Sizes = s.Rows; c.SizesSource = s.Source; }
            cat.Check();
            return cat;
        }

        // The sizes of a Sizes file: its first column the name of the size, each other column one
        // of the preset; an empty cell changes nothing:
        static List<ComponentSize> SizesOf(Table t)
        {
            var res = new List<ComponentSize>();
            foreach (var r in t.Rows)
            {
                if (r.Length == 0 || r[0].Length == 0) continue;
                var s = new ComponentSize { Name = r[0] };
                for (int i = 1; i < t.Header.Length && i < r.Length; i++)
                    if (r[i].Length > 0 && t.Header[i].Length > 0) s.Values.Add((t.Header[i], r[i]));
                res.Add(s);
            }
            return res;
        }

        // The rows of a file of one layer laid over those read before:
        void Layer<T>(Bundle b, CatalogSource src, string file, Layered<T> into) where T : CatalogItem, new()
        {
            var t = b.Read(Path.Combine(src.Folder, file));
            if (t?.Header == null) return;
            if (IndexOf(t.Header, "Id") < 0)
            {
                Problems.Add($"{src.Name}: {file} has no Id column.");
                return;
            }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in t.Rows)
            {
                var item = new T { Header = t.Header, Row = r, Source = src.Name };
                item.Load();
                if (item.Id.Length == 0) continue;
                if (!seen.Add(item.Id))
                {
                    Problems.Add($"{src.Name}: {file} has the id {item.Id} twice; the first row is kept.");
                    continue;
                }
                if (item["Hidden"] == "1") into.Hide(item.Id);
                else into.Put(item);
            }
        }

        // The items of the layers, in the order they were first read (a row replaced keeps the
        // place of the one it replaces):
        sealed class Layered<T> where T : CatalogItem
        {
            readonly List<string> order = new List<string>();
            readonly Dictionary<string, T> items = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);

            public void Put(T item)
            {
                if (!items.ContainsKey(item.Id) && !order.Contains(item.Id, StringComparer.OrdinalIgnoreCase)) order.Add(item.Id);
                items[item.Id] = item;
            }

            public void Hide(string id) => items.Remove(id);

            public List<T> Items() => order.Where(items.ContainsKey).Select(id => items[id]).ToList();
        }

        // What refers to something that does not exist, said once each:
        void Check()
        {
            foreach (var p in Palettes)
                foreach (var id in p.Tools)
                    if (ToolOf(id) == null) Problems.Add($"Palette {p.Name}: the tool {id} does not exist.");
            foreach (var t in Tools)
            {
                if (!Kinds.Contains(t.Kind, StringComparer.OrdinalIgnoreCase))
                {
                    Problems.Add($"Tool {t.Name}: the kind {t.Kind} is not one of {string.Join(", ", Kinds)}.");
                    continue;
                }
                if (t.Target.Length == 0) Problems.Add($"Tool {t.Name}: it has no target.");
                else if (Is(t.Kind, "component"))
                {
                    var c = ComponentOf(t.Target);
                    if (c == null) Problems.Add($"Tool {t.Name}: the component {t.Target} does not exist.");
                    else if (t.Size.Length > 0 && c.SizeOf(t.Size) == null)
                        Problems.Add($"Tool {t.Name}: the component {c.Name} has no size {t.Size}.");
                }
                else if (Is(t.Kind, "preset") && SpecOf(t.Target.Split(':')[0]) == null)
                    Problems.Add($"Tool {t.Name}: {t.Target} is not <Tool>:<preset id> of a drawing tool.");
            }
            foreach (var c in Components)
            {
                var spec = SpecOf(c.Method);
                if (spec == null)
                {
                    Problems.Add($"Component {c.Name}: the method {c.Method} is not one of {string.Join(", ", Methods.Select(m => m.Method))}.");
                    continue;
                }
                if (c.Preset.Length == 0) Problems.Add($"Component {c.Name}: it has no preset.");
                var lay = Layouts.FirstOrDefault(x => Is(x.Layout, c.Layout));
                if (lay.Layout == null)
                    Problems.Add($"Component {c.Name}: the layout {c.Layout} is not one of Row, Ends, Surface.");
                else if (lay.Method != null && !Is(lay.Method, c.Method))
                    Problems.Add($"Component {c.Name}: the layout {c.Layout} draws a preset of {lay.Method}, not of {c.Method}.");
                foreach (var s in c.Sizes)
                    foreach (var (col, _) in s.Values)
                        if ((IndexOf(spec.Header, col) < 0 || IndexOf(Fixed, col) >= 0) && !(Is(c.Layout, "Row") && IndexOf(LayoutColumns, col) >= 0))
                            Problems.Add($"Component {c.Name}: its size {s.Name} changes {col}, not a column of a {spec.Title} preset it can change.");
            }
        }

        // The columns of a preset a size never changes: what names it:
        static readonly string[] Fixed = { "Id", "Group", "Name" };

        static bool Is(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        // A layout as it is spelled in Layouts (any case; "" for none, kept as written when it is
        // not one, so Problems says it):
        public static string LayoutOf(string layout)
        {
            layout = (layout ?? "").Trim();
            foreach (var l in Layouts) if (Is(l.Layout, layout)) return l.Layout;
            return layout;
        }

        // The values of the layout of a component at a size, (column value) each: Spacing and
        // Joint of a Row; none for another layout:
        public static List<(string Column, string Value)> LayoutValues(Component c, ComponentSize size)
        {
            var res = new List<(string, string)>();
            if (c == null || !Is(c.Layout, "Row") || size == null) return res;
            foreach (var col in LayoutColumns)
                if (size[col] is string v && v.Trim().Length > 0) res.Add((col, v.Trim()));
            return res;
        }

        // The spec of the presets of a method ("QuickShape"), null when it is not one:
        public static PresetSpec SpecOf(string method)
        {
            foreach (var m in Methods) if (Is(m.Method, method)) return m.Spec;
            return null;
        }

        public Palette PaletteOf(string id) => Palettes.FirstOrDefault(p => Is(p.Id, id));
        public Tool ToolOf(string id) => Tools.FirstOrDefault(t => Is(t.Id, id));
        public Component ComponentOf(string id) => Components.FirstOrDefault(c => Is(c.Id, id));

        // The tools of a palette, in its order, those that do not exist left out:
        public List<Tool> ToolsOf(Palette p) => p.Tools.Select(ToolOf).Where(t => t != null).ToList();

        // The tools whose name, description, or component (its name, group, keywords, MasterFormat
        // number) holds every word of text (any case); every tool when text is empty:
        public List<Tool> Find(string text)
        {
            var words = (text ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return Tools.ToList();
            return Tools.Where(t =>
            {
                string all = t.Name + " " + t.Description;
                if (Is(t.Kind, "component") && ComponentOf(t.Target) is Component c)
                    all += " " + c.Name + " " + c.Group + " " + c.Keywords + " " + c.MasterFormat + " " + c.Description;
                return words.All(w => all.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
            }).ToList();
        }

        // The row of a preset (its header, as its spec) with a size put over it: each column the
        // size changes, and the material of the component when it names one. The row given is
        // never changed (a row of the presets read may be shared):
        public static string[] Apply(string[] header, string[] row, Component c, ComponentSize size)
        {
            var res = (string[])row.Clone();
            foreach (var (i, val) in Overrides(header, c, size)) if (i < res.Length) res[i] = val;
            return res;
        }

        // What a size puts over the row of a preset (its header, as its spec), as Apply: the
        // index of each column it changes and its value, the material of the component first
        // when it names one (a size may change it again). The Lisp draws a component that way
        // (Agl:CatalogRun of AggioCad.Core.dll), on the preset it reads itself:
        public static List<(int Index, string Value)> Overrides(string[] header, Component c, ComponentSize size)
        {
            var res = new List<(int, string)>();
            void Put(string col, string val)
            {
                int i = IndexOf(header, col);
                if (i < 0 || IndexOf(Fixed, col) >= 0) return;
                res.RemoveAll(x => x.Item1 == i);
                res.Add((i, val ?? ""));
            }
            if (c != null && c.Material.Length > 0) Put("Material", c.Material);
            if (c != null && Is(c.Layout, "Surface"))
            {
                Put("Method", "Pick");
                Put("View", "Surface");
            }
            if (size != null) foreach (var (col, val) in size.Values) Put(col, val);
            return res;
        }

        // The method and the preset of a tool of kind preset (its target "<Tool>:<preset id>",
        // QuickDraw:qd-Concrete); null when its target is not one:
        public static (string Method, string Preset)? PresetOf(Tool t)
        {
            if (t == null) return null;
            int k = t.Target.IndexOf(':', StringComparison.Ordinal);
            if (k <= 0 || k == t.Target.Length - 1) return null;
            string m = t.Target.Substring(0, k).Trim(), id = t.Target.Substring(k + 1).Trim();
            if (SpecOf(m) == null || id.Length == 0) return null;
            return (Methods.First(x => Is(x.Method, m)).Method, id);
        }

        // The ids of a list joined by | (or ,), spaces trimmed, empty ones left out:
        public static List<string> Ids(string cell) =>
            (cell ?? "").Split('|', ',').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

        // The index of column col in header (any case), -1 when it has none:
        public static int IndexOf(string[] header, string col)
        {
            if (header == null) return -1;
            for (int i = 0; i < header.Length; i++) if (Is(header[i], col)) return i;
            return -1;
        }

        // ---- Writing the user's layer -------------------------------------------------------

        // The row of item put in the file of the user's layer (folder of the layer, file name,
        // the header AggioCad writes): replacing the row of the same id, else added; the columns
        // of the file AggioCad does not know kept. True once written:
        public static bool PutRow(Bundle b, string folder, string file, string[] header, IDictionary<string, string> cells)
        {
            if (!cells.TryGetValue("Id", out var id) || string.IsNullOrEmpty(id)) return false;
            var (head, rows) = UserRows(b, folder, file, header);
            var row = new string[head.Length];
            int at = rows.FindIndex(r => Is(r.ElementAtOrDefault(0), id));
            for (int i = 0; i < head.Length; i++)
                row[i] = cells.TryGetValue(head[i], out var v) ? v ?? "" : at >= 0 && i < rows[at].Length ? rows[at][i] : "";
            if (at >= 0) rows[at] = row; else rows.Add(row);
            return WriteRows(b, folder, file, head, rows);
        }

        // The row of id hidden in the user's layer: a row Hidden 1 (the item of an earlier layer
        // no longer shown). True once written:
        public static bool HideRow(Bundle b, string folder, string file, string[] header, string id) =>
            PutRow(b, folder, file, header, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Id"] = id, ["Hidden"] = "1" });

        // The row of id taken out of the user's layer: the item of an earlier layer shown again as
        // it is there (reset), an item of the user's own deleted. True once written, or when it
        // had no such row:
        public static bool ResetRow(Bundle b, string folder, string file, string[] header, string id)
        {
            var (head, rows) = UserRows(b, folder, file, header);
            if (rows.RemoveAll(r => Is(r.ElementAtOrDefault(0), id)) == 0) return true;
            return WriteRows(b, folder, file, head, rows);
        }

        // The sizes of component id written to the user's layer (null or none: its file taken out,
        // the sizes of an earlier layer read again). True once written:
        public static bool PutSizes(Bundle b, string folder, string id, IList<ComponentSize> sizes)
        {
            string path = Path.Combine(folder, SizesFolder, id + ".csv");
            if (sizes == null || sizes.Count == 0)
            {
                try { if (File.Exists(path)) File.Delete(path); }
                catch (IOException) { return false; }
                catch (UnauthorizedAccessException) { return false; }
                b.Store.Drop(path);
                return true;
            }
            var cols = new List<string>();
            foreach (var s in sizes)
                foreach (var (col, _) in s.Values)
                    if (!cols.Contains(col, StringComparer.OrdinalIgnoreCase)) cols.Add(col);
            var rows = new List<IList<string>> { new[] { "Name" }.Concat(cols).ToArray() };
            foreach (var s in sizes) rows.Add(new[] { s.Name }.Concat(cols.Select(c => s[c] ?? "")).ToArray());
            if (!MakeFolder(Path.GetDirectoryName(path))) return false;
            return b.Write(rows, path);
        }

        // The rows of a file of the user's layer, the Id column first; its header that of AggioCad
        // with the columns of the file it does not know after it:
        static (string[] Head, List<string[]> Rows) UserRows(Bundle b, string folder, string file, string[] header)
        {
            var t = b.Read(Path.Combine(folder, file));
            var head = header.ToList();
            if (t?.Header != null)
                foreach (var h in t.Header)
                    if (h.Length > 0 && !head.Contains(h, StringComparer.OrdinalIgnoreCase)) head.Add(h);
            var rows = new List<string[]>();
            if (t?.Header != null)
                foreach (var r in t.Rows)
                {
                    var row = new string[head.Count];
                    for (int i = 0; i < head.Count; i++)
                    {
                        int j = IndexOf(t.Header, head[i]);
                        row[i] = j >= 0 && j < r.Length ? r[j] : "";
                    }
                    rows.Add(row);
                }
            return (head.ToArray(), rows);
        }

        static bool WriteRows(Bundle b, string folder, string file, string[] head, List<string[]> rows)
        {
            if (!MakeFolder(folder)) return false;
            var all = new List<IList<string>> { head };
            all.AddRange(rows);
            return b.Write(all, Path.Combine(folder, file));
        }

        static bool MakeFolder(string dir)
        {
            try { Directory.CreateDirectory(dir); return true; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
