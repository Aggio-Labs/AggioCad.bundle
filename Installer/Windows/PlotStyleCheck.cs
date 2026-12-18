// PlotStyleCheck.cs - AggioCad.Windows: a tab without its plot style table, said to the user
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
// The plot style table of the tab shown (the Model tab, or the layout), for the Plot style
// mode of Scaled lineweights and Display colors: with none set (Page Setup: None), or one not
// found in the plot style folders (Options > Files), both plugins show that tab as Not set
// (AggioCad.Lineweights: Wide.Width; AggioCad.DisplayColors: Paints.PaintOf), the setting kept
// (Samuel, 2026-12-17). The user is told so:
//   - at the command line, once for a drawing, its tab and its table, when it is shown (a
//     drawing opened or made current, a tab switched) while one of them is in Plot style;
//   - by (Agl:ScaledLineweightsSet) and (Agl:DisplayColorsSet) of AggioCad.mnl, Plot style
//     chosen ((Agl:PlotStyleTable): this text, nil when the table is found);
//   - in the Settings window, Plot style picked in the list of either (the error text);
//   - on a segment of the Display wheel that picks Plot style.
// The folders are read as the plugins read them (AcadPreferences.Files.PrinterStyleSheetPath).

using System;
using System.Collections.Generic;
using System.IO;
using AggioCad.Core.Data;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Windows
{
    public class PlotStyleLisp
    {
        /// <summary>
        /// (Agl:PlotStyleTable): why the tab shown has no plot style table, nil when it has one.
        /// </summary>
        [LispFunction("Agl:PlotStyleTable")]
        public object Missing(ResultBuffer args) => PlotStyleCheck.Missing(AcApp.DocumentManager.MdiActiveDocument, out _);
    }

    internal static class PlotStyleCheck
    {
        private static readonly HashSet<string> Told = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static void Init()
        {
            try
            {
                AcApp.DocumentManager.DocumentActivated += (s, e) => Tell(e.Document);
                LayoutManager.Current.LayoutSwitched += (s, e) => Tell(AcApp.DocumentManager.MdiActiveDocument);
            }
            catch { }
        }

        /// <summary>
        /// Whether Scaled lineweights or Display colors shows the plot styles now:
        /// </summary>
        public static bool InUse()
        {
            Func<string, string> env = StartPage.Env;
            if (env("DynalispDisplayOn") != "1") return false;
            return Settings.LineweightsRead(env) == "PlotStyle" || Settings.DisplayColorsRead(env) == "PlotStyle";
        }

        // Why the tab shown of a drawing has no plot style table to show, null: it has one;
        // brief: the same in a few words (the wheel):
        public static string Missing(Document doc, out string brief)
        {
            brief = null;
            if (doc == null) return null;
            string name, tab;
            try
            {
                var db = doc.Database;
                using (var tr = db.TransactionManager.StartOpenCloseTransaction())
                {
                    var space = db.TileMode ? SymbolUtilityServices.GetBlockModelSpaceId(db) : SymbolUtilityServices.GetBlockPaperSpaceId(db);
                    var btr = (BlockTableRecord)tr.GetObject(space, OpenMode.ForRead);
                    var lay = (Layout)tr.GetObject(btr.LayoutId, OpenMode.ForRead);
                    name = lay.CurrentStyleSheet;
                    tab = lay.ModelType ? "Model" : lay.LayoutName;
                    tr.Commit();
                }
            }
            catch { return null; }
            if (string.IsNullOrWhiteSpace(name))
            {
                brief = "No plot style table";
                return "the " + tab + " tab has no plot style table (Page Setup: None), so Plot style shows it as Not set.";
            }

            if (Found(name)) return null;
            brief = "Table not found";
            return "the plot style table " + name + " of the " + tab + " tab is not in the plot style folders (Options > Files), so Plot style shows it as Not set.";
        }

        private static bool Found(string name)
        {
            try
            {
                if (Path.IsPathRooted(name)) return File.Exists(name);
                dynamic prefs = AcApp.Preferences;
                string p = prefs.Files.PrinterStyleSheetPath;
                foreach (string d in (p ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    if (File.Exists(Path.Combine(d.Trim(), name))) return true;
                return false;
            }
            catch { return true; }
        }

        /// <summary>
        /// Said once at the command line for a drawing, its tab and its table:
        /// </summary>
        private static void Tell(Document doc)
        {
            try
            {
                if (doc == null || !InUse()) return;
                string why = Missing(doc, out _);
                if (why == null) return;
                if (!Told.Add(doc.Name + "|" + why)) return;
                doc.Editor.WriteMessage("\n--> Plot style: " + why + "\n");
            }
            catch { }
        }
    }
}
