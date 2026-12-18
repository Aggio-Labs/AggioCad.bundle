// CatalogTests.cs - the tests of the tool catalogs (Installer\Core\Data\Catalog.cs)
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
// The catalogs have no Lisp side: the tests check the layers, the sizes, what is reported, the
// writes to the user's layer, and the catalog of AggioCad itself against the presets it names.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AggioCad.Core.Data;
using Xunit;

namespace AggioCad.Core.Tests
{
    public class CatalogTests
    {
        static string C(string file) => Path.Combine("Catalogs", "AggioCad", file);

        static string Lines(params string[] lines) => string.Join("\n", lines) + "\n";

        // A temporary bundle with a small catalog of AggioCad:
        static TempBundle Sample()
        {
            var t = new TempBundle(";");
            t.Default(C("Components.csv"), Lines(
                "Id;Group;Name;Method;Preset;Material;MasterFormat;Keywords;Description",
                "cp-Stud;Wood;Wood Stud;QuickShape;qs-Stud2x4;;06 11 00;framing,lumber;Stud in section.",
                "cp-Board;Insulation;Board;QuickDraw;qd-RigidInsulation;mt-Xps;07 21 13;xps;"));
            t.Default(C(Path.Combine("Sizes", "cp-Stud.csv")), Lines("Name;Shape", "2x4;Shapes|Stud-2x4", "2x6;Shapes|Stud-2x6"));
            t.Default(C(Path.Combine("Sizes", "cp-Board.csv")), Lines("Name;Width;Justify", "25 mm;25;", "50 mm;50;Edge"));
            t.Default(C("Tools.csv"), Lines(
                "Id;Name;Kind;Target;Size;Layer;Scale;Description",
                "tl-Stud;Stud;component;cp-Stud;2x6;;;",
                "tl-Board;Board;component;cp-Board;;;;",
                "tl-Concrete;Concrete;preset;QuickDraw:qd-Concrete;;;;",
                "tl-Assign;Assign Material;command;Pst-MaterialAssign;;;;Gives a material."));
            t.Default(C("Palettes.csv"), Lines(
                "Id;Group;Name;Order;Tools",
                "pl-Two;Details;Envelope;2;tl-Board|tl-Concrete",
                "pl-One;Details;Framing;1;tl-Stud | tl-Assign"));
            return t;
        }

        static Catalog Read(TempBundle t, params (string, string)[] office) =>
            Catalog.Read(t.Bundle, Catalog.SourcesOf(t.Bundle, office));

        [Fact]
        public void TheDefaultCatalogIsRead()
        {
            using var t = Sample();
            var cat = Read(t);
            Assert.Empty(cat.Problems);
            Assert.Equal(new[] { "pl-One", "pl-Two" }, cat.Palettes.Select(p => p.Id));
            Assert.Equal(new[] { "tl-Stud", "tl-Assign" }, cat.ToolsOf(cat.Palettes[0]).Select(x => x.Id));
            var stud = cat.ComponentOf("CP-STUD");
            Assert.Equal("Wood Stud", stud.Name);
            Assert.Equal("06 11 00", stud.MasterFormat);
            Assert.Equal("AggioCad", stud.Source);
            Assert.Equal(new[] { "2x4", "2x6" }, stud.Sizes.Select(s => s.Name));
            Assert.Equal("Shapes|Stud-2x6", stud.SizeOf("2X6")["shape"]);
            Assert.Equal("2x4", stud.SizeOf("").Name);
            Assert.Null(stud.SizeOf("2x10"));
            // An empty cell of a size changes nothing:
            var board = cat.ComponentOf("cp-Board");
            Assert.Null(board.SizeOf("25 mm")["Justify"]);
            Assert.Equal("Edge", board.SizeOf("50 mm")["Justify"]);
        }

        [Fact]
        public void ColumnsAreReadByNameInAnyOrder()
        {
            using var t = Sample();
            t.Default(C("Tools.csv"), Lines(
                "Target;Kind;Id;Extra;Name",
                "cp-Stud;component;tl-Stud;x;Stud"));
            var cat = Read(t);
            var tool = cat.ToolOf("tl-Stud");
            Assert.Equal("cp-Stud", tool.Target);
            Assert.Equal("Stud", tool.Name);
            Assert.Equal("x", tool["extra"]);
            Assert.Equal("", tool["Size"]);
        }

