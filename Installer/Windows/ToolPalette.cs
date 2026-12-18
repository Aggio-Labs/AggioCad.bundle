// ToolPalette.cs - AggioCad.Windows: the tool palette, the tools of the catalogs in a palette set of AutoCAD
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
// The tool palette of AggioCad (Agl-ToolPalette), made to replace the Tool Palettes of AutoCAD
// Architecture: a palette set of AutoCAD (docked or floating, its place and size kept by
// AutoCAD) showing the tools of the catalogs (Installer\Core\Data\Catalog.cs, read by
// AggioCad.Core.dll): a search box, a pill for each palette, a tile for each tool of the palette
// picked (or each tool found), with the preview of what it draws. A tile clicked draws its
// tool: (Agl:ToolRun id size) is sent to the Lisp (Apps\Draw\Agl-ToolPalette.lsp), the command
// running cancelled first; a tile of a command runs its command. Right-click a tile of a
// component: its sizes, the one picked drawn and kept as the size of that tile for the session.
//
//   (Agl:ToolPalette contents [id spec] ...)
//     Shows the palette set (made the first time, then filled again): the catalogs of the
//     bundle whose Contents folder is contents, the preview of each tool id its spec (made by
//     the Lisp, see Engine\Hatch.cs; none or "": a glyph of its kind). T when shown.
//
//   (Agl:ToolPaletteShown)
//     T while the palette is shown (the Components tab of the Manager shows it again once the
//     catalogs are saved).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
using AggioCad.Core.Data;
using AcApp = Autodesk.AutoCAD.ApplicationServices.Application;
using AcWin = Autodesk.AutoCAD.Windows;
using ResultBuffer = Autodesk.AutoCAD.DatabaseServices.ResultBuffer;

[assembly: CommandClass(typeof(AggioCad.Windows.ToolPaletteLisp))]

namespace AggioCad.Windows
{
    public class ToolPaletteLisp
    {
        [LispFunction("Agl:ToolPalette")]
        public object Show(ResultBuffer args)
        {
            var a = args == null ? new List<object>() : args.AsArray().Select(tv => tv.Value).ToList();
            if (a.Count < 1 || !(a[0] is string contents) || contents.Length == 0) return null;
            var specs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i + 1 < a.Count; i += 2)
                if (a[i] is string id) specs[id] = a[i + 1] as string ?? "";
            try { return ToolPalette.Show(contents, specs) ? (object)true : null; }
            catch (System.Exception e)
            {
                try { AcApp.DocumentManager.MdiActiveDocument?.Editor.WriteMessage("\n--> Unable to show the tool palette: " + Bridge.Message(e)); } catch { }
                return null;
            }
        }

