// SettingsColors.cs - AggioCad.Windows: the colours of Display colors in the Settings window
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
// The Display colors window (Res\Agl-Settings-DisplayColors.xaml), opened from the Display
// window of the Settings: the colour of each code of each mode, the rows of
// Res\DisplayColors.csv (Mode,Code,Color; its user copy when there is one), read by
// AggioCad.DisplayColors.dll (Installer\DisplayColors\Core\Modes.cs says how). They are given to
// the window as the list of rows dcr (mode label, code, color, description), the description of
// each code read from the layer standard (Res\AEC\Standard: Dd1, Dd2, Major, Phase) in the
// language of AggioCad, and written by Save when they changed (SettingsWindow.cs), the plugin
// told by the Lisp (dcl in DynalispSettingsPending: (Agl:DisplayColors "Apply")).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AggioCad.Core.Data;

namespace AggioCad.Windows
{
    internal static class SettingsColors
    {
        public const string Key = "dcr";
        public const string Mode = "dmo";
        public const string Filter = "flt";

        /// <summary>
        /// The modes that have colours of their own (key label), as Settings.DisplayColors:
        /// </summary>
        private static IEnumerable<(string Key, string Label)> Modes =>
            Settings.DisplayColors.Where(m => m.Key != "PlotStyle");

        public static string File(string res) => Path.Combine(res, "DisplayColors.csv");

        /// <summary>
        /// The rows (mode key, code, color) of a file, in its order, without its header; none when
        /// it cannot be read:
        /// </summary>
        public static List<string[]> Read(Bundle b, string path)
        {
            var res = new List<string[]>();
            var t = b.Read(path);
            if (t?.Header == null) return res;
            int cm = Col(t.Header, "Mode"), cc = Col(t.Header, "Code"), cl = Col(t.Header, "Color");
            if (cm < 0 || cc < 0 || cl < 0) return res;
            foreach (var r in t.Rows)
            {
                string m = Cell(r, cm), c = Cell(r, cc);
                if (c.Length == 0 || !Modes.Any(x => string.Equals(x.Key, m, StringComparison.OrdinalIgnoreCase))) continue;
                res.Add(new[] { Modes.First(x => string.Equals(x.Key, m, StringComparison.OrdinalIgnoreCase)).Key, c, Cell(r, cl) });
            }

            return res;
        }

        public static bool Same(List<string[]> a, List<string[]> b) =>
            a.Count == b.Count && a.Zip(b, (x, y) => x.SequenceEqual(y)).All(s => s);

        /// <summary>
        /// The rows, the defaults (Reset), the new row and the modes given to the window; its
        /// filter on the mode chosen (key, null: none):
        /// </summary>
        public static void Give(Session s, Bundle b, string res, List<string[]> rows, string mode, string lang)
        {
            var desc = Descriptions(b, res, lang);
            List<string> Row(string[] r) => new List<string>
            {
                Label(r[0]), r[1], r[2],
                r[1] == "*" ? "Other layers" : r[1] == "-" && r[0] == "Phase" ? "Unphased" :
                desc.TryGetValue(r[0] + "|" + r[1].ToUpperInvariant(), out var d) ? d : "",
            };
            s.Rows[Key + "/rows"] = rows.Select(r => Row(r).ToArray()).ToList();
            s.Rows[Key + "/defs"] = Read(b, File(res)).Select(r => Row(r).ToArray()).ToList();
            string first = mode != null && Modes.Any(m => m.Key == mode) ? mode : Modes.First().Key;
            s.Rows[Key + "/new"] = new List<string[]> { new[] { Label(first), "", "", "" } };
            s.Lists[Mode] = Modes.Select(m => m.Label).ToList();
            s.Values[Filter] = mode != null && Modes.Any(m => m.Key == mode) ? Label(mode) : "";
        }

        private static int Col(string[] head, string name) =>
            Array.FindIndex(head, h => string.Equals((h ?? "").Trim().Trim('﻿', '"'), name, StringComparison.OrdinalIgnoreCase));

        private static string Cell(string[] r, int i) => i < r.Length ? (r[i] ?? "").Trim() : "";

        /// <summary>
        /// The rows (mode key, code, color) of the window: a code given twice in a mode keeps its
        /// first row, as the plugin reads it.
        /// </summary>
        public static List<string[]> Got(Session s)
        {
            var res = new List<string[]>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!s.Rows.TryGetValue(Key + "/rows", out var rows)) return null;
            foreach (var r in rows)
            {
                string label = r.Length > 0 ? r[0] : "", code = r.Length > 1 ? (r[1] ?? "").Trim() : "", col = r.Length > 2 ? (r[2] ?? "").Trim() : "";
                var m = Modes.FirstOrDefault(x => x.Label == label).Key;
                if (m == null || code.Length == 0 || !seen.Add(m + "|" + code)) continue;
                res.Add(new[] { m, code, col });
            }

            return res;
        }

        /// <summary>
        /// The rows written, their header first:
        /// </summary>
        public static bool Write(Bundle b, string res, List<string[]> rows) =>
            b.Write(new[] { new[] { "Mode", "Code", "Color" } }.Concat(rows).ToList(), b.UserFileW(File(res)));

        private static string Label(string key) => Modes.FirstOrDefault(m => m.Key == key).Label ?? key;

        /// <summary>
        /// The description of each code of the layer standard ("Designator|A", "MajorGroup|WALL",
        /// "Phase|E"), in the language lang ("fr") when the file has it:
        /// </summary>
        private static Dictionary<string, string> Descriptions(Bundle b, string res, string lang)
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            void Add(string mode, string file)
            {
                try
                {
                    var t = b.Read(b.UserFile(Path.Combine(res, "AEC", "Standard", file)));
                    if (t?.Header == null) return;
                    int code = Col(t.Header, "Abbreviation"), en = Col(t.Header, "Description"),
                        loc = lang != null && lang != "en" ? Col(t.Header, "Description." + lang) : -1;
                    if (code < 0 || en < 0) return;
                    foreach (var r in t.Rows)
                    {
                        string c = Cell(r, code).ToUpperInvariant();
                        string text = loc >= 0 && Cell(r, loc).Length > 0 ? Cell(r, loc) : Cell(r, en);
                        if (c.Length > 0 && !d.ContainsKey(mode + "|" + c)) d[mode + "|" + c] = text;
                    }
                }
                catch (Exception) { }
            }

            Add("Designator", "Dd1.csv");
            Add("Designator", "Dd2.csv");
            Add("MajorGroup", "Major.csv");
            Add("Phase", "Phase.csv");
            return d;
        }
    }
}
