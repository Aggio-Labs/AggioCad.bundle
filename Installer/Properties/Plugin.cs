// Plugin.cs - AggioCad.Properties: rows of AggioCad in the Properties palette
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
// Converted units (Overrides of Agl-Settings, the DynalispConvertedUnits user setting, off by
// default): two rows in the Geometry of the Properties palette, the area and the length of the
// objects selected in the unit chosen (DynalispConvertedLength, DynalispConvertedArea: m, m2...)
// whatever the units of the drawing (Converted.cs). Their precision: DynalispConvertedPrecision,
// a number of decimals, or empty for the one of the drawing (LUPREC).
//
//   - The rows are added to the palette (Opm.cs) only once the setting is on: when the plugin
//     loads, or when it is turned on, (Agl:ConvertedUnits "On") of the Lisp side. Added, they
//     stay for the session; turned off, they hide themselves (they read the setting each
//     time the palette shows them), so nothing is undone.
//   - The plugin reads its settings itself (the FixedProfile\General key of the profile, as
//     getenv), never from a Lisp call made while DynALisp loads.
//   - (Agl:ConvertedUnits) says what it did: "off", "on: ..." or why the rows could not be
//     added (Agl-Diagnostics shows it).
//
// The component of the tool catalogs that drew an object and its size (Component.cs): two
// rows of a category AggioCad, added to every entity once AutoCAD is ready, whatever the
// settings (they show only for an object drawn by a component). (Agl:ComponentRows) says what
// was done: "on: ..." or why they could not be added (Agl-Diagnostics shows it).
// Built for .NET 8 (AutoCAD 2025 and 2026) and .NET 10 (AutoCAD 2027 and later), see
// AggioCad.Properties.csproj.

using System;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

[assembly: ExtensionApplication(typeof(AggioCad.Properties.Plugin))]
[assembly: CommandClass(typeof(AggioCad.Properties.Plugin))]

namespace AggioCad.Properties
{
    /// <summary>
    /// The settings (setenv / getenv: the FixedProfile\General key of the profile), read again
    /// at most every half second: the palette asks for each row of each object.
    /// </summary>
    public static class Settings
    {
        public static readonly bool Fr = Lang() == "fr";

        private static int _read = int.MinValue;
        private static bool _on;
        private static string _length = "m";
        private static string _area = "m2";
        private static int _precision = -1;

        public static bool On { get { Read(); return _on; } }
        public static string LengthUnit { get { Read(); return _length; } }
        public static string AreaUnit { get { Read(); return _area; } }
        public static int Precision { get { Read(); return _precision; } } // -1: the drawing's

        private static void Read()
        {
            int now = Environment.TickCount;
            if (_read != int.MinValue && unchecked(now - _read) < 500) return;
            _read = now;
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey;
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(root + @"\FixedProfile\General"))
                {
                    _on = (key?.GetValue("DynalispConvertedUnits") as string) == "1";
                    string l = key?.GetValue("DynalispConvertedLength") as string;
                    string a = key?.GetValue("DynalispConvertedArea") as string;
                    string p = key?.GetValue("DynalispConvertedPrecision") as string;
                    _length = Units.IsLength(l) ? l : "m";
                    _area = Units.IsArea(a) ? a : "m2";
                    _precision = int.TryParse(p, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n >= 0 && n <= 8 ? n : -1;
                }
            }
            catch { _on = false; }
        }

