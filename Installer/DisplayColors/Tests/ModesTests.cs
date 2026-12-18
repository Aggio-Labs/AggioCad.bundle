// The modes of Display colors (Installer\DisplayColors\Core\Modes.cs), on the colours shipped
// with AggioCad (Res\DisplayColors.csv) and on tables written here.

using System;
using System.IO;
using AggioCad.DisplayColors.Core;
using AggioCad.Lineweights.Core;
using Xunit;

public class ModesTests
{
    private const string Sample = "﻿Mode;Code;Color\r\nDesignator;A;7\r\nDesignator;AD;1\r\nDesignator;S;#FF8000\r\n"
        + "Designator;*;\r\nMajorGroup;Wall;3\r\nMajorGroup;*;8\r\nPhase;E;8\r\nPhase;D;1\r\nPhase;-;5\r\n"
        + "Phase;e;2\r\nNone;X;4\r\n";

    [Theory]
    [InlineData("A-Wall", "A", "Wall", "")]
    [InlineData("a-wall-full-n", "A", "wall", "N")]
    [InlineData("AD-Wall-E", "AD", "Wall", "E")]
    [InlineData("Plan|A-Detl-A001-Mcut", "A", "Detl", "")]
    [InlineData("X1|Y|S-Cols-Conc-2", "S", "Cols", "2")]
    public void ReadsTheFields(string layer, string dd, string mj, string st)
    {
        var f = Modes.Fields(layer);
        Assert.NotNull(f);
        Assert.Equal((dd, mj, st), f.Value);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("Defpoints")]
    [InlineData("A-Walls")]
    [InlineData("ABC-Wall")]
    [InlineData("1-Wall")]
    [InlineData("Hatch")]
    public void LeavesOtherNames(string layer) => Assert.Null(Modes.Fields(layer));

    [Fact]
    public void FindsTheColourOfEachMode()
    {
        var t = ColorTable.Parse(Sample);
        Assert.Null(Modes.Of(Mode.ByLayer, "A-Wall", t));
        Assert.Null(Modes.Of(Mode.PlotStyle, "A-Wall", t));                    // by object

        Assert.Equal(7, Modes.Of(Mode.Designator, "A-Wall", t).Aci);
        Assert.Equal(1, Modes.Of(Mode.Designator, "AD-Wall", t).Aci);         // its own row
        Assert.Equal(7, Modes.Of(Mode.Designator, "AS-Wall", t).Aci);         // the row of A
        var s = Modes.Of(Mode.Designator, "S-Cols", t);
        Assert.True(s.True);
        Assert.Equal((255, 128, 0), (s.R, s.G, s.B));
        Assert.Equal("255,128,0", s.ToString());
        Assert.Null(Modes.Of(Mode.Designator, "M-Duct", t));                   // * is empty
        Assert.Null(Modes.Of(Mode.Designator, "0", t));

        Assert.Equal(3, Modes.Of(Mode.MajorGroup, "S-WALL-Conc", t).Aci);     // any case
        Assert.Equal(8, Modes.Of(Mode.MajorGroup, "A-Door", t).Aci);          // *
        Assert.Equal(8, Modes.Of(Mode.MajorGroup, "Hatch", t).Aci);           // * for any name

        Assert.Equal(8, Modes.Of(Mode.Phase, "A-Wall-Full-E", t).Aci);        // the first row of E
        Assert.Equal(1, Modes.Of(Mode.Phase, "Plan|A-Wall-D", t).Aci);
        Assert.Equal(5, Modes.Of(Mode.Phase, "A-Wall-Full", t).Aci);          // unphased: -
        Assert.Null(Modes.Of(Mode.Phase, "A-Wall-Full-N", t));                // no row, no *
        Assert.Null(Modes.Of(Mode.Phase, "0", t));
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("0", null)]
    [InlineData("256", null)]
    [InlineData("red", null)]
    [InlineData("#12345", null)]
    [InlineData(" 30 ", "30")]
    [InlineData("#a0b1c2", "160,177,194")]
    [InlineData(" 10, 0 ,255", "10,0,255")]
    [InlineData("1,2", null)]
    [InlineData("1,2,256", null)]
    public void ReadsTheColours(string s, string expected) => Assert.Equal(expected, Paint.Parse(s)?.ToString());

