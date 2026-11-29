using SkiaSharp;

namespace F1App.Visuals;

/// <summary>
/// The colours a renderer may use, as plain <see cref="SKColor"/> values.
/// </summary>
/// <remarks>
/// This type exists because of <c>ADR-004</c> and <c>ADR-008</c>: the app's palette is a MAUI <c>Color</c> record that
/// swaps on theme change, and rendering must not depend on MAUI to be testable. So the renderer takes exactly the
/// colours it draws with and the app maps its theme onto them — the renderer never reads a theme, which is also what
/// makes a golden image possible.
/// </remarks>
public sealed record ChartPalette(
    SKColor Background,
    SKColor Border,
    SKColor TextPrimary,
    SKColor TextSecondary,
    SKColor Live,
    SKColor SectorBest,
    SKColor SectorPersonal,
    SKColor TeleCyan,
    SKColor TeleLime,
    SKColor TelePurple,
    SKColor TeleYellow);
