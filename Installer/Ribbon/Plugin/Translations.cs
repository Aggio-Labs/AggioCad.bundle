// Translations.cs - the ribbon tabs of AggioCad in the language of the AutoCAD installed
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
// A CUIx holds one language: AggioCad.cuix (the AggioCad tab), AggioDevs.cuix (its AggioDevs tab) and the CUIx of each module that has a
// tab (the Ribbon line of its Modules\<Module>\Module.csv, DynALispModule.cuix) are in English. A tab is in the language of the
// AutoCAD installed (the lcid ending its product key), never in the Language of Agl-Settings,
// which is only the language of the docs: the plugin reads it when it starts (T.Start), and
// the Lisp side gives it again with (Agl:RibbonLang "fr") when DynALisp loads
// (Agl:LangRibbon, Agl:LangAcad of AggioCad.mnl, the same rule). In another language than
// English, the labels and tooltips of each tab are replaced by those of the file beside its CUIx,
// <CUIx name>.Ribbon.<code>.csv (Contents\Resources\AggioCad.Ribbon.fr.csv,
// Modules\Dynalisp\DynALispModule.Ribbon.fr.csv), written by BuildRibbon.py from the Ribbon.<code>.csv
// of the tab (Id;Text;Title;Description, the items found by their UID; the tab is RBN_<menu
// group>_TAB, its menu group the name of its CUIx in capitals); in English, the texts of the CUIx
// are put back. The drop-downs of the parts are
// made again in the language (T.S, the strings of the plugin below). As every change of
// the ribbon, it is done only when AutoCAD is idle with no command running (Host.OnIdle),
// and again when AutoCAD makes the ribbon again (workspace or menus loaded).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Windows;

namespace AggioCad.Ribbon
{
    public static class T
    {
        /// <summary>
        /// The strings of the plugin itself (the drop-downs), by language:
        /// </summary>
        private static readonly Dictionary<string, Dictionary<string, string>> Strings = new()
        {
            ["fr"] = new()
            {
                ["Auto-phase On"] = "Auto-phase activée",
                ["Auto-phase Off"] = "Auto-phase désactivée",
                ["Auto-phase On (reactors off)"] = "Auto-phase activée (réacteurs désactivés)",
                ["None"] = "Aucune",
                ["Unphased"] = "Sans phase",
                ["Any"] = "Toutes",
                ["Select replacement..."] = "Choisir la valeur...",
                ["Level:"] = "Niveau :",
                ["From:"] = "De :",
                ["To:"] = "À :",
                ["Discipline designator"] = "Désignation de discipline",
                ["Major group"] = "Groupe principal",
                ["Minor group"] = "Groupe secondaire",
                ["Status"] = "Statut",
                ["Auto-phase: the objects created by a command go to the active phase."] =
                    "Auto-phase : les objets créés par une commande vont dans la phase active.",
                ["Active phase of the drawing: new objects and phased layer keys go to its layers."] =
                    "Phase active du dessin : les nouveaux objets et les clés de calque en phase vont sur ses calques.",
                ["Layer Transfer: the level of the layer names to change."] =
                    "Transfert de calques : le niveau des noms de calques à changer.",
                ["Layer Transfer: the value of the layers to transfer (Any: every layer)."] =
                    "Transfert de calques : la valeur des calques à transférer (Toutes : chaque calque).",
                ["Layer Transfer: the value to give the layers. The Transfer button transfers the objects selected."] =
                    "Transfert de calques : la valeur à donner aux calques. Le bouton Transférer transfère les objets sélectionnés.",
            },
        };

        /// <summary>
        /// The language when the plugin loads, read by the plugin itself, so the tab is in it
        /// whatever the order in which AutoCAD loads the plugin and AggioCad.mnl: the language of
        /// the AutoCAD installed (the lcid ending its product key, ...\ACAD-A104:40C), English for
        /// another one: the same rule as Agl:LangAcad. DynalispLanguage (Language in Agl-Settings)
        /// is not read: it is the language of the docs only.
        /// </summary>
        private static readonly Dictionary<string, string> Lcids = new(StringComparer.OrdinalIgnoreCase)
            { ["409"] = "en", ["40C"] = "fr" };

