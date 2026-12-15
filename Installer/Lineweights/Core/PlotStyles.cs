// PlotStyles.cs - AggioCad.Lineweights.Core: the lineweights and colours of a plot style table
// (.ctb, .stb), read by Scaled lineweights and by Display colors (its Plot style mode)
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
// A plot style table is a text compressed with zlib after a header of 60 bytes (the line
// "PIAFILEVERSION_2.0,CTBVER1,compress", "pmzlibcodec", then three 32-bit numbers: the
// checksum, the length of the text and the length of what is compressed). The text holds
// blocks in braces:
//
//   aci_table_available=TRUE        (a .ctb: its styles are the colours 1 to 255)
//   plot_style{
//    0{                             (the index of the style: colour 1 in a .ctb)
//     name="Color_1                 (a value in quotes has no closing quote)
//     color=-1006632961             (its colour: -1 or 0xC3FFFFFF, the object's; else
//     mode_color=-1023410176         the red, green and blue of mode_color, the low 3 bytes)
//     color_policy=5                (bits: 1 dithering, 2 grayscale, 4 a named colour)
//     screen=100                    (the intensity, 0 white to 100 full)
//     lineweight=7                  (an index of custom_lineweight_table)
//     end_style=2                   (0 butt, 1 square, 2 round, 3 diamond, 4 the object's)
//     join_style=2                  (0 miter, 1 bevel, 2 round, 3 diamond, 5 the object's)
//    }
//   }
//   custom_lineweight_table{
//    0=0.0                          (millimetres, whatever units the editor shows)
//    ...
//   }
//
// A lineweight index that is not in the table (255) is "Use object lineweight".

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace AggioCad.Lineweights.Core
{
    public sealed class PlotStyle
    {
        public int Index;          // its place in the table (in a .ctb: the colour less one)
        public string Name;
        public int Lineweight;     // an index of the lineweight table (255: the object's)
        public int EndStyle = 4;
        public int JoinStyle = 5;
        public int Color = -1;     // as written: -1 or -1006632961, the object's colour
        public int? ModeColor;     // the colour chosen, its red, green and blue in the low 3 bytes
        public int ColorPolicy = 1;
        public int Screen = 100;

        /// <summary>
        /// The red, green and blue it plots in (0xRRGGBB), null for the object's colour.
        /// </summary>
        public int? Rgb => Color == -1 || Color == -1006632961 ? (int?)null : (ModeColor ?? Color) & 0xFFFFFF;

        /// <summary>
        /// Whether it plots its colour in grey.
        /// </summary>
        public bool Grayscale => (ColorPolicy & 2) != 0;
    }

    public sealed class PlotStyleTable
    {
        public readonly List<PlotStyle> Styles = new List<PlotStyle>();
        public readonly Dictionary<int, double> Lineweights = new Dictionary<int, double>();
        public bool ColorDependent;                       // .ctb
        private readonly Dictionary<string, PlotStyle> _byName = new Dictionary<string, PlotStyle>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, PlotStyle> _byIndex = new Dictionary<int, PlotStyle>();

        /// <summary>
        /// The table of a file, or an exception when it is not one.
        /// </summary>
        public static PlotStyleTable Read(string path) => Parse(Text(File.ReadAllBytes(path)));

        /// <summary>
        /// The text of the bytes of a file: what follows the header, uncompressed.
        /// </summary>
        public static string Text(byte[] bytes)
        {
            const int Header = 60;
            if (bytes == null || bytes.Length <= Header || Encoding.ASCII.GetString(bytes, 0, 15) != "PIAFILEVERSION_")
                throw new InvalidDataException("Not a plot style table");
            using (var input = new MemoryStream(bytes, Header, bytes.Length - Header))
            using (var z = new ZLibStream(input, CompressionMode.Decompress))
            using (var output = new MemoryStream())
            {
                z.CopyTo(output);

                // Latin-1: the names are written in the code page of Windows.
                return Encoding.Latin1.GetString(output.ToArray()).TrimEnd('\0');
            }
        }

        public static PlotStyleTable Parse(string text)
        {
            var t = new PlotStyleTable();
            var path = new List<string>();     // the names of the blocks we are in
            PlotStyle style = null;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim('\r', ' ', '\t');
                if (line.Length == 0) continue;
                if (line == "}")
                {
                    if (path.Count > 0) path.RemoveAt(path.Count - 1);
                    if (style != null && path.Count == 1) { t.Add(style); style = null; }
                    continue;
                }

                if (line.EndsWith("{", StringComparison.Ordinal))
                {
                    string name = line.Substring(0, line.Length - 1).Trim();
                    path.Add(name);
                    if (path.Count == 2 && path[0] == "plot_style" && int.TryParse(name, NumberStyles.Integer, CultureInfo.InvariantCulture, out int idx))
                        style = new PlotStyle { Index = idx };
                    continue;
                }

                int eq = line.IndexOf('=', StringComparison.Ordinal);
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                if (value.StartsWith("\"", StringComparison.Ordinal)) value = value.Substring(1).TrimEnd('"');
                string block = path.Count > 0 ? path[0] : "";
                if (path.Count == 0)
                {
                    if (key == "aci_table_available") t.ColorDependent = value.Equals("TRUE", StringComparison.OrdinalIgnoreCase);
                }
                else if (block == "custom_lineweight_table" && path.Count == 1)
                {
                    if (int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i)
                        && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double mm))
                        t.Lineweights[i] = mm;
                }
                else if (style != null && path.Count == 2)
                {
                    int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n);
                    switch (key)
                    {
                        case "name": style.Name = value; break;
                        case "lineweight": style.Lineweight = n; break;
                        case "end_style": style.EndStyle = n; break;
                        case "join_style": style.JoinStyle = n; break;
                        case "color": style.Color = n; break;
                        case "mode_color": style.ModeColor = n; break;
                        case "color_policy": style.ColorPolicy = n; break;
                        case "screen": style.Screen = n; break;
                    }
                }
            }

            return t;
        }

        /// <summary>
        /// The style of a colour (1 to 255) of a .ctb, or null.
        /// </summary>
        public PlotStyle OfColor(int aci) => ColorDependent && _byIndex.TryGetValue(aci - 1, out var s) ? s : null;

        /// <summary>
        /// The style of a name of a .stb, or null.
        /// </summary>
        public PlotStyle OfName(string name) => name != null && _byName.TryGetValue(name, out var s) ? s : null;

        private void Add(PlotStyle s)
        {
            Styles.Add(s);
            _byIndex[s.Index] = s;
            if (!string.IsNullOrEmpty(s.Name) && !_byName.ContainsKey(s.Name)) _byName[s.Name] = s;
        }

        /// <summary>
        /// The lineweight of a style in millimetres, or null for "Use object lineweight" (an
        /// index that is not in the table, 255) or no style.
        /// </summary>
        public double? Millimetres(PlotStyle s) =>
            s != null && Lineweights.TryGetValue(s.Lineweight, out double mm) ? mm : (double?)null;
    }
}
