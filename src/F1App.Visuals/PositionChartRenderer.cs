using System.Globalization;
using F1App.Domain;
using SkiaSharp;

namespace F1App.Visuals;

/// <summary>
/// Draws a race's position changes — classified place against elapsed race time — onto any canvas.
/// </summary>
/// <remarks>
/// One line per driver, P1 at the top and race time across the bottom because OpenF1 publishes UTC timestamps rather
/// than lap numbers. A gap in a driver's samples breaks the line instead of joining through it, a driver with no
/// samples is not drawn at all, and line styles cycle through distinct dash patterns so lines remain distinguishable
/// without colour. <see cref="DescribeLegend"/> returns the matching accessible legend rows.
/// </remarks>
public sealed class PositionChartRenderer : IDisposable
{
    private static readonly string[] StyleNames =
    [
        "solid", "long dash", "dash", "short dash", "dot",
        "long dash-dot", "dash-dot", "dash-dot-dot", "long dash-short dash", "spaced dot",
        "wide dash", "tight dash", "fine dash", "long dash-dot-dot", "bold dash",
        "micro dash", "loose dot", "dash-dot-dot-dot", "double dash", "dense dot",
    ];

    private static readonly float[][] DashPatterns =
    [
        [], [10, 4], [6, 3], [3, 3], [1, 3],
        [10, 3, 2, 3], [6, 2, 1, 2], [6, 2, 1, 2, 1, 2], [10, 3, 4, 3], [1, 6],
        [8, 2], [5, 1], [2, 1], [10, 2, 1, 2, 1, 2], [12, 2],
        [4, 1], [2, 6], [4, 2, 1, 2, 1, 2, 1, 2], [14, 4], [1, 1],
    ];