        [Fact]
        public void LaterLayersReplaceHideAndAdd()
        {
            using var t = Sample();
            var office = Path.Combine(t.Root, "Office");
            Directory.CreateDirectory(Path.Combine(office, "Sizes"));
            File.WriteAllText(Path.Combine(office, "Tools.csv"), Lines(
                "Id;Name;Kind;Target",
                "tl-Concrete;Office Concrete;preset;QuickDraw:qd-Concrete",
                "tl-Steel;Steel;preset;QuickDraw:qd-Steel"));
            File.WriteAllText(Path.Combine(office, "Sizes", "cp-Stud.csv"), Lines("Name;Shape", "2x10;Wood|Stud-2x10"));
            t.User(C("Tools.csv"), Lines(
                "Id;Name;Kind;Target;Hidden",
                "tl-Assign;;;;1",
                "tl-Mine;Mine;command;LINE;"));
            var cat = Read(t, ("Office", office));
            Assert.Equal(new[] { "AggioCad", "Office", "User" }, cat.Sources.Select(s => s.Name));
            // Replaced in place, hidden, added after:
            Assert.Equal(new[] { "tl-Stud", "tl-Board", "tl-Concrete", "tl-Steel", "tl-Mine" }, cat.Tools.Select(x => x.Id));
            Assert.Equal("Office Concrete", cat.ToolOf("tl-Concrete").Name);
            Assert.Equal("Office", cat.ToolOf("tl-Concrete").Source);
            Assert.Equal("User", cat.ToolOf("tl-Mine").Source);
            // The sizes of the last layer that has them, whole:
            var stud = cat.ComponentOf("cp-Stud");
            Assert.Equal(new[] { "2x10" }, stud.Sizes.Select(s => s.Name));
            Assert.Equal("Office", stud.SizesSource);
            // The tool hidden is reported in the palette that names it, and the size of a tool
            // its component no longer has:
            Assert.Contains("Palette Framing: the tool tl-Assign does not exist.", cat.Problems);
            Assert.Contains("Tool Stud: the component Wood Stud has no size 2x6.", cat.Problems);
        }

        [Fact]
        public void AMissingOfficeFolderIsLeftOut()
        {
            using var t = Sample();
            var src = Catalog.SourcesOf(t.Bundle, new[] { ("Gone", Path.Combine(t.Root, "Nowhere")) });
            Assert.Equal(new[] { "AggioCad", "User" }, src.Select(s => s.Name));
            Assert.True(src[1].User);
        }

        [Fact]
        public void ProblemsAreReported()
        {
            using var t = Sample();
            t.Default(C("Components.csv"), Lines(
                "Id;Group;Name;Method;Preset",
                "cp-Stud;Wood;Wood Stud;QuickShape;qs-Stud2x4",
                "cp-Stud;Wood;Again;QuickShape;qs-Stud2x4",
                "cp-Odd;Wood;Odd;Sketch;x",
                "cp-Board;Insulation;Board;QuickDraw;"));
            t.Default(C(Path.Combine("Sizes", "cp-Stud.csv")), Lines("Name;Shape;Name2;Id", "2x4;s;;cp-X"));
            t.Default(C("Tools.csv"), Lines(
                "Id;Name;Kind;Target;Size",
                "tl-A;A;stamp;x;",
                "tl-B;B;component;cp-Gone;",
                "tl-C;C;preset;Nothing:qd-X;",
                "tl-D;D;command;;"));
            var cat = Read(t);
            Assert.Equal("Wood Stud", cat.ComponentOf("cp-Stud").Name);
            Assert.Contains("AggioCad: Components.csv has the id cp-Stud twice; the first row is kept.", cat.Problems);
            Assert.Contains("Component Odd: the method Sketch is not one of QuickShape, QuickDraw.", cat.Problems);
            Assert.Contains("Component Board: it has no preset.", cat.Problems);
            Assert.Contains("Component Wood Stud: its size 2x4 changes Id, not a column of a Quick Shape preset it can change.", cat.Problems);
            Assert.Contains("Tool A: the kind stamp is not one of component, preset, command, block, hatch.", cat.Problems);
            Assert.Contains("Tool B: the component cp-Gone does not exist.", cat.Problems);
            Assert.Contains("Tool C: Nothing:qd-X is not <Tool>:<preset id> of a drawing tool.", cat.Problems);
            Assert.Contains("Tool D: it has no target.", cat.Problems);
            Assert.Contains("Palette Envelope: the tool tl-Board does not exist.", cat.Problems);
        }

