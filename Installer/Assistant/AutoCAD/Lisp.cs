// Lisp.cs - DynALisp.Assistant: the calls of the tools to Lisp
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
// The Lisp functions a tool calls, made callable by vl-acad-defun, called with
// Application.Invoke on the main thread, in the command context of AutoCAD (Host.InCommand),
// so never while a command runs:
//   - the function of an extension (Extensions.cs), (fn op args), through
//     (AggioLabs:Call fn op text) of AggioLabs.Assistant.lsp, the arguments given as the text
//     of a Lisp expression (AutoLISP refuses a dotted pair inside the arguments of Invoke):
//     DynALisp gives Remote>>Dyl:AssistantCall of Modules\Dynalisp\Remote\Dyl-Assistant.lsp;
//   - (AggioLabs:Eval code) of AggioLabs.Assistant.lsp, loaded in each drawing with the
//     plugin, for run_lisp (Eval).
//
//   arguments  a string, a number, true / false (T / nil), null (nil), a list (a Lisp list),
//              an object (Dictionary) a list of pairs (("key" . value) ...), a value that is a
//              list or an object as ("key" item ...), so (cdr (assoc "key" args)) reads it
//   answer     a list of pairs (("key" . value) ...) is a JSON object, any other list an array,
//              T true, nil null; (("error" . message)) a ToolError with that message

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using CoreApp = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace DynALisp.Assistant
{
    static class Lisp
    {
        const string EvalFunction = "AGGIOLABS:EVAL", CallFunction = "AGGIOLABS:CALL";

        // (fn op args) of an extension, in the command context or a Lisp function only; who
        // names the extension in the error when it does not answer. The arguments go as the
        // text of a Lisp expression, read by (AggioLabs:Call fn op text) of
        // AggioLabs.Assistant.lsp: AutoLISP refuses a dotted pair inside the arguments of
        // Application.Invoke ("extra :LE element in reslist").
        public static object Call(string fn, string who, string op, object args)
        {
            ResultBuffer res;
            using (var rb = new ResultBuffer())
            {
                rb.Add(new TypedValue((int)LispDataType.Text, CallFunction));
                rb.Add(new TypedValue((int)LispDataType.Text, fn));
                rb.Add(new TypedValue((int)LispDataType.Text, op));
                rb.Add(new TypedValue((int)LispDataType.Text, Text(args)));
                try { res = CoreApp.Invoke(rb); }
                catch (System.Exception e)
                {
                    throw new ToolError("The Lisp side of " + who + " did not answer (" + e.Message + "): it may not be loaded in this drawing.");
                }
            }
            if (res == null)
                throw new ToolError("The Lisp side of " + who + " gave no answer: an AutoLISP error, written on the command line of AutoCAD.");
            return Answer(res);
        }

        // (AggioLabs:Eval code): the value of the AutoLISP code, as ("value" . text), in the
        // command context only.
        public static object Eval(string code)
        {
            ResultBuffer res;
            using (var rb = new ResultBuffer())
            {
                rb.Add(new TypedValue((int)LispDataType.Text, EvalFunction));
                rb.Add(new TypedValue((int)LispDataType.Text, code ?? ""));
                try { res = CoreApp.Invoke(rb); }
                catch (System.Exception e)
                {
                    throw new ToolError("AutoLISP could not be run (" + e.Message + "): AggioLabs.Assistant.lsp is not loaded in this drawing.");
                }
            }
            return Answer(res);
        }

        // The arguments of a Lisp function, each one read as a value (a list of pairs an
        // object): a list, empty without arguments.
        public static List<object> Args(ResultBuffer rb)
        {
            if (rb == null) return new List<object>();
            var a = rb.AsArray();
            int i = 0;
            var l = new List<object>();
            while (i < a.Length) l.Add(Shape(Item(a, ref i)));
            return l;
        }

        static object Answer(ResultBuffer res)
        {
            object v;
            using (res) v = res == null ? null : Read(res.AsArray());
            if (v is Dictionary<string, object> d && d.Count == 1 && d.TryGetValue("error", out var err))
                throw new ToolError(Convert.ToString(err, CultureInfo.InvariantCulture));
            return v;
        }

        // ---- to Lisp ----------------------------------------------------------------

        // The text of a value as AutoLISP reads it: a string, a number, T or nil, a list
        // (item ...), an object (("key" . value) ...), a value of an object that is a list or
        // an object ("key" item ...), null or false ("key").
        public static string Text(object v)
        {
            var sb = new StringBuilder();
            Write(sb, v);
            return sb.ToString();
        }

        static void Write(StringBuilder sb, object v)
        {
            switch (v)
            {
                case null: sb.Append("nil"); break;
                case string s: Quote(sb, s); break;
                case bool b: sb.Append(b ? "T" : "nil"); break;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l:
                    if (l >= int.MinValue && l <= int.MaxValue) sb.Append(l.ToString(CultureInfo.InvariantCulture));
                    else Real(sb, l);
                    break;
                case double d: Real(sb, d); break;
                case float f: Real(sb, f); break;
                case decimal m: Real(sb, (double)m); break;
                case Dictionary<string, object> o:
                    if (o.Count == 0) { sb.Append("nil"); break; }
                    sb.Append('(');
                    foreach (var kv in o) Pair(sb, kv.Key, kv.Value);
                    sb.Append(')');
                    break;
                case IEnumerable e:
                    var items = new List<object>();
                    foreach (var x in e) items.Add(x);
                    if (items.Count == 0) { sb.Append("nil"); break; }
                    sb.Append('(');
                    for (int k = 0; k < items.Count; k++)
                    {
                        if (k > 0) sb.Append(' ');
                        Write(sb, items[k]);
                    }
                    sb.Append(')');
                    break;
                default: Quote(sb, Convert.ToString(v, CultureInfo.InvariantCulture)); break;
            }
        }

        static void Pair(StringBuilder sb, string key, object v)
        {
            sb.Append('(');
            Quote(sb, key);
            if (v is Dictionary<string, object> o)
                foreach (var kv in o) { sb.Append(' '); Pair(sb, kv.Key, kv.Value); }
            else if (v is IEnumerable e && !(v is string))
                foreach (var x in e) { sb.Append(' '); Write(sb, x); }
            else if (v == null || (v is bool f && !f)) { }
            else { sb.Append(" . "); Write(sb, v); }
            sb.Append(')');
        }

        // A real with its point, never an exponent (1.0, 0.000015).
        static void Real(StringBuilder sb, double d)
        {
            if (double.IsNaN(d) || double.IsInfinity(d)) { sb.Append("nil"); return; }
            var t = d.ToString("0.0###############", CultureInfo.InvariantCulture);
            sb.Append(t);
        }

        static void Quote(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (var c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\x1b': sb.Append("\\e"); break;
                    default: sb.Append(c); break;
                }
            }
            sb.Append('"');
        }

        // ---- from Lisp --------------------------------------------------------------

        // A Lisp list as read: its items, and the cdr of a dotted pair (("a" . 1): a, then 1).
        sealed class LList
        {
            public readonly List<object> Items = new List<object>();
            public bool Dotted;
            public object Tail;
        }

        static object Read(TypedValue[] a)
        {
            int i = 0;
            var all = new List<object>();
            while (i < a.Length) all.Add(Item(a, ref i));
            return Shape(all.Count == 1 ? all[0] : ToList(all));
        }

        static LList ToList(List<object> items)
        {
            var l = new LList();
            l.Items.AddRange(items);
            return l;
        }

        static object Item(TypedValue[] a, ref int i)
        {
            var tv = a[i++];
            switch ((LispDataType)tv.TypeCode)
            {
                case LispDataType.ListBegin:
                    var l = new LList();
                    while (i < a.Length)
                    {
                        var c = (LispDataType)a[i].TypeCode;
                        if (c == LispDataType.ListEnd) { i++; break; }
                        if (c == LispDataType.DottedPair)
                        {
                            // (a . b) as AutoLISP writes it, a then the dot then b and the end
                            // of the list; or as .NET writes it, a, b then the dot (the last
                            // item read is the cdr)
                            i++;
                            if (l.Items.Count == 1 && i < a.Length && (LispDataType)a[i].TypeCode != LispDataType.ListEnd)
                            {
                                l.Tail = Item(a, ref i);
                                l.Dotted = true;
                                if (i < a.Length && (LispDataType)a[i].TypeCode == LispDataType.ListEnd) i++;
                            }
                            else if (l.Items.Count > 0)
                            {
                                l.Tail = l.Items[l.Items.Count - 1];
                                l.Items.RemoveAt(l.Items.Count - 1);
                                l.Dotted = true;
                            }
                            break;
                        }
                        l.Items.Add(Item(a, ref i));
                    }
                    return l;
                case LispDataType.Nil: return null;
                case LispDataType.T_atom: return true;
                case LispDataType.Text: return tv.Value as string;
                case LispDataType.Int16: return Convert.ToInt32(tv.Value, CultureInfo.InvariantCulture);
                case LispDataType.Int32: return Convert.ToInt32(tv.Value, CultureInfo.InvariantCulture);
                case LispDataType.Double:
                case LispDataType.Angle:
                case LispDataType.Orientation:
                    return Tools.R(Convert.ToDouble(tv.Value, CultureInfo.InvariantCulture));
                case LispDataType.Point2d:
                    var p2 = (Point2d)tv.Value;
                    return new List<object> { Tools.R(p2.X), Tools.R(p2.Y) };
                case LispDataType.Point3d:
                    var p3 = (Point3d)tv.Value;
                    return new List<object> { Tools.R(p3.X), Tools.R(p3.Y), Tools.R(p3.Z) };
                case LispDataType.ObjectId:
                    return tv.Value is ObjectId id ? Tools.H(id) : null;
                case LispDataType.ListEnd:
                case LispDataType.DottedPair:
                case LispDataType.Void:
                case LispDataType.None:
                    return null;
                default:
                    return Convert.ToString(tv.Value, CultureInfo.InvariantCulture);
            }
        }

        // A list of pairs whose keys are strings (each key once) is an object, any other list
        // an array; a dotted pair outside an object, [car, cdr].
        static object Shape(object v)
        {
            if (!(v is LList l)) return v;
            if (l.Dotted) return new List<object> { Shape(l.Items.Count > 0 ? l.Items[0] : null), Shape(l.Tail) };
            if (IsObject(l))
            {
                var d = new Dictionary<string, object>();
                foreach (LList p in l.Items)
                {
                    var key = (string)p.Items[0];
                    if (p.Dotted) d[key] = Shape(p.Tail);
                    else if (p.Items.Count == 1) d[key] = null;
                    else
                    {
                        var rest = new LList();
                        for (int k = 1; k < p.Items.Count; k++) rest.Items.Add(p.Items[k]);
                        d[key] = Shape(rest);
                    }
                }
                return d;
            }
            var arr = new List<object>();
            foreach (var x in l.Items) arr.Add(Shape(x));
            return arr;
        }

        static bool IsObject(LList l)
        {
            if (l.Items.Count == 0) return false;
            var keys = new HashSet<string>();
            foreach (var x in l.Items)
            {
                if (!(x is LList p) || p.Items.Count == 0 || !(p.Items[0] is string k) || !keys.Add(k)) return false;
                if (p.Dotted && p.Items.Count != 1) return false;
            }
            return true;
        }
    }
}
