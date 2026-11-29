using System.Collections.Immutable;
using BenchmarkDotNet.Attributes;
using F1App.Domain;
using F1App.Visuals;
using SkiaSharp;

namespace F1App.Benchmarks;

/// <summary>
/// The lap chart's draw call, measured offscreen — the surface a user sees redrawn on every invalidation.
/// </summary>
/// <remarks>
/// This is only measurable because the drawing lives in <c>F1App.Visuals</c> rather than inside a MAUI page
/// (docs/research/2026-11-28-testing.md). The canvas is a 320×200 raster surface, the same size the golden test uses.
/// </remarks>
[MemoryDiagnoser]
public class LapChartRenderBenchmarks
{
    private static readonly ChartPalette Palette = new(
        Background: new SKColor(0x0F, 0x11, 0x14),
        Border: new SKColor(0x2A, 0x2E, 0x35),
        TextSecondary: new SKColor(0x9A, 0xA2, 0xAD),
        Live: new SKColor(0xE8, 0x00, 0x2D),
        SectorBest: new SKColor(0x9B, 0x5C, 0xFF),
        TeleCyan: new SKColor(0x00, 0xD2, 0xBE),
        TeleLime: new SKColor(0xC6, 0xF5, 0x00),
        TelePurple: new SKColor(0xB8, 0x6B, 0xFF),
        TeleYellow: new SKColor(0xFF, 0xD1, 0x00));

    private readonly LapChartRenderer _renderer = new();
    private readonly SKSurface _surface = SKSurface.Create(new SKImageInfo(320, 200));
    private readonly LapChartData _chart = TwentyCarRace();

    [GlobalCleanup]
    public void Cleanup()
    {
        _renderer.Dispose();
        _surface.Dispose();
    }

    [Benchmark]
    public void TwentyCarsSixtyLaps() =>
        _renderer.Draw(_surface.Canvas, 320, 200, _chart, Palette);

    [Benchmark]
    public void WithText() =>
        _renderer.Draw(_surface.Canvas, 320, 200, _chart, Palette, drawText: true);

    private static LapChartData TwentyCarRace()
    {
        var series = ImmutableArray.CreateBuilder<LapSeries>();

        for (var driver = 1; driver <= 20; driver++)
        {
            var positions = ImmutableArray.CreateBuilder<int?>();

            for (var lap = 1; lap <= 60; lap++)
            {
                // A plausible running order: each car drifts a place or two around its grid slot.
                positions.Add(1 + ((driver + (lap / 10)) % 20));
            }

            series.Add(new LapSeries($"driver_{driver}", $"D{driver}", positions.ToImmutable()));
        }

        return new LapChartData(60, series.ToImmutable(), [], null);
    }
}
