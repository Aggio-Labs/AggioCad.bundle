// Box.cs - AggioCad.Lineweights: the box of the Lineweight monitor, beside the cursor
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
// A small window without title bar, see through as the Gallery (its background at 88 %,
// rounded, in the brushes of the windows of AggioCad: AggioCad.Windows.Theme.Brushes by
// reflection, the dark or light theme of AutoCAD, COLORTHEME), that the mouse goes through
// (WS_EX_TRANSPARENT) and that never takes the focus (WS_EX_NOACTIVATE): a swatch of the colour
// the object is shown in, its kind and the blocks it is in, then a row per property. Moved
// beside the cursor at each move (in pixels of the screen, SetWindowPos, kept on the screen of
// the cursor), hidden with no object under the cursor and when the cursor leaves the drawing
// (a check every 150 ms: no move of the PointMonitor while the cursor moved).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Lineweights
{
    public static class Box
    {
        private static Window _w;
        private static Border _swatch;
        private static TextBlock _title;
        private static Grid _rows;
        private static nint _hwnd;
        private static DispatcherTimer _timer;
        private static Monitor.Reading _shown;
        private static POINT _last;                  // the cursor at the last move of the PointMonitor
        private static DateTime _lastTime;
        private static Brush _text;
        private static Brush _muted;

        /// <summary>
        /// The monitor turned on: the check that hides the box when the cursor leaves the drawing.
        /// </summary>
        public static void Start()
        {
            if (_timer != null) return;
            _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(150) };
            _timer.Tick += (s, e) => Check();
            _timer.Start();
        }

        /// <summary>
        /// The monitor turned off: the box closed.
        /// </summary>
        public static void Stop()
        {
            _timer?.Stop();
            _timer = null;
            Hide();
            try { _w?.Close(); } catch { }
            _w = null;
            _shown = null;
        }

        /// <summary>
        /// A move of the PointMonitor: where the cursor is now.
        /// </summary>
        public static void Moved()
        {
            GetCursorPos(out _last);
            _lastTime = DateTime.UtcNow;
        }

        /// <summary>
        /// No object under the cursor, a command running, or the cursor out of the drawing.
        /// </summary>
        public static void Hide()
        {
            if (_w != null && _w.IsVisible) _w.Hide();
        }

        /// <summary>
        /// Shows the reading beside the cursor (its content redone only when it changed).
        /// </summary>
        public static void Show(Monitor.Reading r)
        {
            if (_w == null) Make();
            if (!ReferenceEquals(r, _shown))
            {
                Fill(r);
                _shown = r;
                _w.UpdateLayout();
            }

            // WPF shows a window at its Left and Top (top left of the screen when not set), not
            // where SetWindowPos put the hidden window: they are set to the place of the cursor
            // first, then the window is placed again once shown, at its real size.
            if (!_w.IsVisible)
            {
                var (x, y) = Where();
                double scale = 1;
                try { scale = VisualTreeHelper.GetDpi(_w).DpiScaleX; } catch { }
                if (scale <= 0) scale = 1;
                _w.Left = x / scale;
                _w.Top = y / scale;
                _w.Show();
            }

            Place();
        }

        /// <summary>
        /// Every 150 ms while the monitor is on.
        /// </summary>
        private static void Check()
        {
            if (_w == null || !_w.IsVisible) return;
            GetCursorPos(out var p);

            // The cursor moved with no move of the PointMonitor: it left the drawing.
            if ((p.X != _last.X || p.Y != _last.Y) && (DateTime.UtcNow - _lastTime).TotalMilliseconds > 120) Hide();
        }

        /// <summary>
        /// The window, made once while the monitor is on, in the theme of AutoCAD then.
        /// </summary>
        private static void Make()
        {
            bool dark = true;
            try { dark = Convert.ToInt32(AcApp.GetSystemVariable("COLORTHEME"), CultureInfo.InvariantCulture) == 0; } catch { }
            var brushes = Brushes(dark);
            Brush B(string key, string fallback) =>
                brushes != null && brushes.Contains("Dyl." + key) ? (Brush)brushes["Dyl." + key]
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString(fallback));
            var back = B("Back", dark ? "#232323" : "#E9ECEF");
            var border = B("Muted", dark ? "#AFAFAF" : "#5F6B7A");
            _text = B("Text", dark ? "#EBEBEB" : "#1F2933");
            _muted = B("Muted", dark ? "#AFAFAF" : "#5F6B7A");

            _swatch = new Border
            {
                Width = 30, Height = 30, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 1, 10, 0),
                BorderThickness = new Thickness(1), BorderBrush = border, VerticalAlignment = VerticalAlignment.Top,
            };
            _title = new TextBlock { FontWeight = FontWeights.SemiBold, Foreground = _text, Margin = new Thickness(0, 0, 0, 3) };
            _rows = new Grid();
            _rows.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _rows.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var text = new StackPanel();
            text.Children.Add(_title);
            text.Children.Add(_rows);
            var line = new DockPanel();
            DockPanel.SetDock(_swatch, Dock.Left);
            line.Children.Add(_swatch);
            line.Children.Add(text);
            var grid = new Grid();
            grid.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(8), Background = back, BorderBrush = border, BorderThickness = new Thickness(1), Opacity = 0.88,
            });
            grid.Children.Add(new Border { Padding = new Thickness(10, 8, 12, 8), Child = line });

            _w = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = System.Windows.Media.Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Focusable = false,
                IsHitTestVisible = false, SizeToContent = SizeToContent.WidthAndHeight, Topmost = false,
                FontFamily = new FontFamily("Segoe UI"), FontSize = 12, Content = grid,
                UseLayoutRounding = true, SnapsToDevicePixels = true, WindowStartupLocation = WindowStartupLocation.Manual,
            };
            TextOptions.SetTextFormattingMode(_w, TextFormattingMode.Display);
            var helper = new WindowInteropHelper(_w);
            try { helper.Owner = AcApp.MainWindow.Handle; } catch { }
            _hwnd = helper.EnsureHandle();
            const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
            SetWindowLong(_hwnd, GWL_EXSTYLE, GetWindowLong(_hwnd, GWL_EXSTYLE) | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        }

        /// <summary>
        /// The brushes of the windows of AggioCad (AggioCad.Windows.Theme.Brushes), null when
        /// that plugin is not loaded.
        /// </summary>
        private static ResourceDictionary Brushes(bool dark)
        {
            try
            {
                var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "AggioCad.Windows");
                var m = a?.GetType("AggioCad.Windows.Theme")?.GetMethod("Brushes", BindingFlags.Public | BindingFlags.Static);
                return m?.Invoke(null, new object[] { dark }) as ResourceDictionary;
            }
            catch { return null; }
        }

        /// <summary>
        /// The swatch, the title and a row per property.
        /// </summary>
        private static void Fill(Monitor.Reading r)
        {
            _title.Text = r.Title;
            if (r.Swatch >= 0)
            {
                _swatch.Background = new SolidColorBrush(Color.FromRgb((byte)(r.Swatch >> 16), (byte)(r.Swatch >> 8), (byte)r.Swatch));
                _swatch.Visibility = Visibility.Visible;
            }
            else
            {
                _swatch.Visibility = Visibility.Collapsed;
            }

            _rows.Children.Clear();
            _rows.RowDefinitions.Clear();
            int i = 0;
            foreach (var kv in r.Rows)
            {
                _rows.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var k = new TextBlock { Text = kv.Key, Foreground = _muted, Margin = new Thickness(0, 0, 10, 0) };
                var v = new TextBlock { Text = kv.Value, Foreground = _text, MaxWidth = 420, TextWrapping = TextWrapping.Wrap };
                Grid.SetRow(k, i);
                Grid.SetRow(v, i);
                Grid.SetColumn(v, 1);
                _rows.Children.Add(k);
                _rows.Children.Add(v);
                i++;
            }
        }

        /// <summary>
        /// Beside the cursor, below and right of it, kept on its screen (above or left of it
        /// near an edge).
        /// </summary>
        private static void Place()
        {
            if (_hwnd == nint.Zero) return;
            var (x, y) = Where();
            const uint SWP_NOSIZE = 0x1, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;
            SetWindowPos(_hwnd, nint.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
        }

        /// <summary>
        /// Where the box goes, in screen pixels: beside the cursor, on the other side near an
        /// edge of the screen.
        /// </summary>
        private static (int X, int Y) Where()
        {
            GetCursorPos(out var p);
            GetWindowRect(_hwnd, out var r);
            int w = r.Right - r.Left, h = r.Bottom - r.Top;
            const int gap = 18;
            int x = p.X + gap, y = p.Y + gap;
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (GetMonitorInfo(MonitorFromPoint(p, 2), ref mi))
            {
                if (x + w > mi.rcWork.Right) x = p.X - gap - w;
                if (y + h > mi.rcWork.Bottom) y = p.Y - gap - h;
                x = Math.Max(mi.rcWork.Left, x);
                y = Math.Max(mi.rcWork.Top, y);
            }

            return (x, y);
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT p);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(nint hwnd, out RECT r);

        [DllImport("user32.dll")]
        private static extern nint MonitorFromPoint(POINT p, uint flags);

        [DllImport("user32.dll")]
        private static extern bool GetMonitorInfo(nint monitor, ref MONITORINFO mi);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(nint hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(nint hwnd, int index, int value);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X;
public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left;
public int Top;
public int Right;
public int Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO { public int cbSize; public RECT rcMonitor;
public RECT rcWork; public uint dwFlags; }
    }
}
