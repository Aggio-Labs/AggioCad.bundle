// Win.cs - AggioCad.Windows: what a window file (.xaml) can say to the engine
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
// A window of DynALisp is a .xaml file with a Window as its root, read when it is shown
// (Session.Show). It has no code: what it does is said with these attached properties
// (xmlns:agl="clr-namespace:AggioCad.Windows"), the name (x:Name) of a control being its
// key, as the key of a DCL tile:
//
//   agl:Win.Docs="Core\Agl-Settings.htm"   on the Window: its docs page, as given to
//                                           Agl:DocsTile (its button is named "docs")
//   agl:Win.EnabledBy="rea,!lkk"            enabled while every key is on ("1"), or off with !
//   agl:Win.VisibleBy="prp"                 shown while every key is on (or off with !)
//   agl:Win.Excludes="lkk"                  on a checkbox: turning it on turns those off
//   agl:Win.Close="4"                       on a button: closes the window, the Lisp gets 4;
//                                           on a ListBox: an item double-clicked closes it;
//                                           on a ComboBox: an item picked closes it
//   agl:Win.CloseBy="pick"                  on that ListBox: only while the rule holds (a
//                                           key the Lisp gives "1")
//   agl:Win.Fills="var:0,val:1"             on a ListBox: the item picked (divided by tabs)
//                                           puts its column 0 in the box var, 1 in val
//   agl:Win.Filter="lst:0,2"                on a TextBox: lists only the items of lst whose
//                                           columns 0 or 2 hold each word typed (accents and
//                                           case ignored); "lst:4;ind:5": the column 5 while
//                                           the checkbox ind is on
//   agl:Win.CountOf="lst"                   on a TextBlock: how many items of lst are listed,
//   agl:Win.CountText="{0} of {1} words"    as this text says (listed, all)
//   agl:Win.ItemsBy="rev"                   on a ListBox or a TextBlock: its items (its text)
//                                           follow the item picked in the list rev (a ListBox
//                                           or a ComboBox): the row i of its table key/by
//                                           while the item i is the first one selected (the
//                                           indexes selected are kept); a text followed can
//                                           be a rule ("1": agl:Win.EnabledBy="pfl")
//   agl:Win.Jump="lst"                      on a ListBox: its item i clicked scrolls the list lst
//                                           to its item i, at the top (the contents of What's
//                                           New), and is picked no more
//   agl:Win.Open="Agl-Settings-DisplayColors.xaml" on a button: opens that window over this one,
//                                           beside this file; its OK keeps its values,
//                                           its Cancel puts them back
//   agl:Win.PickColor="col"                 on a button: the color window of AutoCAD, on the
//                                           color of the text box col (1 to 255 or r,g,b),
//                                           the color picked put in it (Session.ColorPicker,
//                                           given by the plugin; nothing without AutoCAD)
//   agl:Win.SetAll="1"                      on a button: every checkbox of the window on
//                                           ("1") or off ("0")
//   agl:Win.Selects="lst:*"                 on a button: selects every item of the list lst;
//                                           "lst:" none, "lst:@ref/sel" the items whose
//                                           indexes are the value of ref/sel ("0 3")
//   agl:Win.Shortcut="1"                    on a text box: not typed in, it writes the key or
//                                           the button of the mouse pressed in it, with its
//                                           modifiers ("Ctrl+Shift+W", "Mouse Back"; Shortcut.cs)
//   agl:Win.Check="positive"                on a text box: checked before the window closes
//                                           (number, positive, integer)
//   agl:Win.CheckMessage="..."              what is shown when it fails, in the text named
//                                           "error"
//
// A list of rows edited in the window (Rows.cs: the layers of an assembly, the groups):
//
//   agl:Win.Rows="1"                        on a ListBox: its rows (key/rows) are edited here
//   agl:Win.RowsIn="4"                      on that ListBox in a preset window: its rows are
//                                           those of the column 4 of the preset shown
//   agl:Win.Column="2"                      on a field: the column of the row shown it edits
//   agl:Win.Unique="message"                on a field: its column unique (any case)
//   agl:Win.Suffix="-#"                     on that field: what makes a row added unique
//                                           (# its number; " (#)" without it)
//   agl:Win.Exclusive="1"                   on a checkbox field: on in one row at most
//   agl:Win.Toggle="46"                     on a checkbox in the template of the rows: checking
//                                           it sets the column 46 of its row ("1" / "0"), its
//                                           IsChecked bound to {Binding V[46], Converter=
//                                           {x:Static agl:On.Converter}}
//   agl:Win.Follows="lp/widths"             on a field: takes the item of that list when the
//                                           field lp changes
//   agl:Win.ListBy="lg"                     on a list field: lists only its items whose
//                                           key/by is the value of the field lg (a group)
//   agl:Win.Do="add"                        on a button: add, new, copy, remove, up, down,
//                                           flip, reset, resetsel, resetall (Rows.cs)
//   agl:Win.Columns="men:7,mex:8"           on a button with Win.Open: the window it opens
//                                           edits those columns of the rows selected (in a
//                                           preset window, of the presets selected), as
//                                           the values of those keys
//   agl:Win.Summary="{count} rows"          on a TextBlock or a GroupBox: what the rows hold
//   agl:Win.SummaryEmpty="No rows."         in its place while there is no row
//
// A window of pages (Pages.cs: the Settings window), a side bar of pages and a search box:
//
//   agl:Win.Page="overrides"                on a RadioButton of the side bar: shows that page;
//                                           on a GroupBox: a section of that page
//   agl:Win.Search="1"                      on a TextBox without a name: finds what is typed
//                                           in the sections of every page
//   agl:Win.PageTitle="Search results"      on a TextBlock: the name of the page shown, this
//                                           text while a search is shown
//
// A button with IsDefault closes the window with 1 (OK, Save), one with IsCancel with 0.
//
// Shown over AutoCAD, a window fits the screen and its lists grow with it (Fit.cs):
//
//   agl:Win.Grow="1"                        on an element: its height grows with the window
//                                           (as a list does), and its Width if it has one;
//                                           on a ColumnDefinition: that column of its Grid
//                                           takes the extra width (in place of the column
//                                           of the list); "0": a list that never grows
//
// A rule (Win.EnabledBy, Win.VisibleBy) reads the column n of the row shown of a list of rows
// k as the key k#n ("!keys#9": greyed out in a default layer key; on a button remove, it must
// hold for every row selected).
//
// The items of a list given by the Lisp (key/list) may hold columns divided by a tab: its
// template shows one with {Binding Converter={x:Static agl:Cell.Converter},
// ConverterParameter=1} (the second one). Bound to a Visibility, the column hides the
// element while it is empty; to the Source of an Image, it is its picture (a file, or an
// address loaded as the window shows); to the NavigateUri of a Hyperlink, what the link
// opens (the window stays open, as with Open Docs): the changes of What's New.

