// PresetTabs.cs - AggioCad.Windows: the preset windows whose data AggioCad.Core.dll makes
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
// The tabs of the Manager moved to .NET, each one a Lisp function of its own, (Dyl:<X>Window file
// ctx), that shows its window (file: its .xaml in Res, full path) on the presets made and read
// back by AggioCad.Core.dll (Data\PresetTab.cs and the class of the tab) with no Lisp in between:
//
//   (Agl:AsmWindow file ctx)     the Assembly Presets (AsmTab, Res\Agl-AssemblyPresets.xaml)
//   (Agl:HatchWindow file ctx)   the Hatch Presets (HatchTab, Res\Agl-HatchPresets.xaml)
//   (Agl:MatWindow file ctx)     the Materials (MatTab, Res\Agl-Materials.xaml)
//   (Agl:ShapeWindow file ctx)   Quick Shape (ShapeTab, Res\Agl-QuickShape.xaml)
//   (Agl:QuickDrawWindow file ctx)   Quick Draw (QuickDrawTab, Res\Agl-QuickDraw.xaml)
//   (Agl:ComponentWindow file ctx)   the Components of the catalogs (ComponentTab,
//                                Res\Agl-Components.xaml)
//
// The 860 assemblies, made into rows by the Core, given to the Lisp, then by the Lisp to
// Agl:Window, took most of the time of the tab. The Lisp (Agl:QuickDrawAsmDialog of
// Apps\Draw\Agl-QuickDraw.lsp, Remote>>Agl:MaterialTab of Remote\Agl-Materials.lsp,
// Agl:QuickShapeDialog of Apps\Draw\Agl-QuickShape.lsp, Agl:QuickDrawDialog of
// Apps\Draw\Agl-QuickDraw.lsp) gives what only it has, ctx
// ((key . value) ...):
//
//   ("contents" . path)          the Contents folder of DynALisp (*agl:contents)
//   ("vars" cannoscale measurement insunits lunits luprec dimzin)   the system variables
//   ("keys" key ...)             the names of the layer keys defined (Remote>>Agl:LayerKeyRead)
//   ("select" . id)              the preset to show (absent: the one shown last)
//   ("shw" . group)              the Show group shown last (DynalispPresetShow..., used
//                                when DynalispPresetShowLast is "1")
//   ("pats" (pattern units file) ...)   the units of the patterns of Agl:AsmTabPats or
//                                Agl:PresetTabPats ("" when no file has it)
//   ("found" pattern ...)        the Hatch Presets: the patterns of the .pat files of the
//                                support path (Remote>>Agl:SupportDefs)
//   ("shapes" shape ...)         Quick Shape: the shapes of the libraries (Agl:QuickShapeList),
//                                given again when a shape was added
//   ("taken" (NAME what) ...)    a tool with commands: the names an alias cannot take
//                                (Remote>>Agl:PresetCmdsTaken)
//   ("cmdnames" name ...)        a tool with commands, after status -4: those of the new
//                                aliases that are commands of AutoCAD (getcname)
//   ("border" . key)             the Assembly Presets: the layer key of the border of the Quick
//                                Draw preset the window is opened from (absent: from no preset)
//   ("rows" (preset) ...)        the Assembly Presets: the assemblies, when the Lisp reads them
//   ("asms" (id name bearing layers width preview description) ...)   Quick Draw: the
//                                assemblies sorted and what is shown of each one, when the Lisp
//                                makes them (Agl:QuickDrawTabAsms), given again after the
//                                Assembly Presets window
//   ("resume" . T)               the window shown again after a status for the Lisp (see
//                                below), on the presets being edited, with what it gives them:
//                                ("renames" (old . new) ...) the groups renamed in the Preset
//                                Groups window, ("put" (column . value) ...) values given to
//                                the presets selected, ("addpat" . pattern) a pattern added to
//                                the Pattern list, ("addfound" . pattern) one found once rebuilt
//   ("specs" (id . spec) ...)    the Components: the preview of each component (its first
//                                size), made by the Lisp (Agl:ComponentsSpecs)
//   ("vals" (key . value) ...)   the values of Agl:WinShow: the tabs of the Manager and the
//                                Open Docs buttons
//
// and gets (status ("tab" . "i") ("id" . id) ("written" . "1") ("counts" (GROUP . n) ...)
// ("shown" cell ...) ("sel" (cell ...) ...) ("names" alias ...)):
//
//   nil   the window is shown modeless (the tab of the Manager), nothing to do yet
//   -1    the Lisp reads the assemblies: called again with ("rows" ...) (Quick Draw: with
//         what is shown of them, ("asms" ...))
//   -2    the materials cannot be read (a default file missing)
//   -3    called again with the units of the patterns (pats) and the patterns found (found),
//         Quick Shape its shapes (shapes) and the names an alias cannot take (taken): asked
//         only when the window opens, so a click of the Manager is answered at once
//   -4    a tool with commands, saving: called again (resume) with those of the new aliases
//         (names) that are commands of AutoCAD (cmdnames); none, the presets are saved,
//         else the first one is removed and the window shown again with why
//   0     Cancel
//   1, 2  OK or Draw (the preset selected: id, shown), Save; written when the presets were
//         saved (and the aliases, a tool with commands)
//   4     Quick Shape, Open library: saved, as Save (shown: the library of its shape to open)
//   8     the Preset Groups window to show (counts: the presets of each group), then this
//         window again (resume)
//   90    another tab of the Manager picked (tab): saved, as Save
//   other the codes the Lisp runs (an open button, a pick in the drawing): the preset shown
//         (shown) and those selected in the order of the list (sel, the Hatch Presets 7), then
//         this window again (resume); the other codes of 3 or more show it again at once
//
// The rows sent, the presets being edited and the window waiting for a click of the Manager are
// kept here between two calls, for each tab; the sort and the preset shown last for the session.
// The Show group shown last is saved here (setenv) when the windows open on it (Group shown at
// opening of Agl-Settings, DynalispPresetShowLast "1").

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AggioCad.Core.Data;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: CommandClass(typeof(AggioCad.Windows.PresetTabs))]

