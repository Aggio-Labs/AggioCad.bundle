// QuickDrawTabTests.cs - the tests of the Quick Draw window (Installer\Core\Data\QuickDrawTab.cs)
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
// The expected values are worked out by hand from the data of the case Witness\In\shows and
// from the Lisp functions QuickDrawTab follows (Apps\Draw\Agl-QuickDraw.lsp,
// Remote\Agl-Presets.lsp); WitnessTests.cs checks the same functions against what AutoCAD
// itself gives (sections qdtab).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AggioCad.Core.Data;
using Xunit;

namespace AggioCad.Core.Tests
{
    public class QuickDrawTabTests
    {
        private static Bundle Case() =>
            new Bundle(Path.Combine(Repo.Root, "Installer", "Core", "Tests", "Witness", "In", "shows", "Contents"), ";", Encoding.Latin1, null);

        private static readonly Units Metric = new Units { CannoScale = 0.02, Measurement = 1, Insunits = 4, Lunits = 2, Luprec = 4, Dimzin = 0 };

        private static QuickDrawTab Open(string select = null, Units u = null)
        {
            var t = QuickDrawTab.Open(Case(), u ?? Metric, select, null, "", "Name", new List<string> { "THIN" },
                                      p => ("Imperial", "C:\\Pat\\acad.pat"));
            t.Prep();
            return t;
        }

        private static string[] Row(QuickDrawTab t, string name) => t.Lst.First(r => r[2] == name);

        [Fact]
        public void TheDefaultsAreThoseOfDefRowsWith55Columns()
        {
            var defs = QuickDrawTab.DefsOf(Case(), 0);
            Assert.Equal(QuickDrawTab.DefRows.Select(r => r[0]), defs.Select(r => r[0]));
            Assert.All(defs, r => Assert.Equal(55, r.Length));

            // (Override on, Custom band settings and No hatch "0" or "1", the view Cut)
            Assert.All(defs, r => Assert.Equal("1", r[5]));
            Assert.All(defs, r => Assert.Contains(r[41], new[] { "0", "1" }));
            Assert.All(defs, r => Assert.Contains(r[53], new[] { "0", "1" }));
            Assert.All(defs, r => Assert.Equal("Cut", r[54]));
        }

        [Fact]
        public void ARowOfAnOlderFileIsFixed()
        {
            var t = Open();

            // (the method of a key in any case; an unknown method is "")
            Assert.Equal("Pick", Row(t, "Older")[4]);
            Assert.Equal("Ellipse", Row(t, "Partial")[4]);

            // (the metric gap of a file of 29 columns is its gap, then no longer used)
            var old = Row(t, "Old row");
            Assert.Equal("", old[15]);
            Assert.Equal(55, old.Length);

            // (Override "0": the behaviors of its material, its method kept when it had one)
            Assert.Equal("1", old[5]);
        }

        [Fact]
        public void TheWindowAddsTheColumnsOfItsAssembly()
        {
            var t = Open();
            var rows = t.Rows(t.Lst);
            Assert.All(rows, r => Assert.Equal(62, r.Length));
            var stud = rows.First(r => r[2] == "Stud wall");
            Assert.Equal("3 layers", stud[55]);
            Assert.Equal("Square, Mitered", stud[56]);
            Assert.Equal("114.4", stud[57]);
            var gone = rows.First(r => r[2] == "Missing assembly");
            Assert.Equal("No layers", gone[55]);
            Assert.Equal("0", gone[57]);

            // (an assembly of an older file, its layers in the preset)
            Assert.Equal("2 layers", rows.First(r => r[2] == "Inline layers")[55]);

            // (an id written in another case)
            Assert.Equal("3 layers", rows.First(r => r[2] == "Upper id")[55]);

            // (the ends and corners of a preset that is not an assembly: its own)
            Assert.Equal("Square, Mitered", rows.First(r => r[2] == "Facade")[56]);
        }

        [Fact]
        public void TheAssemblyListMarksAnAssemblyMissing()
        {
            var vals = Open().Vals(null);
            var list = vals.First(v => v.Key == "mak/list").List;
            var keys = vals.First(v => v.Key == "mak/vals").List;
            Assert.Equal("as-Gone", keys.Last());
            Assert.Equal("as-Gone   (missing assembly)", list.Last());

            // (sorted by group, then name: Floor before Wall)
            Assert.Equal("Inch floor", list[0]);
            Assert.Equal(keys.Count, vals.First(v => v.Key == "pst/follow/rows").Rows.Count);
            Assert.Equal("54", vals.First(v => v.Key == "pst/matview").Text);
        }

        [Fact]
        public void APresetWithNeitherHatchNorBorderIsRefused()
        {
            var t = Open();
            var r = Lisp.Subst(Lisp.Subst(Lisp.Subst(Row(t, "Facade"), 28, "1"), 53, "1"), 4, "Polyline");
            Assert.Equal("it has neither a hatch nor a border: check Has a hatch or Has a border.", t.RowCheck(r));

            // (an assembly has its own: allowed)
            var a = Lisp.Subst(Lisp.Subst(Lisp.Subst(r, 4, "Linear"), 37, "1"), 38, "as-A");
            Assert.Null(t.RowCheck(a));
        }

        [Fact]
        public void LoadBearingLayersIsTheLineOfAnAssemblyThatHasOne()
        {
            var t = Open();
            var r = Lisp.Subst(Lisp.Subst(Row(t, "Structural alone"), 4, "Linear"), 37, "0");
            Assert.StartsWith("Load-bearing layers is the line of an assembly", t.RowCheck(r), StringComparison.Ordinal);

            // (cu-C: no layer load-bearing)
            var c = Lisp.Subst(Lisp.Subst(r, 37, "1"), 38, "cu-C");
            Assert.StartsWith("its assembly has no load-bearing layer", t.RowCheck(c), StringComparison.Ordinal);

            // (another method: any justification)
            Assert.Null(t.RowCheck(Lisp.Subst(r, 4, "Polyline")));
        }

        [Fact]
        public void NumbersAreSortedByTheirValue()
        {
            Assert.True(string.CompareOrdinal(QuickDrawTab.NatKey("W2a"), QuickDrawTab.NatKey("W10a")) < 0);
            Assert.Equal("W00000010A", QuickDrawTab.NatKey("w10a"));
        }

        [Fact]
        public void TheLispShowsTheAssembliesWhenLengthsAreNotDecimal()
        {
            var arch = new Units { CannoScale = 0.02, Measurement = 0, Insunits = 1, Lunits = 4, Luprec = 4, Dimzin = 0 };
            Assert.False(QuickDrawTab.AsmsByCore(Case(), arch, p => null));
            Assert.True(QuickDrawTab.AsmsByCore(Case(), Metric, p => null));

            // (given by the Lisp: (id name bearing layers width preview description))
            var t = QuickDrawTab.Open(Case(), arch, null, null, "", "Name", new List<string>(), p => null,
                                      new List<string[]> { new[] { "as-A", "Stud wall", "1", "3 layers", "4 1/2\"", "", "" } });
            t.Prep();

            // (the others marked missing, in the order of the presets)
            Assert.Equal(new[] { "as-A", "as-B", "as-Gone" }, t.Vals(null).First(v => v.Key == "mak/vals").List.Take(3));
            Assert.Equal("4 1/2\"", t.Rows(new[] { Row(t, "Stud wall") })[0][57]);
        }
    }
}
