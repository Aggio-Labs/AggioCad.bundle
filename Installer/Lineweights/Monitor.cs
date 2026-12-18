// Monitor.cs - AggioCad.Lineweights: the properties of the object under the cursor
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
// The Lineweight monitor (Agl-LineweightMonitor, (Agl:LineweightMonitor "Toggle")): while it
// is on, for the session or until Escape, a small box follows the cursor (Box.cs) and shows,
// at each move of the PointMonitor of each drawing, for the object under the cursor, what it
// is set to and what that gives, to see at a glance why a line is not shown as expected:
//   - its layer, colour, linetype, lineweight, transparency and, in a drawing of named plot
//     styles, its plot style: each as set on the object (ByLayer, ByBlock, a value), then the
//     value it takes, resolved as AutoCAD resolves it (in a block, layer 0 takes the layer of
//     the block reference and ByBlock its value; the blocks it is in are named first);
//   - with Scaled lineweights on: the pen of the plot style table (Plot style), the width it
//     is shown at in the current view and the scale, or why AutoCAD draws it, worked out as
//     Wide.cs draws it (Wide.Resolve, Wide.Style, Widths.Of); off, that AutoCAD shows the
//     lineweights in pixels (LWDISPLAY);
//   - a swatch of the colour it is shown in (its colour resolved, or the one of Display
//     colors);
//   - with Display colors on: the colour it is shown in, asked of AggioCad.DisplayColors.dll
//     (Explain.Shown) by reflection, so that neither plugin needs the other (nothing when it
//     is not loaded).
// Read on the main thread, only while no command runs, with the objects opened for read; the
// reading of the last path is kept until the cursor moves to another object or the view, the
// settings or a layer change. AutoCAD's rollover tooltips (ROLLOVERTIPS) are off while it is
// on, since they would cover the box, and set back after (Tips, Restore).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using AggioCad.Lineweights.Core;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;

namespace AggioCad.Lineweights
{
    public static class Monitor
    {
        public static long Shown;           // the objects read, for (Agl:ScaledLineweights)
        public static volatile string LastError;
        /// <summary>
        /// AutoCAD's own rollover tooltip (ROLLOVERTIPS, kept in the registry) shows a second
        /// later over the box: it is off while the monitor is on, then set back as it was. The
        /// value it had waits in DynalispLineweightMonitorTips meanwhile, so a session that ends
        /// with the monitor on (closed, crashed) gives it back at the next start (Restore).
        /// </summary>
        private const string TipsKey = "DynalispLineweightMonitorTips";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly HashSet<Editor> Watched = new HashSet<Editor>();
        private static string _key;                 // the path, view and setting of the box shown
        private static Reading _reading;
        private static MethodInfo _shown;           // Explain.Shown of AggioCad.DisplayColors.dll, null when not loaded
        private static bool _looked;

        /// <summary>
        /// Whether the box is shown, for the session.
        /// </summary>
        public static bool On { get; private set; }

        /// <summary>
        /// Turns the box on or off in every drawing open; Escape turns it off.
        /// </summary>
        public static void Set(bool on)
        {
            On = on;
            _key = null;
            foreach (Document doc in AcApp.DocumentManager) Watch(doc);
            try
            {
                AcApp.PreTranslateMessage -= OnKey;
                if (on) AcApp.PreTranslateMessage += OnKey;
                if (on) Box.Start(); else Box.Stop();
            }
            catch (System.Exception ex) { LastError = ex.Message; }
            Tips(on);
        }

        /// <summary>
        /// Gives ROLLOVERTIPS back the value it had before the monitor, if it holds one.
        /// </summary>
        public static void Restore()
        {
            try
            {
                string was = Saved();
                if (was == null) return;
                if (short.TryParse(was, NumberStyles.Integer, Inv, out short v))
                    AcApp.SetSystemVariable("ROLLOVERTIPS", v);
                Save(null);
            }
            catch (System.Exception ex) { LastError = ex.Message; }
        }

        /// <summary>
        /// Called for each drawing open and each drawing opened: adds or removes the box.
        /// </summary>
        public static void Watch(Document doc)
        {
            try
            {
                var ed = doc?.Editor;
                if (ed == null) return;
                if (On && Watched.Add(ed)) ed.PointMonitor += OnPoint;
                else if (!On && Watched.Remove(ed)) ed.PointMonitor -= OnPoint;
            }
            catch (System.Exception ex) { LastError = ex.Message; }
        }