namespace AggioCad.Windows
{
    /// <summary>
    /// The Lisp functions, their types those of this assembly only: a AggioCad.Core.dll not loaded
    /// fails the call (caught), never the plugin:
    /// </summary>
    public class PresetTabs
    {
        [LispFunction("Agl:AsmWindow")]
        public object Asm(ResultBuffer args) => Show(args, "Agl:AsmWindow", () => TabRun.Asm);

        [LispFunction("Agl:HatchWindow")]
        public object Hatch(ResultBuffer args) => Show(args, "Agl:HatchWindow", () => TabRun.Hatch);

        [LispFunction("Agl:MatWindow")]
        public object Mat(ResultBuffer args) => Show(args, "Agl:MatWindow", () => TabRun.Mat);

        [LispFunction("Agl:ShapeWindow")]
        public object Shape(ResultBuffer args) => Show(args, "Agl:ShapeWindow", () => TabRun.Shape);

        [LispFunction("Agl:ComponentWindow")]
        public object Component(ResultBuffer args) => Show(args, "Agl:ComponentWindow", () => TabRun.Component);

        [LispFunction("Agl:QuickDrawWindow")]
        public object QuickDraw(ResultBuffer args) => Show(args, "Agl:QuickDrawWindow", () => TabRun.QuickDraw);

        private static object Show(ResultBuffer args, string name, Func<TabKind> kind)
        {
            string what = "the window";
            try
            {
                var k = kind();
                what = k.What;
                var a = Lisp.Read(args);
                string file = a.Count > 0 ? a[0] as string : null;
                if (string.IsNullOrEmpty(file)) throw new ArgumentException("(" + name + " file ctx): no file given");
                return TabRun.Run(k, file, a.Count > 1 ? a[1] as Lisp.List : null);
            }
            catch (System.Exception e)
            {
                try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\n--> Unable to show " + what + ": " + Bridge.Message(e)); } catch { }
                return null;
            }
        }
    }

