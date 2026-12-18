// Wheel.cs - AggioCad.Windows: the Display wheel, quick display choices in a ring at the cursor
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
// A ring of segments shown around the cursor, as the radial menu of a 3D mouse (Samuel,
// 2026-12-16): each segment is a choice set in Agl-Settings > Display > Display wheel, 8 of them
// clockwise from the top, or the 4 of the top, right, bottom and left
// (DynalispDisplayWheelSegments "4" or "8"; DynalispDisplayWheelSlot1 to 8, see WheelItems):
//
//   slw, dcl, phs     a menu: Scaled lineweights, Display colors, the active phase; picked, its
//                     values fill the ring, the current one marked, and the middle goes back
//   slw:Key, dcl:Key  a value of Scaled lineweights or of Display colors ("" not set)
//   phs:Code          a phase made active ("" none)
//   aph, lwm          Auto-phase, the Lineweight monitor, turned on or off
//   -                 nothing
//
// The menu of the phases lists None and the phases of DynalispDisplayWheelPhases (codes divided
// by commas, E,D,N,T,F by default), and the active phase when it is not one of them.
//
// A segment clicked is applied at the command line of the drawing ((Agl:WheelDo what value) of
// AggioCad.mnl: the setters of the Settings window and of Layer Phase), at once when AutoCAD
// waits for a command, else once the command ends (AutoCAD idle). The middle closes the ring (in
// a menu: back to the ring), as Escape does, or a click outside it (that click does nothing
// else). Scaled lineweights and Display colors are greyed out while Display is off.
//
// Opened by Agl-DisplayWheel ((Agl:DisplayWheel)) and by its shortcut, when one is set
// (DynalispDisplayWheelKey, Ctrl+W while not set, "None": no shortcut): a key with its modifiers
// ("Ctrl+Shift+W", "F9") or a button of the mouse ("Mouse Back", "Mouse Forward",
// "Ctrl+Mouse Middle"), as the box of the Settings window writes it (Win.Shortcut). It is
// caught in the message loop of AutoCAD (Application.PreTranslateMessage) before AutoCAD sees
// it, so it wins over a shortcut of AutoCAD with the same keys; only in the main window of
// AutoCAD (the drawing, the command line, the ribbon) while no dialog is open, never in a
// palette floating or a window of its own. Held down and released over a segment after
// 300 ms, it picks that segment (as a marking menu); released sooner, the ring stays open for
// a click. Pressed again, it closes the ring.
//
// Drawn as the box of the Lineweight monitor (Box.cs of AggioCad.Lineweights): a window without
// title bar, see through, in the Dyl.* brushes of the windows (Theme.Brushes: COLORTHEME and the
// look of the Interface), that never takes the focus (WS_EX_NOACTIVATE), so the keyboard stays
// with AutoCAD; its corners outside the ring let the clicks through.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using AggioCad.Core.Data;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using HostApplicationServices = Autodesk.AutoCAD.DatabaseServices.HostApplicationServices;
using ResultBuffer = Autodesk.AutoCAD.DatabaseServices.ResultBuffer;

[assembly: CommandClass(typeof(AggioCad.Windows.WheelLisp))]

namespace AggioCad.Windows
{
    /// <summary>
    /// The choices of the segments, shared by the wheel and the Settings window (SettingsMore.cs):
    /// </summary>
    public static class WheelItems
    {
        public const string Key = "DynalispDisplayWheelKey";
        public const string Segments = "DynalispDisplayWheelSegments";
        public const string PhasesEnv = "DynalispDisplayWheelPhases";
        public const string Empty = "-";
        public const string DefaultPhases = "E,D,N,T,F";

        /// <summary>
        /// The shortcut while the user has not set one (Samuel, 2026-12-16; it wins over Ctrl+W of
        /// AutoCAD, Selection cycling), and the value written when the user clears it:
        /// </summary>
        public const string DefaultKey = "Ctrl+W";
        public const string NoKey = "None";

        /// <summary>
        /// The places of the 8 segments, clockwise from the top (4 segments: 0, 2, 4, 6):
        /// </summary>
        public static readonly string[] Places = { "Top", "Top right", "Right", "Bottom right", "Bottom", "Bottom left", "Left", "Top left" };

        /// <summary>
        /// What each one holds when it is not set: the four menus at the top, right, bottom and
        /// left, values used often between them:
        /// </summary>
        public static readonly string[] Defaults = { "dcl", "dcl:PlotStyle", "slw", "slw:PlotStyle", "phs", "dcl:Phase", "aph", "lwm" };

        /// <summary>
        /// The values of Scaled lineweights and Display colors ("" not set), as their lists of the
        /// Display section:
        /// </summary>
        public static List<(string Key, string Label)> Lineweights =>
            new[] { ("", "Not set") }.Concat(Settings.Lineweights).ToList();

        public static List<(string Key, string Label)> Colors =>
            new[] { ("", "Not set") }.Concat(Settings.DisplayColors).ToList();

        /// <summary>
        /// The shortcut set ("None": none):
        /// </summary>
        public static string KeyText()
        {
            string t = StartPage.Env(Key);
            return string.IsNullOrWhiteSpace(t) ? DefaultKey : t.Trim();
        }

