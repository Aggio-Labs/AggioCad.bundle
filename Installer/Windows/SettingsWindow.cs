// SettingsWindow.cs - AggioCad.Windows: the Settings window (Agl-Settings) made in .NET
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
// The Settings window (Resources\Res\Agl-Settings.xaml, its pages, and its sub-windows) shown on the
// settings read here (Settings.cs of AggioCad.Core: what the Lisp reads, checked by the witness),
// so it opens from the Start page without a drawing too:
//
//   (Agl:SettingsWindow "open" have)    from c:Agl-Settings: the settings read, the window shown;
//   (Agl:SettingsWindow "resume" have)  shown again on the values being edited, after the Lisp
//                                       ran the command of an open button
//
// have: the parts the Lisp has loaded (Agl:SetHave, the groups of SettingsHave). It returns
// (status) as Agl:Window does: 0 Cancel, 1 Save, 4 to 8 an open button that runs a command
// (Win.Close of the window: the Lisp runs it, then calls "resume"), with ("ado" . "1") for the
// Draw Order button (5), which applies the Auto draw order changed first; 9 User Files (the
// settings read again when it comes back: they may have been imported), 10 the Startup Suite,
// 11 Layer Keys; nil when the window could not be shown (the reason on the command line). The
// button 20 (Reset of the window places) is done here, the window shown again. The window opens
// on its first page (All settings), and comes back from a command on the page it was on.
//
// Save writes the user settings changed (Settings.Writes, as the setters of Agl:SetApply write
// them, and those of SettingsMore.cs, which nothing else applies), PrepSuite.csv and DisplayColors.csv (SettingsColors.cs), and adds the values changed
// to DynalispSettingsPending: the Lisp
// applies them (Agl:SetPending: Agl:SetApply on them only) right away when it opened the window,
// or when the next drawing opens when the Start page opened it without a drawing (ShowAlone): its
// buttons that run a command are greyed out then, their tooltip saying to open a drawing.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AggioCad.Core.Data;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: CommandClass(typeof(AggioCad.Windows.SettingsLisp))]

namespace AggioCad.Windows
{
    /// <summary>
    /// The Lisp function, its types those of this assembly only: a AggioCad.Core.dll not loaded
    /// fails the call (caught), never the plugin:
    /// </summary>
    public class SettingsLisp
    {
        [LispFunction("Agl:SettingsWindow")]
        public object Window(ResultBuffer args)
        {
            try
            {
                var a = Lisp.Read(args);
                bool resume = a.Count > 0 && a[0] is string w && w == "resume";
                var have = new HashSet<string>(a.Count > 1 && a[1] is Lisp.List l ? l.Select(Lisp.Str) : Enumerable.Empty<string>(), StringComparer.Ordinal);
                return SettingsWindow.FromLisp(resume, have);
            }
            catch (System.Exception e)
            {
                try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\n--> Unable to show the Settings: " + Bridge.Message(e)); } catch { }
                return null;
            }
        }
    }

    internal static class SettingsWindow
    {
        private const string File = "Agl-Settings.xaml";
        private const string Pending = "DynalispSettingsPending";
        private const string NoDrawing = "Open a drawing to use this.";

        /// <summary>
        /// The button that resets the sizes and places of the windows (Win.Close 20):
        /// </summary>
        private const int ResetPlaces = 20;

        /// <summary>
        /// The buttons that close the window to run a command (Win.Close 4 to 8):
        /// </summary>
        private static readonly string[] Commands = { "lph", "ldo", "svm", "lol", "rvm", "ufl", "sui", "lkw", "lkp", "lko" };

        /// <summary>
        /// The values when the window opened and those being edited, kept while the Lisp runs the
        /// command of an open button:
        /// </summary>
        private static SettingsValues _old;

        /// <summary>
        /// The values when the window opened and those being edited, kept while the Lisp runs the
        /// command of an open button:
        /// </summary>
        private static SettingsValues _cur;

        /// <summary>
        /// The colours of Display colors when the window opened and being edited (mode key, code,
        /// color; SettingsColors.cs), kept the same way:
        /// </summary>
        private static List<string[]> _colorsOld;

        /// <summary>
        /// The colours of Display colors when the window opened and being edited (mode key, code,
        /// color; SettingsColors.cs), kept the same way:
        /// </summary>
        private static List<string[]> _colorsCur;

        /// <summary>
        /// The settings of SettingsMore.cs, kept the same way; the page shown (win/page); the
        /// settings to read again when the window comes back (after User Files):
        /// </summary>
        private static Dictionary<string, string> _moreOld;

