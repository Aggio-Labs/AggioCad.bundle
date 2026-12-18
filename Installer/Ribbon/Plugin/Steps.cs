// Steps.cs - the steps of a plugin timed for the recording of AggioCad.Ribbon (DIAG-RECORD)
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
// One file, compiled into each plugin that the recording times (linked by its .csproj:
// AggioCad.DisplayColors.dll, AggioCad.Lineweights.dll, AggioCad.Windows.dll for the reactors),
// so none of them needs another DLL. A plugin names its steps (Steps.Name) and times each
// (Steps.Begin / Steps.End); nothing is timed while no recording runs (a flag read, nothing
// more). The plugins and the recorder share only types of .NET: each plugin publishes, as
// it loads, a Func<bool, object> under the data of the AppDomain "AggioCad.Work.<source>"
// and adds <source> to the string[] "AggioCad.Work.Sources". The recorder (Recorder.cs)
// calls it with true to start timing and to take what was timed since (then every second),
// and with false to stop. What it gives: object[] { string[] names, int[] counts, long[]
// ticks, long[] burst starts, long[] burst ticks, int[] burst steps }; the ticks are those
// of Stopwatch.GetTimestamp, the same clock for every DLL.
//
// A burst: the calls of a step that follow each other with less than 2 ms between them
// (the thousands of objects of one regeneration), kept when they add up to 5 ms or more,
// so the recording can say which step ran while AutoCAD did not answer. A step timed inside
// another one of the same plugin is counted, its time left to the outer one (an object
// drawn during a regeneration the plugin asked for).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace AggioCad.Diagnostics
{
    internal static class Steps
    {
        private const string Prefix = "AggioCad.Work.";
        private const int BurstsMax = 20000;

        private static readonly List<Step> All = new List<Step>();
        private static readonly List<long[]> Bursts = new List<long[]>();
        private static readonly object Lock = new object();
        private static readonly long Gap = Stopwatch.Frequency * 2 / 1000;
        private static readonly long Long = Stopwatch.Frequency * 5 / 1000;
        private static volatile bool _on;

        [ThreadStatic]
        private static int _depth;

        /// <summary>
        /// A step, its name as the recording shows it ("display colors: colours given"):
        /// </summary>
        public static int Name(string name)
        {
            lock (Lock)
            {
                All.Add(new Step { Name = name });
                return All.Count - 1;
            }
        }

        /// <summary>
        /// The plugin offers its steps to the recording (once, as it loads):
        /// </summary>
        public static void Publish(string source)
        {
            try
            {
                var d = AppDomain.CurrentDomain;
                d.SetData(Prefix + source, (Func<bool, object>)Take);
                var had = d.GetData(Prefix + "Sources") as string[] ?? new string[0];
                if (!had.Contains(source)) d.SetData(Prefix + "Sources", had.Concat(new[] { source }).ToArray());
            }
            catch { }
        }

        /// <summary>
        /// The start of a step: 0 when nothing is timed, -1 inside another step.
        /// </summary>
        public static long Begin()
        {
            if (!_on) return 0;
            if (_depth++ > 0) return -1;
            return Stopwatch.GetTimestamp();
        }

        public static void End(int step, long t0)
        {
            if (t0 == 0) return;
            _depth--;
            long t1 = t0 > 0 ? Stopwatch.GetTimestamp() : 0;
            lock (Lock)
            {
                var s = All[step];
                s.Count++;
                if (t0 < 0) return;
                s.Ticks += t1 - t0;
                if (s.Burst > 0 && t0 - s.End > Gap) Close(step, s);
                if (s.Burst == 0) s.Start = t0;
                s.Burst += t1 - t0;
                s.End = t1;
            }
        }

        /// <summary>
        /// A step of one time (a regeneration asked, a command ended):
        /// </summary>
        public static void Time(int step, Action a)
        {
            long t0 = Begin();
            try { a(); }
            finally { End(step, t0); }
        }

        private static void Close(int i, Step s)
        {
            if (s.Burst >= Long && Bursts.Count < BurstsMax) Bursts.Add(new[] { s.Start, s.Burst, i });
            s.Burst = 0;
        }

        /// <summary>
        /// For the recorder: on (true) or off (false), and what was timed since the last call.
        /// </summary>
        private static object Take(bool on)
        {
            lock (Lock)
            {
                if (on && !_on) foreach (var s in All) { s.Count = 0; s.Ticks = 0; s.Burst = 0; }
                if (on && !_on) Bursts.Clear();

                // A burst going on is closed too (split), so a stall just ended finds it:
                for (int i = 0; i < All.Count; i++)
                    if (All[i].Burst > 0) Close(i, All[i]);
                var res = new object[]
                {
                    All.Select(s => s.Name).ToArray(),
                    All.Select(s => s.Count).ToArray(),
                    All.Select(s => s.Ticks).ToArray(),
                    Bursts.Select(b => b[0]).ToArray(),
                    Bursts.Select(b => b[1]).ToArray(),
                    Bursts.Select(b => (int)b[2]).ToArray(),
                };
                foreach (var s in All) { s.Count = 0; s.Ticks = 0; }
                Bursts.Clear();
                _on = on;
                return res;
            }
        }

        private sealed class Step
        {
            public string Name;
            public int Count;
            public long Ticks;
            public long Start;
            public long End;
            public long Burst;   // the burst going on
        }
    }
}