        public static string SlotEnv(int i) => "DynalispDisplayWheelSlot" + (i + 1).ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// Every choice of a segment (key, label), for the lists of the Settings window; phases:
        /// (code description) of Phase.csv:
        /// </summary>
        public static List<(string Key, string Label)> Catalog(List<string[]> phases)
        {
            var res = new List<(string, string)> { (Empty, "(Empty)"), ("slw", "Scaled lineweights (menu)") };
            res.AddRange(Lineweights.Select(v => ("slw:" + v.Key, "Scaled lineweights: " + v.Label)));
            res.Add(("dcl", "Display colors (menu)"));
            res.AddRange(Colors.Select(v => ("dcl:" + v.Key, "Display colors: " + v.Label)));
            res.Add(("phs", "Active phase (menu)"));
            res.Add(("phs:", "Active phase: None"));
            res.AddRange(phases.Select(p => ("phs:" + p[0], "Active phase: " + p[0] + " - " + p[1])));
            res.Add(("aph", "Auto-phase on or off"));
            res.Add(("lwm", "Lineweight monitor on or off"));
            return res;
        }

        /// <summary>
        /// The codes of DynalispDisplayWheelPhases (capitals, each once):
        /// </summary>
        public static List<string> PhaseCodes(string text) =>
            (string.IsNullOrWhiteSpace(text) ? DefaultPhases : text)
                .Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(c => c.Trim().ToUpperInvariant()).Where(c => c.Length > 0).Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// The Lisp function, its types those of this assembly only:
    /// </summary>
    public class WheelLisp
    {
        /// <summary>
        /// (Agl:DisplayWheel): the ring shown at the cursor (Agl-DisplayWheel). T when shown.
        /// (Agl:DisplayWheel "Status"): what the shortcut is, for Agl-Diagnostics.
        /// </summary>
        [LispFunction("Agl:DisplayWheel")]
        public object Open(ResultBuffer args)
        {
            string what = null;
            if (args != null) foreach (var tv in args.AsArray()) { what = tv.Value as string; break; }
            if (string.Equals(what, "Status", StringComparison.OrdinalIgnoreCase)) return Wheel.Status();
            try { return Wheel.Open(false) ? (object)true : null; }
            catch (System.Exception e)
            {
                try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\n--> Unable to show the Display wheel: " + Bridge.Message(e)); } catch { }
                return null;
            }
        }
    }

    internal static class Wheel
    {
        /// <summary>
        /// The geometry of the ring, in pixels of 96 dpi: its outer and inner radius, the margin
        /// around it:
        /// </summary>
        private const double Outer = 150;

        /// <summary>
        /// The geometry of the ring, in pixels of 96 dpi: its outer and inner radius, the margin
        /// around it:
        /// </summary>
        private const double Inner = 46;

        /// <summary>
        /// The geometry of the ring, in pixels of 96 dpi: its outer and inner radius, the margin
        /// around it:
        /// </summary>
        private const double Margin = 4;

        /// <summary>
        /// The geometry of the ring, in pixels of 96 dpi: its outer and inner radius, the margin
        /// around it:
        /// </summary>
        private const double Size = 2 * (Outer + Margin);

        /// <summary>
        /// The geometry of the ring, in pixels of 96 dpi: its outer and inner radius, the margin
        /// around it:
        /// </summary>
        private const double C = Outer + Margin;
        private const string IconFont = "Segoe Fluent Icons, Segoe MDL2 Assets";

        private const int WM_KEYDOWN = 0x100;
        private const int WM_KEYUP = 0x101;
        private const int WM_SYSKEYDOWN = 0x104;
        private const int WM_SYSKEYUP = 0x105;
        private const int WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONDOWN = 0x204, WM_RBUTTONUP = 0x205;
        private const int WM_MBUTTONDOWN = 0x207;
        private const int WM_MBUTTONUP = 0x208, WM_MBUTTONDBLCLK = 0x209;
        private const int WM_XBUTTONDOWN = 0x20B, WM_XBUTTONUP = 0x20C, WM_XBUTTONDBLCLK = 0x20D;
        private const int WM_NCLBUTTONDOWN = 0xA1, WM_NCRBUTTONDOWN = 0xA4;

        private const string GlyphLineweights = "";
        private const string GlyphColors = "";
        private const string GlyphPhase = "";
        private const string GlyphAuto = "";
        private const string GlyphMonitor = "";

        /// <summary>
        /// The name of a phase in a word or two, to fit in a segment ("New Work" -&gt; "New"): the
        /// phases of Phase.csv by their code, in the language of its descriptions; another phase
        /// (added by the user): its description without Work / Travaux, else its first word.
        /// </summary>
        private static readonly Dictionary<string, (string En, string Fr)> Shorts = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["E"] = ("Existing", "Existant"), ["D"] = ("Demolish", "Démolir"), ["N"] = ("New", "Neuf"),
            ["T"] = ("Temporary", "Temporaire"), ["M"] = ("To move", "À déplacer"), ["S"] = ("To save", "À récupérer"),
            ["R"] = ("Refurbish", "À rénover"), ["A"] = ("Abandoned", "Abandonné"), ["F"] = ("Future", "Futur"),
            ["X"] = ("Not in contract", "Hors contrat"), ["P"] = ("Proposed", "Proposé"),
        };

