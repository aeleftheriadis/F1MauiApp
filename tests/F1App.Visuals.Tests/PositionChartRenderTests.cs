using F1App.Domain;
using SkiaSharp;

namespace F1App.Visuals.Tests;

/// <summary>
/// The position-changes chart, rendered offscreen: geometry, gaps, non-colour line styles and accessible legend text.
/// </summary>
public sealed class PositionChartRenderTests
{
    private const int Width = 320;
    private const int Height = 200;

    private static readonly ChartPalette Palette = new(
        Background: new SKColor(0x0F, 0x11, 0x14),
        Border: new SKColor(0x2A, 0x2E, 0x35),
        TextPrimary: new SKColor(0xF2, 0xF4, 0xF7),
        TextSecondary: new SKColor(0x9A, 0xA2, 0xAD),
        Live: new SKColor(0xE8, 0x00, 0x2D),
        SectorBest: new SKColor(0x9B, 0x5C, 0xFF),
        SectorPersonal: new SKColor(0x00, 0xA8, 0x6B),
        TeleCyan: new SKColor(0x00, 0xD2, 0xBE),
        TeleLime: new SKColor(0xC6, 0xF5, 0x00),
        TelePurple: new SKColor(0xB8, 0x6B, 0xFF),
        TeleYellow: new SKColor(0xFF, 0xD1, 0x00));

    [Fact]
    public void AnEmptyChartDrawsNothingButTheBackground()
    {
        using var bitmap = Render(null);

        Assert.Equal(Palette.Background, bitmap.GetPixel(0, 0));
        Assert.Equal(Palette.Background, bitmap.GetPixel(Width - 1, Height - 1));
    }

    [Fact]
    public void P1IsPlottedAtTheTopAndTheLastPositionAtTheBottom()
    {
        var chart = new PositionChartData(100,
        [
            Trace(1, "VER", "00D2BE", [new PositionPoint(0, 1), new PositionPoint(100, 1)]),
            Trace(2, "NOR", "FF8000", [new PositionPoint(0, 20), new PositionPoint(100, 20)]),
        ]);

        using var bitmap = Render(chart);
        var leader = Bounds(bitmap, new SKColor(0x00, 0xD2, 0xBE));
        var last = Bounds(bitmap, new SKColor(0xFF, 0x80, 0x00));

        Assert.NotNull(leader);
        Assert.NotNull(last);
        Assert.True(leader!.Value.Top < Height / 2, $"P1 should be in the top half, saw y={leader.Value.Top}");
        Assert.True(last!.Value.Bottom > Height / 2, $"P20 should be in the bottom half, saw y={last.Value.Bottom}");
    }

    [Fact]
    public void TimeRunsFromTheFirstSampleOnTheLeftToTheLastOnTheRight()
    {
        var chart = new PositionChartData(100,
        [
            Trace(1, "VER", "00D2BE", [new PositionPoint(0, 1)]),
            Trace(2, "NOR", "FF8000", [new PositionPoint(100, 20)]),
        ]);

        using var bitmap = Render(chart);
        var first = Bounds(bitmap, new SKColor(0x00, 0xD2, 0xBE));
        var last = Bounds(bitmap, new SKColor(0xFF, 0x80, 0x00));

        Assert.NotNull(first);
        Assert.NotNull(last);
        Assert.True(first!.Value.Left <= 32, $"the first sample should sit at the left edge, saw x={first.Value.Left}");
        Assert.True(last!.Value.Right >= Width - 40, $"the last sample should sit near the right edge, saw x={last.Value.Right}");
    }

    [Fact]
    public void AGapInATraceBreaksTheLineInsteadOfJoiningThroughIt()
    {
        var continuous = new PositionChartData(100,
        [
            Trace(1, "VER", "00D2BE", [new PositionPoint(0, 1), new PositionPoint(100, 1)]),
        ]);
        var gapped = new PositionChartData(100,
        [
            Trace(1, "VER", "00D2BE", [new PositionPoint(0, 1), new PositionPoint(50, null), new PositionPoint(100, 1)]),
        ]);

        using var solid = Render(continuous);
        using var broken = Render(gapped);

        var x = Width / 2;
        Assert.NotEqual(Palette.Border, solid.GetPixel(x, 30));
        Assert.Equal(Palette.Border, broken.GetPixel(x, 30));
    }