        /// <summary>
        /// A drawing closed: its editor is no longer watched.
        /// </summary>
        public static void Forget(Document doc)
        {
            try { if (doc?.Editor != null) Watched.Remove(doc.Editor); } catch { }
        }

        /// <summary>
        /// What it reads changed (a layer, a layout, a setting): the box is worked out again.
        /// </summary>
        public static void Changed() => _key = null;

        /// <summary>
        /// What the box shows of the object at the end of the path ids (the block references it
        /// is in, from the outermost, then the object), seen in the viewport given.
        /// </summary>
        public static Reading Of(Document doc, ObjectId[] ids, ObjectId viewport)
        {
            var host = State.Of(doc.Database);
            var view = host.ViewOf(viewport);
            var r = new Reading();
            using (var tr = doc.Database.TransactionManager.StartOpenCloseTransaction())
            {
                Level? outer = null;
                Wide.Props? props = null;
                var blocks = new List<string>();
                Entity e = null;
                for (int i = 0; i < ids.Length; i++)
                {
                    e = tr.GetObject(ids[i], OpenMode.ForRead) as Entity;
                    if (e == null) return null;
                    var s = State.Of(e.Database);
                    bool nested = i > 0;
                    var lv = Resolve(tr, e, nested, outer);
                    if (i < ids.Length - 1)
                    {
                        if (e is BlockReference br) blocks.Add(BlockName(tr, br));
                        Wide.Props? p = Wide.Resolve(e, s, props, out var wp) ? wp : (Wide.Props?)null;
                        props = p;
                        outer = lv;
                        continue;
                    }

                    Head(r, e, blocks);
                    Rows(r, tr, e, nested, lv, outer);
                    Lineweights(r, e, s, host, view, props);
                    r.Swatch = Rgb(lv.Color);
                }
            }

            string shown = Colour(ids, out int rgb);
            if (shown != null)
            {
                r.Add("Shown in", shown);
                if (rgb >= 0) r.Swatch = rgb;
            }

            return r;
        }

        private static void Tips(bool hide)
        {
            try
            {
                if (hide)
                {
                    if (Saved() != null) return;
                    short was = Convert.ToInt16(AcApp.GetSystemVariable("ROLLOVERTIPS"), Inv);
                    if (was == 0) return;
                    Save(was.ToString(Inv));
                    AcApp.SetSystemVariable("ROLLOVERTIPS", (short)0);
                }
                else
                {
                    Restore();
                }
            }
            catch (System.Exception ex) { LastError = ex.Message; }
        }

        private static Microsoft.Win32.RegistryKey Profile(bool write) =>
            Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                HostApplicationServices.Current.UserRegistryProductRootKey + @"\FixedProfile\General", write);

        private static string Saved()
        {
            using (var key = Profile(false)) return key?.GetValue(TipsKey) as string;
        }

        private static void Save(string value)
        {
            using (var key = Profile(true))
            {
                if (key == null) return;
                if (value == null) key.DeleteValue(TipsKey, false);
                else key.SetValue(TipsKey, value);
            }
        }

        /// <summary>
        /// Escape, in AutoCAD, turns the monitor off (and still does what it does there).
        /// </summary>
        private static void OnKey(object sender, PreTranslateMessageEventArgs e)
        {
            const int WM_KEYDOWN = 0x100, VK_ESCAPE = 0x1B;
            if (e.Message.message != WM_KEYDOWN || e.Message.wParam.ToInt64() != VK_ESCAPE) return;
            Set(false);
            try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\nLineweight monitor off.\n"); } catch { }
        }

        /// <summary>
        /// The cursor moved: the box of the object under it follows it, at once; none while a
        /// command runs or with no object under the cursor.
        /// </summary>
        private static void OnPoint(object sender, PointMonitorEventArgs e)
        {
            if (!On || !(sender is Editor ed)) return;
            try
            {
                Box.Moved();
                if ((e.Context.History & PointHistoryBits.FromKeyboard) != 0) return;
                var picked = ed.IsQuiescent ? e.Context.GetPickedEntities() : null;
                var ids = picked != null && picked.Length > 0 ? picked[0].GetObjectIds() : null;
                if (ids == null || ids.Length == 0) { Box.Hide(); return; }
                var vid = ed.CurrentViewportObjectId;
                string key = string.Join("/", ids.Select(Id)) + "|" + Id(vid) + "|" + Settings.On + Settings.PlotStyle;
                if (key != _key)
                {
                    _reading = Of(ed.Document, ids, vid);
                    _key = key;
                    Shown++;
                }

                if (_reading != null) Box.Show(_reading); else Box.Hide();
            }
            catch (System.Exception ex) { LastError = ex.Message; _key = null; Box.Hide(); }
        }

