// SettingsMore.cs - AggioCad.Windows: the settings of Agl-Settings that no setter of the Lisp applies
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
// The user settings of the Settings window that are read where they are used, each time: the
// window reads them, shows them and writes those changed, and nothing else applies them (no
// slot of Agl:SetApply, so the values of Settings.cs and its witness are unchanged). Each was
// chosen elsewhere before (Samuel, 2026-12-14: everything set from the Settings window):
//
//   psk  DynalispPhaseSkip              the commands Auto-phase leaves alone (Reactors.cs)
//   dsk  DynalispDrawOrderSkip          the commands Auto draw order leaves alone
//   drf  DynalispDrawOrderRefresh       the commands after which it orders the objects changed
//   dop  DynalispDrawOrderPreset        the preferred draw order preset (the Draw Order window)
//   dct  DynalispDisplayColorsTexts     the texts Display colors draws as a copy ("dcl" given to
//                                       the Lisp when it changes, which tells the plugin)
//   psl  DynalispPresetShowLast         "1": each preset window opens on the group it showed
//                                       last (PresetTabs.cs), else on All
//   sam  DynalispStartActivityMeasure   the measure of the active time on the Start page
//   rbo  DynalispRibbonOff              the parts of AggioCad.Ribbon.dll turned off for a test
//                                       (read when AutoCAD starts)
//   whk  DynalispDisplayWheelKey        the shortcut of the Display wheel ("Ctrl+Shift+W", "Mouse
//                                       Back", Ctrl+W while empty, "None": none; Wheel.cs reads it again when the
//                                       window is saved), the box that catches it: Win.Shortcut
//   whn  DynalispDisplayWheelSegments   "4" or "8" segments
//   wh1  DynalispDisplayWheelSlot1      what each segment holds, clockwise from the top
//   ...  to Slot8                       (WheelItems.Catalog)
//   whp  DynalispDisplayWheelPhases     the phases of its menu of the phases (codes)
//
// A list of commands left empty, or given back as its default, is the default: the setting is
// removed, so a default changed in a new version applies.

using System;
using System.Collections.Generic;
using System.Linq;
using AggioCad.Core.Data;

namespace AggioCad.Windows
{
    static class SettingsMore
    {
        // A text: its default when the setting is not set:
        static readonly (string Tile, string Env, string Default)[] Texts =
        {
            ("psk", "DynalispPhaseSkip", Phases.Skip),
            ("dsk", "DynalispDrawOrderSkip", DrawOrder.Skip),
            ("drf", "DynalispDrawOrderRefresh", DrawOrder.Refresh),
            ("rbo", "DynalispRibbonOff", ""),
            ("whk", WheelItems.Key, WheelItems.DefaultKey),
            ("whp", WheelItems.PhasesEnv, WheelItems.DefaultPhases),
        };


        // A list: its choices (the key written, the label shown), the key shown when the setting
        // is not one of them, the slot given to the Lisp when it changes (null: none):
        sealed class Choice
        {
            public string Tile, Env, Default, Slot;
            public List<(string Key, string Label)> Items;
        }