        /// <summary>
        /// The language of the AutoCAD installed (the lcid ending its product key), as the ribbon:
        /// </summary>
        private static string Lang()
        {
            try
            {
                string root = HostApplicationServices.Current.UserRegistryProductRootKey;
                return root.EndsWith(":40C", StringComparison.OrdinalIgnoreCase) ? "fr" : "en";
            }
            catch { return "en"; }
        }
    }

    /// <summary>
    /// The units offered, by their code (the value of the settings): what one is in meters (or
    /// square meters), and its symbol.
    /// </summary>
    public static class Units
    {
        private static readonly Dictionary<string, (double Meters, string Symbol)> Lengths = new(StringComparer.OrdinalIgnoreCase)
        {
            ["mm"] = (0.001, "mm"), ["cm"] = (0.01, "cm"), ["m"] = (1, "m"), ["km"] = (1000, "km"),
            ["in"] = (0.0254, "in"), ["ft"] = (0.3048, "ft"), ["yd"] = (0.9144, "yd"), ["mi"] = (1609.344, "mi"),
        };

        private static readonly Dictionary<string, (double Meters, string Symbol)> Areas = new(StringComparer.OrdinalIgnoreCase)
        {
            ["mm2"] = (1e-6, "mm²"), ["cm2"] = (1e-4, "cm²"), ["m2"] = (1, "m²"), ["ha"] = (1e4, "ha"), ["km2"] = (1e6, "km²"),
            ["in2"] = (0.00064516, "in²"), ["ft2"] = (0.09290304, "ft²"), ["yd2"] = (0.83612736, "yd²"),
            ["ac"] = (4046.8564224, "ac"), ["mi2"] = (2589988.110336, "mi²"),
        };

        public static bool IsLength(string code) => code != null && Lengths.ContainsKey(code);

        public static bool IsArea(string code) => code != null && Areas.ContainsKey(code);

        /// <summary>
        /// The text of a value in the units of the drawing db, in the unit chosen, the number alone
        /// (copied as it is):
        /// </summary>
        public static string Text(Database db, double value, bool area)
        {
            if (db.Insunits == UnitsValue.Undefined)
                return Settings.Fr ? "Unités du dessin non définies" : "Drawing units not set";
            double m = UnitsConverter.GetConversionFactor(db.Insunits, UnitsValue.Meters);
            var u = area ? Areas[Settings.AreaUnit] : Lengths[Settings.LengthUnit];
            double v = area ? value * m * m / u.Meters : value * m / u.Meters;
            int prec = Settings.Precision >= 0 ? Settings.Precision : Math.Max(0, Math.Min(8, (int)db.Luprec));
            return v.ToString("F" + prec, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The symbol of the unit chosen (m, m²...), shown in the name of the row:
        /// </summary>
        public static string Symbol(bool area) => area ? Areas[Settings.AreaUnit].Symbol : Lengths[Settings.LengthUnit].Symbol;
    }

    public class Plugin : IExtensionApplication
    {
        /// <summary>
        /// The classes each row is added to (with those derived from them), and the GUID of the
        /// row for each one (never changed: the palette may keep them):
        /// </summary>
        private static readonly (string Class, bool Area, string Guid)[] Rows =
        {
            ("AcDbCurve",  false, "6B0E2F4C-6E7B-4C2D-9C55-2E0B8B6A1D01"),
            ("AcDbCurve",  true,  "6B0E2F4C-6E7B-4C2D-9C55-2E0B8B6A1D02"),
            ("AcDbHatch",  true,  "6B0E2F4C-6E7B-4C2D-9C55-2E0B8B6A1D03"),
            ("AcDbRegion", true,  "6B0E2F4C-6E7B-4C2D-9C55-2E0B8B6A1D04"),
        };

        private static readonly List<ConvertedProperty> Added = new List<ConvertedProperty>();
        private static string _status = "off";
        private static bool _tried;

        /// <summary>
        /// The rows Component and Size: added to every entity, their GUIDs never changed.
        /// </summary>
        private static readonly List<ComponentProperty> ComponentRows = new List<ComponentProperty>();
        private static string _componentStatus = "not added yet";

        /// <summary>
        /// (Agl:ComponentRows): whether the rows Component and Size were added, for Agl-Diagnostics.
        /// </summary>
        [LispFunction("Agl:ComponentRows")]
        public static object ComponentRowsStatus(ResultBuffer args) => _componentStatus;

        /// <summary>
        /// (Agl:ConvertedUnits): what the plugin did. (Agl:ConvertedUnits "On"): the setting was
        /// just turned on, the rows are added now (once a session). Agl-Settings greys out
        /// Converted units when it is not defined (the plugin not loaded).
        /// </summary>
        [LispFunction("Agl:ConvertedUnits")]
        public static object ConvertedUnits(ResultBuffer args)
        {
            string what = null;
            if (args != null)
                foreach (TypedValue tv in args) { what = tv.Value as string; break; }
            if (string.Equals(what, "On", StringComparison.OrdinalIgnoreCase)) Add();
            return Settings.On || Added.Count > 0 ? _status : "off";
        }

        public void Initialize()
        {
            // Once AutoCAD is ready: the classes of the palette are made as it starts.
            try { AcApp.Idle += OnIdle; }
            catch (System.Exception ex) { _status = _componentStatus = "not added: " + ex.Message; }
        }

        public void Terminate() { }

        private static void OnIdle(object sender, EventArgs e)
        {
            AcApp.Idle -= OnIdle;
            AddComponentRows();
            if (Settings.On) Add();
        }

        private static void AddComponentRows()
        {
            try
            {
                var name = new ComponentProperty(new Guid("6B0E2F4C-6E7B-4C2D-9C55-2E0B8B6A1D11"));
                var size = new ComponentSizeProperty(new Guid("6B0E2F4C-6E7B-4C2D-9C55-2E0B8B6A1D12"));
                var man = Opm.Manager("AcDbEntity");
                man.AddProperty(name);
                ComponentRows.Add(name);
                man.AddProperty(size);
                ComponentRows.Add(size);
                _componentStatus = "on: AcDbEntity component, size";
            }
            catch (System.Exception ex) { _componentStatus = "not added: " + ex.Message; }
        }

        private static void Add()
        {
            if (_tried) return;
            _tried = true;
            var done = new List<string>();
            try
            {
                foreach (var r in Rows)
                {
                    var prop = new ConvertedProperty(r.Area, new Guid(r.Guid));
                    Opm.Manager(r.Class).AddProperty(prop);
                    Added.Add(prop);
                    done.Add(r.Class + (r.Area ? " area" : " length"));
                }

                _status = "on: " + string.Join(", ", done);
            }
            catch (System.Exception ex)
            {
                _status = "not added: " + ex.Message + (done.Count > 0 ? " (added: " + string.Join(", ", done) + ")" : "");
            }
        }
    }
}
