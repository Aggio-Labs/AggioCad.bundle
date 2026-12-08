// Reactors.cs - DynALisp.Windows: the reactors of DynALisp, in C# (Auto layer keys, Auto-phase)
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
// One observer for every drawing, in place of the Lisp files of Modules\Dynalisp\Reactor: it
// follows the commands of each drawing (the outer one, a transparent command counted with it)
// and the Lisp commands, collects the objects added while one runs (the drawing is watched
// only then: objects added with no command running, by the palettes of AutoCAD Architecture,
// are never looked at), and, when the outer command ends, does in one go, in this order:
//   1. Auto layer keys (DynalispObjectKeys): the new objects of a kind (dimensions, text...)
//      go to the layer of the key of their kind (ObjectLayerKeys.csv), the layer made or
//      thawed as Remote>>Dyl:LayerKeyLayer makes it (no window asked: *lk:noask*); not the
//      objects of a Lisp command (the Apps put theirs on their own keys), nor of the commands
//      of ObjectKeys.SkipAll;
//   2. Auto-phase (DynalispPhaseAuto): the new objects on a phased layer or on the layer of a
//      key go to the active phase of the drawing (the phase layer made from its source), the
//      attributes of a block reference with it; the objects of a Lisp command when it ends;
//      not those of the commands of DynalispPhaseSkip (Phases.Skip when not set);
// both only while the DynALisp reactors are on (DynalispReactors, the master switch of
// Dyl-Settings). The settings are read as each command starts: a change in Dyl-Settings
// applies to every open drawing at once. What they read (the keys, the phases) is the data of
// DynALisp.Core (LayerKeys.cs, ObjectKeys.cs, Phases.cs), checked against the Lisp by its
// witness. The active phase is kept in the drawing by the Lisp (vlax-ldata "dyl-layer"
// "phase"), which gives it here each time it shows it (Remote>>Dyl:PhaseStatus calls
// Dyl:ReactorsPhase). An error never stops the commands: it is kept for Dyl-Diagnostics
// ((Dyl:Reactors)).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using DynALisp.Core.Data;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using L = DynALisp.Core.Data.Lisp;

namespace DynALisp.Windows
{
    public class Reactors
    {
        // What is followed of each drawing:
        sealed class State
        {
            public int Depth;            // commands running (a transparent one nested)
            public bool Lisp;            // a Lisp command runs
            public string Cmd = "";      // the outer command (capitals)
            public bool KeysAuto, PhaseAuto, OrderAuto; // the settings, read as the outer command starts
            public bool KeysOff, PhaseOff, OrderOff;    // the outer command is one they skip
            public bool OrderRef;                       // a command that changes layers ran: restack
            public bool Busy;            // the objects are moved: what is added is not collected
            public bool Watching;
            public readonly List<ObjectId> Keys = new List<ObjectId>(), Phase = new List<ObjectId>(), Order = new List<ObjectId>();
            public readonly HashSet<string> Checked = new HashSet<string>(StringComparer.Ordinal);
        }

        static readonly Dictionary<Document, State> _docs = new Dictionary<Document, State>();
        // The active phase of each drawing, as the Lisp gave it (null: none):
        static readonly Dictionary<Database, string> _phase = new Dictionary<Database, string>();
        // The draw order preset saved in each drawing, as the Lisp gave it (null: none):
        static readonly Dictionary<Database, string> _preset = new Dictionary<Database, string>();
        static string _fail;
        static int _runs, _moved;

        public static void Init()
        {
            try
            {
                var dm = AcApp.DocumentManager;
                dm.DocumentCreated += (a, b) => Hook(b.Document);
                dm.DocumentToBeDestroyed += (a, b) => Unhook(b.Document);
                foreach (Document d in dm) Hook(d);
            }
            catch (System.Exception e) { _fail = "starting: " + e.Message; }
        }

        static string Env(string name) => StartPage.Env(name);
        static bool On(string name) => Env(name) == "1";
        static bool ReactorsOn() => On("DynalispReactors");