    internal static class TabRun
    {
        public static readonly TabKind Asm = new AsmKind();
        public static readonly TabKind Hatch = new HatchKind();
        public static readonly TabKind Mat = new MatKind();
        public static readonly TabKind Shape = new ShapeKind();
        public static readonly TabKind QuickDraw = new QuickDrawKind();
        public static readonly TabKind Component = new ComponentKind();

        public static Lisp.List Get(Lisp.List ctx, string key)
        {
            if (ctx == null) return null;
            foreach (var x in ctx)
                if (x is Lisp.List l && l.Count > 0 && l[0] as string == key) return l;
            return null;
        }

        /// <summary>
        /// The value of a pair (key . value), null when absent or nil:
        /// </summary>
        public static object One(Lisp.List ctx, string key)
        {
            var l = Get(ctx, key);
            return l != null && l.Count > 1 ? l[1] : null;
        }

        public static int Int(object o) => o switch
        {
            short s => s,
            int i => i,
            long l => (int)l,
            double d => (int)d,
            string t when int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) => v,
            _ => 0,
        };

        public static List<string> Strs(Lisp.List l) => l == null ? new List<string>() : l.Skip(1).Select(Lisp.Str).ToList();

        public static object Run(TabKind k, string file, Lisp.List ctx)
        {
            var b = AggioCad.Core.Plugin.BundleOf(One(ctx, "contents") as string);
            if (b == null) throw new ArgumentException("(Agl:Window of " + k.What + " file ctx): no Contents folder given");
            var v = Get(ctx, "vars");
            var u = new Units
            {
                CannoScale = v != null && v.Count > 1 ? Real(v[1]) : null,
                Measurement = v != null && v.Count > 2 ? Int(v[2]) : 1,
                Insunits = v != null && v.Count > 3 ? Int(v[3]) : 4,
                Lunits = v != null && v.Count > 4 ? Int(v[4]) : 2,
                Luprec = v != null && v.Count > 5 ? Int(v[5]) : 4,
                Dimzin = v != null && v.Count > 6 ? Int(v[6]) : 0,
            };
            var vals = Get(ctx, "vals");
            var given = new Lisp.List();
            if (vals != null) given.AddRange(vals.Skip(1));
            bool resume = Lisp.True(One(ctx, "resume"));

            // The tabs of the Manager and their event: shown modeless (Engine\Tabs.cs):
            var probe = NewSession();
            Bridge.Give(probe, given);
            bool tabs = Modeless.Wants(probe);

            PresetTab t = null;
            Session got = null;
            int st = 0;
            string err = null;
            if (!resume && tabs && k.Tab != null && (got = Modeless.Take(file, out st)) != null)
            {
                t = k.Tab;
            }
            else if (resume && k.Tab != null)
            {
                t = k.Tab;
                PatsOf(k, ctx);
                TakenOf(k, ctx);
                k.Resume(t, ctx);
                t.Taken = k.Taken;

                // The new aliases checked by the Lisp (-4): none a command, the save goes on:
                var cn = Get(ctx, "cmdnames");
                if (cn != null && k.Pending is int ps)
                {
                    k.Pending = null;
                    if ((err = t.AliasCheck(Strs(cn))) == null) return Save(k, b, t, ps, k.PendingTab);
                }
            }
            else
            {
                if (k.NeedsPats && Get(ctx, "pats") == null) return Code(-3);
                k.Pats.Clear();
                PatsOf(k, ctx);
                k.Taken = new List<string[]>();
                TakenOf(k, ctx);
                k.Pending = null;
                string select = One(ctx, "select") as string;
                if (select == "") select = null;
                t = k.Open(b, u, ctx, select, out int status);
                if (t == null) return Code(status);
                t.Taken = k.Taken;
            }

