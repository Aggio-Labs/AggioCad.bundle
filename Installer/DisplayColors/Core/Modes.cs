// Modes.cs - AggioCad.DisplayColors.Core: the colour a layer is shown in, by mode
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
// The modes of Display colors (the DynalispDisplayColors user setting):
//   ByLayer     nothing changed (the default)
//   PlotStyle   the colour each object plots in with the plot style table of the layout
//               (.ctb by its colour, .stb by its plot style): its pen, in grey when the style
//               says so and lighter when it is screened; black shown in colour 7, black on a
//               light background and white on a dark one (Plotted)
//   Designator  the colour of the discipline designator of its layer (A-Wall: A)
//   MajorGroup  the colour of the major group of its layer (A-Wall-Full: Wall)
//   Phase       the colour of the status of its layer (A-Wall-Full-N: N)
// A layer name is read as Conventions\LayerNaming.htm writes it: the designator (1 or 2
// letters), the major group (4 characters), the minor groups, the status (1 character); the
// name of an xref layer without its xref (Plan|A-Wall). The colours of each code are the rows
// of Res\DisplayColors.csv (Mode,Code,Color), its user copy when there is one:
//   - a designator of 2 letters takes its own row, else the row of its first letter (AD, A);
//   - the code * is every layer whose code has no row, or that is not named as the standard
//     says (0, Defpoints, Walls), the code - the layers without a status (Phase only);
//   - a Color is an index of AutoCAD (1 to 255) or a true colour (r,g,b as the windows write it,
//     or #RRGGBB); empty, the object keeps its own colour.
// In every mode, Plot style too, layer 0 and the layers that do not plot (Plot off, and
// Defpoints, which never plots) may be shown otherwise than the mode says (Rule): in the colour
// of the mode, in their own colour, or in a colour chosen (Samuel, 2026-12-17).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AggioCad.DisplayColors.Core
{
    public enum Mode { ByLayer, PlotStyle, Designator, MajorGroup, Phase }

    /// <summary>
    /// What layer 0 or the layers that do not plot are shown in, whatever the mode: the colour
    /// of the mode (Mode, the default), their own (Own) or a colour chosen (Paint).
    /// </summary>
    public enum RuleKind { Mode, Own, Paint }

    public static class Modes
    {
        public const string Other = "*";

        public const string Unphased = "-";
        /// <summary>
        /// A layer that never plots: Defpoints (whatever its Plot says), the layer AutoCAD
        /// puts the definition points of dimensions on.
        /// </summary>
        public static bool NeverPlots(string layer)
        {
            if (string.IsNullOrEmpty(layer)) return false;
            int bar = layer.LastIndexOf('|');
            return string.Equals(bar >= 0 ? layer.Substring(bar + 1) : layer, "Defpoints", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The mode of a value of DynalispDisplayColors, ByLayer for an empty or unknown one.
        /// </summary>
        public static Mode Parse(string s)
        {
            // Black and White, the first mode, became Plot style (Samuel, 2026-12-14):
            if (string.Equals((s ?? "").Trim(), "BlackWhite", StringComparison.OrdinalIgnoreCase)) return Mode.PlotStyle;
            foreach (Mode m in Enum.GetValues(typeof(Mode)))
                if (string.Equals(m.ToString(), (s ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) return m;
            return Mode.ByLayer;
        }

        /// <summary>
        /// The fields of a layer name as the standard writes it, null when it is not one: the
        /// designator, the major group and the status ("" when it has none). The xref is left out.
        /// </summary>
        public static (string Designator, string Major, string Status)? Fields(string layer)
        {
            if (string.IsNullOrEmpty(layer)) return null;
            int bar = layer.LastIndexOf('|');
            if (bar >= 0) layer = layer.Substring(bar + 1);
            var f = layer.Split('-');
            if (f.Length < 2) return null;
            string dd = f[0], mj = f[1];
            if (dd.Length < 1 || dd.Length > 2 || !IsLetters(dd) || mj.Length != 4) return null;
            string st = f.Length >= 3 && f[f.Length - 1].Length == 1 ? f[f.Length - 1] : "";
            return (dd.ToUpperInvariant(), mj, st.ToUpperInvariant());
        }

        /// <summary>
        /// The colour a layer is shown in, in a mode, with the colours of table; null: its own.
        /// </summary>
        public static Paint Of(Mode mode, string layer, ColorTable table)
        {
            switch (mode)
            {
                case Mode.ByLayer:
                case Mode.PlotStyle: return null;     // by object, not by layer (Plotted)
            }

            var rows = table?.Of(mode);
            if (rows == null) return null;
            var f = Fields(layer);
            Paint p;
            if (f == null) return rows.TryGetValue(Other, out p) ? p : null;
            var (dd, mj, st) = f.Value;
            switch (mode)
            {
                case Mode.Designator:
                    if (rows.TryGetValue(dd, out p)) return p;
                    if (dd.Length == 2 && rows.TryGetValue(dd.Substring(0, 1), out p)) return p;
                    break;
                case Mode.MajorGroup:
                    if (rows.TryGetValue(mj, out p)) return p;
                    break;
                case Mode.Phase:
                    if (rows.TryGetValue(st.Length == 0 ? Unphased : st, out p)) return p;
                    break;
            }

            return rows.TryGetValue(Other, out p) ? p : null;
        }

        /// <summary>
        /// The colour an object is shown in by the Plot style mode: the colour it plots in
        /// (pen, 0xRRGGBB; null: the colour of the object, rgb), in grey (its luminance) when
        /// grayscale, screened toward white (screen: 0 white to 100 full). An object in colour 7
        /// with the object's colour plots black. Black is shown in colour 7 (black on a light
        /// background, white on a dark one), as the paper shows it; a screened black stays grey.
        /// </summary>
        public static Paint Plotted(int? pen, int rgb, bool aci7, bool grayscale, int screen)
        {
            int c = pen ?? (aci7 ? 0 : rgb);
            int r = (c >> 16) & 255, g = (c >> 8) & 255, b = c & 255;
            if (grayscale) r = g = b = (int)Math.Round((0.299 * r) + (0.587 * g) + (0.114 * b));
            if (screen < 100)
            {
                int k = Math.Max(0, screen);
                r = 255 - ((255 - r) * k / 100);
                g = 255 - ((255 - g) * k / 100);
                b = 255 - ((255 - b) * k / 100);
            }

            if (r == 0 && g == 0 && b == 0) return Paint.White;
            return new Paint { R = (byte)r, G = (byte)g, B = (byte)b };
        }

        private static bool IsLetters(string s)
        {
            foreach (char c in s) if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))) return false;
            return true;
        }
    }

    /// <summary>
    /// A colour to show: an index of AutoCAD (Aci) or a true colour (R, G, B, Aci 0).
    /// </summary>
    public sealed class Paint
    {
        public static readonly Paint White = new Paint { Aci = 7 };

        public int Aci;
        public byte R;
        public byte G;
        public byte B;

        public bool True => Aci == 0;

        /// <summary>
        /// "1" to "255", "r,g,b" or "#RRGGBB"; null for an empty or unknown value (the object
        /// keeps its own colour).
        /// </summary>
        public static Paint Parse(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0) return null;
            if (s[0] == '#' && s.Length == 7
                && int.TryParse(s.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
                return new Paint { R = (byte)(rgb >> 16), G = (byte)(rgb >> 8), B = (byte)rgb };
            var f = s.Split(',');
            if (f.Length == 3)
            {
                var c = new int[3];
                for (int i = 0; i < 3; i++)
                    if (!int.TryParse(f[i].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out c[i]) || c[i] > 255) return null;
                return new Paint { R = (byte)c[0], G = (byte)c[1], B = (byte)c[2] };
            }

            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int aci) && aci >= 1 && aci <= 255)
                return new Paint { Aci = aci };
            return null;
        }

        public override string ToString() =>
            True ? R + "," + G + "," + B : Aci.ToString(CultureInfo.InvariantCulture);
    }

    public sealed class Rule
    {
        public static readonly Rule ByMode = new Rule();

        public RuleKind Kind;
        public Paint Paint;        // the colour chosen (Kind Paint)

        /// <summary>
        /// The rule of two settings: own "1", their own colour (as Keep non-plotting layers
        /// wrote it); else color, a colour chosen; else (empty or not a colour) the colour of
        /// the mode.
        /// </summary>
        public static Rule Parse(string own, string color)
        {
            if ((own ?? "").Trim() == "1") return new Rule { Kind = RuleKind.Own };
            var p = Paint.Parse(color);
            return p == null ? ByMode : new Rule { Kind = RuleKind.Paint, Paint = p };
        }

        /// <summary>
        /// The colour an object of such a layer is shown in, given the colour of the mode
        /// (null: its own).
        /// </summary>
        public Paint Of(Paint byMode) =>
            Kind == RuleKind.Own ? null : Kind == RuleKind.Paint ? Paint : byMode;

        public override string ToString() =>
            Kind == RuleKind.Own ? "own" : Kind == RuleKind.Paint ? Paint.ToString() : "mode";
    }

    /// <summary>
    /// The colours of each mode, the rows of DisplayColors.csv (Mode,Code,Color).
    /// </summary>
    public sealed class ColorTable
    {
        private readonly Dictionary<Mode, Dictionary<string, Paint>> _rows = new Dictionary<Mode, Dictionary<string, Paint>>();

        /// <summary>
        /// The table of a text: its header names the columns Mode, Code and Color (in any order,
        /// any case), divided by commas, semicolons or tabs (Agl:CsvWrite writes the list
        /// separator of Windows). A row of an unknown mode is left out; a code is compared without
        /// its case; a code given twice keeps its first row.
        /// </summary>
        public static ColorTable Parse(string text)
        {
            var t = new ColorTable();
            if (string.IsNullOrEmpty(text)) return t;
            var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
            if (lines.Length == 0) return t;
            string head = lines[0].TrimStart('﻿');
            char sep = head.IndexOf(';', StringComparison.Ordinal) >= 0 ? ';' : head.IndexOf('\t', StringComparison.Ordinal) >= 0 ? '\t' : ',';
            var names = Split(head, sep);
            int cm = names.FindIndex(n => n.Equals("Mode", StringComparison.OrdinalIgnoreCase));
            int cc = names.FindIndex(n => n.Equals("Code", StringComparison.OrdinalIgnoreCase));
            int cl = names.FindIndex(n => n.Equals("Color", StringComparison.OrdinalIgnoreCase));
            if (cm < 0 || cc < 0 || cl < 0) return t;
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                var row = Split(lines[i], sep);
                string ms = Cell(row, cm), code = Cell(row, cc);
                var mode = Modes.Parse(ms);
                if (mode == Mode.ByLayer || mode == Mode.PlotStyle || code.Length == 0) continue;
                if (!t._rows.TryGetValue(mode, out var rows))
                    t._rows[mode] = rows = new Dictionary<string, Paint>(StringComparer.OrdinalIgnoreCase);
                if (!rows.ContainsKey(code)) rows[code] = Paint.Parse(Cell(row, cl));
            }

            return t;
        }

        public Dictionary<string, Paint> Of(Mode m) => _rows.TryGetValue(m, out var r) ? r : null;

        /// <summary>
        /// The table of a file (UTF-8, else the ANSI code page of Windows as Agl:CsvWrite
        /// writes it; the codes and colours are ASCII either way), an empty one when it cannot be
        /// read.
        /// </summary>
        public static ColorTable Read(string path)
        {
            try
            {
                if (path == null || !File.Exists(path)) return new ColorTable();
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var sr = new StreamReader(fs, new UTF8Encoding(false), true))
                    return Parse(sr.ReadToEnd());
            }
            catch (IOException) { return new ColorTable(); }
            catch (UnauthorizedAccessException) { return new ColorTable(); }
        }

        private static string Cell(List<string> row, int i) => i < row.Count ? row[i].Trim().Trim('"').Trim() : "";

        /// <summary>
        /// A line of CSV divided by sep, the quotes of a cell kept out ("a,b" is one cell).
        /// </summary>
        private static List<string> Split(string line, char sep)
        {
            var res = new List<string>();
            var cur = new StringBuilder();
            bool q = false;
            foreach (char c in line)
            {
                if (c == '"')
                {
                    q = !q;
                }
                else if (c == sep && !q) { res.Add(cur.ToString()); cur.Clear(); }
                else
                {
                    cur.Append(c);
                }
            }

            res.Add(cur.ToString());
            return res;
        }
    }
}
