// WitnessTests.Reactors.cs - what the reactors read, in C#, compared with what the Lisp gives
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
// Witness\Lisp\Reactors.txt (wt:reactors of Witness.lsp): the layer keys, the keys of the
// kinds of objects, the phases and the rules of the draw order read from the files of Witness\In,
// and what each gives (LayerKeys.cs, ObjectKeys.cs, Phases.cs, DrawOrder.cs), with wcmatch,
// atoi and snvalid (Lisp.cs), written here as the Lisp writes them, line for line.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AggioCad.Core.Data;
using Xunit;

namespace AggioCad.Core.Tests
{
    public partial class WitnessTests
    {
        private static readonly string[] Ints =
        {
            "99999999999", "-99999999999", "2147483647", "2147483648", "-2147483648", " +7x", "0x1A", "12abc", "  -0012",
            "1000", "999", "05", "+0"
        };

        private static readonly int[] Acis = { 0, 1, 5, 7, 10, 25, 99, 200, 205, 249, 255 };
        private static readonly string[] Froms = { null, "E", "D", "N" };
        private static readonly string[] Bases = { "A-DETL-THIN", "A-WALL-FULL", "A-ANNO" };
        private static readonly string[] Langs = { "en", "fr", "es" };

        [Fact]
        public void TheReactorsReadWhatTheLispReads()
        {
            var file = Path.Combine(LispDir, "Reactors.txt");
            if (!File.Exists(file))
            {
                // (not taken yet: the C# run all the same, so it never fails on a file of In)
                Assert.NotEmpty(Reactors(CodePage(null), 1));
                return;
            }

            var lisp = ReadLines(file);
            var ext = lisp.Select(l => l.Split(Us)).FirstOrDefault(c => c[0] == "extnames");
            Same("Reactors", lisp, Reactors(CodePage(Info()["codepage"]), ext != null ? int.Parse(ext[1], CultureInfo.InvariantCulture) : 1));
        }

        /// <summary>
        /// The rows of In\&lt;name&gt;.csv, n cells each (no rows when it is missing):
        /// </summary>
        private static List<string[]> InRows(string name, int n, Encoding enc) =>
            new Bundle(Path.Combine(In, "none"), ",", enc, null).Rows(Path.Combine(In, name + ".csv"), n);

        private static List<string> InCol(string name, Encoding enc) => InRows(name, 1, enc).Select(r => r[0]).ToList();

        /// <summary>
        /// The names of In\&lt;pre&gt;-*.csv, then "missing" (wt:infiles):
        /// </summary>
        private static List<string> InFiles(string pre) =>
            Directory.GetFiles(In, pre + "-*.csv").Select(f => Path.GetFileNameWithoutExtension(f).Substring(pre.Length + 1))
                     .OrderBy(x => x, StringComparer.Ordinal).Concat(new[] { "missing" }).ToList();

