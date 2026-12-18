// Activity.cs - AggioCad.Windows: the active time of each drawing, and the pins of the Start page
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
// Active time (Overrides of Agl-Settings, under Start page: the DynalispActivity user setting,
// off by default, counted only while the Start page is on too): the time spent in each
// drawing, and the changes made to it, shown on the Start page as a graph of the days of the
// year, in four measures (the one shown picked over the graph):
//   - Working: the current drawing of AutoCAD (the Start tab not in front, the drawing saved
//     in a folder), AutoCAD the application in front, the mouse or the keyboard used in the
//     last 5 minutes: the time spent on the drawing, reading it included;
//   - Active: the same, the mouse or the keyboard used in the last 15 seconds: the strictest;
//   - Editing, in two measures: the Working time (Editing) and the Active time (Active
//     editing) of a drawing while it has changes not saved yet (DBMOD 1: a zoom or a pan is
//     not a change), from its first change to its save, kept only when it is saved
//     (Database.SaveComplete, to a .dwg, .dwt or .dxf: never the autosave), under the name it
//     is saved as (a drawing never saved too); closed without saving, it is dropped;
//   - Edits: the commands (and Lisp commands) that changed an object of the drawing (a view
//     only, an undo, a redo or a save are not counted);
//   - Plugin edits: the changes made with no command running, by a plugin (a .NET palette,
//     the Assistant): the objects changed between two moments AutoCAD is idle
//     (Application.Idle) are one edit (the .NET API gives no event of a transaction), once the
//     drawing was seen current (the work of AutoCAD as it opens is not one); the changes just
//     after a command, until AutoCAD is idle (a reactor: the auto draw order), are its own;
//     the plugin that made it is not known;
//   - Added and Erased: the objects drawn in a layout (model space, the paper spaces) added
//     and erased by those commands and transactions (not the objects of a block definition);
// the four kept only at the save like Editing, those saved this session (since AutoCAD
// started) counted too.
// A timer of 5 s adds the time since its last tick (at most a minute: AutoCAD busy or asleep
// is not counted twice); the time is written every 2 minutes, when a drawing is saved or
// closes and when AutoCAD quits. The objects of a drawing are watched all the time
// (ObjectAppended, ObjectModified, ObjectErased), their handler only a look-up: never a Lisp
// call nor an object opened.
//
// The time is kept on this computer only, in the User folder of DynALisp (never a report):
// User\Start\Activity\<yyyy-MM>.csv, a row per day and drawing,
// "Date;Working;Active;Editing;ActiveEditing;Edits;PluginEdits;Added;Erased;Drawing" (the
// seconds, then the counts; its columns read by the names of its header: a file of a former
// version, "Date;Working;Active;Editing;ActiveEditing;Edits;Drawing" or "Date;Seconds;Drawing"
// (Seconds: Working), is read for its columns and written in the new form at its next write;
// a file of a newer format is left as it is, KeptFile). Two AutoCAD open write the same month: the file is read again under a
// lock just before it is written and the time of this session added to it, never written over.
//
// The pins of the Start page (drawings, sheet sets .dst, projects .apj), a path per line, in
// User\Start\Pinned.txt, at most 6, in their order.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Threading;
using AggioCad.Shared;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: CommandClass(typeof(AggioCad.Windows.ActivityLisp))]

namespace AggioCad.Windows
{
    /// <summary>
    /// What a day and a drawing count: the seconds of each time, the counts (by the names of
    /// the columns of the month files, in their order: V).
    /// </summary>
    internal struct Counts
    {
        public static readonly string[] Names = { "Working", "Active", "Editing", "ActiveEditing", "Edits", "PluginEdits", "Added", "Erased" };
        private double[] _v;

        public double[] V => _v ?? (_v = new double[Names.Length]);

        public double Working { get => this[0]; set => this[0] = value; }
        public double Active { get => this[1]; set => this[1] = value; }
        public double Editing { get => this[2]; set => this[2] = value; }
        public double ActiveEditing { get => this[3]; set => this[3] = value; }
        public double Edits { get => this[4]; set => this[4] = value; }
        public double PluginEdits { get => this[5]; set => this[5] = value; }
        public double Added { get => this[6]; set => this[6] = value; }
        public double Erased { get => this[7]; set => this[7] = value; }

