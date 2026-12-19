using System.Collections.Immutable;
using F1App.Domain;
using SkiaSharp;

namespace F1App.Visuals.Tests;

public sealed class LapChartAllocationTests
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
    public void RepeatedGeometryDrawsReuseCachedPaths()
    {
        using var renderer = new LapChartRenderer();
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        var chart = TwentyCarRace();

        for (var index = 0; index < 8; index++)
        {
            renderer.Draw(surface.Canvas, Width, Height, chart, Palette, drawText: false);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 16; index++)
        {
            renderer.Draw(surface.Canvas, Width, Height, chart, Palette, drawText: false);
        }

        var bytesPerDraw = (GC.GetAllocatedBytesForCurrentThread() - before) / 16;
        Assert.True(
            bytesPerDraw <= 512,
            $"a 20-car geometry draw allocated {bytesPerDraw} B/draw; budget is 512 B (paths are cached per chart and size)");
    }

    [Fact]
    public void CachedPathsAreInvalidatedWhenTheChartOrSizeChanges()
    {
        using var renderer = new LapChartRenderer();
        var first = TwentyCarRace();
        var second = new LapChartData(
            first.LapCount,
            [.. first.Series.Select(static series => series with
            {
                Positions = [.. series.Positions.Select(static position => position is null ? null : 21 - position)],
            })],
            first.BestLaps,
            first.SessionBestSeconds);

        using var firstAt320 = Render(renderer, Width, Height, first);
        using var firstAt240 = Render(renderer, 240, 160, first);
        using var secondAt240 = Render(renderer, 240, 160, second);

        Assert.NotEqual(Encode(firstAt320), Encode(firstAt240));
        Assert.NotEqual(Encode(firstAt240), Encode(secondAt240));
    }

    private static SKBitmap Render(LapChartRenderer renderer, int width, int height, LapChartData chart)
    {
        var info = new SKImageInfo(width, height);
        using var surface = SKSurface.Create(info);
        renderer.Draw(surface.Canvas, width, height, chart, Palette, drawText: false);
        surface.Canvas.Flush();
        var bitmap = new SKBitmap(info);
        surface.ReadPixels(info, bitmap.GetPixels(), bitmap.RowBytes, 0, 0);
        return bitmap;
    }

    private static LapChartData TwentyCarRace()
    {
        var series = ImmutableArray.CreateBuilder<LapSeries>();

        for (var driver = 1; driver <= 20; driver++)
        {
            var positions = ImmutableArray.CreateBuilder<int?>();
            for (var lap = 1; lap <= 60; lap++)
            {
                positions.Add(1 + ((driver + (lap / 10)) % 20));
            }

            series.Add(new LapSeries($"driver_{driver}", $"D{driver}", positions.ToImmutable()));
        }

        return new LapChartData(60, series.ToImmutable(), [], null);
    }

    private static byte[] Encode(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