        private static string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// The lines of Reactors.txt, as wt:reactors writes them:
        /// </summary>
        private static List<string> Reactors(Encoding enc, int extnames)
        {
            var o = new Out();
            var names = Names(enc);
            var lays = InCol("Layers", enc);
            var typs = InCol("Types", enc);
            var cmds = InCol("Commands", enc);
            o.Sec("rx lists");
            foreach (var r in Phases.Defaults) o.Put(Line(new[] { "phdefault" }.Concat(r)));
            o.Put(Line(new[] { "phnever", Phases.Never }));
            o.Put(Line(new[] { "phskip", Phases.Skip }));
            o.Put(Line(new[] { "olkskip", ObjectKeys.Skip }));
            o.Put(Line(new[] { "olkskipall", ObjectKeys.SkipAll() }));
            o.Put(Line(new[] { "doskip", DrawOrder.Skip }));
            o.Put(Line(new[] { "dorefresh", DrawOrder.Refresh }));
            o.Put(Line(new[] { "lkweights" }.Concat(LayerKeys.Weights)));
            o.Put(Line(new[] { "lkremoved" }.Concat(LayerKeys.Removed)));
            o.Put(Line(new[] { "lkheader" }.Concat(LayerKeys.Header)));
            o.Put(Line(new[] { "olkheader" }.Concat(ObjectKeys.Header)));
            foreach (var r in LayerKeys.Defaults) o.Put(Line(new[] { "lkdefault" }.Concat(r)));
            foreach (var r in ObjectKeys.Objects) o.Put(Line(new[] { "olkobject" }.Concat(r)));
            foreach (var r in DrawOrder.Defaults) o.Put(Line(new[] { "dodefault" }.Concat(r.Cells())));
            o.Put(Line(new[] { "extnames", I(extnames) }));
            o.Sec("rx wcmatch");
            foreach (var r in InRows("Wcmatch", 2, enc)) o.Put(Line(new[] { r[0], r[1], Cell(Lisp.Wcmatch(r[0], r[1])) }));
            o.Sec("rx atoi");
            foreach (var s in Nums.Concat(Ints)) o.Put(Line(new[] { s, I(Lisp.Atoi(s)) }));
            o.Sec("rx snvalid");
            foreach (var s in lays.Concat(names)) o.Put(Line(new[] { s, Cell(Lisp.Snvalid(s)) }));
            o.Sec("lk weight");
            foreach (var s in Nums.Concat(LayerKeys.Weights)) o.Put(Line(new[] { s, LayerKeys.Weight(s) }));
            foreach (var n in InFiles("LayerKeys"))
            {
                var keys = LayerKeys.Of(InRows("LayerKeys-" + n, 9, enc));
                o.Rows("lk read " + n, keys);
                o.Sec("lk lw " + n);
                foreach (var r in keys) o.Put(Line(new[] { r[0], I(LayerKeys.Lw(r)) }));
                o.Sec("lk indrawing " + n);
                foreach (bool auto in new[] { false, true })
                {
                    foreach (var pha in new[] { null, "E", "N", "D" })
                    {
                        foreach (var r in keys)
                            o.Put(Line(new[] { Cell(auto), Cell(pha) }.Concat(LayerKeys.InDrawing(r, auto, pha))));
                    }
                }

                o.Sec("lk layer " + n);
                foreach (var l in lays.Concat(keys.Select(r => r[1])))
                {
                    var kc = LayerKeys.KeepColor(keys, l);
                    o.Put(Line(new[] { l, kc.HasValue ? I(kc.Value) : null }.Concat(LayerKeys.OfLayer(keys, l) ?? new string[0])));
                }

                o.Rows("lk phased " + n, new[] { LayerKeys.Phased(keys) });
            }

            foreach (var n in InFiles("ObjectLayerKeys"))
                o.Rows("olk read " + n, ObjectKeys.Of(InRows("ObjectLayerKeys-" + n, 2, enc)));
            o.Sec("olk kind");
            foreach (var typ in typs)
            {
                foreach (var cmd in cmds)
                    o.Put(Line(new[] { typ, cmd, ObjectKeys.Kind(typ, cmd)?[0] }));
            }

            foreach (var n in InFiles("Phase"))
            {
                foreach (var lang in Langs)
                    o.Rows("ph list " + n + " " + lang, Phases.List(Path.Combine(In, "Phase-" + n + ".csv"), lang));
            }

            var codes = Phases.Defaults.ToList();
            o.Sec("ph of");
            foreach (var l in lays) o.Put(Line(new[] { l, Phases.Of(l, codes), Phases.Base(l, codes) }));
            o.Sec("ph target");
            foreach (var l in lays)
            {
                foreach (var c in new[] { "E", "N", "D" })
                    o.Put(Line(new[] { l, c, Phases.Target(l, c, codes, Bases) }));
            }

            o.Sec("ph color");
            foreach (var a in Acis)
            {
                foreach (var f in Froms)
                {
                    foreach (var to in Froms)
                        o.Put(Line(new[] { I(a), f, to, I(Phases.Color(a, f, to)) }));
                }
            }

            o.Sec("do orderp");
            foreach (var s in Nums.Concat(Ints)) o.Put(Line(new[] { s, Cell(DrawOrder.OrderP(s)) }));
            foreach (var n in InFiles("DrawOrder"))
            {
                var rules = n == "missing" ? DrawOrder.Defaults.ToList() : DrawOrder.Parse(InRows("DrawOrder-" + n, 6, enc));
                o.Rows("do parse " + n, rules.Select(r => r.Cells()));
                o.Sec("do rule " + n);
                foreach (var l in lays)
                {
                    foreach (var typ in typs)
                        o.Put(Line(new[] { l, typ, I(DrawOrder.LevelOf(l, typ, rules)), DrawOrder.RuleOf(Lisp.StrCase(l), typ, rules)?.Name }));
                }
            }

            return o.Lines;
        }
    }
}