    [Theory]
    [InlineData("designator", Mode.Designator)]
    [InlineData("PlotStyle", Mode.PlotStyle)]
    [InlineData("BlackWhite", Mode.PlotStyle)] // the former name
    [InlineData("", Mode.ByLayer)]
    [InlineData(null, Mode.ByLayer)]
    [InlineData("Phases", Mode.ByLayer)]
    public void ReadsTheSetting(string s, Mode m) => Assert.Equal(m, Modes.Parse(s));

    [Fact]
    public void ReadsTheColoursShipped()
    {
        var t = ColorTable.Read(Shipped());
        Assert.Equal(7, Modes.Of(Mode.Designator, "A-Wall", t).Aci);
        Assert.Equal(1, Modes.Of(Mode.Designator, "S-Cols", t).Aci);
        Assert.Equal(1, Modes.Of(Mode.MajorGroup, "A-Wall-Full", t).Aci);
        Assert.Equal(8, Modes.Of(Mode.Phase, "A-Wall-Full-E", t).Aci);
        Assert.Equal(1, Modes.Of(Mode.Phase, "A-Wall-Full-D", t).Aci);
        Assert.Null(Modes.Of(Mode.Phase, "A-Wall-Full", t));
        foreach (var m in new[] { Mode.Designator, Mode.MajorGroup, Mode.Phase })
            Assert.True(t.Of(m).ContainsKey(Modes.Other), m + " has its row *");
    }

    /// <summary>
    /// A true colour as the Display colors window writes it, in a file of commas (Agl:CsvWrite
    /// quotes the cell):
    /// </summary>
    [Fact]
    public void ReadsATrueColourQuoted()
    {
        var t = ColorTable.Parse("Mode,Code,Color\nPhase,N,\"0,128,255\"\nPhase,E,8\n");
        var p = Modes.Of(Mode.Phase, "A-Wall-N", t);
        Assert.Equal((true, 0, 128, 255), (p.True, (int)p.R, (int)p.G, (int)p.B));
        Assert.Equal(8, Modes.Of(Mode.Phase, "A-Wall-E", t).Aci);
    }

