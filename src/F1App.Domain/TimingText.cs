namespace F1App.Domain;

/// <summary>Reads the timing strings Jolpica publishes.</summary>
/// <remarks>
/// Two shapes reach the app: <c>m:ss.mmm</c> for lap times and most stop times, and plain seconds for quick stops
/// (<c>24.599</c>). A long stop is the same <c>m:ss.mmm</c> shape — measured 2026-11-28, a 2024 race carries
/// <c>1:14.773</c> — so anything that only tries <see cref="double.TryParse(string?, out double)"/> silently loses it.
/// </remarks>
public static class TimingText
{
    /// <summary>Parses a timing string into seconds, or null when it is not a time.</summary>
    public static double? ParseSeconds(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var colon = text.IndexOf(':', StringComparison.Ordinal);

        if (colon < 0)
        {
            return double.TryParse(
                text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out var plain)
                ? plain
                : null;
        }

        if (colon == 0
            || !int.TryParse(
                text.AsSpan(0, colon),
                System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture,
                out var minutes))
        {
            return null;
        }

        return double.TryParse(
            text.AsSpan(colon + 1),
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out var seconds)
            ? (minutes * 60) + seconds
            : null;
    }
}
