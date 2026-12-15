// Developer.cs - the AggioDevs tab of the ribbon, shown only in the Developer mode of AggioCad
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
// The AggioDevs tab (Contents\Resources\AggioDevs.cuix, written by Installer\Ribbon\BuildRibbon.py
// from Installer\Ribbon\AggioDevs\Ribbon.csv: the tools of the developers of AggioCad) is loaded
// with the bundle, as every tab (PackageContents.xml), and hidden here while the Developer mode
// of Agl-Settings is off (DynalispDeveloper, a setting of the registry: the same on every branch of
// a git clone). The plugin reads it itself when it starts, and the Lisp gives it again when the
// mode is turned on or off ((Agl:RibbonDeveloper "1"), Agl:DeveloperSet of AggioCad.mnl). As
// every change of the ribbon, the tab is shown or hidden only when AutoCAD is idle with no command
// running (Host.OnIdle), and again when AutoCAD makes the ribbon again (workspace or menus loaded):
// a tab the user showed by hand (Show Tabs) is hidden again then. The tab is never removed: a tab
// hidden keeps its place, shown again where AutoCAD put it.

using System;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Windows;

namespace AggioCad.Ribbon
{
    public static class Developer
    {
        /// <summary>
        /// The tab of AggioDevs.cuix (its menu group AGGIODEVS):
        /// </summary>
        private const string TabId = "RBN_AGGIODEVS_TAB";
        private const string Title = "AggioDevs";

        private static bool _due = true;
        private static int _next = Environment.TickCount;
        private static string _done = "not applied yet";

        public static bool On { get; private set; }

        public static void Start()
        {
            On = Env("DynalispDeveloper") == "1";
            Dirty();
        }

        public static void Set(bool on)
        {
            On = on;
            Dirty();
        }

        /// <summary>
        /// Shown or hidden again at the next idle (the ribbon made again):
        /// </summary>
        public static void Dirty()
        {
            _due = true;
            _next = Environment.TickCount;
        }

        public static string Status() => (On ? "on" : "off") + ", " + _done;

        /// <summary>
        /// AutoCAD idle with no command running (Host.OnIdle): the tab shown or hidden, once a
        /// second at most while it is not there yet (the ribbon is made after the plugin loads).
        /// </summary>
        public static void OnIdle()
        {
            if (!_due || Environment.TickCount - _next < 0) return;
            _next = Environment.TickCount + 1000;
            var ribbon = ComponentManager.Ribbon;
            var tab = ribbon?.Tabs.FirstOrDefault(t => IdIs(t.Id))
                      ?? ribbon?.Tabs.FirstOrDefault(t => t.Title == Title);
            if (tab == null)
            {
                _done = ribbon == null ? "no ribbon yet" : "the tab is not found (AggioDevs.cuix not loaded)";
                return;
            }

            _due = false;
            if (tab.IsVisible != On) tab.IsVisible = On;

            // a tab hidden while it was the one in front: the first tab shown comes in front
            if (!On && tab.IsActive)
            {
                var first = ribbon.Tabs.FirstOrDefault(t => t.IsVisible && !t.IsContextualTab);
                if (first != null) first.IsActive = true;
            }

            _done = On ? "the tab shown" : "the tab hidden";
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

        private static bool IdIs(string id) =>
            id != null && (id == TabId || id.EndsWith("." + TabId, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The Lisp function (a class listed in [assembly: CommandClass], Plugin.cs):
    /// </summary>
    public class DeveloperCommands
    {
        /// <summary>
        /// (Agl:RibbonDeveloper "1") / (Agl:RibbonDeveloper "0"): the mode turned on or off, the tab
        /// shown or hidden when AutoCAD is idle; returns T. (Agl:RibbonDeveloper): what the plugin
        /// did, for Agl-Diagnostics ("on, the tab shown"...).
        /// </summary>
        [LispFunction("Agl:RibbonDeveloper")]
        public static object RibbonDeveloper(ResultBuffer args)
        {
            try
            {
                var v = args?.AsArray().Select(a => a.Value).FirstOrDefault();
                if (v == null) return Developer.Status();
                Developer.Set(v is string s ? s == "1" : !(v is short n && n == 0));
                return true;
            }
            catch (System.Exception ex) { return "error: " + ex.Message; }
        }
    }
}
