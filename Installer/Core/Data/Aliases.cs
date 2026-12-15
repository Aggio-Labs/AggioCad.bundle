// Aliases.cs - AggioCad.Core.Data: the aliases of the commands (Resources\Aliases.csv)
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
// The aliases of the Command aliases region of AggioCad.mnl: Aliases.csv (its user copy, else
// the default), a row (Alias ; Command), both with "C:" as in StartupSuite.csv. An alias is a
// pair (ALIAS, COMMAND), in capitals without "C:":
//   Aliases.Read    Agl:AliasRead     the aliases of the file, in its order
//   Aliases.Write   Agl:AliasWrite    the aliases written, sorted by command then alias
//   Aliases.Of      Agl:AliasesOf     the aliases of a command, sorted
//   Aliases.NameOk  Agl:AliasName-p   a name a command can have

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AggioCad.Core.Data
{
    public static class Aliases
    {
        /// <summary>
        /// *agl:cmdrenamed*: the commands renamed (former, new): an alias of a user copy saved
        /// before the rename is read as an alias of the new name (the commands of the host, Dyl-*
        /// until AggioCad named them Agl-*):
        /// </summary>
        public static readonly Dictionary<string, string> Renamed = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["PST-QUICKDRAWGALLERY"] = "AGL-GALLERY",
            ["PST-DIAGNOSTICSDYNALISP"] = "PST-DIAGNOSTICSAGGIOCAD",
            ["DYL-QUICKDRAWGALLERY"] = "AGL-GALLERY",
            ["DYL-QUICKDRAW"] = "AGL-QUICKDRAW",
            ["DYL-QUICKSHAPE"] = "AGL-QUICKSHAPE",
            ["DYL-MATERIALS"] = "AGL-MATERIALS",
            ["DYL-HATCHPRESETS"] = "AGL-HATCHPRESETS",
            ["DYL-MANAGER"] = "AGL-MANAGER",
            ["DYL-SHRINKWRAP"] = "AGL-SHRINKWRAP",
            ["DYL-REBUILDPAT"] = "AGL-REBUILDPAT",
            ["DYL-LAYERPHASE"] = "AGL-LAYERPHASE",
            ["DYL-LAYERKEYS"] = "AGL-LAYERKEYS",
            ["DYL-OBJECTLAYERKEYS"] = "AGL-OBJECTLAYERKEYS",
            ["DYL-DRAWORDER"] = "AGL-DRAWORDER",
            ["DYL-LAYERTRANSFER"] = "AGL-LAYERTRANSFER",
            ["DYL-PREPDRAWING"] = "AGL-PREPDRAWING",
            ["DYL-REVISIONS"] = "AGL-REVISIONS",
            ["DYL-CMDOPTIMIZER"] = "AGL-CMDOPTIMIZER",
            ["DYL-SETUNITS"] = "AGL-SETUNITS",
            ["DYL-STANDARDGRID"] = "AGL-STANDARDGRID",
            ["DYL-SYSVARS"] = "AGL-SYSVARS",
            ["DYL-SETFILEPREFS"] = "AGL-SETFILEPREFS",
            ["DYL-SIMULATION"] = "AGL-SIMULATION",
            ["DYL-DIAGNOSTICS"] = "AGL-DIAGNOSTICS",
            ["DYL-SETTINGS"] = "AGL-SETTINGS",
            ["DYL-SUITE"] = "AGL-SUITE",
            ["DYL-SUITEUPDATE"] = "AGL-SUITEUPDATE",
            ["DYL-USERFILES"] = "AGL-USERFILES",
            ["DYL-INFO"] = "AGL-INFO",
            ["DYL-DOCS"] = "AGL-DOCS",
            ["DYL-RELOAD"] = "AGL-RELOAD",
            ["DYL-PREPSUITE"] = "AGL-PREPSUITE",
            ["DYL-VSCODE"] = "AGL-VSCODE",
            ["DYL-RESTORECOMMANDS"] = "AGL-RESTORECOMMANDS",
        };

        /// <summary>
        /// The order acad_strlsort gives names of commands (capitals, digits, "-" and "_"), as the
        /// witness shows it (Tests\Witness\Lisp\Probes.txt): the order of the words of Windows,
        /// not that of the codes of the characters: "-" first, then "_", the digits, the letters,
        /// a name before the longer ones it begins (Q-B, Q_C, Q1, QA, QD-A):
        /// </summary>
        public static readonly IComparer<string> Order = Comparer<string>.Create((a, b) =>
        {
            int n = Math.Min(a.Length, b.Length);
            for (int i = 0; i < n; i++)
            {
                int c = Rank(a[i]).CompareTo(Rank(b[i]));
                if (c != 0) return c;
            }

            return a.Length.CompareTo(b.Length);
        });

        /// <summary>
        /// *agl:alias, the default file:
        /// </summary>
        public static string File(Bundle b) => Path.Combine(b.Resources, "Aliases.csv");

        /// <summary>
        /// (Agl:SuiteKey name): a name of the header, its letters only, in capitals:
        /// </summary>
        public static string Key(string s) => new string(Lisp.StrCase(s).Where(c => c > 64 && c < 91).ToArray());

        /// <summary>
        /// (Agl:SuiteCmd cell): a command cell in capitals, trimmed, without its "C:":
        /// </summary>
        public static string Cmd(string s)
        {
            s = Lisp.StrCase((s ?? "").Trim(' '));
            return Lisp.Wcmatch(s, "C:*") ? s.Substring(2) : s;
        }

        /// <summary>
        /// (Agl:AliasName-p name): letters (capitals), digits, "-" and "_", one at least:
        /// </summary>
        public static bool NameOk(string s) =>
            !string.IsNullOrEmpty(s) && s.All(c => (c > 47 && c < 58) || (c > 64 && c < 91) || c == 45 || c == 95);

        /// <summary>
        /// (Agl:AliasRead): the aliases of the file in its order; an alias that is not a name, of
        /// no command, of itself, or given again is left out; none without the file or its columns:
        /// </summary>
        public static List<KeyValuePair<string, string>> Read(Bundle b)
        {
            var res = new List<KeyValuePair<string, string>>();
            var t = b.Read(b.UserFile(File(b)));
            if (t?.Header == null) return res;
            var keys = t.Header.Select(Key).ToList();
            int ial = keys.IndexOf("ALIAS"), icm = keys.IndexOf("COMMAND");
            if (ial < 0 || icm < 0) return res;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in t.Rows)
            {
                var row = Csv.Fit(r, keys.Count);
                string ali = Cmd(row[ial]), cmd = Cmd(row[icm]);
                if (Renamed.TryGetValue(cmd, out var now)) cmd = now;
                if (NameOk(ali) && cmd != "" && ali != cmd && seen.Add(ali))
                    res.Add(new KeyValuePair<string, string>(ali, cmd));
            }

            return res;
        }

        /// <summary>
        /// (Agl:AliasWrite lst): the aliases written to the user copy of the file, sorted by
        /// command then by alias (&lt; of AutoLISP: the codes of the characters). True once written:
        /// </summary>
        public static bool Write(Bundle b, IEnumerable<KeyValuePair<string, string>> lst)
        {
            var rows = new List<IList<string>> { new[] { "Alias", "Command" } };
            foreach (var p in lst.OrderBy(p => p.Value, StringComparer.Ordinal).ThenBy(p => p.Key, StringComparer.Ordinal))
                rows.Add(new[] { "C:" + p.Key, "C:" + p.Value });
            return b.Write(rows, b.UserFileW(File(b)));
        }

        /// <summary>
        /// (Agl:AliasesOf cmd lst): the aliases of the command cmd, sorted as acad_strlsort sorts
        /// them (Order):
        /// </summary>
        public static List<string> Of(string cmd, IEnumerable<KeyValuePair<string, string>> lst) =>
            lst.Where(p => p.Value == cmd).Select(p => p.Key).OrderBy(a => a, Order).ToList();

        private static int Rank(char c) =>
            c == '-' ? 0 : c == '_' ? 1 : c >= '0' && c <= '9' ? 2 + c - '0' : c >= 'A' && c <= 'Z' ? 12 + c - 'A' : 100 + c;
    }
}