        static void Hook(Document doc)
        {
            try
            {
                if (doc == null || _docs.ContainsKey(doc)) return;
                _docs[doc] = new State();
                doc.CommandWillStart += (a, e) => Guard(() => CmdStart(doc, e.GlobalCommandName));
                doc.CommandEnded += (a, e) => Guard(() => CmdEnd(doc));
                doc.CommandCancelled += (a, e) => Guard(() => CmdEnd(doc));
                doc.CommandFailed += (a, e) => Guard(() => CmdEnd(doc));
                doc.LispWillStart += (a, e) => Guard(() => LispStart(doc));
                doc.LispEnded += (a, e) => Guard(() => LispEnd(doc));
                doc.LispCancelled += (a, e) => Guard(() => LispEnd(doc));
            }
            catch (System.Exception e) { _fail = "watching a drawing: " + e.Message; }
        }

        static void Unhook(Document doc)
        {
            try
            {
                if (doc == null || !_docs.TryGetValue(doc, out var st)) return;
                Watch(doc, st, false);
                _docs.Remove(doc);
                _phase.Remove(doc.Database);
                _preset.Remove(doc.Database);
            }
            catch { }
        }

        static void Guard(Action a)
        {
            try { a(); }
            catch (System.Exception e) { _fail = e.Message; }
        }

        // ---- the commands ----

        // (Dyl:CmdTop-p cmd): no other command runs (CMDNAMES empty, or cmd alone), so a count
        // left above 0 by an end not received starts again:
        static bool Top(string cmd)
        {
            string cur = "";
            try { cur = Convert.ToString(AcApp.GetSystemVariable("CMDNAMES")) ?? ""; } catch { }
            return cur == "" || L.SameCase(cur, cmd);
        }

        static void CmdStart(Document doc, string name)
        {
            if (!_docs.TryGetValue(doc, out var st)) return;
            if (Top(name)) st.Depth = 0;
            if (st.Depth == 0)
            {
                ReadSettings(st);
                st.Cmd = L.StrCase(name ?? "");
                st.KeysOff = L.Wcmatch(st.Cmd, L.StrCase(ObjectKeys.SkipAll()));
                st.PhaseOff = L.Wcmatch(st.Cmd, L.StrCase(Env("DynalispPhaseSkip") ?? Phases.Skip));
                st.OrderOff = L.Wcmatch(st.Cmd, L.StrCase(Env("DynalispDrawOrderSkip") ?? DrawOrder.Skip));
                st.OrderRef |= L.Wcmatch(st.Cmd, L.StrCase(Env("DynalispDrawOrderRefresh") ?? DrawOrder.Refresh));
                st.Keys.Clear();
            }
            st.Depth++;
            Watch(doc, st, st.KeysAuto || st.PhaseAuto || st.OrderAuto);
        }

        static void CmdEnd(Document doc)
        {
            if (!_docs.TryGetValue(doc, out var st) || st.Depth == 0) return;
            st.Depth--;
            if (st.Depth > 0) return;
            bool keys = !st.KeysOff && !st.Lisp;
            st.KeysOff = st.PhaseOff = st.OrderOff = false;
            if (st.Lisp) return;
            Watch(doc, st, false);
            Run(doc, st, keys);
        }

        // The settings of the reactors (all off while the DynALisp reactors are):
        static void ReadSettings(State st)
        {
            bool on = ReactorsOn();
            st.KeysAuto = on && On("DynalispObjectKeys");
            st.PhaseAuto = on && On("DynalispPhaseAuto");
            st.OrderAuto = on && On("DynalispDrawOrderAuto");
        }

        // A Lisp command: its objects are left to the Apps by Auto layer keys, and go to their
        // phase when it ends:
        static void LispStart(Document doc)
        {
            if (!_docs.TryGetValue(doc, out var st)) return;
            st.Lisp = true;
            ReadSettings(st);
            Watch(doc, st, st.PhaseAuto || st.OrderAuto);
        }

        static void LispEnd(Document doc)
        {
            if (!_docs.TryGetValue(doc, out var st)) return;
            st.Lisp = false;
            st.Depth = 0;
            st.KeysOff = st.PhaseOff = st.OrderOff = false;
            st.Keys.Clear();
            Watch(doc, st, false);
            Run(doc, st, false);
        }

        // The drawing watched for the objects added only while a command runs:
        static void Watch(Document doc, State st, bool on)
        {
            if (st.Watching == on) return;
            st.Watching = on;
            var db = doc.Database;
            db.ObjectAppended -= Appended;
            if (on) db.ObjectAppended += Appended;
        }