using System.Windows;
using System.Windows.Data;

namespace AggioCad.Windows
{
    public static class Win
    {
        public static readonly DependencyProperty DocsProperty = Prop("Docs");

        public static readonly DependencyProperty EnabledByProperty = Prop("EnabledBy");

        public static readonly DependencyProperty VisibleByProperty = Prop("VisibleBy");

        public static readonly DependencyProperty ExcludesProperty = Prop("Excludes");

        public static readonly DependencyProperty CloseProperty = Prop("Close");

        public static readonly DependencyProperty CloseByProperty = Prop("CloseBy");
        public static readonly DependencyProperty SuffixProperty = Prop("Suffix");

        public static readonly DependencyProperty FillsProperty = Prop("Fills");

        public static readonly DependencyProperty FilterProperty = Prop("Filter");

        public static readonly DependencyProperty CountOfProperty = Prop("CountOf");

        public static readonly DependencyProperty CountTextProperty = Prop("CountText");

        public static readonly DependencyProperty ItemsByProperty = Prop("ItemsBy");

        public static readonly DependencyProperty JumpProperty = Prop("Jump");

        public static readonly DependencyProperty GrowProperty = Prop("Grow");

        public static readonly DependencyProperty OpenProperty = Prop("Open");

        public static readonly DependencyProperty PickColorProperty = Prop("PickColor");

