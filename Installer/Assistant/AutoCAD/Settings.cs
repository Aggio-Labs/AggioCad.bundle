// Settings.cs - DynALisp.Assistant: the settings of the Assistant in AutoCAD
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
// The settings of the Assistant are its own, in the menu of its palette, for every drawing:
// user settings of AutoCAD (the FixedProfile\General key of the profile, what getenv and
// setenv read and write), read each time they are used.
//
//   AggioLabsAssistantLisp   Allow Lisp: "1" lets run_lisp run AutoLISP, each code approved
//                            on its card; off on a new installation. It takes once the value
//                            of DynalispAssistantLisp, the setting of Dyl-Settings before the
//                            Assistant had its own (Migrate).

using System;
using Autodesk.AutoCAD.DatabaseServices;
using Microsoft.Win32;

namespace DynALisp.Assistant
{
    static class Settings
    {
        public const string Lisp = "AggioLabsAssistantLisp";
        const string OldLisp = "DynalispAssistantLisp";

        public static bool AllowLisp
        {
            get => Get(Lisp) == "1";
            set => Put(Lisp, value ? "1" : "0");
        }

        // The settings of DynALisp taken once, when the Assistant has none of its own yet.
        public static void Migrate()
        {
            try
            {
                if (Get(Lisp) == null && Get(OldLisp) == "1") Put(Lisp, "1");
            }
            catch { }
        }

        static string Key => HostApplicationServices.Current.UserRegistryProductRootKey + @"\FixedProfile\General";

        static string Get(string name)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Key))
                    return key?.GetValue(name) as string;
            }
            catch { return null; }
        }

        static void Put(string name, string value)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(Key))
                key.SetValue(name, value, RegistryValueKind.String);
        }
    }
}
