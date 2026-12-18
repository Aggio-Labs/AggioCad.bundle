// SheetSetPalette.cs - AggioCad.Startup: what the Sheet Set Manager palette shows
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
// The sheet set manager of AutoCAD (AcSmSheetSetMgr) holds every sheet set loaded in the
// session, those the palette shows and those another part of AutoCAD loaded without it (the
// sheet set of the current project of the Project Navigator of AutoCAD Architecture). Only
// the palette knows which ones the user opened, and it has no API. (Agl:SheetSets "Tree")
// writes what this plugin finds of it, to read its list: every window of AutoCAD whose text
// names the Sheet Set Manager, its children with their class, text and items (combo boxes,
// lists, trees), and the WPF elements of those that are WPF. The palette must be shown.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace AggioCad.Startup
{
    internal static class SheetSetPalette
    {
        private const uint GW_HWNDNEXT = 2;

        private const uint GW_CHILD = 5;
        private const int GWL_STYLE = -16;
        private const int PeekWords = 16;

        private static readonly Regex Named = new Regex("sheet ?set|jeux? de feuilles", RegexOptions.IgnoreCase);

        /// <summary>
        /// The Sheet Set Manager palette (not the one for the Web), zero when AutoCAD did not make it:
        /// </summary>
        private static nint _pal;

        private static int _palNext = Environment.TickCount;

        private delegate bool EnumProc(nint h, nint l);

        /// <summary>
        /// The databases of the manager that the palette shows: those whose address is an item
        /// of its list (the item itself, or a word of the object it points to). Null when it
        /// cannot tell: the palette was not made in this session, or it shows a sheet set but no
        /// item of its list is one of the databases (another version of AutoCAD).
        /// </summary>
        public static HashSet<string> Shown(List<SheetSetMgr.Db> dbs) => Shown(dbs, out _);

        public static string Tree()
        {
            var sb = new StringBuilder();
            sb.AppendLine("AggioCad - the Sheet Set Manager palette as the plugin finds it, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("AutoCAD " + Autodesk.AutoCAD.ApplicationServices.Application.Version);
            sb.AppendLine();
            uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            var tops = new List<nint>();
            EnumWindows((h, l) => { _ = GetWindowThreadProcessId(h, out uint pid); if (pid == me) tops.Add(h); return true; }, nint.Zero);
            var found = new List<nint>();
            foreach (var t in tops) Find(t, found, 0);
            if (found.Count == 0) sb.AppendLine("No window names the Sheet Set Manager: show its palette (SHEETSET) and run it again.");
            var done = new HashSet<nint>();
            foreach (var h in found)
            {
                if (done.Contains(h)) continue;
                sb.AppendLine("==== " + Line(h));
                Dump(h, sb, 1, done);
                sb.AppendLine();
            }

            // What the plugin makes of it: the databases of the manager and the items of the list:
            sb.AppendLine("==== The databases of the manager and the list of the palette");
            try
            {
                var dbs = SheetSetMgr.OpenDbs();
                foreach (var d in dbs)
                {
                    sb.AppendLine("db 0x" + d.Ptr.ToString("X", CultureInfo.InvariantCulture) + " unknown 0x" + d.Unk.ToString("X", CultureInfo.InvariantCulture) + " sheet set 0x" + d.Ss.ToString("X", CultureInfo.InvariantCulture)
                                  + " unknown 0x" + d.SsUnk.ToString("X", CultureInfo.InvariantCulture) + " \"" + d.Name + "\" " + d.File);
                }

                nint pal = _pal = FindPalette();
                sb.AppendLine("palette: " + (pal == nint.Zero ? "not found" : Line(pal)) + (pal == nint.Zero ? "" : ", showing \"" + Current(pal) + "\""));
                if (pal != nint.Zero)
                {
                    int i = 0;
                    foreach (var it in ComboItems(pal) ?? new List<(long, long[])>())
                    {
                        var hit = dbs.Find(d => Hit(d, it));
                        sb.AppendLine("item " + i++ + ": 0x" + it.Data.ToString("X", CultureInfo.InvariantCulture) + (hit.File != null ? "  = " + hit.File : ""));
                        if (it.Words.Length > 0) sb.AppendLine("    " + string.Join(" ", Array.ConvertAll(it.Words, w => w.ToString("X", CultureInfo.InvariantCulture))));
                    }
                }

                var shown = Shown(dbs, out string why);
                sb.AppendLine("shown: " + (shown == null ? "cannot tell, " + why : string.Join(" | ", shown)));
            }
            catch (Exception ex) { sb.AppendLine("error: " + ex.Message); }
            string path = Path.Combine(Path.GetTempPath(), "AggioCad-SheetSets.txt");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            return path;
        }

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumProc f, nint l);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(nint h, out uint pid);

        [DllImport("user32.dll")]
        private static extern nint GetWindow(nint h, uint cmd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(nint h, StringBuilder s, int n);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(nint h, StringBuilder s, int n);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(nint h);

        [DllImport("user32.dll")]
        private static extern int GetDlgCtrlID(nint h);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern nint GetWindowLongPtr(nint h, int i);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern nint SendMessage(nint h, uint m, nint w, nint l);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern nint SendMessage(nint h, uint m, nint w, StringBuilder l);

        [DllImport("kernel32.dll")]
        private static extern nint VirtualQuery(nint a, out MEMORY_BASIC_INFORMATION m, nint len);

        /// <summary>
        /// The words at address a, only when they can be read (committed, readable pages): an
        /// item of the list is the address of an object of AutoCAD, never read blindly (a read
        /// that fails crashes AutoCAD, .NET cannot catch it). Empty when they cannot:
        /// </summary>
        private static long[] Peek(long a)
        {
            int len = PeekWords * nint.Size;
            if (a < 0x10000 || a % nint.Size != 0) return new long[0];
            for (long p = a; p < a + len;)
            {
                if (VirtualQuery(checked((nint)p), out var m, (nint)Marshal.SizeOf<MEMORY_BASIC_INFORMATION>()) == nint.Zero) return new long[0];
                const uint readable = 0x02 | 0x04 | 0x08 | 0x20 | 0x40 | 0x80;
                if (m.State != 0x1000 || (m.Protect & readable) == 0 || (m.Protect & 0x100) != 0) return new long[0];
                p = (long)m.BaseAddress + (long)m.RegionSize;
            }

            var w = new long[PeekWords];
            for (int i = 0; i < PeekWords; i++) w[i] = (long)Marshal.ReadIntPtr(checked((nint)(a + (i * nint.Size))));
            return w;
        }

        [DllImport("user32.dll")]
        private static extern bool IsWindow(nint h);

        /// <summary>
        /// Kept once found (it lives as long as AutoCAD); looked for again 3 s apart at most while
        /// it is not there, since every window of AutoCAD is read for it:
        /// </summary>
        private static nint Palette()
        {
            if (_pal != nint.Zero && IsWindow(_pal)) return _pal;
            _pal = nint.Zero;
            if (Environment.TickCount - _palNext < 0) return nint.Zero;
            _palNext = Environment.TickCount + 3000;
            return _pal = FindPalette();
        }

        private static nint FindPalette()
        {
            uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            var tops = new List<nint>();
            EnumWindows((h, l) => { _ = GetWindowThreadProcessId(h, out uint pid); if (pid == me) tops.Add(h); return true; }, nint.Zero);
            var found = new List<nint>();
            foreach (var t in tops) Find(t, found, 0);
            foreach (var h in found)
                if (Text(h).IndexOf("web", StringComparison.OrdinalIgnoreCase) < 0 && Child(h, "ComboBox", 30100) != nint.Zero) return h;
            return nint.Zero;
        }

        /// <summary>
        /// The first window of class cls (and id, when not 0) under h:
        /// </summary>
        private static nint Child(nint h, string cls, int id, int depth = 0)
        {
            if (depth > 30) return nint.Zero;
            for (var c = GetWindow(h, GW_CHILD); c != nint.Zero; c = GetWindow(c, GW_HWNDNEXT))
            {
                if (string.Equals(Class(c), cls, StringComparison.OrdinalIgnoreCase) && (id == 0 || GetDlgCtrlID(c) == id)) return c;
                var r = Child(c, cls, id, depth + 1);
                if (r != nint.Zero) return r;
            }

            return nint.Zero;
        }

        /// <summary>
        /// The item data of each item of the list of the palette (CB_GETITEMDATA), with the words
        /// it points to; null when the palette is not there:
        /// </summary>
        private static List<(long Data, long[] Words)> ComboItems(nint pal)
        {
            nint cb = Child(pal, "ComboBox", 30100);
            if (cb == nint.Zero) return null;
            var lst = new List<(long, long[])>();
            int n = (int)SendMessage(cb, 0x146 /* CB_GETCOUNT */, nint.Zero, nint.Zero);
            for (int i = 0; i < n && i < 200; i++)
            {
                long d = (long)SendMessage(cb, 0x150 /* CB_GETITEMDATA */, (nint)i, nint.Zero);
                lst.Add((d, Peek(d)));
            }

            return lst;
        }

        /// <summary>
        /// The name of the sheet set the palette shows (the root of its Sheet List), "" for none:
        /// </summary>
        private static string Current(nint pal)
        {
            nint tv = Child(pal, "SysTreeView32", 30120);
            if (tv == nint.Zero) return "";
            var lst = new List<string>();
            Tree(tv, lst);
            return lst.Count > 0 ? lst[0].Trim() : "";
        }

        private static HashSet<string> Shown(List<SheetSetMgr.Db> dbs, out string why)
        {
            why = null;
            nint pal = Palette();
            if (pal == nint.Zero) { why = "the palette was not made in this session"; return null; }
            var items = ComboItems(pal);
            if (items == null) { why = "its list was not found"; return null; }
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var db in dbs)
            {
                foreach (var it in items)
                    if (Hit(db, it)) { set.Add(db.File); break; }
            }

            // The sheet set its Sheet List shows is open in it, whatever its list holds:
            string cur = Current(pal);
            foreach (var db in dbs)
                if (cur != "" && string.Equals(db.Name, cur, StringComparison.OrdinalIgnoreCase)) set.Add(db.File);
            if (set.Count == 0 && cur != "") { why = "no item of its list is a database of the manager"; return null; }
            return set;
        }

        /// <summary>
        /// An item of the list is a database: its data, a word of the object it points to, or a
        /// word of an object one of those words points to (an item holds the address of the
        /// sheet set it shows, at its second word in AutoCAD 2027), compared as numbers:
        /// </summary>
        private static bool Hit(SheetSetMgr.Db db, (long Data, long[] Words) it)
        {
            if (db.Has(it.Data)) return true;
            foreach (var w in it.Words)
                if (db.Has(w)) return true;
            foreach (var w in it.Words)
            {
                foreach (var w2 in Peek(w))
                    if (db.Has(w2)) return true;
            }

            return false;
        }

        /// <summary>
        /// The windows whose text names the Sheet Set Manager (the palette, its caption, its tab):
        /// </summary>
        private static void Find(nint h, List<nint> found, int depth)
        {
            if (depth > 40) return;
            if (Named.IsMatch(Text(h))) found.Add(h);
            for (var c = GetWindow(h, GW_CHILD); c != nint.Zero; c = GetWindow(c, GW_HWNDNEXT)) Find(c, found, depth + 1);
        }

        private static string Class(nint h) { var s = new StringBuilder(256); return GetClassName(h, s, 256) > 0 ? s.ToString() : ""; }

        private static string Text(nint h) { var s = new StringBuilder(512); return GetWindowText(h, s, 512) > 0 ? s.ToString() : ""; }

        private static string Line(nint h) =>
            Class(h) + " \"" + Text(h) + "\" id=" + GetDlgCtrlID(h) + (IsWindowVisible(h) ? "" : " (hidden)")
            + " style=0x" + ((long)GetWindowLongPtr(h, GWL_STYLE)).ToString("X", CultureInfo.InvariantCulture);

        private static void Dump(nint h, StringBuilder sb, int depth, HashSet<nint> done)
        {
            if (depth > 30 || !done.Add(h)) return;
            string pad = new string(' ', depth * 2);
            string cls = Class(h);
            foreach (var it in Items(h, cls)) sb.AppendLine(pad + "  - " + it);
            try
            {
                var src = HwndSource.FromHwnd(h);
                if (src?.RootVisual != null) Wpf(src.RootVisual, sb, depth + 1, 0);
            }
            catch (Exception ex) { sb.AppendLine(pad + "  (WPF: " + ex.Message + ")"); }
            for (var c = GetWindow(h, GW_CHILD); c != nint.Zero; c = GetWindow(c, GW_HWNDNEXT))
            {
                sb.AppendLine(pad + Line(c));
                Dump(c, sb, depth + 1, done);
            }
        }

        /// <summary>
        /// The items of a combo box, a list or a tree:
        /// </summary>
        private static List<string> Items(nint h, string cls)
        {
            var lst = new List<string>();
            long style = (long)GetWindowLongPtr(h, GWL_STYLE);
            try
            {
                if (cls.IndexOf("ComboBoxEx", StringComparison.OrdinalIgnoreCase) >= 0) ComboEx(h, lst);
                else if (cls.IndexOf("ComboBox", StringComparison.OrdinalIgnoreCase) >= 0)
                    Strings(h, lst, 0x146, 0x149, 0x148, (style & 0x30) == 0 || (style & 0x200) != 0);   // CB_GETCOUNT...
                else if (cls.IndexOf("ListBox", StringComparison.OrdinalIgnoreCase) >= 0)
                    Strings(h, lst, 0x18B, 0x18A, 0x189, (style & 0x30) == 0 || (style & 0x40) != 0);    // LB_GETCOUNT...
                else if (cls.IndexOf("TreeView", StringComparison.OrdinalIgnoreCase) >= 0) Tree(h, lst);
                else if (cls.IndexOf("ListView", StringComparison.OrdinalIgnoreCase) >= 0)
                    lst.Add("(a list view of " + (long)SendMessage(h, 0x1004, nint.Zero, nint.Zero) + " items)");
            }
            catch (Exception ex) { lst.Add("(items: " + ex.Message + ")"); }
            return lst;
        }

        private static void Strings(nint h, List<string> lst, uint count, uint len, uint text, bool hasStrings)
        {
            int n = (int)SendMessage(h, count, nint.Zero, nint.Zero);
            lst.Add("(" + n + " items" + (hasStrings ? "" : ", owner drawn without strings") + ")");
            if (!hasStrings) return;
            for (int i = 0; i < n && i < 200; i++)
            {
                int l = (int)SendMessage(h, len, (nint)i, nint.Zero);
                if (l < 0 || l > 4000) { lst.Add("#" + i + " (length " + l + ")"); continue; }
                var s = new StringBuilder(l + 1);
                SendMessage(h, text, (nint)i, s);
                lst.Add("#" + i + " " + s);
            }
        }

        private static void ComboEx(nint h, List<string> lst)
        {
            int n = (int)SendMessage(h, 0x146, nint.Zero, nint.Zero);
            lst.Add("(" + n + " items)");
            nint buf = Marshal.AllocHGlobal(2048);
            nint item = Marshal.AllocHGlobal(Marshal.SizeOf<COMBOBOXEXITEM>());
            try
            {
                for (int i = 0; i < n && i < 200; i++)
                {
                    var it = new COMBOBOXEXITEM { mask = 1 /* CBEIF_TEXT */, iItem = (nint)i, pszText = buf, cchTextMax = 1024 };
                    Marshal.StructureToPtr(it, item, false);
                    SendMessage(h, 0x40D /* CBEM_GETITEMW */, nint.Zero, item);
                    it = Marshal.PtrToStructure<COMBOBOXEXITEM>(item);
                    lst.Add("#" + i + " " + Marshal.PtrToStringUni(it.pszText));
                }
            }
            finally { Marshal.FreeHGlobal(buf); Marshal.FreeHGlobal(item); }
        }

        private static void Tree(nint h, List<string> lst)
        {
            nint buf = Marshal.AllocHGlobal(2048);
            nint item = Marshal.AllocHGlobal(Marshal.SizeOf<TVITEM>());
            int count = 0;
            try
            {
                void Walk(nint ti, int depth)
                {
                    for (; ti != nint.Zero && count < 300; ti = SendMessage(h, 0x110A, (nint)1 /* TVGN_NEXT */, ti))
                    {
                        count++;
                        var it = new TVITEM { mask = 0x11 /* TEXT | HANDLE */, hItem = ti, pszText = buf, cchTextMax = 1024 };
                        Marshal.StructureToPtr(it, item, false);
                        SendMessage(h, 0x113E /* TVM_GETITEMW */, nint.Zero, item);
                        lst.Add(new string(' ', depth * 2) + Marshal.PtrToStringUni(buf));
                        if (depth < 3) Walk(SendMessage(h, 0x110A, (nint)4 /* TVGN_CHILD */, ti), depth + 1);
                    }
                }

                Walk(SendMessage(h, 0x110A, nint.Zero /* TVGN_ROOT */, nint.Zero), 0);
            }
            finally { Marshal.FreeHGlobal(buf); Marshal.FreeHGlobal(item); }
        }

        /// <summary>
        /// The WPF elements of a WPF window, with their texts and the items of their lists:
        /// </summary>
        private static void Wpf(DependencyObject o, StringBuilder sb, int depth, int n)
        {
            if (depth > 60) return;
            string pad = new string(' ', depth * 2);
            string what = o.GetType().Name;
            switch (o)
            {
                case System.Windows.Controls.TextBlock tb: what += " \"" + tb.Text + "\""; break;
                case System.Windows.Controls.ItemsControl ic:
                    what += " (" + ic.Items.Count + " items)";
                    if (o is System.Windows.Controls.Primitives.Selector sel) what += " selected=" + sel.SelectedIndex;
                    break;
                case System.Windows.Controls.ContentControl cc when cc.Content is string s: what += " \"" + s + "\""; break;
                case System.Windows.Controls.TextBox tx: what += " \"" + tx.Text + "\""; break;
            }

            if (o is FrameworkElement fe && !string.IsNullOrEmpty(fe.Name)) what += " #" + fe.Name;
            sb.AppendLine(pad + what);
            if (o is System.Windows.Controls.ItemsControl list)
            {
                for (int i = 0; i < list.Items.Count && i < 100; i++)
                    sb.AppendLine(pad + "  - item " + i + ": " + Describe(list.Items[i]));
            }

            int c = VisualTreeHelper.GetChildrenCount(o);
            for (int i = 0; i < c; i++) Wpf(VisualTreeHelper.GetChild(o, i), sb, depth + 1, n + 1);
        }

        /// <summary>
        /// An item of a WPF list: its text, or its type and its string properties:
        /// </summary>
        private static string Describe(object it)
        {
            if (it == null) return "null";
            if (it is string s) return s;
            var sb = new StringBuilder(it.GetType().FullName);
            try
            {
                foreach (var p in it.GetType().GetProperties())
                {
                    if (p.GetIndexParameters().Length > 0) continue;
                    if (p.PropertyType != typeof(string) && p.PropertyType != typeof(bool) && p.PropertyType != typeof(int)) continue;
                    object v = null;
                    try { v = p.GetValue(it); } catch { }
                    if (v != null) sb.Append(" " + p.Name + "=" + v);
                }
            }
            catch { }
            return sb.ToString();
        }

        /// <summary>
        /// ---- the sheet sets the palette shows ----
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORY_BASIC_INFORMATION
        {
            public nint BaseAddress;
            public nint AllocationBase; public uint AllocationProtect; public nint RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct COMBOBOXEXITEM
        {
            public uint mask; public nint iItem; public nint pszText; public int cchTextMax;
            public int iImage;
            public int iSelectedImage;
            public int iOverlay;
            public int iIndent; public nint lParam;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct TVITEM
        {
            public uint mask; public nint hItem; public uint state;
public uint stateMask; public nint pszText;
            public int cchTextMax;
            public int iImage;
            public int iSelectedImage;
            public int cChildren; public nint lParam;
        }
    }
}
