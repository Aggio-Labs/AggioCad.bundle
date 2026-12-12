// The modes of Display colors (Installer\DisplayColors\Core\Modes.cs), on the colours shipped
// with AggioCad (Res\DisplayColors.csv) and on tables written here.

using System;
using System.IO;
using AggioCad.DisplayColors.Core;
using Xunit;

public class ModesTests
{
    static string Shipped()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Contents", "Resources")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "Contents", "Resources", "Res", "DisplayColors.csv");
    }

    const string Sample = "﻿Mode;Code;Color\r\nDesignator;A;7\r\nDesignator;AD;1\r\nDesignator;S;#FF8000\r\n"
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
        Assert.Equal(7, Modes.Of(Mode.BlackWhite, "Anything", t).Aci);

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
    [InlineData("BlackWhite", Mode.BlackWhite)]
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

    // A true colour as the Display colors window writes it, in a file of commas (Agl:CsvWrite
    // quotes the cell):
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
}