        static void Appended(object sender, ObjectEventArgs e)
        {
            try
            {
                if (!(e.DBObject is Entity)) return;
                var db = sender as Database;
                foreach (var kv in _docs)
                {
                    if (kv.Key.Database != db) continue;
                    var st = kv.Value;
                    if (st.Busy) return;
                    if (st.KeysAuto && !st.KeysOff && !st.Lisp && st.Depth > 0) st.Keys.Add(e.DBObject.ObjectId);
                    if (st.PhaseAuto && !st.PhaseOff) st.Phase.Add(e.DBObject.ObjectId);
                    if (st.OrderAuto && !st.OrderOff) st.Order.Add(e.DBObject.ObjectId);
                    return;
                }
            }
            catch (System.Exception x) { _fail = "an object added: " + x.Message; }
        }

        // ---- the end of a command: everything in one go ----

        static void Run(Document doc, State st, bool keys)
        {
            var keyIds = keys && st.KeysAuto ? st.Keys.ToList() : new List<ObjectId>();
            var phaseIds = st.PhaseAuto ? st.Phase.ToList() : new List<ObjectId>();
            var orderIds = st.OrderAuto ? st.Order.ToList() : new List<ObjectId>();
            bool orderRef = st.OrderAuto && st.OrderRef;
            st.Keys.Clear();
            st.Phase.Clear();
            st.Order.Clear();
            st.OrderRef = false;
            string code = Phase(doc.Database);
            if (keyIds.Count == 0 && (phaseIds.Count == 0 || code == null) && orderIds.Count == 0 && !orderRef) return;
            bool regen = false;
            var msgs = new List<string>();
            st.Busy = true;
            try
            {
                var b = DynALisp.Core.Plugin.BundleOf(Path.Combine(StartPage.Root(), "Contents"));
                var lkeys = LayerKeys.Read(b);
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    var ctx = new Ctx { Db = doc.Database, Tr = tr, St = st, Keys = lkeys, Msgs = msgs,
                                        Auto = st.PhaseAuto, Code = code };
                    if (keyIds.Count > 0) ObjectKeysRun(ctx, keyIds, ObjectKeys.Read(b));
                    if (code != null && phaseIds.Count > 0)
                        PhaseRun(ctx, phaseIds, Phases.List(b, DynALisp.Core.Data.Settings.LangAcad(HostApplicationServices.Current.UserRegistryProductRootKey)));
                    if (orderIds.Count > 0 || orderRef)
                    {
                        _preset.TryGetValue(doc.Database, out var dwg);
                        regen = DrawOrderRun(ctx, orderIds, orderRef, DrawOrder.Rules(b, dwg, Env("DynalispDrawOrderPreset")));
                    }
                    tr.Commit();
                }
                if (regen) doc.Editor.Regen();
                _runs++;
            }
            catch (System.Exception e) { _fail = "the end of " + st.Cmd + ": " + e.Message; }
            finally { st.Busy = false; }
            foreach (var m in msgs) doc.Editor.WriteMessage("\n" + m);
        }

        sealed class Ctx
        {
            public Database Db;
            public Transaction Tr;
            public State St;
            public List<string[]> Keys;
            public List<string> Msgs;
            public bool Auto;
            public string Code;
        }

        // The entity of id, null when erased or not in model space or a layout (a block
        // definition, Reactor>>Dyl:PhaseInSpace-p):
        static Entity InSpace(Ctx c, ObjectId id)
        {
            if (id.IsNull || id.IsErased || !id.IsValid) return null;
            var ent = c.Tr.GetObject(id, OpenMode.ForRead, false) as Entity;
            if (ent == null) return null;
            var own = c.Tr.GetObject(ent.OwnerId, OpenMode.ForRead, false) as BlockTableRecord;
            return own != null && L.Wcmatch(L.StrCase(own.Name), "`*MODEL_SPACE,`*PAPER_SPACE*") ? ent : null;
        }

        static string Dxf(DBObject o) => o.GetRXClass().DxfName ?? "";

        static bool SetLayer(Entity ent, string lay)
        {
            try
            {
                if (!ent.IsWriteEnabled) ent.UpgradeOpen();
                ent.Layer = lay;
                return true;
            }
            catch { return false; }
        }

        // ---- Auto layer keys (Reactor>>Dyl:ObjectKeysRun) ----

