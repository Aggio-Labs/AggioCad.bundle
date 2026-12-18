// Recorder.cs - AggioCad.Ribbon: a recording in the background, for a bug that comes and goes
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
// Pst-DiagnosticsRecord (DIAG-RECORD) starts it, (Agl:RibbonRecord "Start"): while the user
// works, for minutes or hours, what AutoCAD and the plugin do is written to a text file of
// %TEMP%\AggioCad Diagnostics, a few lines at a time (nothing is lost if AutoCAD stops):
//   - once a minute, a summary: the drawing current, the time the plugin worked and its
//     longest steps, the Idle events of AutoCAD and the longest time without one, the times
//     AutoCAD did not answer (a thread of its own puts a call on its dispatcher every 50 ms,
//     as the test of Work.cs), the changes of the cursor, the commands run;
//   - at once, each time AutoCAD did not answer for 300 ms or more, with the command running
//     and the steps of the plugin in that time; the commands of 1 s or more; the drawings
//     opened, made current and closed (a time without Idle is only in the summary: AutoCAD
//     gives none while nothing happens, so it is no sign of a bug alone);
//   - each time the user clicks Bug now: a mark, with what the last 15 s were made of.
// While it records, a red badge stays over AutoCAD (top right, it can be dragged): REC, the
// time it has recorded, Bug now, Colours (a menu that turns each part of the colours off or on
// at once, to find the one that makes the bug, each change written in the file) and Stop. Stop (or DIAG-RECORD again) ends it, writes the
// summary of the whole recording and opens the file. AutoCAD closed ends it too. The file
// names the drawings by their file name only, never their folder (it may be sent in a public
// GitHub issue, as the reports of Agl-Diagnostics).
// The steps timed are those of this plugin (Work.cs) and of the plugins that publish theirs
// (Steps.cs, linked in each): Display colors, Scaled lineweights and the reactors of
// AggioCad.Windows. They are taken each second (Collect), named "<source>: <step>".

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Ribbon
{
    public static class Recorder
    {
        private const int Ping = 50;

        private const int Stall = 300;
        private const int SlowCommand = 1000;
        private const int Recent = 15000;
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        private static readonly List<string> Pending = new();
        private static readonly Dictionary<string, Agg> Minute = new(StringComparer.Ordinal);

        private static readonly Dictionary<string, Agg> Whole = new(StringComparer.Ordinal);
        private static readonly Queue<(long At, long Ticks, string Name)> Last = new();
        /// <summary>
        /// ---- the steps of the other plugins (Steps.cs): taken each second ----
        /// </summary>
        private static readonly List<(string Name, Func<bool, object> Take)> Sources = new();

        private static readonly ConcurrentQueue<(long At, long Ticks)> Stalls = new();
        /// <summary>
        /// ---- the drawings and the commands ----
        /// </summary>
        private static readonly HashSet<Document> Watched = new();

        private static readonly Dictionary<string, int> CommandNames = new(StringComparer.Ordinal);   // of the minute
        private static DateTime _began;

        private static DispatcherTimer _timer;
        private static int _seconds;
        private static long _lastIdle = -1;
        private static long _noIdleMinute;
        private static int _idlesMinute;
        private static long _offset;      // Stopwatch.GetTimestamp() - Now: their clock to this one
        /// <summary>
        /// ---- the stalls and the cursor, watched by threads of their own ----
        /// </summary>
        private static Dispatcher _ui;

        private static volatile bool _run;
        private static Thread _pinger;
        private static Thread _watcher;
        private static int _stallsMinute;
        private static int _cursorMinute;
        private static int _answers;
        private static long _stallMaxMinute;
        private static int _stallsWhole;
        private static int _cursorWhole;
        private static int _marks;
        private static long _stallMaxWhole;
        private static string _command;
        private static long _commandAt;
        private static int _commandsMinute;
        private static int _commandsWhole;
        public static bool On { get; private set; }
        public static string File { get; private set; }

        private static long Now => Clock.ElapsedTicks;

        public static void Step(string name, long ticks)
        {
            if (_ui != null && !_ui.CheckAccess()) return;
            long at = Now - ticks;
            Add(Minute, name, 1, ticks);
            Add(Whole, name, 1, ticks);
            Last.Enqueue((at, ticks, name));
            while (Last.Count > 0 && Last.Peek().At < Now - Ticks(Recent)) Last.Dequeue();
            if (name == "AutoCAD idle (events)")
            {
                long now = Now;
                if (_lastIdle >= 0)
                {
                    long gap = now - _lastIdle;
                    if (gap > _noIdleMinute) _noIdleMinute = gap;
                }

                _lastIdle = now;
                _idlesMinute++;
            }
        }

        public static string Begin()
        {
            if (On) return File;
            _ui = Dispatcher.CurrentDispatcher;
            string dir = Path.Combine(Path.GetTempPath(), "AggioCad Diagnostics");
            Directory.CreateDirectory(dir);
            _began = DateTime.Now;
            File = Path.Combine(dir, "Recording " + _began.ToString("yyyy-MM-dd HHmmss", CultureInfo.InvariantCulture) + ".txt");
            Minute.Clear(); Whole.Clear(); Last.Clear(); Pending.Clear(); CommandNames.Clear();
            while (Stalls.TryDequeue(out _)) { }
            _lastIdle = -1; _noIdleMinute = 0; _idlesMinute = 0; _seconds = 0;
            _stallsMinute = _cursorMinute = _answers = 0; _stallMaxMinute = 0;
            _stallsWhole = _cursorWhole = _marks = _commandsMinute = _commandsWhole = 0; _stallMaxWhole = 0;
            Connect();
            var v = AcApp.Version;
            System.IO.File.WriteAllLines(File, new[]
            {
                "AggioCad recording - started " + _began.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                "AutoCAD " + v.Major + "." + v.Minor + ", " + Docs() + " drawing(s) open, the current one " + NameOf(AcApp.DocumentManager.MdiActiveDocument),
                "Display " + (Env("DynalispDisplayOn") == "1" ? "on" : "off") + ", Interface " + (Env("DynalispInterface") ?? "-")
                    + ", File tabs " + (Env("DynalispFileTabColors") ?? "-") + ", parts of the plugin " + Work.PartsOff(),
                "Steps timed: ribbon" + string.Concat(Sources.Select(x => ", " + x.Name))
                    + (Sources.Count < 3 ? " (Display colors, Scaled lineweights or the reactors not loaded)" : "")
                    + "; a regeneration asked counts the objects it draws.",
                "Each minute: a summary. At once: AutoCAD not answering for " + Stall + " ms or more,",
                "the commands of " + (SlowCommand / 1000) + " s or more, the drawings opened and closed, and each Bug now you clicked.",
                "",
            });
            On = true;
            Collect(true);
            var dm = AcApp.DocumentManager;
            foreach (Document d in dm) Watch(d);
            dm.DocumentCreated += OnCreated;
            dm.DocumentBecameCurrent += OnCurrent;
            dm.DocumentToBeDestroyed += OnClosing;
            AcApp.BeginQuit += OnQuit;
            _run = true;
            _pinger = new Thread(Pinger) { IsBackground = true, Name = "AggioCad recording" };
            _pinger.Start();
            _watcher = new Thread(Watcher) { IsBackground = true, Name = "AggioCad recording cursor" };
            _watcher.Start();
            _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += OnSecond;
            _timer.Start();
            Badge.Show();
            return File;
        }

        /// <summary>
        /// The user felt the bug: a mark, and what the last 15 s were made of.
        /// </summary>
        public static void Mark()
        {
            if (!On) return;
            _marks++;
            Collect(true);
            Drain();
            long from = Now - Ticks(Recent);
            var steps = Last.Where(l => l.At >= from).GroupBy(l => l.Name)
                            .Select(g => (g.Key, Ms(g.Sum(x => x.Ticks)), g.Count())).OrderByDescending(x => x.Item2).ToList();
            Line("");
            Line("*** BUG NOW #" + _marks + " (marked by you) in " + NameOf(AcApp.DocumentManager.MdiActiveDocument) + ", " + Docs() + " drawing(s) open"
                 + (_command != null ? ", command " + _command : "") + ", parts of the plugin " + Work.PartsOff() + " ***");
            Line("    the last 15 s: " + _idlesMinute + " Idle this minute, the longest without " + Ms(_noIdleMinute) + " ms, cursor changed "
                 + _cursorMinute + " x this minute" + (CommandNames.Count > 0 ? ", commands this minute: " + Commands() : "")
                 + "; steps of AggioCad:");
            foreach (var (name, ms, n) in steps.Take(12)) Line("      " + (ms + " ms").PadLeft(8) + "  " + n.ToString(CultureInfo.InvariantCulture).PadLeft(6) + " x  " + name);
            if (steps.Count == 0) Line("      none");
            Line("");
            Flush();
            Badge.Marked();
        }

        /// <summary>
        /// A part of the colours turned off or on from the badge, while the bug shows or not:
        /// </summary>
        public static void Switch(string part, bool off, string label)
        {
            if (!On) return;
            string now = Work.Switch(part, off);
            Line("");
            Line(">>> you turned " + (off ? "OFF" : "ON") + ": " + part + " (" + label + "); parts of the plugin now " + now
                 + (_command != null ? ", during " + _command : ""));
            Line("");
            Flush();
        }

        public static string Stop(bool open)
        {
            if (!On) return null;
            On = false;
            _run = false;
            try { _timer?.Stop(); } catch { }
            _timer = null;
            Collect(false);
            Drain();
            Summary();
            var span = DateTime.Now - _began;
            long work = Whole.Values.Sum(a => a.Ticks);
            Line("");
            Line("Ended after " + span.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture) + ": " + _marks + " Bug now, AutoCAD not answering 100 ms+ " + _stallsWhole + " x"
                 + (_stallsWhole > 0 ? " (the longest " + Ms(_stallMaxWhole) + " ms)" : "") + ", cursor changed " + _cursorWhole + " x, "
                 + _commandsWhole + " command(s).");
            Line("AggioCad worked " + Ms(work) + " ms in all" + (work > 0 ? " (" + BySource(Whole) + ")" : "") + "; its steps, the longest first:");
            foreach (var kv in Whole.OrderByDescending(kv => kv.Value.Ticks).ThenByDescending(kv => kv.Value.Count).Take(25))
                Line("    " + (Ms(kv.Value.Ticks) + " ms").PadLeft(9) + "  " + kv.Value.Count.ToString(CultureInfo.InvariantCulture).PadLeft(8) + " x  " + kv.Key);
            Flush();
            var dm = AcApp.DocumentManager;
            try
            {
                dm.DocumentCreated -= OnCreated;
                dm.DocumentBecameCurrent -= OnCurrent;
                dm.DocumentToBeDestroyed -= OnClosing;
                AcApp.BeginQuit -= OnQuit;
            }
            catch { }
            foreach (var d in Watched.ToList()) Unwatch(d);
            Badge.Close();
            string file = File;
            File = null;
            if (open) try { Process.Start(new ProcessStartInfo(file) { UseShellExecute = true }); } catch { }
            return file;
        }

        private static long Ms(long ticks) => ticks * 1000 / Stopwatch.Frequency;

        private static long Ticks(int ms) => Stopwatch.Frequency * ms / 1000;

        private static void Add(Dictionary<string, Agg> d, string name, int count, long ticks)
        {
            if (!d.TryGetValue(name, out var a)) d[name] = a = new Agg();
            a.Count += count;
            a.Ticks += ticks;
        }

        private static void Connect()
        {
            Sources.Clear();
            _offset = Stopwatch.GetTimestamp() - Now;
            try
            {
                var d = AppDomain.CurrentDomain;
                foreach (var name in d.GetData("AggioCad.Work.Sources") as string[] ?? new string[0])
                    if (d.GetData("AggioCad.Work." + name) is Func<bool, object> take) Sources.Add((name, take));
            }
            catch { }
        }

        /// <summary>
        /// What they timed since the last time (on: they go on timing; off: they stop): the
        /// totals of each step, and their bursts of 5 ms or more for the stalls (During).
        /// </summary>
        private static void Collect(bool on)
        {
            foreach (var (_, take) in Sources)
            {
                try
                {
                    if (!(take(on) is object[] r) || r.Length < 6) continue;
                    var names = (string[])r[0];
                    var counts = (int[])r[1];
                    var ticks = (long[])r[2];
                    var starts = (long[])r[3];
                    var spans = (long[])r[4];
                    var steps = (int[])r[5];
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (counts[i] == 0) continue;
                        Add(Minute, names[i], counts[i], ticks[i]);
                        Add(Whole, names[i], counts[i], ticks[i]);
                    }

                    for (int i = 0; i < starts.Length; i++)
                        Last.Enqueue((starts[i] - _offset, spans[i], names[steps[i]]));
                }
                catch { }
            }

            while (Last.Count > 0 && Last.Peek().At < Now - Ticks(Recent)) Last.Dequeue();
        }

        /// <summary>
        /// The plugin a step is of: the source its name begins with, else this one (the ribbon).
        /// </summary>
        private static string SourceOf(string step)
        {
            foreach (var (name, _) in Sources)
                if (step.StartsWith(name + ":", StringComparison.Ordinal)) return name;
            return "ribbon";
        }

        /// <summary>
        /// The time of each plugin: "ribbon 120 ms, display colors 300 ms".
        /// </summary>
        private static string BySource(Dictionary<string, Agg> d) =>
            string.Join(", ", d.GroupBy(kv => SourceOf(kv.Key)).Select(g => (g.Key, Ticks: g.Sum(kv => kv.Value.Ticks)))
                               .Where(x => x.Ticks > 0).OrderByDescending(x => x.Ticks)
                               .Select(x => x.Key + " " + Ms(x.Ticks) + " ms"));

        /// <summary>
        /// The command running and the steps of the plugin of 5 ms or more between two times:
        /// </summary>
        private static string During(long from, long to)
        {
            var steps = Last.Where(l => l.At + l.Ticks >= from && l.At <= to && Ms(l.Ticks) >= 5)
                            .GroupBy(l => l.Name).Select(g => g.Key + " " + Ms(g.Sum(x => x.Ticks)) + " ms").ToList();
            return (_command != null ? ", during " + _command : "")
                 + "; steps of AggioCad in it: " + (steps.Count == 0 ? "none" : string.Join(", ", steps));
        }

        private static void Pinger()
        {
            while (_run)
            {
                long sent = Now;
                var done = new ManualResetEventSlim();
                try { _ui.BeginInvoke(DispatcherPriority.Send, new Action(() => done.Set())); }
                catch { break; }
                while (_run && !done.Wait(1000)) { }
                long waited = Now - sent;
                Interlocked.Increment(ref _answers);
                if (Ms(waited) >= 100) Stalls.Enqueue((sent, waited));
                Thread.Sleep(Ping);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorInfo(ref CURSORINFO pci);

        private static void Watcher()
        {
            nint last = nint.Zero;
            bool first = true;
            while (_run)
            {
                var ci = new CURSORINFO { cbSize = Marshal.SizeOf<CURSORINFO>() };
                if (GetCursorInfo(ref ci))
                {
                    nint now = (ci.flags & 1) == 0 ? nint.Zero : ci.hCursor;
                    if (!first && now != last) Interlocked.Increment(ref _cursorMinute);
                    last = now;
                    first = false;
                }

                Thread.Sleep(5);
            }
        }

        /// <summary>
        /// "LINE 3, QSAVE": the commands of the minute, the most run first.
        /// </summary>
        private static string Commands() =>
            string.Join(", ", CommandNames.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(12)
                                          .Select(kv => kv.Key + (kv.Value > 1 ? " " + kv.Value : "")));

        private static string NameOf(Document d)
        {
            try { return Path.GetFileName(d?.Name ?? "") is string n && n != "" ? n : "?"; }
            catch { return "?"; }
        }

        private static int Docs()
        {
            int n = 0;
            try { foreach (var _ in AcApp.DocumentManager) n++; } catch { }
            return n;
        }

        private static void OnCreated(object s, DocumentCollectionEventArgs e) { Watch(e.Document); Line("drawing opened: " + NameOf(e.Document) + " (" + Docs() + " open)"); }

        private static void OnCurrent(object s, DocumentCollectionEventArgs e) { Watch(e.Document); Line("drawing made current: " + NameOf(e.Document)); }

        private static void OnClosing(object s, DocumentCollectionEventArgs e) { Line("drawing closed: " + NameOf(e.Document)); Unwatch(e.Document); }

        private static void OnQuit(object s, EventArgs e) { try { Stop(false); } catch { } }

        private static void Watch(Document d)
        {
            if (d == null || !Watched.Add(d)) return;
            d.CommandWillStart += OnStart;
            d.CommandEnded += OnEnd;
            d.CommandCancelled += OnEnd;
            d.CommandFailed += OnEnd;
        }

        private static void Unwatch(Document d)
        {
            if (d == null || !Watched.Remove(d)) return;
            try
            {
                d.CommandWillStart -= OnStart;
                d.CommandEnded -= OnEnd;
                d.CommandCancelled -= OnEnd;
                d.CommandFailed -= OnEnd;
            }
            catch { }
        }

        private static void OnStart(object s, CommandEventArgs e)
        {
            _command = e.GlobalCommandName;
            _commandAt = Now;
            if (_command != null) CommandNames[_command] = CommandNames.TryGetValue(_command, out var n) ? n + 1 : 1;
            _commandsMinute++;
            _commandsWhole++;
        }

        private static void OnEnd(object s, CommandEventArgs e)
        {
            if (_command != null && Ms(Now - _commandAt) >= SlowCommand)
                Line("command " + e.GlobalCommandName + ": " + (Ms(Now - _commandAt) / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s");
            _command = null;
        }

        /// <summary>
        /// ---- the file ----
        /// </summary>
        private static void Line(string text) => Pending.Add(DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + text);

        private static void Flush()
        {
            if (File == null || Pending.Count == 0) return;
            try { System.IO.File.AppendAllLines(File, Pending); Pending.Clear(); }
            catch { if (Pending.Count > 5000) Pending.RemoveRange(0, Pending.Count - 5000); }
        }

        private static string Env(string name)
        {
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey;
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(root + @"\FixedProfile\General");
                return key?.GetValue(name) as string;
            }
            catch { return null; }
        }

        /// <summary>
        /// Each second: the stalls come in, the badge shows the time; each minute, a summary.
        /// </summary>
        private static void OnSecond(object s, EventArgs e)
        {
            _seconds++;
            Collect(true);
            Drain();
            Badge.Time(DateTime.Now - _began);
            if (_seconds % 60 == 0) Summary();
            Flush();
        }

        private static void Drain()
        {
            while (Guard.Stops.TryDequeue(out var g))
            {
                Line("the WPF queue of AutoCAD stopped for " + g.Ms + " ms (ribbon, palettes, tabs): "
                     + (g.Helped ? "started again by the guard (its message posted " + g.Posts + " x)" : g.Posts > 0 ? "the guard posted its message " + g.Posts + " x, it went on later" : "it went on by itself"));
            }

            while (Stalls.TryDequeue(out var st))
            {
                _stallsMinute++; _stallsWhole++;
                if (st.Ticks > _stallMaxMinute) _stallMaxMinute = st.Ticks;
                if (st.Ticks > _stallMaxWhole) _stallMaxWhole = st.Ticks;
                if (Ms(st.Ticks) >= Stall) Line("AutoCAD did not answer for " + Ms(st.Ticks) + " ms" + During(st.At, st.At + st.Ticks));
            }
        }

        private static void Summary()
        {
            int cursor = Interlocked.Exchange(ref _cursorMinute, 0);
            _cursorWhole += cursor;
            long work = Minute.Values.Sum(a => a.Ticks);
            var top = Minute.Where(kv => kv.Value.Ticks > 0).OrderByDescending(kv => kv.Value.Ticks).Take(3)
                            .Select(kv => kv.Key + " " + Ms(kv.Value.Ticks) + " ms").ToList();
            Line("[minute] " + NameOf(AcApp.DocumentManager.MdiActiveDocument) + " (" + Docs() + " open)"
                 + " | AggioCad " + Ms(work) + " ms" + (work > 0 ? " = " + BySource(Minute) : "")
                 + (top.Count > 0 ? " (longest: " + string.Join(", ", top) + ")" : "")
                 + " | " + _idlesMinute + " Idle, the longest without " + Ms(_noIdleMinute) + " ms"
                 + " | not answering 100 ms+ " + _stallsMinute + " x" + (_stallsMinute > 0 ? ", the longest " + Ms(_stallMaxMinute) + " ms" : "")
                 + " | cursor changed " + cursor + " x | " + _commandsMinute + " command(s)"
                 + (CommandNames.Count > 0 ? ": " + Commands() : ""));
            CommandNames.Clear();
            Minute.Clear();
            _idlesMinute = 0; _noIdleMinute = 0; _stallsMinute = 0; _stallMaxMinute = 0; _commandsMinute = 0;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CURSORINFO { public int cbSize;
public int flags; public nint hCursor; public int x;
public int y; }

        /// <summary>
        /// ---- the badge ----
        /// </summary>
        private static class Badge
        {
            private const string Xaml = @"<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Background='#C62828' CornerRadius='15' Padding='12,5,6,5' Cursor='SizeAll'>
  <Border.Resources>
    <Style TargetType='Button'>
      <Setter Property='Foreground' Value='White'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border x:Name='b' Background='#33FFFFFF' CornerRadius='10' Padding='10,3' Margin='6,0,0,0'>
              <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#66FFFFFF'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Border.Resources>
  <StackPanel Orientation='Horizontal' TextElement.FontFamily='Segoe UI' TextElement.FontSize='12' TextElement.Foreground='White'>
    <Ellipse Name='dot' Width='10' Height='10' Fill='White' VerticalAlignment='Center' Margin='0,0,8,0'/>
    <TextBlock Text='REC' FontWeight='Bold' VerticalAlignment='Center' Margin='0,0,8,0'/>
    <TextBlock Name='time' Text='0:00:00' VerticalAlignment='Center' Margin='0,0,4,0'/>
    <TextBlock Name='note' VerticalAlignment='Center' Margin='4,0,0,0'/>
    <Button Name='mark'/>
    <Button Name='parts'/>
    <Button Name='stop'/>
  </StackPanel>
</Border>";

            private const uint SWP_NOSIZE = 0x1;

            private const uint SWP_NOZORDER = 0x4;
            private const uint SWP_NOACTIVATE = 0x10;
            /// <summary>
            /// The parts of the colours, each turned off or on at once (Work.Switch, kept in
            /// DynalispRibbonOff for the next sessions too), each change written in the file:
            /// </summary>
            private static readonly (string Part, string En, string Fr)[] Colours =
            {
                ("cpp", "Lists, buttons and title bar", "Listes, boutons et barre de titre"),
                ("hosted", "File and layout tabs", "Onglets de fichiers et de présentations"),
                ("native", "Properties and native palettes", "Propriétés et palettes natives"),
                ("themes", "Ribbon and palettes", "Ruban et palettes"),
                ("web", "Start page", "Page Start"),
            };

            private static Window _w;
            private static TextBlock _time;
            private static TextBlock _note;

            private static DispatcherTimer _clear;

            private static bool French => (Env("DynalispLanguage") ?? (T.Lang == "fr" ? "French" : "English")) == "French";

            public static void Show()
            {
                try
                {
                    var root = (Border)XamlReader.Parse(Xaml);
                    _time = (TextBlock)root.FindName("time");
                    _note = (TextBlock)root.FindName("note");
                    var mark = (Button)root.FindName("mark");
                    var stop = (Button)root.FindName("stop");
                    var parts = (Button)root.FindName("parts");
                    parts.Content = S("Colours ▾", "Couleurs ▾");
                    parts.ToolTip = S("Turn a part of the colours off while the bug shows: if it stops, that part is the cause.",
                                      "Désactivez une partie des couleurs pendant que le bogue se produit : s'il cesse, c'est cette partie.");
                    parts.Click += (s, e) => { try { var m = Menu(); m.PlacementTarget = parts; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.IsOpen = true; } catch { } };
                    mark.Content = S("Bug now", "Bogue maintenant");
                    stop.Content = S("Stop", "Arrêter");
                    mark.Click += (s, e) => { try { Recorder.Mark(); } catch { } };
                    stop.Click += (s, e) => { try { Recorder.Stop(true); } catch { } };
                    root.ToolTip = S("AggioCad is recording what AutoCAD and AggioCad do, to find a bug that comes and goes. Click Bug now when you feel it. Stop (or DIAG-RECORD) ends the recording and opens its file.",
                                     "AggioCad enregistre ce que font AutoCAD et AggioCad, pour trouver un bogue intermittent. Cliquez Bogue maintenant quand vous le sentez. Arrêter (ou DIAG-RECORD) termine l'enregistrement et ouvre son fichier.");
                    var dot = (System.Windows.Shapes.Ellipse)root.FindName("dot");
                    dot.BeginAnimation(UIElement.OpacityProperty,
                        new DoubleAnimation(1, 0.2, TimeSpan.FromMilliseconds(700)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                    var w = new Window
                    {
                        WindowStyle = WindowStyle.None,
                        ResizeMode = ResizeMode.NoResize,
                        AllowsTransparency = true,
                        Background = System.Windows.Media.Brushes.Transparent,
                        ShowInTaskbar = false,
                        ShowActivated = false,
                        SizeToContent = SizeToContent.WidthAndHeight,
                        Title = "AggioCad recording",
                        Content = root,
                    };
                    root.MouseLeftButtonDown += (s, e) => { if (!(e.OriginalSource is DependencyObject o && Inside<Button>(o))) try { w.DragMove(); } catch { } };
                    nint main = AcApp.MainWindow.Handle;
                    _ = new WindowInteropHelper(w) { Owner = main };  // (sets the owner of w; the helper is not kept)
                    w.Loaded += (s, e) =>
                    {
                        // Top right of AutoCAD, under the title bar and the ribbon, in the pixels of its screen:
                        try
                        {
                            var hwnd = new WindowInteropHelper(w).Handle;
                            if (GetWindowRect(main, out var r) && GetWindowRect(hwnd, out var me))
                                SetWindowPos(hwnd, nint.Zero, r.Right - (me.Right - me.Left) - 60, r.Top + 190, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
                        }
                        catch { }
                    };
                    w.Show();
                    _w = w;
                }
                catch (System.Exception ex) { Host.Log("recording badge: " + ex.Message); }
            }

            public static void Time(TimeSpan t) { if (_time != null) _time.Text = t.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture); }

            public static void Marked()
            {
                if (_note == null) return;
                _note.Text = S("marked", "noté") + " ✓";
                _clear?.Stop();
                _clear = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                _clear.Tick += (s, e) => { _clear.Stop(); if (_note != null) _note.Text = ""; };
                _clear.Start();
            }

            public static void Close()
            {
                try { _w?.Close(); } catch { }
                _w = null; _time = null; _note = null;
            }

            private static string S(string en, string fr) => French ? fr : en;

            [DllImport("user32.dll")]
            private static extern bool GetWindowRect(nint hwnd, out Rect r);

            [DllImport("user32.dll")]
            private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);

            private static ContextMenu Menu()
            {
                var m = new ContextMenu();
                foreach (var (part, en, fr) in Colours)
                {
                    var it = new MenuItem { Header = S(en, fr), IsCheckable = true, IsChecked = !Work.IsOff(part), StaysOpenOnClick = false };
                    it.Click += (s, e) => Recorder.Switch(part, !it.IsChecked, S(en, fr));
                    m.Items.Add(it);
                }

                m.Items.Add(new Separator());
                var all = new MenuItem { Header = S("Turn them all back on", "Tout réactiver"), IsEnabled = Work.Colours.Any(Work.IsOff) };
                all.Click += (s, e) => Recorder.Switch("colours", false, S("all the colours", "toutes les couleurs"));
                m.Items.Add(all);
                return m;
            }

            private static bool Inside<TParent>(DependencyObject o) where TParent : DependencyObject
            {
                for (var n = o; n != null; n = n is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(n) ?? LogicalTreeHelper.GetParent(n) : LogicalTreeHelper.GetParent(n))
                    if (n is TParent) return true;
                return false;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct Rect { public int Left;
public int Top;
public int Right;
public int Bottom; }
        }

        /// <summary>
        /// ---- what the plugin did: each step (Work.Add calls Step while it records) ----
        /// </summary>
        private sealed class Agg { public int Count; public long Ticks; }
    }

    /// <summary>
    /// The Lisp function of the recording (see LangCommands: a static class cannot hold it).
    /// </summary>
    public class RecordCommands
    {
        /// <summary>
        /// (Agl:RibbonRecord "Start"): starts it, returns the file. (Agl:RibbonRecord "Stop"):
        /// ends it, returns the file (nil when none ran). (Agl:RibbonRecord "Mark"): a mark.
        /// (Agl:RibbonRecord): the file while it records, nil when it does not.
        /// </summary>
        [LispFunction("Agl:RibbonRecord")]
        public static object RibbonRecord(ResultBuffer args)
        {
            try
            {
                string which = args?.AsArray().Select(v => v.Value as string).FirstOrDefault(v => v != null);
                if (string.Equals(which, "Start", StringComparison.OrdinalIgnoreCase)) return Recorder.Begin();
                if (string.Equals(which, "Stop", StringComparison.OrdinalIgnoreCase)) return Recorder.Stop(false);
                if (string.Equals(which, "Mark", StringComparison.OrdinalIgnoreCase)) { Recorder.Mark(); return Recorder.File; }
                return Recorder.File;
            }
            catch (System.Exception ex) { return "error: " + ex.Message; }
        }
    }
}
