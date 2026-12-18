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
using AggioCad.Diagnostics;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.GraphicsInterface;
using Autodesk.AutoCAD.Runtime;

namespace AggioCad.Lineweights
{
    public class Context : DrawableOverrule
    {
        [ThreadStatic]
        private static List<Wide.Props?> _stack;

        public static Wide.Props? Top => _stack != null && _stack.Count > 0 ? _stack[_stack.Count - 1] : null;

        public override bool IsApplicable(RXObject o) =>
            Settings.On && (o is BlockReference || o is Dimension || o is MLeader) && ((DBObject)o).Database != null;

        public override bool WorldDraw(Drawable d, WorldDraw wd)
        {
            Push((Entity)d, wd.Geometry.ModelToWorldTransform);
            try { return base.WorldDraw(d, wd); }
            finally { Pop(); }
        }

        public override void ViewportDraw(Drawable d, ViewportDraw vd)
        {
            Push((Entity)d, vd.Geometry.ModelToWorldTransform);
            try { base.ViewportDraw(d, vd); }
            finally { Pop(); }
        }

        /// <summary>
        /// The block content of a multileader: an object on layer 0 takes the layer of the
        /// multileader, ByBlock its block colour and its lineweight; its block scale and overall
        /// scale are counted when the transform of the draw does not hold them.
        /// </summary>
        internal static void Content(MLeader ml, State s, double k, ref Wide.Props r)
        {
            if (ml.ContentType != ContentType.BlockContent || ml.BlockContentId.IsNull) return;
            r.ContentBlock = ml.BlockContentId;
            r.Outer = k;
            var bs = ml.BlockScale;
            double c = Math.Sqrt(Math.Abs(bs.X * bs.Y)) * (ml.Scale > 0 ? ml.Scale : 1);
            r.Content = c > 1e-12 ? c : 1;
            var col = ml.BlockColor;
            if (col != null && !col.IsByBlock)
            {
                s.Layers.TryGetValue(r.Layer, out var layer);
                r.Aci = col.IsByLayer ? layer?.Aci ?? 7 : col.IsByAci ? col.ColorIndex : -1;
            }
        }

        private static void Push(Entity e, Matrix3d m)
        {
            _stack ??= new List<Wide.Props?>();
            Wide.Props? p = null;
            long t0 = Steps.Begin();
            try
            {
                var s = State.Of(e.Database);
                var top = Top;
                if (Wide.Resolve(e, s, top, out var r))
                {
                    double k = Wide.BlockScale(m, Vector3d.ZAxis);

                    // The scale lacked by what this reference draws, as the objects of its block:
                    r.Lack = Wide.Lack(top, e.BlockId, k);
                    if (e is MLeader ml) Content(ml, s, k, ref r);
                    p = r;
                }
            }
            catch (System.Exception ex) { Wide.LastError = ex.Message; }
            finally { Steps.End(Wide.Read, t0); }
            _stack.Add(p);
        }

        private static void Pop()
        {
            if (_stack != null && _stack.Count > 0) _stack.RemoveAt(_stack.Count - 1);
        }
    }
}
