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
    private readonly SKPathBuilder _builder = new();
    private string? _lapCountLabel;
    private int _lapCountLabelFor;
    private SKPath[]? _paths;
    private LapChartData? _pathsChart;
    private int _pathsWidth;
    private int _pathsHeight;
    private float _pathsStepY;
    private float _pathsStepX;
    private int _pathsMaxPosition = 1;

    private static readonly string[] PositionLabels = BuildPositionLabels();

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

        var stepY = _pathsStepY;
        var stepX = _pathsStepX;
        var maxPosition = _pathsMaxPosition;
        if (_paths is null
            || !ReferenceEquals(_pathsChart, chart)
            || _pathsWidth != width
            || _pathsHeight != height)
        {
            maxPosition = 1;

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

            stepY = plotHeight / Math.Max(1, maxPosition - 1);
            stepX = chart.LapCount > 1 ? plotWidth / (chart.LapCount - 1) : plotWidth;
            RebuildPaths(chart, pad, width, height, stepX, stepY, maxPosition);
            stepY = _pathsStepY;
            stepX = _pathsStepX;
            maxPosition = _pathsMaxPosition;
        }

        // Grid: one line per position, so a twenty-car field is legible without crowding.
        _grid.Color = palette.Border;

        for (var place = 1; place <= maxPosition; place++)
        {
            var y = pad + ((place - 1) * stepY);
            canvas.DrawLine(pad, y, pad + plotWidth, y, _grid);

            if (drawText)
            {
                _text.Color = palette.TextSecondary;
                canvas.DrawText(PositionLabel(place), 4, y + 3, SKTextAlign.Left, _font, _text);
            }
        }

        if (drawText)
        {
            _text.Color = palette.TextSecondary;
            canvas.DrawText("lap", pad, pad + plotHeight + 14, SKTextAlign.Left, _font, _text);
            canvas.DrawText(
                LapCountLabel(chart.LapCount),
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

            _line.Color = colours[s % colours.Length];
            _line.PathEffect = DashFor(s, dash, gap);
            canvas.DrawPath(_paths![s], _line);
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

    private void RebuildPaths(
        LapChartData chart,
        float pad,
        int width,
        int height,
        float stepX,
        float stepY,
        int maxPosition)
    {
        if (_paths is not null)
        {
            foreach (var existing in _paths)
            {
                existing.Dispose();
            }
        }

        _paths = new SKPath[chart.Series.Length];
        _pathsChart = chart;
        _pathsWidth = width;
        _pathsHeight = height;
        _pathsStepX = stepX;
        _pathsStepY = stepY;
        _pathsMaxPosition = maxPosition;

        for (var s = 0; s < chart.Series.Length; s++)
        {
            var series = chart.Series[s];
            _builder.Reset();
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
                    _builder.LineTo(x, y);
                }
                else
                {
                    _builder.MoveTo(x, y);
                    open = true;
                }
            }

            _paths[s] = _builder.Snapshot();
        }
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

        _builder.Dispose();
        if (_paths is not null)
        {
            foreach (var path in _paths)
            {
                path.Dispose();
            }

            _paths = null;
        }

        _line.Dispose();
        _grid.Dispose();
        _font.Dispose();
        _text.Dispose();
    }

    private static string[] BuildPositionLabels()
    {
        var labels = new string[32];
        for (var index = 0; index < labels.Length; index++)
        {
            labels[index] = (index + 1).ToString(CultureInfo.InvariantCulture);
        }

        return labels;
    }

    private static string PositionLabel(int position) =>
        position > 0 && position <= PositionLabels.Length
            ? PositionLabels[position - 1]
            : position.ToString(CultureInfo.InvariantCulture);

    private string LapCountLabel(int lapCount)
    {
        if (_lapCountLabel is null || _lapCountLabelFor != lapCount)
        {
            _lapCountLabel = lapCount.ToString(CultureInfo.InvariantCulture);
            _lapCountLabelFor = lapCount;
        }

        return _lapCountLabel;
    }
}
