using System.Globalization;
using F1App.Domain;
using SkiaSharp;

namespace F1App.Visuals.Tests;

/// <summary>
/// The lap chart, rendered offscreen and compared against a committed image.
/// </summary>
/// <remarks>
/// This is the automated proof that the chart still draws what it is given, and it needs no device, no emulator and no
/// MAUI host: <c>SKSurface.Create</c> gives a canvas that is just bytes (docs/research/2026-11-28-testing.md).
///
/// Goldens are <b>geometry-only</b> on purpose. The renderer draws its own labels with the platform's default typeface,
/// and glyph rasterisation is the least portable part of Skia across OSes — a text golden would fail on a different
/// runner for a reason that has nothing to do with the app. <see cref="LabelsChangeTheImageOnlyWhenTextIsDrawn"/> pins that
/// decision so nobody "fixes" it later by adding text to the comparison.
///
/// Regenerate deliberately: set <c>F1APP_APPROVE_GOLDENS=1</c>, run once, inspect the PNGs, commit them.
/// </remarks>
public sealed class LapChartRenderTests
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

        Assert.Equal(ColourAt(bitmap, 0, 0), Palette.Background);
        Assert.Equal(ColourAt(bitmap, Width - 1, Height - 1), Palette.Background);
    }

    [Fact]
    public void AChartWithNoLapsIsTreatedAsEmpty()
    {
        using var bitmap = Render(new LapChartData(0, [], [], null));

        Assert.Equal(ColourAt(bitmap, Width / 2, Height / 2), Palette.Background);
    }

    [Fact]
    public void TwoDriversProduceTwoDistinctLineColours()
    {
        using var bitmap = Render(TwoDriverChart());

        var colours = DistinctColours(bitmap);

        // background + grid + two series at least; the exact count is not the point, "more than a grid" is.
        Assert.True(colours.Count >= 4, $"expected at least 4 colours, saw {colours.Count}");
        Assert.Contains(Palette.TeleCyan, colours);
        Assert.Contains(Palette.TeleYellow, colours);
    }

    [Fact]
    public void AChartThatMatchesItsGoldenIsUnchanged()
    {
        using var bitmap = Render(TwoDriverChart());
        var actual = Encode(bitmap);

        var path = Path.Combine(GoldensDirectory(), "lapchart-two-drivers.png");

        if (Environment.GetEnvironmentVariable("F1APP_APPROVE_GOLDENS") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, actual);
            return;
        }

        Assert.True(
            File.Exists(path),
            $"no golden at {path}. Run with F1APP_APPROVE_GOLDENS=1 to create it, inspect it, then commit it.");

        Assert.Equal(File.ReadAllBytes(path), actual);
    }

    /// <summary>
    /// Guards the decision in the class remarks: with text off, a label change must not move a single pixel, and with
    /// text on it must.
    /// </summary>
    [Fact]
    public void LabelsChangeTheImageOnlyWhenTextIsDrawn()
    {
        var first = TwoDriverChart();
        var renamed = new LapChartData(
            first.LapCount,
            [.. first.Series.Select(series => series with { Label = "XXX" })],
            first.BestLaps,
            first.SessionBestSeconds);

        using var geometryOnly = Render(first);
        using var geometryOnlyRenamed = Render(renamed);

        Assert.Equal(Encode(geometryOnly), Encode(geometryOnlyRenamed));

        using var withText = Render(first, drawText: true);
        using var withTextRenamed = Render(renamed, drawText: true);

        Assert.NotEqual(Encode(withText), Encode(withTextRenamed));
    }

    private static LapChartData TwoDriverChart()
    {
        // Two cars, ten laps, positions swapped once and a lap with no timing: a gap in the line is the behaviour the
        // chart exists to show, so the golden has to contain one. Positions are 1-based, as published.
        return new LapChartData(
            LapCount: 10,
            Series:
            [
                new LapSeries("max_verstappen", "VER", [1, 1, 1, 2, 2, 2, 1, 1, 1, null]),
                new LapSeries("norris", "NOR", [2, 2, 2, 1, 1, 1, 2, 2, 2, 2]),
            ],
            BestLaps: [],
            SessionBestSeconds: null);
    }

    private static SKBitmap Render(LapChartData? chart, bool drawText = false)
    {
        var info = new SKImageInfo(Width, Height);
        using var surface = SKSurface.Create(info);
        using var renderer = new LapChartRenderer();

        renderer.Draw(surface.Canvas, Width, Height, chart, Palette, drawText);
        surface.Canvas.Flush();

        var bitmap = new SKBitmap(info);
        surface.ReadPixels(info, bitmap.GetPixels(), bitmap.RowBytes, 0, 0);
        return bitmap;
    }

    private static SKColor ColourAt(SKBitmap bitmap, int x, int y) => bitmap.GetPixel(x, y);

    private static HashSet<SKColor> DistinctColours(SKBitmap bitmap)
    {
        var colours = new HashSet<SKColor>();

        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                colours.Add(bitmap.GetPixel(x, y));
            }
        }

        return colours;
    }

    /// <summary>The share of plot pixels that are not background — a label-independent measure of how much is drawn.</summary>
    private static string Coverage(SKBitmap bitmap)
    {
        var drawn = 0;

        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y) != Palette.Background)
                {
                    drawn++;
                }
            }
        }

        return drawn.ToString(CultureInfo.InvariantCulture);
    }

    private static byte[] Encode(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>
    /// The golden directory in the <b>source</b> tree, found by walking up from the test binary.
    /// </summary>
    /// <remarks>
    /// Approval has to write where a commit can pick the file up: a PNG written into <c>bin/</c> would pass the test on the
    /// machine that created it and be missing everywhere else, which is the worst kind of green.
    /// </remarks>
    private static string GoldensDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "F1App.Visuals.Tests.csproj")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine(directory!.FullName, "goldens");
    }
}