            while (true)
            {
                if (got == null)
                {
                    t.Prep();
                    var s = NewSession();
                    Bridge.Give(s, given);
                    foreach (var x in t.Vals(err)) Put(s, x);
                    if (tabs)
                    {
                        k.Tab = t;
                        got = Modeless.Request(s, file, out st);
                        if (got == null) return null;
                    }
                    else
                    {
                        st = s.Show(file);
                        got = s;
                    }
                }

                string tab = Back(k, t, got);
                got = null;
                if (st == 0) return Result(k, 0, t, null, null);
                if ((err = t.Check()) != null) continue;
                if (k.ForLisp(st))
                {
                    k.Tab = t;
                    return Result(k, st, t, null, null);
                }

                if (st >= 3 && st != 90 && !k.SavesFirst(st)) continue;

                // (the new aliases are checked by the Lisp first: getcname)
                var na = t.NewAliases();
                if (na.Count > 0)
                {
                    k.Tab = t;
                    k.Pending = st;
                    k.PendingTab = tab;
                    return Names(na);
                }

                return Save(k, b, t, st, tab);
            }
        }

        internal static string Shown(Lisp.List ctx) => ShowLast() ? TabRun.One(ctx, "shw") as string ?? "" : "";

        private static double? Real(object o) => o switch
        {
            double d => d,
            short s => s,
            int i => i,
            _ => null,
        };

        /// <summary>
        /// The units of the patterns of ctx (pats) into those of the tab:
        /// </summary>
        private static bool PatsOf(TabKind k, Lisp.List ctx)
        {
            var pl = Get(ctx, "pats");
            if (pl == null) return false;
            foreach (var x in pl.Skip(1))
            {
                if (x is Lisp.List p && p.Count > 0)
                {
                    string units = p.Count > 1 ? Lisp.Str(p[1]) : "";
                    k.Pats[Lisp.Str(p[0])] = units == "" ? null : ((string, string)?)(units, p.Count > 2 ? Lisp.Str(p[2]) : "");
                }
            }

            return true;
        }

        /// <summary>
        /// The end of Remote&gt;&gt;Dyl:PresetDialog on OK, Draw or Save: the presets (and the aliases)
        /// written when they changed, the window given up:
        /// </summary>
        private static ResultBuffer Save(TabKind k, Bundle b, PresetTab t, int st, string tab)
        {
            k.Last = t.Idx;
            var written = t.Write();
            if (written == false)
            {
                try
                {
                    AcApp.ShowAlertDialog("Error: the presets could not be saved to\n" + k.FileOf(b, t) + "\n(is it open in Excel?)");
                }
                catch { }
            }

            if (t.AliasesFailed)
            {
                try
                {
                    AcApp.ShowAlertDialog("Error: the aliases could not be saved to\n" + b.UserFileW(Aliases.File(b)) + "\n(is it open in Excel?)");
                }
                catch { }
            }

            k.Tab = null;
            return Result(k, st, t, tab, written == true);
        }

        /// <summary>
        /// The names an alias cannot take of ctx (taken) into those of the tab:
        /// </summary>
        private static void TakenOf(TabKind k, Lisp.List ctx)
        {
            var tl = Get(ctx, "taken");
            if (tl == null) return;
            k.Taken = tl.Skip(1).OfType<Lisp.List>().Where(p => p.Count > 0)
                        .Select(p => p.Select(Lisp.Str).ToArray()).ToList();
        }

