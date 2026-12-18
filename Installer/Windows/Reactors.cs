// Reactors.cs - AggioCad.Windows: the reactors of AggioCad, in C# (Auto layer keys, Auto-phase,
// Auto draw order, Settings sync, the count of Pst-DiagnosticsReactorEvents)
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
//      thawed as Remote>>Agl:LayerKeyLayer makes it (no window asked: *lk:noask*); not the
//      objects of a Lisp command (the Apps put theirs on their own keys), nor of the commands
//      of ObjectKeys.SkipAll;
//   2. Auto-phase (DynalispPhaseAuto): the new objects on a phased layer or on the layer of a
//      key go to the active phase of the drawing (the phase layer made from its source), the
//      attributes of a block reference with it; the objects of a Lisp command when it ends;
//      not those of the commands of DynalispPhaseSkip (Phases.Skip when not set);
//   3. Auto draw order (DynalispDrawOrderAuto): the new objects go to the level of their rule
//      in the draw order preset of the drawing (DrawOrder.Rules), in a block edited too; the
//      objects of a Lisp command when it ends; not those of DynalispDrawOrderSkip;
// all only while the DynALisp reactors are on (DynalispReactors, the master switch of
// Agl-Settings). The settings are read as each command starts: a change in Agl-Settings
// applies to every open drawing at once. What they read (the keys, the phases, the rules) is
// the data of AggioCad.Core (LayerKeys.cs, ObjectKeys.cs, Phases.cs, DrawOrder.cs), checked
// against the Lisp by its witness. The active phase and the draw order preset are kept in the
// drawing by the Lisp (vlax-ldata "agl-layer", Agl:DwgData), which gives them here when they change
// (Agl:ReactorsPhase, Agl:ReactorsDrawOrder).
//
// Settings sync (DynalispSettingsSync): a drawing made current whose settings changed since it
// was last in front (in another drawing, or in the Settings window of the Start page) asks the
// Lisp to apply them (Agl:SetSync, sent to its command line once AutoCAD waits for a command);
// a drawing made current while Settings sync is off applies, once it is turned on, what
// changed meanwhile. The count of the events of a drawing for Pst-DiagnosticsReactorEvents
// (Agl:ReactorEvents) is made here too, for a moment.
//
// An error never stops the commands: it is kept for Agl-Diagnostics ((Agl:Reactors)).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AggioCad.Core.Data;
using AggioCad.Diagnostics;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using L = AggioCad.Core.Data.Lisp;

// Its Lisp functions (Agl:ReactorsPhase, Agl:ReactorsDrawOrder, Agl:Reactors, Agl:ReactorEvents)
// are defined only for a class named here:
[assembly: CommandClass(typeof(AggioCad.Windows.Reactors))]

namespace AggioCad.Windows
{
    public class Reactors
    {
        private static readonly Dictionary<Document, State> _docs = new Dictionary<Document, State>();

        /// <summary>
        /// The active phase of each drawing, as the Lisp gave it (null: none):
        /// </summary>
        private static readonly Dictionary<Database, string> _phase = new Dictionary<Database, string>();

        /// <summary>
        /// The draw order preset saved in each drawing, as the Lisp gave it (null: none):
        /// </summary>
        private static readonly Dictionary<Database, string> _preset = new Dictionary<Database, string>();

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        private static readonly int Started = Steps.Name("reactors: command started");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        private static readonly int Added = Steps.Name("reactors: objects added noted");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        private static readonly int Ended = Steps.Name("reactors: end of command (keys, phase, draw order)");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        private static readonly int Restacked = Steps.Name("reactors: end of command, space restacked (a command that changes layers)");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        private static readonly int Regenerated = Steps.Name("reactors: regeneration after draw order");

        /// <summary>
        /// The steps timed for DIAG-RECORD (Steps.cs):
        /// </summary>
        private static readonly int Switched = Steps.Name("reactors: drawing switched (settings sync)");

        private static string _fail;
        private static int _runs;
        private static int _moved;
        /// <summary>
        /// Once AutoCAD waits for a command in the drawing in front, its Agl:SetSync runs (only
        /// what changed is applied: DS:synced, SV:synced, *agl:prepsynced* of AggioCad.mnl):
        /// </summary>
        private static bool _idle;

