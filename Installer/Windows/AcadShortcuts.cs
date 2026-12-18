// AcadShortcuts.cs - AggioCad.Windows: the shortcuts AutoCAD already has, to warn of a clash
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
// The keyboard shortcuts of AutoCAD, to tell the user that the shortcut chosen for the Display
// wheel is one of AutoCAD too (under its box in the Settings window, Shortcut.cs; in the status
// of Agl-Diagnostics, Wheel.Status): the Shortcut keys (AcceleratorRoot.cui) of every CUIx file
// loaded, as the menu groups of AutoCAD list them (the main one, AutoCAD Architecture's, the
// enterprise and partial ones, those loaded by MENULOAD), named by their macro (MenuGroup.cui of
// any of them), and the keys AutoCAD keeps outside the CUIx (F1 to F12, the toggles of the
// drawing modes, Ctrl+Tab...). The files are read once a session, out of the thread of AutoCAD
// (a CUIx is a zip of XML files).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Xml.Linq;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Windows
{
    internal static class AcadShortcuts
    {
        /// <summary>
        /// The keys AutoCAD handles itself (not in a CUIx), as the box writes them:
        /// </summary>
        private static readonly (string Key, string Use)[] Fixed =
        {
            ("F1", "Help"), ("F2", "Text window"), ("F3", "Object snap"), ("F4", "3D object snap"),
            ("F5", "Isoplane"), ("F6", "Dynamic UCS"), ("F7", "Grid"), ("F8", "Ortho"), ("F9", "Snap"),
            ("F10", "Polar tracking"), ("F11", "Object snap tracking"), ("F12", "Dynamic input"),
            ("Ctrl+B", "Snap"), ("Ctrl+D", "Dynamic UCS"), ("Ctrl+E", "Isoplane"), ("Ctrl+F", "Object snap"),
            ("Ctrl+G", "Grid"), ("Ctrl+H", "Pick style (groups)"), ("Ctrl+L", "Ortho"), ("Ctrl+U", "Polar tracking"),
            ("Ctrl+W", "Selection cycling"), ("Ctrl+Shift+I", "Infer constraints"),
            ("Ctrl+Tab", "Next drawing"), ("Ctrl+Shift+Tab", "Previous drawing"), ("Ctrl+F6", "Next drawing"),
            ("Ctrl+F4", "Close the drawing"), ("Alt+F4", "Close AutoCAD"),
            ("Shift+Mouse Middle", "3D orbit (dragged)"),
        };

        private static Task<Dictionary<string, string>> _all;

        /// <summary>
        /// The use AutoCAD has for a shortcut ("Ctrl+W", as the box writes it), null: none. Called
        /// on the thread of AutoCAD (it lists the menu groups); answered once the files are read.
        /// </summary>
        public static Task<string> Of(string shortcut)
        {
            string k = Norm(shortcut);
            if (k == null) return Task.FromResult<string>(null);
            if (_all == null)
            {
                var files = Files();
                _all = Task.Run(() => Read(files));
            }

            return _all.ContinueWith(t => t.Status == TaskStatus.RanToCompletion && t.Result.TryGetValue(k, out var use) ? use : null,
                                     TaskScheduler.Default);
        }

        /// <summary>
        /// A shortcut in one spelling: "CTRL+SHIFT+ALT+KEY" (the modifiers in that order, the key
        /// in capitals, as the CUIx write them); null for none:
        /// </summary>
        internal static string Norm(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Equals(WheelItems.NoKey, StringComparison.OrdinalIgnoreCase)) return null;
            bool ctrl = false, shift = false, alt = false;
            string key = null;
            foreach (var part in text.Split('+').Select(p => p.Trim().ToUpperInvariant()).Where(p => p.Length > 0))
            {
                if (part == "CTRL" || part == "CONTROL") ctrl = true;
                else if (part == "SHIFT") shift = true;
                else if (part == "ALT") alt = true;
                else key = part == "NEXT" ? "PAGEDOWN" : part == "PRIOR" ? "PAGEUP" : part;
            }

            if (key == null) return null;
            return (ctrl ? "CTRL+" : "") + (shift ? "SHIFT+" : "") + (alt ? "ALT+" : "") + key;
        }

        /// <summary>
        /// The CUIx files of the menu groups loaded (the COM of AutoCAD, read on its thread):
        /// </summary>
        private static List<string> Files()
        {
            var res = new List<string>();
            try
            {
                object app = AcApp.AcadApplication;
                object groups = Get(app, "MenuGroups");
                int n = Convert.ToInt32(Get(groups, "Count"), CultureInfo.InvariantCulture);
                for (int i = 0; i < n; i++)
                {
                    object g = groups.GetType().InvokeMember("Item", BindingFlags.InvokeMethod, null, groups, new object[] { i }, CultureInfo.InvariantCulture);
                    if (Get(g, "MenuFileName") is string f && f.Length > 0) res.Add(f);
                }
            }
            catch { }
            try
            {
                if (AcApp.GetSystemVariable("MENUNAME") is string main && main.Length > 0) res.Add(main);
            }
            catch { }
            return res.Select(f => f.EndsWith(".cuix", StringComparison.OrdinalIgnoreCase) ? f : f + ".cuix")
                      .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static object Get(object o, string name) =>
            o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null, CultureInfo.InvariantCulture);

        /// <summary>
        /// Each shortcut (Norm) and its use: "Selection Cycling (ACA.cuix)", the uses of a key in
        /// more than one file together:
        /// </summary>
        private static Dictionary<string, string> Read(List<string> files)
        {
            var macros = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var keys = new List<(string Key, string Macro, string File)>();
            foreach (var file in files)
            {
                try
                {
                    if (!File.Exists(file)) continue;
                    using (var zip = ZipFile.OpenRead(file))
                    {
                        var menu = zip.GetEntry("MenuGroup.cui");
                        if (menu != null)
                        {
                            using (var st = menu.Open())
                            {
                                foreach (var m in XDocument.Load(st).Descendants().Where(e => e.Name.LocalName == "MenuMacro"))
                                {
                                    string uid = (string)m.Attribute("UID");
                                    string name = m.Descendants().FirstOrDefault(e => e.Name.LocalName == "Name")?.Value;
                                    if (!string.IsNullOrEmpty(uid) && !string.IsNullOrWhiteSpace(name) && !macros.ContainsKey(uid)) macros[uid] = name.Trim();
                                }
                            }
                        }

                        var acc = zip.GetEntry("AcceleratorRoot.cui");
                        if (acc == null) continue;
                        using (var st = acc.Open())
                        {
                            foreach (var a in XDocument.Load(st).Descendants().Where(e => e.Name.LocalName == "MenuAccelerator"))
                            {
                                string key = a.Descendants().FirstOrDefault(e => e.Name.LocalName == "AcceleratorShortcutKey")?.Value
                                             ?? (string)a.Attribute("AcceleratorShortcutKey");
                                string macro = a.DescendantsAndSelf().Attributes().FirstOrDefault(x => x.Name.LocalName.EndsWith("MacroID", StringComparison.OrdinalIgnoreCase))?.Value
                                               ?? a.Descendants().FirstOrDefault(e => e.Name.LocalName == "MacroID")?.Value
                                               ?? (string)a.Attribute("UID");
                                if (!string.IsNullOrWhiteSpace(key)) keys.Add((key, macro, Path.GetFileName(file)));
                            }
                        }
                    }
                }
                catch { }
            }

            var res = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var g in keys.GroupBy(k => Norm(k.Key)).Where(g => g.Key != null))
                res[g.Key] = string.Join(" / ", g.Select(k => NameOf(k.Macro, macros) + " (" + k.File + ")").Distinct(StringComparer.OrdinalIgnoreCase));
            foreach (var (key, use) in Fixed)
            {
                string k = Norm(key);
                if (!res.ContainsKey(k)) res[k] = use + " (AutoCAD)";
            }

            return res;
        }

        private static string NameOf(string macro, Dictionary<string, string> macros)
        {
            if (string.IsNullOrEmpty(macro)) return "a command";
            if (macros.TryGetValue(macro, out var n)) return n;
            return macro.StartsWith("ID_", StringComparison.OrdinalIgnoreCase) ? macro.Substring(3) : macro;
        }
    }
}
