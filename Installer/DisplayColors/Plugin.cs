// Plugin.cs - AggioCad.DisplayColors: the colour the objects are shown in, by mode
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
// Display colors (the Display window of Agl-Settings: DynalispDisplayColors, applied while
// DynalispDisplayOn is 1; not set by default): the objects of
// a drawing are shown in the colour of a mode, whatever their own colour, on the screen only:
// the drawing is never changed, and a plot, its preview or a PDF keep the colours of the
// objects.
//
//   - The modes and their colours: Core\Modes.cs. PlotStyle shows every object in the colour
//     it plots in with the plot style table of the layout (the pen, grey, screened; black in
//     colour 7, black on a light background and white on a dark one). Designator, MajorGroup
//     and Phase read the name of the layer (A-Wall-Full-N) and take the colour of its code in
//     Res\DisplayColors.csv (its user copy when there is one). In every mode, an object on
//     layer 0 (DynalispDisplayColorsLayer0) or on a layer that does not plot, Defpoints too
//     (DynalispDisplayColorsNoPlot), may be shown in the colour of the mode (the default), in
//     its own ("1") or in a colour chosen (...Layer0Color, ...NoPlotColor, when not "1"): the
//     Display colors window.
//   - A DrawableOverrule of every entity (Paints.cs) sets the colour after the entity set its
//     own (SetAttributes). It stands aside while a plot is made (BeginPlot to EndPlot).
//   - The colour of each layer and the plot style table of each layout are read once by
//     drawing and each of its xrefs (their objects are in their own database) (State.cs),
//     when the mode is applied or the drawing opened, and again for a layer added or
//     changed, a layout changed or made current, an xref loaded, always on the main thread
//     when AutoCAD is idle: a draw only looks them up (a drawing being opened is drawn).
//   - (Agl:DisplayColors) says what it does; (Agl:DisplayColors "Apply") reads the setting and
//     the colours again and regenerates the drawings (the current one now, the others when
//     they become current). The plugin reads its setting itself when it loads.
// Built for .NET 8 (AutoCAD 2025 and 2026) and .NET 10 (AutoCAD 2027 and later), see
// AggioCad.DisplayColors.csproj.

using System;
using System.Collections.Generic;
using System.IO;
using AggioCad.Diagnostics;
using AggioCad.DisplayColors.Core;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.PlottingServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(AggioCad.DisplayColors.Plugin))]
[assembly: CommandClass(typeof(AggioCad.DisplayColors.Plugin))]

namespace AggioCad.DisplayColors
{
    /// <summary>
    /// The setting (setenv / getenv: the FixedProfile\General key of the profile) and the
    /// colours of the modes, read when the plugin loads and when the Lisp says they changed.
    /// </summary>
    public static class Settings
    {
        public static Mode Mode { get; private set; }
        public static ColorTable Colors { get; private set; } = new ColorTable();
        public static string ColorsFile { get; private set; }
        public static DateTime ColorsTime { get; private set; }

        /// <summary>
        /// Layer 0 and the layers that do not plot, in every mode (Rule, Core\Modes.cs):
        /// </summary>
        public static Rule Layer0 { get; private set; } = Rule.ByMode;
        public static Rule NoPlot { get; private set; } = Rule.ByMode;
        public static int Texts { get; private set; } = 1;

