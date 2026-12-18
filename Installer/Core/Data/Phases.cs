// Phases.cs - AggioCad.Core.Data: the phases of the layers, as Remote\Agl-LayerPhase.lsp gives them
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
// The phases of Phase.csv (Resources\Res\AEC\Standard, its user copy) and what a
// layer becomes in a phase, as Remote\Agl-LayerPhase.lsp gives them, for Auto-phase in C#.
// A phased layer ends with "-" and the code of its phase (A-Wall-Full-E). Checked by the
// witness (Reactors.txt).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AggioCad.Core.Data
{
    public static class Phases
    {
        /// <summary>
        /// *ph:never*: the layers never phased (wcmatch, capitals):
        /// </summary>
        public const string Never = "0,DEFPOINTS,*|*";

        /// <summary>
        /// *ph:skip*: the commands whose new objects are left on their layer (replaced by the
        /// DynalispPhaseSkip user setting):
        /// </summary>
        public const string Skip = "U,UNDO,REDO,MREDO,OOPS,EXPLODE,XPLODE,BURST,BREAK,BREAKATPOINT,TRIM,EXTEND,FILLET,CHAMFER,JOIN,PEDIT,SPLINEDIT,CONVERTPOLY,OVERKILL,-OVERKILL,HATCHEDIT,-HATCHEDIT,REVCLOUD,PASTE*,COPYTOLAYER,-COPYTOLAYER,LAYMRG,-LAYMRG,XBIND,-XBIND,BIND,REFEDIT,-REFEDIT,REFCLOSE,REFSET,BEDIT,BCLOSE,AUDIT,RECOVER,DXFIN,IMPORT,INSERTOBJ";

        /// <summary>
        /// *ph:defaults*: the phases when Phase.csv is missing ((code description) ...):
        /// </summary>
        public static readonly string[][] Defaults =
        {
            new[] { "E", "Existing To Remain" },
            new[] { "D", "Existing To Demolish" },
            new[] { "N", "New Work" },
            new[] { "T", "Temporary Work" },
            new[] { "M", "Item To Be Moved" },
            new[] { "S", "Existing To Be Saved" },
            new[] { "R", "Existing To Be Refurbished" },
            new[] { "A", "Abandoned Work" },
            new[] { "F", "Future Work" },
            new[] { "X", "Not In Contract" },
            new[] { "P", "Proposed Work" },
        };

        /// <summary>
        /// The file of the phases (read from its user copy when there is one):
        /// </summary>
        public static string File(Bundle b) => Path.Combine(b.Res, "AEC", "Standard", "Phase.csv");

        /// <summary>
        /// (Agl:PhaseList): the phases of the file at path ((code description) ...),
        /// Defaults when it is missing or has none. The description is that of the column
        /// Description.&lt;lang&gt; (lang: Agl:LangAcad, the language of the AutoCAD installed) when
        /// the file has it and the cell is not empty, else the sixth cell. Read as UTF-8:
        /// </summary>
        public static List<string[]> List(string path, string lang)
        {
            var res = new List<string[]>();
            string text = null;
            try
            {
                if (path != null && System.IO.File.Exists(path))
                {
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var sr = new StreamReader(fs, new UTF8Encoding(false), true))
                        text = sr.ReadToEnd();
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (text != null)
            {
                var lines = Csv.Lines(text);
                if (lines.Count > 0)
                {
                    string head = lines[0];
                    char sep = head.IndexOf(';', StringComparison.Ordinal) >= 0 ? ';' : head.IndexOf('\t', StringComparison.Ordinal) >= 0 ? '\t' : ',';
                    var names = Csv.Split(head, sep).Select(h => Lisp.StrCase(h.Trim(' ', '\t', '"'))).ToList();
                    int col = lang != null && lang != "en" ? names.IndexOf("DESCRIPTION." + Lisp.StrCase(lang)) : -1;
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var str in lines.Skip(1))
                    {
                        if (str.Trim(' ', '\t').Length == 0) continue;
                        var row = Csv.Split(str, sep).Select(s => s.Trim(' ')).ToArray();
                        string code = row[0];
                        if (code.Length != 1 || !Lisp.Snvalid(code) || seen.Contains(Lisp.StrCase(code))) continue;
                        seen.Add(Lisp.StrCase(code));
                        string des = col >= 0 && (Lisp.Nth(row, col) ?? "") != "" ? row[col] : Lisp.Nth(row, 5) ?? "";
                        res.Add(new[] { Lisp.StrCase(code), des });
                    }
                }
            }

            return res.Count > 0 ? res : Defaults.ToList();
        }

        /// <summary>
        /// The phases of the file of b:
        /// </summary>
        public static List<string[]> List(Bundle b, string lang) => List(b.UserFile(File(b)), lang);

        /// <summary>
        /// (Agl:PhaseOf lay codes): the code of the phase of a layer ("A-Wall-Full-E" -&gt;
        /// "E"), null when it is not phased:
        /// </summary>
        public static string Of(string lay, List<string[]> codes)
        {
            if (!Lisp.Wcmatch(lay, "*?-?")) return null;
            string c = Lisp.StrCase(lay.Substring(lay.Length - 1));
            return codes.Any(x => x[0] == c) ? c : null;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:PhaseBase lay codes): the layer without its phase:
        /// </summary>
        public static string Base(string lay, List<string[]> codes) =>
            Of(lay, codes) != null ? lay.Substring(0, lay.Length - 2) : lay;

        /// <summary>
        /// (Remote&gt;&gt;Agl:PhaseTarget lay code codes bases): the layer an object on lay goes to in
        /// the phase code, null when it stays on lay: a phased layer takes code for its own, the
        /// layer of a key (bases, Remote&gt;&gt;Agl:LayerKeyPhased) gets it added:
        /// </summary>
        public static string Target(string lay, string code, List<string[]> codes, ICollection<string> bases)
        {
            string up = Lisp.StrCase(lay), res = null;
            if (Lisp.Wcmatch(up, Never)) res = null;
            else if (Of(lay, codes) != null) res = Base(lay, codes) + "-" + code;
            else if (bases.Contains(up)) res = lay + "-" + code;
            return res != null && !Lisp.SameCase(res, lay) ? res : null;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:PhaseColor aci from to): the colour of a layer moved from the phase from
        /// to the phase to (null: no phase): demolished 2#, existing 20# (# the last digit of aci),
        /// that digit alone coming from one of them, else aci; 7 when it is no colour:
        /// </summary>
        public static int Color(int aci, string from, string to)
        {
            string s = aci.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string d = s.Substring(s.Length - 1);
            if (to == "D") aci = Lisp.Atoi("2" + d);
            else if (to == "E") aci = Lisp.Atoi("20" + d);
            else if (from == "D" || from == "E") aci = Lisp.Atoi(d);
            return aci >= 1 && aci <= 255 ? aci : 7;
        }
    }
}
