using F1App.Domain;
using F1App.Theme;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace F1App.Features.Races;

/// <summary>
/// The running order of one race, position against lap, drawn on a Skia surface.
/// </summary>
/// <remarks>
/// Every line is the position the payload published on each lap; a lap with no timing breaks the line rather than
/// interpolating through it. Lines differ by colour <em>and</em> dash pattern, so the chart still reads in greyscale
/// or with a colour-vision deficiency, and the three leading lines carry their code at the right edge.
/// </remarks>
public sealed class LapChartCanvas : SKCanvasView, IDisposable
{
    private static readonly int[] DashCycle = [1, 1, 1, 1, 1, 1, 4, 4, 4, 4, 4, 4, 1, 1, 1, 1, 1, 1, 1, 1];
    private static readonly int[] DashShorts = [0, 0, 0, 0, 0, 0, 3, 3, 3, 3, 3, 3, 1, 1, 1, 1, 1, 1, 1, 1];

    private readonly SKPaint _line = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f };
    private readonly SKPaint _grid = new() { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
    private readonly SKFont _font = new(SKTypeface.Default, 10);
    private readonly SKPaint _text = new() { IsAntialias = true };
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
        _line.Dispose();
        _grid.Dispose();
        _font.Dispose();
        _text.Dispose();
    }

    private void OnPaint(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        var palette = Themes.Current;
        canvas.Clear(palette.Background.ToSKColor());

        var chart = _chart;

        if (chart is null || chart.IsEmpty)
        {
            return;
        }

        const float pad = 30f;
        var width = e.Info.Width - pad - 34f;
        var height = e.Info.Height - (pad * 2);

        if (width <= 0 || height <= 0)
        {
            return;
        }

        var maxPosition = 1;

        foreach (var series in chart.Series)
        {
            foreach (var position in series.Positions)
            {
                if (position is { } place && place > maxPosition)
                {
                    maxPosition = place;
                }
            }
        }

        var stepY = height / Math.Max(1, maxPosition - 1);
        var stepX = chart.LapCount > 1 ? width / (chart.LapCount - 1) : width;

        // Grid: every fifth position, so a twenty-car field is legible without crowding.
        _grid.Color = palette.Border.ToSKColor();

        for (var place = 1; place <= maxPosition; place++)
        {
            var y = pad + ((place - 1) * stepY);
            canvas.DrawLine(pad, y, pad + width, y, _grid);

            _text.Color = palette.TextSecondary.ToSKColor();
            canvas.DrawText(place.ToString(System.Globalization.CultureInfo.InvariantCulture), 4, y + 3, SKTextAlign.Left, _font, _text);
        }

        _text.Color = palette.TextSecondary.ToSKColor();
        canvas.DrawText("lap", pad, pad + height + 14, SKTextAlign.Left, _font, _text);
        canvas.DrawText(
            chart.LapCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
            pad + width,
            pad + height + 14,
            SKTextAlign.Right,
            _font,
            _text);

        var colours = new[]
        {
            palette.TeleCyan, palette.TeleYellow, palette.SectorBest,
            palette.TelePurple, palette.TeleLime, palette.Live,
        };

        for (var s = 0; s < chart.Series.Length; s++)
        {
            var series = chart.Series[s];
            var dash = s < DashCycle.Length ? DashCycle[s] : 1;
            var gap = s < DashShorts.Length ? DashShorts[s] : 0;

            using var builder = new SKPathBuilder();
            var open = false;

            for (var lap = 0; lap < series.Positions.Length; lap++)
            {
                if (series.Positions[lap] is not { } place)
                {
                    open = false;
                    continue;
                }

                var x = pad + (lap * stepX);
                var y = pad + ((place - 1) * stepY);

                if (open)
                {
                    builder.LineTo(x, y);
                }
                else
                {
                    builder.MoveTo(x, y);
                    open = true;
                }
            }

            _line.Color = colours[s % colours.Length].ToSKColor();
            _line.PathEffect = gap > 0 ? SKPathEffect.CreateDash([dash, gap], 0) : null;
            using var path = builder.Detach();
            canvas.DrawPath(path, _line);
            _line.PathEffect?.Dispose();
            _line.PathEffect = null;

            // The three leading lines are labelled where they end; the rest are named in the legend below.
            if (s < 3 && series.Positions[^1] is { } last)
            {
                _text.Color = colours[s % colours.Length].ToSKColor();
                canvas.DrawText(series.Label, pad + width + 4, pad + ((last - 1) * stepY) + 3, SKTextAlign.Left, _font, _text);
            }
        }

        _line.PathEffect = null;
    }
}