        /// <summary>
        /// The first line: its kind and the blocks it is in.
        /// </summary>
        private static void Head(Reading r, Entity e, List<string> blocks)
        {
            r.Title = e.GetRXClass().DxfName + (blocks.Count > 0 ? " in " + string.Join(" > ", blocks) : "");
        }

        /// <summary>
        /// Each property as set on the object, then what it resolves to.
        /// </summary>
        private static void Rows(Reading r, Transaction tr, Entity e, bool nested, Level lv, Level? outer)
        {
            bool floating = nested && e.LayerId == e.Database.LayerZero && outer != null;
            r.Add("Layer", Name(tr, e.LayerId) + (floating ? " > " + Name(tr, lv.Layer) + " (of its block)" : ""));
            r.Add("Color", AsSet(e.Color) + Then(e.Color.IsByLayer || e.Color.IsByBlock, Colour(lv.Color)));
            r.Add("Linetype", e.Linetype + Then(IsBy(e.Linetype), Name(tr, lv.Linetype))
                + (Math.Abs(e.LinetypeScale - 1) > 1e-9 ? ", scale " + N(e.LinetypeScale) : ""));
            r.Add("Lineweight", Lw(e.LineWeight) + Then(IsBy(e.LineWeight), Lw(lv.Lineweight)));
            var t = Safe(() => e.Transparency);
            r.Add("Transparency", Transp(t) + Then(t.IsByLayer || t.IsByBlock, Transp(lv.Transparency)));
            if (!e.Database.PlotStyleMode)
            {
                string ps = Safe(() => e.PlotStyleName);
                r.Add("Plot style", (ps ?? "?") + Then(IsBy(ps), lv.PlotStyle ?? "?"));
            }
        }

        /// <summary>
        /// The lineweight that Scaled lineweights draws, its pen and the width shown.
        /// </summary>
        private static void Lineweights(Reading r, Entity e, State s, State host, State.View view, Wide.Props? outer)
        {
            if (!Settings.On)
            {
                r.Add("Shown", "in pixels by AutoCAD (Scaled lineweights off, LWDISPLAY "
                    + Convert.ToString(AcApp.GetSystemVariable("LWDISPLAY"), Inv) + ")");
                return;
            }

            string type = e.GetRXClass().DxfName;
            if (e is Dimension || e is MLeader || e is BlockReference)
            {
                r.Add("Shown", "its lines wide, each with its own lineweight (ByBlock: this one)");
                return;
            }

            if (!(e is Line || e is Arc || e is Circle || e is Polyline || e is Ellipse || e is Spline || e is Hatch))
            {
                r.Add("Shown", "by AutoCAD (Scaled lineweights draws curves and hatch patterns only)");
                return;
            }

            if (e is Hatch h && (h.IsSolidFill || h.IsGradient || h.PatternName == "SOLID"
                                 || (h.BackgroundColor != null && h.BackgroundColor.ColorMethod != ColorMethod.None)))
            {
                r.Add("Shown", "by AutoCAD (a fill)");
                return;
            }

            if (!Wide.Resolve(e, s, outer, out var p))
            {
                r.Add("Shown", "by AutoCAD (its block reference is not known)");
                return;
            }

            if (Settings.PlotStyle && view.Table == null)
            {
                r.Add("Shown", "in pixels by AutoCAD: this tab has no plot style table, or it is not found (Plot style shows it as Not set)");
                return;
            }

            var style = Wide.Style(p, s, view.Table);
            double mm;
            if (Wide.Chosen(p, s) is double chosen)
            {
                mm = chosen;
                r.Add("Pen", N(mm) + " mm (chosen for " + (p.Layer == s.LayerZero ? "layer 0" : "the layers that do not plot") + ")");
            }
            else if (view.Table?.Millimetres(style) is double pen)
            {
                mm = pen;
                r.Add("Pen", N(pen) + " mm (" + style.Name + ")");
            }
            else
            {
                mm = Widths.Millimetres(p.Lineweight) ?? Widths.Millimetres(s.LwDefault) ?? 0.25;
                if (Settings.PlotStyle)
                {
                    r.Add("Pen", (style != null ? style.Name + " says Use object lineweight" : "none in the table for it, its lineweight")
                        + " (" + N(mm) + " mm)");
                }
            }

            double w = Widths.Of(mm, view.Scale, host.Metric);
            if (w <= 0) { r.Add("Shown", "by AutoCAD (0 mm, the thinnest line)"); return; }
            if (e is Curve c)
            {
                using (var pl = Wide.Shape(c, w))
                {
                    if (pl == null)
                    {
                        r.Add("Shown", "by AutoCAD (" + (c is Polyline ? "a polyline with a width of its own)" : "not flat in its plane)"));
                        return;
                    }
                }
            }

            r.Add("Shown", N(w) + " units wide (" + N(mm) + " mm" + (host.Metric ? "" : " = " + N(mm / 25.4) + " in")
                + " x scale " + N(view.Scale) + (e is Hatch ? ", each line of the pattern" : "") + ")");
        }

