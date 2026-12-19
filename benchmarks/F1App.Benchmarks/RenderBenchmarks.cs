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
    internal static readonly ChartPalette Palette = new(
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
        _renderer.Draw(_surface.Canvas, 320, 200, _chart, Palette, drawText: false);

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

/// <summary>The track map: a 400-point centreline and a full field of cars.</summary>
[MemoryDiagnoser]
public class TrackRenderBenchmarks
{
    private readonly TrackRenderer _renderer = new();
    private readonly SKSurface _surface = SKSurface.Create(new SKImageInfo(320, 200));
    private readonly TrackOutline _outline = UnitCircle(400);
    private readonly TrackMarker[] _markers = Field(20);

    [GlobalCleanup]
    public void Cleanup()
    {
        _renderer.Dispose();
        _surface.Dispose();
    }

    [Benchmark]
    public void TwentyCarsOnTheMap() =>
        _renderer.Draw(_surface.Canvas, 320, 200, _outline, _markers, true, LapChartRenderBenchmarks.Palette, placeholder: null);

    private static TrackOutline UnitCircle(int points)
    {
        var builder = ImmutableArray.CreateBuilder<TrackPoint>(points);

        for (var step = 0; step < points; step++)
        {
            var angle = step / (double)points * Math.PI * 2;
            builder.Add(new TrackPoint(
                (float)(0.5 + (Math.Cos(angle) * 0.4)),
                (float)(0.5 + (Math.Sin(angle) * 0.3))));
        }

        var array = builder.MoveToImmutable();
        return new TrackOutline(array, TrackBounds.Of(array.AsSpan()));
    }

    private static TrackMarker[] Field(int cars)
    {
        var markers = new TrackMarker[cars];

        for (var index = 0; index < cars; index++)
        {
            var angle = index / (double)cars * Math.PI * 2;
            markers[index] = new TrackMarker(
                (float)(0.5 + (Math.Cos(angle) * 0.4)),
                (float)(0.5 + (Math.Sin(angle) * 0.3)),
                $"D{index + 1:00}",
                new SKColor(0x00, 0x90, 0xD0),
                Braking: index % 5 == 0,
                DrsActive: index % 3 == 0);
        }

        return markers;
    }
}

/// <summary>The head-to-head plot: two 400-sample traces.</summary>
[MemoryDiagnoser]
public class CompareRenderBenchmarks
{
    private readonly CompareRenderer _renderer = new();
    private readonly SKSurface _surface = SKSurface.Create(new SKImageInfo(320, 200));
    private readonly SpeedTrace _left = Trace("VER", 400, 320);
    private readonly SpeedTrace _right = Trace("NOR", 400, 315);

    [GlobalCleanup]
    public void Cleanup()
    {
        _renderer.Dispose();
        _surface.Dispose();
    }

    [Benchmark]
    public void TwoSpeedTraces() =>
        _renderer.Draw(_surface.Canvas, 320, 200, _left, _right, LapChartRenderBenchmarks.Palette);

    private static SpeedTrace Trace(string code, int samples, double topSpeed)
    {
        var seconds = new double[samples];
        var speeds = new double[samples];

        for (var index = 0; index < samples; index++)
        {
            seconds[index] = index * 0.25;
            speeds[index] = topSpeed * Math.Abs(Math.Sin(index / 9.0));
        }

        return new SpeedTrace(code, seconds, speeds);
    }
}
