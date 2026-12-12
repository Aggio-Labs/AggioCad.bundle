// Context.cs - AggioCad.Lineweights: the block references a curve is drawn in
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
// An object of a block on layer 0 plots with the layer of the block reference, and ByBlock
// with its colour, lineweight and plot style. A DrawableOverrule of the block references (and
// of the dimensions, whose block is drawn the same way) keeps, while AutoCAD draws one, what
// it resolves to (Wide.Resolve, in the reference that holds it), so a curve drawn in it finds
// it on top of the stack. The stack is of the thread that draws ([ThreadStatic]).

using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.GraphicsInterface;
using Autodesk.AutoCAD.Runtime;

namespace AggioCad.Lineweights
{
    public class Context : DrawableOverrule
    {
        [ThreadStatic] static List<Wide.Props?> _stack;

        public static Wide.Props? Top => _stack != null && _stack.Count > 0 ? _stack[_stack.Count - 1] : null;

        public override bool IsApplicable(RXObject o) =>
            Settings.On && (o is BlockReference || o is Dimension) && ((DBObject)o).Database != null;

        public override bool WorldDraw(Drawable d, WorldDraw wd)
        {
            Push((Entity)d);
            try { return base.WorldDraw(d, wd); }
            finally { Pop(); }
        }

        public override void ViewportDraw(Drawable d, ViewportDraw vd)
        {
            Push((Entity)d);
            try { base.ViewportDraw(d, vd); }
            finally { Pop(); }
        }

        static void Push(Entity e)
        {
            _stack ??= new List<Wide.Props?>();
            Wide.Props? p = null;
            try
            {
                var s = State.Of(e.Database);
                if (Wide.Resolve(e, s, Top, out var r)) p = r;
            }
            catch (System.Exception ex) { Wide.LastError = ex.Message; }
            _stack.Add(p);
        }

        static void Pop()
        {
            if (_stack != null && _stack.Count > 0) _stack.RemoveAt(_stack.Count - 1);
        }
    }
}
