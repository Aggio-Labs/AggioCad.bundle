// Shortcut.cs - AggioCad.Windows: a text box that catches a shortcut (agl:Win.Shortcut="1")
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
// The box of the shortcut of the Display wheel in the Settings window: it is not typed in, it
// writes what is pressed in it, its text being its value:
//
//   a key with its modifiers    "Ctrl+Shift+W", "Alt+F2", "F9", "Ctrl+0" (the names of the
//                               keys of WPF, the digits as "0" to "9")
//   a button of the mouse       "Mouse Back", "Mouse Forward" (the side buttons), "Ctrl+Mouse
//                               Middle"
//
// Backspace or Delete alone writes "None" (no shortcut); Tab, Enter and Escape keep their use in
// the window. A key that types a character (a letter, a digit, Space...) needs Ctrl or Alt, and
// the middle button a modifier: alone, they would be caught in every drawing, in place of
// typing a command or panning (the box says so, in the text of the error).
//
// A shortcut that AutoCAD has too (Clash: AcadShortcuts.Of in AutoCAD, none in the pictures of
// the docs) is said in the text named as the box with "Note" ("whkNote"), under it: the
// shortcut is still taken, the wheel getting it before AutoCAD.

using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AggioCad.Windows
{
    internal static class ShortcutBox
    {
        /// <summary>
        /// The use AutoCAD has for a shortcut, null: none (set by the plugin, AcadShortcuts.Of):
        /// </summary>
        public static Func<string, Task<string>> Clash;

        /// <summary>
        /// The box wired; error shows why a shortcut is refused (null: it is taken); note: the
        /// text that says a clash with AutoCAD, null when the window has none:
        /// </summary>
        public static void Wire(TextBox x, Action<string> error, Func<TextBlock> note = null)
        {
            if (note != null)
            {
                x.TextChanged += (s, e) => Check(x, note());
                x.Loaded += (s, e) => Check(x, note());
            }

            x.IsReadOnly = true;
            x.IsReadOnlyCaretVisible = false;
            x.Cursor = Cursors.Hand;
            x.PreviewKeyDown += (s, e) =>
            {
                var key = e.Key == Key.System ? e.SystemKey : e.Key;
                var mods = Keyboard.Modifiers;
                if (mods == ModifierKeys.None && (key == Key.Tab || key == Key.Enter || key == Key.Escape)) return;
                if (mods == ModifierKeys.Shift && key == Key.Tab) return;
                e.Handled = true;
                if (IsModifier(key)) return;
                if (mods == ModifierKeys.None && (key == Key.Back || key == Key.Delete)) { Set(x, "None", error); return; }
                if (Types(key) && (mods & (ModifierKeys.Control | ModifierKeys.Alt)) == 0)
                {
                    error("A key that types needs Ctrl or Alt: " + Text(mods, Name(key)) + " would be caught in place of typing.");
                    return;
                }

                Set(x, Text(mods, Name(key)), error);
            };
            x.PreviewMouseDown += (s, e) =>
            {
                var mods = Keyboard.Modifiers;
                string b = e.ChangedButton == MouseButton.XButton1 ? "Mouse Back"
                         : e.ChangedButton == MouseButton.XButton2 ? "Mouse Forward"
                         : e.ChangedButton == MouseButton.Middle ? "Mouse Middle" : null;
                if (b == null) { x.Focus(); return; }
                e.Handled = true;
                x.Focus();
                if (b == "Mouse Middle" && mods == ModifierKeys.None)
                {
                    error("The middle button needs Ctrl, Shift or Alt: alone, it pans the drawing.");
                    return;
                }

                Set(x, Text(mods, b), error);
            };
        }

        /// <summary>
        /// The note under the box: the use AutoCAD has for its shortcut, once it is known:
        /// </summary>
        private static void Check(TextBox x, TextBlock note)
        {
            if (note == null) return;
            Show(note, null);
            if (Clash == null) return;
            string text = x.Text;
            Task<string> t;
            try { t = Clash(text); }
            catch { return; }
            t.ContinueWith(r =>
            {
                if (r.Status != TaskStatus.RanToCompletion || r.Result == null) return;
                x.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (x.Text == text) Show(note, "Also a shortcut of AutoCAD: " + r.Result + ". The wheel gets it first, so AutoCAD no longer does.");
                }));
            }, TaskScheduler.Default);
        }

        private static void Show(TextBlock note, string text)
        {
            note.Text = text ?? "";
            note.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private static void Set(TextBox x, string text, Action<string> error)
        {
            error(null);
            x.Text = text;
        }

        private static string Text(ModifierKeys mods, string name) =>
            ((mods & ModifierKeys.Control) != 0 ? "Ctrl+" : "") + ((mods & ModifierKeys.Shift) != 0 ? "Shift+" : "")
            + ((mods & ModifierKeys.Alt) != 0 ? "Alt+" : "") + name;

        private static string Name(Key k) => k >= Key.D0 && k <= Key.D9 ? ((int)(k - Key.D0)).ToString(System.Globalization.CultureInfo.InvariantCulture) : k.ToString();

        private static bool IsModifier(Key k) =>
            k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftShift || k == Key.RightShift
            || k == Key.LeftAlt || k == Key.RightAlt || k == Key.LWin || k == Key.RWin || k == Key.System;

        /// <summary>
        /// A key that types a character in the command line of AutoCAD:
        /// </summary>
        private static bool Types(Key k) =>
            (k >= Key.A && k <= Key.Z) || (k >= Key.D0 && k <= Key.D9) || (k >= Key.NumPad0 && k <= Key.Divide)
            || (k >= Key.Oem1 && k <= Key.OemBackslash) || k == Key.Space || k == Key.Back || k == Key.Delete;
    }
}