        /// <summary>
        /// ---- the count of Pst-DiagnosticsReactorEvents ----
        /// </summary>
        private static Document _evDoc;

        private static Dictionary<string, int> _evCounts;
        private static DateTime _evT0;
        public static void Init()
        {
            Steps.Publish("reactors");
            try
            {
                var dm = AcApp.DocumentManager;
                dm.DocumentCreated += (a, b) => Hook(b.Document);
                dm.DocumentToBeDestroyed += (a, b) => Unhook(b.Document);
                dm.DocumentBecameCurrent += (a, b) => Guard(() => Steps.Time(Switched, () => SyncCurrent(b.Document)));
                dm.DocumentToBeDeactivated += (a, b) => Guard(() => Steps.Time(Switched, () => SyncLeave(b.Document)));
                foreach (Document d in dm) Hook(d);
            }
            catch (System.Exception e) { _fail = "starting: " + e.Message; }
        }

        /// <summary>
        /// (Agl:ReactorEvents "Start"): count the events of the drawing in front from now on (T).
        /// (Agl:ReactorEvents "Stop"): stop, (ms ("event" . count) ...), nil when no count ran.
        /// (Agl:ReactorEvents): T while a count runs in the drawing in front.
        /// </summary>
        [LispFunction("Agl:ReactorEvents")]
        public object ReactorEvents(ResultBuffer args)
        {
            string what = null;
            if (args != null) foreach (var v in args.AsArray()) { what = v.Value as string; break; }
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            switch ((what ?? "").ToUpperInvariant())
            {
                case "START":
                    if (doc == null) return null;
                    EvStart(doc);
                    return true;
                case "STOP":
                    var r = EvStop();
                    if (r == null) return null;
                    var rb = new ResultBuffer(new TypedValue((int)LispDataType.ListBegin),
                                              new TypedValue((int)LispDataType.Int32, r.Value.Item1));
                    foreach (var p in r.Value.Item2)
                    {
                        rb.Add(new TypedValue((int)LispDataType.ListBegin));
                        rb.Add(new TypedValue((int)LispDataType.Text, p.Key));
                        rb.Add(new TypedValue((int)LispDataType.Int32, p.Value));
                        rb.Add(new TypedValue((int)LispDataType.DottedPair));
                    }

                    rb.Add(new TypedValue((int)LispDataType.ListEnd));
                    return rb;
                default:
                    return _evDoc != null && _evDoc == doc ? (object)true : null;
            }
        }

        /// <summary>
        /// (Agl:ReactorsPhase code): the active phase of the drawing the Lisp runs in (nil or "":
        /// none), given by Remote&gt;&gt;Agl:PhaseStatus each time it shows it:
        /// </summary>
        [LispFunction("Agl:ReactorsPhase")]
        public object ReactorsPhase(ResultBuffer args)
        {
            var db = HostApplicationServices.WorkingDatabase;
            string code = null;
            if (args != null) foreach (var v in args.AsArray()) { code = v.Value as string; break; }
            if (db != null) _phase[db] = string.IsNullOrEmpty(code) ? null : code;
            return true;
        }

        /// <summary>
        /// (Agl:ReactorsDrawOrder name): the draw order preset saved in the drawing the Lisp runs
        /// in (nil or "": none), given when a drawing starts and when it changes
        /// (Remote&gt;&gt;Agl:DrawOrderPresetSet):
        /// </summary>
        [LispFunction("Agl:ReactorsDrawOrder")]
        public object ReactorsDrawOrder(ResultBuffer args)
        {
            var db = HostApplicationServices.WorkingDatabase;
            string name = null;
            if (args != null) foreach (var v in args.AsArray()) { name = v.Value as string; break; }
            if (db != null) _preset[db] = string.IsNullOrEmpty(name) ? null : name;
            return true;
        }

