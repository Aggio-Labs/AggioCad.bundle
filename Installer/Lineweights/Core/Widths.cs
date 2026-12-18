// Widths.cs - AggioCad.Lineweights.Core: the width of a lineweight in the units of a drawing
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
// A lineweight is a width on paper, in millimetres. Shown at the scale of the drawing, it is
// that width on paper times the scale, in the units of the drawing, worked out as AutoCAD
// does for annotative text: an annotation scale (or the scale of a viewport) gives so many
// drawing units for one paper unit, and the paper unit is the millimetre in a metric drawing
// (MEASUREMENT 1), the inch in an imperial one. So 0.35 mm at 1:50 in a drawing in
// millimetres is 17.5, and at 1/4" = 1'-0" (48) in a drawing in inches 0.661.

using System.Globalization;

namespace AggioCad.Lineweights.Core
{
    public static class Widths
    {
        /// <summary>
        /// The width in drawing units of a lineweight in millimetres, for a scale given as the
        /// drawing units for one paper unit (DrawingUnits / PaperUnits of an annotation scale,
        /// 1 / CustomScale of a viewport, 1 in paper space).
        /// </summary>
        public static double Of(double millimetres, double drawingPerPaper, bool metric)
        {
            if (millimetres <= 0 || drawingPerPaper <= 0 || double.IsNaN(drawingPerPaper) || double.IsInfinity(drawingPerPaper)) return 0;
            double paper = metric ? millimetres : millimetres / 25.4;
            return paper * drawingPerPaper;
        }

        /// <summary>
        /// The millimetres of a lineweight of AutoCAD (LineWeight: hundredths of a millimetre,
        /// 0 to 211), or null for ByLayer (-1), ByBlock (-2), Default (-3) or another value.
        /// </summary>
        public static double? Millimetres(int lineweight) =>
            lineweight >= 0 && lineweight <= 211 ? lineweight / 100.0 : (double?)null;

        /// <summary>
        /// The lineweight chosen for layer 0 or for the layers that do not plot
        /// (DynalispScaledLineweightsLayer0, ...NoPlot: hundredths of a millimetre, "0" to
        /// "211"); null when not set or not one: their own lineweight.
        /// </summary>
        public static int? Chosen(string setting) =>
            int.TryParse((setting ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int v) && v >= 0 && v <= 211
                ? v : (int?)null;

        /// <summary>
        /// A layer that never plots, whatever its Plot says: Defpoints (an xref's too).
        /// </summary>
        public static bool NeverPlots(string layer)
        {
            if (string.IsNullOrEmpty(layer)) return false;
            int bar = layer.LastIndexOf('|');
            return string.Equals(bar >= 0 ? layer.Substring(bar + 1) : layer, "Defpoints", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
