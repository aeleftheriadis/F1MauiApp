using F1App.Domain;
using F1App.Theme;
using F1App.Visuals;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace F1App.Features.Races;

/// <summary>
/// The running order of one race, position against lap, drawn on a Skia surface.
/// </summary>
/// <remarks>
/// The drawing lives in <see cref="LapChartRenderer"/> (`F1App.Visuals`), which takes a canvas, a size and a
/// <see cref="ChartPalette"/> and knows nothing about MAUI. This class is the surface: it owns the view, feeds the
/// renderer, and maps the current theme onto the palette. That split is what lets the chart be tested and benchmarked
/// offscreen — see docs/research/2026-11-28-testing.md.
/// </remarks>
public sealed class LapChartCanvas : SKCanvasView, IDisposable
{
    private readonly LapChartRenderer _renderer = new();
    private LapChartData? _chart;

    /// <summary>Creates the canvas.</summary>
    public LapChartCanvas()
    {
        BackgroundColor = Themes.Current.Background;
        HeightRequest = 260;
        PaintSurface += OnPaint;
        SemanticProperties.SetDescription(this, "Lap chart: running position by lap");
    }

    /// <summary>Replaces the plotted chart and redraws.</summary>
    public void Show(LapChartData? chart)
    {
        _chart = chart;
        InvalidateSurface();
    }

    /// <summary>Releases the drawing resources.</summary>
    public void Dispose()
    {
        PaintSurface -= OnPaint;
        _renderer.Dispose();
    }

    private void OnPaint(object? sender, SKPaintSurfaceEventArgs e) =>
        _renderer.Draw(e.Surface.Canvas, e.Info.Width, e.Info.Height, _chart, ChartPalettes.From(Themes.Current));
}
