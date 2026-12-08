// Activity.cs - DynALisp.Windows: the active time of each drawing, and the pins of the Start page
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
// Active time (Overrides of Dyl-Settings, under Start page: the DynalispActivity user setting,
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
//     only, an undo, a redo or a save are not counted), kept only at the save like Editing;
//     the edits saved this session (since AutoCAD started) are counted too.
// A timer of 5 s adds the time since its last tick (at most a minute: AutoCAD busy or asleep
// is not counted twice); the time is written every 2 minutes, when a drawing is saved or
// closes and when AutoCAD quits. The objects changed are watched only while a command runs.
//
// The time is kept on this computer only, in the User folder of DynALisp (never a report):
// User\Start\Activity\<yyyy-MM>.csv, a row per day and drawing,
// "Date;Working;Active;Editing;ActiveEditing;Edits;Drawing" (the seconds, then the edits; a file of the
// first version, "Date;Seconds;Drawing", is read as Working only and written in the new form
// at its next write). Two AutoCAD open write the same month: the file is read again under a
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
using DynALisp.Shared;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: CommandClass(typeof(DynALisp.Windows.ActivityLisp))]

namespace DynALisp.Windows
{
    // What a day and a drawing count: the seconds of each time, the edits.
    struct Counts
    {
        public double Working, Active, Editing, ActiveEditing, Edits;
        public bool Any => Working > 0 || Active > 0 || Editing > 0 || ActiveEditing > 0 || Edits > 0;
        public static Counts operator +(Counts a, Counts b) => new Counts
        {
            Working = a.Working + b.Working, Active = a.Active + b.Active, Editing = a.Editing + b.Editing,
            ActiveEditing = a.ActiveEditing + b.ActiveEditing, Edits = a.Edits + b.Edits,
        };
        public static Counts operator -(Counts a, Counts b) => a + new Counts
        {
            Working = -b.Working, Active = -b.Active, Editing = -b.Editing, ActiveEditing = -b.ActiveEditing, Edits = -b.Edits,
        };
        // the whole seconds and edits, the fractions left for later:
        public Counts Whole => new Counts
        {
            Working = Math.Floor(Working), Active = Math.Floor(Active), Editing = Math.Floor(Editing),
            ActiveEditing = Math.Floor(ActiveEditing), Edits = Math.Floor(Edits),
        };
        public bool AnyWhole => Working >= 1 || Active >= 1 || Editing >= 1 || ActiveEditing >= 1 || Edits >= 1;
        public bool Spent => Working < 0.001 && Active < 0.001 && Editing < 0.001 && ActiveEditing < 0.001 && Edits < 0.001;
    }

    static class Activity
    {
        internal const string Setting = "DynalispActivity";
        const int TickMs = 5000, MaxStep = 60000, IdleMs = 300000, ActiveMs = 15000, FlushMs = 120000;
        const string Header = "Date;Working;Active;Editing;ActiveEditing;Edits;Drawing";
        public const int MaxPins = 6;
        static readonly Encoding Utf8 = new UTF8Encoding(false);

        static DispatcherTimer _timer;
        static int _last = Environment.TickCount, _lastFlush = Environment.TickCount;
        static bool _on;
        static string _fail, _lastDrawing;
        static DateTime _lastWrite;
        static double _session, _sessionActive, _sessionEditing, _sessionActiveEditing;
        static int _sessionEdits;
        // The ticks of this session, counted or not and why (for (Dyl:Activity): the time
        // counted nowhere tells which test held it back):
        static int _ticks, _counted, _activeTicks, _editTicks, _offTicks, _startTicks, _noDocTicks, _noDwgTicks, _backTicks, _idleTicks;
        // What is not written yet, by day and drawing:
        static readonly Dictionary<(string Day, string Path), Counts> _pending = new Dictionary<(string, string), Counts>();
        // What a drawing changed and not saved yet counts (Editing, Edits), by day, kept until
        // it is saved (its name then known: a drawing never saved too):
        static readonly Dictionary<Database, Dictionary<string, Counts>> _unsaved = new Dictionary<Database, Dictionary<string, Counts>>();
        // The command running in a drawing (Lisp commands too): how deep, and whether an object
        // was changed in it:
        static readonly Dictionary<Document, (int Depth, bool Changed)> _cmd = new Dictionary<Document, (int, bool)>();
        static readonly HashSet<Document> _hooked = new HashSet<Document>();
        static readonly HashSet<string> NotEdits = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "UNDO", "U", "REDO", "MREDO", "OOPS", "QSAVE", "SAVE", "SAVEAS", "SAVEALL", "CLOSE", "CLOSEALL", "QUIT", "EXIT",
            "WBLOCK", "EXPORT", "PLOT", "PUBLISH", "REGEN", "REGENALL",
        };

