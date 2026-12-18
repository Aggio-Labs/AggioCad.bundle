// The reading of the plot style tables (Installer\Lineweights\Core\PlotStyles.cs) and the widths
// (Widths.cs), on the plot styles shipped with AggioCad and on a table written here.

using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using AggioCad.Lineweights.Core;
using Xunit;

public class PlotStylesTests
{
    [Fact]
    public void ReadsTheStandardCtb()
    {
        var t = PlotStyleTable.Read(Res("Agl Standard.ctb"));
        Assert.True(t.ColorDependent);
        Assert.Equal(255, t.Styles.Count);
        Assert.Equal(27, t.Lineweights.Count);
        Assert.Equal(0.35, t.Lineweights[10]);
        var red = t.OfColor(1);
        Assert.Equal("Color_1", red.Name);
        Assert.Equal(7, red.Lineweight);
        Assert.Equal(0.20, t.Millimetres(red));
        Assert.Equal(2, red.EndStyle);
        Assert.Null(t.OfColor(0));
        Assert.Null(t.OfColor(256));
    }

    [Fact]
    public void ReadsEveryShippedCtb()
    {
        foreach (var f in Directory.GetFiles(Path.GetDirectoryName(Res("x")), "*.ctb", SearchOption.AllDirectories))
        {
            var t = PlotStyleTable.Read(f);
            Assert.True(t.ColorDependent, f);
            for (int aci = 1; aci <= 255; aci++)
                Assert.NotNull(t.Millimetres(t.OfColor(aci)));
        }
    }

    private static string Res(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Contents", "Resources")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir.FullName, "Contents", "Resources", "Res", "Printers", "Plot Styles", name);
    }

    /// <summary>
    /// A table as AutoCAD writes it: the header, then the text compressed.
    /// </summary>
    private static byte[] Write(string text)
    {
        var body = Encoding.Latin1.GetBytes(text + "\0");
        using var packed = new MemoryStream();
        using (var z = new ZLibStream(packed, CompressionLevel.Optimal, true)) z.Write(body);
        var head = new MemoryStream();
        head.Write(Encoding.ASCII.GetBytes("PIAFILEVERSION_2.0,STBVER1,compress\r\npmzlibcodec"));
        head.Write(BitConverter.GetBytes(0u));
        head.Write(BitConverter.GetBytes((uint)body.Length));
        head.Write(BitConverter.GetBytes((uint)packed.Length));
        head.Write(packed.ToArray());
        Assert.Equal(60 + packed.Length, head.Length);
        return head.ToArray();
    }

    [Fact]
    public void ReadsANamedTable()
    {
        string text = string.Join("\n",
            "description=\"Test",
            "aci_table_available=FALSE",
            "scale_factor=1.0",
            "plot_style{",
            " 0{",
            "  name=\"Normal",
            "  lineweight=255",
            "  end_style=4",
            " }",
            " 1{",
            "  name=\"Épais",
            "  lineweight=10",
            "  end_style=0",
            " }",
            "}",
            "custom_lineweight_table{",
            " 0=0.0",
            " 10=0.35",
            "}");
        var t = PlotStyleTable.Parse(PlotStyleTable.Text(Write(text)));
        Assert.False(t.ColorDependent);
        Assert.Null(t.OfColor(1));
        Assert.Null(t.Millimetres(t.OfName("Normal")));      // Use object lineweight
        Assert.Equal(0.35, t.Millimetres(t.OfName("épais")));
        Assert.Equal(0, t.OfName("Épais").EndStyle);
        Assert.Null(t.OfName("Other"));
    }

    [Fact]
    public void RefusesAnotherFile()
    {
        Assert.Throws<InvalidDataException>(() => PlotStyleTable.Text(Encoding.ASCII.GetBytes("not a table")));
    }

    [Theory]
    [InlineData(0.35, 50, true, 17.5)] // 1:50, millimetres
    [InlineData(0.35, 0.05, true, 0.0175)] // 1:50 in a drawing in metres (1 mm = 0.05 m)
    [InlineData(0.35, 48, false, 0.6614173)] // 1/4" = 1'-0", inches
    [InlineData(0.50, 1, true, 0.5)] // paper space, millimetres
    [InlineData(0.00, 50, true, 0)] // 0.00 mm: the thinnest line, drawn as AutoCAD does
    [InlineData(0.35, 0, true, 0)]
    public void WidthAtScale(double mm, double scale, bool metric, double expected)
    {
        Assert.Equal(expected, Widths.Of(mm, scale, metric), 6);
    }

    [Fact]
    public void MillimetresOfALineweight()
    {
        Assert.Equal(0.35, Widths.Millimetres(35));
        Assert.Equal(2.11, Widths.Millimetres(211));
        Assert.Null(Widths.Millimetres(-1));
        Assert.Null(Widths.Millimetres(-3));
    }

    /// <summary>
    /// The lineweight chosen for layer 0 or for the layers that do not plot (hundredths of mm),
    /// null when not set: their own.
    /// </summary>
    [Theory]
    [InlineData("13", 13)]
    [InlineData(" 0 ", 0)]
    [InlineData("211", 211)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("212", null)]
    [InlineData("-1", null)]
    [InlineData("0.13", null)]
    public void ReadsTheLineweightChosen(string setting, int? expected) => Assert.Equal(expected, Widths.Chosen(setting));

    [Theory]
    [InlineData("Defpoints", true)]
    [InlineData("defpoints", true)]
    [InlineData("Plan|Defpoints", true)]
    [InlineData("0", false)]
    [InlineData("A-Anno-Defpoints", false)]
    public void KnowsDefpointsNeverPlots(string layer, bool never) => Assert.Equal(never, Widths.NeverPlots(layer));
}