        /// <summary>
        /// AutoCAD's rules: in a block, layer 0 takes the layer of the block reference, ByBlock
        /// its value; ByLayer the value of the layer taken. Top level, ByBlock is white,
        /// Continuous, the default lineweight, opaque and the Normal plot style.
        /// </summary>
        private static Level Resolve(Transaction tr, Entity e, bool nested, Level? outer)
        {
            var lv = default(Level);
            lv.Layer = nested && outer != null && e.LayerId == e.Database.LayerZero ? outer.Value.Layer : e.LayerId;
            var layer = Safe(() => tr.GetObject(lv.Layer, OpenMode.ForRead) as LayerTableRecord);
            var col = e.Color;
            lv.Color = col.IsByLayer ? layer?.Color ?? Color.FromColorIndex(ColorMethod.ByAci, 7)
                     : col.IsByBlock ? outer?.Color ?? Color.FromColorIndex(ColorMethod.ByAci, 7) : col;
            lv.Linetype = IsBy(e.Linetype) ? string.Equals(e.Linetype, "ByLayer", StringComparison.OrdinalIgnoreCase)
                ? layer?.LinetypeObjectId ?? ObjectId.Null : outer?.Linetype ?? e.Database.ContinuousLinetype : e.LinetypeId;
            lv.Lineweight = e.LineWeight == LineWeight.ByLayer ? layer?.LineWeight ?? LineWeight.ByLineWeightDefault
                          : e.LineWeight == LineWeight.ByBlock ? outer?.Lineweight ?? LineWeight.ByLineWeightDefault : e.LineWeight;
            var t = Safe(() => e.Transparency);
            lv.Transparency = t.IsByLayer ? layer?.Transparency ?? new Transparency((byte)255)
                            : t.IsByBlock ? outer?.Transparency ?? new Transparency((byte)255) : t;
            string ps = Safe(() => e.PlotStyleName);
            lv.PlotStyle = string.Equals(ps, "ByLayer", StringComparison.OrdinalIgnoreCase) ? Safe(() => layer?.PlotStyleName)
                         : string.Equals(ps, "ByBlock", StringComparison.OrdinalIgnoreCase) ? outer?.PlotStyle ?? "Normal" : ps;
            return lv;
        }

        /// <summary>
        /// The colour Display colors shows it in (rgb: 0xRRGGBB, -1 for its own), null when it
        /// is off or not loaded.
        /// </summary>
        private static string Colour(ObjectId[] ids, out int rgb)
        {
            rgb = -1;
            if (!_looked)
            {
                _looked = true;
                var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "AggioCad.DisplayColors");
                _shown = a?.GetType("AggioCad.DisplayColors.Explain")?.GetMethod("Shown", BindingFlags.Public | BindingFlags.Static);
            }