        public static readonly DependencyProperty SelectsProperty = Prop("Selects");

        public static readonly DependencyProperty SetAllProperty = Prop("SetAll");

        public static readonly DependencyProperty CheckProperty = Prop("Check");

        public static readonly DependencyProperty CheckMessageProperty = Prop("CheckMessage");

        public static readonly DependencyProperty RowsProperty = Prop("Rows");

        public static readonly DependencyProperty RowsInProperty = Prop("RowsIn");

        public static readonly DependencyProperty ColumnProperty = Prop("Column");

        public static readonly DependencyProperty UniqueProperty = Prop("Unique");

        public static readonly DependencyProperty ToggleProperty = Prop("Toggle");

        public static readonly DependencyProperty ExclusiveProperty = Prop("Exclusive");

        public static readonly DependencyProperty FollowsProperty = Prop("Follows");

        public static readonly DependencyProperty ListByProperty = Prop("ListBy");

        public static readonly DependencyProperty DoProperty = Prop("Do");

        public static readonly DependencyProperty ColumnsProperty = Prop("Columns");

        public static readonly DependencyProperty SummaryProperty = Prop("Summary");

        public static readonly DependencyProperty PageProperty = Prop("Page");

        public static readonly DependencyProperty SearchProperty = Prop("Search");

        public static readonly DependencyProperty PageTitleProperty = Prop("PageTitle");

        public static readonly DependencyProperty ShortcutProperty = Prop("Shortcut");

        public static readonly DependencyProperty SummaryEmptyProperty = Prop("SummaryEmpty");

        public static string GetPage(DependencyObject o) => (string)o.GetValue(PageProperty);

        public static void SetPage(DependencyObject o, string v) => o.SetValue(PageProperty, v);

        public static string GetSearch(DependencyObject o) => (string)o.GetValue(SearchProperty);

        public static void SetSearch(DependencyObject o, string v) => o.SetValue(SearchProperty, v);

        public static string GetPageTitle(DependencyObject o) => (string)o.GetValue(PageTitleProperty);

        public static void SetPageTitle(DependencyObject o, string v) => o.SetValue(PageTitleProperty, v);

        public static string GetShortcut(DependencyObject o) => (string)o.GetValue(ShortcutProperty);

        public static void SetShortcut(DependencyObject o, string v) => o.SetValue(ShortcutProperty, v);

        public static string GetDocs(DependencyObject o) => (string)o.GetValue(DocsProperty);

        public static void SetDocs(DependencyObject o, string v) => o.SetValue(DocsProperty, v);

        public static string GetEnabledBy(DependencyObject o) => (string)o.GetValue(EnabledByProperty);

        public static void SetEnabledBy(DependencyObject o, string v) => o.SetValue(EnabledByProperty, v);

        public static string GetVisibleBy(DependencyObject o) => (string)o.GetValue(VisibleByProperty);

        public static void SetVisibleBy(DependencyObject o, string v) => o.SetValue(VisibleByProperty, v);

        public static string GetExcludes(DependencyObject o) => (string)o.GetValue(ExcludesProperty);

        public static void SetExcludes(DependencyObject o, string v) => o.SetValue(ExcludesProperty, v);

        public static string GetCloseBy(DependencyObject o) => (string)o.GetValue(CloseByProperty);

        public static void SetCloseBy(DependencyObject o, string v) => o.SetValue(CloseByProperty, v);

        public static string GetSuffix(DependencyObject o) => (string)o.GetValue(SuffixProperty);

        public static void SetSuffix(DependencyObject o, string v) => o.SetValue(SuffixProperty, v);

        public static string GetFills(DependencyObject o) => (string)o.GetValue(FillsProperty);

        public static void SetFills(DependencyObject o, string v) => o.SetValue(FillsProperty, v);

        public static string GetFilter(DependencyObject o) => (string)o.GetValue(FilterProperty);

        public static void SetFilter(DependencyObject o, string v) => o.SetValue(FilterProperty, v);

        public static string GetCountOf(DependencyObject o) => (string)o.GetValue(CountOfProperty);