        public bool Any => _v != null && _v.Any(x => x > 0);
        public bool AnyWhole => _v != null && _v.Any(x => x >= 1);
        public bool Spent => _v == null || _v.All(x => x < 0.001);

        /// <summary>
        /// the whole seconds and counts, the fractions left for later:
        /// </summary>
        public Counts Whole
        {
            get
            {
                var c = default(Counts);
                for (int i = 0; i < Names.Length; i++) c[i] = Math.Floor(this[i]);
                return c;
            }
        }

        public double this[int i] { get => _v == null ? 0 : _v[i]; set => V[i] = value; }

        public static Counts operator +(Counts a, Counts b)
        {
            var c = default(Counts);
            for (int i = 0; i < Names.Length; i++) c[i] = a[i] + b[i];
            return c;
        }

        public static Counts operator -(Counts a, Counts b)
        {
            var c = default(Counts);
            for (int i = 0; i < Names.Length; i++) c[i] = a[i] - b[i];
            return c;
        }
    }

    public class ActivityLisp
    {
        /// <summary>
        /// (Agl:Activity): what Active time does, a line each (Agl-Diagnostics, Interface; no
        /// path of the user in it); (Agl:Activity "Apply"): the time counted written now (the
        /// setting saved in Agl-Settings).
        /// </summary>
        [LispFunction("Agl:Activity")]
        public object Report(ResultBuffer args)
        {
            try
            {
                var a = Lisp.Read(args);
                string what = a.Count > 0 ? a[0] as string : null;
                if (string.Equals(what, "Apply", StringComparison.OrdinalIgnoreCase)) { Activity.Flush(); StartPage.Apply(); return true; }
                var rb = new ResultBuffer();
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                foreach (var l in Activity.Report()) rb.Add(new TypedValue((int)LispDataType.Text, l));
                rb.Add(new TypedValue((int)LispDataType.ListEnd));
                return rb;
            }
            catch (System.Exception e) { return "error: " + e.Message; }
        }
    }

    internal static class Activity
    {
        public const int MaxPins = 6;
        internal const string Setting = "DynalispActivity";
        private const int TickMs = 5000;
        private const int MaxStep = 60000;
        private const int IdleMs = 300000;
        private const int ActiveMs = 15000;
        private const int FlushMs = 120000;
        private const string Header = "Date;Working;Active;Editing;ActiveEditing;Edits;PluginEdits;Added;Erased;Drawing";

        /// <summary>
        /// the former headers, still read (and rewritten in the new form):
        /// </summary>
        private static readonly string[] Former = { "Date;Working;Active;Editing;ActiveEditing;Edits;Drawing", "Date;Seconds;Drawing" };
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        /// <summary>
        /// What is not written yet, by day and drawing:
        /// </summary>
        private static readonly Dictionary<(string Day, string Path), Counts> _pending = new Dictionary<(string, string), Counts>();

        /// <summary>
        /// What a drawing changed and not saved yet counts (Editing, Edits), by day, kept until
        /// it is saved (its name then known: a drawing never saved too):
        /// </summary>
        private static readonly Dictionary<Database, Dictionary<string, Counts>> _unsaved = new Dictionary<Database, Dictionary<string, Counts>>();

        /// <summary>
        /// The command (Lisp commands too) running in a drawing, or the changes of a plugin:
        /// </summary>
        private static readonly Dictionary<Database, Track> _cmd = new Dictionary<Database, Track>();
        private static readonly HashSet<Document> _hooked = new HashSet<Document>();

        /// <summary>
        /// The drawings seen current by the timer (opened: their changes with no command are a
        /// plugin's), and those whose command just ended (until AutoCAD is idle):
        /// </summary>
        private static readonly HashSet<Database> _ready = new HashSet<Database>();

        /// <summary>
        /// The drawings seen current by the timer (opened: their changes with no command are a
        /// plugin's), and those whose command just ended (until AutoCAD is idle):
        /// </summary>
        private static readonly HashSet<Database> _tail = new HashSet<Database>();
        private static readonly HashSet<string> NotEdits = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "UNDO", "U", "REDO", "MREDO", "OOPS", "QSAVE", "SAVE", "SAVEAS", "SAVEALL", "CLOSE", "CLOSEALL", "QUIT", "EXIT",
            "WBLOCK", "EXPORT", "PLOT", "PUBLISH", "REGEN", "REGENALL",
        };

