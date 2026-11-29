// Extensions.cs - DynALisp.Assistant: the tools that another program adds to the Assistant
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
// The Assistant knows AutoCAD only. A program of Lisp (DynALisp, or any other) adds what it
// knows and does as tools of its own, while it is loaded: it says so in each drawing,
//
//   (AggioLabs:Extension name fn tools prompt)
//       name, a short name ("dynalisp"); fn, the name of its function, a string
//       ("Remote>>Dyl:AssistantCall"), made callable by (vl-acad-defun 'fn) first; tools and
//       prompt, its answers to "Tools" and "Prompt" below, given at once (when left out, the
//       Assistant asks fn for them inside this call)
//
// then the Assistant calls its tools, always as (fn op args), in the command context of
// AutoCAD (never while a command runs):
//
//   "Tools"   nil                  (("tools" tool ...)), each tool (("name" . n)
//                                  ("description" . d) ("schema" . json) ("write" . T|nil)
//                                  ("activity" . a)): schema the JSON Schema of its input as a
//                                  text, write T for a tool that changes the drawing
//   "Prompt"  nil                  (("prompt" . text)) or (("file" . path)): the instructions
//                                  added to those of the Assistant, nil for none
//   "Card"    (tool input)         a write about to be approved: (("title" . sentence)
//                                  ("handles" h ...) ("code" . text)), the objects highlighted
//                                  while its card waits; (("error" . message)) refuses it
//   "Call"    (tool input)         the tool itself, its answer an object (JSON)
//
// input is the input of the tool as a list of pairs (Lisp.cs). A tool of an extension follows
// the rules of every tool: a read is allowed without asking, a write is approved on a card
// and runs in one undo group (one U), a call while a command runs is refused. The extension
// only answers; the Assistant keeps the rules.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;

namespace DynALisp.Assistant
{
    static class Extensions
    {
        sealed class Ext
        {
            public string Name, Fn, Prompt;
            public List<ToolSpec> Tools = new List<ToolSpec>();
        }

        static readonly Dictionary<string, Ext> _all = new Dictionary<string, Ext>(StringComparer.OrdinalIgnoreCase);

        public static bool Any { get { lock (_all) return _all.Count > 0; } }

        public static List<string> Names() { lock (_all) return _all.Keys.ToList(); }

        // The tools of the extensions, those whose name is not one of AutoCAD.
        public static List<ToolSpec> Tools()
        {
            lock (_all) return _all.Values.SelectMany(e => e.Tools).ToList();
        }

        // Their instructions, one after the other.
        public static string Prompt()
        {
            lock (_all) return string.Join("\n\n", _all.Values.Select(e => e.Prompt).Where(p => !string.IsNullOrWhiteSpace(p)));
        }

        static Ext Of(string tool)
        {
            lock (_all) return _all.Values.FirstOrDefault(e => e.Tools.Any(t => t.Name == tool));
        }

        public static bool Has(string tool) => Of(tool) != null;

        // (AggioLabs:Extension name fn tools prompt), its arguments read (Lisp.Args): the tools
        // and the instructions of the extension, asked of fn when they are not given. T, or
        // nil when it did not answer.
        public static bool Register(List<object> a)
        {
            string name = a.Count > 0 ? a[0] as string : null, fn = a.Count > 1 ? a[1] as string : null;
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(fn)) return false;
            var e = new Ext { Name = name.Trim(), Fn = fn.Trim() };
            var builtin = new HashSet<string>(DynALisp.Assistant.Tools.List().Select(t => t.Name)) { "approve" };
            var given = a.Count > 2 ? a[2] : null;
            var tools = Json.Get(given ?? Lisp.Call(e.Fn, e.Name, "Tools", null), "tools") as List<object> ?? new List<object>();
            foreach (var t in tools)
            {
                var n = Json.Text(t, "name");
                if (string.IsNullOrEmpty(n) || builtin.Contains(n) || e.Tools.Any(x => x.Name == n)) continue;
                var schema = Json.TryParse(Json.Text(t, "schema") ?? "") as Dictionary<string, object>;
                e.Tools.Add(new ToolSpec
                {
                    Name = n,
                    Description = Json.Text(t, "description") ?? n,
                    Schema = schema,
                    Writes = Json.Get(t, "write") is bool w && w,
                    Activity = Json.Text(t, "activity"),
                });
            }
            try
            {
                var p = a.Count > 3 ? a[3] : Lisp.Call(e.Fn, e.Name, "Prompt", null);
                e.Prompt = Json.Text(p, "prompt");
                var f = Json.Text(p, "file");
                if (e.Prompt == null && !string.IsNullOrEmpty(f) && File.Exists(f)) e.Prompt = File.ReadAllText(f, System.Text.Encoding.UTF8);
            }
            catch (ToolError) { }
            lock (_all)
            {
                // a tool of another extension keeps its name: the first one has it
                var taken = new HashSet<string>(_all.Values.Where(x => !x.Name.Equals(e.Name, StringComparison.OrdinalIgnoreCase)).SelectMany(x => x.Tools).Select(x => x.Name));
                e.Tools.RemoveAll(x => taken.Contains(x.Name));
                _all[e.Name] = e;
            }
            return true;
        }

        // The card of a write of an extension, in the command context of the active drawing.
        public static Card Summary(string tool, Dictionary<string, object> input)
        {
            var e = Of(tool) ?? throw new ToolError("Unknown tool: " + tool);
            var doc = Host.OnMain(() => Host.Doc());
            var v = Host.LispRead(() => Lisp.Call(e.Fn, e.Name, "Card", new List<object> { tool, input }));
            var objs = new List<ObjectId>();
            var c = new Card { Tool = tool, Objects = objs, Title = Json.Text(v, "title") ?? ("Run " + tool), Code = Json.Text(v, "code") };
            var hs = DynALisp.Assistant.Tools.Strings(Json.Get(v, "handles"));
            Host.OnMain(() =>
            {
                foreach (var h in hs)
                {
                    var id = DynALisp.Assistant.Tools.Id(doc.Database, h);
                    if (!id.IsNull && !id.IsErased && objs.Count < 500) objs.Add(id);
                }
                return true;
            });
            c.Highlighted = objs.Count > 0;
            c.Where = DynALisp.Assistant.Tools.Where(doc, c.Highlighted);
            return c;
        }

        // A tool of an extension: a read in the command context, a write in the drawing the
        // user approved, in one undo group.
        public static object Call(string tool, Dictionary<string, object> input, string useId)
        {
            var e = Of(tool) ?? throw new ToolError("Unknown tool: " + tool);
            var spec = e.Tools.First(t => t.Name == tool);
            var args = new List<object> { tool, input };
            if (!spec.Writes) return Json.Write(Host.LispRead(() => Lisp.Call(e.Fn, e.Name, "Call", args)));
            var doc = (Document)Approvals.Take(tool, useId);
            return Host.WriteAsync(doc, (d, ed) => Task.FromResult(Json.Write(Lisp.Call(e.Fn, e.Name, "Call", args))));
        }
    }
}