        public static void SetCountOf(DependencyObject o, string v) => o.SetValue(CountOfProperty, v);

        public static string GetCountText(DependencyObject o) => (string)o.GetValue(CountTextProperty);

        public static void SetCountText(DependencyObject o, string v) => o.SetValue(CountTextProperty, v);

        public static string GetItemsBy(DependencyObject o) => (string)o.GetValue(ItemsByProperty);

        public static void SetItemsBy(DependencyObject o, string v) => o.SetValue(ItemsByProperty, v);

        public static string GetJump(DependencyObject o) => (string)o.GetValue(JumpProperty);

        public static void SetJump(DependencyObject o, string v) => o.SetValue(JumpProperty, v);

        public static string GetClose(DependencyObject o) => (string)o.GetValue(CloseProperty);

        public static void SetClose(DependencyObject o, string v) => o.SetValue(CloseProperty, v);

        public static string GetGrow(DependencyObject o) => (string)o.GetValue(GrowProperty);

        public static void SetGrow(DependencyObject o, string v) => o.SetValue(GrowProperty, v);

        public static string GetOpen(DependencyObject o) => (string)o.GetValue(OpenProperty);

        public static void SetOpen(DependencyObject o, string v) => o.SetValue(OpenProperty, v);

        public static string GetPickColor(DependencyObject o) => (string)o.GetValue(PickColorProperty);

        public static void SetPickColor(DependencyObject o, string v) => o.SetValue(PickColorProperty, v);

        public static string GetSelects(DependencyObject o) => (string)o.GetValue(SelectsProperty);

        public static void SetSelects(DependencyObject o, string v) => o.SetValue(SelectsProperty, v);

        public static string GetSetAll(DependencyObject o) => (string)o.GetValue(SetAllProperty);

        public static void SetSetAll(DependencyObject o, string v) => o.SetValue(SetAllProperty, v);

        public static string GetCheck(DependencyObject o) => (string)o.GetValue(CheckProperty);

        public static void SetCheck(DependencyObject o, string v) => o.SetValue(CheckProperty, v);

        public static string GetCheckMessage(DependencyObject o) => (string)o.GetValue(CheckMessageProperty);

        public static void SetCheckMessage(DependencyObject o, string v) => o.SetValue(CheckMessageProperty, v);

        public static string GetRows(DependencyObject o) => (string)o.GetValue(RowsProperty);

        public static void SetRows(DependencyObject o, string v) => o.SetValue(RowsProperty, v);

        public static string GetRowsIn(DependencyObject o) => (string)o.GetValue(RowsInProperty);

        public static void SetRowsIn(DependencyObject o, string v) => o.SetValue(RowsInProperty, v);

        public static string GetColumn(DependencyObject o) => (string)o.GetValue(ColumnProperty);

        public static void SetColumn(DependencyObject o, string v) => o.SetValue(ColumnProperty, v);

        public static string GetUnique(DependencyObject o) => (string)o.GetValue(UniqueProperty);

        public static void SetUnique(DependencyObject o, string v) => o.SetValue(UniqueProperty, v);

        public static string GetToggle(DependencyObject o) => (string)o.GetValue(ToggleProperty);

        public static void SetToggle(DependencyObject o, string v) => o.SetValue(ToggleProperty, v);

        public static string GetExclusive(DependencyObject o) => (string)o.GetValue(ExclusiveProperty);

        public static void SetExclusive(DependencyObject o, string v) => o.SetValue(ExclusiveProperty, v);

        public static string GetFollows(DependencyObject o) => (string)o.GetValue(FollowsProperty);

        public static void SetFollows(DependencyObject o, string v) => o.SetValue(FollowsProperty, v);

        public static string GetListBy(DependencyObject o) => (string)o.GetValue(ListByProperty);

        public static void SetListBy(DependencyObject o, string v) => o.SetValue(ListByProperty, v);

        public static string GetDo(DependencyObject o) => (string)o.GetValue(DoProperty);

        public static void SetDo(DependencyObject o, string v) => o.SetValue(DoProperty, v);

        public static string GetColumns(DependencyObject o) => (string)o.GetValue(ColumnsProperty);

