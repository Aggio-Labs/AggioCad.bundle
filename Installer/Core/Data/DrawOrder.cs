// DrawOrder.cs - AggioCad.Core.Data: the rules of the draw order, as Remote\Agl-DrawOrder.lsp gives them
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
// The rules of a preset of the draw order (Resources\Res\DrawOrder\<preset>.csv, the
// user copy of the folder), read as Remote>>Agl:DrawOrderRules reads them, and the level they
// give an object (Remote>>Agl:DrawOrderRule), for Auto draw order in C#. Checked by the
// witness (Reactors.txt).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AggioCad.Core.Data
{
    public static class DrawOrder
    {
        // A rule: (name level layers objects description order), layers and objects wildcards
        // in capitals ("" matches anything):
        public sealed class Rule
        {
            public readonly string Name;
            public readonly string Layers;
            public readonly string Objects;
            public readonly string Description;
            public readonly int Level;
            public readonly int Order;

            public Rule(string name, int level, string layers, string objects, string description, int order)
            {
                Name = name;
                Level = level;
                Layers = layers;
                Objects = objects;
                Description = description;
                Order = order;
            }

            // As the witness writes it:
            public string[] Cells() => new[] { Name, Level.ToString(CultureInfo.InvariantCulture), Layers, Objects, Description, Order.ToString(CultureInfo.InvariantCulture) };
        }

        public static readonly string[] Header = { "Name", "Level", "Layers", "Objects", "Description", "Order" };

        // *do:defaults*: the rules when there is no preset file:
        public static readonly Rule[] Defaults =
        {
            new Rule("Redlines", 9, "*-ANNO-REDL*,*-ANNO-REVC*,*-ANNO-REVS*,*-ANNO-RDME*,*-ANNO-NPLT*,*-NPLT,*-NPLT-*", "", "Redlines, revisions and non-plotting information: above everything", 10),
            new Rule("References", -9, "*-ANNO-REFR*", "", "External references and attached files: below everything", 80),
            new Rule("Annotation", 8, "*-ANNO,*-ANNO-[~R]*,*-TAGS,*-TAGS-*", "", "Annotation layers: text, dimensions, tags, symbols, titles", 20),
            new Rule("Annotation objects", 7, "", "TEXT,MTEXT,ARCALIGNEDTEXT,*DIMENSION,*LEADER,TOLERANCE,ACAD_TABLE,ATTDEF", "Text, dimensions, leaders and tables on any other layer", 30),
            new Rule("Images", -8, "", "IMAGE,*UNDERLAY,POINTCLOUD*", "Images and underlays (PDF, DWF, DGN) on any other layer", 70),
            new Rule("Background", -7, "*-SCRN,*-SCRN-*,*-BGRD,*-BGRD-*,*-EXST,*-EXST-?", "", "Screened coordination lines and background solid fills", 60),
            new Rule("Hatch layers", -4, "*-PATT,*-PATT-*", "", "Texture and hatch pattern layers", 40),
            new Rule("Hatch objects", -4, "", "HATCH,MPOLYGON", "Hatches and gradients on any other layer", 50),
        };

        // *do:skip*: the commands whose new objects are left where they are (replaced by the
        // DynalispDrawOrderSkip user setting):
        public const string Skip = "U,UNDO,REDO,MREDO,OOPS";

        // *do:refresh*: the commands that change the layer of objects, the space restacked when
        // they end (replaced by the DynalispDrawOrderRefresh user setting):
        public const string Refresh = "LAYMCH,-LAYMCH,MATCHPROP,PAINTER,CHPROP,-CHPROP,CHANGE,-CHANGE,LAYMRG,-LAYMRG,LAYDEL,-LAYDEL,LAYCUR,-LAYCUR,LAYTRANS,-LAYTRANS";

        // (Remote>>Agl:DrawOrderOrder-p str): a whole number from 1 to 999:
        public static bool OrderP(string str)
        {
            if (str == null || !Lisp.Wcmatch(str, "#,##,###")) return false;
            int n = Lisp.Atoi(str);
            return n >= 1 && n <= 999;
        }

        // (Remote>>Agl:DrawOrderFill rows): the rows (6 cells) without a valid Order numbered
        // after the others, 10 apart, the highest level first (the first row on a tie):
        public static List<string[]> Fill(List<string[]> rows)
        {
            int top = 0;
            var prs = new List<(int I, int Level)>();
            for (int i = 0; i < rows.Count; i++)
            {
                if (OrderP(Lisp.Nth(rows[i], 5))) top = Math.Max(top, Lisp.Atoi(rows[i][5]));
                else prs.Add((i, Lisp.Atoi(Lisp.Nth(rows[i], 1))));
            }

            var order = new Dictionary<int, int>();
            int k = 0;
            foreach (var p in prs.OrderByDescending(p => p.Level).ThenBy(p => p.I))
                order[p.I] = Math.Min(999, top + (10 * ++k));
            return rows.Select((r, i) => order.TryGetValue(i, out var o)
                ? new[] { Lisp.Nth(r, 0), Lisp.Nth(r, 1), Lisp.Nth(r, 2), Lisp.Nth(r, 3), Lisp.Nth(r, 4), o.ToString(CultureInfo.InvariantCulture) }
                : r).ToList();
        }

        // (Remote>>Agl:DrawOrderParse rows): the rules of the rows of a preset file (6 cells),
        // the rows without a name left out, in their order:
        public static List<Rule> Parse(List<string[]> rows) =>
            Fill(rows).Where(r => r[0] != "")
                      .Select(r => new Rule(r[0], Lisp.Atoi(r[1]), Lisp.StrCase(r[2]), Lisp.StrCase(r[3]), r[4], Lisp.Atoi(r[5])))
                      .ToList();

        // (Remote>>Agl:DrawOrderDir): the folder of the presets, its user copy once saved:
        public static string Dir(Bundle b)
        {
            return b.UserDir(System.IO.Path.Combine(b.Res, "DrawOrder"));
        }

        // (Remote>>Agl:DrawOrderPresetFile name):
        public static string PresetFile(Bundle b, string name) => System.IO.Path.Combine(Dir(b), name + ".csv");

        // (Remote>>Agl:DrawOrderPresets): the names of the presets, sorted as acad_strlsort:
        public static List<string> Presets(Bundle b)
        {
            try
            {
                return System.IO.Directory.GetFiles(Dir(b), "*.csv").Select(System.IO.Path.GetFileNameWithoutExtension)
                                .OrderBy(x => x, Aliases.Order).ToList();
            }
            catch (System.IO.IOException) { return new List<string>(); }
            catch (UnauthorizedAccessException) { return new List<string>(); }
        }

        // (Remote>>Agl:DrawOrderPresetValid p): p when it is a preset with a file:
        public static string Valid(Bundle b, string p) =>
            !string.IsNullOrEmpty(p) && System.IO.File.Exists(PresetFile(b, p)) ? p : null;

        // (Remote>>Agl:DrawOrderPreset): the preset of the drawing (dwg, its vlax-ldata), else
        // the preferred one of the user (env, DynalispDrawOrderPreset), else Default, else the
        // first one; null: none, the defaults are used:
        public static string Preset(Bundle b, string dwg, string env) =>
            Valid(b, dwg) ?? Valid(b, env) ?? Valid(b, "Default") ?? Presets(b).FirstOrDefault();

        // (Remote>>Agl:DrawOrderRules): the rules of that preset:
        public static List<Rule> Rules(Bundle b, string dwg, string env)
        {
            string p = Preset(b, dwg, env);
            return Read(b, p == null ? null : PresetFile(b, p));
        }

        // The rules of the preset file at path (null: none, the defaults):
        public static List<Rule> Read(Bundle b, string path) =>
            path == null || !System.IO.File.Exists(path) ? Defaults.ToList() : Parse(b.Rows(path, 6));

        // (Remote>>Agl:DrawOrderRule lay typ rules): of the rules matching a layer and a DXF
        // type (both in capitals), the one with the lowest order (the first on a tie); null:
        public static Rule RuleOf(string lay, string typ, IEnumerable<Rule> rules)
        {
            Rule res = null;
            foreach (var r in rules)
            {
                if ((res == null || r.Order < res.Order)
                    && (r.Layers == "" || Lisp.Wcmatch(lay, r.Layers))
                    && (r.Objects == "" || Lisp.Wcmatch(typ, r.Objects)))
                    res = r;
            }

            return res;
        }

        // (Remote>>Agl:DrawOrderOf ed rules): the level of an object on the layer lay (any case)
        // of the DXF type typ, 0 when no rule matches it:
        public static int LevelOf(string lay, string typ, IEnumerable<Rule> rules) =>
            RuleOf(Lisp.StrCase(lay), typ, rules)?.Level ?? 0;
    }
}