        private static readonly List<string> _missed = new();
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, Original> Originals = new();

        private static string _start;

        private static List<Sheet> _sheets = new();

        private static List<Entry> _entries;
        private static Sheet _sheet;      // the tab being translated (Find)
        private static string _file;
        private static bool _dirty;
        private static bool _asked;
        private static bool _tab;
        private static int _applied;
        private static int _tries;
        private static int _panels;
        private static int _panelsDone;
        private static int _items;
        private static int _itemsDone;
        private static int _byId;
        private static int _byMacro;
        private static int _byText;

        /// <summary>
        /// The language of the tab, the one of the AutoCAD installed: en, fr...
        /// </summary>
        public static string Lang { get; private set; } = "en";

        public static bool Due => _dirty && _entries != null;

        /// <summary>
        /// A string of the plugin in the language:
        /// </summary>
        public static string S(string en) =>
            Strings.TryGetValue(Lang, out var d) && d.TryGetValue(en, out var s) ? s : en;

        public static void Start()
        {
            string code = "en";
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey;
                if (Lcids.TryGetValue(root.Substring(root.LastIndexOf(':') + 1), out var c)) code = c;
                _start = code;
            }
            catch (System.Exception ex) { Host.Log(ex.Message); }
            Lang = code;
            Load(code);
            Dirty();
        }

        /// <summary>
        /// (Agl:RibbonLang "fr"): the language of the AutoCAD installed. Returns T.
        /// </summary>
        public static object RibbonLang(ResultBuffer args)
        {
            try
            {
                string code = args?.AsArray().Select(v => v.Value as string).FirstOrDefault(v => v != null);
                code = string.IsNullOrWhiteSpace(code) ? "en" : code.Trim().ToLowerInvariant();
                _asked = true;
                if (code != Lang || _entries == null)
                {
                    Lang = code;
                    Load(code);
                    Host.Rebuild();     // the drop-downs made again in the language
                }

                Dirty();
            }
            catch (System.Exception ex) { Host.Log(ex.Message); }
            return true;
        }