        [Fact]
        public void FindLooksInTheToolAndItsComponent()
        {
            using var t = Sample();
            var cat = Read(t);
            Assert.Equal(new[] { "tl-Stud" }, cat.Find("LUMBER").Select(x => x.Id));
            Assert.Equal(new[] { "tl-Board" }, cat.Find("07 21").Select(x => x.Id));
            Assert.Equal(new[] { "tl-Assign" }, cat.Find("assign material").Select(x => x.Id));
            Assert.Empty(cat.Find("stud xps"));
            Assert.Equal(4, cat.Find("  ").Count);
        }

        [Fact]
        public void ApplyPutsTheSizeAndMaterialOverThePreset()
        {
            using var t = Sample();
            var cat = Read(t);
            var h = Presets.QuickDraw.Header;
            var row = new string[h.Length];
            for (int i = 0; i < row.Length; i++) row[i] = "v" + i;
            var c = cat.ComponentOf("cp-Board");
            var res = Catalog.Apply(h, row, c, c.SizeOf("50 mm"));
            Assert.Equal("50", res[Catalog.IndexOf(h, "Width")]);
            Assert.Equal("Edge", res[Catalog.IndexOf(h, "Justify")]);
            Assert.Equal("mt-Xps", res[Catalog.IndexOf(h, "Material")]);
            Assert.Equal("v0", res[0]);
            // The row given is left as it was:
            Assert.Equal("v" + Catalog.IndexOf(h, "Width"), row[Catalog.IndexOf(h, "Width")]);
            // A size never renames the preset:
            var s = new ComponentSize { Name = "x", Values = { ("Name", "Other"), ("Id", "qd-Other") } };
            res = Catalog.Apply(h, row, null, s);
            Assert.Equal(row, res);
        }

        [Fact]
        public void OverridesGiveTheColumnsTheLispPutsOverThePreset()
        {
            using var t = Sample();
            var cat = Read(t);
            var h = Presets.QuickDraw.Header;
            var c = cat.ComponentOf("cp-Board");
            var o = Catalog.Overrides(h, c, c.SizeOf("50 mm"));
            Assert.Equal(new[] { (3, "mt-Xps"), (Catalog.IndexOf(h, "Width"), "50"), (Catalog.IndexOf(h, "Justify"), "Edge") }, o);
            // Without material nor size, nothing:
            Assert.Empty(Catalog.Overrides(h, cat.ComponentOf("cp-Stud"), null));
            // A size that changes the material wins over the component:
            var s = new ComponentSize { Name = "x", Values = { ("Material", "mt-Eps"), ("Group", "Other") } };
            Assert.Equal(new[] { (3, "mt-Eps") }, Catalog.Overrides(h, c, s));
        }

        [Fact]
        public void PresetOfReadsTheTargetOfAPresetTool()
        {
            using var t = Sample();
            var cat = Read(t);
            Assert.Equal(("QuickDraw", "qd-Concrete"), Catalog.PresetOf(cat.ToolOf("tl-Concrete")));
            Assert.Equal(("QuickShape", "qs-X"), Catalog.PresetOf(new Tool { Kind = "preset", Target = "quickshape: qs-X" }));
            Assert.Null(Catalog.PresetOf(new Tool { Kind = "preset", Target = "Other:qd-X" }));
            Assert.Null(Catalog.PresetOf(new Tool { Kind = "preset", Target = "QuickDraw:" }));
            Assert.Null(Catalog.PresetOf(null));
        }