        /// <summary>
        /// (Agl:Reactors): what the observer did, for Agl-Diagnostics: ("drawings" n) ("runs" n)
        /// ("moved" n) ("depth" n) ("collected" n) ("phase" code) ("preset" name) ("sync" state)
        /// ("error" text):
        /// </summary>
        [LispFunction("Agl:Reactors")]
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
            Pair("sync", st == null ? null : st.Pending ? "pending" : st.Behind ? "behind" : "up to date");
            Pair("error", _fail);
            return rb;
        }

        /// <summary>
        /// The active phase of a drawing as the Lisp last gave it (the Display wheel, Wheel.cs):
        /// </summary>
        internal static string PhaseOf(Database db) => Phase(db);

        private static string Env(string name) => StartPage.Env(name);

        private static bool On(string name) => Env(name) == "1";

        private static bool ReactorsOn() => On("DynalispReactors");

        private static void Hook(Document doc)
        {
            try
            {
                if (doc == null || _docs.ContainsKey(doc)) return;
                _docs[doc] = new State { Stamp = Stamp() };
                doc.CommandWillStart += (a, e) => Guard(() => Steps.Time(Started, () => CmdStart(doc, e.GlobalCommandName)));
                doc.CommandEnded += (a, e) => Guard(() => CmdEnd(doc));
                doc.CommandCancelled += (a, e) => Guard(() => CmdEnd(doc));
                doc.CommandFailed += (a, e) => Guard(() => CmdEnd(doc));
                doc.LispWillStart += (a, e) => Guard(() => LispStart(doc));
                doc.LispEnded += (a, e) => Guard(() => LispEnd(doc));
                doc.LispCancelled += (a, e) => Guard(() => LispEnd(doc));
            }
            catch (System.Exception e) { _fail = "watching a drawing: " + e.Message; }
        }

        private static void Unhook(Document doc)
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

        private static void Guard(Action a)
        {
            try { a(); }
            catch (System.Exception e) { _fail = e.Message; }
        }

        // ---- the commands ----

        /// <summary>
        /// (Agl:CmdTop-p cmd): no other command runs (CMDNAMES empty, or cmd alone), so a count
        /// left above 0 by an end not received starts again:
        /// </summary>
        private static bool Top(string cmd)
        {
            string cur = "";
            try { cur = Convert.ToString(AcApp.GetSystemVariable("CMDNAMES"), CultureInfo.InvariantCulture) ?? ""; } catch { }
            return cur == "" || L.SameCase(cur, cmd);
        }

        private static void CmdStart(Document doc, string name)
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

        private static void CmdEnd(Document doc)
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

        /// <summary>
        /// The settings of the reactors (all off while the DynALisp reactors are):
        /// </summary>
        private static void ReadSettings(State st)
        {
            bool on = ReactorsOn();
            st.KeysAuto = on && On("DynalispObjectKeys");
            st.PhaseAuto = on && On("DynalispPhaseAuto");
            st.OrderAuto = on && On("DynalispDrawOrderAuto");
        }

        /// <summary>
        /// A Lisp command: its objects are left to the Apps by Auto layer keys, and go to their
        /// phase when it ends:
        /// </summary>
        private static void LispStart(Document doc)
        {
            if (!_docs.TryGetValue(doc, out var st)) return;
            st.Lisp = true;
            ReadSettings(st);
            Watch(doc, st, st.PhaseAuto || st.OrderAuto);
        }

        private static void LispEnd(Document doc)
        {
            if (!_docs.TryGetValue(doc, out var st)) return;
            st.Lisp = false;
            st.Depth = 0;
            st.KeysOff = st.PhaseOff = st.OrderOff = false;
            st.Keys.Clear();
            Watch(doc, st, false);
            Run(doc, st, false);
        }

        /// <summary>
        /// The drawing watched for the objects added only while a command runs:
        /// </summary>
        private static void Watch(Document doc, State st, bool on)
        {
            if (st.Watching == on) return;
            st.Watching = on;
            var db = doc.Database;
            db.ObjectAppended -= Appended;
            if (on) db.ObjectAppended += Appended;
        }

        private static void Appended(object sender, ObjectEventArgs e)
        {
            long t0 = Steps.Begin();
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
            finally { Steps.End(Added, t0); }
        }

