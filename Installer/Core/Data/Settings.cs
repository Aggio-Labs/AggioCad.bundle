// Settings.cs - AggioCad.Core.Data: the settings of Agl-Settings, read and given to its window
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
// The Settings window (Resources\Res\Agl-Settings.xaml and its Agl-Settings-*.xaml
// sub-windows) without the Lisp, shown by AggioCad.Windows.dll (SettingsWindow.cs). Each step
// gives what the Lisp function it is named after gives, checked by the witness files
// (Settings.txt; the window of Lisp, Dyl:SetWinVals and Dyl:SetWinGet, was removed once they
// matched: what it gave is kept in Witness\Kept\Settings.txt):
//   Read      Agl:SetRead          the Dynalisp* user settings read (st:* of Agl:SetPending)
//   Vals      Dyl:SetWinVals       the values of the window and of its sub-windows
//   PrepRead  Agl:PrepRead         the steps of the output prep (PrepSuite.csv)
//   PrepVals  Agl:PrepWinVals      the checkboxes of the output prep window
//   Get       Dyl:SetWinGet        the values got back from the window (PrepGet: Agl:PrepWinGet)
//   Changed   the comparisons of Agl:SetApply: the values that changed (named as Slots)
//   Writes    the setenv of the setters Agl:SetApply calls: the user settings to write
//   PrepRows  Agl:PrepWrite        the rows of PrepSuite.csv to write
// The user settings come from env (getenv: null when not set); what is loaded, which the
// window greys out when it is not, from Have (the groups of the witness, wt:sethave).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AggioCad.Core.Data
{
    /// <summary>
    /// What the window depends on, loaded or not (a Remote file of the host, a command
    /// turned on in Agl-Suite, a .NET plugin), named as the groups of wt:sethave:
    /// </summary>
    public static class SettingsHave
    {
        public const string Setup = "setup";
        public const string Phase = "phase";
        public const string DrawOrder = "draworder";
        public const string LayerKey = "layerkey";
        public const string Display = "display";
        public const string Prefs = "prefs";
        public const string SysVar = "sysvar";
        public const string Revisions = "revisions";
        public const string Shrinkwrap = "shrinkwrap";
        public const string CmdPhase = "cmdphase";
        public const string CmdDrawOrder = "cmddraworder";
        public const string CmdObjectKeys = "cmdobjectkeys";
        public const string CmdSysVars = "cmdsysvars";
        public const string CmdRevBlocks = "cmdrevblocks";
        public const string CleanStartup = "cleanstartup";
        public const string SheetSets = "sheetsets";
        public const string Converted = "converted";
        public const string StartPage = "startpage";
        public const string Activity = "activity";
        public const string FileTabs = "filetabs";

        /// <summary>
        /// In the order of wt:sethave:
        /// </summary>
        public static readonly string[] All =
        {
            Setup, Phase, DrawOrder, LayerKey, Display, Prefs, SysVar, Revisions, Shrinkwrap, CmdPhase, CmdDrawOrder,
            CmdObjectKeys, CmdSysVars, CmdRevBlocks, CleanStartup, SheetSets, Converted, StartPage, Activity, FileTabs,
        };
    }

    public static class Settings
    {
        // ----- the lists of the choices, as the Lisp has them (section "set lists") -----

        /// <summary>
        /// *ds:units* and *ds:grids* (Remote\Agl-DrawingSetup.lsp): (key label):
        /// </summary>
        public static readonly (string Key, string Label)[] Units =
        {
            ("MetricMm", "Metric 1 mm"), ("MetricTenthMm", "Metric 0.1 mm"), ("MetricHundredthMm", "Metric 0.01 mm"),
            ("ImperialSixteenthIn", "Imperial 1/16 in"),
        };

        public static readonly (string Key, string Label)[] Grids =
        {
            ("Inch", "Inch: 1/4 in grid, 1 in major, 1/8 in snap"), ("Foot", "Foot: 1 in grid, 1 ft major, 1/8 in snap"),
            ("Centimeter", "Centimeter: 2 mm grid, 1 cm major, 1 mm snap"), ("Meter", "Meter: 100 mm grid, 1 m major, 25 mm snap"),
        };

        /// <summary>
        /// *agl:cvlength*, *agl:cvarea*, *agl:cvprec* (AggioCad.mnl): (code label):
        /// </summary>
        public static readonly (string Key, string Label)[] CvLength =
        {
            ("m", "Meters"), ("mm", "Millimeters"), ("cm", "Centimeters"), ("km", "Kilometers"), ("in", "Inches"),
            ("ft", "Feet"), ("yd", "Yards"), ("mi", "Miles"),
        };

        public static readonly (string Key, string Label)[] CvArea =
        {
            ("m2", "Square meters"), ("mm2", "Square millimeters"), ("cm2", "Square centimeters"), ("ha", "Hectares"),
            ("km2", "Square kilometers"), ("in2", "Square inches"), ("ft2", "Square feet"), ("yd2", "Square yards"),
            ("ac", "Acres"), ("mi2", "Square miles"),
        };

        public static readonly (string Key, string Label)[] CvPrec =
        {
            ("", "As the drawing"), ("0", "0"), ("1", "0.0"), ("2", "0.00"), ("3", "0.000"), ("4", "0.0000"),
            ("5", "0.00000"), ("6", "0.000000"), ("7", "0.0000000"), ("8", "0.00000000"),
        };

        /// <summary>
        /// *agl:lineweights* (AggioCad.mnl): Scaled lineweights of the Display window, where the
        /// lineweights come from (key label), not set: AutoCAD shows them (LWDISPLAY):
        /// </summary>
        public static readonly (string Key, string Label)[] Lineweights = { ("Object", "Object"), ("PlotStyle", "Plot style") };

        /// <summary>
        /// *agl:displaycolors* (AggioCad.mnl): Display colors of the Display window, the mode the
        /// objects are shown in (key label), not set: their own colours (ByLayer):
        /// </summary>
        public static readonly (string Key, string Label)[] DisplayColors =
            {
                ("PlotStyle", "Plot style"), ("Designator", "Designator"), ("MajorGroup", "Major group"), ("Phase", "Phases")
            };

        /// <summary>
        /// *agl:langs* (AggioCad.mnl): the languages of DynALisp, (key code lcid):
        /// </summary>
        public static readonly (string Key, string Code, string Lcid)[] Langs = { ("English", "en", "409"), ("French", "fr", "40C") };

        /// <summary>
        /// *fp:prefs* (Remote\Agl-FilePrefs.lsp): (what label choices), the first choice the default:
        /// </summary>
        public static readonly (string What, string Label, (string Key, string Label)[] Choices)[] FpPrefs =
        {
            ("Class", "AEC library classification",
             new[] { ("CAWS", "NBS CAWS (Global)"), ("MasterFormat", "CSI MasterFormat (US)"), ("OmniClass", "OmniClass") }),
            ("Units", "Drawing units", new[] { ("Metric", "Metric (Global)"), ("Imperial", "Imperial (US)") }),
            ("Language", "Language",
             new[]
             {
                 ("English", "English"), ("French", "French"), ("Chinese-Simplified", "Chinese (Simplified)"),
                 ("Chinese-Traditional", "Chinese (Traditional)"), ("Czech", "Czech"), ("German", "German"),
                 ("Hungarian", "Hungarian"), ("Italian", "Italian"), ("Japanese", "Japanese"), ("Korean", "Korean"),
                 ("Polish", "Polish"), ("Portuguese", "Portuguese (Brazil)"), ("Russian", "Russian"), ("Spanish", "Spanish"),
             }),
        };

        /// <summary>
        /// *fp:langs*: each language AutoCAD is installed in, (language code lcid):
        /// </summary>
        public static readonly (string Key, string Code, string Lcid)[] FpLangs =
        {
            ("English", "enu", "409"), ("French", "fra", "40C"), ("Chinese-Simplified", "chs", "804"),
            ("Chinese-Traditional", "cht", "404"), ("Czech", "csy", "405"), ("German", "deu", "407"),
            ("Hungarian", "hun", "40E"), ("Italian", "ita", "410"), ("Japanese", "jpn", "411"), ("Korean", "kor", "412"),
            ("Polish", "plk", "415"), ("Portuguese", "ptb", "416"), ("Russian", "rus", "419"), ("Spanish", "esp", "40A"),
        };

        /// <summary>
        /// The names of the display choices of each context (Remote&gt;&gt;Agl:DisplayNames): the looks
        /// of *ec:looks*, the backgrounds of *ec:colors*, the colours of the file tabs:
        /// </summary>
        public static readonly string[] Looks = { "AggioCad Dark", "Midnight", "Blueprint", "Forest", "Ember", "Plum" };
        public static readonly string[] ModelColors = { "Black", "Default", "White", "Dark gray", "Dark blue" };
        public static readonly string[] LayoutColors = { "White", "Black" };
        public static readonly string[] TabColors = { "Project", "Sheet set" };

        /// <summary>
        /// *ec:lookwas*: the former names of the looks, read as their new names:
        /// </summary>
        public static readonly (string Former, string Name)[] LookWas = { ("DynALisp Dark", "AggioCad Dark"), ("DynALisp Neutral", "AggioCad Dark"), ("DynALisp", "Midnight") };

        /// <summary>
        /// *agl:prepsteps* and *agl:prepgroups* (AggioCad.mnl): the steps of the output prep, the commands
        /// redefined by group (the first of each one names its column):
        /// </summary>
        public static readonly (string Key, string Label)[] PrepSteps =
        {
            ("LAYERS", "Turn on and thaw all layers"), ("UNHIDE", "Unhide hidden / isolated objects"),
            ("XREFS", "Reload all xrefs"), ("DATALINKS", "Update all data links"), ("TABLES", "Fit table row heights"),
            ("DRAWORDER", "Apply the draw order preset (while auto draw order is on)"),
            ("DRAWORDERCLEAN", "Rebuild the draw order from scratch (while auto draw order is on)"),
            ("REGEN", "Regenerate the drawing (REGENALL)"),
        };

        public static readonly string[][] PrepGroups =
        {
            new[] { "SAVE", "QSAVE", "SAVEAS", "+SAVEAS" },
            new[] { "PLOT", "PUBLISH", "EXPORTPDF", "EXPORTDWF", "EXPORTDWFX" },
            new[] { "PREVIEW" },
            new[] { "REGEN" },
        };

        /// <summary>
        /// *agl:setdefs*: the drawing defaults, (what kind tile):
        /// </summary>
        public static readonly (string What, string Kind, string Tile)[] SetDefs =
        {
            ("Units", "Imperial", "uim"), ("Units", "Metric", "umt"), ("Grid", "Imperial", "gim"), ("Grid", "Metric", "gmt"),
        };

        /// <summary>
        /// *agl:setprefs*: the tiles of *fp:prefs* in the File Preferences window:
        /// </summary>
        public static readonly string[] SetPrefs = { "pcl", "pun", "pla" };

        /// <summary>
        /// *agl:setdisplay* with *ec:prefs*: the popups of the Display window, (tile context
        /// setting), the context named as Remote&gt;&gt;Agl:DisplayNames names it:
        /// </summary>
        public static readonly (string Tile, string Context, string Env)[] SetDisplay =
        {
            ("ifc", "INTERFACE", "DynalispInterface"), ("bkg", "MODEL", "DynalispBackground"),
            ("lbk", "LAYOUT", "DynalispLayoutBackground"), ("ftb", "TABS", "DynalispFileTabColors"),
        };

        /// <summary>
        /// The values of Agl:SetApply, named as *agl:setslots* of AggioCad.mnl, in its order:
        /// </summary>
        public static readonly string[] Slots =
        {
            "aph", "ado", "prp", "cfg", "defs", "bkg", "pfp", "rea", "syn", "dso", "dpo", "svo", "gaps", "aup", "lkm", "alk",
            "csu", "lng", "rvo", "ssr", "stp", "act", "cvu", "dev", "slw", "dcl", "dcn",
        };

        public static IEnumerable<string> PrepCmds => PrepGroups.SelectMany(g => g);

        /// <summary>
        /// (Agl:LangAcad): the code of the language of the AutoCAD installed ("fr"), "en" when
        /// DynALisp does not have it:
        /// </summary>
        public static string LangAcad(string productKey) =>
            Langs.First(l => l.Key == (OfProductKey(productKey, Langs) ?? "English")).Code;

        /// <summary>
        /// (Agl:Lang): the language of DynALisp, the one of AutoCAD until it is set:
        /// </summary>
        public static string Lang(Func<string, string> env, string productKey)
        {
            string key = env("DynalispLanguage");
            if (Langs.Any(l => l.Key == key)) return key;
            return OfProductKey(productKey, Langs) ?? "English";
        }

        /// <summary>
        /// (Agl:PrefGet what):
        /// </summary>
        public static string PrefGet(Func<string, string> env, string what, string productKey)
        {
            string key = env("DynalispPref" + what);
            var ch = Choices(what);
            if (ch.Any(c => c.Key == key)) return key;
            if (what == "Language" && OfProductKey(productKey, FpLangs) is string l) return l;
            return ch[0].Key;
        }

        /// <summary>
        /// The names of the choices of a context (Remote&gt;&gt;Agl:DisplayNames):
        /// </summary>
        public static string[] DisplayNames(string ctx) =>
            ctx == "TABS" ? TabColors : ctx == "INTERFACE" ? Looks : ctx == "MODEL" ? ModelColors : LayoutColors;

        /// <summary>
        /// (Remote&gt;&gt;Agl:DisplayPref): the display settings chosen, in the order of SetDisplay,
        /// null when not set; the Interface not set is the former Palettes or Ribbon setting:
        /// </summary>
        public static string[] DisplayPref(Func<string, string> env) =>
            SetDisplay.Select(p =>
            {
                string name = env(p.Env);
                if (p.Context == "INTERFACE")
                {
                    name = WasOf(name) ?? name;
                    if (string.IsNullOrEmpty(name))
                    {
                        name = new[] { "DynalispPaletteColors", "DynalispRibbonColors" }
                                   .Select(k => { var v = env(k); return WasOf(v) ?? v; })
                                   .FirstOrDefault(v => Looks.Contains(v)) ?? name;
                    }
                }

                return DisplayNames(p.Context).Contains(name) ? name : null;
            }).ToArray();

        /// <summary>
        /// (Remote&gt;&gt;Agl:ShrinkwrapStep kind): the gap step, a number greater than 0, its default
        /// without one:
        /// </summary>
        public static double ShrinkwrapStep(Func<string, string> env, string kind)
        {
            var v = Lisp.Distof(env("DynalispShrinkGap" + kind) ?? "");
            return v is double d && d > 0 ? d : kind == "Metric" ? 25.0 : 1.0;
        }

        /// <summary>
        /// (Agl:ScaledLineweightsRead): the key of DynalispScaledLineweights, null when it is not
        /// one:
        /// </summary>
        public static string LineweightsRead(Func<string, string> env)
        {
            string k = env("DynalispScaledLineweights");
            return Lineweights.Any(l => l.Key == k) ? k : null;
        }

        /// <summary>
        /// (Agl:DisplayColorsRead): the key of DynalispDisplayColors, null when it is not one:
        /// </summary>
        public static string DisplayColorsRead(Func<string, string> env)
        {
            string k = env("DynalispDisplayColors");
            if (k == "BlackWhite") k = "PlotStyle";     // its former mode (Samuel, 2026-12-14)
            return DisplayColors.Any(l => l.Key == k) ? k : null;
        }

        /// <summary>
        /// (Agl:ConvertedUnitsRead):
        /// </summary>
        public static ConvertedUnits ConvertedUnitsRead(Func<string, string> env)
        {
            string Of(string name, (string Key, string Label)[] lst)
            {
                string v = env(name);
                return v != null && lst.Any(c => c.Key == v) ? v : lst[0].Key;
            }

            return new ConvertedUnits
            {
                On = On(env, "DynalispConvertedUnits"),
                Length = Of("DynalispConvertedLength", CvLength),
                Area = Of("DynalispConvertedArea", CvArea),
                Precision = Of("DynalispConvertedPrecision", CvPrec),
            };
        }

        /// <summary>
        /// (Agl:SetRead): the values being edited, read from the user settings (env), the parts
        /// loaded (have), the file of PrepSuite.csv read (prep, null when there is none), the
        /// product key of AutoCAD and DIMZIN (the gap steps are written by rtos):
        /// </summary>
        public static SettingsValues Read(Func<string, string> env, Func<string, bool> have, Table prep, string productKey, int dimzin)
        {
            bool Has(string g, string name) => have(g) && On(env, name);
            var s = new SettingsValues
            {
                Aph = Has(SettingsHave.Phase, "DynalispPhaseAuto"),
                Ado = Has(SettingsHave.DrawOrder, "DynalispDrawOrderAuto"),
                Prp = On(env, "DynalispPrepRedefine"),
                Cfg = PrepRead(prep),
                Bkg = have(SettingsHave.Display) ? DisplayPref(env) : new string[SetDisplay.Length],
                Dpo = Has(SettingsHave.Display, "DynalispDisplayOn"),
                Rea = On(env, "DynalispReactors"),
                Syn = On(env, "DynalispSettingsSync"),
                Dso = Has(SettingsHave.Setup, "DynalispSetupOn"),
                Svo = Has(SettingsHave.SysVar, "DynalispSysVarOn"),
                Aup = On(env, "DynalispAutoUpdate"),
                Alk = Has(SettingsHave.LayerKey, "DynalispObjectKeys"),
                Csu = On(env, "DynalispCleanStartup"),
                Lng = Lang(env, productKey),
                Rvo = Has(SettingsHave.Revisions, "DynalispRevisionSync"),
                Ssr = On(env, "DynalispSheetSetReopen"),
                Stp = On(env, "DynalispStartPage"),
                Act = On(env, "DynalispActivity"),
                Cvu = ConvertedUnitsRead(env),
                Dev = On(env, "DynalispDeveloper"),
                Slw = LineweightsRead(env),
                Dcl = DisplayColorsRead(env),
                Dcn = On(env, "DynalispDisplayColorsNoPlot"),
            };

            // (Agl:SetDefsRead, Remote>>Agl:SetupDefault):
            for (int i = 0; i < SetDefs.Length; i++)
            {
                if (!have(SettingsHave.Setup)) continue;
                var d = SetDefs[i];
                string key = env("Dynalisp" + d.What + d.Kind);
                s.Defs[i] = key != null && (d.What == "Units" ? Units : Grids).Any(p => p.Key == key) ? key : null;
            }

            // (Agl:SetPrefsRead):
            if (have(SettingsHave.Prefs))
            {
                s.Pfp = new FilePrefs
                {
                    On = On(env, "DynalispPrefProfile"),
                    Keys = FpPrefs.Select(p => PrefGet(env, p.What, productKey)).ToArray(),
                    Custom = On(env, "DynalispPrefCustomDict"),
                };
            }

            // (Agl:SetGapsRead):
            s.Gaps = have(SettingsHave.Shrinkwrap)
                ? new[] { "Imperial", "Metric" }.Select(k => Lisp.Rtos(ShrinkwrapStep(env, k), 4, dimzin)).ToArray()
                : new[] { "1", "25" };

            // (Remote>>Agl:LayerKeyMatch):
            if (have(SettingsHave.LayerKey))
                s.Lkm = On(env, "DynalispLayerKeyUpdate") ? "Update" : On(env, "DynalispLayerKeyKeep") ? "Keep" : null;
            return s;
        }

        // ----- the output prep -----

        /// <summary>
        /// (Agl:SuiteKey s): its letters A to Z only, in capitals:
        /// </summary>
        public static string SuiteKey(string s) => new string(Lisp.StrCase(s ?? "").Where(c => c >= 'A' && c <= 'Z').ToArray());

        /// <summary>
        /// (Agl:SuiteBit s): "1" for 1, ON, YES, TRUE or X (any case, spaces around), else "0":
        /// </summary>
        public static string SuiteBit(string s) =>
            s != null && new[] { "1", "ON", "YES", "TRUE", "X" }.Contains(Lisp.StrCase(s.Trim(' '))) ? "1" : "0";

        /// <summary>
        /// (Agl:PrepCol cmd): the column of a command, the first of its group:
        /// </summary>
        public static string PrepCol(string cmd) => PrepGroups.First(g => g.Contains(cmd))[0];

        /// <summary>
        /// (Agl:PrepRead): the steps each command runs, from the file read (null: none); a step
        /// given twice is the last row of it:
        /// </summary>
        public static List<(string Cmd, List<string> Steps)> PrepRead(Table t)
        {
            var hdr = t?.Header?.Select(SuiteKey).ToList() ?? new List<string>();
            var rows = new Dictionary<string, string[]>(StringComparer.Ordinal);
            if (t != null) foreach (var r in t.Rows) rows[SuiteKey(r.Length > 0 ? r[0] : null)] = r;
            return PrepCmds.Select(cmd =>
            {
                int col = hdr.IndexOf(PrepCol(cmd));
                var steps = PrepSteps.Where(stp =>
                {
                    rows.TryGetValue(stp.Key, out var row);
                    string cell = col >= 0 && row != null ? Lisp.Nth(row, col) : null;
                    return cell != null ? SuiteBit(cell) == "1" : PrepDefault(stp.Key, cmd);
                }).Select(stp => stp.Key).ToList();
                return (cmd, steps);
            }).ToList();
        }

        /// <summary>
        /// (Agl:PrepWinVals cfg): the checkboxes t_&lt;STEP&gt;_&lt;COLUMN&gt;, for each command:
        /// </summary>
        public static List<WinVal> PrepVals(List<(string Cmd, List<string> Steps)> cfg)
        {
            var res = new List<WinVal>();
            foreach (var cmd in PrepCmds)
            {
                var on = cfg.Where(c => c.Cmd == cmd).Select(c => c.Steps).FirstOrDefault() ?? new List<string>();
                foreach (var stp in PrepSteps) res.Add(Tog("t_" + stp.Key + "_" + PrepCol(cmd), on.Contains(stp.Key)));
            }

            return res;
        }

        /// <summary>
        /// (Agl:PrepWinGet res):
        /// </summary>
        public static List<(string Cmd, List<string> Steps)> PrepGet(IDictionary<string, string> v) =>
            PrepCmds.Select(cmd => (cmd, PrepSteps.Select(s => s.Key).Where(stp => OnOf(v, "t_" + stp + "_" + PrepCol(cmd))).ToList())).ToList();

        /// <summary>
        /// (Dyl:SetWinGet res): the values being edited from those of the window v (the values of
        /// its sub-windows too), what the window does not have kept from was (the file
        /// preferences when not loaded, the gap steps when one is not a number greater than 0):
        /// </summary>
        public static SettingsValues Get(SettingsValues was, IDictionary<string, string> v, Func<string, bool> have)
        {
            var s = new SettingsValues
            {
                Dso = OnOf(v, "dso"), Aph = OnOf(v, "aph"), Ado = OnOf(v, "ado"), Alk = OnOf(v, "alk"), Rea = OnOf(v, "rea"),
                Syn = OnOf(v, "syn"), Prp = OnOf(v, "prp"), Dpo = OnOf(v, "dpo"), Svo = OnOf(v, "svo"), Aup = OnOf(v, "aup"),
                Csu = OnOf(v, "csu"), Ssr = OnOf(v, "ssr"), Stp = OnOf(v, "stp"), Act = OnOf(v, "act"), Rvo = OnOf(v, "rvo"),
                Dev = OnOf(v, "dev"),
                Cvu = new ConvertedUnits
                {
                    On = OnOf(v, "cvo"),
                    Length = NthOf(CvLength.Select(c => c.Key).ToList(), Idx(v, "cvl")),
                    Area = NthOf(CvArea.Select(c => c.Key).ToList(), Idx(v, "cva")),
                    Precision = NthOf(CvPrec.Select(c => c.Key).ToList(), Idx(v, "cvp")),
                },
                Slw = NthOf(new string[] { null }.Concat(Lineweights.Select(l => l.Key)).ToList(), Idx(v, "slw")),
                Dcl = NthOf(new string[] { null }.Concat(DisplayColors.Select(l => l.Key)).ToList(), Idx(v, "dcl")),
                Dcn = OnOf(v, "dcn"),
                Lng = NthOf(Langs.Select(l => l.Key).ToList(), Idx(v, "lng")),
                Lkm = OnOf(v, "lku") ? "Update" : OnOf(v, "lkk") ? "Keep" : null,
                Cfg = PrepGet(v),
                Gaps = was.Gaps,
            };
            for (int i = 0; i < SetDefs.Length; i++)
            {
                var presets = have(SettingsHave.Setup) ? (SetDefs[i].What == "Units" ? Units : Grids) : new (string, string)[0];
                int k = Idx(v, SetDefs[i].Tile);
                s.Defs[i] = k > 0 ? NthOf(presets.Select(p => p.Item1).ToList(), k - 1) : null;
            }

            for (int i = 0; i < SetDisplay.Length; i++)
            {
                var items = new string[] { null }.Concat(have(SettingsHave.Display) ? DisplayNames(SetDisplay[i].Context) : new string[0]).ToList();
                s.Bkg[i] = NthOf(items, Idx(v, SetDisplay[i].Tile));
            }

            if (was.Pfp != null)
            {
                s.Pfp = new FilePrefs
                {
                    On = OnOf(v, "pfo"),
                    Keys = FpPrefs.Select((p, i) => NthOf(p.Choices.Select(c => c.Key).ToList(), Idx(v, SetPrefs[i]))).ToArray(),
                    Custom = OnOf(v, "pcd"),
                };
            }

            var gaps = new[] { "gpi", "gpm" }.Select(k => (v.TryGetValue(k, out var t) ? t ?? "" : "").Trim(' ')).ToArray();
            if (gaps.All(t => Lisp.Distof(t) is double d && d > 0)) s.Gaps = gaps;
            return s;
        }

        /// <summary>
        /// The slots whose value changed from old to cur (Agl:SetApply applies only those):
        /// </summary>
        public static List<string> Changed(SettingsValues old, SettingsValues cur) =>
            Slots.Where(k => Key(old, k) != Key(cur, k)).ToList();

        /// <summary>
        /// The user settings the setters of Agl:SetApply write for the slots changed (setenv),
        /// in their order: (name value), value "" to clear one. legacy: the former display
        /// settings that are set (DynalispPaletteColors, DynalispRibbonColors, DynalispColorTheme),
        /// cleared by Remote&gt;&gt;Agl:DisplayPrefSet:
        /// </summary>
        public static List<(string Name, string Value)> Writes(SettingsValues cur, IEnumerable<string> changed, Func<string, string> env)
        {
            var w = new List<(string, string)>();
            string B(bool on) => on ? "1" : "0";
            foreach (var k in changed)
            {
                switch (k)
                {
                    case "gaps":
                        w.Add(("DynalispShrinkGapImperial", cur.Gaps[0]));
                        w.Add(("DynalispShrinkGapMetric", cur.Gaps[1]));
                        break;
                    case "defs":
                    case "dso":
                        for (int i = 0; i < SetDefs.Length; i++) w.Add(("Dynalisp" + SetDefs[i].What + SetDefs[i].Kind, cur.Defs[i] ?? ""));
                        w.Add(("DynalispSetupOn", B(cur.Dso)));
                        break;
                    case "rea": w.Add(("DynalispReactors", B(cur.Rea))); break;
                    case "aph": w.Add(("DynalispPhaseAuto", B(cur.Aph))); break;
                    case "ado": w.Add(("DynalispDrawOrderAuto", B(cur.Ado))); break;
                    case "alk": w.Add(("DynalispObjectKeys", B(cur.Alk))); break;
                    case "syn": w.Add(("DynalispSettingsSync", B(cur.Syn))); break;
                    case "prp": w.Add(("DynalispPrepRedefine", B(cur.Prp))); break;
                    case "aup":
                        w.Add(("DynalispAutoUpdate", B(cur.Aup)));
                        if (cur.Aup) w.Add(("DynalispUpdateChecked", ""));
                        break;
                    case "csu": w.Add(("DynalispCleanStartup", B(cur.Csu))); break;
                    case "ssr":
                        w.Add(("DynalispSheetSetReopen", B(cur.Ssr)));
                        if (!cur.Ssr) w.Add(("DynalispSheetSets", ""));
                        break;
                    case "cvu":
                        w.Add(("DynalispConvertedUnits", B(cur.Cvu.On)));
                        w.Add(("DynalispConvertedLength", cur.Cvu.Length ?? ""));
                        w.Add(("DynalispConvertedArea", cur.Cvu.Area ?? ""));
                        w.Add(("DynalispConvertedPrecision", cur.Cvu.Precision ?? ""));
                        break;
                    case "slw": w.Add(("DynalispScaledLineweights", cur.Slw ?? "")); break;
                    case "dcl": w.Add(("DynalispDisplayColors", cur.Dcl ?? "")); break;
                    case "dcn": w.Add(("DynalispDisplayColorsNoPlot", B(cur.Dcn))); break;
                    case "stp": w.Add(("DynalispStartPage", B(cur.Stp))); break;
                    case "act": w.Add(("DynalispActivity", B(cur.Act))); break;
                    case "dev": w.Add(("DynalispDeveloper", B(cur.Dev))); break;
                    case "lng": w.Add(("DynalispLanguage", cur.Lng ?? "")); break;
                    case "rvo": w.Add(("DynalispRevisionSync", B(cur.Rvo))); break;
                    case "lkm":
                        w.Add(("DynalispLayerKeyUpdate", B(cur.Lkm == "Update")));
                        w.Add(("DynalispLayerKeyKeep", B(cur.Lkm == "Keep")));
                        break;
                    case "svo": w.Add(("DynalispSysVarOn", B(cur.Svo))); break;
                    case "bkg":
                    case "dpo":
                        for (int i = 0; i < SetDisplay.Length; i++) w.Add((SetDisplay[i].Env, cur.Bkg[i] ?? ""));
                        foreach (var n in new[] { "DynalispPaletteColors", "DynalispRibbonColors", "DynalispColorTheme" })
                            if (env(n) != null) w.Add((n, ""));
                        w.Add(("DynalispDisplayOn", B(cur.Dpo)));
                        break;
                    case "pfp":
                        if (cur.Pfp == null) break;
                        for (int i = 0; i < FpPrefs.Length; i++) w.Add(("DynalispPref" + FpPrefs[i].What, cur.Pfp.Keys[i] ?? ""));
                        w.Add(("DynalispPrefCustomDict", B(cur.Pfp.Custom)));
                        w.Add(("DynalispPrefProfile", B(cur.Pfp.On)));
                        break;
                }
            }

            // (a setting written twice, by defs and dso or bkg and dpo, once:)
            return w.Distinct().ToList();
        }

        /// <summary>
        /// (Agl:PrepWrite cfg): the rows of PrepSuite.csv, its header first:
        /// </summary>
        public static List<string[]> PrepRows(List<(string Cmd, List<string> Steps)> cfg)
        {
            var cols = PrepGroups.Select(g => g[0]).ToList();
            var rows = new List<string[]> { new[] { "Step", "Description" }.Concat(cols).ToArray() };
            foreach (var stp in PrepSteps)
            {
                rows.Add(new[] { stp.Key, stp.Label }
                    .Concat(cols.Select(c => cfg.Where(x => x.Cmd == c).Any(x => x.Steps.Contains(stp.Key)) ? "1" : "0")).ToArray());
            }

            return rows;
        }

        /// <summary>
        /// (Dyl:SetWinVals): the values of the window and of its sub-windows, from the values
        /// being edited; git: DynALisp is a git clone (Agl:InfoGit-p); profile: the current
        /// profile of AutoCAD:
        /// </summary>
        public static List<WinVal> Vals(SettingsValues s, Func<string, bool> have, bool git, string profile)
        {
            var v = new List<WinVal>();
            int li = Pos(Langs, l => l.Key == s.Lng);
            v.AddRange(List("lng", Langs.Select(l => l.Key), li < 0 ? 0 : li));
            v.Add(Tog("rea", s.Rea));
            v.Add(Tog("aph", s.Aph));
            v.Add(Tog("ado", s.Ado));
            v.Add(Tog("alk", s.Alk));
            v.Add(Tog("syn", s.Syn));
            v.Add(Tog("dso", s.Dso));
            v.Add(Tog("prp", s.Prp));
            v.Add(Tog("pfo", s.Pfp != null && s.Pfp.On));
            v.Add(Tog("svo", s.Svo));
            v.Add(Tog("dpo", s.Dpo));
            v.Add(Tog("rvo", s.Rvo));
            v.Add(Tog("csu", s.Csu));
            v.Add(Tog("ssr", s.Ssr));
            v.Add(Tog("cvo", s.Cvu.On));
            v.Add(Tog("stp", s.Stp));
            v.Add(Tog("act", s.Act));
            v.Add(Tog("dev", s.Dev));
            v.Add(Tog("lku", s.Lkm == "Update"));
            v.Add(Tog("lkk", s.Lkm == "Keep"));
            v.Add(Tog("aup", s.Aup));
            v.AddRange(Off(!have(SettingsHave.Phase), "aph"));
            v.AddRange(Off(!have(SettingsHave.DrawOrder), "ado"));
            v.AddRange(Off(!have(SettingsHave.LayerKey), "alk"));
            v.AddRange(Off(!have(SettingsHave.CmdPhase), "lph"));
            v.AddRange(Off(!have(SettingsHave.CmdDrawOrder), "ldo"));
            v.AddRange(Off(!have(SettingsHave.CmdObjectKeys), "lol"));
            v.AddRange(Off(!have(SettingsHave.Setup), "dso"));
            v.AddRange(Off(!have(SettingsHave.Setup), "dsm"));
            v.AddRange(Off(s.Pfp == null, "pfo", "pfm"));
            v.AddRange(Off(!have(SettingsHave.Display), "dpo", "dpm"));
            v.AddRange(Off(!have(SettingsHave.SysVar), "svo"));
            v.AddRange(Off(!have(SettingsHave.CmdSysVars), "svm"));
            v.AddRange(Off(!have(SettingsHave.Revisions), "rvo"));
            v.AddRange(Off(!(have(SettingsHave.Revisions) && have(SettingsHave.CmdRevBlocks)), "rvm"));
            v.AddRange(Off(!have(SettingsHave.CleanStartup), "csu"));
            v.AddRange(Off(!have(SettingsHave.SheetSets), "ssr"));
            v.AddRange(Off(!have(SettingsHave.Converted), "cvo", "cvm"));
            v.AddRange(Off(!have(SettingsHave.StartPage), "stp"));
            v.AddRange(Off(!have(SettingsHave.Activity), "act"));
            v.AddRange(Off(!have(SettingsHave.LayerKey), "lku", "lkk"));
            if (git)
            {
                v.Add(WinVal.S("aud", "Git clone: update it with git pull."));
                v.Add(WinVal.S("aup/off", "1"));
            }

            // (Dyl:SetDefsVals): the drawing defaults (their lists only while their file is
            // loaded, as *ds:units* and *ds:grids*), the gap steps:
            for (int i = 0; i < SetDefs.Length; i++)
            {
                var d = SetDefs[i];
                var presets = have(SettingsHave.Setup) ? (d.What == "Units" ? Units : Grids) : new (string, string)[0];
                int pos = Pos(presets, p => p.Item1 == s.Defs[i]);
                v.AddRange(List(d.Tile, new[] { "(Not checked)" }.Concat(presets.Select(p => p.Item2)), pos < 0 ? 0 : pos + 1));
            }

            v.Add(WinVal.S("gpi", s.Gaps[0]));
            v.Add(WinVal.S("gpm", s.Gaps[1]));
            v.AddRange(Off(!have(SettingsHave.Shrinkwrap), "gpi", "gpm"));

            // (Dyl:SetDisplayVals): nil, shown as (Not set), then the names of the context:
            for (int i = 0; i < SetDisplay.Length; i++)
            {
                var d = SetDisplay[i];
                var items = new string[] { null }.Concat(have(SettingsHave.Display) ? DisplayNames(d.Context) : new string[0]).ToList();
                int pos = items.IndexOf(s.Bkg[i]);
                v.AddRange(List(d.Tile, items.Select(b => b ?? "(Not set)"), pos < 0 ? 0 : pos));
            }

            v.AddRange(Off(!have(SettingsHave.Display), SetDisplay.Select(d => d.Tile).ToArray()));
            v.AddRange(Off(!have(SettingsHave.FileTabs), "ftb"));

            // Scaled lineweights (AggioCad.Lineweights.dll, which reads its setting itself):
            {
                var items = new string[] { null }.Concat(have(SettingsHave.Display) ? Lineweights.Select(l => l.Key) : new string[0]).ToList();
                int pos = items.IndexOf(s.Slw);
                v.AddRange(List("slw", items.Select(k => k == null ? "(Not set)" : Lineweights.First(l => l.Key == k).Label), pos < 0 ? 0 : pos));
                v.AddRange(Off(!have(SettingsHave.Display), "slw"));
            }

            // Display colors (AggioCad.DisplayColors.dll, which reads its setting itself), its
            // colours window (dcm) and Keep non-plotting layers (dcn, in that window) greyed out with it:
            {
                var items = new string[] { null }.Concat(have(SettingsHave.Display) ? DisplayColors.Select(l => l.Key) : new string[0]).ToList();
                int pos = items.IndexOf(s.Dcl);
                v.AddRange(List("dcl", items.Select(k => k == null ? "(Not set)" : DisplayColors.First(l => l.Key == k).Label), pos < 0 ? 0 : pos));
                v.Add(Tog("dcn", s.Dcn));
                v.AddRange(Off(!have(SettingsHave.Display), "dcl", "dcm", "dcn"));
            }

            // (Dyl:SetConvVals):
            var cv = new[] { ("cvl", s.Cvu.Length, CvLength), ("cva", s.Cvu.Area, CvArea), ("cvp", s.Cvu.Precision, CvPrec) };
            foreach (var (k, code, lst) in cv)
            {
                int pos = Pos(lst, c => c.Key == code);
                v.AddRange(List(k, lst.Select(c => c.Label), pos < 0 ? 0 : pos));
            }

            // (Dyl:SetPrefsVals):
            if (s.Pfp != null)
            {
                for (int i = 0; i < FpPrefs.Length; i++)
                {
                    int pos = Pos(FpPrefs[i].Choices, c => c.Key == s.Pfp.Keys[i]);
                    v.AddRange(List(SetPrefs[i], FpPrefs[i].Choices.Select(c => c.Label), pos < 0 ? 0 : pos));
                }

                v.Add(Tog("pcd", s.Pfp.Custom));
                v.Add(WinVal.S("pfs", "Current profile: " + profile));
            }

            v.AddRange(PrepVals(s.Cfg));
            return v;
        }

        // ----- read -----

        /// <summary>
        /// (= "1" (getenv name)):
        /// </summary>
        private static bool On(Func<string, string> env, string name) => env(name) == "1";

        /// <summary>
        /// The key of a lcid of the product key of AutoCAD (...\ACAD-A101:40C) in langs, null
        /// when none ((wcmatch (strcase (vlax-product-key)) "*:&lt;lcid&gt;")):
        /// </summary>
        private static string OfProductKey(string productKey, IEnumerable<(string Key, string Code, string Lcid)> langs)
        {
            string k = Lisp.StrCase(productKey ?? "");
            foreach (var l in langs) if (k.EndsWith(":" + l.Lcid, StringComparison.Ordinal)) return l.Key;
            return null;
        }

        /// <summary>
        /// (Remote&gt;&gt;Dyl:PresetChoices what):
        /// </summary>
        private static (string Key, string Label)[] Choices(string what) => FpPrefs.First(p => p.What == what).Choices;

        private static string WasOf(string v) => LookWas.Where(w => w.Former == v).Select(w => w.Name).FirstOrDefault();

        /// <summary>
        /// (Agl:PrepDefault stp cmd): a step PrepSuite.csv does not give:
        /// </summary>
        private static bool PrepDefault(string stp, string cmd) =>
            stp == "DRAWORDERCLEAN" ? false : cmd == "REGEN" ? stp == "DRAWORDER" : stp != "DRAWORDER";

        // ----- what the window gives back -----

        /// <summary>
        /// (Agl:WinIdx res key): the index picked in a list, 0 when none or not a number:
        /// </summary>
        private static int Idx(IDictionary<string, string> v, string key)
        {
            if (!v.TryGetValue(key, out var s) || s == null) return 0;
            int i = 0, n = 0;

            // (atoi s): the digits at its start, after its spaces and sign:
            s = s.TrimStart(' ', '\t');
            bool neg = s.StartsWith("-", StringComparison.Ordinal);
            if (s.StartsWith("-", StringComparison.Ordinal) || s.StartsWith("+", StringComparison.Ordinal)) i = 1;
            for (; i < s.Length && char.IsDigit(s[i]) && n < 100000000; i++) n = (n * 10) + (s[i] - '0');
            return Math.Max(0, neg ? -n : n);
        }

        private static bool OnOf(IDictionary<string, string> v, string key) => v.TryGetValue(key, out var s) && s == "1";

        private static T NthOf<T>(IList<T> lst, int i) where T : class => i >= 0 && i < lst.Count ? lst[i] : null;

        private static string Key(SettingsValues s, string slot)
        {
            string J(IEnumerable<string> x) => string.Join("\u001f", x.Select(c => c ?? "\u001e"));
            switch (slot)
            {
                case "aph": return s.Aph ? "1" : "0";
                case "ado": return s.Ado ? "1" : "0";
                case "prp": return s.Prp ? "1" : "0";
                case "cfg": return J(s.Cfg.Select(c => c.Cmd + ":" + string.Join(",", c.Steps)));
                case "defs": return J(s.Defs);
                case "bkg": return J(s.Bkg);
                case "pfp": return s.Pfp == null ? null : J(new[] { s.Pfp.On ? "1" : "0", s.Pfp.Custom ? "1" : "0" }.Concat(s.Pfp.Keys));
                case "rea": return s.Rea ? "1" : "0";
                case "syn": return s.Syn ? "1" : "0";
                case "dso": return s.Dso ? "1" : "0";
                case "dpo": return s.Dpo ? "1" : "0";
                case "svo": return s.Svo ? "1" : "0";
                case "gaps": return J(s.Gaps);
                case "aup": return s.Aup ? "1" : "0";
                case "lkm": return s.Lkm;
                case "alk": return s.Alk ? "1" : "0";
                case "csu": return s.Csu ? "1" : "0";
                case "lng": return s.Lng;
                case "rvo": return s.Rvo ? "1" : "0";
                case "ssr": return s.Ssr ? "1" : "0";
                case "stp": return s.Stp ? "1" : "0";
                case "act": return s.Act ? "1" : "0";
                case "cvu": return J(new[] { s.Cvu.On ? "1" : "0", s.Cvu.Length, s.Cvu.Area, s.Cvu.Precision });
                case "dev": return s.Dev ? "1" : "0";
                case "slw": return s.Slw;
                case "dcl": return s.Dcl;
                case "dcn": return s.Dcn ? "1" : "0";
            }

            throw new ArgumentException(slot);
        }

        // ----- the values of the window -----

        /// <summary>
        /// (Agl:WinTog key on), (Agl:WinList key items idx), (Agl:WinOff keys off):
        /// </summary>
        private static WinVal Tog(string key, bool on) => WinVal.S(key, on ? "1" : "0");

        private static IEnumerable<WinVal> List(string key, IEnumerable<string> items, int idx) =>
            new[] { WinVal.L(key + "/list", items), WinVal.S(key, idx.ToString(CultureInfo.InvariantCulture)) };

        private static IEnumerable<WinVal> Off(bool off, params string[] keys) =>
            off ? keys.Select(k => WinVal.S(k + "/off", "1")) : Enumerable.Empty<WinVal>();

        private static int Pos<T>(IEnumerable<T> lst, Func<T, bool> f)
        {
            int i = 0;
            foreach (var x in lst) { if (f(x)) return i; i++; }
            return -1;
        }
    }

    /// <summary>
    /// The file preferences being edited (st:pfp): the AggioCad profile toggle, the keys of
    /// *fp:prefs* (Class, Units, Language), the custom dictionaries:
    /// </summary>
    public sealed class FilePrefs
    {
        public bool On;
        public bool Custom;
        public string[] Keys = new string[3];
    }

    /// <summary>
    /// The converted units being edited (st:cvu): on, codes of the length, area and precision:
    /// </summary>
    public sealed class ConvertedUnits
    {
        public bool On;
        public string Length;
        public string Area;
        public string Precision;
    }

    /// <summary>
    /// The values being edited, the st:* of c:Agl-Settings:
    /// </summary>
    public sealed class SettingsValues
    {
        public string[] Defs = new string[4];          // st:defs, in the order of SetDefs (null: not checked)
        public bool Aph;
        public bool Ado;
        public bool Prp;
        public bool Dpo;
        public bool Rea;
        public bool Syn;
        public bool Dso;
        public bool Svo;
        public bool Aup;
        public bool Alk;
        public bool Csu;
        public bool Rvo;
        public bool Ssr;
        public bool Stp;
        public bool Act;
        public bool Dev;
        public List<(string Cmd, List<string> Steps)> Cfg; // st:cfg (Agl:PrepRead)
        public string[] Bkg = new string[4];           // st:bkg, in the order of SetDisplay (null: not set)
        public FilePrefs Pfp;                          // st:pfp, null without Agl-FilePrefs.lsp
        public string[] Gaps;                          // st:gaps, the texts of the gap steps
        public string Lkm;                             // st:lkm: "Update", "Keep", null (asked)
        public string Lng;                             // st:lng
        public ConvertedUnits Cvu;                     // st:cvu
        public string Slw;                             // st:slw: Scaled lineweights, a key of Lineweights, null (not set)
        public string Dcl;                             // st:dcl: Display colors, a key of DisplayColors, null (not set)
        public bool Dcn;                               // st:dcn: Display colors keeps the colours of the layers that do not plot
    }
}