        [Fact]
        public void TheUserLayerIsWrittenAndReset()
        {
            using var t = Sample();
            var folder = Catalog.SourcesOf(t.Bundle, null).Last().Folder;
            Assert.Equal(Path.Combine(t.Bundle.User, "Resources", "Res", "Catalogs", "AggioCad"), folder);
            // A tool changed: its row in the user's layer, read over the default:
            Assert.True(Catalog.PutRow(t.Bundle, folder, Catalog.ToolFile, Catalog.ToolHeader,
                new Dictionary<string, string> { ["Id"] = "tl-Stud", ["Name"] = "My Stud", ["Kind"] = "component", ["Target"] = "cp-Stud", ["Size"] = "2x4" }));
            var cat = Read(t);
            Assert.Equal("My Stud", cat.ToolOf("tl-Stud").Name);
            Assert.Equal("User", cat.ToolOf("tl-Stud").Source);
            // A cell not given keeps its value in the user's layer, a column it does not know too:
            File.WriteAllText(Path.Combine(folder, Catalog.ToolFile), Lines(
                "Id;Name;Kind;Target;Size;Extra", "tl-Stud;My Stud;component;cp-Stud;2x4;keep"));
            t.Bundle.Store.Drop(null);
            Assert.True(Catalog.PutRow(t.Bundle, folder, Catalog.ToolFile, Catalog.ToolHeader,
                new Dictionary<string, string> { ["Id"] = "tl-Stud", ["Size"] = "2x6" }));
            var text = File.ReadAllText(Path.Combine(folder, Catalog.ToolFile));
            Assert.Equal(Lines(
                "Id;Name;Kind;Target;Size;Layer;Scale;Description;Hidden;Extra",
                "tl-Stud;My Stud;component;cp-Stud;2x6;;;;;keep").Replace("\n", "\r\n", StringComparison.Ordinal), text);
            // Hidden, then reset to the default:
            Assert.True(Catalog.HideRow(t.Bundle, folder, Catalog.ToolFile, Catalog.ToolHeader, "tl-Concrete"));
            cat = Read(t);
            Assert.Null(cat.ToolOf("tl-Concrete"));
            Assert.True(Catalog.ResetRow(t.Bundle, folder, Catalog.ToolFile, Catalog.ToolHeader, "tl-Concrete"));
            Assert.True(Catalog.ResetRow(t.Bundle, folder, Catalog.ToolFile, Catalog.ToolHeader, "tl-Stud"));
            Assert.True(Catalog.ResetRow(t.Bundle, folder, Catalog.ToolFile, Catalog.ToolHeader, "tl-None"));
            cat = Read(t);
            Assert.Equal("Concrete", cat.ToolOf("tl-Concrete").Name);
            Assert.Equal("Stud", cat.ToolOf("tl-Stud").Name);
        }

        [Fact]
        public void SizesAreWrittenToTheUserLayer()
        {
            using var t = Sample();
            var folder = Catalog.SourcesOf(t.Bundle, null).Last().Folder;
            var sizes = new List<ComponentSize>
            {
                new ComponentSize { Name = "2x3", Values = { ("Shape", "Wood|Stud-2x3") } },
                new ComponentSize { Name = "2x4", Values = { ("Shape", "Shapes|Stud-2x4"), ("Scale", "1") } },
            };
            Assert.True(Catalog.PutSizes(t.Bundle, folder, "cp-Stud", sizes));
            var stud = Read(t).ComponentOf("cp-Stud");
            Assert.Equal(new[] { "2x3", "2x4" }, stud.Sizes.Select(s => s.Name));
            Assert.Null(stud.SizeOf("2x3")["Scale"]);
            Assert.Equal("1", stud.SizeOf("2x4")["Scale"]);
            Assert.Equal("User", stud.SizesSource);
            // None: the sizes of the default read again:
            Assert.True(Catalog.PutSizes(t.Bundle, folder, "cp-Stud", null));
            Assert.Equal(new[] { "2x4", "2x6" }, Read(t).ComponentOf("cp-Stud").Sizes.Select(s => s.Name));
        }

