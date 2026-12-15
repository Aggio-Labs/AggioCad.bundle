// Opm.cs - AggioCad.Properties: the dynamic properties of the Properties palette of AutoCAD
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
// The Properties palette of AutoCAD (OPM) shows, for each class of objects, the properties of
// its COM wrapper and the "dynamic properties" added to the class or to one of its parents:
// COM objects (IDynamicProperty2) given to the property manager of the class
// (IPropertyManager2::AddProperty). The ObjectARX SDK gives that manager to C++ only
// (GET_OPMPROPERTY_MANAGER of dynprops.h), and its .NET sample (AsdkOPMNetExt) is a C++/CLI
// DLL built for each version of AutoCAD. This file does what the macro does, from C#:
//
//   GET_OPMPROPERTY_MANAGER(pClass) =
//     OPMPropertyExtensionFactory::cast(AcDbDatabase::desc()->queryX(OPMPropertyExtensionFactory::desc()))
//       ->CreateOPMObjectProtocol(pClass)->GetPropertyManager()
//
//   - the factory is the protocol extension OPMPropertyExtensionFactory of the class
//     AcDbDatabase (RXClass.QueryX of AcDbMgd, the AcRxClass::queryX of C++, which gives its pointer);
//   - CreateOPMObjectProtocol and GetPropertyManager are virtual methods, called through the
//     table of virtual methods of their object: AcRxObject has 7 of them (its destructor,
//     isA, clone, copyFrom, isEqualTo, comparedTo, subQueryX), so the first method of a class
//     derived from it is the 8th (index 7). Both objects are checked first by their isA
//     (index 1): an object that is not of the class expected is never called.
//   - the manager is a COM object (IPropertyManager), asked for IPropertyManager2.
//
// The interfaces are those of dynprops.h and category.h of ObjectARX, the same since
// AutoCAD 2006 (their GUIDs never change).

using System;
using System.Runtime.InteropServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;

namespace AggioCad.Properties
{
    /// <summary>
    /// A property of the palette (dynprops.h). The palette calls it for each object selected
    /// (pUnk: its COM wrapper, IAcadObject).
    /// </summary>
    [ComImport, Guid("9CAF41C2-CA86-4ffb-B05A-AC43C424D076"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IDynamicProperty2
    {
        [PreserveSig]
        int GetGUID(out Guid propGUID);

        [PreserveSig]
        int GetDisplayName([MarshalAs(UnmanagedType.BStr)] out string name);

        [PreserveSig]
        int IsPropertyEnabled([MarshalAs(UnmanagedType.IUnknown)] object pUnk, out int enabled);

        [PreserveSig]
        int IsPropertyReadOnly(out int readOnly);

        [PreserveSig]
        int GetDescription([MarshalAs(UnmanagedType.BStr)] out string description);

        [PreserveSig]
        int GetCurrentValueName([MarshalAs(UnmanagedType.BStr)] out string name);

        [PreserveSig]
        int GetCurrentValueType(out ushort varType);

        [PreserveSig]
        int GetCurrentValueData([MarshalAs(UnmanagedType.IUnknown)] object pUnk, out object value);

        [PreserveSig]
        int SetCurrentValueData([MarshalAs(UnmanagedType.IUnknown)] object pUnk, object value);

        [PreserveSig]
        int Connect([MarshalAs(UnmanagedType.IUnknown)] object sink);

        [PreserveSig]
        int Disconnect();
    }

    /// <summary>
    /// The category of a property (category.h): the palette asks the property for it.
    /// </summary>
    [ComImport, Guid("4D07FC10-F931-11ce-B001-00AA006884E5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ICategorizeProperties
    {
        [PreserveSig]
        int MapPropertyToCategory(int dispid, out int propcat);

        [PreserveSig]
        int GetCategoryName(int propcat, int lcid, [MarshalAs(UnmanagedType.BStr)] out string name);
    }

    /// <summary>
    /// The property manager of a class (dynprops.h).
    /// </summary>
    [ComImport, Guid("FABC1C70-1044-4aa0-BF8D-91FFF9052715"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyManager2
    {
        void AddProperty([MarshalAs(UnmanagedType.IUnknown)] object prop);

        void RemoveProperty([MarshalAs(UnmanagedType.IUnknown)] object prop);

        void GetDynamicProperty(int index, [MarshalAs(UnmanagedType.IUnknown)] out object prop);

        void GetDynamicPropertyByName([MarshalAs(UnmanagedType.BStr)] string name, [MarshalAs(UnmanagedType.IUnknown)] out object prop);

        void GetDynamicPropertyCountEx(out int count);
    }

    public static class Opm
    {
        public const int PropcatGeometry = -25;   // PROPCAT_Geometry of category.h
        public const int SOk = 0;
        public const int ENotImpl = unchecked((int)0x80004001);

        private const int IsA = 1;            // AcRxObject::isA
        private const int FirstOwn = 7;       // the first virtual method of a class derived from AcRxObject

        /// <summary>
        /// The property manager of the class named (AcDbCurve...), or an exception that says what
        /// was not found:
        /// </summary>
        public static IPropertyManager2 Manager(string className)
        {
            RXClass cls = Class(className);
            RXClass factoryClass = Class("OPMPropertyExtensionFactory");
            nint factory = RXObject.GetClass(typeof(Database)).QueryX(factoryClass);
            if (factory == nint.Zero) throw new InvalidOperationException("no OPMPropertyExtensionFactory for AcDbDatabase");
            Check(factory, "OPMPropertyExtensionFactory");
            nint ext;
            unsafe
            {
                var create = (delegate* unmanaged<nint, nint, int, nint>)Slot(factory, FirstOwn);
                ext = create(factory, cls.UnmanagedObject, 0);
            }

            Check(ext, "OPMPropertyExtension");
            nint pm;
            unsafe
            {
                var get = (delegate* unmanaged<nint, nint>)Slot(ext, FirstOwn);
                pm = get(ext);
            }

            if (pm == nint.Zero) throw new InvalidOperationException("no property manager for " + className);

            // The reference GetPropertyManager gives is kept: the manager lives as long as AutoCAD.
            if (Marshal.GetObjectForIUnknown(pm) is IPropertyManager2 man) return man;
            throw new InvalidOperationException("the property manager of " + className + " is not an IPropertyManager2");
        }

        private static RXClass Class(string name) =>
            SystemObjects.ClassDictionary.At(name) as RXClass
            ?? throw new InvalidOperationException("class " + name + " not found");

        private static unsafe nint Slot(nint obj, int index)
        {
            if (obj == nint.Zero) throw new InvalidOperationException("null object");
            nint* table = *(nint**)obj;
            return table[index];
        }

        /// <summary>
        /// obj is an object of the class named (or of a class derived from it), by its isA and
        /// the parents of its class:
        /// </summary>
        private static void Check(nint obj, string expected)
        {
            nint isA;
            unsafe
            {
                var f = (delegate* unmanaged<nint, nint>)Slot(obj, IsA);
                isA = f(obj);
            }

            if (isA == nint.Zero) throw new InvalidOperationException("an object without class");
            var cls = (RXClass)DisposableWrapper.Create(typeof(RXClass), isA, false);
            for (RXClass c = cls; c != null; c = c.MyParent)
                if (c.Name == expected) return;
            throw new InvalidOperationException(cls.Name + " found where " + expected + " was expected");
        }
    }
}