        public static void Read()
        {
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey;

                // A mode of the Display window of Agl-Settings, applied while Display is on:
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(root + @"\FixedProfile\General"))
                {
                    Mode = (key?.GetValue("DynalispDisplayOn") as string) == "1"
                        ? Modes.Parse(key?.GetValue("DynalispDisplayColors") as string) : Mode.ByLayer;

                    // "1" their own colour (Keep non-plotting layers), else the colour of ...Color,
                    // else the colour of the mode (the Display colors window):
                    Layer0 = Rule.Parse(key?.GetValue("DynalispDisplayColorsLayer0") as string,
                        key?.GetValue("DynalispDisplayColorsLayer0Color") as string);
                    NoPlot = Rule.Parse(key?.GetValue("DynalispDisplayColorsNoPlot") as string,
                        key?.GetValue("DynalispDisplayColorsNoPlotColor") as string);

                    // What texts are drawn as a copy, not in Agl-Settings (DynalispDisplayColorsTexts):
                    // "0" only an Mtext with colour codes, (default) every Mtext, "2" also texts
                    // and attributes (a copy of them crashed AutoCAD opening a drawing, 2026-12-14).
                    string t = key?.GetValue("DynalispDisplayColorsTexts") as string;
                    Texts = t == "0" ? 0 : t == "2" ? 2 : 1;
                }
            }
            catch { Mode = Mode.ByLayer; }
            try
            {
                ColorsFile = File();
                ColorsTime = ColorsFile != null ? System.IO.File.GetLastWriteTimeUtc(ColorsFile) : default;
                Colors = ColorTable.Read(ColorsFile);
            }
            catch (System.Exception ex) { Colors = new ColorTable(); Paints.LastError = ex.Message; }
        }

        /// <summary>
        /// Res\DisplayColors.csv of the host, its user copy when there is one (Agl:UserFile):
        /// the same path under User, beside Contents. The DLL is in Contents\Resources or
        /// Contents\Resources\Net10.
        /// </summary>
        private static string File()
        {
            var dir = new DirectoryInfo(Path.GetDirectoryName(typeof(Settings).Assembly.Location));
            while (dir != null && !dir.Name.Equals("Contents", StringComparison.OrdinalIgnoreCase)) dir = dir.Parent;
            if (dir == null) return null;
            string rel = Path.Combine("Resources", "Res", "DisplayColors.csv");
            string usr = Path.Combine(dir.Parent.FullName, "User", rel);
            if (System.IO.File.Exists(usr)) return usr;
            string def = Path.Combine(dir.FullName, rel);
            return System.IO.File.Exists(def) ? def : null;
        }
    }

    public class Plugin : IExtensionApplication
    {
        private static readonly Type[] PartTypes = { typeof(MText), typeof(DBText), typeof(MLeader), typeof(Leader), typeof(Table) };
        private static Paints _overrule;
        private static Parts _parts;
        private static Context _context;
        private static readonly Type[] ContextTypes = { typeof(BlockReference), typeof(Dimension) };
        private static readonly HashSet<Document> Stale = new HashSet<Document>();
        private static bool _added;
        private static string _error;
        private static PlotReactorManager _plots;
        private static readonly HashSet<Database> Layouts = new HashSet<Database>();
        private static readonly Dictionary<string, int> Why = new Dictionary<string, int>(StringComparer.Ordinal);
        private static readonly int Regenerated = Steps.Name("display colors: idle check and regeneration");
        private static int _regens;
        private static bool _idle;
        private static bool _waiting;      // a check waits for the end of a command or a plot
        private static (Mode Mode, DateTime Colors, string Layer0, string NoPlot, int Texts)? _applied;
        private static readonly int Changed = Steps.Name("display colors: layers and layouts changed");
        private static readonly int Switched = Steps.Name("display colors: drawing switched");

        /// <summary>
        /// (Agl:DisplayColors): what the plugin does. (Agl:DisplayColors "Apply"): the setting or
        /// the colours were just changed, read them again and regenerate the drawings.
        /// </summary>
        [LispFunction("Agl:DisplayColors")]
        public static object DisplayColors(ResultBuffer args)
        {
            string what = null;
            if (args != null)
                foreach (TypedValue tv in args) { what = tv.Value as string; break; }
            if (string.Equals(what, "Apply", StringComparison.OrdinalIgnoreCase)) Apply();
            return Status();
        }

        public void Initialize()
        {
            Steps.Publish("display colors");
            try
            {
                AcApp.DocumentManager.DocumentActivated += OnActivated;
                AcApp.DocumentManager.DocumentCreated += (s, e) => { Watch(e.Document); Opened(e.Document); };
                AcApp.DocumentManager.DocumentToBeDestroyed += (s, e) =>
                {
                    lock (Stale) { Stale.Remove(e.Document); Layouts.Remove(e.Document.Database); }
                    State.Drop(e.Document.Database);
                };
                foreach (Document doc in AcApp.DocumentManager) Watch(doc);
                _plots = new PlotReactorManager();
                _plots.BeginPlot += (s, e) => Paints.Plotting = true;
                _plots.EndPlot += (s, e) => { Paints.Plotting = false; Resume(); };
                LayoutManager.Current.LayoutSwitched += (s, e) =>
                {
                    if (_added) Check(AcApp.DocumentManager.MdiActiveDocument?.Database);
                };
                Apply();
            }
            catch (System.Exception ex) { _error = ex.Message; }
        }

        public void Terminate() { }

        private static string Status()
        {
            if (_error != null) return "not added: " + _error;
            if (Settings.Mode == Mode.ByLayer) return "off";
            return "on: " + Settings.Mode
                + (Settings.Mode == Mode.PlotStyle
                    ? (State.Missing != null ? ", plot style table not found: " + State.Missing : "")
                    : ", colours of " + (Settings.ColorsFile ?? "(none)"))
                + (Settings.Layer0.Kind != RuleKind.Mode ? ", layer 0 " + Settings.Layer0 : "")
                + (Settings.NoPlot.Kind != RuleKind.Mode ? ", non-plotting layers " + Settings.NoPlot : "")
                + (Settings.Texts == 1 ? "" : Settings.Texts == 0 ? ", texts left to AutoCAD" : ", texts and attributes copied")
                + ", " + Paints.Painted + " objects painted, " + Paints.Parted + " drawn in parts"
                + (Paints.LastError != null ? ", last error: " + Paints.LastError : "")
                + ", " + _regens + " regenerations" + Asked()
                + ", " + Built();
        }

        /// <summary>
        /// Why the regenerations were asked, the most frequent first (for (Agl:DisplayColors)).
        /// </summary>
        private static void Note(string why)
        {
            lock (Why) Why[why] = Why.TryGetValue(why, out int n) ? n + 1 : 1;
        }

        private static string Asked()
        {
            lock (Why)
            {
                if (Why.Count == 0) return "";
                var l = new List<KeyValuePair<string, int>>(Why);
                l.Sort((a, b) => b.Value.CompareTo(a.Value));
                var parts = new List<string>();
                for (int i = 0; i < l.Count && i < 6; i++)
                    parts.Add(l[i].Key + " x" + l[i].Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                return " (asked for: " + string.Join("; ", parts) + ")";
            }
        }

        /// <summary>
        /// The build of the DLL loaded (to tell an old DLL left by a pull with AutoCAD open).
        /// </summary>
        private static string Built() => "build " + typeof(Plugin).Assembly.ManifestModule.ModuleVersionId.ToString("N").Substring(0, 8);

        /// <summary>
        /// Adds or removes the overrule as the setting says, and regenerates every drawing when
        /// what they show changed.
        /// </summary>
        private static void Apply()
        {
            Settings.Read();
            State.ReadDirs();
            State.Missing = null;
            try
            {
                bool on = Settings.Mode != Mode.ByLayer;
                if (on && !_added)
                {
                    _overrule ??= new Paints();
                    Overrule.AddOverrule(RXObject.GetClass(typeof(Entity)), _overrule, false);
                    _overrule.SetCustomFilter();
                    _parts ??= new Parts();
                    foreach (var t in PartTypes) Overrule.AddOverrule(RXObject.GetClass(t), _parts, false);
                    _context ??= new Context();
                    foreach (var t in ContextTypes) Overrule.AddOverrule(RXObject.GetClass(t), _context, false);
                    Overrule.Overruling = true;
                    _added = true;
                }
                else if (!on && _added)
                {
                    Overrule.RemoveOverrule(RXObject.GetClass(typeof(Entity)), _overrule);
                    foreach (var t in PartTypes) Overrule.RemoveOverrule(RXObject.GetClass(t), _parts);
                    foreach (var t in ContextTypes) Overrule.RemoveOverrule(RXObject.GetClass(t), _context);
                    _added = false;
                }

                _error = null;
            }
            catch (System.Exception ex) { _error = ex.Message; }
            State.DropAll();
            if (_added)
            {
                foreach (Document doc in AcApp.DocumentManager) State.Of(doc.Database);
                SetActive();
            }

            var now = (Settings.Mode, Settings.ColorsTime, Settings.Layer0.ToString(), Settings.NoPlot.ToString(), Settings.Texts);
            bool changed = _applied == null ? Settings.Mode != Mode.ByLayer : !_applied.Value.Equals(now);
            _applied = now;
            if (!changed) return;
            Note("setting applied");
            lock (Stale) foreach (Document doc in AcApp.DocumentManager) Stale.Add(doc);
            Later();
        }

        /// <summary>
        /// The layers added or renamed: their colour worked out at once (a draw only looks it
        /// up), the drawing regenerated when AutoCAD is idle if a layer that has objects changed
        /// colour. A layout added or removed: what is a block of a layout read again.
        /// </summary>
        private static void Watch(Document doc)
        {
            try
            {
                doc.CommandEnded += (s, e) => Resume();
                doc.CommandCancelled += (s, e) => Resume();
                doc.CommandFailed += (s, e) => Resume();
                doc.Database.ObjectAppended += OnObject;
                doc.Database.ObjectModified += OnObject;
                doc.Database.ObjectErased += (s, e) =>
                {
                    if (_added && e.DBObject is Layout) Check(s as Database);
                };
            }
            catch { }
        }

        private static void OnObject(object sender, ObjectEventArgs e)
        {
            if (!_added) return;
            var o = e.DBObject;
            if (!(o is LayerTableRecord || o is Layout || o is BlockTableRecord)) return;
            long t0 = Steps.Begin();
            try
            {
                if (o is LayerTableRecord l)
                {
                    string why = State.LayerChanged(l);
                    if (why != null) Dirty(sender as Database, why);
                }
                else if (o is Layout)
                {
                    Check(sender as Database);
                }
                else if (o is BlockTableRecord b && b.IsFromExternalReference)
                {
                    Check(sender as Database);
                }
            }
            finally { Steps.End(Changed, t0); }
        }

        private static void Dirty(Database db, string why)
        {
            if (db == null) return;
            Note(why);
            foreach (Document doc in AcApp.DocumentManager)
                if (doc.Database == db) lock (Stale) Stale.Add(doc);
            Later();
        }

        /// <summary>
        /// A layout of a drawing changed or switched, or an xref (re)loaded: checked once when
        /// AutoCAD is idle, however many times it changed (a switch modifies its layouts several
        /// times), never from the event.
        /// </summary>
        private static void Check(Database db)
        {
            if (db == null) return;
            lock (Stale) Layouts.Add(db);
            Later();
        }

        /// <summary>
        /// A drawing opened (or made current) while the plugin is on, not read yet: it was drawn
        /// without its state, so it is read and regenerated when AutoCAD is idle.
        /// </summary>
        private static void Opened(Document doc)
        {
            if (!_added || doc == null || State.Find(doc.Database) != null) return;
            Note("drawing opened");
            lock (Stale) Stale.Add(doc);
            Later();
        }

        /// <summary>
        /// The state of the drawing current, the host of an xref read from a draw.
        /// </summary>
        private static void SetActive()
        {
            var db = AcApp.DocumentManager.MdiActiveDocument?.Database;
            State.Active = db != null ? State.Find(db) : null;
        }

        private static void OnActivated(object sender, DocumentCollectionEventArgs e)
        {
            long t0 = Steps.Begin();
            try
            {
                SetActive();
                Opened(e.Document);
                bool stale;
                lock (Stale) stale = e.Document != null && (Stale.Contains(e.Document) || Layouts.Contains(e.Document.Database));
                if (stale) Later();
            }
            finally { Steps.End(Switched, t0); }
        }

        private static void Resume()
        {
            if (!_waiting) return;
            _waiting = false;
            Later();
        }

        private static void Later()
        {
            if (_idle) return;
            _idle = true;
            AcApp.Idle += OnIdle;
        }

        /// <summary>
        /// The current drawing: its layouts checked if one changed; if it was noted, or its
        /// plot style tables changed, read again and regenerated (all its viewports).
        /// </summary>
        private static void OnIdle(object sender, EventArgs e)
        {
            AcApp.Idle -= OnIdle;
            _idle = false;
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;

            // Never in a plot, its preview or a command (a regeneration there broke the preview
            // and left the layout empty): taken up again at the end of the command or plot.
            bool busy;
            try { busy = Paints.Plotting || !doc.Editor.IsQuiescent; } catch { busy = true; }
            if (busy) { _waiting = true; return; }
            long t0 = Steps.Begin();
            bool regen, check;
            lock (Stale)
            {
                regen = Stale.Remove(doc);
                check = Layouts.Remove(doc.Database);
            }

            try
            {
                if (check && _added && State.LayoutChanged(doc.Database)) { regen = true; Note("plot style tables of the layouts"); }
                if (check && _added && State.ReadXrefs(doc.Database) > 0) { regen = true; Note("xref loaded"); }
                if (!regen) return;
                if (_added) { State.Of(doc.Database); SetActive(); }
                dynamic acad = doc.GetAcadDocument();
                acad.Regen(1);     // acAllViewports
                _regens++;
            }
            catch (System.Exception ex) { Paints.LastError = ex.Message; }
            finally { Steps.End(Regenerated, t0); }
        }
    }
}