        /// <summary>
        /// ---- read for the Start page ----
        /// </summary>
        private static readonly Dictionary<string, (DateTime Time, long Size, Dictionary<(string Day, string Path), Counts> Rows)> _cache =
            new Dictionary<string, (DateTime, long, Dictionary<(string, string), Counts>)>(StringComparer.OrdinalIgnoreCase);

        private static DispatcherTimer _timer;
        private static int _last = Environment.TickCount;
        private static int _lastFlush = Environment.TickCount;
        private static bool _on;
        private static string _fail;
        private static string _lastDrawing;
        private static DateTime _lastWrite;
        private static double _session;
        private static double _sessionActive;
        private static double _sessionEditing;
        private static double _sessionActiveEditing;

        /// <summary>
        /// the counts saved this session (Edits, Plugin edits, Added, Erased):
        /// </summary>
        private static Counts _sessionSaved;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _ticks;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _counted;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _activeTicks;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _editTicks;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _offTicks;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _startTicks;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _noDocTicks;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _noDwgTicks;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _backTicks;

        /// <summary>
        /// The ticks of this session, counted or not and why (for (Agl:Activity): the time
        /// counted nowhere tells which test held it back):
        /// </summary>
        private static int _idleTicks;

        internal static string Folder => Path.Combine(StartPage.Root(), "User", "Start");

        /// <summary>
        /// The counts saved this session (since AutoCAD started), by the name of their measure:
        /// </summary>
        internal static Dictionary<string, double> SessionSaved => new Dictionary<string, double>
        {
            ["Edits"] = _sessionSaved.Edits, ["Plugin edits"] = _sessionSaved.PluginEdits, ["Added"] = _sessionSaved.Added, ["Erased"] = _sessionSaved.Erased,
        };

        private static string Dir => Path.Combine(Folder, "Activity");
        private static string PinFile => Path.Combine(Folder, "Pinned.txt");

