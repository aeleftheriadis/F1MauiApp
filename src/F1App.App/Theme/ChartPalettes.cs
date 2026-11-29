using F1App.Visuals;
using SkiaSharp.Views.Maui;

namespace F1App.Theme;

/// <summary>
/// Maps the app's theme onto the plain colours a renderer takes.
/// </summary>
/// <remarks>
/// The only bridge between <see cref="Palette"/> (MAUI <c>Color</c>, swapped on theme change) and
/// <see cref="ChartPalette"/> (Skia, no MAUI). Keeping it here means a renderer never reads a theme, which is what makes
/// headless golden images possible - see docs/research/2026-11-28-testing.md.
/// </remarks>
internal static class ChartPalettes
{
    /// <summary>The Skia palette for a theme palette.</summary>
    public static ChartPalette From(Palette palette) => new(
        Background: palette.Background.ToSKColor(),
        Border: palette.Border.ToSKColor(),
        TextPrimary: palette.TextPrimary.ToSKColor(),
        TextSecondary: palette.TextSecondary.ToSKColor(),
        Live: palette.Live.ToSKColor(),
        SectorBest: palette.SectorBest.ToSKColor(),
        SectorPersonal: palette.SectorPersonal.ToSKColor(),
        TeleCyan: palette.TeleCyan.ToSKColor(),
        TeleLime: palette.TeleLime.ToSKColor(),
        TelePurple: palette.TelePurple.ToSKColor(),
        TeleYellow: palette.TeleYellow.ToSKColor());
}