        // (Agl:ToolPaletteShown): T while the palette is shown, so what changed the catalogs (the
        // Components tab of the Manager) shows it again on them:
        [LispFunction("Agl:ToolPaletteShown")]
        public object Shown(ResultBuffer args) => ToolPalette.IsShown ? (object)true : null;
    }

    static class ToolPalette
    {
        // The palette set, the same for every session (AutoCAD keeps its place by this id):
        static readonly Guid SetId = new Guid("6C1B2F0E-5A4D-4E8B-9C3A-AC10A9C0D7E1");
        const string Title = "AggioCad - Tool Palette";
        const string IconFont = "Segoe Fluent Icons, Segoe MDL2 Assets";
        const double TileWidth = 112, PreviewHeight = 56;

        static AcWin.PaletteSet _set;
        static Grid _root;
        static TextBox _search;
        static WrapPanel _pills, _tiles;
        static TextBlock _empty;
        static bool _themed;

        static Catalog _cat;
        static Dictionary<string, string> _specs = new Dictionary<string, string>();
        static string _palette;     // the id of the palette shown
        // The size picked last for a tool (right-click), drawn by its tile for the session:
        static readonly Dictionary<string, string> _sizes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static bool IsShown
        {
            get
            {
                try { return _set != null && _set.Visible; }
                catch { return false; }
            }
        }

        public static bool Show(string contents, Dictionary<string, string> specs)
        {
            _cat = AggioCad.Core.Plugin.CatalogOf(AggioCad.Core.Plugin.BundleOf(contents));
            if (_cat == null) return false;
            _specs = specs;
            if (_set == null)
            {
                _root = Build();
                _set = new AcWin.PaletteSet(Title, "Agl-ToolPalette", SetId)
                {
                    Style = AcWin.PaletteSetStyles.ShowPropertiesMenu | AcWin.PaletteSetStyles.ShowAutoHideButton
                            | AcWin.PaletteSetStyles.ShowCloseButton,
                    MinimumSize = new System.Drawing.Size(170, 240),
                    DockEnabled = AcWin.DockSides.Left | AcWin.DockSides.Right,
                };
                _set.AddVisual("Tools", _root);
                _set.Size = new System.Drawing.Size(290, 600);
            }
            if (!_themed)
            {
                // the theme of AutoCAD changed: the palette follows it
                AcApp.SystemVariableChanged += (s, e) =>
                {
                    if (string.Equals(e.Name, "COLORTHEME", StringComparison.OrdinalIgnoreCase) && _root != null)
                        Theme.ApplyTo(_root, Bridge.DarkTheme());
                };
                _themed = true;
            }
            Theme.ApplyTo(_root, Bridge.DarkTheme());
            if (_palette == null || _cat.PaletteOf(_palette) == null) _palette = _cat.Palettes.FirstOrDefault()?.Id;
            MakePills();
            Fill();
            _set.Visible = true;
            return true;
        }

        // ===== The view =====

        static Grid Build()
        {
            var g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            _search = new TextBox { Tag = "Search the tools", Margin = new Thickness(8, 8, 8, 6), MinHeight = 26 };
            _search.SetResourceReference(FrameworkElement.StyleProperty, "Dyl.Search");
            _search.TextChanged += (s, e) => Fill();
            _search.KeyDown += (s, e) => { if (e.Key == Key.Escape) _search.Text = ""; };
            // the palette set keeps the keyboard while the search box has it (else AutoCAD sends
            // the keys typed to its command line), and gives it back after:
            _search.GotKeyboardFocus += (s, e) => { if (_set != null) _set.KeepFocus = true; };
            _search.LostKeyboardFocus += (s, e) => { if (_set != null) _set.KeepFocus = false; };
            g.Children.Add(_search);

            _pills = new WrapPanel { Margin = new Thickness(8, 0, 4, 4) };
            Grid.SetRow(_pills, 1);
            g.Children.Add(_pills);

            _tiles = new WrapPanel { Margin = new Thickness(8, 2, 2, 8) };
            var scroll = new ScrollViewer
            {
                Content = _tiles,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false,
            };
            Grid.SetRow(scroll, 2);
            g.Children.Add(scroll);

            _empty = new TextBlock { Margin = new Thickness(12), TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
            _empty.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            Grid.SetRow(_empty, 2);
            g.Children.Add(_empty);

            // the palette shows a menu of its own (right-click on its empty part):
            var menu = new ContextMenu();
            var refresh = new MenuItem { Header = "Read the catalogs again" };
            refresh.Click += (s, e) => Send("Agl-ToolPalette");
            menu.Items.Add(refresh);
            g.ContextMenu = menu;
            return g;
        }

        // A pill for each palette, the one shown checked:
        static void MakePills()
        {
            _pills.Children.Clear();
            foreach (var p in _cat.Palettes)
            {
                var pill = new RadioButton
                {
                    Content = p.Name, GroupName = "agl-tool-palettes", Margin = new Thickness(0, 0, 5, 5),
                    IsChecked = string.Equals(p.Id, _palette, StringComparison.OrdinalIgnoreCase),
                };
                pill.SetResourceReference(FrameworkElement.StyleProperty, "Dyl.PillSmall");
                string id = p.Id;
                pill.Checked += (s, e) =>
                {
                    _palette = id;
                    if (_search.Text.Length > 0) _search.Text = "";   // (fills again)
                    else Fill();
                };
                _pills.Children.Add(pill);
            }
        }

        // The tiles of the palette shown, or of the tools found by the text searched (in every
        // palette):
        static void Fill()
        {
            if (_cat == null) return;
            _tiles.Children.Clear();
            string text = (_search.Text ?? "").Trim();
            List<Tool> tools;
            if (text.Length > 0) tools = _cat.Find(text);
            else
            {
                var p = _cat.PaletteOf(_palette ?? "");
                tools = p == null ? new List<Tool>() : _cat.ToolsOf(p);
            }
            foreach (var t in tools) _tiles.Children.Add(Tile(t));
            _pills.Opacity = text.Length > 0 ? 0.55 : 1;
            _empty.Text = text.Length > 0 ? "No tool found." : _cat.Palettes.Count == 0 ? "The catalogs have no palette." : "No tool on this palette.";
            _empty.Visibility = tools.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        static Button Tile(Tool t)
        {
            var c = string.Equals(t.Kind, "component", StringComparison.OrdinalIgnoreCase) ? _cat.ComponentOf(t.Target) : null;
            string size = c == null ? "" : SizeOf(t, c);
            FrameworkElement preview;
            if (_specs.TryGetValue(t.Id, out string spec) && !string.IsNullOrEmpty(spec))
            {
                var h = new HatchTile { Spec = spec, Height = PreviewHeight, Radius = 5, ShowScale = false };
                h.SetResourceReference(HatchTile.InkProperty, "Dyl.Text");
                h.SetResourceReference(HatchTile.FillProperty, "Dyl.Input");
                h.SetResourceReference(HatchTile.LabelBackProperty, "Dyl.Surface");
                preview = h;
            }
            else
            {
                var glyph = new TextBlock
                {
                    Text = Glyph(t.Kind), FontFamily = new FontFamily(IconFont), FontSize = 22,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                };
                glyph.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
                var box = new Border { Height = PreviewHeight, CornerRadius = new CornerRadius(5), Child = glyph };
                box.SetResourceReference(Border.BackgroundProperty, "Dyl.Input");
                preview = box;
            }
            var title = new TextBlock { Text = t.Name, Margin = new Thickness(1, 5, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            var sub = new TextBlock { Text = Sub(t, c, size), Margin = new Thickness(1, 1, 0, 0), FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
            sub.SetResourceReference(TextBlock.ForegroundProperty, "Dyl.Muted");
            var stack = new StackPanel();
            stack.Children.Add(preview);
            stack.Children.Add(title);
            stack.Children.Add(sub);
            var b = new Button { Content = stack, Width = TileWidth, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(6), ToolTip = Tip(t, c) };
            b.SetResourceReference(FrameworkElement.StyleProperty, "Dyl.Tile");
            // a command tool runs its command, any other is drawn by the Lisp:
            if (string.Equals(t.Kind, "command", StringComparison.OrdinalIgnoreCase)) b.Click += (s, e) => Send(t.Target);
            else b.Click += (s, e) => Draw(t.Id, c == null ? null : SizeOf(t, c));
            if (c != null && c.Sizes.Count > 1)
            {
                b.ContextMenu = new ContextMenu();
                foreach (var z in c.Sizes)
                {
                    var m = new MenuItem { Header = "Draw " + z.Name, IsCheckable = false, IsChecked = string.Equals(z.Name, size, StringComparison.OrdinalIgnoreCase) };
                    string name = z.Name;
                    m.Click += (s, e) =>
                    {
                        _sizes[t.Id] = name;
                        sub.Text = Sub(t, c, name);
                        foreach (var o in b.ContextMenu.Items.OfType<MenuItem>()) o.IsChecked = ReferenceEquals(o, m);
                        Draw(t.Id, name);
                    };
                    b.ContextMenu.Items.Add(m);
                }
            }
            return b;
        }

        // The size a tile of a component draws: the one picked last, else that of the tool, else
        // the first of the component:
        static string SizeOf(Tool t, Component c)
        {
            if (_sizes.TryGetValue(t.Id, out string s) && c.SizeOf(s) != null) return c.SizeOf(s).Name;
            return (c.SizeOf(t.Size) ?? c.SizeOf(""))?.Name ?? "";
        }

        static string Sub(Tool t, Component c, string size)
        {
            if (c != null) return size.Length > 0 ? size : c.Group;
            switch ((t.Kind ?? "").ToLowerInvariant())
            {
                case "preset":
                    var p = Catalog.PresetOf(t);
                    return p == null ? "Preset" : p.Value.Method == "QuickShape" ? "Quick Shape" : "Quick Draw";
                case "command": return "Command";
                case "block": return "Block";
                case "hatch": return "Hatch";
                default: return t.Kind;
            }
        }

        static string Tip(Tool t, Component c)
        {
            var lines = new List<string> { t.Name };
            if (t.Description.Length > 0) lines.Add(t.Description);
            else if (c != null && c.Description.Length > 0) lines.Add(c.Description);
            if (c != null)
            {
                if (c.Sizes.Count > 1) lines.Add("Sizes: " + string.Join(", ", c.Sizes.Select(z => z.Name)) + " (right-click)");
                if (c.MasterFormat.Length > 0) lines.Add("MasterFormat " + c.MasterFormat);
            }
            return string.Join("\n", lines);
        }

        static string Glyph(string kind)
        {
            switch ((kind ?? "").ToLowerInvariant())
            {
                case "command": return "\uE756";   // CommandPrompt
                case "block": return "\uE8A9";     // ViewAll
                case "hatch": return "\uE771";     // Personalize
                default: return "\uE70F";          // Edit
            }
        }

        // ===== Drawing =====

        static void Draw(string id, string size) =>
            Send("(Agl:ToolRun " + Str(id) + " " + (string.IsNullOrEmpty(size) ? "nil" : Str(size)) + ")");

        static string Str(string s) => "\"" + s.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

        // The expression (or command) sent to the drawing, the command running cancelled first,
        // the focus given back to the drawing (the palette keeps it otherwise):
        static void Send(string expr)
        {
            var doc = AcApp.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            bool busy = false;
            try { busy = Convert.ToInt32(AcApp.GetSystemVariable("CMDACTIVE"), CultureInfo.InvariantCulture) != 0; } catch { }
            try { Autodesk.AutoCAD.Internal.Utils.SetFocusToDwgView(); } catch { }
            doc.SendStringToExecute((busy ? "\x03\x03" : "") + expr + "\n", true, false, false);
        }
    }
}