        public static void Init()
        {
            try
            {
                _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(TickMs) };
                _timer.Tick += (a, b) => Tick();
                _timer.Start();
                AcApp.Idle += (a, b) => Idle_();
                var dm = AcApp.DocumentManager;
                dm.DocumentCreated += (a, b) => Hook(b.Document);
                dm.DocumentToBeDestroyed += (a, b) => { Unhook(b.Document); Flush(); };
                foreach (Document d in dm) Hook(d);
                AcApp.BeginQuit += (a, b) => Flush();
            }
            catch (System.Exception e) { _fail = e.Message; }
        }

        internal static bool On() => StartPage.Env(Setting) == "1" && StartPage.Env("DynalispStartPage") == "1";

        /// <summary>
        /// The whole seconds (and the edits) counted written to their month, added to what the
        /// file has (read again under its lock: another AutoCAD may have written it); the
        /// fractions kept:
        /// </summary>
        internal static void Flush()
        {
            _lastFlush = Environment.TickCount;
            var whole = _pending.Where(kv => kv.Value.AnyWhole).ToList();
            if (whole.Count == 0) return;
            try
            {
                Directory.CreateDirectory(Dir);
                foreach (var month in whole.GroupBy(kv => kv.Key.Day.Substring(0, 7)))
                {
                    string file = Path.Combine(Dir, month.Key + ".csv");
                    using (var fs = Lock(file))
                    {
                        string text = new StreamReader(fs, Utf8, false, 4096, true).ReadToEnd();

                        // A month of a newer format (a branch or an AutoCAD made after this
                        // code) is left as it is, its time kept to write later:
                        if (!V1Row(KeptFile.Head(text))) KeptFile.Check(file, text, new[] { Header }.Concat(Former).ToArray());
                        var rows = Parse(text);
                        foreach (var kv in month)
                        {
                            var add = kv.Value.Whole;
                            rows.TryGetValue(kv.Key, out var had);
                            rows[kv.Key] = had + add;
                            _pending[kv.Key] = kv.Value - add;
                        }

                        var sb = new StringBuilder(Header + "\r\n");
                        foreach (var r in rows.OrderBy(r => r.Key.Day, StringComparer.Ordinal).ThenBy(r => r.Key.Path, StringComparer.OrdinalIgnoreCase))
                        {
                            sb.Append(r.Key.Day);
                            for (int i = 0; i < Counts.Names.Length; i++) sb.Append(';').Append(N(r.Value[i]));
                            sb.Append(';').Append(r.Key.Path).Append("\r\n");
                        }

                        var bytes = Utf8.GetBytes(sb.ToString());
                        fs.Position = 0;
                        fs.SetLength(0);
                        fs.Write(bytes, 0, bytes.Length);
                    }
                }

                foreach (var k in _pending.Where(kv => kv.Value.Spent).Select(kv => kv.Key).ToList()) _pending.Remove(k);
                _lastWrite = DateTime.Now;
                _cache.Clear();
            }
            catch (System.Exception e) { _fail = "writing: " + e.Message; }
        }

        /// <summary>
        /// The file opened alone (another AutoCAD writing it: tried again for 2 s):
        /// </summary>
        internal static FileStream Lock(string file)
        {
            for (int i = 0; ; i++)
            {
                try { return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
                catch (IOException) when (i < 40) { Thread.Sleep(50); }
            }
        }

        /// <summary>
        /// The rows of a month: "Date;Working;Active;Editing;ActiveEditing;Edits;Drawing", or of the first
        /// version (its header "Date;Seconds;Drawing", or none): "Date;Seconds;Drawing", its
        /// seconds Working time:
        /// </summary>
        internal static Dictionary<(string Day, string Path), Counts> Parse(string text)
        {
            var rows = new Dictionary<(string, string), Counts>();
            var lines = text.Split('\n');

            // the columns of the numbers, by the names of the header (Drawing last; no header,
            // or Seconds: Working); a name not known is read past:
            string head = lines.Length > 0 ? lines[0].TrimEnd('\r').TrimStart('\uFEFF') : "";
            var cols = head.StartsWith("Date;", StringComparison.Ordinal) ? head.Split(';').Skip(1).ToList() : new List<string> { "Seconds", "Drawing" };
            int fields = Math.Max(1, cols.Count - 1);
            var at_ = cols.Take(fields).Select(c => Array.IndexOf(Counts.Names, c == "Seconds" ? "Working" : c)).ToArray();
            foreach (var line in lines)
            {
                var l = line.TrimEnd('\r');
                if (l.Length < 11 || l[10] != ';' || !char.IsDigit(l[0])) continue;

                // the numbers after the date, then the drawing (a path may hold a ;):
                var c = default(Counts);
                int at = 11;
                bool ok = true;
                for (int i = 0; i < fields && ok; i++)
                {
                    int semi = l.IndexOf(';', at);
                    if (semi < 0) { ok = false; break; }
                    ok = long.TryParse(l.Substring(at, semi - at), NumberStyles.Integer, CultureInfo.InvariantCulture, out long n);
                    if (ok && at_[i] >= 0) c[at_[i]] = n;
                    at = semi + 1;
                }

                if (!ok || at >= l.Length) continue;
                var key = (l.Substring(0, 10), l.Substring(at));
                rows.TryGetValue(key, out var had);
                rows[key] = had + c;
            }

            return rows;
        }

        /// <summary>
        /// Every row kept (the months written, and what this session counted not written yet),
        /// as the graph of the Start page takes them: date, Working seconds, drawing, then the
        /// other counts in the order of Counts.Names (Active ... Erased). Safe on another thread only for the files: what is
        /// not written is read by the caller first (Pending).
        /// </summary>
        internal static List<string[]> Rows(Dictionary<(string Day, string Path), Counts> pending)
        {
            var all = new Dictionary<(string, string), Counts>();
            if (Directory.Exists(Dir))
            {
                foreach (var file in Directory.GetFiles(Dir, "????-??.csv"))
                {
                    try
                    {
                        var fi = new FileInfo(file);
                        Dictionary<(string, string), Counts> rows;
                        lock (_cache)
                        {
                            if (_cache.TryGetValue(file, out var c) && c.Time == fi.LastWriteTimeUtc && c.Size == fi.Length)
                            {
                                rows = c.Rows;
                            }
                            else
                            {
                                string text;
                                using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                                using (var sr = new StreamReader(fs, Utf8)) text = sr.ReadToEnd();
                                rows = Parse(text);
                                _cache[file] = (fi.LastWriteTimeUtc, fi.Length, rows);
                            }
                        }

                        foreach (var kv in rows) Add(all, kv.Key, kv.Value);
                    }
                    catch { }
                }
            }

            foreach (var kv in pending) Add(all, kv.Key, kv.Value);
            return all.Where(kv => kv.Value.Any)
                      .Select(kv => new[] { kv.Key.Item1, N(kv.Value.Working), kv.Key.Item2 }.Concat(Enumerable.Range(1, Counts.Names.Length - 1).Select(i => N(kv.Value[i]))).ToArray())
                      .ToList();
        }

        internal static Dictionary<(string Day, string Path), Counts> Pending() => new Dictionary<(string, string), Counts>(_pending);

        /// <summary>
        /// ---- the pins ----
        /// </summary>
        internal static List<string> Pins()
        {
            try
            {
                if (!File.Exists(PinFile)) return new List<string>();
                return File.ReadAllLines(PinFile, Utf8).Select(l => l.Trim()).Where(l => l.Length > 0)
                           .Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxPins).ToList();
            }
            catch { return new List<string>(); }
        }

        /// <summary>
        /// A path pinned (last), or unpinned; false when 6 are pinned already:
        /// </summary>
        internal static bool Pin(string path, bool on)
        {
            var pins = Pins();
            pins.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
            if (on)
            {
                if (pins.Count >= MaxPins) return false;
                pins.Add(path);
            }

            Directory.CreateDirectory(Folder);
            File.WriteAllLines(PinFile, pins, Utf8);
            return true;
        }

        internal static bool Pinned(string path) => Pins().Any(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// ---- for (Agl:Activity) ----
        /// </summary>
        internal static List<string> Report()
        {
            var r = new List<string>
            {
                "setting: " + (StartPage.Env(Setting) == "1" ? "on" : "off") + (StartPage.Env(Setting) == "1" && StartPage.Env("DynalispStartPage") != "1" ? " (not counted: the Start page is off)" : ""),
                "timer: " + (_timer != null && _timer.IsEnabled ? "running" : "not running"),
                "this session: working " + Dur(_session) + ", active " + Dur(_sessionActive) + ", editing " + Dur(_sessionEditing) + ", active editing " + Dur(_sessionActiveEditing) + ", "
                    + "saved: " + _sessionSaved.Edits + " edits, " + _sessionSaved.PluginEdits + " plugin edits, " + _sessionSaved.Added + " added, " + _sessionSaved.Erased + " erased"
                    + (_lastDrawing != null ? ", last drawing " + Path.GetFileName(_lastDrawing) : ""),
                "ticks: " + _ticks + ", counted " + _counted + " (active " + _activeTicks + ", editing " + _editTicks + "); not counted: setting off " + _offTicks
                    + ", Start tab in front " + _startTicks + ", no drawing " + _noDocTicks + ", no drawing saved " + _noDwgTicks + ", AutoCAD not in front " + _backTicks + ", idle " + _idleTicks,
                "not saved yet: " + _unsaved.Count + (_unsaved.Count == 1 ? " drawing" : " drawings") + " with changes",
                "Start tab: " + (StartPage.FrontHow ?? "not looked at yet"),
                "written: " + (_lastWrite == DateTime.MinValue ? "not yet this session" : _lastWrite.ToString("HH:mm:ss", CultureInfo.InvariantCulture)),
            };
            try
            {
                var files = Directory.Exists(Dir) ? Directory.GetFiles(Dir, "????-??.csv") : new string[0];
                r.Add("files: " + files.Length + " month(s), " + (files.Sum(f => new FileInfo(f).Length) / 1024) + " KB");
            }
            catch { }
            r.Add("pinned: " + Pins().Count);
            r.AddRange(Previews.Report());
            r.AddRange(KeptFile.Report());
            if (_fail != null) r.Add("error: " + _fail);
            return r;
        }

        internal static string Dur(double seconds) => StartUi.Dur(seconds);

        /// <summary>
        /// ---- the edits and the saves of each drawing ----
        /// </summary>
        private static void Hook(Document doc)
        {
            try
            {
                if (doc == null || !_hooked.Add(doc)) return;
                var db = doc.Database;
                doc.CommandWillStart += (a, e) => CmdStart(doc, e.GlobalCommandName);
                doc.CommandEnded += (a, e) => CmdEnd(db);
                doc.CommandCancelled += (a, e) => CmdEnd(db);
                doc.CommandFailed += (a, e) => CmdEnd(db);
                doc.LispWillStart += (a, e) => CmdStart(doc, LispName(e.FirstLine));
                doc.LispEnded += (a, e) => CmdEnd(db);
                doc.LispCancelled += (a, e) => CmdEnd(db);
                db.SaveComplete += Saved;
                Watch(db, true);
            }
            catch (System.Exception e) { _fail = "watching a drawing: " + e.Message; }
        }

        private static void Unhook(Document doc)
        {
            try
            {
                if (doc == null) return;
                var db = doc.Database;
                Watch(db, false);
                _cmd.Remove(db);
                _ready.Remove(db);
                _tail.Remove(db);
                _hooked.Remove(doc);

                // closed without saving: what its changes counted is dropped
                _unsaved.Remove(db);
                db.SaveComplete -= Saved;
            }
            catch { }
        }

        /// <summary>
        /// The command of a Lisp expression ("(C:QSAVE)": QSAVE, redefined by Command Optimizer):
        /// </summary>
        private static string LispName(string first)
        {
            string f = (first ?? "").Trim().TrimStart('(').Trim();
            if (f.StartsWith("C:", StringComparison.OrdinalIgnoreCase)) f = f.Substring(2);
            int end = f.IndexOfAny(new[] { ')', ' ' });
            return end < 0 ? f : f.Substring(0, end);
        }

        /// <summary>
        /// A command (the outer one, the commands it runs counted with it; a count left above
        /// 0 by an end lost is ended by the timer, AutoCAD idle with no command running:
        /// Settle); the changes of a plugin not ended yet end first.
        /// </summary>
        private static void CmdStart(Document doc, string name)
        {
            try
            {
                if (!On()) return;
                var db = doc.Database;
                _tail.Remove(db);
                if (_cmd.TryGetValue(db, out var t) && t.Depth > 0)
                {
                    if (!t.Plugin) { t.Depth++; return; }
                    Finish(db, t);
                }

                _cmd[db] = new Track { Depth = 1, Skip = NotEdits.Contains(name ?? "") };
            }
            catch { }
        }

        private static void CmdEnd(Database db)
        {
            try
            {
                if (!_cmd.TryGetValue(db, out var t) || t.Plugin || t.Depth <= 0) return;
                if (--t.Depth > 0) return;
                Finish(db, t);

                // what changes until AutoCAD is idle is the command's (a reactor at its end)
                _tail.Add(db);
            }
            catch { }
        }

        /// <summary>
        /// AutoCAD idle: the changes of a plugin since the last time are one edit; a command
        /// just ended is over.
        /// </summary>
        private static void Idle_()
        {
            try
            {
                _tail.Clear();
                if (_cmd.Count == 0) return;
                foreach (var kv in _cmd.Where(kv => kv.Value.Plugin).ToList()) Finish(kv.Key, kv.Value);
            }
            catch { }
        }

        /// <summary>
        /// A command ended, or the changes of a plugin: its edit and its objects added and
        /// erased, kept until the drawing is saved.
        /// </summary>
        private static void Finish(Database db, Track t)
        {
            _cmd.Remove(db);
            if (t.Skip || !t.Changed) return;
            var c = default(Counts);
            if (t.Plugin) c.PluginEdits = 1; else c.Edits = 1;
            c.Added = InLayouts(db, t.AddedIn);
            c.Erased = InLayouts(db, t.ErasedIn);
            Add(_unsaved, db, Today(), c);
        }

        /// <summary>
        /// How many of these objects were in a layout (model space, a paper space), not in the
        /// definition of a block: their block table records opened for reading, at the end
        /// (never in the handler of an object).
        /// </summary>
        private static double InLayouts(Database db, List<ObjectId> owners)
        {
            if (owners.Count == 0) return 0;
            int n = 0;
            try
            {
                var layout = new Dictionary<ObjectId, bool>();
                using (var tr = db.TransactionManager.StartOpenCloseTransaction())
                {
                    foreach (var id in owners)
                    {
                        if (!layout.TryGetValue(id, out bool on))
                        {
                            on = false;
                            try { on = !id.IsNull && tr.GetObject(id, OpenMode.ForRead, true) is BlockTableRecord btr && btr.IsLayout; } catch { }
                            layout[id] = on;
                        }

                        if (on) n++;
                    }
                }
            }
            catch { }
            return n;
        }

        /// <summary>
        /// The timer runs only while AutoCAD is idle: a command still counted as running in
        /// the current drawing then lost its end, ended here (no command or Lisp running):
        /// </summary>
        private static void Settle(Document doc)
        {
            if (doc == null) return;
            var db = doc.Database;
            if (!_cmd.TryGetValue(db, out var t) || t.Depth <= 0 || t.Plugin) return;
            try { if (Convert.ToInt32(AcApp.GetSystemVariable("CMDACTIVE"), CultureInfo.InvariantCulture) != 0) return; }
            catch { return; }
            t.Depth = 0;
            Finish(db, t);
        }

        private static void Watch(Database db, bool on)
        {
            db.ObjectAppended -= Appended;
            db.ObjectModified -= Modified;
            db.ObjectErased -= Erased;
            if (!on) return;
            db.ObjectAppended += Appended;
            db.ObjectModified += Modified;
            db.ObjectErased += Erased;
        }

        private static void Modified(object sender, ObjectEventArgs e) => Mark(sender as Database, e.DBObject, 0);

        private static void Appended(object sender, ObjectEventArgs e) => Mark(sender as Database, e.DBObject, 1);

        private static void Erased(object sender, ObjectErasedEventArgs e) => Mark(sender as Database, e.DBObject, e.Erased ? 2 : 0);

        /// <summary>
        /// An object of the drawing changed (a view or a viewport only is not a change): in the
        /// command running, else (the drawing open, no command just ended) by a plugin; an
        /// entity added or erased noted with the block it is in. Only look-ups: it runs for
        /// every object changed.
        /// </summary>
        private static void Mark(Database db, DBObject o, int how)
        {
            if (db == null || o is ViewportTableRecord || o is ViewTableRecord) return;
            if (!_cmd.TryGetValue(db, out var t))
            {
                if (!_ready.Contains(db) || _tail.Contains(db) || !_on) return;
                _cmd[db] = t = new Track { Depth = 1, Plugin = true };
            }

            if (t.Depth <= 0 || t.Skip) return;
            t.Changed = true;
            if (how == 0 || !(o is Entity en)) return;
            ObjectId owner = ObjectId.Null;
            try { owner = en.OwnerId; } catch { }
            (how == 1 ? t.AddedIn : t.ErasedIn).Add(owner);
        }

        /// <summary>
        /// Saved: what its changes counted is kept, under the name it is saved as (never the
        /// autosave or a copy of another kind):
        /// </summary>
        private static void Saved(object sender, DatabaseIOEventArgs e)
        {
            try
            {
                var db = sender as Database;
                if (db == null || !_unsaved.TryGetValue(db, out var days)) return;
                string ext = Path.GetExtension(e.FileName ?? "").ToLowerInvariant();
                if (ext != ".dwg" && ext != ".dwt" && ext != ".dxf") return;
                _unsaved.Remove(db);
                if (!Path.IsPathRooted(e.FileName)) return;
                string path = Path.GetFullPath(e.FileName);
                foreach (var kv in days)
                {
                    Add(_pending, (kv.Key, path), kv.Value);
                    _sessionSaved = _sessionSaved + new Counts { Edits = kv.Value.Edits, PluginEdits = kv.Value.PluginEdits, Added = kv.Value.Added, Erased = kv.Value.Erased };
                }

                Flush();
            }
            catch (System.Exception x) { _fail = "a save: " + x.Message; }
        }

        private static void Add<TKey>(Dictionary<TKey, Counts> d, TKey key, Counts c)
        {
            d.TryGetValue(key, out var had);
            d[key] = had + c;
        }

        private static void Add(Dictionary<Database, Dictionary<string, Counts>> d, Database db, string day, Counts c)
        {
            if (!d.TryGetValue(db, out var days)) d[db] = days = new Dictionary<string, Counts>();
            Add(days, day, c);
        }

        private static string Today() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>
        /// ---- the time ----
        /// </summary>
        private static void Tick()
        {
            try
            {
                int now = Environment.TickCount;
                int step = now - _last;
                _last = now;
                _on = On();
                _ticks++;
                if (!_on) { _offTicks++; Flush(); return; }
                if (step <= 0 || step > MaxStep) step = TickMs;
                double sec = step / 1000.0;
                Document doc = null;
                try { doc = AcApp.DocumentManager.MdiActiveDocument; } catch { }
                Settle(doc);
                if (doc != null) _ready.Add(doc.Database);
                if (StartPage.Showing())
                {
                    _startTicks++;
                }
                else if (doc == null)
                {
                    _noDocTicks++;
                }
                else if (!Foreground())
                {
                    _backTicks++;
                }
                else
                {
                    long idle = Idle();
                    if (idle >= IdleMs)
                    {
                        _idleTicks++;
                    }
                    else
                    {
                        bool active = idle < ActiveMs;

                        // a change not saved: its Editing times, kept at the save
                        int dbmod = 0;
                        try { dbmod = Convert.ToInt32(AcApp.GetSystemVariable("DBMOD"), CultureInfo.InvariantCulture); } catch { }
                        if ((dbmod & 1) != 0)
                        {
                            Add(_unsaved, doc.Database, Today(), new Counts { Editing = sec, ActiveEditing = active ? sec : 0 });
                            _sessionEditing += sec;
                            if (active) _sessionActiveEditing += sec;
                            _editTicks++;
                        }

                        string dwg = SavedPath(doc);
                        if (dwg == null)
                        {
                            _noDwgTicks++;
                        }
                        else
                        {
                            Add(_pending, (Today(), dwg), new Counts { Working = sec, Active = active ? sec : 0 });
                            _session += sec;
                            if (active) { _sessionActive += sec; _activeTicks++; }
                            _counted++;
                            _lastDrawing = dwg;
                        }
                    }
                }

                if (now - _lastFlush >= FlushMs) Flush();
            }
            catch (System.Exception e) { _fail = e.Message; }
        }

        /// <summary>
        /// The drawing saved in a folder; null for a drawing never saved:
        /// </summary>
        private static string SavedPath(Document doc)
        {
            string name = null;
            try { name = doc?.Name; } catch { }
            if (string.IsNullOrEmpty(name) || !Path.IsPathRooted(name)) return null;
            try { return Path.GetFullPath(name); } catch { return null; }
        }

        private static bool Foreground()
        {
            nint fg = GetForegroundWindow();
            if (fg == nint.Zero) return false;
            _ = GetWindowThreadProcessId(fg, out uint pid);
            return pid == (uint)Process.GetCurrentProcess().Id;
        }

        private static long Idle()
        {
            var li = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
            if (!GetLastInputInfo(ref li)) return 0;
            return (uint)Environment.TickCount - li.dwTime;
        }

        private static string N(double v) => ((long)v).ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// A row of the first version, which had no header ("2026-11-28;120;C:\\...dwg"):
        /// </summary>
        private static bool V1Row(string line) => line.Length > 11 && line[10] == ';' && char.IsDigit(line[0]);

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO li);

        [DllImport("user32.dll")]
        private static extern nint GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
    }

    /// <summary>
    /// A command running in a drawing, or the changes of a plugin until AutoCAD is idle: how
    /// deep (the command), and what it changed.
    /// </summary>
    internal sealed class Track
    {
        /// <summary>
        /// the layouts (or blocks) of the objects added and erased, told apart at the end:
        /// </summary>
        public readonly List<ObjectId> AddedIn = new List<ObjectId>();

        public int Depth;
        public bool Skip;
        public bool Plugin;
        public bool Changed;

        /// <summary>
        /// the layouts (or blocks) of the objects added and erased, told apart at the end:
        /// </summary>
        public readonly List<ObjectId> ErasedIn = new List<ObjectId>();
    }
}