        /// <summary>
        /// The settings of SettingsMore.cs, kept the same way; the page shown (win/page); the
        /// settings to read again when the window comes back (after User Files):
        /// </summary>
        private static Dictionary<string, string> _moreCur;
        private static string _page;
        private static bool _reread;

        private static string Contents => Path.Combine(StartPage.Root(), "Contents");
        private static string Res => Path.Combine(Contents, "Resources", "Res");
        private static string ProductKey => HostApplicationServices.Current.UserRegistryProductRootKey;
        private static string EnvKey => ProductKey + @"\FixedProfile\General";

        private static Bundle Bundle => AggioCad.Core.Plugin.BundleOf(Contents);

        private static string Prep => Path.Combine(Res, "PrepSuite.csv");

        /// <summary>
        /// The window from c:Agl-Settings: (status), (5 ("ado" . "1")) for the Draw Order button:
        /// </summary>
        public static ResultBuffer FromLisp(bool resume, HashSet<string> loaded)
        {
            Func<string, bool> have = loaded.Contains;
            if (!resume || _cur == null || _reread)
            {
                _old = Read(have);
                _cur = Read(have);
                _colorsOld = ReadColors();
                _colorsCur = ReadColors();
                _moreOld = SettingsMore.Read(Env, Bundle);
                _moreCur = SettingsMore.Read(Env, Bundle);
                if (!resume) _page = null;
                _reread = false;
            }
            else
            {
                // (Draw Order sets Auto draw order itself: what it left is the value kept and the
                // value to compare, as Dyl:SetDrawOrder did)
                _old.Ado = _cur.Ado = have(SettingsHave.DrawOrder) && Env("DynalispDrawOrderAuto") == "1";
            }

            int status = Show(have, true);
            var rb = new ResultBuffer();
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)LispDataType.Int16, (short)status));
            if (status == 5)
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                rb.Add(new TypedValue((int)LispDataType.Text, "ado"));
                rb.Add(new TypedValue((int)LispDataType.Text, _cur.Ado ? "1" : "0"));
                rb.Add(new TypedValue((int)LispDataType.DottedPair));
            }

            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            if (status < 4) { _old = _cur = null; _colorsOld = _colorsCur = null; _moreOld = _moreCur = null; _page = null; }
            _reread = status == 9;
            return rb;
        }

        /// <summary>
        /// The window from the Start page, without a drawing: saved, its settings applied by the
        /// first drawing that opens (StartPage.cs):
        /// </summary>
        public static void ShowAlone()
        {
            var have = Alone();
            _old = Read(have);
            _cur = Read(have);
            _colorsOld = ReadColors();
            _colorsCur = ReadColors();
            _moreOld = SettingsMore.Read(Env, Bundle);
            _moreCur = SettingsMore.Read(Env, Bundle);
            _page = null;
            try { Show(have, false); }
            finally { _old = _cur = null; _colorsOld = _colorsCur = null; _moreOld = _moreCur = null; _page = null; }
        }

        /// <summary>
        /// (getenv name), (setenv name value):
        /// </summary>
        private static string Env(string name)
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(EnvKey))
                    return key?.GetValue(name) as string;
            }
            catch { return null; }
        }

        private static void SetEnv(string name, string value)
        {
            using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(EnvKey))
                key?.SetValue(name, value ?? "");
        }

        /// <summary>
        /// A setting removed (its default applies):
        /// </summary>
        private static void Unset(string name)
        {
            using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(EnvKey))
                key?.DeleteValue(name, false);
        }

        /// <summary>
        /// The current profile of AutoCAD (the default value of its Profiles key):
        /// </summary>
        private static string Profile()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(ProductKey + @"\Profiles"))
                    return key?.GetValue("") as string ?? "";
            }
            catch { return ""; }
        }

        private static int Dimzin()
        {
            try { return AcApp.DocumentManager.MdiActiveDocument != null ? Convert.ToInt32(AcApp.GetSystemVariable("DIMZIN"), CultureInfo.InvariantCulture) : 0; }
            catch { return 0; }
        }

        /// <summary>
        /// The colours of Display colors (Res\DisplayColors.csv, its user copy):
        /// </summary>
        private static List<string[]> ReadColors() => SettingsColors.Read(Bundle, Bundle.UserFile(SettingsColors.File(Res)));

        /// <summary>
        /// The code of the language of AggioCad ("en", "fr"):
        /// </summary>
        private static string LangCode()
        {
            string lang = Settings.Lang(Env, ProductKey);
            return Settings.Langs.Where(l => l.Key == lang).Select(l => l.Code).FirstOrDefault() ?? "en";
        }

        /// <summary>
        /// The parts loaded without a drawing (no Lisp to ask): a Remote file of the host is loaded
        /// in every drawing, a plugin when AutoCAD loaded it; no command can run:
        /// </summary>
        private static Func<string, bool> Alone()
        {
            string remote = Path.Combine(Contents, "Resources", "Remote");
            bool Lsp(string f) => System.IO.File.Exists(Path.Combine(remote, f + ".lsp"));
            bool Dll(string n) => AppDomain.CurrentDomain.GetAssemblies().Any(x => x.GetName().Name == n);
            var have = new Dictionary<string, bool>
            {
                [SettingsHave.Setup] = Lsp("Agl-DrawingSetup"),
                [SettingsHave.Phase] = Lsp("Agl-LayerPhase"),
                [SettingsHave.DrawOrder] = Lsp("Agl-DrawOrder"),
                [SettingsHave.LayerKey] = Lsp("Agl-LayerKey"),
                [SettingsHave.Display] = Lsp("Agl-EnvColor"),
                [SettingsHave.Prefs] = Lsp("Agl-FilePrefs"),
                [SettingsHave.SysVar] = Lsp("Agl-SysVars"),
                [SettingsHave.Revisions] = Lsp("Agl-Revisions"),
                [SettingsHave.Shrinkwrap] = Lsp("Agl-Shrinkwrap"),
                [SettingsHave.CleanStartup] = Dll("AggioCad.Startup"),
                [SettingsHave.SheetSets] = Dll("AggioCad.Startup"),
                [SettingsHave.Converted] = Dll("AggioCad.Properties"),
                [SettingsHave.StartPage] = true,
                [SettingsHave.Activity] = true,
                [SettingsHave.FileTabs] = Dll("AggioCad.Ribbon"),
            };
            return g => have.TryGetValue(g, out bool on) && on;
        }

        private static SettingsValues Read(Func<string, bool> have) =>
            Settings.Read(Env, have, Bundle.Read(Bundle.UserFile(Prep)), ProductKey, Dimzin());

        /// <summary>
        /// The window shown on _cur; Save writes what changed. Returns the button that closed it
        /// (shown again after Reset of the window places):
        /// </summary>
        private static int Show(Func<string, bool> have, bool drawing)
        {
            while (true)
            {
                int status = ShowOnce(have, drawing);
                if (status != ResetPlaces) return status;
                Unset("DynalispWindowPlaces");
            }
        }

        private static int ShowOnce(Func<string, bool> have, bool drawing)
        {
            var s = new Session { ShowRoot = w => AcApp.ShowModalWindow(Bridge.MainWindow(), w, false), Dark = Bridge.DarkTheme(), FitToScreen = true, Places = new Places() };
            bool git = Directory.Exists(Path.Combine(StartPage.Root(), ".git"));
            foreach (var v in Settings.Vals(_cur, have, git, Profile()))
            {
                if (v.Key.EndsWith("/list", StringComparison.Ordinal)) s.Lists[v.Key.Substring(0, v.Key.Length - 5)] = v.List;
                else if (v.Key.EndsWith("/off", StringComparison.Ordinal)) s.Off.Add(v.Key.Substring(0, v.Key.Length - 4));
                else s.Values[v.Key] = v.Text;
            }

            // (the open buttons of Layer keys run the commands of the reactors' cards:)
            if (s.Off.Contains("lph")) s.Off.Add("lkp");
            if (s.Off.Contains("lol")) s.Off.Add("lko");

            // (the open button of Scaled lineweights, its layer 0 and non-plotting layers:)
            if (s.Off.Contains("slw")) s.Off.Add("slm");
            if (!drawing)
            {
                foreach (var k in Commands)
                {
                    s.Off.Add(k);
                    s.Tips[k] = NoDrawing;
                }
            }

            foreach (var (page, target) in Docs()) s.Values[Session.DocsKey(page)] = target;
            SettingsColors.Give(s, Bundle, Res, _colorsCur, _cur.Dcl, LangCode());
            SettingsMore.Give(s, _moreCur, Bundle);
            if (_page != null) s.Values["win/page"] = _page;

            // Plot style picked while the tab shown has no plot style table (PlotStyleCheck.cs):
            s.Note = (k, v) =>
            {
                if (k != "slw" && k != "dcl") return null;
                var keys = k == "slw" ? Settings.Lineweights.Select(l => l.Key) : Settings.DisplayColors.Select(l => l.Key);
                string ps = (keys.ToList().IndexOf("PlotStyle") + 1).ToString(CultureInfo.InvariantCulture);
                string m = drawing && v == ps ? PlotStyleCheck.Missing(AcApp.DocumentManager.MdiActiveDocument, out _) : null;
                return m == null ? "" : "Plot style: " + m;
            };
            int status = s.Show(Path.Combine(Res, File));
            _page = s.Values.TryGetValue("win/page", out var shown) ? shown : null;
            if (status == 0) return 0;
            _cur = Settings.Get(_cur, s.Values, have);
            _colorsCur = SettingsColors.Got(s) ?? _colorsCur;
            _moreCur = SettingsMore.Got(s, _moreCur, Bundle);
            if (status == 1) Save(drawing);
            return status;
        }

        /// <summary>
        /// The Open Docs buttons of the window and of its sub-windows (their Win.Docs): the page on
        /// the docs website, in the language of DynALisp when it has it there (DocsPages.txt):
        /// </summary>
        private static IEnumerable<(string, string)> Docs()
        {
            const string web = "https://aggio-labs.github.io/AggioCad.docs/";
            HashSet<string> pages;
            try { pages = new HashSet<string>(System.IO.File.ReadAllLines(Path.Combine(Contents, "Resources", "DocsPages.txt")).Select(l => l.Split('\t')[0]), StringComparer.OrdinalIgnoreCase); }
            catch { pages = new HashSet<string>(); }
            bool fr = Settings.Lang(Env, ProductKey) == "French";
            foreach (var page in new[] { @"Core\Agl-Settings.htm", @"Output\Agl-CmdOptimizer.htm" })
            {
                string rel = "AggioCad/" + page.Replace('\\', '/');
                string frRel = rel.Substring(0, rel.Length - 4) + ".fr.htm";
                yield return (page, web + (fr && pages.Contains(frRel) ? frRel : rel).Replace(" ", "%20", StringComparison.Ordinal));
            }
        }

        /// <summary>
        /// The user settings changed written, PrepSuite.csv when its steps changed, and the values
        /// changed added to those the Lisp applies (DynalispSettingsPending):
        /// </summary>
        private static void Save(bool drawing)
        {
            var changed = Settings.Changed(_old, _cur);

            // the colours of Display colors changed: written, and dcl given to the Lisp, which tells
            // the plugin (Agl:DisplayColorsSet):
            bool colors = _colorsOld != null && _colorsCur != null && !SettingsColors.Same(_colorsOld, _colorsCur);
            if (colors)
            {
                var b = Bundle;
                if (!SettingsColors.Write(b, Res, _colorsCur))
                {
                    System.Windows.MessageBox.Show("Unable to write:\n" + b.UserFileW(SettingsColors.File(Res)) + "\n\nClose it in Excel (or any other program) and try again.",
                                                   "AggioCad - Settings", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                }
            }

            var (more, moreSlots) = SettingsMore.Changes(_moreOld, _moreCur, Bundle);
            foreach (var (name, value) in more)
                if (value == null) Unset(name); else SetEnv(name, value);

            // (the measure of the active time: the Start page shown again on it)
            if (more.Any(m => m.Name == "DynalispStartActivityMeasure")) StartPage.Apply();

            // (the Display wheel: its shortcut read again)
            if (more.Any(m => m.Name.StartsWith("DynalispDisplayWheel", StringComparison.Ordinal))) Wheel.Reload();
            if (changed.Count == 0 && !colors && moreSlots.Count == 0) return;
            foreach (var (name, value) in Settings.Writes(_cur, changed, Env)) SetEnv(name, value);
            if (changed.Contains("cfg"))
            {
                var b = Bundle;
                if (!b.Write(Settings.PrepRows(_cur.Cfg), b.UserFileW(Prep)))
                {
                    System.Windows.MessageBox.Show("Unable to write:\n" + b.UserFileW(Prep) + "\n\nClose it in Excel (or any other program) and try again.",
                                                   "AggioCad - Settings", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                }
            }

            var pending = (Env(Pending) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            SetEnv(Pending, string.Join(",", pending.Union(changed).Union(moreSlots).Union(colors ? new[] { "dcl" } : new string[0])));
            if (!drawing)
            {
                // (what this plugin does itself follows at once: the Start page, the active time)
                if (changed.Contains("act")) Activity.Flush();
                if (changed.Contains("stp") || changed.Contains("act")) StartPage.Apply();
            }
        }
    }
}