        /// <summary>
        /// ---- the end of a command: everything in one go ----
        /// </summary>
        private static void Run(Document doc, State st, bool keys)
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
            int step = orderRef ? Restacked : Ended;
            long t0 = Steps.Begin();
            try
            {
                var b = AggioCad.Core.Plugin.BundleOf(Path.Combine(StartPage.Root(), "Contents"));
                var lkeys = LayerKeys.Read(b);
                using (doc.LockDocument())
                using (var tr = doc.Database.TransactionManager.StartTransaction())
                {
                    var ctx = new Ctx
                    {
                        Db = doc.Database, Tr = tr, St = st, Keys = lkeys, Msgs = msgs,
                                        Auto = st.PhaseAuto, Code = code
                    };
                    if (keyIds.Count > 0) ObjectKeysRun(ctx, keyIds, ObjectKeys.Read(b));
                    if (code != null && phaseIds.Count > 0)
                        PhaseRun(ctx, phaseIds, Phases.List(b, AggioCad.Core.Data.Settings.LangAcad(HostApplicationServices.Current.UserRegistryProductRootKey)));
                    if (orderIds.Count > 0 || orderRef)
                    {
                        _preset.TryGetValue(doc.Database, out var dwg);
                        regen = DrawOrderRun(ctx, orderIds, orderRef, DrawOrder.Rules(b, dwg, Env("DynalispDrawOrderPreset")));
                    }

                    tr.Commit();
                }

                Steps.End(step, t0);
                t0 = 0;
                if (regen) Steps.Time(Regenerated, () => doc.Editor.Regen());
                _runs++;
            }
            catch (System.Exception e) { _fail = "the end of " + st.Cmd + ": " + e.Message; }
            finally { st.Busy = false; Steps.End(step, t0); }
            foreach (var m in msgs) doc.Editor.WriteMessage("\n" + m);
        }

        /// <summary>
        /// The entity of id, null when erased or not in model space or a layout (a block
        /// definition, Reactor&gt;&gt;Dyl:PhaseInSpace-p):
        /// </summary>
        private static Entity InSpace(Ctx c, ObjectId id)
        {
            if (id.IsNull || id.IsErased || !id.IsValid) return null;
            var ent = c.Tr.GetObject(id, OpenMode.ForRead, false) as Entity;
            if (ent == null) return null;
            var own = c.Tr.GetObject(ent.OwnerId, OpenMode.ForRead, false) as BlockTableRecord;
            return own != null && L.Wcmatch(L.StrCase(own.Name), "`*MODEL_SPACE,`*PAPER_SPACE*") ? ent : null;
        }

        private static string Dxf(DBObject o) => o.GetRXClass().DxfName ?? "";

        private static bool SetLayer(Entity ent, string lay)
        {
            try
            {
                if (!ent.IsWriteEnabled) ent.UpgradeOpen();
                ent.Layer = lay;
                return true;
            }
            catch { return false; }
        }

        /// <summary>
        /// ---- Auto layer keys (Reactor&gt;&gt;Dyl:ObjectKeysRun) ----
        /// </summary>
        private static void ObjectKeysRun(Ctx c, List<ObjectId> ids, List<string[]> kinds)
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

        /// <summary>
        /// ---- the layers of the keys (Remote&gt;&gt;Agl:LayerKeyLayer, from a reactor) ----
        /// </summary>
        private static LayerTable Layers(Ctx c) => (LayerTable)c.Tr.GetObject(c.Db.LayerTableId, OpenMode.ForRead);

        private static LayerTableRecord Layer(Ctx c, string name, OpenMode mode = OpenMode.ForRead)
        {
            var lt = Layers(c);
            return lt.Has(name) ? (LayerTableRecord)c.Tr.GetObject(lt[name], mode) : null;
        }

        /// <summary>
        /// The layer of a key, made with its values when the drawing does not have it, in the
        /// active phase while auto-phase is on; an existing layer that differs from its key
        /// updated only when that answer is remembered (no window from here); thawed and turned
        /// on. The current layer when it cannot be made. An AEC key as shipped is given its own
        /// layer: the layer key style of the drawing needs a command (Remote&gt;&gt;Agl:LayerKeyAecLayer):
        /// </summary>
        private static string KeyLayer(Ctx c, string key)
        {
            var def = LayerKeys.Get(c.Keys, key);
            var rec = LayerKeys.InDrawing(def ?? new[] { L.StrCase(key), key, "7", "CONTINUOUS", "Default", "1", "", "0", "" },
                                          c.Auto, c.Code);
            if (Layer(c, rec[1]) == null)
            {
                if (def == null) c.Msgs.Add("Layer key " + key + " is not defined (see Agl-LayerKeys): layer " + key + " is used.");
                if (L.Snvalid(rec[1])) Make(c, rec);
                c.St.Checked.Add(Checked(rec));
            }
            else if (def != null)
            {
                Check(c, rec);
            }

            string lay = Layer(c, rec[1]) != null ? rec[1] : Convert.ToString(AcApp.GetSystemVariable("CLAYER"), CultureInfo.InvariantCulture);
            Thaw(c, lay);
            return lay;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyProps lay rec): the colour, linetype (loaded from acad.lin or
        /// acadiso.lin when the drawing does not have it), lineweight and plot of the key:
        /// </summary>
        private static void Props(Ctx c, LayerTableRecord ltr, string[] rec)
        {
            var lts = (LinetypeTable)c.Tr.GetObject(c.Db.LinetypeTableId, OpenMode.ForRead);
            if (!lts.Has(rec[3]))
            {
                try
                {
                    string file = HostApplicationServices.Current.FindFile(
                        Convert.ToInt32(AcApp.GetSystemVariable("MEASUREMENT"), CultureInfo.InvariantCulture) == 1 ? "acadiso.lin" : "acad.lin", c.Db, FindFileHint.Default);
                    if (!string.IsNullOrEmpty(file)) c.Db.LoadLineTypeFile(rec[3], file);
                }
                catch { }
            }

            ltr.Color = Color.FromColorIndex(ColorMethod.ByAci, (short)L.Atoi(rec[2]));
            if (lts.Has(rec[3])) ltr.LinetypeObjectId = lts[rec[3]];
            ltr.LineWeight = (LineWeight)LayerKeys.Lw(rec);
            ltr.IsPlottable = rec[5] == "1";
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyMake rec):
        /// </summary>
        private static void Make(Ctx c, string[] rec)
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

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyChecked rec):
        /// </summary>
        private static string Checked(string[] rec) =>
            string.Join("\u001f", L.StrCase(rec[1]), rec[2], L.StrCase(rec[3]), rec[4], rec[5]);

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyDiffs rec), only whether it differs:
        /// </summary>
        private static bool Differs(Ctx c, string[] rec)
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

        /// <summary>
        /// (Agl:LayerKeyCheck rec) from a reactor: a layer that differs from its key is
        /// updated or kept as the answer remembered says, else left to be asked by an App:
        /// </summary>
        private static void Check(Ctx c, string[] rec)
        {
            string nam = Checked(rec);
            if (c.St.Checked.Contains(nam)) return;
            if (!Differs(c, rec) || (On("DynalispLayerKeyKeep") && !On("DynalispLayerKeyUpdate"))) { c.St.Checked.Add(nam); return; }
            if (!On("DynalispLayerKeyUpdate")) return;
            c.St.Checked.Add(nam);
            try
            {
                Props(c, Layer(c, rec[1], OpenMode.ForWrite), rec);
                c.Msgs.Add("Layer updated to its layer key " + rec[0] + ": " + rec[1] + ".");
            }
            catch { c.Msgs.Add("--> The layer " + rec[1] + " could not be updated to its layer key " + rec[0] + "."); }
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:LayerKeyThaw lay), without the regeneration (from a reactor):
        /// </summary>
        private static void Thaw(Ctx c, string lay)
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

        /// <summary>
        /// ---- Auto-phase (Reactor&gt;&gt;Dyl:PhaseRun) ----
        /// </summary>
        private static void PhaseRun(Ctx c, List<ObjectId> ids, List<string[]> codes)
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
                {
                    foreach (ObjectId a in br.AttributeCollection)
                    {
                        if (!a.IsErased && c.Tr.GetObject(a, OpenMode.ForRead, false) is AttributeReference att)
                            PhaseMove(c, att, codes, bases);
                    }
                }
            }

            if (n > 0)
            {
                c.Msgs.Add("Auto-phase " + c.Code + ": " + n + " object(s) moved to their phase layer."
                           + (hid.Count > 0 ? " Layer off or frozen: " + string.Join(", ", hid) : ""));
            }

            _moved += n;
        }

        /// <summary>
        /// (Reactor&gt;&gt;Dyl:PhaseMove obj ...): the layer of ent in the active phase, made when
        /// missing; the new layer, null when it stays on its layer:
        /// </summary>
        private static string PhaseMove(Ctx c, Entity ent, List<string[]> codes, HashSet<string> bases)
        {
            string lay = ent.Layer;
            string to = Phases.Target(lay, c.Code, codes, bases);
            if (to != null && PhaseMake(c, lay, to, Phases.Of(lay, codes), c.Code) && SetLayer(ent, to)) return to;
            return null;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:PhaseMake src new from to): the layer made from its source when missing
        /// (the colour of the phase, or of its key when it keeps it; the linetype, lineweight,
        /// plot and description of the source); true when the drawing has it:
        /// </summary>
        private static bool PhaseMake(Ctx c, string src, string name, string from, string to)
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

        /// <summary>
        /// The new objects go to their level in their space (a layout, or a block definition
        /// restacked: Remote&gt;&gt;Agl:DrawOrderBlock-p) without moving the objects already stacked
        /// (Remote&gt;&gt;Agl:DrawOrderPlace), the levels of their side stacked again when they cannot
        /// be placed; after a command that changes layers, the current space is stacked again.
        /// True when a block definition changed (the drawing is regenerated):
        /// </summary>
        private static bool DrawOrderRun(Ctx c, List<ObjectId> ids, bool refresh, List<DrawOrder.Rule> rules)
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
                if (refresh && btr == cur)
                {
                    n = Stack(c, space, 0, -1, rules);
                }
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

        private static bool Layout(BlockTableRecord b) => L.Wcmatch(L.StrCase(b.Name), "`*MODEL_SPACE,`*PAPER_SPACE*");

        /// <summary>
        /// (Remote&gt;&gt;Agl:DrawOrderBlock-p blk): a block definition restacked: not a layout, an
        /// xref or a block of one, nor an anonymous block but those of the dynamic blocks (*U):
        /// </summary>
        private static bool BlockP(BlockTableRecord b)
        {
            string nam = L.StrCase(b.Name);
            return !b.IsLayout && !b.IsFromExternalReference && !L.Wcmatch(nam, "*|*") && (!L.Wcmatch(nam, "`**") || L.Wcmatch(nam, "`*U*"));
        }

        private static int LevelOf(Entity e, List<DrawOrder.Rule> rules) => DrawOrder.LevelOf(e.Layer, Dxf(e), rules);

        private static bool In(int o, int? lo, int? hi) => (lo == null || lo <= o) && (hi == null || o <= hi);

        /// <summary>
        /// The objects of the space whose level is between lo and hi, by level
        /// (Remote&gt;&gt;Agl:DrawOrderLevels, Remote&gt;&gt;Agl:DrawOrderBlockLevels; the viewports of a
        /// layout left out):
        /// </summary>
        private static Dictionary<int, ObjectIdCollection> Levels(Ctx c, BlockTableRecord space, int? lo, int? hi, List<DrawOrder.Rule> rules)
        {
            var res = new Dictionary<int, ObjectIdCollection>();
            if (!rules.Any(r => In(r.Level, lo, hi))) return res;
            bool layout = Layout(space);
            foreach (ObjectId id in space)
            {
                if (!(c.Tr.GetObject(id, OpenMode.ForRead, false) is Entity e) || (layout && e is Viewport)) continue;
                int o = LevelOf(e, rules);
                if (!In(o, lo, hi)) continue;
                if (!res.TryGetValue(o, out var g)) res[o] = g = new ObjectIdCollection();
                g.Add(id);
            }

            return res;
        }

        /// <summary>
        /// The draw order table of the space, made when missing:
        /// </summary>
        private static DrawOrderTable Table(Ctx c, BlockTableRecord space)
        {
            if (!space.IsWriteEnabled) space.UpgradeOpen();
            return (DrawOrderTable)c.Tr.GetObject(space.DrawOrderTableId, OpenMode.ForWrite);
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:DrawOrderStack tab top bot rules): the levels above top moved to the top
        /// (the lowest first), those at bot and below to the bottom (the highest first); null:
        /// that side left. The number of objects moved:
        /// </summary>
        private static int Stack(Ctx c, BlockTableRecord space, int? top, int? bot, List<DrawOrder.Rule> rules)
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

        /// <summary>
        /// (Remote&gt;&gt;Agl:DrawOrderPlace tab lst rules): the new objects of each level, the highest
        /// first, put right below the lowest object of the levels above it (left on top when
        /// there is none). The number of objects moved; an error is thrown to the caller:
        /// </summary>
        private static int Place(Ctx c, BlockTableRecord space, List<ObjectId> lst, List<DrawOrder.Rule> rules)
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
                    if (!(c.Tr.GetObject(id, OpenMode.ForRead, false) is Entity e) || (layout && e is Viewport)) continue;
                    if (LevelOf(e, rules) > o) { low = id; break; }
                }

                if (low.IsNull) continue;
                dot.MoveBelow(kv.Value, low);
                n += kv.Value.Count;
            }

            return n;
        }

        /// <summary>
        /// (Remote&gt;&gt;Agl:DrawOrderBounds lst rules): the lowest level &gt;= 0 of the new objects, and
        /// the highest below 0 (null: none on that side):
        /// </summary>
        private static (int?, int?) Bounds(Ctx c, List<ObjectId> lst, List<DrawOrder.Rule> rules)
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

        // ---- Settings sync ----

        /// <summary>
        /// Every Dynalisp* user setting, as one text: it changes with any of them.
        /// </summary>
        private static string Stamp()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(HostApplicationServices.Current.UserRegistryProductRootKey + @"\FixedProfile\General"))
                {
                    if (key == null) return "";
                    return string.Join("\n", key.GetValueNames()
                        .Where(n => n.StartsWith("Dynalisp", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                        .Select(n => n + "=" + key.GetValue(n)));
                }
            }
            catch { return null; }
        }

        /// <summary>
        /// A drawing made current: settings changed since it was last in front are applied by
        /// the Lisp, when Settings sync is on (else it is behind until they are):
        /// </summary>
        private static void SyncCurrent(Document doc)
        {
            if (doc == null || !_docs.TryGetValue(doc, out var st)) return;
            var now = Stamp();
            if (now == null || now == st.Stamp) { st.Behind = false; return; }
            if (ReactorsOn() && On("DynalispSettingsSync"))
            {
                st.Pending = true;
                IdleOn(true);
            }
            else
            {
                st.Behind = true;
            }
        }

        /// <summary>
        /// A drawing that leaves the front: what changed while it was in front was its own
        /// (saved there), unless it is behind:
        /// </summary>
        private static void SyncLeave(Document doc)
        {
            if (doc == null || !_docs.TryGetValue(doc, out var st) || st.Behind || st.Pending) return;
            st.Stamp = Stamp() ?? st.Stamp;
        }

        private static void IdleOn(bool on)
        {
            if (on == _idle) return;
            if (on) AcApp.Idle += SyncIdle; else AcApp.Idle -= SyncIdle;
            _idle = on;
        }

        private static void SyncIdle(object sender, EventArgs e)
        {
            Steps.Time(Switched, () => Guard(() =>
            {
                var doc = AcApp.DocumentManager.MdiActiveDocument;
                if (doc == null || !_docs.TryGetValue(doc, out var st) || !st.Pending)
                {
                    // a drawing left before AutoCAD waited asks again when it comes back:
                    foreach (var s in _docs.Values) if (s.Pending) { s.Pending = false; s.Behind = true; }
                    IdleOn(false);
                    return;
                }

                if (!doc.Editor.IsQuiescent) return;
                IdleOn(false);
                st.Pending = false;
                st.Behind = false;
                st.Stamp = Stamp() ?? st.Stamp;
                doc.SendStringToExecute("(if Agl:SetSync (Agl:SetSync))\n", false, false, false);
            }));
        }

        private static void EvInc(string key)
        {
            if (_evCounts == null) return;
            _evCounts.TryGetValue(key, out var n);
            _evCounts[key] = n + 1;
        }

        private static string EvType(DBObject o)
        {
            try { var n = o?.GetRXClass()?.DxfName; return string.IsNullOrEmpty(n) ? "?" : n; }
            catch { return "?"; }
        }

        private static void EvAppended(object s, ObjectEventArgs e) => EvInc("objectAppended " + EvType(e.DBObject));

        private static void EvModified(object s, ObjectEventArgs e) => EvInc("objectModified " + EvType(e.DBObject));

        private static void EvErased(object s, ObjectErasedEventArgs e) { if (e.Erased) EvInc("objectErased"); }

        private static void EvCommand(object s, CommandEventArgs e) => EvInc("commandWillStart " + e.GlobalCommandName);

        private static void EvLisp(object s, LispWillStartEventArgs e) => EvInc("lispWillStart");

        private static void EvSysVar(object s, Autodesk.AutoCAD.ApplicationServices.SystemVariableChangedEventArgs e) => EvInc("sysVarChanged " + e.Name);

        private static void EvStart(Document doc)
        {
            EvStop();
            _evDoc = doc;
            _evCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            _evT0 = DateTime.UtcNow;
            var db = doc.Database;
            db.ObjectAppended += EvAppended;
            db.ObjectModified += EvModified;
            db.ObjectErased += EvErased;
            doc.CommandWillStart += EvCommand;
            doc.LispWillStart += EvLisp;
            AcApp.SystemVariableChanged += EvSysVar;
        }

        /// <summary>
        /// The time and the counts, the most frequent first (null: no count ran):
        /// </summary>
        private static (int, List<KeyValuePair<string, int>>)? EvStop()
        {
            if (_evDoc == null) return null;
            var res = ((int)(DateTime.UtcNow - _evT0).TotalMilliseconds,
                       _evCounts.OrderByDescending(p => p.Value).ToList());
            try
            {
                var db = _evDoc.Database;
                db.ObjectAppended -= EvAppended;
                db.ObjectModified -= EvModified;
                db.ObjectErased -= EvErased;
                _evDoc.CommandWillStart -= EvCommand;
                _evDoc.LispWillStart -= EvLisp;
            }
            catch { }
            AcApp.SystemVariableChanged -= EvSysVar;
            _evDoc = null;
            _evCounts = null;
            return res;
        }

        // ---- the Lisp side ----

        /// <summary>
        /// The active phase of the drawing of db (null: none):
        /// </summary>
        private static string Phase(Database db) => db != null && _phase.TryGetValue(db, out var p) ? p : null;

        /// <summary>
        /// What is followed of each drawing:
        /// </summary>
        private sealed class State
        {
            public readonly List<ObjectId> Keys = new List<ObjectId>(), Phase = new List<ObjectId>(), Order = new List<ObjectId>();
            public int Depth;            // commands running (a transparent one nested)
            public bool Lisp;            // a Lisp command runs
            public string Cmd = "";      // the outer command (capitals)
            public bool KeysAuto;
            public bool PhaseAuto;
            public bool OrderAuto; // the settings, read as the outer command starts
            public bool KeysOff;
            public bool PhaseOff;
            public bool OrderOff;    // the outer command is one they skip
            public bool OrderRef;                       // a command that changes layers ran: restack
            public bool Busy;            // the objects are moved: what is added is not collected
            public bool Watching;
            public readonly HashSet<string> Checked = new HashSet<string>(StringComparer.Ordinal);
            public string Stamp;         // the settings when the drawing was last in front (Settings sync)
            public bool Behind;          // made current with settings changed and Settings sync off
            public bool Pending;         // Agl:SetSync to send once AutoCAD waits
        }

        private sealed class Ctx
        {
            public Database Db;
            public Transaction Tr;
            public State St;
            public List<string[]> Keys;
            public List<string> Msgs;
            public bool Auto;
            public string Code;
        }
    }
}
