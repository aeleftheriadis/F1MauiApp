using System.Collections.Immutable;
using F1App.Domain;
using SkiaSharp;

namespace F1App.Visuals.Tests;

/// <summary>
/// The track map and the speed comparison, rendered offscreen and compared against committed images.
/// </summary>
/// <remarks>
/// The track is the surface where a wrong pixel is a wrong claim about where a car was, so it is the one that most needs a
/// check that does not depend on someone looking at a phone. Both suites draw onto an <c>SKSurface</c> — no device, no
/// emulator, no MAUI host — and compare geometry only, because glyph rasterisation differs across OSes
/// (docs/research/2026-11-28-testing.md).
/// </remarks>
public sealed class TrackAndCompareRenderTests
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
    public void ATrackWithNoOutlineDrawsOnlyTheBackground()
    {
        using var bitmap = RenderTrack(outline: null, [], drawMarkers: false);

        Assert.Equal(Palette.Background, bitmap.GetPixel(Width / 2, Height / 2));
    }

    [Fact]
    public void TheOutlineAndTheStartMarkerAreDrawn()
    {
        using var bitmap = RenderTrack(Outline(), [], drawMarkers: false);

        var colours = DistinctColours(bitmap);

        Assert.Contains(Palette.TextSecondary, colours);   // the centreline
        Assert.Contains(Palette.Live, colours);            // start/finish
    }

    [Fact]
    public void BrakingIsShownInTheLiveColourRatherThanTheTeamColour()
    {
        var teamColour = new SKColor(0x00, 0x90, 0xD0);
        var marker = new TrackMarker(0.5f, 0.5f, "VER", teamColour, Braking: true, DrsActive: false);

        using var braking = RenderTrack(Outline(), [marker], drawMarkers: true);
        var brakingColours = DistinctColours(braking);

        Assert.Contains(Palette.Live, brakingColours);
        Assert.DoesNotContain(teamColour, brakingColours);

        var cruising = marker with { Braking = false };
        using var moving = RenderTrack(Outline(), [cruising], drawMarkers: true);

        Assert.Contains(teamColour, DistinctColours(moving));
    }

    [Fact]
    public void MarkersAreOnlyDrawnWhenAsked()
    {
        var marker = new TrackMarker(0.5f, 0.5f, "VER", new SKColor(0x00, 0x90, 0xD0), Braking: false, DrsActive: false);

        using var withoutMarkers = RenderTrack(Outline(), [marker], drawMarkers: false);
        using var withMarkers = RenderTrack(Outline(), [marker], drawMarkers: true);

        Assert.NotEqual(Encode(withoutMarkers), Encode(withMarkers));
    }

    [Fact]
    public void CoincidentMarkersDrawBothLabelsWhenTextIsOn()
    {
        var first = new TrackMarker(0.5f, 0.5f, "VER", new SKColor(0x00, 0x90, 0xD0), Braking: false, DrsActive: false);
        var second = first with { Code = "NOR" };

        using var one = RenderTrack(Outline(), [first], drawMarkers: true, drawText: true);
        using var two = RenderTrack(Outline(), [first, second], drawMarkers: true, drawText: true);

        Assert.NotEqual(Encode(one), Encode(two));
    }

    [Fact]
    public void ATrackMatchingItsGoldenIsUnchanged()
    {
        var markers = new[]
        {
            new TrackMarker(0.10f, 0.10f, "VER", new SKColor(0x00, 0x90, 0xD0), Braking: false, DrsActive: false),
            new TrackMarker(0.80f, 0.70f, "NOR", new SKColor(0xFF, 0x87, 0x00), Braking: true, DrsActive: true),
        };

        AssertMatchesGolden("track-two-markers.png", RenderTrack(Outline(), markers, drawMarkers: true));
    }

    [Fact]
    public void AComparisonWithNoTracesIsEmptyAndOneWithTracesIsNot()
    {
        using var empty = RenderCompare(null, null);
        Assert.Equal(Palette.Background, empty.GetPixel(Width / 2, Height / 2));

        using var plotted = RenderCompare(Trace(1, 40, 300), Trace(2, 40, 250));
        var colours = DistinctColours(plotted);

        Assert.Contains(Palette.Live, colours);
        Assert.Contains(Palette.SectorPersonal, colours);
    }

    [Fact]
    public void AComparisonMatchingItsGoldenIsUnchanged()
    {
        AssertMatchesGolden("compare-two-traces.png", RenderCompare(Trace(1, 40, 300), Trace(2, 40, 250)));
    }

    [Fact]
    public void BothTracesAreDrawnAgainstTheSameAxes()
    {
        // The point of the chart: a short window plotted against its own maximum would look like a long one. Give one
        // trace twice the duration and the other must be compressed, not stretched - so the rendered images differ from
        // two traces that share a duration.
        using var even = RenderCompare(Trace(1, 40, 300), Trace(2, 40, 300));
        using var uneven = RenderCompare(Trace(1, 80, 300), Trace(2, 40, 300));

        Assert.NotEqual(Encode(even), Encode(uneven));
    }

    private static TrackOutline Outline()
    {
        // Unit space, because that is what the loader stores: TrackOutline.FromRaw maps raw GPS through
        // Bounds.ToUnitSpace before handing the outline on, and the renderer plots those coordinates directly.
        var points = ImmutableArray.CreateBuilder<TrackPoint>();

        for (var step = 0; step <= 60; step++)
        {
            var angle = step / 60.0 * Math.PI * 2;
            points.Add(new TrackPoint(
                (float)(0.5 + (Math.Cos(angle) * 0.35)),
                (float)(0.5 + (Math.Sin(angle) * 0.25))));
        }

        var array = points.ToImmutable();
        return new TrackOutline(array, TrackBounds.Of(array.AsSpan()));
    }

    private static SpeedTrace Trace(int number, int samples, double topSpeed)
    {
        var seconds = new double[samples];
        var speeds = new double[samples];

        for (var index = 0; index < samples; index++)
        {
            seconds[index] = index * 0.1;
            speeds[index] = topSpeed * Math.Abs(Math.Sin(index / 6.0));
        }

        return new SpeedTrace(number.ToString(System.Globalization.CultureInfo.InvariantCulture), seconds, speeds);
    }

    private static SKBitmap RenderTrack(TrackOutline? outline, TrackMarker[] markers, bool drawMarkers, bool drawText = false)
    {
        var info = new SKImageInfo(Width, Height);
        using var surface = SKSurface.Create(info);
        using var renderer = new TrackRenderer();

        renderer.Draw(
            surface.Canvas,
            Width,
            Height,
            outline,
            markers,
            drawMarkers,
            Palette,
            placeholder: "no circuit selected",
            drawText: drawText);

        return Snapshot(surface, info);
    }

    private static SKBitmap RenderCompare(SpeedTrace? left, SpeedTrace? right)
    {
        var info = new SKImageInfo(Width, Height);
        using var surface = SKSurface.Create(info);
        using var renderer = new CompareRenderer();

        renderer.Draw(surface.Canvas, Width, Height, left, right, Palette, drawText: false);

        return Snapshot(surface, info);
    }

    private static SKBitmap Snapshot(SKSurface surface, SKImageInfo info)
    {
        surface.Canvas.Flush();
        var bitmap = new SKBitmap(info);
        surface.ReadPixels(info, bitmap.GetPixels(), bitmap.RowBytes, 0, 0);
        return bitmap;
    }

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

    private static byte[] Encode(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>Compares against a committed golden, or writes it when <c>F1APP_APPROVE_GOLDENS=1</c>.</summary>
    private static void AssertMatchesGolden(string name, SKBitmap bitmap)
    {
        using (bitmap)
        {
            var path = Path.Combine(GoldensDirectory(), name);
            var actual = Encode(bitmap);

            if (Environment.GetEnvironmentVariable("F1APP_APPROVE_GOLDENS") == "1")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, actual);
                return;
            }

            Assert.True(File.Exists(path), $"no golden at {path}. Run with F1APP_APPROVE_GOLDENS=1, inspect, commit.");
            Assert.Equal(File.ReadAllBytes(path), actual);
        }
    }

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
