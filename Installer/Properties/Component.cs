// Component.cs - AggioCad.Properties: the component and its size, rows of the Properties palette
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
// Two rows in a category AggioCad of the Properties palette, for an object drawn by a
// component of the tool catalogs (Conventions\Catalogs.md): its AggioCad data (extended data
// AGGIOCAD, Key=value strings) has the id of the component (Component), its size (Size) and
// the piece it is part of (Piece), written by the Lisp as it draws it (Agl:ToolRun,
// Agl:QuickShapePiece). As the Detail Component Manager of AutoCAD Architecture does:
//
//   - Component: the name of the component in the catalogs (its id when it is no longer
//     there). What is typed there is ignored, the value shown again (a read-only row cannot
//     be clicked, so it could not be copied).
//   - Size: a list of the sizes of the component (IDynamicEnumProperty). A size picked sends
//     (Agl:ComponentSize handles size) to the command line once the palette is done (at idle):
//     the Lisp draws each piece of the objects selected again at that size
//     (Apps\Draw\Agl-ToolPalette.lsp).
//   - The rows show only for an object that has a Component (IsPropertyEnabled), whatever
//     the settings: they are added to every entity (AcDbEntity) once AutoCAD is ready.
//   - The catalogs are read by AggioCad.Core.dll (Catalog.cs), from the bundle this DLL is in,
//     at most once a second: the palette asks for each row of each object.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using AggioCad.Core.Data;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AggioCad.Properties
{
    /// <summary>
    /// A property whose values are a list (dynprops.h): the palette shows it as a drop-down list.
    /// It is asked for the values without the object: they are those of the object asked last.
    /// </summary>
    [ComImport, Guid("8B384028-ACB1-11d1-A2B4-080009DC639A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDynamicEnumProperty
    {
        [PreserveSig]
        int GetNumPropertyValues(out int numValues);

        [PreserveSig]
        int GetPropValueName(int index, [MarshalAs(UnmanagedType.BStr)] out string valueName);

        [PreserveSig]
        int GetPropValueData(int index, out object value);
    }

    /// <summary>
    /// The component of an object: its AggioCad data and the catalogs.
    /// </summary>
    public static class Components
    {
        /// <summary>
        /// The application of the AggioCad data (*mt:app* of the Lisp), and its name before AggioCad.
        /// </summary>
        public const string App = "AGGIOCAD", FormerApp = "DYNALISP";

        /// <summary>
        /// The category of the rows (not one of the PROPCAT_ of category.h, all negative).
        /// </summary>
        public const int Category = 4147;

        private static Catalog _catalog;
        private static int _read = int.MinValue;

        /// <summary>
        /// The value of the key (any case) of the AggioCad data of ent, null when it has none.
        /// </summary>
        public static string Tag(Entity ent, string key)
        {
            using (var rb = ent.GetXDataForApplication(App) ?? ent.GetXDataForApplication(FormerApp))
            {
                if (rb == null) return null;
                foreach (TypedValue tv in rb)
                {
                    if (tv.TypeCode != (int)DxfCode.ExtendedDataAsciiString || !(tv.Value is string s)) continue;
                    int i = s.IndexOf('=', StringComparison.Ordinal);
                    if (i > 0 && string.Equals(s.Substring(0, i), key, StringComparison.OrdinalIgnoreCase)) return s.Substring(i + 1);
                }
            }

            return null;
        }

        /// <summary>
        /// The catalogs of the bundle of this DLL (Contents\Resources\[Net10\]AggioCad.Properties.dll),
        /// read again at most once a second; null when they cannot be read.
        /// </summary>
        public static Catalog Catalog()
        {
            int now = Environment.TickCount;
            if (_read != int.MinValue && unchecked(now - _read) < 1000) return _catalog;
            _read = now;
            try
            {
                string dir = Path.GetDirectoryName(typeof(Components).Assembly.Location);
                while (dir != null && !string.Equals(Path.GetFileName(dir), "Contents", StringComparison.OrdinalIgnoreCase))
                    dir = Path.GetDirectoryName(dir);
                _catalog = dir == null ? null : AggioCad.Core.Plugin.CatalogOf(AggioCad.Core.Plugin.BundleOf(dir));
            }
            catch { _catalog = null; }
            return _catalog;
        }

        /// <summary>
        /// The object of a COM wrapper of AutoCAD (IAcadObject.ObjectID, by IDispatch).
        /// </summary>
        public static ObjectId Id(object pUnk)
        {
            if (pUnk == null) return ObjectId.Null;
            object v = pUnk.GetType().InvokeMember("ObjectID", BindingFlags.GetProperty, null, pUnk, null, CultureInfo.InvariantCulture);
            long p = Convert.ToInt64(v, CultureInfo.InvariantCulture);
            return p == 0 ? ObjectId.Null : new ObjectId(new nint(p));
        }

        /// <summary>
        /// The id of the component of the object of pUnk and its size; false when it has none.
        /// </summary>
        public static bool Of(object pUnk, out string component, out string size, out ObjectId id)
        {
            component = size = null;
            id = Id(pUnk);
            if (id.IsNull || id.IsErased) return false;
            using (var tr = id.Database.TransactionManager.StartOpenCloseTransaction())
            {
                if (!(tr.GetObject(id, OpenMode.ForRead, false) is Entity ent)) return false;
                component = Tag(ent, "Component");
                size = Tag(ent, "Size") ?? "";
                tr.Commit();
            }

            return !string.IsNullOrEmpty(component);
        }

        // ---- the sizes picked, sent at idle ----

        private static readonly Dictionary<Document, (string Size, List<string> Handles)> Asked = new Dictionary<Document, (string, List<string>)>();

        /// <summary>
        /// The size picked for the object id: kept, then sent with the others at idle.
        /// </summary>
        public static void Ask(ObjectId id, string size)
        {
            Document doc = AcApp.DocumentManager.GetDocument(id.Database);
            if (doc == null) return;
            if (!Asked.TryGetValue(doc, out var a) || a.Size != size) Asked[doc] = a = (size, new List<string>());
            a.Handles.Add(id.Handle.Value.ToString("X", CultureInfo.InvariantCulture));
            if (Asked.Count == 1 && a.Handles.Count == 1) AcApp.Idle += OnIdle;
        }

        private static void OnIdle(object sender, EventArgs e)
        {
            AcApp.Idle -= OnIdle;
            var asked = Asked.ToList();
            Asked.Clear();
            foreach (var (doc, a) in asked)
            {
                var sb = new StringBuilder("(if Agl:ComponentSize (Agl:ComponentSize '(");
                foreach (var h in a.Handles.Distinct(StringComparer.OrdinalIgnoreCase)) sb.Append(Lisp(h)).Append(' ');
                sb.Append(") ").Append(Lisp(a.Size))
                  .Append(") (princ \"\\nThe tool palette is not loaded (Agl-ToolPalette in the Startup Suite).\")) ");
                try { doc.SendStringToExecute(sb.ToString(), true, false, false); }
                catch { }
            }
        }

        /// <summary>
        /// A Lisp string of s.
        /// </summary>
        private static string Lisp(string s) =>
            "\"" + s.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
    }

    /// <summary>
    /// The row Component, or the row Size (with its list of sizes, ComponentSizeProperty).
    /// </summary>
    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class ComponentProperty : IDynamicProperty2, ICategorizeProperties
    {
        private readonly Guid _guid;
        private object _sink;

        public ComponentProperty(Guid guid) { _guid = guid; }

        /// <summary>
        /// The row Size (else Component).
        /// </summary>
        protected virtual bool IsSize => false;

        /// <summary>
        /// The sizes of the component of the object asked last (for the list of sizes).
        /// </summary>
        protected List<string> Sizes { get; private set; } = new List<string>();

        // ---- IDynamicProperty2 ----

        public int GetGUID(out Guid propGUID) { propGUID = _guid; return Opm.SOk; }

        public int GetDisplayName(out string name)
        {
            name = IsSize ? (Settings.Fr ? "Taille" : "Size") : (Settings.Fr ? "Composant" : "Component");
            return Opm.SOk;
        }

        public int IsPropertyEnabled(object pUnk, out int enabled)
        {
            enabled = 0;
            try { enabled = Components.Of(pUnk, out _, out _, out _) ? 1 : 0; }
            catch { }
            return Opm.SOk;
        }

        /// <summary>
        /// Never read only: Component can then be clicked and copied (what is typed is ignored),
        /// Size picked in its list.
        /// </summary>
        public int IsPropertyReadOnly(out int readOnly) { readOnly = 0; return Opm.SOk; }

        public int GetDescription(out string description)
        {
            description = IsSize
                ? (Settings.Fr ? "La taille du composant. Choisissez-en une autre pour redessiner la pièce à cette taille."
                               : "The size of the component. Pick another one to draw the piece again at that size.")
                : (Settings.Fr ? "Le composant des catalogues d'outils qui a dessiné cet objet (Agl-ToolPalette)."
                               : "The component of the tool catalogs that drew this object (Agl-ToolPalette).");
            return Opm.SOk;
        }

        public int GetCurrentValueName(out string name) { name = null; return Opm.ENotImpl; }

        public int GetCurrentValueType(out ushort varType) { varType = 8; return Opm.SOk; } // VT_BSTR

        public int GetCurrentValueData(object pUnk, out object value)
        {
            value = "";
            try
            {
                if (!Components.Of(pUnk, out string comp, out string size, out _)) return Opm.SOk;
                var c = Components.Catalog()?.ComponentOf(comp);
                Sizes = c?.Sizes.Select(s => s.Name).ToList() ?? new List<string>();
                value = IsSize ? size : (c?.Name ?? comp);
            }
            catch { }
            return Opm.SOk;
        }

        /// <summary>
        /// Component: what is typed is ignored. Size: a size of the component asks the Lisp to
        /// draw the piece again (Components.Ask).
        /// </summary>
        public int SetCurrentValueData(object pUnk, object value)
        {
            try
            {
                if (IsSize && value is string size && size.Length > 0
                    && Components.Of(pUnk, out string comp, out string was, out ObjectId id)
                    && !string.Equals(size, was, StringComparison.OrdinalIgnoreCase)
                    && Components.Catalog()?.ComponentOf(comp)?.SizeOf(size) != null)
                    Components.Ask(id, size);
            }
            catch { }
            return Opm.SOk;
        }

        public int Connect(object sink) { _sink = sink; return Opm.SOk; }

        public int Disconnect() { _sink = null; return Opm.SOk; }

        // ---- ICategorizeProperties: a category AggioCad ----

        public int MapPropertyToCategory(int dispid, out int propcat) { propcat = Components.Category; return Opm.SOk; }

        public int GetCategoryName(int propcat, int lcid, out string name)
        {
            name = propcat == Components.Category ? "AggioCad" : null;
            return name == null ? Opm.ENotImpl : Opm.SOk;
        }
    }

    /// <summary>
    /// The row Size: its list of sizes, those of the component of the object asked last.
    /// </summary>
    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class ComponentSizeProperty : ComponentProperty, IDynamicEnumProperty
    {
        public ComponentSizeProperty(Guid guid) : base(guid) { }

        protected override bool IsSize => true;

        public int GetNumPropertyValues(out int numValues) { numValues = Sizes.Count; return Opm.SOk; }

        public int GetPropValueName(int index, out string valueName)
        {
            valueName = index >= 0 && index < Sizes.Count ? Sizes[index] : "";
            return Opm.SOk;
        }

        public int GetPropValueData(int index, out object value)
        {
            value = index >= 0 && index < Sizes.Count ? Sizes[index] : "";
            return Opm.SOk;
        }
    }
}
