// Guard.cs - AggioCad.Ribbon: the queue of the WPF dispatcher of AutoCAD started again when it stops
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
// Samuel's recording of 2026-12-01 caught a freeze of 188 s in the second drawing: the WPF
// dispatcher of AutoCAD ran no call for 188 s while AutoCAD itself went on (120,000 Idle events,
// keys typed on the command line, a click on the badge of the recording), with no step of the
// plugin in it. The ribbon, the palettes, the file tabs and the drawing views drawn through WPF
// stop then. That is the dispatcher waiting for its "DispatcherProcessQueue" message, posted
// once for all the calls waiting and never posted again until it comes: a message loop that
// takes messages off the queue without dispatching them (a PeekMessage with PM_REMOVE in a
// modal loop of a command: TEXTEDIT and DIM ran just before) takes it with it. AutoCAD alone
// rarely has a call waiting in WPF; the timers of the colours of DynALisp nearly always do, so
// the message is nearly always in the queue when it is taken.
//
// A thread of its own puts a call on the dispatcher once a second. Not run 2 s later, the
// message is posted again, every 2 s while the call waits (posted to the message-only window
// of the dispatcher, as WPF itself does): an extra one does nothing when the queue is empty.
// Each stop is kept, with whether the message posted again ended it, for the recording of
// Pst-DiagnosticsRecord and the Interface section of Agl-Diagnostics ((Agl:RibbonWork "Guard")).
// (Agl:RibbonWork "Off" "guard") stops it.

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace AggioCad.Ribbon
{
    public static class Guard
    {
        /// <summary>
        /// The stops seen, for the recording (it takes them) and the counts, for the report:
        /// </summary>
        public static readonly ConcurrentQueue<(long Ms, int Posts, bool Helped)> Stops = new();

        private const int Every = 1000;

        private const int Late = 2000;
        private const int Again = 2000;
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        private static Dispatcher _ui;

        private static nint _hwnd;
        private static int _msg;
        private static Thread _thread;
        private static volatile bool _run;
        private static string _fail;
        private static int _stops;
        private static int _helped;
        private static int _posts;
        private static long _longest;

        public static void Start()
        {
            if (Work.IsOff("guard") || (_thread != null && _run)) return;

            // Stopped a moment ago and still asleep: it goes on.
            if (_thread != null && _thread.IsAlive) { _run = true; return; }
            try
            {
                _ui = Dispatcher.CurrentDispatcher;
                _msg = RegisterWindowMessage("DispatcherProcessQueue");

                // The message-only window of the dispatcher (MessageOnlyHwndWrapper, private):
                var w = typeof(Dispatcher).GetField("_window", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(_ui);
                if (w?.GetType().GetProperty("Handle", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(w) is nint h)
                    _hwnd = h;
                if (_hwnd == nint.Zero || _msg == 0) { _fail = "the window of the dispatcher was not found"; return; }
            }
            catch (System.Exception ex) { _fail = ex.Message; return; }
            _run = true;
            _thread = new Thread(Run) { IsBackground = true, Name = "AggioCad guard of the WPF queue" };
            _thread.Start();
        }

        public static void Stop()
        {
            _run = false;
        }

        public static string Status()
        {
            if (Work.IsOff("guard")) return "guard of the WPF queue off (DynalispRibbonOff)";
            if (_fail != null) return "guard of the WPF queue: " + _fail;
            if (_thread == null) return "guard of the WPF queue not started";
            return "guard of the WPF queue: " + (_stops == 0 ? "no stop of 2 s or more"
                : _stops + " stop(s) of 2 s or more, the longest " + (_longest / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " s, "
                  + _helped + " ended by its message posted again (" + _posts + " posted)");
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string name);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(nint hwnd, int msg, nint w, nint l);

        private static long Ms(long ticks) => ticks * 1000 / Stopwatch.Frequency;

        private static void Run()
        {
            while (_run)
            {
                long sent = Clock.ElapsedTicks, ran = 0, posted = 0;
                var done = new ManualResetEventSlim();
                try { _ui.BeginInvoke(DispatcherPriority.Send, new Action(() => { ran = Clock.ElapsedTicks; done.Set(); })); }
                catch { break; }
                int posts = 0;
                bool late = !done.Wait(Late);
                while (_run && !done.IsSet)
                {
                    // Not run: the message of the queue posted again.
                    posted = Clock.ElapsedTicks;
                    PostMessage(_hwnd, _msg, nint.Zero, nint.Zero);
                    posts++;
                    Interlocked.Increment(ref _posts);
                    done.Wait(Again);
                }

                if (late && done.IsSet)
                {
                    long ms = Ms(ran - sent);

                    // Run within 300 ms of a message posted again: that message ended it.
                    bool helped = posts > 0 && Ms(ran - posted) < 300;
                    Interlocked.Increment(ref _stops);
                    if (helped) Interlocked.Increment(ref _helped);
                    if (ms > Interlocked.Read(ref _longest)) Interlocked.Exchange(ref _longest, ms);
                    if (Stops.Count < 1000) Stops.Enqueue((ms, posts, helped));
                }

                Thread.Sleep(Every);
            }
        }
    }
}