        static void ObjectKeysRun(Ctx c, List<ObjectId> ids, List<string[]> kinds)
        {
            var lays = new Dictionary<string, string>(StringComparer.Ordinal);
            int n = 0;
            foreach (var id in ids)
            {
                var ent = InSpace(c, id);
                if (ent == null) continue;
                // the paper space of a layout (its first viewport) is left:
                if (ent is Viewport vp && vp.Number == 1) continue;
                var kind = ObjectKeys.Kind(Dxf(ent), c.St.Cmd);
                if (kind == null) continue;
                string key = kinds.FirstOrDefault(k => k[0] == kind[0])?[1] ?? "";
                if (key == "") continue;
                if (!lays.TryGetValue(key, out var lay)) lays[key] = lay = KeyLayer(c, key);
                if (lay != null && !L.SameCase(lay, ent.Layer) && SetLayer(ent, lay)) n++;
            }
            if (n > 0) c.Msgs.Add("Auto layer keys: " + n + " object(s) put on their layer key.");
            _moved += n;
        }

        // ---- the layers of the keys (Remote>>Dyl:LayerKeyLayer, from a reactor) ----

        static LayerTable Layers(Ctx c) => (LayerTable)c.Tr.GetObject(c.Db.LayerTableId, OpenMode.ForRead);

        static LayerTableRecord Layer(Ctx c, string name, OpenMode mode = OpenMode.ForRead)
        {
            var lt = Layers(c);
            return lt.Has(name) ? (LayerTableRecord)c.Tr.GetObject(lt[name], mode) : null;
        }

        // The layer of a key, made with its values when the drawing does not have it, in the
        // active phase while auto-phase is on; an existing layer that differs from its key
        // updated only when that answer is remembered (no window from here); thawed and turned
        // on. The current layer when it cannot be made. An AEC key as shipped is given its own
        // layer: the layer key style of the drawing needs a command (Remote>>Dyl:LayerKeyAecLayer):
        static string KeyLayer(Ctx c, string key)
        {
            var def = LayerKeys.Get(c.Keys, key);
            var rec = LayerKeys.InDrawing(def ?? new[] { L.StrCase(key), key, "7", "CONTINUOUS", "Default", "1", "", "0", "" },
                                          c.Auto, c.Code);
            if (Layer(c, rec[1]) == null)
            {
                if (def == null) c.Msgs.Add("Layer key " + key + " is not defined (see Dyl-LayerKeys): layer " + key + " is used.");
                if (L.Snvalid(rec[1])) Make(c, rec);
                c.St.Checked.Add(Checked(rec));
            }
            else if (def != null) Check(c, rec);
            string lay = Layer(c, rec[1]) != null ? rec[1] : Convert.ToString(AcApp.GetSystemVariable("CLAYER"));
            Thaw(c, lay);
            return lay;
        }

        // (Remote>>Dyl:LayerKeyProps lay rec): the colour, linetype (loaded from acad.lin or
        // acadiso.lin when the drawing does not have it), lineweight and plot of the key:
        static void Props(Ctx c, LayerTableRecord ltr, string[] rec)
        {
            var lts = (LinetypeTable)c.Tr.GetObject(c.Db.LinetypeTableId, OpenMode.ForRead);
            if (!lts.Has(rec[3]))
            {
                try
                {
                    string file = HostApplicationServices.Current.FindFile(
                        Convert.ToInt32(AcApp.GetSystemVariable("MEASUREMENT")) == 1 ? "acadiso.lin" : "acad.lin", c.Db, FindFileHint.Default);
                    if (!string.IsNullOrEmpty(file)) c.Db.LoadLineTypeFile(rec[3], file);
                }
                catch { }
            }
            ltr.Color = Color.FromColorIndex(ColorMethod.ByAci, (short)L.Atoi(rec[2]));
            if (lts.Has(rec[3])) ltr.LinetypeObjectId = lts[rec[3]];
            ltr.LineWeight = (LineWeight)LayerKeys.Lw(rec);
            ltr.IsPlottable = rec[5] == "1";
        }

        // (Remote>>Dyl:LayerKeyMake rec):
        static void Make(Ctx c, string[] rec)
        {
            try
            {
                var ltr = new LayerTableRecord { Name = rec[1] };
                var lt = Layers(c);
                lt.UpgradeOpen();
                lt.Add(ltr);
                c.Tr.AddNewlyCreatedDBObject(ltr, true);
                Props(c, ltr, rec);
                ltr.Description = rec[6] ?? "";
                c.Msgs.Add("Layer created: " + rec[1] + " (layer key " + rec[0] + ")");
            }
            catch { }
        }

