using System.Globalization;
using F1App.Domain;
using SkiaSharp;

namespace F1App.Visuals;

/// <summary>
/// Draws a race's running order — position against lap — onto any canvas.
/// </summary>
/// <remarks>
/// Moved here from <c>LapChartCanvas</c> in the app so the drawing is testable and benchmarkable without a MAUI host
/// (see <c>docs/research/2026-11-28-testing.md</c>). The drawing itself is unchanged: every line is the position the
/// payload published on each lap, a lap with no timing breaks the line rather than interpolating through it, and lines
/// differ by colour <em>and</em> dash pattern so the chart reads in greyscale too.
///
/// Paints and the font are fields, not locals: this is called on every surface invalidation, and allocating four paints
/// per frame is exactly the kind of per-frame cost the drawing tests now make visible.
/// </remarks>
public sealed class LapChartRenderer : IDisposable
{
    private static readonly int[] DashCycle = [1, 1, 1, 1, 1, 1, 4, 4, 4, 4, 4, 4, 1, 1, 1, 1, 1, 1, 1, 1];
    private static readonly int[] DashShorts = [0, 0, 0, 0, 0, 0, 3, 3, 3, 3, 3, 3, 1, 1, 1, 1, 1, 1, 1, 1];

    private readonly SKPathEffect?[] _dashEffects = new SKPathEffect?[20];
    private readonly SKPaint _line = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f };
    private readonly SKPaint _grid = new() { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
    private readonly SKFont _font = new(SKTypeface.Default, 10);
    private readonly SKPaint _text = new() { IsAntialias = true };

    /// <summary>Draws the chart and clears the canvas to the palette's background first.</summary>
    /// <param name="canvas">The canvas to draw on — a MAUI surface in the app, an offscreen surface in a test.</param>
    /// <param name="width">Canvas width in pixels.</param>
    /// <param name="height">Canvas height in pixels.</param>
    /// <param name="chart">The chart to plot, or <see langword="null"/> to draw only the background.</param>
    /// <param name="palette">The colours to draw with.</param>
    /// <param name="drawText">
    /// Whether to draw axis numbers and series labels. Tests pass <see langword="false"/>: glyph rasterisation is the least
    /// portable part of Skia, so a golden image that contains text passes where it was created and fails on a different
    /// runner for a reason unrelated to the app (<c>docs/research/2026-11-28-testing.md</c>).
    /// </param>
    public void Draw(
        SKCanvas canvas,
        int width,
        int height,
        LapChartData? chart,
        ChartPalette palette,
        bool drawText = true)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(palette);

        canvas.Clear(palette.Background);

        if (chart is null || chart.IsEmpty)
        {
            return;
        }

        const float pad = 30f;
        var plotWidth = width - pad - 34f;
        var plotHeight = height - (pad * 2);

        if (plotWidth <= 0 || plotHeight <= 0)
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

        var stepY = plotHeight / Math.Max(1, maxPosition - 1);
        var stepX = chart.LapCount > 1 ? plotWidth / (chart.LapCount - 1) : plotWidth;

        // Grid: one line per position, so a twenty-car field is legible without crowding.
        _grid.Color = palette.Border;

        for (var place = 1; place <= maxPosition; place++)
        {
            var y = pad + ((place - 1) * stepY);
            canvas.DrawLine(pad, y, pad + plotWidth, y, _grid);

            if (drawText)
            {
                _text.Color = palette.TextSecondary;
                canvas.DrawText(place.ToString(CultureInfo.InvariantCulture), 4, y + 3, SKTextAlign.Left, _font, _text);
            }
        }

        if (drawText)
        {
            _text.Color = palette.TextSecondary;
            canvas.DrawText("lap", pad, pad + plotHeight + 14, SKTextAlign.Left, _font, _text);
            canvas.DrawText(
                chart.LapCount.ToString(CultureInfo.InvariantCulture),
                pad + plotWidth,
                pad + plotHeight + 14,
                SKTextAlign.Right,
                _font,
                _text);
        }

        // Stack-allocated: this is a per-redraw path, and a six-element array per frame was 9 KB of the measured cost.
        ReadOnlySpan<SKColor> colours =
        [
            palette.TeleCyan, palette.TeleYellow, palette.SectorBest,
            palette.TelePurple, palette.TeleLime, palette.Live,
        ];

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

            _line.Color = colours[s % colours.Length];
            _line.PathEffect = DashFor(s, dash, gap);
            using var path = builder.Detach();
            canvas.DrawPath(path, _line);
            _line.PathEffect = null;

            // The three leading lines are labelled where they end; the rest are named in the legend below.
            if (drawText && s < 3 && series.Positions[^1] is { } last)
            {
                _text.Color = colours[s % colours.Length];
                canvas.DrawText(series.Label, pad + plotWidth + 4, pad + ((last - 1) * stepY) + 3, SKTextAlign.Left, _font, _text);
            }
        }

        _line.PathEffect = null;
    }

    /// <summary>
    /// The dash effect for a series, created once and reused — a dashed line's pattern never changes between frames, and
    /// <see cref="SKPathEffect.CreateDash"/> is a native allocation that was happening on every redraw.
    /// </summary>
    private SKPathEffect? DashFor(int index, int dash, int gap)
    {
        if (gap <= 0 || index >= _dashEffects.Length)
        {
            return null;
        }

        return _dashEffects[index] ??= SKPathEffect.CreateDash([dash, gap], 0);
    }

    /// <summary>Releases the drawing resources.</summary>
    public void Dispose()
    {
        foreach (var effect in _dashEffects)
        {
            effect?.Dispose();
        }

        _line.Dispose();
        _grid.Dispose();
        _font.Dispose();
        _text.Dispose();
    }
}
