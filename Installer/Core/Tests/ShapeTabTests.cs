// ShapeTabTests.cs - the tests of the Quick Shape window (Installer\Core\Data\ShapeTab.cs)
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
// from the Lisp functions ShapeTab follows (Apps\Draw\Agl-QuickShape.lsp, Remote\Agl-Presets.lsp);
// WitnessTests.cs checks the same functions against what AutoCAD itself gives (sections qstab).

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AggioCad.Core.Data;
using Xunit;

namespace AggioCad.Core.Tests
{
    public class ShapeTabTests
    {
        private static Bundle Case() =>
            new Bundle(Path.Combine(Repo.Root, "Installer", "Core", "Tests", "Witness", "In", "shows", "Contents"), ";", Encoding.Latin1, null);

        private static readonly Units Metric = new Units { CannoScale = 0.02, Measurement = 1, Insunits = 4, Dimzin = 0 };

        private static readonly string[] Shapes = { "Shapes|Stud-2x4", "Shapes|Stud-2x6", "Other|Block A" };

        private static ShapeTab Open(string select = null)
        {
            var t = ShapeTab.Open(Case(), Metric, select, null, "", "Name", new List<string> { "WALL", "HATCH" }, Shapes,
                                  p => ("Imperial", "C:\\Pat\\acad.pat"));
            t.Prep();
            return t;
        }

        [Fact]
        public void ThePresetsReadAreTheDefaultsWhenThereIsNoFile()
        {
            var lst = ShapeTab.Read(Case(), 0);
            Assert.Equal(ShapeTab.DefRows.Select(r => r[0]), lst.Select(r => r[0]));
            Assert.All(lst, r => Assert.Equal(18, r.Length));
            Assert.All(lst, r => Assert.Contains(r[17], ShapeTab.Views));
        }

        [Fact]
        public void AScaleNotGreaterThan0IsMade1()
        {
            var r = ShapeTab.Fix(Case(), 0, new[] { "qs-X", "Section", "X", "mt-NoSuch", "Shapes|Stud-2x4", "-2" });
            Assert.Equal("1", r[5]);
            Assert.Equal(18, r.Length);
            Assert.NotEqual("", r[6]);
        }

        [Fact]
        public void TheShapeListMarksTheShapesNoLongerFound()
        {
            var t = Open();
            var vals = t.Vals(null);
            var list = vals.First(v => v.Key == "shp/list").List;
            var keys = vals.First(v => v.Key == "shp/vals").List;
            Assert.Equal(Shapes, keys.Take(3));
            Assert.Equal("Shapes: Stud-2x4", list[0]);
            Assert.Equal("Shapes: Stud-2x8   (missing shape)", list[keys.IndexOf("Shapes|Stud-2x8")]);
            Assert.Equal(new[] { "Cut", "Surface" }, vals.First(v => v.Key == "mvw/vals").List);
            Assert.Equal("17", vals.First(v => v.Key == "pst/matview").Text);
            Assert.Equal(7, vals.First(v => v.Key == "pst/mats").Rows[0].Length);
        }

        [Fact]
        public void TheWindowOpensOnThePresetShown()
        {
            Assert.Equal(0, Open().Idx);
            Assert.Equal(2, Open("qs-Stud2x8").Idx);
        }
    }
}