        internal static string Folder => Path.Combine(StartPage.Root(), "User", "Start");
        static string Dir => Path.Combine(Folder, "Activity");
        static string PinFile => Path.Combine(Folder, "Pinned.txt");

        public static void Init()
        {
            try
            {
                _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(TickMs) };
                _timer.Tick += (a, b) => Tick();
                _timer.Start();
                var dm = AcApp.DocumentManager;
                dm.DocumentCreated += (a, b) => Hook(b.Document);
                dm.DocumentToBeDestroyed += (a, b) => { Unhook(b.Document); Flush(); };
                foreach (Document d in dm) Hook(d);
                AcApp.BeginQuit += (a, b) => Flush();
            }
            catch (System.Exception e) { _fail = e.Message; }
        }

        internal static bool On() => StartPage.Env(Setting) == "1" && StartPage.Env("DynalispStartPage") == "1";

        // ---- the edits and the saves of each drawing ----

        static void Hook(Document doc)
        {
            try
            {
                if (doc == null || !_hooked.Add(doc)) return;
                doc.CommandWillStart += (a, e) => CmdStart(doc, e.GlobalCommandName);
                doc.CommandEnded += (a, e) => CmdEnd(doc, e.GlobalCommandName, true);
                doc.CommandCancelled += (a, e) => CmdEnd(doc, e.GlobalCommandName, true);
                doc.CommandFailed += (a, e) => CmdEnd(doc, e.GlobalCommandName, true);
                doc.LispWillStart += (a, e) => CmdStart(doc, LispName(e.FirstLine));
                doc.LispEnded += (a, e) => CmdEnd(doc, null, true);
                doc.LispCancelled += (a, e) => CmdEnd(doc, null, true);
                doc.Database.SaveComplete += Saved;
            }
            catch (System.Exception e) { _fail = "watching a drawing: " + e.Message; }
        }

        static void Unhook(Document doc)
        {
            try
            {
                if (doc == null) return;
                if (_cmd.ContainsKey(doc)) Watch(doc, false);
                _cmd.Remove(doc);
                _skip.Remove(doc);
                _hooked.Remove(doc);
                // closed without saving: what its changes counted is dropped
                _unsaved.Remove(doc.Database);
                doc.Database.SaveComplete -= Saved;
            }
            catch { }
        }

        // The command of a Lisp expression ("(C:QSAVE)": QSAVE, redefined by Command Optimizer):
        static string LispName(string first)
        {
            string f = (first ?? "").Trim().TrimStart('(').Trim();
            if (f.StartsWith("C:", StringComparison.OrdinalIgnoreCase)) f = f.Substring(2);
            int end = f.IndexOfAny(new[] { ')', ' ' });
            return end < 0 ? f : f.Substring(0, end);
        }

        // The objects changed are watched only while a command runs (the outer one, the
        // commands it runs counted with it; a count left above 0 by an end lost is ended by
        // the timer, AutoCAD idle with no command running: Settle):
        static void CmdStart(Document doc, string name)
        {
            try
            {
                if (!On()) return;
                _cmd.TryGetValue(doc, out var c);
                if (c.Depth <= 0) c = (0, false);
                if (c.Depth == 0)
                {
                    if (NotEdits.Contains(name)) { _cmd[doc] = (1, false); _skip.Add(doc); return; }
                    _skip.Remove(doc);
                    Watch(doc, true);
                }
                _cmd[doc] = (c.Depth + 1, c.Changed);
            }
            catch { }
        }

        static readonly HashSet<Document> _skip = new HashSet<Document>();

        static void CmdEnd(Document doc, string name, bool _)
        {
            try
            {
                if (!_cmd.TryGetValue(doc, out var c) || c.Depth <= 0) return;
                c.Depth--;
                _cmd[doc] = c;
                if (c.Depth > 0) return;
                _cmd.Remove(doc);
                if (_skip.Remove(doc)) return;
                Watch(doc, false);
                if (!c.Changed) return;
                Add(_unsaved, doc.Database, Today(), new Counts { Edits = 1 });
            }
            catch { }
        }

        // The timer runs only while AutoCAD is idle: a command still counted as running in
        // the current drawing then lost its end, ended here (no command or Lisp running):
        static void Settle(Document doc)
        {
            if (doc == null || !_cmd.TryGetValue(doc, out var c) || c.Depth <= 0) return;
            int active = 0;
            try { active = Convert.ToInt32(AcApp.GetSystemVariable("CMDACTIVE")); } catch { return; }
            if (active != 0) return;
            _cmd[doc] = (1, c.Changed);
            CmdEnd(doc, null, false);
        }

        static void Watch(Document doc, bool on)
        {
            var db = doc.Database;
            db.ObjectAppended -= Changed;
            db.ObjectModified -= Changed;
            db.ObjectErased -= Erased;
            if (!on) return;
            db.ObjectAppended += Changed;
            db.ObjectModified += Changed;
            db.ObjectErased += Erased;
        }

        static void Changed(object sender, ObjectEventArgs e) => Mark(sender as Database, e.DBObject);
        static void Erased(object sender, ObjectErasedEventArgs e) => Mark(sender as Database, e.DBObject);

        // An object of the drawing changed in the command (a view or a viewport only is not
        // a change):
        static void Mark(Database db, DBObject o)
        {
            if (db == null || o is ViewportTableRecord || o is ViewTableRecord) return;
            Document doc = null;
            foreach (var kv in _cmd)
                if (kv.Key.Database == db && kv.Value.Depth > 0 && !kv.Value.Changed) { doc = kv.Key; break; }
            if (doc != null) _cmd[doc] = (_cmd[doc].Depth, true);
        }

        // Saved: what its changes counted is kept, under the name it is saved as (never the
        // autosave or a copy of another kind):
        static void Saved(object sender, DatabaseIOEventArgs e)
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
                foreach (var kv in days) { Add(_pending, (kv.Key, path), kv.Value); _sessionEdits += (int)kv.Value.Edits; }
                Flush();
            }
            catch (System.Exception x) { _fail = "a save: " + x.Message; }
        }

        static void Add<TKey>(Dictionary<TKey, Counts> d, TKey key, Counts c)
        {
            d.TryGetValue(key, out var had);
            d[key] = had + c;
        }

        static void Add(Dictionary<Database, Dictionary<string, Counts>> d, Database db, string day, Counts c)
        {
            if (!d.TryGetValue(db, out var days)) d[db] = days = new Dictionary<string, Counts>();
            Add(days, day, c);
        }

        static string Today() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // ---- the time ----

        static void Tick()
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
                if (StartPage.Showing()) _startTicks++;
                else if (doc == null) _noDocTicks++;
                else if (!Foreground()) _backTicks++;
                else
                {
                    long idle = Idle();
                    if (idle >= IdleMs) _idleTicks++;
                    else
                    {
                        bool active = idle < ActiveMs;
                        // a change not saved: its Editing times, kept at the save
                        int dbmod = 0;
                        try { dbmod = Convert.ToInt32(AcApp.GetSystemVariable("DBMOD")); } catch { }
                        if ((dbmod & 1) != 0)
                        {
                            Add(_unsaved, doc.Database, Today(), new Counts { Editing = sec, ActiveEditing = active ? sec : 0 });
                            _sessionEditing += sec;
                            if (active) _sessionActiveEditing += sec;
                            _editTicks++;
                        }
                        string dwg = SavedPath(doc);
                        if (dwg == null) _noDwgTicks++;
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

        // The drawing saved in a folder; null for a drawing never saved:
        static string SavedPath(Document doc)
        {
            string name = null;
            try { name = doc?.Name; } catch { }
            if (string.IsNullOrEmpty(name) || !Path.IsPathRooted(name)) return null;
            try { return Path.GetFullPath(name); } catch { return null; }
        }

        static bool Foreground()
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            GetWindowThreadProcessId(fg, out uint pid);
            return pid == (uint)Process.GetCurrentProcess().Id;
        }

        static long Idle()
        {
            var li = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO)) };
            if (!GetLastInputInfo(ref li)) return 0;
            return (uint)Environment.TickCount - li.dwTime;
        }

        // The whole seconds (and the edits) counted written to their month, added to what the
        // file has (read again under its lock: another AutoCAD may have written it); the
        // fractions kept:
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
                        if (!V1Row(KeptFile.Head(text))) KeptFile.Check(file, text, Header, "Date;Seconds;Drawing");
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
                            sb.Append(r.Key.Day).Append(';').Append(N(r.Value.Working)).Append(';').Append(N(r.Value.Active)).Append(';')
                              .Append(N(r.Value.Editing)).Append(';').Append(N(r.Value.ActiveEditing)).Append(';').Append(N(r.Value.Edits)).Append(';')
                              .Append(r.Key.Path).Append("\r\n");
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

        static string N(double v) => ((long)v).ToString(CultureInfo.InvariantCulture);

        // A row of the first version, which had no header ("2026-11-28;120;C:\\...dwg"):
        static bool V1Row(string line) => line.Length > 11 && line[10] == ';' && char.IsDigit(line[0]);

        // The file opened alone (another AutoCAD writing it: tried again for 2 s):
        internal static FileStream Lock(string file)
        {
            for (int i = 0; ; i++)
            {
                try { return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
                catch (IOException) when (i < 40) { Thread.Sleep(50); }
            }
        }

        // The rows of a month: "Date;Working;Active;Editing;ActiveEditing;Edits;Drawing", or of the first
        // version (its header "Date;Seconds;Drawing", or none): "Date;Seconds;Drawing", its
        // seconds Working time:
        internal static Dictionary<(string Day, string Path), Counts> Parse(string text)
        {
            var rows = new Dictionary<(string, string), Counts>();
            var lines = text.Split('\n');
            bool v2 = lines.Length > 0 && lines[0].TrimEnd('\r').StartsWith("Date;Working;", StringComparison.Ordinal);
            int fields = v2 ? 6 : 2;
            foreach (var line in lines)
            {
                var l = line.TrimEnd('\r');
                if (l.Length < 11 || l[10] != ';') continue;
                // the numbers after the date, then the drawing (a path may hold a ;):
                var num = new double[fields - 1];
                int at = 11;
                bool ok = true;
                for (int i = 0; i < fields - 1 && ok; i++)
                {
                    int semi = l.IndexOf(';', at);
                    if (semi < 0) { ok = false; break; }
                    ok = long.TryParse(l.Substring(at, semi - at), NumberStyles.Integer, CultureInfo.InvariantCulture, out long n);
                    num[i] = n;
                    at = semi + 1;
                }
                if (!ok || at >= l.Length) continue;
                var c = v2 ? new Counts { Working = num[0], Active = num[1], Editing = num[2], ActiveEditing = num[3], Edits = num[4] } : new Counts { Working = num[0] };
                var key = (l.Substring(0, 10), l.Substring(at));
                rows.TryGetValue(key, out var had);
                rows[key] = had + c;
            }
            return rows;
        }

        // ---- read for the Start page ----

        static readonly Dictionary<string, (DateTime Time, long Size, Dictionary<(string Day, string Path), Counts> Rows)> _cache =
            new Dictionary<string, (DateTime, long, Dictionary<(string, string), Counts>)>(StringComparer.OrdinalIgnoreCase);

        // Every row kept (the months written, and what this session counted not written yet),
        // as the graph of the Start page takes them: date, Working seconds, drawing, Active
        // seconds, Editing seconds, Active editing seconds, edits. Safe on another thread only for the files: what is
        // not written is read by the caller first (Pending).
        internal static List<string[]> Rows(Dictionary<(string Day, string Path), Counts> pending)
        {
            var all = new Dictionary<(string, string), Counts>();
            if (Directory.Exists(Dir))
                foreach (var file in Directory.GetFiles(Dir, "????-??.csv"))
                {
                    try
                    {
                        var fi = new FileInfo(file);
                        Dictionary<(string, string), Counts> rows;
                        lock (_cache)
                        {
                            if (_cache.TryGetValue(file, out var c) && c.Time == fi.LastWriteTimeUtc && c.Size == fi.Length) rows = c.Rows;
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
            foreach (var kv in pending) Add(all, kv.Key, kv.Value);
            return all.Where(kv => kv.Value.Any)
                      .Select(kv => new[] { kv.Key.Item1, N(kv.Value.Working), kv.Key.Item2, N(kv.Value.Active), N(kv.Value.Editing), N(kv.Value.ActiveEditing), N(kv.Value.Edits) })
                      .ToList();
        }

        internal static Dictionary<(string Day, string Path), Counts> Pending() => new Dictionary<(string, string), Counts>(_pending);

        // The edits saved this session (since AutoCAD started):
        internal static int SessionEdits => _sessionEdits;

        // ---- the pins ----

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

        // A path pinned (last), or unpinned; false when 6 are pinned already:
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

        // ---- for (Dyl:Activity) ----

        internal static List<string> Report()
        {
            var r = new List<string>
            {
                "setting: " + (StartPage.Env(Setting) == "1" ? "on" : "off") + (StartPage.Env(Setting) == "1" && StartPage.Env("DynalispStartPage") != "1" ? " (not counted: the Start page is off)" : ""),
                "timer: " + (_timer != null && _timer.IsEnabled ? "running" : "not running"),
                "this session: working " + Dur(_session) + ", active " + Dur(_sessionActive) + ", editing " + Dur(_sessionEditing) + ", active editing " + Dur(_sessionActiveEditing) + ", "
                    + _sessionEdits + (_sessionEdits == 1 ? " edit saved" : " edits saved") + (_lastDrawing != null ? ", last drawing " + Path.GetFileName(_lastDrawing) : ""),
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

        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO li);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    }

    public class ActivityLisp
    {
        // (Dyl:Activity): what Active time does, a line each (Dyl-Diagnostics, Interface; no
        // path of the user in it); (Dyl:Activity "Apply"): the time counted written now (the
        // setting saved in Dyl-Settings).
        [LispFunction("Dyl:Activity")]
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
}
