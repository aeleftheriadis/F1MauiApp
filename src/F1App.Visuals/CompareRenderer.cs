using System.Globalization;
using F1App.Domain;
using SkiaSharp;

namespace F1App.Visuals;

/// <summary>
/// Two drivers' speed against the clock in one window: seconds across, speed up.
/// </summary>
/// <remarks>
/// Moved out of <c>ComparePage</c> so the surface can be rendered without a device (ADR-029). Both traces plot against
/// the same axes — the longer of the two windows and a fixed 360 kph ceiling — so the comparison is honest: two traces
/// drawn against different scales look similar and mean nothing.
///
/// When neither driver has a trace, the canvas says so rather than showing an empty grid: an axis with no data reads as
/// a failed load.
/// </remarks>
public sealed class CompareRenderer : IDisposable
{
    private const double MaxSpeedKph = 360;


    private readonly SKPaint _paint = new() { IsAntialias = true };
    /// <summary>Type for the axis figures and the legend, in device pixels.</summary>
    /// <remarks>
    /// A raw Skia canvas measures in device pixels: a flat 10 drew about 3.8 dp of type on a 2.6-density phone, a third
    /// of the app's 12 pt floor and the smallest text on any screen. The caller supplies the size because this library
    /// renders without a device (ADR-029) and cannot ask one for its density.
    /// </remarks>
    private readonly SKFont _font;

    /// <summary>Creates a renderer whose axis type is 12 device pixels — the headless default.</summary>
    public CompareRenderer()
        : this(12f)
    {
    }

    /// <summary>Creates a renderer with axis type of a given size in device pixels.</summary>
    /// <param name="fontSize">Pixel size for the axis figures and the legend; pass the app's caption size times density.</param>
    public CompareRenderer(float fontSize)
    {
        _font = new SKFont(SKTypeface.Default, fontSize);
    }

    /// <summary>Draws the comparison, clearing the canvas to the palette's background first.</summary>
    /// <param name="canvas">Canvas to draw on.</param>
    /// <param name="width">Canvas width in pixels.</param>
    /// <param name="height">Canvas height in pixels.</param>
    /// <param name="left">First driver's trace, or <see langword="null"/>.</param>
    /// <param name="right">Second driver's trace, or <see langword="null"/>.</param>
    /// <param name="palette">Colours to draw with.</param>
    /// <param name="emptyMessage">Shown centred when neither trace has data.</param>
    /// <param name="footer">
    /// Text along the bottom edge. <see langword="null"/> draws the default "left vs right" comparison legend; an empty
    /// string draws nothing.
    /// </param>
    /// <param name="drawText">
    /// Whether to draw the axis figures and legend. Tests pass <see langword="false"/>: glyph rasterisation is the least
    /// portable part of Skia, so a golden containing text fails on another OS for no useful reason.
    /// </param>
    public void Draw(
        SKCanvas canvas,
        int width,
        int height,
        SpeedTrace? left,
        SpeedTrace? right,
        ChartPalette palette,
        string emptyMessage = "no replay loaded",
        string? footer = null,
        bool drawText = true)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(palette);

        canvas.Clear(palette.Background);

        const float pad = 32f;
        var plotWidth = width - (pad * 2);
        var plotHeight = height - (pad * 2);

        if (left is null && right is null)
        {
            if (drawText)
            {
                _paint.Style = SKPaintStyle.Fill;
                _paint.Color = palette.TextSecondary;
                canvas.DrawText(emptyMessage, width / 2f, height / 2f, SKTextAlign.Center, _font, _paint);
            }

            return;
        }

        if (plotWidth <= 0 || plotHeight <= 0)
        {
            return;
        }

        var maxSeconds = Math.Max(LastSecond(left), LastSecond(right));
        if (maxSeconds <= 0)
        {
            return;
        }

        DrawAxis(canvas, pad, plotWidth, plotHeight, maxSeconds, palette, drawText);

        DrawTrace(canvas, left, palette.Live, pad, plotWidth, plotHeight, maxSeconds);
        DrawTrace(canvas, right, palette.SectorPersonal, pad, plotWidth, plotHeight, maxSeconds);

        var legend = footer
            ?? $"{left?.Label ?? "—"} (red) vs {right?.Label ?? "—"} (green) · speed kph vs seconds";

        if (drawText && legend.Length > 0)
        {
            _paint.Style = SKPaintStyle.Fill;
            _paint.Color = palette.TextSecondary;
            canvas.DrawText(legend, pad, height - 10, SKTextAlign.Left, _font, _paint);
        }
    }

    /// <summary>Releases the drawing resources.</summary>
    public void Dispose()
    {
        _paint.Dispose();
        _font.Dispose();
    }

    private void DrawAxis(
        SKCanvas canvas,
        float pad,
        float width,
        float height,
        double maxSeconds,
        ChartPalette palette,
        bool drawText)
    {
        _paint.Style = SKPaintStyle.Stroke;
        _paint.StrokeWidth = 1;
        _paint.Color = palette.Border;

        for (var step = 0; step <= 4; step++)
        {
            var y = pad + (height * step / 4f);
            canvas.DrawLine(pad, y, pad + width, y, _paint);
        }

        if (!drawText)
        {
            return;
        }

        _paint.Style = SKPaintStyle.Fill;
        _paint.Color = palette.TextSecondary;
        // Both ends sit on the same baseline, inside the plot's bottom edge: the axis read as two corners before, and a
        // baseline below the plot collided with the legend along the canvas's own bottom.
        var baseline = pad + height - 6f;
        canvas.DrawText("0", pad, baseline, SKTextAlign.Left, _font, _paint);
        canvas.DrawText(
            $"{maxSeconds.ToString("F0", CultureInfo.InvariantCulture)}s",
            pad + width,
            baseline,
            SKTextAlign.Right,
            _font,
            _paint);
    }

    private void DrawTrace(
        SKCanvas canvas,
        SpeedTrace? trace,
        SKColor colour,
        float pad,
        float width,
        float height,
        double maxSeconds)
    {
        if (trace is null || trace.SecondsFromStart.Length < 2)
        {
            return;
        }

        using var builder = new SKPathBuilder();

        for (var i = 0; i < trace.SecondsFromStart.Length; i++)
        {
            var x = pad + (float)(trace.SecondsFromStart[i] / maxSeconds * width);

            // Clamped: a speed above the axis maximum would otherwise be drawn above the canvas, and a reader would see
            // an empty plot while the status line insisted there was data.
            var y = Math.Clamp(
                pad + height - (float)(trace.SpeedKph[i] / MaxSpeedKph * height),
                pad,
                pad + height);

            if (i == 0)
            {
                builder.MoveTo(x, y);
            }
            else
            {
                builder.LineTo(x, y);
            }
        }

        _paint.Style = SKPaintStyle.Stroke;
        _paint.StrokeWidth = 2;
        _paint.Color = colour;
        using var path = builder.Snapshot();
        canvas.DrawPath(path, _paint);
    }

    private static double LastSecond(SpeedTrace? trace) =>
        trace is null || trace.SecondsFromStart.Length == 0 ? 0 : trace.SecondsFromStart[^1];
}