        /// <summary>
        /// (Agl:RibbonLangInfo): what the translation of the tab found, to see why an item is not
        /// translated: the language, the texts read, the items of the tab and how they were found,
        /// and a few items not found (their id | label | macro).
        /// </summary>
        public static object RibbonLangInfo(ResultBuffer args)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "Language: {0} (at startup: {13}, given by Lisp: {1}); texts: {2} ({3}); AggioCad tab: {4}; panels: {5} of {6}; " +
                "items: {7} of {8} (by id {9}, by macro {10}, by label {11}); applied: {14}; not found: {12}",
                Lang, _asked ? "yes" : "no", _entries?.Count ?? 0, _file ?? "none",
                _tab ? "found" : "not found", _panelsDone, _panels, _itemsDone, _items, _byId, _byMacro, _byText,
                _missed.Count == 0 ? "none" : string.Join(" ; ", _missed), _start ?? "not read", _applied);
        }

        /// <summary>
        /// The English title of a panel (the title of the CUIx, before it was translated), so the
        /// parts still find their panel by its title on a translated tab (Host.Panel):
        /// </summary>
        public static string OriginalTitle(RibbonPanelSource src) =>
            src != null && Originals.TryGetValue(src, out var o) ? o.Text : src?.Title;

        public static void Dirty() { _dirty = true; _tries = 0; }

        /// <summary>
        /// Put the texts of the language on each tab (run by Host.OnIdle). False when a tab is not
        /// there yet (tried again later: the AggioCad tab until it comes, the tab of a module 30
        /// times at most, its CUIx may not be loaded).
        /// </summary>
        public static bool Apply()
        {
            var ribbon = ComponentManager.Ribbon;
            _panels = _panelsDone = _items = _itemsDone = _byId = _byMacro = _byText = 0;
            _missed.Clear();
            bool all = true;
            _tab = false;
            foreach (var s in _sheets)
            {
                var tab = ribbon?.Tabs.FirstOrDefault(t => Bare(t.Id) == s.TabId);
                if (tab == null && s.Host)
                    tab = ribbon?.Tabs.FirstOrDefault(t => t.Title == "AggioCad" || t.Title == "DynALisp");
                if (tab == null)
                {
                    if (s.Host) return false;
                    all = false;
                    continue;
                }

                if (s.Host) _tab = true;
                _sheet = s;
                var torg = Originals.GetValue(tab, _ => new Original { Text = tab.Title });
                string ttitle = s.ById.TryGetValue(s.TabId, out var te) && te.Text != "" ? te.Text : torg.Text;
                if (tab.Title != ttitle) tab.Title = ttitle;
                foreach (var panel in tab.Panels)
                {
                    var src = panel.Source;
                    if (src == null) continue;
                    _panels++;
                    var org = Originals.GetValue(src, _ => new Original { Text = src.Title });
                    var e = Find(src.Id, null, org.Text, out _);
                    if (e != null) _panelsDone++;
                    string title = e != null && e.Text != "" ? e.Text : org.Text;
                    if (src.Title != title) src.Title = title;
                    Walk(src.Items);
                }
            }

            _sheet = null;
            if (Lang != "en" && _entries.Count > 0 && _itemsDone == 0)
                Host.Log("the tab could not be translated: no item found, see (Agl:RibbonLangInfo).");
            _applied++;
            if (!all && ++_tries < 30) return false;
            _dirty = false;
            return true;
        }

        /// <summary>
        /// The tabs: the host (AggioCad.cuix, menu group DYNALISP), its AggioDevs tab (AggioDevs.cuix,
        /// Developer.cs), then each module whose manifest has a Ribbon line, with their CUIx: (tab UID,
        /// the file of its texts without its language).
        /// </summary>
        private static List<(string Tab, string Base, bool Host)> Tabs()
        {
            var tabs = new List<(string, string, bool)>
            {
                ("RBN_DYL_TAB", Path.Combine(Host.Resources, "AggioCad.Ribbon"), true),
                ("RBN_AGGIODEVS_TAB", Path.Combine(Host.Resources, "AggioDevs.Ribbon"), false),
            };
            try
            {
                string mods = Path.Combine(Host.Bundle, "Contents", "Modules");
                if (Directory.Exists(mods))
                {
                    foreach (var dir in Directory.GetDirectories(mods).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                    {
                        string man = Path.Combine(dir, "Module.csv");
                        if (!File.Exists(man)) continue;
                        string cuix = File.ReadAllLines(man).Select(l => l.Split(';'))
                            .Where(f => f.Length >= 2 && f[0].Trim().Equals("Ribbon", StringComparison.OrdinalIgnoreCase))
                            .Select(f => f[1].Trim()).FirstOrDefault();
                        if (string.IsNullOrEmpty(cuix)) continue;
                        string name = Path.GetFileNameWithoutExtension(cuix);
                        string group = new string(name.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
                        tabs.Add(("RBN_" + group + "_TAB", Path.Combine(dir, name + ".Ribbon"), false));
                    }
                }
            }
            catch (System.Exception ex) { Host.Log(ex.Message); }
            return tabs;
        }

        private static void Load(string code)
        {
            _entries = new List<Entry>();
            _sheets = new List<Sheet>();
            var files = new List<string>();
            foreach (var (tab, bas, host) in Tabs())
            {
                var s = new Sheet { TabId = tab, Host = host };
                _sheets.Add(s);
                if (code == "en") continue;
                try
                {
                    string path = bas + "." + code + ".csv";
                    s.File = File.Exists(path) ? Path.GetFileName(path) : Path.GetFileName(path) + " missing";
                    files.Add(s.File);
                    if (File.Exists(path))
                    {
                        foreach (var line in File.ReadAllLines(path).Skip(1))
                        {
                            var f = line.Split(';');
                            if (f.Length >= 6 && f[0].Trim() != "")
                                s.Entries.Add(new Entry { Id = f[0].Trim(), Macro = f[1].Trim(), English = Norm(f[2]), Text = f[3], Title = f[4], Desc = f[5] });
                        }
                    }
                }
                catch (System.Exception ex) { Host.Log(ex.Message); }
                foreach (var e in s.Entries)
                {
                    s.ById[e.Id] = e;
                    if (e.English != "" && !s.ByEnglish.ContainsKey(e.English)) s.ByEnglish[e.English] = e;
                }

                // the longest macro first: the items of the Quick Draw gallery all end with its command
                s.ByMacro = s.Entries.Where(e => e.Macro != "").OrderByDescending(e => e.Macro.Length).ToList();
                _entries.AddRange(s.Entries);
            }

            _file = files.Count == 0 ? null : string.Join(", ", files);
        }

        /// <summary>
        /// A label with its spaces and line breaks made one space:
        /// </summary>
        private static string Norm(string s) => string.Join(" ", (s ?? "").Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));

        /// <summary>
        /// The UID of an item without the prefix AutoCAD may give it (DYNALISP.RBN_DYL_...):
        /// </summary>
        private static string Bare(string id) => id == null ? null : id.Substring(id.LastIndexOf('.') + 1);

        private static Entry Find(string id, string macro, string english, out int how)
        {
            how = 0;
            var s = _sheet;
            if (s == null || s.Entries.Count == 0) return null;
            string bare = Bare(id);
            if (bare != null && s.ById.TryGetValue(bare, out var e)) { how = 1; return e; }
            if (!string.IsNullOrWhiteSpace(macro))
            {
                string m = macro.TrimEnd(' ', '\r', '\n', ';');
                foreach (var x in s.ByMacro)
                    if (m.EndsWith(x.Macro, StringComparison.OrdinalIgnoreCase)) { how = 2; return x; }
            }

            if (s.ByEnglish.TryGetValue(Norm(english), out e)) { how = 3; return e; }
            return null;
        }

        private static void Walk(IEnumerable<RibbonItem> items)
        {
            foreach (var it in items)
            {
                if (it == null) continue;

                // The drop-downs of the parts (DYL_*) and their items are the plugin's own: they
                // are made in the language (T.S), never touched here (a RibbonCombo is also a
                // RibbonListButton, its items would get back a text kept from before):
                if ((it.Id != null && it.Id.StartsWith("DYL_", StringComparison.Ordinal)) || it is RibbonCombo) continue;
                Item(it);
                if (it is RibbonRowPanel rp) Walk(rp.Items);
                else if (it is RibbonListButton lb) Walk(lb.Items.OfType<RibbonItem>());
            }
        }

        private static void Item(RibbonItem it)
        {
            // Only the buttons of the CUIx: not the separators, breaks, labels and drop-downs:
            if (!(it is RibbonButton)) return;
            if (it.Id != null && it.Id.StartsWith("DYL_", StringComparison.Ordinal)) return;   // the items of the parts
            var org = Originals.GetValue(it, _ =>
                it.ToolTip is RibbonToolTip t0 ? new Original { Text = it.Text, Title = t0.Title, Content = t0.Content }
                                               : new Original { Text = it.Text, Tip = it.ToolTip, Plain = true });
            string macro = (it as RibbonButton)?.CommandParameter as string;
            _items++;
            var e = Find(it.Id, macro, org.Text, out int how);
            if (e != null)
            {
                _itemsDone++;
                if (how == 1) _byId++; else if (how == 2) _byMacro++; else _byText++;
            }
            else if (Lang != "en" && _missed.Count < 6)
            {
                _missed.Add((it.Id ?? "") + " | " + Norm(org.Text) + " | " + (macro ?? "").Trim());
            }

            string text = e != null && e.Text != "" ? Lines(e.Text, org.Text) : org.Text;

            // A split button that follows the item picked last shows the text of that item
            // (translated with it); one that keeps its name (the Quick Draw gallery) shows its own:
            bool follows = it is RibbonListButton lb && lb.IsSynchronizedWithCurrentItem;
            if (!follows && it.Text != text) it.Text = text;

            // No text in the language (English): the tooltip of the CUIx back, also when it was
            // not a RibbonToolTip (null or a string) and the language gave it one:
            if (e == null && org.Plain)
            {
                if (!Equals(it.ToolTip, org.Tip)) it.ToolTip = org.Tip;
            }
            else if (it.ToolTip is RibbonToolTip tt)
            {
                string title = e != null && e.Title != "" ? e.Title : org.Title;
                object content = e != null && e.Desc != "" ? e.Desc : org.Content;
                if (tt.Title != title) tt.Title = title;
                if (!Equals(tt.Content, content)) tt.Content = content;
            }
            else if (e != null && (e.Title != "" || e.Desc != ""))
            {
                it.ToolTip = new RibbonToolTip { Title = e.Title != "" ? e.Title : text, Content = e.Desc };
            }
        }

        /// <summary>
        /// The label on two lines when the label of the CUIx is (a large button), cut at the
        /// space nearest its middle, as two_lines of BuildRibbon.py:
        /// </summary>
        private static string Lines(string text, string org)
        {
            if (org == null) return text;
            string br = org.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : org.Contains('\r', StringComparison.Ordinal) ? "\r" : org.Contains('\n', StringComparison.Ordinal) ? "\n" : null;
            if (br == null || text.Contains('\r', StringComparison.Ordinal) || text.Contains('\n', StringComparison.Ordinal)) return text;
            int best = -1;
            for (int i = 0; i < text.Length; i++)
                if (text[i] == ' ' && (best < 0 || Math.Abs(i - (text.Length / 2.0)) < Math.Abs(best - (text.Length / 2.0)))) best = i;
            return best < 0 ? text : text.Substring(0, best) + br + text.Substring(best + 1);
        }

        /// <summary>
        /// ---- the tab ----
        /// </summary>
        private sealed class Entry
        {
            public string Id;
            public string Macro;
            public string English;
            public string Text;
            public string Title;
            public string Desc;
        }

        /// <summary>
        /// A tab and the texts of the language for it (none in English), found by the UID of an
        /// item, else by its macro (AutoCAD may not give an item of a partial CUIx its UID), else by
        /// its English label:
        /// </summary>
        private sealed class Sheet
        {
            public string TabId;
            public string File;
            public bool Host;
            public List<Entry> Entries = new();
            public Dictionary<string, Entry> ById = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, Entry> ByEnglish = new(StringComparer.OrdinalIgnoreCase);
            public List<Entry> ByMacro = new();
        }

        /// <summary>
        /// The texts of the CUIx (English) of each item, kept on the item itself the first time it
        /// is seen (a ribbon made again has new items, in English again):
        /// </summary>
        private sealed class Original
        {
            public string Text;
            public string Title;
            public object Content;
            public object Tip;
            public bool Plain;   // its tooltip was not a RibbonToolTip (kept in Tip)
        }
    }

    /// <summary>
    /// The Lisp functions of the translation. AutoCAD registers the LispFunction methods only of
    /// the classes listed in [assembly: CommandClass] (Plugin.cs): a static class like T is not
    /// one, so they are here.
    /// </summary>
    public class LangCommands
    {
        /// <summary>
        /// (Agl:RibbonLang "fr"): the language of the AutoCAD installed, given when DynALisp loads. Returns T.
        /// </summary>
        [LispFunction("Agl:RibbonLang")]
        public static object RibbonLang(ResultBuffer args) => T.RibbonLang(args);

        /// <summary>
        /// (Agl:RibbonLangInfo): what the translation of the tab found.
        /// </summary>
        [LispFunction("Agl:RibbonLangInfo")]
        public static object RibbonLangInfo(ResultBuffer args) => T.RibbonLangInfo(args);
    }
}