        public static void SetColumns(DependencyObject o, string v) => o.SetValue(ColumnsProperty, v);

        public static string GetSummary(DependencyObject o) => (string)o.GetValue(SummaryProperty);

        public static void SetSummary(DependencyObject o, string v) => o.SetValue(SummaryProperty, v);

        public static string GetSummaryEmpty(DependencyObject o) => (string)o.GetValue(SummaryEmptyProperty);

        public static void SetSummaryEmpty(DependencyObject o, string v) => o.SetValue(SummaryEmptyProperty, v);

        private static DependencyProperty Prop(string name) =>
            DependencyProperty.RegisterAttached(name, typeof(string), typeof(Win), new PropertyMetadata(null));
    }

    /// <summary>
    /// "1" as true, anything else as false, for a checkbox bound to a column of a row (see
    /// Win.Toggle): {Binding V[46], Converter={x:Static agl:On.Converter}}:
    /// </summary>
    public sealed class On : System.Windows.Data.IValueConverter
    {
        public static readonly On Converter = new On();

        public object Convert(object value, System.Type t, object p, System.Globalization.CultureInfo c) => (value as string) == "1";

        public object ConvertBack(object value, System.Type t, object p, System.Globalization.CultureInfo c) => value is bool b && b ? "1" : "0";
    }

    /// <summary>
    /// The color of an AutoCAD Color Index ("1" to "255", as a layer key keeps it), for the
    /// Background of a swatch: {Binding Text, ElementName=col, Converter={x:Static
    /// agl:Aci.Converter}}; transparent for anything else. 7 is white, as on a dark
    /// background:
    /// </summary>
    public sealed class Aci : System.Windows.Data.IValueConverter
    {
        public static readonly Aci Converter = new Aci();

        private static readonly int[] Low = { 0, 0xFF0000, 0xFFFF00, 0x00FF00, 0x00FFFF, 0x0000FF, 0xFF00FF, 0xFFFFFF, 0x808080, 0xC0C0C0 };
        private static readonly int[] Grays = { 0x333333, 0x505050, 0x696969, 0x828282, 0xBEBEBE, 0xFFFFFF };
        private static readonly double[] Values = { 1.0, 0.8, 0.6, 0.5, 0.3 };

        public object Convert(object value, System.Type t, object p, System.Globalization.CultureInfo c)
        {
            var s = (value as string ?? "").Trim();
            var f = s.Split(',');
            System.Windows.Media.Color col;
            if (f.Length == 3)
            {
                // a true color, r,g,b:
                var rgb = new byte[3];
                for (int i = 0; i < 3; i++)
                {
                    if (!byte.TryParse(f[i].Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out rgb[i]))
                        return System.Windows.Media.Brushes.Transparent;
                }

                col = System.Windows.Media.Color.FromRgb(rgb[0], rgb[1], rgb[2]);
            }
            else if (!int.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n)
                || n < 1 || n > 255)
            {
                return System.Windows.Media.Brushes.Transparent;
            }
            else
            {
                col = Rgb(n);
            }

            var b = new System.Windows.Media.SolidColorBrush(col);
            b.Freeze();
            return b;
        }

        public object ConvertBack(object value, System.Type t, object p, System.Globalization.CultureInfo c) => Binding.DoNothing;