        /// <summary>
        /// (-4 ("names" alias ...)):
        /// </summary>
        private static ResultBuffer Names(List<string> names)
        {
            var rb = new ResultBuffer();
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)LispDataType.Int16, (short)-4));
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)LispDataType.Text, "names"));
            foreach (var n in names) rb.Add(new TypedValue((int)LispDataType.Text, n));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return rb;
        }

        private static Session NewSession() =>
            new Session { ShowRoot = w => AcApp.ShowModalWindow(Bridge.MainWindow(), w, false), Dark = Bridge.DarkTheme(), FitToScreen = true, Places = new Places() };

        /// <summary>
        /// A value of the Core into the session, as Bridge.Give puts the values of the Lisp:
        /// </summary>
        private static void Put(Session s, WinVal v)
        {
            if (v.Rows != null)
            {
                s.Rows[v.Key] = v.Rows;
            }
            else if (v.List != null)
            {
                if (v.Key.EndsWith("/list", StringComparison.Ordinal)) s.Lists[v.Key.Substring(0, v.Key.Length - 5)] = v.List;
                else s.Lists[v.Key] = v.List;
            }
            else if (v.Key.EndsWith("/off", StringComparison.Ordinal))
            {
                if (v.Text == "1") s.Off.Add(v.Key.Substring(0, v.Key.Length - 4));
            }
            else
            {
                s.Values[v.Key] = v.Text ?? "";
            }
        }

        // What the window gave back (Remote>>Dyl:PresetWinGet): the presets, the list, the
        // Show group, kept for the next opening when the windows open on the group shown last;
        // the tab picked:
        private static string Back(TabKind k, PresetTab t, Session s)
        {
            string V(string key) => s.Values.TryGetValue(key, out var x) ? x : null;
            t.Get(s.Rows.TryGetValue("pst/rows", out var rows) ? rows : null, V("pst.idx"), V("pst.sel"), V("flt"), V("pst.shw"), V("srt"),
                  s.Rows.TryGetValue("pst/als", out var als) ? als : null);
            k.Srt = t.Srt;
            if (ShowLast()) SetEnv(k.ShowSetting, t.Shw);
            return V("tab");
        }

        /// <summary>
        /// The group a window opens on (Group shown of Agl-Settings, DynalispPresetShowLast): All
        /// each time it opens, or ("1") the group it showed last, kept in DynalispPresetShow&lt;tool&gt;
        /// (given by the Lisp in ctx, "shw") each time the window closes:
        /// </summary>
        private static bool ShowLast() => StartPage.Env("DynalispPresetShowLast") == "1";

        /// <summary>
        /// (setenv name value): the user setting of the FixedProfile of AutoCAD:
        /// </summary>
        private static void SetEnv(string name, string value)
        {
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey;
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(root + @"\FixedProfile\General"))
                    key?.SetValue(name, value ?? "");
            }
            catch { }
        }

        private static ResultBuffer Code(int status)
        {
            var rb = new ResultBuffer();
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)LispDataType.Int16, (short)status));
            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return rb;
        }

        private static void Pair(ResultBuffer rb, string key, string value)
        {
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)LispDataType.Text, key));
            rb.Add(new TypedValue((int)LispDataType.Text, value ?? ""));
            rb.Add(new TypedValue((int)LispDataType.DottedPair));
        }

        private static void Cells(ResultBuffer rb, IEnumerable<string> cells)
        {
            foreach (var c in cells) rb.Add(new TypedValue((int)LispDataType.Text, c ?? ""));
        }

        /// <summary>
        /// (status ("tab" . "i") ("id" . id) ("written" . "1") ("counts" (GROUP . n) ...)
        /// ("shown" cell ...) ("sel" (cell ...) ...)):
        /// </summary>
        private static ResultBuffer Result(TabKind k, int status, PresetTab t, string tab, bool? written)
        {
            var rb = new ResultBuffer();
            rb.Add(new TypedValue((int)LispDataType.ListBegin));
            rb.Add(new TypedValue((int)LispDataType.Int16, (short)status));
            var shown = status == 0 ? null : t?.Shown;
            if (status == 90 && tab != null) Pair(rb, "tab", tab);
            if (shown != null && status != 8) Pair(rb, "id", shown[0]);
            if (written == true) Pair(rb, "written", "1");
            if (status == 8 && t != null)
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                rb.Add(new TypedValue((int)LispDataType.Text, "counts"));
                foreach (var (g, n) in t.GroupCounts())
                {
                    rb.Add(new TypedValue((int)LispDataType.ListBegin));
                    rb.Add(new TypedValue((int)LispDataType.Text, g));
                    rb.Add(new TypedValue((int)LispDataType.Int32, n));
                    rb.Add(new TypedValue((int)LispDataType.DottedPair));
                }

                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }

            if (shown != null && status != 8)
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                rb.Add(new TypedValue((int)LispDataType.Text, "shown"));
                Cells(rb, shown);
                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }

            if (k.WantsSel(status) && t != null)
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                rb.Add(new TypedValue((int)LispDataType.Text, "sel"));
                foreach (var r in t.Selected())
                {
                    rb.Add(new TypedValue((int)LispDataType.ListBegin));
                    Cells(rb, r);
                    rb.Add(new TypedValue((int)LispDataType.ListEnd));
                }

                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }

            rb.Add(new TypedValue((int)LispDataType.ListEnd));
            return rb;
        }
    }

    /// <summary>
    /// A tab: what it opens, the codes it gives to the Lisp, what it is given back; the window being
    /// edited (kept for a click of the Manager and for the Lisp), the units of the patterns, the
    /// sort of the list and the preset shown last, for the session:
    /// </summary>
    internal abstract class TabKind
    {
        public readonly Dictionary<string, (string Units, string File)?> Pats =
            new Dictionary<string, (string Units, string File)?>(StringComparer.Ordinal);
        public PresetTab Tab;
        public string Srt = "Name";
        public int? Last;

        /// <summary>
        /// A tool with commands: the names an alias cannot take (given with the patterns), the
        /// status and the tab picked of a save waiting for the check of the new aliases (-4):
        /// </summary>
        public List<string[]> Taken = new List<string[]>();
        public int? Pending;
        public string PendingTab;

        public abstract string What { get; }
        public abstract string ShowSetting { get; }

        /// <summary>
        /// The units of the patterns asked before the window opens (status -3):
        /// </summary>
        public virtual bool NeedsPats => true;

        public Shows.PatUnits PatUnits => p => Pats.TryGetValue(p, out var x) ? x : null;

        /// <summary>
        /// The presets read and the window opened on them; null with the status to give back:
        /// </summary>
        public abstract PresetTab Open(Bundle b, Units u, Lisp.List ctx, string select, out int status);

        /// <summary>
        /// The codes the Lisp runs, the window shown again after (resume):
        /// </summary>
        public virtual bool ForLisp(int status) => status == 8;

        /// <summary>
        /// What the Lisp gives the window shown again after it ran a code:
        /// </summary>
        public virtual void Resume(PresetTab t, Lisp.List ctx)
        {
            // (the layer keys defined again: the Layer Keys window may have added one)
            if (TabRun.Get(ctx, "keys") is Lisp.List keys) t.Defined = TabRun.Strs(keys);
            var ren = TabRun.Get(ctx, "renames");
            if (ren != null)
                t.Renamed(ren.Skip(1).OfType<Lisp.List>().Where(p => p.Count > 1).Select(p => (Lisp.Str(p[0]), Lisp.Str(p[1]))));
            var put = TabRun.Get(ctx, "put");
            if (put != null)
            {
                foreach (var p in put.Skip(1).OfType<Lisp.List>().Where(p => p.Count > 1))
                    t.Put(TabRun.Int(p[0]), Lisp.Str(p[1]));
            }
        }

        /// <summary>
        /// The presets selected, given with the code (sel):
        /// </summary>
        public virtual bool WantsSel(int status) => false;

        /// <summary>
        /// The codes that save the presets first, then go to the Lisp (Quick Shape, Open library):
        /// </summary>
        public virtual bool SavesFirst(int status) => false;

        /// <summary>
        /// The file the presets are written to, for the message when they cannot be:
        /// </summary>
        public virtual string FileOf(Bundle b, PresetTab t) => Presets.FileW(b, t.Tool);
    }

    internal sealed class AsmKind : TabKind
    {
        public override string What => "the Assembly Presets";
        public override string ShowSetting => "DynalispPresetShowQuickDrawAssembly";

        /// <summary>
        /// (its pats always given: Agl:AsmTabPats reads no .pat file of its own)
        /// </summary>
        public override bool NeedsPats => false;

        public override PresetTab Open(Bundle b, Units u, Lisp.List ctx, string select, out int status)
        {
            List<string[]> rows = null;
            var rl = TabRun.Get(ctx, "rows");
            if (rl != null) rows = rl.Skip(1).OfType<Lisp.List>().Select(r => r.Select(Lisp.Str).ToArray()).ToList();
            var t = AsmTab.Open(b, u, rows, select, select == null ? Last : null, TabRun.Shown(ctx), Srt,
                                TabRun.Strs(TabRun.Get(ctx, "keys")), TabRun.One(ctx, "border") as string, PatUnits);
            status = t != null ? 0 : rows == null && Materials.Both(b, u.Dimzin) != null ? -1 : -2;
            return t;
        }
    }

    internal sealed class HatchKind : TabKind
    {
        public override string What => "the Hatch Presets";
        public override string ShowSetting => "DynalispPresetShowHatchPreset";

        public override PresetTab Open(Bundle b, Units u, Lisp.List ctx, string select, out int status)
        {
            var t = HatchTab.Open(b, u, select, select == null ? Last : null, TabRun.Shown(ctx), Srt,
                                  TabRun.Strs(TabRun.Get(ctx, "keys")), TabRun.Strs(TabRun.Get(ctx, "found")), PatUnits);
            status = t != null ? 0 : -2;
            return t;
        }

        /// <summary>
        /// 5 the Layer Keys window, 7 Draw legend..., 8 the Preset Groups window, 10 Pick hatch...,
        /// 11 to 13 the color window of AutoCAD, 14 the .pat file in Notepad (the codes of
        /// Remote&gt;&gt;Agl:MaterialTab):
        /// </summary>
        public override bool ForLisp(int status) => status == 5 || status == 7 || status == 8 || (status >= 10 && status <= 14);

        public override bool WantsSel(int status) => status == 7;

        public override void Resume(PresetTab t, Lisp.List ctx)
        {
            base.Resume(t, ctx);
            var h = (HatchTab)t;
            if (TabRun.One(ctx, "addfound") is string f) h.AddFound(f);
            if (TabRun.One(ctx, "addpat") is string p) h.AddPat(p);
        }
    }

    internal sealed class MatKind : TabKind
    {
        public override string What => "the Materials";
        public override string ShowSetting => "DynalispPresetShowMaterial";

        public override PresetTab Open(Bundle b, Units u, Lisp.List ctx, string select, out int status)
        {
            var t = MatTab.Open(b, u, select, select == null ? Last : null, TabRun.Shown(ctx), Srt, PatUnits);
            status = t != null ? 0 : -2;
            return t;
        }

        /// <summary>
        /// 8 the Preset Groups window, 9 the Hatch Presets window on the Cut hatch preset, 10 on
        /// the Surface one:
        /// </summary>
        public override bool ForLisp(int status) => status >= 8 && status <= 10;
    }

    internal sealed class ShapeKind : TabKind
    {
        public override string What => "Quick Shape";
        public override string ShowSetting => "DynalispPresetShowQuickShape";

        public override PresetTab Open(Bundle b, Units u, Lisp.List ctx, string select, out int status)
        {
            var t = ShapeTab.Open(b, u, select, select == null ? Last : null, TabRun.Shown(ctx), Srt,
                                  TabRun.Strs(TabRun.Get(ctx, "keys")), TabRun.Strs(TabRun.Get(ctx, "shapes")), PatUnits);
            status = t != null ? 0 : -2;
            return t;
        }

        /// <summary>
        /// 3 Add shape from selection, 6 the Layer Keys window, 8 the Preset Groups window, 9 the
        /// Materials window, 11 the color window of AutoCAD (the codes of Agl:QuickShapeTabCode):
        /// </summary>
        public override bool ForLisp(int status) => status == 3 || status == 6 || status == 8 || status == 9 || status == 11;

        public override bool SavesFirst(int status) => status == 4;

        public override void Resume(PresetTab t, Lisp.List ctx)
        {
            base.Resume(t, ctx);
            if (TabRun.Get(ctx, "shapes") is Lisp.List l) ((ShapeTab)t).ShapesAre(TabRun.Strs(l));
        }
    }

    internal sealed class QuickDrawKind : TabKind
    {
        public override string What => "Quick Draw";
        public override string ShowSetting => "DynalispPresetShowQuickDraw";

        public override PresetTab Open(Bundle b, Units u, Lisp.List ctx, string select, out int status)
        {
            if (Materials.Both(b, u.Dimzin) == null)
            {
                status = -2;
                return null;
            }

            var asms = Asms(ctx);
            if (asms == null && !QuickDrawTab.AsmsByCore(b, u, PatUnits))
            {
                status = -1;
                return null;
            }

            var t = QuickDrawTab.Open(b, u, select, select == null ? Last : null, TabRun.Shown(ctx), Srt,
                                      TabRun.Strs(TabRun.Get(ctx, "keys")), PatUnits, asms);
            status = t != null ? 0 : -2;
            return t;
        }

        /// <summary>
        /// (the assemblies given by the Lisp: rows of AsmsFrom)
        /// </summary>
        private static List<string[]> Asms(Lisp.List ctx) =>
            TabRun.Get(ctx, "asms")?.Skip(1).OfType<Lisp.List>().Select(r => r.Select(Lisp.Str).ToArray()).ToList();

        /// <summary>
        /// 3 the Band Settings window, 5 the Assembly Presets window, 8 the Preset Groups window,
        /// 9 the Materials window, 12 the Border Settings window, 13 the Hatch Settings window
        /// (the codes of Agl:QuickDrawTabCode):
        /// </summary>
        public override bool ForLisp(int status) => status == 3 || status == 5 || status == 8 || status == 9 || status == 12 || status == 13;

        public override void Resume(PresetTab t, Lisp.List ctx)
        {
            base.Resume(t, ctx);
            var asms = Asms(ctx);
            if (asms != null) ((QuickDrawTab)t).AsmsAre(asms);
        }
    }

    internal sealed class ComponentKind : TabKind
    {
        public override string What => "the Components";
        public override string ShowSetting => "DynalispPresetShowComponent";

        /// <summary>
        /// (no pattern: the previews are made by the Lisp, given in specs)
        /// </summary>
        public override bool NeedsPats => false;

        public override PresetTab Open(Bundle b, Units u, Lisp.List ctx, string select, out int status)
        {
            var specs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var sl = TabRun.Get(ctx, "specs");
            if (sl != null)
            {
                foreach (var x in sl.Skip(1))
                {
                    if (x is Lisp.List p && p.Count > 1) specs[Lisp.Str(p[0])] = Lisp.Str(p[1]);
                }
            }

            var t = ComponentTab.Open(b, u, select, select == null ? Last : null, TabRun.Shown(ctx), Srt, specs);
            status = t != null ? 0 : -2;
            return t;
        }

        public override string FileOf(Bundle b, PresetTab t) => System.IO.Path.Combine(((ComponentTab)t).UserFolder, Catalog.ComponentFile);
    }
}