        // (Remote>>Dyl:LayerKeyChecked rec):
        static string Checked(string[] rec) =>
            string.Join("\u001f", L.StrCase(rec[1]), rec[2], L.StrCase(rec[3]), rec[4], rec[5]);

        // (Remote>>Dyl:LayerKeyDiffs rec), only whether it differs:
        static bool Differs(Ctx c, string[] rec)
        {
            var ltr = Layer(c, rec[1]);
            if (ltr == null) return false;
            string lt = ltr.LinetypeObjectId.IsNull ? "CONTINUOUS"
                : ((LinetypeTableRecord)c.Tr.GetObject(ltr.LinetypeObjectId, OpenMode.ForRead)).Name;
            return ltr.Color.ColorMethod == ColorMethod.ByColor
                || Math.Abs((int)ltr.Color.ColorIndex) != L.Atoi(rec[2])
                || !L.SameCase(lt, rec[3])
                || (int)ltr.LineWeight != LayerKeys.Lw(rec)
                || (ltr.IsPlottable ? "1" : "0") != rec[5];
        }

        // (Remote>>Dyl:LayerKeyCheck rec) from a reactor: a layer that differs from its key is
        // updated or kept as the answer remembered says, else left to be asked by an App:
        static void Check(Ctx c, string[] rec)
        {
            string nam = Checked(rec);
            if (c.St.Checked.Contains(nam)) return;
            if (!Differs(c, rec) || On("DynalispLayerKeyKeep") && !On("DynalispLayerKeyUpdate")) { c.St.Checked.Add(nam); return; }
            if (!On("DynalispLayerKeyUpdate")) return;
            c.St.Checked.Add(nam);
            try
            {
                Props(c, Layer(c, rec[1], OpenMode.ForWrite), rec);
                c.Msgs.Add("Layer updated to its layer key " + rec[0] + ": " + rec[1] + ".");
            }
            catch { c.Msgs.Add("--> The layer " + rec[1] + " could not be updated to its layer key " + rec[0] + "."); }
        }

        // (Remote>>Dyl:LayerKeyThaw lay), without the regeneration (from a reactor):
        static void Thaw(Ctx c, string lay)
        {
            var ltr = Layer(c, lay);
            if (ltr == null) return;
            var fx = new List<string>();
            try
            {
                if (ltr.IsFrozen) { ltr.UpgradeOpen(); ltr.IsFrozen = false; fx.Add("thawed"); }
            }
            catch { }
            try
            {
                if (ltr.IsOff) { if (!ltr.IsWriteEnabled) ltr.UpgradeOpen(); ltr.IsOff = false; fx.Add("turned on"); }
            }
            catch { }
            if (fx.Count > 0) c.Msgs.Add("Layer " + lay + " " + string.Join(" and ", fx) + " to draw on it.");
        }

        // ---- Auto-phase (Reactor>>Dyl:PhaseRun) ----

        static void PhaseRun(Ctx c, List<ObjectId> ids, List<string[]> codes)
        {
            var bases = new HashSet<string>(LayerKeys.Phased(c.Keys), StringComparer.Ordinal);
            var hid = new List<string>();
            int n = 0;
            foreach (var id in ids)
            {
                var ent = InSpace(c, id);
                if (ent == null || ent is Viewport) continue;
                string lay = PhaseMove(c, ent, codes, bases);
                if (lay != null)
                {
                    n++;
                    var ltr = Layer(c, lay);
                    if (!hid.Contains(lay) && ltr != null && (ltr.IsOff || ltr.IsFrozen)) hid.Add(lay);
                }
                // the attributes of a block reference follow it:
                if (ent is BlockReference br)
                    foreach (ObjectId a in br.AttributeCollection)
                        if (!a.IsErased && c.Tr.GetObject(a, OpenMode.ForRead, false) is AttributeReference att)
                            PhaseMove(c, att, codes, bases);
            }
            if (n > 0)
                c.Msgs.Add("Auto-phase " + c.Code + ": " + n + " object(s) moved to their phase layer."
                           + (hid.Count > 0 ? " Layer off or frozen: " + string.Join(", ", hid) : ""));
            _moved += n;
        }

