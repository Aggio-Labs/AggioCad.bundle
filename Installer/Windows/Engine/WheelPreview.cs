// WheelPreview.cs - AggioCad.Windows: the Display wheel drawn in the Settings window, its segments picked there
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
// The Display wheel as the Settings window shows it (Agl-Settings.xaml, Display wheel): the
// ring drawn from the lists of its segments (Slots: the names of their ComboBoxes, clockwise
// from the top; Count: the ComboBox of the number of segments, its items "4..." and "8"), each
// segment clicked opening the items of its list in a menu, the one picked set in the list (the
// list itself is hidden: its value is the one saved, by SettingsMore.cs). Drawn again whenever a
// list changes. Without AutoCAD (Shots), as in AutoCAD, it reads only the lists.
//
//   <agl:WheelPreview Slots="wh1,wh2,wh3,wh4,wh5,wh6,wh7,wh8" Count="whn"/>
//
// The segment says its item in two lines, as the wheel does (Wheel.cs): "Display colors:
// Plot style" -> Plot style / Colors; "Display colors (menu)" -> Colors / Menu.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AggioCad.Windows
{
    public class WheelPreview : Canvas
    {
        private const double Outer = 140;
        private const double Inner = 40;
        private const double Size = (2 * Outer) + 4;
        private const string Font = "Segoe Fluent Icons, Segoe MDL2 Assets";

        private readonly List<ComboBox> _lists = new List<ComboBox>();
        private ComboBox _count;
        private bool _wired;

        public WheelPreview()
        {
            Width = Size;
            Height = Size;
            Loaded += (s, e) => { if (Wire()) Draw(); };
        }

        public string Slots { get; set; }
        public string Count { get; set; }

        private bool Four => _count?.SelectedItem is string t && t.StartsWith("4", StringComparison.Ordinal);

        /// <summary>
        /// An item of the list in the two lines of a segment, and its icon:
        /// </summary>
        internal static (string Glyph, string Title, string Sub) Parts(string label)
        {
            if (string.IsNullOrEmpty(label) || label.StartsWith("(", StringComparison.Ordinal)) return (null, "Empty", "");
            string glyph = label.StartsWith("Scaled lineweights", StringComparison.Ordinal) ? "\uE76F"
                         : label.StartsWith("Display colors", StringComparison.Ordinal) ? "\uE790"
                         : label.StartsWith("Active phase", StringComparison.Ordinal) ? "\uE823"
                         : label.StartsWith("Auto-phase", StringComparison.Ordinal) ? "\uE945"
                         : label.StartsWith("Lineweight monitor", StringComparison.Ordinal) ? "\uE890" : null;
            if (label.EndsWith(" (menu)", StringComparison.Ordinal)) return (glyph, Short(label.Substring(0, label.Length - 7)), "Menu");
            if (label.EndsWith(" on or off", StringComparison.Ordinal))
                return (glyph, label.StartsWith("Lineweight monitor", StringComparison.Ordinal) ? "Monitor" : label.Substring(0, label.Length - 10), "On / off");
            int c = label.IndexOf(": ", StringComparison.Ordinal);
            if (c < 0) return (glyph, label, "");
            string value = label.Substring(c + 2);
            int dash = value.IndexOf(" - ", StringComparison.Ordinal);
            if (dash > 0) value = value.Substring(0, dash);
            return (glyph, value, Short(label.Substring(0, c)));
        }

        /// <summary>
        /// Drawn at its first layout too: the pictures of the docs (Shots) lay the content of a
        /// window out without showing it, so it is never Loaded.
        /// </summary>
        protected override Size MeasureOverride(Size constraint)
        {
            if (!_wired && Wire()) Draw();
            return base.MeasureOverride(constraint);
        }

        private static IEnumerable<ComboBox> Named(DependencyObject o)
        {
            if (o is ComboBox cb && !string.IsNullOrEmpty(cb.Name)) yield return cb;
            foreach (var child in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>())
                foreach (var c in Named(child)) yield return c;
        }

        /// <summary>
        /// The menu of the items of a list, the one picked set in it:
        /// </summary>
        private static void Pick(ComboBox list, FrameworkElement at)
        {
            if (list == null || !list.IsEnabled) return;
            var menu = new ContextMenu { PlacementTarget = at, Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
            for (int i = 0; i < list.Items.Count; i++)
            {
                int k = i;
                var item = new MenuItem { Header = Convert.ToString(list.Items[i], CultureInfo.InvariantCulture), IsCheckable = true, IsChecked = list.SelectedIndex == i };
                item.Click += (s, e) => list.SelectedIndex = k;
                menu.Items.Add(item);
            }

            menu.IsOpen = true;
        }

        private static string Short(string what) =>
            what == "Scaled lineweights" ? "Lineweights" : what == "Display colors" ? "Colors" : what == "Active phase" ? "Phase" : what;

        private static TextBlock Text(string text, double size, string brush, string font, bool bold = false)
        {
            var t = new TextBlock { Text = text, FontSize = size, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center };
            if (font != null) t.FontFamily = new FontFamily(font);
            if (bold) t.FontWeight = FontWeights.SemiBold;
            t.SetResourceReference(TextBlock.ForegroundProperty, brush);
            return t;
        }

        /// <summary>
        /// A sector of the ring between two angles (degrees clockwise from the top):
        /// </summary>
        private static Geometry Sector(double c, double a0, double a1)
        {
            Point P(double r, double a) => new Point(c + (r * Math.Sin(a * Math.PI / 180)), c - (r * Math.Cos(a * Math.PI / 180)));
            bool large = a1 - a0 > 180;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(P(Inner, a0), true, true);
                ctx.LineTo(P(Outer, a0), true, false);
                ctx.ArcTo(P(Outer, a1), new Size(Outer, Outer), 0, large, SweepDirection.Clockwise, true, false);
                ctx.LineTo(P(Inner, a1), true, false);
                ctx.ArcTo(P(Inner, a0), new Size(Inner, Inner), 0, large, SweepDirection.Counterclockwise, true, false);
            }

            g.Freeze();
            return g;
        }

        /// <summary>
        /// The lists found in the window (the top of the logical tree), followed; false when
        /// they are not there yet:
        /// </summary>
        private bool Wire()
        {
            if (_wired) return true;
            DependencyObject root = this;
            for (var up = LogicalTreeHelper.GetParent(root); up != null; up = LogicalTreeHelper.GetParent(up)) root = up;
            var all = Named(root).ToList();
            if (!all.Any(c => c.Name == (Count ?? "").Trim())) return false;
            foreach (var n in (Slots ?? "").Split(',').Select(x => x.Trim()))
                _lists.Add(all.FirstOrDefault(c => c.Name == n));
            _count = all.FirstOrDefault(c => c.Name == (Count ?? "").Trim());
            foreach (var c in _lists.Concat(new[] { _count }).Where(c => c != null))
                c.SelectionChanged += (s, e) => Draw();
            _wired = true;
            return true;
        }

        private void Draw()
        {
            Children.Clear();
            double c = Size / 2;
            int n = Four ? 4 : 8;
            double span = 360.0 / n;
            for (int k = 0; k < n; k++)
            {
                int slot = Four ? k * 2 : k;
                var list = slot < _lists.Count ? _lists[slot] : null;
                double a0 = (-span / 2) + (k * span), a1 = a0 + span;
                Segment(list, a0, a1, c);
            }

            var middle = new Ellipse { Width = 2 * (Inner - 6), Height = 2 * (Inner - 6), StrokeThickness = 1, IsHitTestVisible = false };
            middle.SetResourceReference(Shape.FillProperty, "Dyl.Surface");
            middle.SetResourceReference(Shape.StrokeProperty, "Dyl.BorderStrong");
            SetLeft(middle, c - Inner + 6);
            SetTop(middle, c - Inner + 6);
            Children.Add(middle);
            var x = Text("\uE711", 16, "Dyl.Muted", Font);
            Place(x, c, c, 40);
        }

        private void Segment(ComboBox list, double a0, double a1, double c)
        {
            var path = new Path { Data = Sector(c, a0, a1), StrokeThickness = 1, Cursor = System.Windows.Input.Cursors.Hand };
            path.SetResourceReference(Shape.FillProperty, "Dyl.Back");
            path.SetResourceReference(Shape.StrokeProperty, "Dyl.BorderStrong");
            path.MouseEnter += (s, e) => path.SetResourceReference(Shape.FillProperty, "Dyl.Hover");
            path.MouseLeave += (s, e) => path.SetResourceReference(Shape.FillProperty, "Dyl.Back");
            path.MouseLeftButtonUp += (s, e) => { e.Handled = true; Pick(list, path); };
            path.ToolTip = list == null ? null : "Click to choose what this segment does.";
            Children.Add(path);

            string label = list?.SelectedItem as string ?? "";
            var (glyph, title, sub) = Parts(label);
            double mid = (a0 + a1) / 2 * Math.PI / 180, r = (Inner + Outer) / 2;
            double x = c + (r * Math.Sin(mid)), y = c - (r * Math.Cos(mid));

            // the room across the segment: its chord, or the depth of the ring for a segment at
            // the left or the right, whose text runs along its radius:
            double chord = (2 * r * Math.Sin((a1 - a0) / 2 * Math.PI / 180)) - 8;
            double width = Math.Min(96, Math.Max(chord, Math.Abs(Math.Sin(mid)) * (Outer - Inner - 6)));
            var stack = new StackPanel { IsHitTestVisible = false, Width = width };
            if (glyph != null) stack.Children.Add(Text(glyph, 15, title == "Empty" ? "Dyl.Muted" : "Dyl.Text", Font));
            stack.Children.Add(Text(title, 12, title == "Empty" ? "Dyl.Muted" : "Dyl.Text", null, true));
            if (!string.IsNullOrEmpty(sub)) stack.Children.Add(Text(sub, 11, "Dyl.Muted", null));
            Place(stack, x, y, width);
        }

        private void Place(FrameworkElement e, double x, double y, double width)
        {
            e.Width = width;
            e.Measure(new Size(width, double.PositiveInfinity));
            SetLeft(e, x - (width / 2));
            SetTop(e, y - (e.DesiredSize.Height / 2));
            e.IsHitTestVisible = false;
            Children.Add(e);
        }
    }
}