            if (_shown == null) { _looked = false; return null; }
            try
            {
                var args = new object[] { ids, -1 };
                var text = _shown.Invoke(null, args) as string;
                if (args[1] is int k) rgb = k;
                return text;
            }
            catch (System.Exception ex) { LastError = ex.Message; return null; }
        }

        /// <summary>
        /// A colour resolved as 0xRRGGBB (an index by the palette of AutoCAD), -1 for none.
        /// </summary>
        private static int Rgb(Color c)
        {
            if (c == null) return -1;
            if (c.IsByAci) return c.ColorIndex > 0 && c.ColorIndex < 256 ? EntityColor.LookUpRgb((byte)c.ColorIndex) & 0xFFFFFF : -1;
            if (c.IsByColor || c.HasColorName) return (c.Red << 16) | (c.Green << 8) | c.Blue;
            return -1;
        }

        /// <summary>
        /// "block &lt;name&gt;" or "xref &lt;name&gt;" (a dynamic block by its own name).
        /// </summary>
        private static string BlockName(Transaction tr, BlockReference br)
        {
            var btr = Safe(() => tr.GetObject(br.IsDynamicBlock ? br.DynamicBlockTableRecord : br.BlockTableRecord, OpenMode.ForRead) as BlockTableRecord);
            return (btr?.IsFromExternalReference == true ? "xref " : "block ") + (btr?.Name ?? "?");
        }

        /// <summary>
        /// The name of a layer or a linetype.
        /// </summary>
        private static string Name(Transaction tr, ObjectId id)
        {
            if (id.IsNull) return "?";
            var o = Safe(() => tr.GetObject(id, OpenMode.ForRead));
            return o is SymbolTableRecord r ? r.Name : "?";
        }

        /// <summary>
        /// A colour as set, and as resolved.
        /// </summary>
        private static string AsSet(Color c) => c.IsByLayer ? "ByLayer" : c.IsByBlock ? "ByBlock" : Colour(c);

        private static string Colour(Color c)
        {
            if (c == null) return "?";
            if (c.IsByAci) return c.ColorIndex.ToString(Inv);
            if (c.HasColorName) return c.ColorName + " (" + c.BookName + ")";
            if (c.IsByColor) return string.Format(Inv, "{0},{1},{2}", c.Red, c.Green, c.Blue);
            return c.ColorNameForDisplay;
        }

        /// <summary>
        /// A lineweight in mm, ByLayer, ByBlock or Default (LWDEFAULT).
        /// </summary>
        private static string Lw(LineWeight lw)
        {
            if (lw == LineWeight.ByLayer) return "ByLayer";
            if (lw == LineWeight.ByBlock) return "ByBlock";
            if (lw == LineWeight.ByLineWeightDefault)
            {
                int d = 25;
                try { d = Convert.ToInt32(AcApp.GetSystemVariable("LWDEFAULT"), Inv); } catch { }
                return "Default (" + N(d / 100.0) + " mm)";
            }

            return Widths.Millimetres((int)lw) is double mm ? N(mm) + " mm" : ((int)lw).ToString(Inv);
        }

        /// <summary>
        /// A transparency in percent (0 to 90), ByLayer or ByBlock.
        /// </summary>
        private static string Transp(Transparency t) =>
            t.IsByLayer ? "ByLayer" : t.IsByBlock ? "ByBlock" : t.IsByAlpha
                ? ((int)Math.Round((255 - t.Alpha) * 100 / 255.0)).ToString(Inv) : "0";

        /// <summary>
        /// Whether a value is taken from the layer or the block reference.
        /// </summary>
        private static bool IsBy(string v) =>
            string.Equals(v, "ByLayer", StringComparison.OrdinalIgnoreCase) || string.Equals(v, "ByBlock", StringComparison.OrdinalIgnoreCase);

        private static bool IsBy(LineWeight lw) => lw == LineWeight.ByLayer || lw == LineWeight.ByBlock;

        /// <summary>
        /// " &gt; value" after a value taken from the layer or the block reference.
        /// </summary>
        private static string Then(bool by, string value) => by ? " > " + value : "";

        /// <summary>
        /// An object id as a key of the last reading.
        /// </summary>
        private static string Id(ObjectId id) => id.OldIdPtr.ToInt64().ToString(Inv);

        /// <summary>
        /// A number as the box writes it.
        /// </summary>
        private static string N(double v) => v.ToString(Math.Abs(v) >= 100 ? "0.#" : "0.####", Inv);

        /// <summary>
        /// A property that may throw (a proxy, an object being modified): default then.
        /// </summary>
        private static T Safe<T>(Func<T> f) { try { return f(); } catch { return default; } }

        /// <summary>
        /// What an object resolves to, level by level of the blocks it is in.
        /// </summary>
        private struct Level
        {
            public ObjectId Layer;
            public Color Color;
            public ObjectId Linetype;
            public LineWeight Lineweight;
            public Transparency Transparency;
            public string PlotStyle;
        }

        /// <summary>
        /// What the box shows: a title, rows of a label and its value, and the colour of the
        /// swatch (0xRRGGBB, -1 for none).
        /// </summary>
        public sealed class Reading
        {
            public readonly List<KeyValuePair<string, string>> Rows = new List<KeyValuePair<string, string>>();
            public string Title = "";
            public int Swatch = -1;

            public void Add(string label, string value) => Rows.Add(new KeyValuePair<string, string>(label, value));

            public override string ToString() =>
                Title + string.Concat(Rows.Select(r => "\n" + r.Key + ": " + r.Value));
        }
    }
}
