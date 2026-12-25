using F1App.Domain;
using F1App.Theme;
using F1App.Visuals;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace F1App.Features.Races;

/// <summary>
/// One race's position changes, classified place against elapsed race time, drawn on a Skia surface.
/// </summary>
/// <remarks>
/// The drawing lives in <see cref="PositionChartRenderer"/> (`F1App.Visuals`), which takes a canvas, a size and a
/// <see cref="ChartPalette"/> and knows nothing about MAUI. This class is the surface and carries the accessible
/// description built from the chart's legend.
/// </remarks>
public sealed class PositionChartCanvas : SKCanvasView, IDisposable
{
    private readonly PositionChartRenderer _renderer = new();
    private PositionChartData? _chart;

    /// <summary>Creates the canvas.</summary>
    public PositionChartCanvas()
    {
        BackgroundColor = Themes.Current.Background;
        HeightRequest = 280;
        PaintSurface += OnPaint;
        SemanticProperties.SetDescription(this, "Position changes chart: classified place by race time");
    }

    /// <summary>Replaces the plotted chart and its accessible description, and redraws.</summary>
    public void Show(PositionChartData? chart, string? description = null)
    {
        _chart = chart;

        if (!string.IsNullOrWhiteSpace(description))
        {
            SemanticProperties.SetDescription(this, description);
        }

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