        // How the pieces of a component are placed: a Row spaced by the columns of its sizes, a
        // Surface drawn with Pick in its Surface view, a layout of another method reported:
        [Fact]
        public void TheLayoutsOfTheComponents()
        {
            using var t = Sample();
            t.Default(C("Components.csv"), Lines(
                "Id;Group;Name;Method;Preset;Layout",
                "cp-Row;Wood;Studs;QuickShape;qs-Stud2x4;row",
                "cp-Fill;Site;Gravel;QuickDraw;qd-Gravel;Surface",
                "cp-Bad;Site;Bad;QuickDraw;qd-Gravel;Ends",
                "cp-Odd;Site;Odd;QuickShape;qs-Stud2x4;Zigzag"));
            t.Default(C(Path.Combine("Sizes", "cp-Row.csv")), Lines("Name;Shape;Spacing;Joint", "16 in;Shapes|Stud-2x4;16 in;"));
            t.Default(C(Path.Combine("Sizes", "cp-Fill.csv")), Lines("Name;Width", "Gravel;"));
            t.Default(C("Tools.csv"), Lines("Id;Name;Kind;Target"));
            t.Default(C("Palettes.csv"), Lines("Id;Group;Name;Order;Tools"));
            var cat = Read(t);
            var row = cat.ComponentOf("cp-Row");
            Assert.Equal("Row", row.Layout);
            Assert.Equal(new[] { ("Spacing", "16 in") }, Catalog.LayoutValues(row, row.SizeOf("")));
            Assert.DoesNotContain(cat.Problems, x => x.Contains("Studs", StringComparison.Ordinal));
            Assert.Contains(cat.Problems, x => x.Contains("Bad", StringComparison.Ordinal) && x.Contains("QuickShape", StringComparison.Ordinal));
            Assert.Contains(cat.Problems, x => x.Contains("Zigzag", StringComparison.Ordinal));
            var fill = cat.ComponentOf("cp-Fill");
            var header = Presets.QuickDraw.Header;
            var over = Catalog.Overrides(header, fill, fill.SizeOf(""));
            Assert.Contains((Catalog.IndexOf(header, "Method"), "Pick"), over);
            Assert.Contains((Catalog.IndexOf(header, "View"), "Surface"), over);
            Assert.Empty(Catalog.LayoutValues(fill, fill.SizeOf("")));
            // In the Components tab: its column, and a Row may space its sizes:
            var r = ComponentTab.RowOf(row);
            Assert.Equal("Row", r[ComponentTab.LayoutCol]);
            using var t2 = Sample();
            var tab = ComponentTab.Open(t2.Bundle, new Units(), null, null, "", "Name", null);
            Assert.Null(tab.RowCheck(r));
            Assert.NotNull(tab.RowCheck(Lisp.Subst(r, ComponentTab.LayoutCol, "")));
            Assert.NotNull(tab.RowCheck(Lisp.Subst(r, ComponentTab.LayoutCol, "Surface")));
        }

        // The Components tab: a component as a row of the window and back, its sizes in one cell:
        [Fact]
        public void AComponentIsARowOfTheComponentsTab()
        {
            using var t = Sample();
            var board = Read(t).ComponentOf("cp-Board");
            var r = ComponentTab.RowOf(board);
            Assert.Equal("QuickDraw:qd-RigidInsulation", r[ComponentTab.PresetCol]);
            Assert.Equal("mt-Xps", r[ComponentTab.MaterialCol]);
            Assert.Equal("Width", r[ComponentTab.SizeColCol]);
            Assert.Equal("25 mm\t25\t\n50 mm\t50\tJustify=Edge", r[ComponentTab.SizesCol]);
            var sizes = ComponentTab.SizesOf(r);
            Assert.Equal(new[] { "25 mm", "50 mm" }, sizes.Select(x => x.Name));
            Assert.Equal("25", sizes[0]["Width"]);
            Assert.Equal("Edge", sizes[1]["Justify"]);
            Assert.Equal(("QuickDraw", "qd-RigidInsulation"), ComponentTab.TargetOf(r));
        }