    [Fact]
    public void ReadsNothingFromAMissingFile()
    {
        var t = ColorTable.Read(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".csv"));
        Assert.Null(t.Of(Mode.Designator));
        Assert.Null(Modes.Of(Mode.Designator, "A-Wall", t));
        Assert.Null(ColorTable.Parse("Code,Color\nA,1").Of(Mode.Designator));   // no column Mode
    }

    // Plot style: the pen, else the object's colour (colour 7 plots black), grey, screened;
    // black shown in colour 7.
    [Theory]
    [InlineData(0x000000, 0xFF0000, false, false, 100, "7")] // a black pen
    [InlineData(null, 0xFF0000, false, false, 100, "255,0,0")] // the object's colour
    [InlineData(null, 0xFFFFFF, true, false, 100, "7")] // colour 7 plots black
    [InlineData(0x000000, 0xFF0000, false, false, 50, "128,128,128")] // screened black stays grey
    [InlineData(0x000000, 0xFF0000, false, false, 25, "192,192,192")]
    [InlineData(0x000000, 0xFF0000, false, false, 0, "255,255,255")]
    [InlineData(null, 0xFF0000, false, true, 100, "76,76,76")] // grayscale
    [InlineData(0x545454, 0, false, false, 100, "84,84,84")]
    public void ShowsTheColourPlotted(int? pen, int rgb, bool aci7, bool gray, int screen, string expected) =>
        Assert.Equal(expected, Modes.Plotted(pen, rgb, aci7, gray, screen).ToString());

    /// <summary>
    /// The colours of a plot style table: color -1 or 0xC3FFFFFF the object's, else mode_color.
    /// </summary>
    [Fact]
    public void ReadsThePensOfATable()
    {
        var t = PlotStyleTable.Parse("aci_table_available=TRUE\nplot_style{\n 0{\n  name=\"Color_1\n  color=-1023410176\n"
            + "  mode_color=-1023410176\n  color_policy=5\n  screen=100\n }\n 7{\n  name=\"Color_8\n  color=-1023410176\n"
            + "  mode_color=-1023410176\n  color_policy=5\n  screen=50\n }\n 2{\n  name=\"Color_3\n  color=-1006632961\n"
            + "  color_policy=3\n  screen=100\n }\n 3{\n  name=\"Color_4\n  color=-1023410176\n  mode_color=-1018932140\n }\n}\n");
        Assert.Equal(0, t.OfColor(1).Rgb);
        Assert.Equal(50, t.OfColor(8).Screen);
        Assert.Null(t.OfColor(3).Rgb);
        Assert.True(t.OfColor(3).Grayscale);
        Assert.Equal(0x445454, t.OfColor(4).Rgb);
        Assert.Equal("128,128,128", Modes.Plotted(t.OfColor(8).Rgb, 0xFFFF00, false, t.OfColor(8).Grayscale, t.OfColor(8).Screen).ToString());
    }

    /// <summary>
    /// The colours shipped: Agl Standard.ctb plots colour 8 and 9 screened (grey), 1 black.
    /// </summary>
    [Fact]
    public void ReadsTheStandardPlotStyle()
    {
        string ctb = Path.Combine(Path.GetDirectoryName(Shipped()), "Printers", "Plot Styles", "Agl Standard.ctb");
        var t = PlotStyleTable.Read(ctb);
        Assert.True(t.ColorDependent);
        Assert.Equal("7", Modes.Plotted(t.OfColor(1).Rgb, 0xFF0000, false, t.OfColor(1).Grayscale, t.OfColor(1).Screen).ToString());
        var grey = Modes.Plotted(t.OfColor(8).Rgb, 0x808080, false, t.OfColor(8).Grayscale, t.OfColor(8).Screen);
        Assert.True(grey.True);
        Assert.InRange(grey.R, 64, 224);
    }

    /// <summary>
    /// Layer 0 and the layers that do not plot (DynalispDisplayColorsLayer0, ...NoPlot and their
    /// ...Color): "1" their own colour, as Keep non-plotting layers wrote it; else the colour
    /// chosen; else the colour of the mode.
    /// </summary>
    [Fact]
    public void ReadsTheRulesOfLayer0AndNonPlottingLayers()
    {
        var mode = new Paint { Aci = 3 };
        Assert.Equal(RuleKind.Mode, Rule.Parse(null, null).Kind);
        Assert.Equal(RuleKind.Mode, Rule.Parse("0", "").Kind);
        Assert.Equal(RuleKind.Mode, Rule.Parse("0", "Red").Kind);
        Assert.Same(mode, Rule.Parse("", "").Of(mode));
        Assert.Null(Rule.Parse("1", "5").Of(mode));                          // its own first
        Assert.Equal(5, Rule.Parse("0", "5").Of(mode).Aci);
        Assert.Equal(8, Rule.Parse(null, "8").Of(mode).Aci);
        var t = Rule.Parse("", "128,128,128").Of(null);
        Assert.True(t.True);
        Assert.Equal("128,128,128", t.ToString());
    }

    [Theory]
    [InlineData("Defpoints", true)]
    [InlineData("DEFPOINTS", true)]
    [InlineData("Plan|Defpoints", true)]
    [InlineData("0", false)]
    [InlineData("A-Defpoints", false)]
    public void KnowsDefpointsNeverPlots(string layer, bool never) => Assert.Equal(never, Modes.NeverPlots(layer));

    private static string Shipped()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Contents", "Resources")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "Contents", "Resources", "Res", "DisplayColors.csv");
    }
}
