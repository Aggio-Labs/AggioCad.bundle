// AutoCadHost.cs - DynALisp.Assistant: what AutoCAD gives the core of the Assistant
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
// The IHost of AutoCAD (Core\Contract.cs), given to the core when the plugin loads
// (Plugin.Initialize). The names below are those of the Assistant while it ships with
// DynALisp; they change with the plugin of its own (AggioLabs.Assistant.AutoCAD).
//
//   ServerName      dynalisp: the tools are mcp__dynalisp__<name> for Claude Code
//   TokenVariable   DYL_ASSISTANT_TOKEN
//   Workspace       %LOCALAPPDATA%\DynALisp\Assistant
//   Tools           those of AutoCAD (Tools.cs), then those of the extensions (Extensions.cs)
//   Prompt          Prompt.txt of this folder (in the DLL), then the instructions of the
//                   extensions
//   Theme           the theme of the windows of DynALisp when DynALisp.Windows.dll is loaded
//                   (found by reflection), else the plain colours of the core

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace DynALisp.Assistant
{
    sealed class AutoCadHost : IHost
    {
        // The page the Open Docs button opens: the one given by the command that showed the
        // palette (Dyl-Assistant gives the docs of DynALisp), else this one.
        public static string Docs = "https://samagior.github.io/DynALisp.docs/Dynalisp/Utilities/Dyl-Assistant.htm";

        public string ServerName => "dynalisp";
        public string TokenVariable => "DYL_ASSISTANT_TOKEN";
        public string Workspace => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DynALisp", "Assistant");

        public string Welcome =>
            "Ask about AutoCAD or AutoLISP, or about the drawing: the Assistant reads it, and changes it or runs a command once you allow it. Select objects before asking about them."
            + (Extensions.Any ? " It also knows what " + string.Join(", ", Extensions.Names().Select(Pretty)) + " knows." : "");

        static string Pretty(string name) => name.Equals("dynalisp", StringComparison.OrdinalIgnoreCase) ? "DynALisp" : name;

        public List<ToolSpec> Tools()
        {
            var l = new List<ToolSpec>(DynALisp.Assistant.Tools.List());
            l.AddRange(Extensions.Tools());
            return l;
        }

        public object Call(string name, Dictionary<string, object> args, string useId) =>
            Extensions.Has(name) ? Extensions.Call(name, args, useId) : DynALisp.Assistant.Tools.Call(name, args, useId);

        public string Refuse(string tool) =>
            tool == "run_lisp" && !Settings.AllowLisp
                ? "Allow Lisp is off in the menu of the Assistant palette: the Assistant does not run AutoLISP. Tell the user, who can turn it on; do not try another way."
                : null;

        public Card Summary(string tool, Dictionary<string, object> input) =>
            Extensions.Has(tool)
                ? Extensions.Summary(tool, input)
                : Host.Read((doc, tr) => DynALisp.Assistant.Tools.Summary(tool, input, doc, tr));

        public object Target() => Host.OnMain(() => Host.Doc());

        public string Ask(Card c) => Palette.Ask(c);

        // The instructions of the Assistant in AutoCAD, then those of the extensions.
        public string Prompt()
        {
            string text = "";
            using (var s = typeof(AutoCadHost).Assembly.GetManifestResourceStream("DynALisp.Assistant.Prompt.txt"))
                if (s != null) using (var r = new StreamReader(s, Encoding.UTF8)) text = r.ReadToEnd();
            var ext = Extensions.Prompt();
            return string.IsNullOrWhiteSpace(ext) ? text : text.TrimEnd() + "\n\n" + ext;
        }

        // ---- the palette ------------------------------------------------------------

        string _themeKey;
        ResourceDictionary[] _theme;

        public ResourceDictionary[] Theme(bool dark)
        {
            var t = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "DynALisp.Windows")?.GetType("DynALisp.Windows.Theme");
            if (t == null) return null;
            // The look of the Interface of DynALisp (DynALisp Dark, Midnight...), which colours
            // the dark theme:
            string look = null;
            try { look = dark ? t.GetMethod("Look", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null) as string : null; }
            catch { }
            string key = (dark ? "dark" : "light") + (look != null ? " " + look : "");
            if (key == _themeKey) return _theme;
            ResourceDictionary brushes = null, styles = null;
            try
            {
                brushes = t.GetMethod("Brushes", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { dark }) as ResourceDictionary;
                styles = t.GetMethod("Styles", BindingFlags.NonPublic | BindingFlags.Static)?.Invoke(null, null) as ResourceDictionary;
            }
            catch { }
            if (brushes == null) return null;
            _themeKey = key;
            _theme = styles != null ? new[] { styles, brushes } : new[] { brushes };
            return _theme;
        }

        public bool Dark() => Palette.Dark();

        public List<Toggle> Toggles() => new List<Toggle>
        {
            new Toggle
            {
                Label = "Allow Lisp",
                Note = "Lets the Assistant run AutoLISP, each code shown whole and approved on its card.",
                Get = () => Settings.AllowLisp,
                Set = on =>
                {
                    Settings.AllowLisp = on;
                    Say(on ? "\nAllow Lisp on: the Assistant may run AutoLISP, each code approved in its palette." : "\nAllow Lisp off.");
                },
            },
        };

        public void OpenDocs()
        {
            if (!string.IsNullOrEmpty(Docs)) Process.Start(new ProcessStartInfo(Docs) { UseShellExecute = true });
        }

        public void Say(string msg) => Bridge.Say(msg);
    }
}
