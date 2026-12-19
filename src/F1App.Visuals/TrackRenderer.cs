using F1App.Domain;
using SkiaSharp;

namespace F1App.Visuals;

/// <summary>One car on the map, already resolved by the caller: where it is, what to label it, what colour it is.</summary>
/// <param name="X">Track coordinate, same space as the outline's points.</param>
/// <param name="Y">Track coordinate, same space as the outline's points.</param>
/// <param name="Code">Driver code shown inside the dot.</param>
/// <param name="Colour">Team colour, or the theme's text colour when the team is unknown.</param>
/// <param name="Braking">Whether the frame says the car is braking.</param>
/// <param name="DrsActive">Whether DRS was deployed on that frame.</param>
public readonly record struct TrackMarker(
    float X,
    float Y,
    string Code,
    SKColor Colour,
    bool Braking,
    bool DrsActive);

/// <summary>
/// A circuit's centreline with cars on their real coordinates.
/// </summary>
/// <remarks>
/// Moved out of <c>TrackMapPage</c> (ADR-029) so the map can be rendered offscreen: this is the one surface where a wrong
/// pixel is a wrong claim about where a car was, so it is the one that most needs an automated check.
///
/// The centreline path is cached against the outline instance — rebuilding it on every frame is the difference between a
/// map that redraws smoothly and one that does not. Markers are drawn as a ring in the team colour with a background dot
/// inside and the code centred on top, so two cars at the same point are still distinguishable.
/// </remarks>
public sealed class TrackRenderer : IDisposable
{
    private const float BaseStroke = 4f;
    private const float MarkerRadius = 9f;
    private const float MarkerInnerRadius = 7f;

    private readonly SKPaint _stroke = new() { IsAntialias = true, Style = SKPaintStyle.Stroke };
    private readonly SKPaint _fill = new() { IsAntialias = true, Style = SKPaintStyle.Fill };
    private readonly SKFont _captionFont = new(SKTypeface.Default, 11);
    private readonly SKFont _markerFont = new(SKTypeface.Default, 9);

    private SKPath? _centreline;
    private TrackOutline? _centrelineSource;

    /// <summary>Draws the map, clearing the canvas to the palette's background first.</summary>
    /// <param name="canvas">Canvas to draw on.</param>
    /// <param name="width">Canvas width in pixels.</param>
    /// <param name="height">Canvas height in pixels.</param>
    /// <param name="outline">Circuit geometry, or <see langword="null"/> when none is loaded.</param>
    /// <param name="markers">Cars to plot; empty when the session is not a replay or nothing is loaded.</param>
    /// <param name="drawMarkers">Whether cars should be plotted even if none were supplied.</param>
    /// <param name="palette">Colours to draw with.</param>
    /// <param name="placeholder">Message to show when there is no outline, or <see langword="null"/> for none.</param>
    /// <param name="drawText">Whether to draw glyphs; tests pass <see langword="false"/> for a portable golden.</param>
    /// <param name="uiScale">Display density for marker and label sizing; 1 for offscreen renders.</param>
    public void Draw(
        SKCanvas canvas,
        int width,
        int height,
        TrackOutline? outline,
        ReadOnlySpan<TrackMarker> markers,
        bool drawMarkers,
        ChartPalette palette,
        string? placeholder,
        bool drawText = true,
        float uiScale = 1f)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(palette);

        var density = Math.Max(1f, uiScale);
        _captionFont.Size = 11f * density;
        _markerFont.Size = 9f * density;
        canvas.Clear(palette.Background);

        if (outline is null || outline.Points.IsEmpty)
        {
            if (drawText && placeholder is not null)
            {
                _fill.Color = palette.TextSecondary;
                canvas.DrawText(placeholder, width / 2f, height / 2f, SKTextAlign.Center, _captionFont, _fill);
            }

            return;
        }

        var scale = Math.Min(width, height) * 0.86f;
        var offsetX = (width - scale) / 2f;
        var offsetY = (height - scale) / 2f;

        canvas.Save();
        canvas.Translate(offsetX, offsetY);
        canvas.Scale(scale);

        _stroke.Color = palette.TextSecondary;
        _stroke.StrokeWidth = BaseStroke / scale;

        if (Centreline(outline) is { } centreline)
        {
            canvas.DrawPath(centreline, _stroke);
        }

        canvas.Restore();

        // Start/finish: the first recorded sample, not a guess at where a line would look right.
        var start = outline.Points[0];
        _fill.Color = palette.Live;
        canvas.DrawCircle(offsetX + (start.X * scale), offsetY + (start.Y * scale), 5f * density, _fill);

        if (!drawMarkers)
        {
            return;
        }

        Span<float> placedX = stackalloc float[32];
        Span<float> placedY = stackalloc float[32];
        ReadOnlySpan<float> candidateOffsets = [0f, -12f, 12f, -24f];
        var placed = 0;

        foreach (var marker in markers)
        {
            var x = offsetX + (marker.X * scale);
            var y = offsetY + (marker.Y * scale);

            _fill.Color = marker.Braking ? palette.Live : marker.Colour;
            canvas.DrawCircle(x, y, MarkerRadius * density, _fill);

            _fill.Color = palette.Background;
            canvas.DrawCircle(x, y, MarkerInnerRadius * density, _fill);

            if (!drawText)
            {
                continue;
            }

            // Keep a dense pack legible: nudge a colliding code vertically instead of overprinting a neighbour.
            var labelY = y;
            foreach (var candidate in candidateOffsets)
            {
                var attempt = y + (candidate * density);
                if (!Overlaps(x, attempt, placedX, placedY, placed, density))
                {
                    labelY = attempt;
                    break;
                }
            }

            if (placed < placedX.Length)
            {
                placedX[placed] = x;
                placedY[placed] = labelY;
                placed++;
            }

            // shortcut: collision checks only the first 32 placed markers; F1 grids are <=20, revisit for larger fields.
            _fill.Color = marker.DrsActive ? palette.SectorPersonal : palette.TextPrimary;
            canvas.DrawText(
                marker.Code,
                x,
                labelY + (3f * density),
                SKTextAlign.Center,
                _markerFont,
                _fill);
        }
    }

    private static bool Overlaps(
        float x,
        float y,
        ReadOnlySpan<float> placedX,
        ReadOnlySpan<float> placedY,
        int placed,
        float density)
    {
        for (var index = 0; index < placed; index++)
        {
            if (Math.Abs(placedX[index] - x) < (18f * density)
                && Math.Abs(placedY[index] - y) < (11f * density))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Releases the drawing resources.</summary>
    public void Dispose()
    {
        _stroke.Dispose();
        _fill.Dispose();
        _captionFont.Dispose();
        _markerFont.Dispose();
        _centreline?.Dispose();
    }

    /// <summary>The outline as a closed path, rebuilt only when the outline instance changes.</summary>
    private SKPath? Centreline(TrackOutline outline)
    {
        if (ReferenceEquals(outline, _centrelineSource) && _centreline is not null)
        {
            return _centreline;
        }

        _centreline?.Dispose();
        _centrelineSource = outline;
        _centreline = null;

        if (outline.Points.IsEmpty)
        {
            return null;
        }

        using var builder = new SKPathBuilder();

        for (var index = 0; index < outline.Points.Length; index++)
        {
            var point = outline.Points[index];

            if (index == 0)
            {
                builder.MoveTo(point.X, point.Y);
            }
            else
            {
                builder.LineTo(point.X, point.Y);
            }
        }

        builder.Close();
        _centreline = builder.Detach();
        return _centreline;
    }

}