        // What the Components tab saves goes to the user's layer only: a component changed, one
        // added (its id made from its name), one of AggioCad deleted (hidden), then put back:
        [Fact]
        public void TheComponentsTabWritesTheUserLayer()
        {
            using var t = Sample();
            var tab = ComponentTab.Open(t.Bundle, new Units(), null, null, "", "Name", null);
            Assert.Equal(2, tab.Lst.Count);
            Assert.Null(tab.Write());
            var stud = tab.Lst.First(r => r[0] == "cp-Stud");
            var mine = (string[])tab.NewRow.Clone();
            mine[2] = "My block";
            mine[ComponentTab.SizesCol] = "Small\tShapes|Small\nLarge\tShapes|Large\tScale=2";
            tab.Lst = new List<string[]> { Lisp.Subst(stud, 2, "Stud of mine"), mine };
            Assert.True(tab.Write());
            var cat = Read(t);
            Assert.Equal("Stud of mine", cat.ComponentOf("cp-Stud").Name);
            Assert.Equal("User", cat.ComponentOf("cp-Stud").Source);
            Assert.Equal(new[] { "2x4", "2x6" }, cat.ComponentOf("cp-Stud").Sizes.Select(x => x.Name));
            Assert.Null(cat.ComponentOf("cp-Board"));
            var made = cat.ComponentOf("cp-MyBlock");
            Assert.Equal("QuickShape", made.Method);
            Assert.Equal("2", made.SizeOf("Large")["Scale"]);
            // Reset: the rows of AggioCad again, the one added deleted:
            tab = ComponentTab.Open(t.Bundle, new Units(), null, null, "", "Name", null);
            tab.Lst = tab.Defs.ToList();
            Assert.True(tab.Write());
            cat = Read(t);
            Assert.Equal("Wood Stud", cat.ComponentOf("cp-Stud").Name);
            Assert.Equal("AggioCad", cat.ComponentOf("cp-Board").Source);
            Assert.Null(cat.ComponentOf("cp-MyBlock"));
        }

        // The catalog shipped with AggioCad: no problem, and every preset it names is a default
        // preset of its tool, its sizes giving that tool's columns:
        [Fact]
        public void TheCatalogOfAggioCadHoldsTogether()
        {
            var b = new Bundle(Path.Combine(Repo.Root, "Contents"), ";", Encoding.Latin1, null);
            var cat = Catalog.Read(b, new List<CatalogSource> { new CatalogSource { Name = "AggioCad", Folder = Catalog.DefaultFolder(b) } });
            Assert.Empty(cat.Problems);
            Assert.NotEmpty(cat.Palettes);
            Assert.All(cat.Tools, x => Assert.StartsWith(Catalog.ToolPrefix, x.Id, StringComparison.Ordinal));
            Assert.All(cat.Palettes, x => Assert.StartsWith(Catalog.PalettePrefix, x.Id, StringComparison.Ordinal));
            Assert.All(cat.Components, x => Assert.StartsWith(Catalog.ComponentPrefix, x.Id, StringComparison.Ordinal));
            HashSet<string> IdsOf(PresetSpec spec) =>
                b.Read(Path.Combine(b.Res, spec.File)).Rows.Select(r => r[0]).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var c in cat.Components)
            {
                Assert.Contains(c.Preset, IdsOf(Catalog.SpecOf(c.Method)));
                Assert.NotEmpty(c.Sizes);
            }
            foreach (var x in cat.Tools.Where(x => x.Kind == "preset"))
            {
                var parts = x.Target.Split(':');
                Assert.Contains(parts[1], IdsOf(Catalog.SpecOf(parts[0])));
            }
            // Every palette shows each of its tools once, and every tool is on a palette:
            Assert.All(cat.Palettes, p => Assert.Equal(p.Tools.Count, p.Tools.Distinct(StringComparer.OrdinalIgnoreCase).Count()));
            var onPalettes = cat.Palettes.SelectMany(p => p.Tools).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.All(cat.Tools, x => Assert.Contains(x.Id, onPalettes));
            // Every component's group is a group of the materials:
            var groups = b.Read(Path.Combine(b.Res, "MaterialGroups.csv")).Rows.Select(r => r[0]).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.All(cat.Components, c => Assert.Contains(c.Group, groups));
        }
    }
}