    private readonly SKPathEffect?[] _dashEffects = new SKPathEffect?[DashPatterns.Length];
    private readonly SKPaint _line = new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f };
    private readonly SKPaint _grid = new() { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKFont _font = new(SKTypeface.Default, 10);
    private readonly SKPathBuilder _builder = new();

    /// <summary>Draws the chart and clears the canvas to the palette's background first.</summary>
    /// <param name="canvas">The canvas to draw on — a MAUI surface in the app, an offscreen surface in a test.</param>
    /// <param name="width">Canvas width in pixels.</param>
    /// <param name="height">Canvas height in pixels.</param>
    /// <param name="chart">The chart to plot, or <see langword="null"/> to draw only the background.</param>
    /// <param name="palette">The colours to draw with.</param>
    /// <param name="drawText">
    /// Whether to draw axis labels, driver labels and the time caption. Tests pass <see langword="false"/> to keep
    /// geometry checks independent of platform glyph rasterisation.
    /// </param>
    public void Draw(
        SKCanvas canvas,
        int width,
        int height,
        PositionChartData? chart,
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
        const float rightPad = 34f;
        var plotWidth = width - pad - rightPad;
        var plotHeight = height - (pad * 2);

        if (plotWidth <= 0 || plotHeight <= 0)
        {
            return;
        }

        var maxPosition = 1;

        foreach (var trace in chart.Traces)
        {
            foreach (var point in trace.Points)
            {
                if (point.Position is { } place && place > maxPosition)
                {
                    maxPosition = place;
                }
            }
        }

        var duration = Math.Max(0, chart.DurationSeconds);
        var stepX = duration > 0 ? plotWidth / duration : 0;
        var stepY = plotHeight / Math.Max(1, maxPosition - 1);

        _grid.Color = palette.Border;

        for (var place = 1; place <= maxPosition; place++)
        {
            var y = pad + ((place - 1) * stepY);
            canvas.DrawLine(pad, y, pad + plotWidth, y, _grid);

            if (drawText)
            {
                _fill.Color = palette.TextSecondary;
                canvas.DrawText(
                    place.ToString(CultureInfo.InvariantCulture),
                    4,
                    y + 3,
                    SKTextAlign.Left,
                    _font,
                    _fill);
            }
        }

        const int timeSteps = 4;

        for (var tick = 0; tick <= timeSteps; tick++)
        {
            var x = pad + (plotWidth * tick / timeSteps);
            canvas.DrawLine(x, pad, x, pad + plotHeight, _grid);

            if (drawText)
            {
                _fill.Color = palette.TextSecondary;
                var label = FormatRaceTime(duration * tick / timeSteps);
                var align = tick == 0 ? SKTextAlign.Left : tick == timeSteps ? SKTextAlign.Right : SKTextAlign.Center;
                canvas.DrawText(label, x, pad + plotHeight + 13, align, _font, _fill);
            }
        }

        if (drawText)
        {
            _fill.Color = palette.TextSecondary;
            canvas.DrawText("race time", pad, pad - 10, SKTextAlign.Left, _font, _fill);
        }

        ReadOnlySpan<SKColor> colours =
        [
            palette.TeleCyan, palette.TeleYellow, palette.SectorBest,
            palette.TelePurple, palette.TeleLime, palette.Live,
        ];

        for (var s = 0; s < chart.Traces.Length; s++)
        {
            var trace = chart.Traces[s];

            if (!trace.HasPoints)
            {
                continue;
            }

            var colour = TeamColour(trace.TeamColourHex) ?? colours[s % colours.Length];

            _builder.Reset();
            var open = false;
            var lastX = pad;
            var lastY = pad;

            foreach (var point in trace.Points)
            {
                if (point.Position is not { } place)
                {
                    open = false;
                    continue;
                }

                var x = pad + (float)(Math.Clamp(point.RaceSeconds, 0, duration > 0 ? duration : 0) * stepX);
                var y = pad + ((place - 1) * stepY);
                lastX = x;
                lastY = y;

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

            var style = s % DashPatterns.Length;
            _line.Color = colour;
            _line.PathEffect = DashFor(style);

            using (var path = _builder.Snapshot())
            {
                canvas.DrawPath(path, _line);
            }

            _line.PathEffect = null;

            // A single sample has no segment; the end marker keeps it visible without inventing neighbours.
            _fill.Color = colour;
            canvas.DrawCircle(lastX, lastY, 2.5f, _fill);

            if (drawText)
            {
                _fill.Color = colour;
                canvas.DrawText(trace.Label, pad + plotWidth + 4, lastY + 3, SKTextAlign.Left, _font, _fill);
            }
        }

        _line.PathEffect = null;
    }

    /// <summary>One accessible legend row per plotted driver: label, line style, final place and covered time.</summary>
    public static IReadOnlyList<string> LegendLines(PositionChartData? chart)
    {
        if (chart is null || chart.IsEmpty)
        {
            return [];
        }

        var lines = new List<string>(chart.Traces.Length);

        for (var index = 0; index < chart.Traces.Length; index++)
        {
            var trace = chart.Traces[index];

            if (!trace.HasPoints)
            {
                continue;
            }

            var final = trace.FinalPosition is { } place
                ? $"P{place.ToString(CultureInfo.InvariantCulture)}"
                : "no classified place";

            lines.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{trace.Label} — {StyleName(index)} — final {final} — race time {FormatRaceTime(trace.FirstRaceSeconds)} to {FormatRaceTime(trace.LastRaceSeconds)} ({trace.SampleCount} samples)"));
        }

        return lines;
    }

    /// <summary>The legend rows as one text block for a label and screen-reader description.</summary>
    public static string DescribeLegend(PositionChartData? chart) =>
        string.Join(Environment.NewLine, LegendLines(chart));

    /// <summary>One sentence summarising the chart, its time range and every driver's line style and coverage.</summary>
    public static string DescribeSummary(PositionChartData? chart)
    {
        if (chart is null || chart.IsEmpty)
        {
            return "Position changes unavailable: no position samples";
        }

        var lines = LegendLines(chart);
        var prefix = string.Create(
            CultureInfo.InvariantCulture,
            $"Position changes over race time {FormatRaceTime(0)} to {FormatRaceTime(chart.DurationSeconds)}: {lines.Count} drivers, {chart.SampleCount} samples. ");

        return prefix + string.Join("; ", lines);
    }

    /// <summary>Formats elapsed race seconds as the chart's time axis reads them.</summary>
    public static string FormatRaceTime(double seconds)
    {
        var total = (int)Math.Max(0, Math.Round(seconds));

        return total >= 3600
            ? string.Create(CultureInfo.InvariantCulture, $"{total / 3600}:{(total % 3600) / 60:00}:{total % 60:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{total / 60}:{total % 60:00}");
    }

    private static string StyleName(int index) => StyleNames[StyleIndex(index)];

    private static int StyleIndex(int index) => index < 0
        ? ((index % DashPatterns.Length) + DashPatterns.Length) % DashPatterns.Length
        : index % DashPatterns.Length;

    private static SKColor? TeamColour(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return null;
        }

        var value = hex.Trim().TrimStart('#');

        return value.Length == 6
               && int.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)
            ? new SKColor((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)
            : null;
    }

    private SKPathEffect? DashFor(int style)
    {
        var pattern = DashPatterns[style];

        if (pattern.Length == 0)
        {
            return null;
        }

        return _dashEffects[style] ??= SKPathEffect.CreateDash(pattern, 0);
    }

    /// <summary>Releases the drawing resources.</summary>
    public void Dispose()
    {
        foreach (var effect in _dashEffects)
        {
            effect?.Dispose();
        }

        _builder.Dispose();
        _line.Dispose();
        _grid.Dispose();
        _fill.Dispose();
        _font.Dispose();
    }
}