        // (Reactor>>Dyl:PhaseMove obj ...): the layer of ent in the active phase, made when
        // missing; the new layer, null when it stays on its layer:
        static string PhaseMove(Ctx c, Entity ent, List<string[]> codes, HashSet<string> bases)
        {
            string lay = ent.Layer;
            string to = Phases.Target(lay, c.Code, codes, bases);
            if (to != null && PhaseMake(c, lay, to, Phases.Of(lay, codes), c.Code) && SetLayer(ent, to)) return to;
            return null;
        }

        // (Remote>>Dyl:PhaseMake src new from to): the layer made from its source when missing
        // (the colour of the phase, or of its key when it keeps it; the linetype, lineweight,
        // plot and description of the source); true when the drawing has it:
        static bool PhaseMake(Ctx c, string src, string name, string from, string to)
        {
            if (Layer(c, name) != null) return true;
            var s = Layer(c, src);
            if (s == null) return false;
            try
            {
                var ltr = new LayerTableRecord { Name = name };
                var lt = Layers(c);
                lt.UpgradeOpen();
                lt.Add(ltr);
                c.Tr.AddNewlyCreatedDBObject(ltr, true);
                int keep = LayerKeys.KeepColor(c.Keys, name.Substring(0, Math.Max(1, name.Length - to.Length - 1))) ?? 0;
                ltr.Color = Color.FromColorIndex(ColorMethod.ByAci,
                    (short)(keep != 0 ? keep : Phases.Color(Math.Abs((int)s.Color.ColorIndex), from, to)));
                ltr.LinetypeObjectId = s.LinetypeObjectId;
                ltr.LineWeight = s.LineWeight;
                ltr.IsPlottable = s.IsPlottable;
                ltr.Description = s.Description ?? "";
                c.Msgs.Add("Layer created: " + name + " (phase " + to + ")");
            }
            catch { }
            return Layer(c, name) != null;
        }

        // ---- Auto draw order (was Reactor>>Dyl:DrawOrderRun) ----

        // The new objects go to their level in their space (a layout, or a block definition
        // restacked: Remote>>Dyl:DrawOrderBlock-p) without moving the objects already stacked
        // (Remote>>Dyl:DrawOrderPlace), the levels of their side stacked again when they cannot
        // be placed; after a command that changes layers, the current space is stacked again.
        // True when a block definition changed (the drawing is regenerated):
        static bool DrawOrderRun(Ctx c, List<ObjectId> ids, bool refresh, List<DrawOrder.Rule> rules)
        {
            var spaces = new List<(ObjectId Btr, List<ObjectId> Ids)>();
            // (newest first, as the Lisp kept them)
            for (int i = ids.Count - 1; i >= 0; i--)
            {
                var id = ids[i];
                if (id.IsNull || id.IsErased || !id.IsValid) continue;
                var ent = c.Tr.GetObject(id, OpenMode.ForRead, false) as Entity;
                if (ent == null || ent is Viewport) continue;
                var own = c.Tr.GetObject(ent.OwnerId, OpenMode.ForRead, false) as BlockTableRecord;
                if (own == null || !(Layout(own) || BlockP(own))) continue;
                int k = spaces.FindIndex(s => s.Btr == own.ObjectId);
                if (k < 0) spaces.Add((own.ObjectId, new List<ObjectId> { id }));
                else spaces[k].Ids.Add(id);
            }
            ObjectId cur = ObjectId.Null;
            if (refresh)
            {
                try
                {
                    var lm = LayoutManager.Current;
                    var lo = (Autodesk.AutoCAD.DatabaseServices.Layout)c.Tr.GetObject(lm.GetLayoutId(lm.CurrentLayout), OpenMode.ForRead);
                    cur = lo.BlockTableRecordId;
                    if (!spaces.Any(s => s.Btr == cur)) spaces.Insert(0, (cur, new List<ObjectId>()));
                }
                catch { }
            }
            bool blk = false;
            foreach (var (btr, lst) in spaces)
            {
                var space = (BlockTableRecord)c.Tr.GetObject(btr, OpenMode.ForRead);
                int n;
                if (refresh && btr == cur) n = Stack(c, space, 0, -1, rules);
                else
                {
                    try { n = Place(c, space, lst, rules); }
                    catch
                    {
                        var (top, bot) = Bounds(c, lst, rules);
                        n = Stack(c, space, top, bot, rules);
                    }
                }
                if (n > 0 && !Layout(space)) blk = true;
            }
            return blk;
        }