        private static Shortcut _key;
        private static bool _hooked;

        private static Window _w;
        private static Canvas _canvas;
        private static nint _hwnd;
        private static ResourceDictionary _brushes;
        private static string _menu;            // the menu shown (slw, dcl, phs), null: the ring
        private static Seg _hover;
        private static bool _held;              // opened by the shortcut, still held down
        private static DateTime _openedAt;
        private static int _eatUp;              // the button up to swallow after a click outside
        private static bool _ownUp;             // the shortcut was swallowed down: swallow it up too
        private static Document _doc;           // the drawing the ring was opened in

        private static string _queued;          // a choice waiting for the command to end
        private static Document _queuedDoc;

        private static string _hookError;

        private static List<string[]> _phases;

        private static bool DisplayOn => Env("DynalispDisplayOn") == "1";

        private static bool AutoPhase => Env("DynalispPhaseAuto") == "1";

        // ===== Starting, the shortcut =====

        /// <summary>
        /// At the start of the plugin: the shortcut read, followed while it is on.
        /// </summary>
        public static void Init()
        {
            ShortcutBox.Clash = AcadShortcuts.Of;
            Reload();
            try { AcApp.DocumentManager.DocumentToBeDeactivated += (s, e) => Close(); } catch { }
        }

        /// <summary>
        /// The settings read again (the Settings window saved them):
        /// </summary>
        public static void Reload()
        {
            _key = Parse(WheelItems.KeyText());
            Hook();
        }

        /// <summary>
        /// What the shortcut is (Agl-Diagnostics):
        /// </summary>
        public static string Status()
        {
            string text = WheelItems.KeyText();
            if (text.Equals(WheelItems.NoKey, StringComparison.OrdinalIgnoreCase)) return "no shortcut (Agl-DisplayWheel only)";
            if (_key == null) return "shortcut \"" + text + "\" not understood: set it again in Agl-Settings > Display";
            string clash = null;
            try
            {
                var t = AcadShortcuts.Of(text);
                if (t.Wait(3000)) clash = t.Result;
            }
            catch { }
            return "shortcut " + text + (_hooked ? ", caught" : ", NOT caught: " + (_hookError ?? "unknown"))
                + (clash == null ? "" : "; also AutoCAD's " + clash + ", which no longer gets it");
        }

        // ===== The ring =====

        /// <summary>
        /// Shown at the cursor (byKey: opened by the shortcut). False with no drawing.
        /// </summary>
        public static bool Open(bool byKey)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return false;
            _doc = doc;
            _phases = null;
            _menu = null;
            _held = false;
            _hover = null;
            Make();
            Fill();
            GetCursorPos(out var p);
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            double scale = 1;
            try { scale = VisualTreeHelper.GetDpi(_w).DpiScaleX; } catch { }
            if (scale <= 0) scale = 1;
            int px = (int)Math.Round(Size * scale);
            int x = p.X - (px / 2), y = p.Y - (px / 2);
            if (GetMonitorInfo(MonitorFromPoint(p, 2), ref mi))
            {
                x = Math.Max(mi.rcWork.Left, Math.Min(x, mi.rcWork.Right - px));
                y = Math.Max(mi.rcWork.Top, Math.Min(y, mi.rcWork.Bottom - px));
            }

            // (WPF shows a window at its Left and Top: set first, then placed again in pixels)
            _w.Left = x / scale;
            _w.Top = y / scale;
            _w.Show();
            const uint SWP_NOSIZE = 0x1, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;
            SetWindowPos(_hwnd, nint.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
            _openedAt = DateTime.UtcNow;
            Hook();
            return true;
        }

        public static void Close()
        {
            _held = false;
            _hover = null;
            _menu = null;
            if (_w != null && _w.IsVisible) _w.Hide();
            Hook();
        }

        /// <summary>
        /// PreTranslateMessage followed while a shortcut is set or the ring is open:
        /// </summary>
        private static void Hook()
        {
            bool need = _key != null || (_w != null && _w.IsVisible);
            if (need == _hooked) return;
            try
            {
                if (need) AcApp.PreTranslateMessage += OnMessage;
                else AcApp.PreTranslateMessage -= OnMessage;
                _hooked = need;
                _hookError = null;
            }
            catch (System.Exception e) { _hookError = e.Message; }
        }