        /// <summary>
        /// The ACI table: 1 to 9 named, 10 to 249 a hue every 15 degrees (n / 10 - 1) at five
        /// values, full or half saturation (n mod 10), 250 to 255 grays:
        /// </summary>
        internal static System.Windows.Media.Color Rgb(int n)
        {
            int rgb;
            if (n < 10)
            {
                rgb = Low[n];
            }
            else if (n >= 250)
            {
                rgb = Grays[n - 250];
            }
            else
            {
                double h = ((n / 10) - 1) * 15.0, v = Values[(n % 10) / 2] * 255, s = n % 2 == 0 ? 1.0 : 0.5;
                double f = (h / 60) - System.Math.Floor(h / 60);
                double pp = v * (1 - s), q = v * (1 - (s * f)), tt = v * (1 - (s * (1 - f)));
                double r, g, b;
                switch ((int)(h / 60) % 6)
                {
                    case 0: r = v; g = tt; b = pp; break;
                    case 1: r = q; g = v; b = pp; break;
                    case 2: r = pp; g = v; b = tt; break;
                    case 3: r = pp; g = q; b = v; break;
                    case 4: r = tt; g = pp; b = v; break;
                    default: r = v; g = pp; b = q; break;
                }

                rgb = ((int)r << 16) | ((int)g << 8) | (int)b;
            }

            return System.Windows.Media.Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        }
    }

    /// <summary>
    /// The column n (ConverterParameter, from 0) of an item divided by tabs ("CC\tChange
    /// Color"), "" when it has none: {Binding Converter={x:Static agl:Cell.Converter},
    /// ConverterParameter=1}. As its target needs it: a Visibility (Collapsed while it is
    /// empty), the picture of an Image (the file or the address it names, nothing when it
    /// cannot be read), the Uri of a Hyperlink (null while it is empty):
    /// </summary>
    public sealed class Cell : System.Windows.Data.IValueConverter
    {
        public static readonly Cell Converter = new Cell();

        /// <summary>
        /// The picture of a file or an address (loaded as the window shows) at its true size:
        /// its pixels at its dpi (the pictures of the docs are drawn at 192 dpi, twice their
        /// size), never enlarged; the Image makes it smaller to fit (MaxWidth, MaxHeight,
        /// StretchDirection DownOnly of Dyl.NotePicture). A file wider than MaxPixels is read
        /// at that width, its dpi lowered as much, so it keeps its true size. Null when it
        /// cannot be read:
        /// </summary>
        private const int MaxPixels = 1400;

        public object Convert(object value, System.Type t, object p, System.Globalization.CultureInfo c)
        {
            var f = (value as string ?? "").Split('\t');
            int.TryParse(p as string ?? "0", System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n);
            string s = n >= 0 && n < f.Length ? f[n] : "";
            if (t == typeof(Visibility)) return s.Trim().Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (t == typeof(System.Windows.Media.ImageSource)) return Picture(s);
            if (t == typeof(System.Uri)) return System.Uri.TryCreate(s.Trim(), System.UriKind.Absolute, out var u) ? u : null;
            return s;
        }

        public object ConvertBack(object value, System.Type t, object p, System.Globalization.CultureInfo c) => Binding.DoNothing;

        private static System.Windows.Media.ImageSource Picture(string s)
        {
            if (!System.Uri.TryCreate(s.Trim(), System.UriKind.Absolute, out var u)) return null;
            try
            {
                // Its size, from its header (a file only: an address is read whole):
                int dec = 0;
                double dip = 0;
                if (u.IsFile)
                {
                    using (var fs = System.IO.File.OpenRead(u.LocalPath))
                    {
                        var f = System.Windows.Media.Imaging.BitmapDecoder.Create(fs,
                            System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile | System.Windows.Media.Imaging.BitmapCreateOptions.DelayCreation,
                            System.Windows.Media.Imaging.BitmapCacheOption.None).Frames[0];
                        dip = f.PixelWidth * 96.0 / (f.DpiX > 1 ? f.DpiX : 96.0);
                        if (f.PixelWidth > MaxPixels) dec = MaxPixels;
                    }
                }

                var b = new System.Windows.Media.Imaging.BitmapImage();
                b.BeginInit();
                b.UriSource = u;
                b.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                b.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile;
                if (dec > 0) b.DecodePixelWidth = dec;
                b.EndInit();
                if (dec == 0) return b;

                // Read smaller: the same pixels at the dpi that keeps its true width:
                double dpi = b.PixelWidth * 96.0 / dip;
                int stride = ((b.PixelWidth * b.Format.BitsPerPixel) + 7) / 8;
                var px = new byte[stride * b.PixelHeight];
                b.CopyPixels(px, stride, 0);
                var r = System.Windows.Media.Imaging.BitmapSource.Create(b.PixelWidth, b.PixelHeight, dpi, dpi, b.Format, b.Palette, px, stride);
                r.Freeze();
                return r;
            }
            catch { return null; }
        }
    }
}