        static bool Layout(BlockTableRecord b) => L.Wcmatch(L.StrCase(b.Name), "`*MODEL_SPACE,`*PAPER_SPACE*");

        // (Remote>>Dyl:DrawOrderBlock-p blk): a block definition restacked: not a layout, an
        // xref or a block of one, nor an anonymous block but those of the dynamic blocks (*U):
        static bool BlockP(BlockTableRecord b)
        {
            string nam = L.StrCase(b.Name);
            return !b.IsLayout && !b.IsFromExternalReference && !L.Wcmatch(nam, "*|*") && (!L.Wcmatch(nam, "`**") || L.Wcmatch(nam, "`*U*"));
        }

        static int LevelOf(Entity e, List<DrawOrder.Rule> rules) => DrawOrder.LevelOf(e.Layer, Dxf(e), rules);

        static bool In(int o, int? lo, int? hi) => (lo == null || lo <= o) && (hi == null || o <= hi);

        // The objects of the space whose level is between lo and hi, by level
        // (Remote>>Dyl:DrawOrderLevels, Remote>>Dyl:DrawOrderBlockLevels; the viewports of a
        // layout left out):
        static Dictionary<int, ObjectIdCollection> Levels(Ctx c, BlockTableRecord space, int? lo, int? hi, List<DrawOrder.Rule> rules)
        {
            var res = new Dictionary<int, ObjectIdCollection>();
            if (!rules.Any(r => In(r.Level, lo, hi))) return res;
            bool layout = Layout(space);
            foreach (ObjectId id in space)
            {
                if (!(c.Tr.GetObject(id, OpenMode.ForRead, false) is Entity e) || layout && e is Viewport) continue;
                int o = LevelOf(e, rules);
                if (!In(o, lo, hi)) continue;
                if (!res.TryGetValue(o, out var g)) res[o] = g = new ObjectIdCollection();
                g.Add(id);
            }
            return res;
        }

        // The draw order table of the space, made when missing:
        static DrawOrderTable Table(Ctx c, BlockTableRecord space)
        {
            if (!space.IsWriteEnabled) space.UpgradeOpen();
            return (DrawOrderTable)c.Tr.GetObject(space.DrawOrderTableId, OpenMode.ForWrite);
        }

        // (Remote>>Dyl:DrawOrderStack tab top bot rules): the levels above top moved to the top
        // (the lowest first), those at bot and below to the bottom (the highest first); null:
        // that side left. The number of objects moved:
        static int Stack(Ctx c, BlockTableRecord space, int? top, int? bot, List<DrawOrder.Rule> rules)
        {
            int n = 0;
            DrawOrderTable dot = null;
            if (top != null)
            {
                var g = Levels(c, space, top + 1, null, rules);
                foreach (var kv in g.OrderBy(x => x.Key))
                {
                    try { (dot ??= Table(c, space)).MoveToTop(kv.Value); n += kv.Value.Count; } catch { }
                }
            }
            if (bot != null)
            {
                var g = Levels(c, space, null, bot, rules);
                foreach (var kv in g.OrderByDescending(x => x.Key))
                {
                    try { (dot ??= Table(c, space)).MoveToBottom(kv.Value); n += kv.Value.Count; } catch { }
                }
            }
            return n;
        }

        // (Remote>>Dyl:DrawOrderPlace tab lst rules): the new objects of each level, the highest
        // first, put right below the lowest object of the levels above it (left on top when
        // there is none). The number of objects moved; an error is thrown to the caller:
        static int Place(Ctx c, BlockTableRecord space, List<ObjectId> lst, List<DrawOrder.Rule> rules)
        {
            var groups = new Dictionary<int, ObjectIdCollection>();
            foreach (var id in lst)
            {
                int o = LevelOf((Entity)c.Tr.GetObject(id, OpenMode.ForRead, false), rules);
                if (!groups.TryGetValue(o, out var g)) groups[o] = g = new ObjectIdCollection();
                g.Add(id);
            }
            bool layout = Layout(space);
            DrawOrderTable dot = null;
            int n = 0;
            foreach (var kv in groups.OrderByDescending(x => x.Key))
            {
                int o = kv.Key;
                // nothing can be above: no rule gives a higher level
                if (!rules.Any(r => r.Level > o) && (o >= 0 || !layout)) continue;
                dot ??= Table(c, space);
                ObjectId low = ObjectId.Null;
                foreach (ObjectId id in dot.GetFullDrawOrder(0))
                {
                    if (!(c.Tr.GetObject(id, OpenMode.ForRead, false) is Entity e) || layout && e is Viewport) continue;
                    if (LevelOf(e, rules) > o) { low = id; break; }
                }
                if (low.IsNull) continue;
                dot.MoveBelow(kv.Value, low);
                n += kv.Value.Count;
            }
            return n;
        }

