// Converted.cs - AggioCad.Properties: the converted area and length, rows of the Properties palette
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
// Two rows in the Geometry category of the Properties palette, under the Area and the Length
// of AutoCAD: the same values in the unit chosen in Agl-Settings (Converted units), whatever
// the units of the drawing (INSUNITS), the number alone ("724.238"), its unit in the name of
// the row ("Aire (m²)"). The rows are not read only, so a click in the value selects it to be
// copied (Ctrl+C); what is typed there is ignored, the value shown again.
//
//   - The length row: every curve but the infinite ones (lines, arcs, circles, polylines,
//     ellipses, splines), its length from start to end (as the Length of AutoCAD);
//   - The area row: the curves that have an area (not the lines, rays and leaders), the
//     hatches and the regions (as the Area of AutoCAD).
//   - A row is hidden while the setting is off (IsPropertyEnabled, read for each object), so
//     turning it off needs no restart. In a drawing without units (INSUNITS 0), the value says
//     so: nothing is guessed.
//   - Precision: the one chosen, or the one of the drawing (LUPREC).

using System;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Autodesk.AutoCAD.DatabaseServices;

namespace AggioCad.Properties
{
    /// <summary>
    /// What is measured, in the units of the drawing:
    /// </summary>
    public static class Measure
    {
        public static bool Length(Entity ent, out double v)
        {
            v = 0;
            if (!(ent is Curve c) || ent is Ray || ent is Xline || ent is Leader) return false;
            v = c.GetDistanceAtParameter(c.EndParam) - c.GetDistanceAtParameter(c.StartParam);
            return true;
        }

        public static bool Area(Entity ent, out double v)
        {
            v = 0;
            switch (ent)
            {
                case Hatch h: v = h.Area; return true;
                case Region r: v = r.Area; return true;
                case Line _:
                case Ray _:
                case Xline _:
                case Leader _:
                    return false;
                case Curve c: v = c.Area; return true;
                default: return false;
            }
        }
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class ConvertedProperty : IDynamicProperty2, ICategorizeProperties
    {
        private readonly bool _area;
        private readonly Guid _guid;
        private object _sink;

        public ConvertedProperty(bool area, Guid guid) { _area = area; _guid = guid; }

        /// <summary>
        /// ---- IDynamicProperty2 ----
        /// </summary>
        public int GetGUID(out Guid propGUID) { propGUID = _guid; return Opm.SOk; }

        public int GetDisplayName(out string name)
        {
            string unit = "";
            try { unit = " (" + Units.Symbol(_area) + ")"; }
            catch { }
            name = (Settings.Fr ? (_area ? "Aire" : "Longueur") : (_area ? "Area" : "Length")) + unit;
            return Opm.SOk;
        }

        public int IsPropertyEnabled(object pUnk, out int enabled)
        {
            enabled = 0;
            try { enabled = Settings.On && Value(pUnk, out _) ? 1 : 0; }
            catch { }
            return Opm.SOk;
        }

        /// <summary>
        /// Not read only: a read-only row of the palette cannot be clicked, so its value could not be
        /// selected and copied. SetCurrentValueData ignores what is typed.
        /// </summary>
        public int IsPropertyReadOnly(out int readOnly) { readOnly = 0; return Opm.SOk; }

        public int GetDescription(out string description)
        {
            description = Settings.Fr
                ? (_area ? "L'aire dans l'unité choisie dans Agl-Settings (Converted units). Cliquez pour la copier."
                         : "La longueur dans l'unité choisie dans Agl-Settings (Converted units). Cliquez pour la copier.")
                : (_area ? "The area in the unit chosen in Agl-Settings (Converted units). Click to copy it."
                         : "The length in the unit chosen in Agl-Settings (Converted units). Click to copy it.");
            return Opm.SOk;
        }

        public int GetCurrentValueName(out string name) { name = null; return Opm.ENotImpl; }

        public int GetCurrentValueType(out ushort varType) { varType = 8; return Opm.SOk; } // VT_BSTR

        public int GetCurrentValueData(object pUnk, out object value)
        {
            value = "";
            try { if (Value(pUnk, out string text)) value = text; }
            catch { }
            return Opm.SOk;
        }

        /// <summary>
        /// What is typed is ignored: the palette shows the value again.
        /// </summary>
        public int SetCurrentValueData(object pUnk, object value) => Opm.SOk;

        public int Connect(object sink) { _sink = sink; return Opm.SOk; }

        public int Disconnect() { _sink = null; return Opm.SOk; }

        /// <summary>
        /// ---- ICategorizeProperties: under Area and Length, in Geometry ----
        /// </summary>
        public int MapPropertyToCategory(int dispid, out int propcat) { propcat = Opm.PropcatGeometry; return Opm.SOk; }

        public int GetCategoryName(int propcat, int lcid, out string name) { name = null; return Opm.ENotImpl; }

        /// <summary>
        /// The object of a COM wrapper of AutoCAD (IAcadObject.ObjectID, by IDispatch):
        /// </summary>
        private static ObjectId Id(object pUnk)
        {
            if (pUnk == null) return ObjectId.Null;
            object v = pUnk.GetType().InvokeMember("ObjectID", BindingFlags.GetProperty, null, pUnk, null, CultureInfo.InvariantCulture);
            long p = Convert.ToInt64(v, CultureInfo.InvariantCulture);
            return p == 0 ? ObjectId.Null : new ObjectId(new nint(p));
        }

        // ---- the value ----

        /// <summary>
        /// The text of the value of the object of pUnk (its COM wrapper), false when the row is
        /// not for it:
        /// </summary>
        private bool Value(object pUnk, out string text)
        {
            text = null;
            ObjectId id = Id(pUnk);
            if (id.IsNull || id.IsErased) return false;
            using (var tr = id.Database.TransactionManager.StartOpenCloseTransaction())
            {
                if (!(tr.GetObject(id, OpenMode.ForRead, false) is Entity ent)) return false;
                double v;
                if (_area)
                {
                    if (!Measure.Area(ent, out v)) return false;
                }
                else if (!Measure.Length(ent, out v))
                {
                    return false;
                }

                text = Units.Text(ent.Database, v, _area);
                tr.Commit();
            }

            return true;
        }
    }
}