        /// <summary>
        /// "Ctrl+Shift+W", "F9", "Mouse Back", "Ctrl+Mouse Middle" (Win.Shortcut of the Settings
        /// window) as a shortcut, null when it is not one:
        /// </summary>
        private static Shortcut Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Equals(WheelItems.NoKey, StringComparison.OrdinalIgnoreCase)) return null;
            var k = new Shortcut();
            foreach (var part in text.Split('+').Select(p => p.Trim()))
            {
                if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase))
                {
                    k.Ctrl = true;
                }
                else if (part.Equals("Shift", StringComparison.OrdinalIgnoreCase))
                {
                    k.Shift = true;
                }
                else if (part.Equals("Alt", StringComparison.OrdinalIgnoreCase))
                {
                    k.Alt = true;
                }
                else if (part.Equals("Mouse Back", StringComparison.OrdinalIgnoreCase))
                {
                    k.Button = 1;
                }
                else if (part.Equals("Mouse Forward", StringComparison.OrdinalIgnoreCase))
                {
                    k.Button = 2;
                }
                else if (part.Equals("Mouse Middle", StringComparison.OrdinalIgnoreCase))
                {
                    k.Button = 3;
                }
                else
                {
                    string name = part.Length == 1 && char.IsDigit(part[0]) ? "D" + part : part;
                    if (!Enum.TryParse(name, true, out Key key) || key == System.Windows.Input.Key.None) return null;
                    k.Vk = KeyInterop.VirtualKeyFromKey(key);
                }
            }

            return k.Vk != 0 || k.Button != 0 ? k : null;
        }

        /// <summary>
        /// The modifiers held now match those of the shortcut:
        /// </summary>
        private static bool Mods(Shortcut k)
        {
            bool Down(int vk) => (GetKeyState(vk) & 0x8000) != 0;
            return Down(0x11) == k.Ctrl && Down(0x10) == k.Shift && Down(0x12) == k.Alt;
        }

        /// <summary>
        /// A message of the main window of AutoCAD (or of a window inside it), with no dialog open:
        /// </summary>
        private static bool InAutoCad(nint hwnd)
        {
            var main = Bridge.MainWindow();
            if (main == nint.Zero || !IsWindowEnabled(main)) return false;
            return hwnd == main || GetAncestor(hwnd, 2) == main;
        }

        private static void OnMessage(object sender, PreTranslateMessageEventArgs e)
        {
            try
            {
                int msg = (int)e.Message.message;
                long wp = e.Message.wParam.ToInt64();
                bool open = _w != null && _w.IsVisible;
                bool ours = open && (e.Message.hwnd == _hwnd || GetAncestor(e.Message.hwnd, 2) == _hwnd);

                // the button up of a click outside the ring, swallowed with its button down:
                if (_eatUp != 0 && msg == _eatUp) { _eatUp = 0; e.Handled = true; return; }

                // the shortcut, down:
                var k = _key;
                bool keyDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
                bool hot = k != null && (
                    (keyDown && k.Vk != 0 && (int)wp == k.Vk) ||
                    ((msg == WM_XBUTTONDOWN || msg == WM_XBUTTONDBLCLK) && k.Button == (int)((wp >> 16) & 0xFFFF)) ||
                    ((msg == WM_MBUTTONDOWN || msg == WM_MBUTTONDBLCLK) && k.Button == 3));
                if (hot && Mods(k) && (open || InAutoCad(e.Message.hwnd)))
                {
                    e.Handled = true;
                    _ownUp = true;
                    bool repeat = keyDown && (e.Message.lParam.ToInt64() & 0x40000000) != 0;
                    if (repeat) return;
                    if (open) Close();
                    else if (Open(true)) _held = true;
                    return;
                }

                // the shortcut, up: swallowed; held long enough over a segment, it picks it:
                bool up = ((msg == WM_KEYUP || msg == WM_SYSKEYUP) && k != null && k.Vk != 0 && (int)wp == k.Vk)
                          || (msg == WM_XBUTTONUP && k != null && k.Button == (int)((wp >> 16) & 0xFFFF))
                          || (msg == WM_MBUTTONUP && k != null && k.Button == 3);
                if (up && (_ownUp || _held || open))
                {
                    e.Handled = true;
                    _ownUp = false;
                    Released();
                    return;
                }

                if (!open) return;

                // Escape: back from a menu, or closed:
                if (keyDown && wp == 0x1B)
                {
                    e.Handled = true;
                    Back();
                    return;
                }

                // another key: the ring closed, the key goes to AutoCAD:
                if (keyDown) { Close(); return; }

                // a click outside the ring closes it, and does nothing else:
                if (!ours && (msg == WM_LBUTTONDOWN || msg == WM_RBUTTONDOWN || msg == WM_NCLBUTTONDOWN || msg == WM_NCRBUTTONDOWN))
                {
                    Close();
                    if (msg == WM_LBUTTONDOWN || msg == WM_RBUTTONDOWN)
                    {
                        e.Handled = true;
                        _eatUp = msg == WM_LBUTTONDOWN ? WM_LBUTTONUP : WM_RBUTTONUP;
                    }
                }
            }
            catch { }
        }

        /// <summary>
        /// The shortcut released: held 300 ms or more over a segment, that segment picked.
        /// </summary>
        private static void Released()
        {
            bool held = _held;
            _held = false;
            if (!held || _w == null || !_w.IsVisible) return;
            if ((DateTime.UtcNow - _openedAt).TotalMilliseconds < 300) return;
            if (_hover != null) Pick(_hover);
        }

        /// <summary>
        /// The middle, Escape, a right click: back to the ring from a menu, else closed.
        /// </summary>
        private static void Back()
        {
            if (_menu == null) { Close(); return; }
            _menu = null;
            _hover = null;
            Fill();
        }

        /// <summary>
        /// The window, made once, its brushes those of the theme of AutoCAD when it opens.
        /// </summary>
        private static void Make()
        {
            bool dark = Bridge.DarkTheme();
            _brushes = Theme.Brushes(dark);
            if (_w != null) return;
            _canvas = new Canvas { Width = Size, Height = Size, Background = Brushes.Transparent };
            _w = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Focusable = false,
                SizeToContent = SizeToContent.WidthAndHeight, Topmost = false, Content = _canvas,
                FontFamily = new FontFamily("Segoe UI"), FontSize = 12,
                UseLayoutRounding = true, SnapsToDevicePixels = true, WindowStartupLocation = WindowStartupLocation.Manual,
            };
            TextOptions.SetTextFormattingMode(_w, TextFormattingMode.Display);

            // the shortcut released over the ring (the messages of this window, when AutoCAD does
            // not pass them), a right click (back):
            _w.PreviewMouseUp += (s, e) =>
            {
                if (_key != null && ((e.ChangedButton == MouseButton.XButton1 && _key.Button == 1)
                                     || (e.ChangedButton == MouseButton.XButton2 && _key.Button == 2)
                                     || (e.ChangedButton == MouseButton.Middle && _key.Button == 3)))
                {
                    e.Handled = true;
                    Released();
                }
                else if (e.ChangedButton == MouseButton.Right) { e.Handled = true; Back(); }
            };
            var helper = new WindowInteropHelper(_w);
            try { helper.Owner = Bridge.MainWindow(); } catch { }
            _hwnd = helper.EnsureHandle();
            const int GWL_EXSTYLE = -20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
            SetWindowLong(_hwnd, GWL_EXSTYLE, GetWindowLong(_hwnd, GWL_EXSTYLE) | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        }

        private static Brush B(string key) => _brushes != null && _brushes.Contains("Dyl." + key) ? (Brush)_brushes["Dyl." + key] : Brushes.Gray;

        /// <summary>
        /// The segments of the ring, or of the menu shown, drawn again.
        /// </summary>
        private static void Fill()
        {
            var segs = _menu == null ? Ring() : Menu(_menu);
            _canvas.Children.Clear();
            int n = Math.Max(1, segs.Count);
            double step = 360.0 / n;
            for (int i = 0; i < segs.Count; i++) Draw(segs[i], (i * step) - (step / 2), (i * step) + (step / 2), step);
            DrawMiddle();
        }

        /// <summary>
        /// One segment, from angle a0 to a1 (degrees, clockwise from the top):
        /// </summary>
        private static void Draw(Seg s, double a0, double a1, double step)
        {
            var path = new Path
            {
                Data = Sector(Inner, Outer, a0, a1), Fill = B("Back"), Stroke = B("BorderStrong"), StrokeThickness = 1,
                Opacity = 0.92, Cursor = s.Enabled && s.Action != null ? Cursors.Hand : Cursors.Arrow,
            };
            _canvas.Children.Add(path);
            if (s.Current)
            {
                _canvas.Children.Add(new Path
                {
                    Data = Arc(Outer - 4, a0 + 2.5, a1 - 2.5), Stroke = B("Accent"), StrokeThickness = 4,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false,
                });
            }

            if (s.Action != null)
            {
                var label = Label(s, step);
                double mid = (a0 + a1) / 2, r = ((Inner + Outer) / 2) + 4;
                var at = At(r, mid);
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(label, at.X - (label.DesiredSize.Width / 2));
                Canvas.SetTop(label, at.Y - (label.DesiredSize.Height / 2));
                _canvas.Children.Add(label);
            }

            if (!s.Enabled || s.Action == null) return;
            path.MouseEnter += (o, e) => { path.Fill = B("Hover"); _hover = s; };
            path.MouseLeave += (o, e) => { path.Fill = B("Back"); if (ReferenceEquals(_hover, s)) _hover = null; };
            path.MouseLeftButtonUp += (o, e) => { e.Handled = true; Pick(s); };
        }

        /// <summary>
        /// Its glyph, title and line under it, as wide as the segment allows:
        /// </summary>
        private static FrameworkElement Label(Seg s, double step)
        {
            double width = Math.Min(104, (2 * ((Inner + Outer) / 2) * Math.Sin(Math.PI * step / 360)) - 6);
            var text = s.Enabled ? B("Text") : B("Disabled");
            var panel = new StackPanel { Width = width, IsHitTestVisible = false };
            if (!string.IsNullOrEmpty(s.Glyph))
            {
                panel.Children.Add(new TextBlock
                {
                    Text = s.Glyph, FontFamily = new FontFamily(IconFont), FontSize = 17, Foreground = s.Current ? B("Accent") : text,
                    HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 3),
                });
            }

            panel.Children.Add(new TextBlock
            {
                Text = s.Title, FontWeight = FontWeights.SemiBold, Foreground = text, TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = width,
            });
            if (!string.IsNullOrEmpty(s.Sub))
            {
                panel.Children.Add(new TextBlock
                {
                    Text = s.Sub, FontSize = 11, Foreground = s.Enabled ? B("Muted") : B("Disabled"), TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = width,
                });
            }

            return panel;
        }

        /// <summary>
        /// The middle: closes the ring, or goes back from a menu (its name under the arrow).
        /// </summary>
        private static void DrawMiddle()
        {
            var circle = new Ellipse
            {
                Width = 2 * (Inner - 5), Height = 2 * (Inner - 5), Fill = B("Surface"), Stroke = B("BorderStrong"),
                StrokeThickness = 1, Opacity = 0.95, Cursor = Cursors.Hand,
            };
            Canvas.SetLeft(circle, C - (Inner - 5));
            Canvas.SetTop(circle, C - (Inner - 5));
            circle.MouseEnter += (o, e) => circle.Fill = B("Hover");
            circle.MouseLeave += (o, e) => circle.Fill = B("Surface");
            circle.MouseLeftButtonUp += (o, e) => { e.Handled = true; Back(); };
            _canvas.Children.Add(circle);
            var panel = new StackPanel { IsHitTestVisible = false };
            panel.Children.Add(new TextBlock
            {
                Text = _menu == null ? "" : "", FontFamily = new FontFamily(IconFont), FontSize = 16,
                Foreground = B("Text"), HorizontalAlignment = HorizontalAlignment.Center,
            });
            if (_menu != null)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = MenuTitle(_menu), FontSize = 10, Foreground = B("Muted"), HorizontalAlignment = HorizontalAlignment.Center,
                    MaxWidth = (2 * Inner) - 16, TextTrimming = TextTrimming.CharacterEllipsis,
                });
            }

            panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(panel, C - (panel.DesiredSize.Width / 2));
            Canvas.SetTop(panel, C - (panel.DesiredSize.Height / 2));
            _canvas.Children.Add(panel);
        }

        /// <summary>
        /// ===== What the segments show =====
        /// </summary>
        private static string Env(string name) => StartPage.Env(name);

        /// <summary>
        /// In a few words, why the tab shown has no plot style table (it is shown as Not set in
        /// Plot style), null: it has one (PlotStyleCheck.cs):
        /// </summary>
        private static string NoTable()
        {
            PlotStyleCheck.Missing(_doc ?? AcApp.DocumentManager.MdiActiveDocument, out var brief);
            return brief;
        }

        /// <summary>
        /// The segments of the ring: those of the settings, 4 or 8 of them.
        /// </summary>
        private static List<Seg> Ring()
        {
            bool four = Env(WheelItems.Segments) == "4";
            var res = new List<Seg>();
            for (int i = 0; i < 8; i += four ? 2 : 1)
            {
                string a = Env(WheelItems.SlotEnv(i));
                if (string.IsNullOrEmpty(a)) a = WheelItems.Defaults[i];
                res.Add(SegOf(a));
            }

            return res;
        }

        private static string Lineweights() => Settings.LineweightsRead(Env) ?? "";

        private static string Colors() => Settings.DisplayColorsRead(Env) ?? "";

        private static string LabelOf(List<(string Key, string Label)> lst, string key) => lst.FirstOrDefault(v => v.Key == key).Label ?? key;

        /// <summary>
        /// The active phase of the drawing ("" none), null when it is not known yet:
        /// </summary>
        private static string Phase()
        {
            var doc = _doc ?? AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return null;
            if (doc.UserData["AggioCad.Phase"] is string p) return p;
            return Reactors.PhaseOf(doc.Database);
        }

        private static List<string[]> PhaseList()
        {
            if (_phases != null) return _phases;
            try
            {
                var b = AggioCad.Core.Plugin.BundleOf(System.IO.Path.Combine(StartPage.Root(), "Contents"));
                _phases = Phases.List(b, Settings.LangAcad(HostApplicationServices.Current.UserRegistryProductRootKey));
            }
            catch { _phases = Phases.Defaults.ToList(); }
            return _phases;
        }

        private static string PhaseLabel(string code)
        {
            if (string.IsNullOrEmpty(code)) return "None";
            return ShortPhase(code) ?? code;
        }

        private static string ShortPhase(string code)
        {
            var p = PhaseList().FirstOrDefault(x => string.Equals(x[0], code, StringComparison.OrdinalIgnoreCase));
            string desc = p != null && p.Length > 1 ? p[1] ?? "" : "";
            if (Shorts.TryGetValue(code, out var sh))
            {
                bool fr = desc.IndexOf("Travaux", StringComparison.OrdinalIgnoreCase) >= 0
                          || desc.StartsWith("Existant", StringComparison.OrdinalIgnoreCase)
                          || desc.StartsWith("Élément", StringComparison.OrdinalIgnoreCase)
                          || desc.StartsWith("Hors", StringComparison.OrdinalIgnoreCase);
                return fr ? sh.Fr : sh.En;
            }

            if (desc.Length == 0) return null;
            var words = desc.Split(' ').Where(w => w.Length > 0 && !w.Equals("Work", StringComparison.OrdinalIgnoreCase)
                && !w.Equals("Works", StringComparison.OrdinalIgnoreCase) && !w.Equals("Travaux", StringComparison.OrdinalIgnoreCase)).ToList();
            return words.Count == 0 ? desc : words.Count <= 2 && string.Join(" ", words).Length <= 14 ? string.Join(" ", words) : words[0];
        }

        /// <summary>
        /// The Lineweight monitor is on (Monitor.On of AggioCad.Lineweights.dll, by reflection: no
        /// reference between the plugins), null when that plugin has none:
        /// </summary>
        private static bool? Monitor()
        {
            try
            {
                var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "AggioCad.Lineweights");
                var t = a?.GetType("AggioCad.Lineweights.Monitor");
                if (t == null) return null;
                var p = t.GetProperty("On", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (p != null) return p.GetValue(null) as bool?;
                return t.GetField("On", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as bool?;
            }
            catch { return null; }
        }

        private static string MenuTitle(string menu) => menu == "slw" ? "Lineweights" : menu == "dcl" ? "Colors" : "Phase";

        /// <summary>
        /// The segment of a choice of the settings:
        /// </summary>
        private static Seg SegOf(string a)
        {
            string what = a, val = null;
            int c = a.IndexOf(':', StringComparison.Ordinal);
            if (c > 0) { what = a.Substring(0, c); val = a.Substring(c + 1); }
            switch (what)
            {
                case "slw":
                    if (val == null) return new Seg { Glyph = GlyphLineweights, Title = "Lineweights", Sub = DisplayOn ? LabelOf(WheelItems.Lineweights, Lineweights()) : "Display off", Action = a, Enabled = DisplayOn };
                    {
                        // a value: a switch, on while it is the one in use (clicked: turned off):
                        bool inUse = DisplayOn && Lineweights() == val;
                        return new Seg { Glyph = GlyphLineweights, Title = LabelOf(WheelItems.Lineweights, val), Sub = (val == "PlotStyle" ? NoTable() : null) ?? (inUse ? "Lineweights: on" : "Lineweights: off"), Action = a, Enabled = DisplayOn, Current = inUse };
                    }

                case "dcl":
                    if (val == null) return new Seg { Glyph = GlyphColors, Title = "Colors", Sub = DisplayOn ? LabelOf(WheelItems.Colors, Colors()) : "Display off", Action = a, Enabled = DisplayOn };
                    {
                        bool inUse = DisplayOn && Colors() == val;
                        return new Seg { Glyph = GlyphColors, Title = LabelOf(WheelItems.Colors, val), Sub = (val == "PlotStyle" ? NoTable() : null) ?? (inUse ? "Colors: on" : "Colors: off"), Action = a, Enabled = DisplayOn, Current = inUse };
                    }

                case "phs":
                    string cur = Phase();
                    if (val == null) return new Seg { Glyph = GlyphPhase, Title = "Phase", Sub = cur == null ? "" : PhaseLabel(cur), Action = a };
                    return new Seg { Glyph = GlyphPhase, Title = PhaseLabel(val), Sub = "Active phase", Action = a, Current = cur != null && string.Equals(cur, val, StringComparison.OrdinalIgnoreCase) };
                case "aph":
                    bool reactors = Env("DynalispReactors") == "1";
                    return new Seg { Glyph = GlyphAuto, Title = "Auto-phase", Sub = !AutoPhase ? "Off" : reactors ? "On" : "On, reactors off", Action = a, Current = AutoPhase };
                case "lwm":
                    var on = Monitor();
                    return new Seg { Glyph = GlyphMonitor, Title = "Monitor", Sub = on == null ? "Not loaded" : on.Value ? "On" : "Off", Action = a, Enabled = on != null, Current = on == true };
                default:
                    return new Seg();
            }
        }

        /// <summary>
        /// The values of a menu, the current one marked:
        /// </summary>
        private static List<Seg> Menu(string menu)
        {
            var res = new List<Seg>();
            switch (menu)
            {
                case "slw":
                    foreach (var v in WheelItems.Lineweights)
                        res.Add(new Seg { Title = v.Label, Sub = v.Key == "PlotStyle" ? NoTable() : null, Action = "slw:" + v.Key, Current = Lineweights() == v.Key });
                    break;
                case "dcl":
                    foreach (var v in WheelItems.Colors)
                        res.Add(new Seg { Title = v.Label, Sub = v.Key == "PlotStyle" ? NoTable() : null, Action = "dcl:" + v.Key, Current = Colors() == v.Key });
                    break;
                case "phs":
                    string cur = Phase() ?? "";
                    var codes = WheelItems.PhaseCodes(Env(WheelItems.PhasesEnv));
                    if (cur != "" && !codes.Contains(cur.ToUpperInvariant())) codes.Add(cur.ToUpperInvariant());
                    res.Add(new Seg { Title = "None", Action = "phs:", Current = cur == "" });
                    foreach (var code in codes.Take(11))
                    {
                        var p = PhaseList().FirstOrDefault(x => string.Equals(x[0], code, StringComparison.OrdinalIgnoreCase));
                        res.Add(new Seg { Glyph = null, Title = code, Sub = p == null ? "" : ShortPhase(code) ?? "", Action = "phs:" + code, Current = string.Equals(cur, code, StringComparison.OrdinalIgnoreCase) });
                    }

                    break;
            }

            return res;
        }

        /// <summary>
        /// ===== A choice picked =====
        /// </summary>
        private static void Pick(Seg s)
        {
            string a = s?.Action;
            if (a == null || !s.Enabled) return;
            if (a == "slw" || a == "dcl" || a == "phs")
            {
                _menu = a;
                _hover = null;
                Fill();
                return;
            }

            Close();
            string what = a, val = "";
            int c = a.IndexOf(':', StringComparison.Ordinal);
            if (c > 0) { what = a.Substring(0, c); val = a.Substring(c + 1); }

            // The value of Scaled lineweights or Display colors in use, clicked again: turned
            // off, Not set (Samuel, 2026-12-17):
            if (s.Current && (what == "slw" || what == "dcl")) val = "";
            if (val.IndexOf('"', StringComparison.Ordinal) >= 0 || val.IndexOf('\\', StringComparison.Ordinal) >= 0) return;
            Run("(if Agl:WheelDo (Agl:WheelDo \"" + what + "\" \"" + val + "\"))");
        }

        /// <summary>
        /// The Lisp sent to the drawing: at once when AutoCAD waits for a command, else when the
        /// command running ends.
        /// </summary>
        private static void Run(string expr)
        {
            var doc = _doc ?? AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            if (Quiet(doc)) { doc.SendStringToExecute(expr + "\n", true, false, false); return; }
            bool had = _queued != null;
            _queued = expr;
            _queuedDoc = doc;
            if (!had) AcApp.Idle += OnIdle;
        }

        private static bool Quiet(Document doc)
        {
            try
            {
                return doc == AcApp.DocumentManager.MdiActiveDocument && doc.Editor.IsQuiescent
                       && Convert.ToInt32(AcApp.GetSystemVariable("CMDACTIVE"), CultureInfo.InvariantCulture) == 0;
            }
            catch { return false; }
        }

        private static void OnIdle(object sender, EventArgs e)
        {
            var doc = _queuedDoc;
            if (doc != null && doc != AcApp.DocumentManager.MdiActiveDocument)
            {
                // (the drawing left: the choice dropped)
                AcApp.Idle -= OnIdle;
                _queued = null;
                _queuedDoc = null;
                return;
            }

            if (doc == null || !Quiet(doc)) return;
            AcApp.Idle -= OnIdle;
            string expr = _queued;
            _queued = null;
            _queuedDoc = null;
            if (expr != null) doc.SendStringToExecute(expr + "\n", true, false, false);
        }

        /// <summary>
        /// ===== Geometry =====
        /// </summary>
        private static Point At(double r, double deg)
        {
            double a = deg * Math.PI / 180;
            return new Point(C + (r * Math.Sin(a)), C - (r * Math.Cos(a)));
        }

        /// <summary>
        /// A ring segment between two radii and two angles:
        /// </summary>
        private static Geometry Sector(double r0, double r1, double a0, double a1)
        {
            if (a1 - a0 >= 359.9)
                return new CombinedGeometry(GeometryCombineMode.Exclude, new EllipseGeometry(new Point(C, C), r1, r1), new EllipseGeometry(new Point(C, C), r0, r0));
            bool large = a1 - a0 > 180;
            var f = new PathFigure { StartPoint = At(r1, a0), IsClosed = true };
            f.Segments.Add(new ArcSegment(At(r1, a1), new Size(r1, r1), 0, large, SweepDirection.Clockwise, true));
            f.Segments.Add(new LineSegment(At(r0, a1), true));
            f.Segments.Add(new ArcSegment(At(r0, a0), new Size(r0, r0), 0, large, SweepDirection.Counterclockwise, true));
            var g = new PathGeometry();
            g.Figures.Add(f);
            return g;
        }

        /// <summary>
        /// An arc of a circle (the mark of the current value):
        /// </summary>
        private static Geometry Arc(double r, double a0, double a1)
        {
            if (a1 - a0 >= 359) a1 = a0 + 359;
            var f = new PathFigure { StartPoint = At(r, a0), IsClosed = false };
            f.Segments.Add(new ArcSegment(At(r, a1), new Size(r, r), 0, a1 - a0 > 180, SweepDirection.Clockwise, true));
            var g = new PathGeometry();
            g.Figures.Add(f);
            return g;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT p);

        [DllImport("user32.dll")]
        private static extern nint MonitorFromPoint(POINT p, uint flags);

        [DllImport("user32.dll")]
        private static extern bool GetMonitorInfo(nint hMonitor, ref MONITORINFO mi);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(nint hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(nint hwnd, int index, int value);

        [DllImport("user32.dll")]
        private static extern short GetKeyState(int vk);

        [DllImport("user32.dll")]
        private static extern nint GetAncestor(nint hwnd, uint flags);

        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(nint hwnd);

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

        /// <summary>
        /// A segment shown: its glyph, its title, the line under it, what it does, greyed out or
        /// not, marked (the current value, a choice that is on):
        /// </summary>
        private sealed class Seg
        {
            public string Glyph;
            public string Title;
            public string Sub;
            public string Action;
            public bool Enabled = true;
            public bool Current;
        }

        /// <summary>
        /// The shortcut read from the settings (DynalispDisplayWheelKey), null: none:
        /// </summary>
        private sealed class Shortcut
        {
            public int Vk;          // a key (virtual key code), or
            public int Button;      // 1 Back (XBUTTON1), 2 Forward (XBUTTON2), 3 Middle
            public bool Ctrl;
            public bool Shift;
            public bool Alt;
        }
    }
}