        static List<Choice> Choices(Bundle b)
        {
            var res = new List<Choice>();
            var presets = Safe(() => DrawOrder.Presets(b));
            res.Add(new Choice
            {
                Tile = "dop", Env = "DynalispDrawOrderPreset",
                Default = presets.FirstOrDefault(p => string.Equals(p, "Default", StringComparison.OrdinalIgnoreCase)) ?? presets.FirstOrDefault() ?? "",
                Items = presets.Select(p => (p, p)).ToList(),
            });
            res.Add(new Choice
            {
                Tile = "dct", Env = "DynalispDisplayColorsTexts", Default = "1", Slot = "dcl",
                Items = new List<(string, string)> { ("0", "Mtext with color codes"), ("1", "Every Mtext"), ("2", "Mtext, texts and attributes") },
            });
            res.Add(new Choice
            {
                Tile = "psl", Env = "DynalispPresetShowLast", Default = "",
                Items = new List<(string, string)> { ("", "All groups"), ("1", "The group shown last") },
            });
            res.Add(new Choice
            {
                Tile = "sam", Env = "DynalispStartActivityMeasure", Default = "Working",
                Items = ActivityGraph.Measures.Select(m => (m, m)).ToList(),
            });
            res.Add(new Choice
            {
                Tile = "whn", Env = WheelItems.Segments, Default = "8",
                Items = new List<(string, string)> { ("4", "4: top, right, bottom, left"), ("8", "8") },
            });
            var wheel = WheelItems.Catalog(Safe(() => Phases.List(b, Settings.LangAcad(Autodesk.AutoCAD.DatabaseServices.HostApplicationServices.Current.UserRegistryProductRootKey))));
            for (int i = 0; i < WheelItems.Places.Length; i++)
                res.Add(new Choice { Tile = "wh" + (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), Env = WheelItems.SlotEnv(i), Default = WheelItems.Defaults[i], Items = wheel });
            return res;
        }

        static List<T> Safe<T>(Func<List<T>> f)
        {
            try { return f() ?? new List<T>(); }
            catch { return new List<T>(); }
        }

        // The values (tile: text, or key of the list) read from the user settings:
        public static Dictionary<string, string> Read(Func<string, string> env, Bundle b)
        {
            var v = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (tile, name, def) in Texts)
                v[tile] = string.IsNullOrWhiteSpace(env(name)) ? def : env(name);
            foreach (var c in Choices(b))
            {
                string k = env(c.Env);
                var hit = c.Items.FirstOrDefault(i => string.Equals(i.Key, k, StringComparison.OrdinalIgnoreCase));
                v[c.Tile] = hit.Label != null ? hit.Key : c.Default;
            }
            return v;
        }

        // The values given to the window:
        public static void Give(Session s, Dictionary<string, string> cur, Bundle b)
        {
            foreach (var (tile, _, _) in Texts) s.Values[tile] = cur[tile];
            foreach (var c in Choices(b))
            {
                s.Lists[c.Tile] = c.Items.Select(i => i.Label).ToList();
                int i = c.Items.FindIndex(x => x.Key == cur[c.Tile]);
                s.Values[c.Tile] = Math.Max(0, i).ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (c.Items.Count == 0) s.Off.Add(c.Tile);
            }
        }

        // The values got back from the window (a list of commands left empty: its default):
        public static Dictionary<string, string> Got(Session s, Dictionary<string, string> was, Bundle b)
        {
            var v = new Dictionary<string, string>(was, StringComparer.Ordinal);
            foreach (var (tile, _, def) in Texts)
                if (s.Values.TryGetValue(tile, out var t))
                    v[tile] = string.IsNullOrWhiteSpace(t) ? def : string.Join(",", t.Split(new[] { ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0));
            foreach (var c in Choices(b))
                if (s.Values.TryGetValue(c.Tile, out var t) && int.TryParse(t, out int i) && i >= 0 && i < c.Items.Count)
                    v[c.Tile] = c.Items[i].Key;
            return v;
        }

        // The user settings to write for the values changed (value null: the setting removed),
        // and the slots to give the Lisp:
        public static (List<(string Name, string Value)> Writes, List<string> Slots) Changes(Dictionary<string, string> old, Dictionary<string, string> cur, Bundle b)
        {
            var w = new List<(string, string)>();
            var slots = new List<string>();
            foreach (var (tile, name, def) in Texts)
                if (old[tile] != cur[tile]) w.Add((name, cur[tile] == def || cur[tile] == "" ? null : cur[tile]));
            foreach (var c in Choices(b))
            {
                if (old[c.Tile] == cur[c.Tile]) continue;
                w.Add((c.Env, cur[c.Tile] == "" ? null : cur[c.Tile]));
                if (c.Slot != null) slots.Add(c.Slot);
            }
            return (w, slots);
        }
    }
}