        // (Remote>>Dyl:DrawOrderBounds lst rules): the lowest level >= 0 of the new objects, and
        // the highest below 0 (null: none on that side):
        static (int?, int?) Bounds(Ctx c, List<ObjectId> lst, List<DrawOrder.Rule> rules)
        {
            int? top = null, bot = null;
            foreach (var id in lst)
            {
                if (!(c.Tr.GetObject(id, OpenMode.ForRead, false) is Entity e)) continue;
                int o = LevelOf(e, rules);
                if (o >= 0) top = top == null ? o : Math.Min(o, top.Value);
                else bot = bot == null ? o : Math.Max(o, bot.Value);
            }
            return (top, bot);
        }

        // ---- the Lisp side ----

        // The active phase of the drawing of db (null: none):
        static string Phase(Database db) => db != null && _phase.TryGetValue(db, out var p) ? p : null;

        // (Dyl:ReactorsPhase code): the active phase of the drawing the Lisp runs in (nil or "":
        // none), given by Remote>>Dyl:PhaseStatus each time it shows it:
        [LispFunction("Dyl:ReactorsPhase")]
        public object ReactorsPhase(ResultBuffer args)
        {
            var db = HostApplicationServices.WorkingDatabase;
            string code = null;
            if (args != null) foreach (var v in args.AsArray()) { code = v.Value as string; break; }
            if (db != null) _phase[db] = string.IsNullOrEmpty(code) ? null : code;
            return true;
        }

        // (Dyl:ReactorsDrawOrder name): the draw order preset saved in the drawing the Lisp runs
        // in (nil or "": none), given when a drawing starts and when it changes
        // (Remote>>Dyl:DrawOrderPresetSet):
        [LispFunction("Dyl:ReactorsDrawOrder")]
        public object ReactorsDrawOrder(ResultBuffer args)
        {
            var db = HostApplicationServices.WorkingDatabase;
            string name = null;
            if (args != null) foreach (var v in args.AsArray()) { name = v.Value as string; break; }
            if (db != null) _preset[db] = string.IsNullOrEmpty(name) ? null : name;
            return true;
        }

        // (Dyl:Reactors): what the observer did, for Dyl-Diagnostics: ("drawings" n) ("runs" n)
        // ("moved" n) ("depth" n) ("collected" n) ("phase" code) ("error" text):
        [LispFunction("Dyl:Reactors")]
        public ResultBuffer State_(ResultBuffer args)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            State st = null;
            if (doc != null) _docs.TryGetValue(doc, out st);
            var rb = new ResultBuffer();
            void Pair(string k, object v)
            {
                rb.Add(new TypedValue((int)LispDataType.ListBegin));
                rb.Add(new TypedValue((int)LispDataType.Text, k));
                if (v is int i) rb.Add(new TypedValue((int)LispDataType.Int32, i));
                else if (v is string s) rb.Add(new TypedValue((int)LispDataType.Text, s));
                else rb.Add(new TypedValue((int)LispDataType.Nil));
                rb.Add(new TypedValue((int)LispDataType.ListEnd));
            }
            Pair("drawings", _docs.Count);
            Pair("runs", _runs);
            Pair("moved", _moved);
            Pair("depth", st?.Depth ?? 0);
            Pair("collected", (st?.Keys.Count ?? 0) + (st?.Phase.Count ?? 0) + (st?.Order.Count ?? 0));
            Pair("phase", doc != null ? Phase(doc.Database) : null);
            Pair("preset", doc != null && _preset.TryGetValue(doc.Database, out var pr) ? pr : null);
            Pair("error", _fail);
            return rb;
        }
    }
}
