// State.cs - AggioCad.DisplayColors: the colour of each layer of a drawing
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
// Kept by drawing, read on the main thread (Plugin.cs) when the mode is applied, a layer added
// or renamed: the colour each layer is shown in (null: its own), layer 0 and the blocks of the
// layouts (Model and the paper spaces). A draw (Paints.cs) only looks them up and never opens
// an object.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AggioCad.DisplayColors.Core;
using Autodesk.AutoCAD.DatabaseServices;

namespace AggioCad.DisplayColors
{
    public sealed class State
    {
        sealed class Layer { public string Name; public Paint Paint; }

        readonly ConcurrentDictionary<ObjectId, Layer> _layers = new ConcurrentDictionary<ObjectId, Layer>();
        readonly ConcurrentDictionary<ObjectId, bool> _layouts = new ConcurrentDictionary<ObjectId, bool>();
        public ObjectId Layer0;

        static readonly Dictionary<Database, State> Kept = new Dictionary<Database, State>();

        // The state of a drawing, read when it is not kept: on the main thread only.
        public static State Of(Database db)
        {
            lock (Kept)
            {
                if (Kept.TryGetValue(db, out var s)) return s;
                s = Read(db);
                Kept[db] = s;
                return s;
            }
        }

        // The state kept, null when the drawing was not read yet (a draw never reads it).
        public static State Find(Database db)
        {
            lock (Kept) return Kept.TryGetValue(db, out var s) ? s : null;
        }

        public static void Drop(Database db) { if (db != null) lock (Kept) Kept.Remove(db); }
        public static void DropAll() { lock (Kept) Kept.Clear(); }

        // The colour of a layer (null: its own); false when the layer is not known.
        public bool PaintOf(ObjectId layer, out Paint p)
        {
            if (_layers.TryGetValue(layer, out var l)) { p = l.Paint; return true; }
            p = null;
            return false;
        }

        // Whether an object of the block id is drawn in a layout (not in a block).
        public bool InLayout(ObjectId block) => _layouts.ContainsKey(block);

        // A layer added or modified: its colour worked out again. True when a layer that was
        // known changes colour (its objects must be regenerated).
        public static bool LayerChanged(LayerTableRecord l)
        {
            var s = Find(l.Database);
            if (s == null) return false;
            string name;
            try { name = l.Name; } catch { return false; }
            if (s._layers.TryGetValue(l.ObjectId, out var k) && string.Equals(k.Name, name, StringComparison.Ordinal)) return false;
            var p = Modes.Of(Settings.Mode, name, Settings.Colors);
            s._layers[l.ObjectId] = new Layer { Name = name, Paint = p };
            return k != null && !Same(k.Paint, p);
        }

        // A layout added or modified: its block noted.
        public static void LayoutAdded(Layout lay)
        {
            var s = Find(lay.Database);
            if (s == null) return;
            try { if (!lay.BlockTableRecordId.IsNull) s._layouts[lay.BlockTableRecordId] = true; } catch { }
        }

        static bool Same(Paint a, Paint b) =>
            a == null ? b == null : b != null && a.Aci == b.Aci && a.R == b.R && a.G == b.G && a.B == b.B;

        static State Read(Database db)
        {
            var s = new State { Layer0 = db.LayerZero };
            using (var tr = db.TransactionManager.StartOpenCloseTransaction())
            {
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                foreach (ObjectId id in lt)
                {
                    var l = (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    s._layers[id] = new Layer { Name = l.Name, Paint = Modes.Of(Settings.Mode, l.Name, Settings.Colors) };
                }
                var layouts = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
                foreach (DBDictionaryEntry e in layouts)
                {
                    var lay = (Layout)tr.GetObject(e.Value, OpenMode.ForRead);
                    s._layouts[lay.BlockTableRecordId] = true;
                }
                tr.Commit();
            }
            return s;
        }
    }
}
