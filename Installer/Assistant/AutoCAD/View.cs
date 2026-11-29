// View.cs - DynALisp.Assistant: a picture of the view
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
//   capture_view   a picture of the current view (Document.CapturePreviewImage), as an image
//                  of the answer of the tool, with the extent of the view in drawing units
//
// What DynALisp knows (its materials, assemblies and presets) is no longer read here: it is a
// tool of the extension of DynALisp (Extensions.cs, Remote\Dyl-Assistant.lsp).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;

namespace DynALisp.Assistant
{
    static partial class Tools
    {
        // ---- capture_view -----------------------------------------------------------

        const int ViewMax = 1568;

        static object CaptureView(Dictionary<string, object> a)
        {
            int w = Math.Max(200, Math.Min(ViewMax, IntOf(a, "width", 1280)));
            return Host.OnMain(() =>
            {
                var doc = Host.Doc();
                var vr = doc.Editor.GetCurrentView();
                double vw = vr.Width, vh = vr.Height;
                int h = Math.Max(150, Math.Min(ViewMax, (int)Math.Round(w * (vh > 0 ? vh / vw : 0.75))));
                byte[] png;
                using (var bmp = doc.CapturePreviewImage((uint)w, (uint)h))
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    png = ms.ToArray();
                }
                // the view in the coordinates of the drawing: its centre (a plan view of the
                // world: the target plus the centre in the display), its size
                var c = new Point3d(vr.CenterPoint.X, vr.CenterPoint.Y, 0).TransformBy(
                    Matrix3d.PlaneToWorld(vr.ViewDirection).PreMultiplyBy(Matrix3d.Displacement(vr.Target - Point3d.Origin))
                        .PreMultiplyBy(Matrix3d.Rotation(-vr.ViewTwist, vr.ViewDirection, vr.Target)));
                var info = new Dictionary<string, object>
                {
                    ["drawing"] = Path.GetFileName(doc.Name),
                    ["space"] = Convert.ToString(Autodesk.AutoCAD.ApplicationServices.Application.GetSystemVariable("CTAB"), CultureInfo.InvariantCulture),
                    ["width_px"] = w, ["height_px"] = h,
                    ["view_center"] = new List<object> { R(c.X), R(c.Y) },
                    ["view_width"] = R(vw), ["view_height"] = R(vh),
                    ["drawing_units_per_pixel"] = R(vw / w),
                    ["plan_view"] = vr.ViewDirection.IsParallelTo(Vector3d.ZAxis) && Math.Abs(vr.ViewTwist) < 1e-9,
                    ["note"] = "A picture of the screen: the objects as they are drawn, not their data (use the other tools for those).",
                };
                return (object)new List<object>
                {
                    new Dictionary<string, object> { ["type"] = "image", ["data"] = Convert.ToBase64String(png), ["mimeType"] = "image/png" },
                    new Dictionary<string, object> { ["type"] = "text", ["text"] = Json.Write(info) },
                };
            });
        }
    }
}
