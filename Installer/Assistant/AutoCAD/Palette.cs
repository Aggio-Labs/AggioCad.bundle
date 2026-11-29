// Palette.cs - DynALisp.Assistant: the Assistant palette of AutoCAD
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
// A palette of AutoCAD (PaletteSet, dockable left or right) holding the conversation of the
// core (Core\ChatView.cs), in the light or dark theme of AutoCAD (COLORTHEME), followed when
// it changes. The approval card of a change highlights the objects it changes in the drawing
// while it waits.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Autodesk.AutoCAD.Windows;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;

namespace DynALisp.Assistant
{
    static class Palette
    {
        static PaletteSet _ps;
        static ChatView _view;
        static readonly Guid Id = new Guid("8f0c2a4e-6d1b-4c7a-9e35-2b7d41c0a913");

        public static void Show(string docs)
        {
            if (_ps == null)
            {
                _view = new ChatView();
                _ps = new PaletteSet("Assistant", "AGLBASSISTANT", Id)
                {
                    Style = PaletteSetStyles.ShowCloseButton | PaletteSetStyles.ShowAutoHideButton | PaletteSetStyles.ShowPropertiesMenu,
                    MinimumSize = new System.Drawing.Size(300, 360),
                    DockEnabled = DockSides.Left | DockSides.Right | DockSides.None,
                    KeepFocus = true,
                };
                _ps.AddVisual("Assistant", _view);
                AcApp.SystemVariableChanged += (s, e) =>
                {
                    if (string.Equals(e.Name, "COLORTHEME", StringComparison.OrdinalIgnoreCase)) _view.SetTheme(Dark());
                };
            }
            if (!string.IsNullOrEmpty(docs)) AutoCadHost.Docs = docs;
            _view.SetTheme(Dark());
            _ps.Visible = true;
            _view.Check(false);
        }

        public static void Close()
        {
            try { _view?.Chat.Reset(); } catch { }
        }

        // The approval card of a change (Writes.cs), on a thread of the server: "allow",
        // "always" (Allow for this chat), "deny", or "busy" when the palette is not there.
        // It waits 9 minutes at most (Claude Code waits 10), then refuses.
        public static string Ask(Card c)
        {
            var v = _view;
            if (v == null || _ps == null) return "busy";
            string answer = "deny";
            var done = new ManualResetEventSlim();
            v.Dispatcher.BeginInvoke(new Action(() =>
            {
                try { _ps.Visible = true; } catch { }
                v.ShowCard(c, a => { answer = a; done.Set(); });
            }));
            var ids = c.Objects as List<Autodesk.AutoCAD.DatabaseServices.ObjectId>;
            Highlight(ids, true);
            if (!done.Wait(TimeSpan.FromMinutes(9))) v.Dispatcher.BeginInvoke(new Action(() => v.Expire()));
            Highlight(ids, false);
            return answer;
        }

        static void Highlight(List<Autodesk.AutoCAD.DatabaseServices.ObjectId> ids, bool on)
        {
            if (ids == null || ids.Count == 0) return;
            try
            {
                Host.OnMain(() =>
                {
                    foreach (var id in ids)
                    {
                        if (id.IsNull || id.IsErased) continue;
                        using (var tr = id.Database.TransactionManager.StartOpenCloseTransaction())
                        {
                            if (tr.GetObject(id, Autodesk.AutoCAD.DatabaseServices.OpenMode.ForRead) is Autodesk.AutoCAD.DatabaseServices.Entity e)
                            {
                                if (on) e.Highlight(); else e.Unhighlight();
                            }
                            tr.Commit();
                        }
                    }
                    return true;
                }, 10000);
            }
            catch { }
        }

        internal static bool Dark()
        {
            try { return Convert.ToInt32(AcApp.GetSystemVariable("COLORTHEME")) == 0; }
            catch { return false; }
        }
    }
}