    [Fact]
    public void ASingleSampleIsDrawnAsAMarkerRatherThanAnInventedLine()
    {
        var chart = new PositionChartData(100,
        [
            Trace(1, "VER", "00D2BE", [new PositionPoint(0, 5)]),
        ]);

        using var bitmap = Render(chart);
        var bounds = Bounds(bitmap, new SKColor(0x00, 0xD2, 0xBE));

        Assert.NotNull(bounds);
        Assert.True(bounds.Value.Right - bounds.Value.Left <= 8, "a single sample must not stretch into a line");
    }

    [Fact]
    public void TeamColourIsUsedWhenPublishedAndThePaletteOtherwise()
    {
        var chart = new PositionChartData(100,
        [
            Trace(1, "VER", "00D2BE", [new PositionPoint(0, 1), new PositionPoint(100, 1)]),
            Trace(2, "NOR", null, [new PositionPoint(0, 2), new PositionPoint(100, 2)]),
        ]);

        using var bitmap = Render(chart);

        Assert.NotNull(Bounds(bitmap, new SKColor(0x00, 0xD2, 0xBE)));
        Assert.NotNull(Bounds(bitmap, Palette.TeleYellow));
    }

    [Fact]
    public void LegendNamesEveryDriverWithALineStyleFinalPlaceAndCoverage()
    {
        var chart = new PositionChartData(100,
        [
            Trace(1, "VER", "00D2BE", [new PositionPoint(0, 2), new PositionPoint(50, 1), new PositionPoint(100, 1)]),
            Trace(2, "NOR", "00D2BE", [new PositionPoint(0, 1), new PositionPoint(50, 2)]),
        ]);

        var lines = PositionChartRenderer.LegendLines(chart);

        Assert.Equal(2, lines.Count);
        Assert.Contains("VER", lines[0], StringComparison.Ordinal);
        Assert.Contains("solid", lines[0], StringComparison.Ordinal);
        Assert.Contains("final P1", lines[0], StringComparison.Ordinal);
        Assert.Contains("race time 0:00 to 1:40", lines[0], StringComparison.Ordinal);
        Assert.Contains("3 samples", lines[0], StringComparison.Ordinal);

        Assert.Contains("NOR", lines[1], StringComparison.Ordinal);
        Assert.Contains("long dash", lines[1], StringComparison.Ordinal);
        Assert.Contains("final P2", lines[1], StringComparison.Ordinal);
        Assert.Contains("race time 0:00 to 0:50", lines[1], StringComparison.Ordinal);

        var summary = PositionChartRenderer.DescribeSummary(chart);
        Assert.Contains("2 drivers", summary, StringComparison.Ordinal);
        Assert.Contains("5 samples", summary, StringComparison.Ordinal);
        Assert.Contains("solid", summary, StringComparison.Ordinal);
        Assert.Contains("long dash", summary, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyChartLegendSaysUnavailable()
    {
        Assert.Empty(PositionChartRenderer.LegendLines(null));
        Assert.Equal("Position changes unavailable: no position samples", PositionChartRenderer.DescribeSummary(null));
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(90, "1:30")]
    [InlineData(3661, "1:01:01")]
    public void FormatRaceTime_ReadsElapsedRaceSeconds(double seconds, string expected) =>
        Assert.Equal(expected, PositionChartRenderer.FormatRaceTime(seconds));

    private static PositionTrace Trace(
        int number,
        string label,
        string? colour,
        PositionPoint[] points) =>
        new(number, label, colour, [.. points]);

    private static SKBitmap Render(PositionChartData? chart)
    {
        var info = new SKImageInfo(Width, Height);
        using var surface = SKSurface.Create(info);
        using var renderer = new PositionChartRenderer();

        renderer.Draw(surface.Canvas, Width, Height, chart, Palette, drawText: false);
        surface.Canvas.Flush();

        var bitmap = new SKBitmap(info);
        surface.ReadPixels(info, bitmap.GetPixels(), bitmap.RowBytes, 0, 0);
        return bitmap;
    }

    private static SKRectI? Bounds(SKBitmap bitmap, SKColor colour)
    {
        var left = int.MaxValue;
        var top = int.MaxValue;
        var right = int.MinValue;
        var bottom = int.MinValue;

        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) != colour)
                {
                    continue;
                }

                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        }

        return left == int.MaxValue ? null : new SKRectI(left, top, right, bottom);
    }
}
