using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>Orders a race's pit stops the way a pit-stop board reads: quickest first.</summary>
/// <remarks>
/// Durations are missing for most of the sport's history — Jolpica's <c>pitstops</c> largely begins in 2011 — so rows
/// without one sort last rather than pretending to be zero, and the caller can say how many were measured. An equal
/// duration is not "the" fastest stop, so <c>fastest</c> is the minimum and the comparison is exact on the published
/// value; ties are left as ties.
/// </remarks>
public static class PitStopBoard
{
    /// <summary>Sorts <paramref name="rows"/> by stationary time, quickest first, unmeasured stops last.</summary>
    /// <param name="rows">Stops as published.</param>
    /// <param name="fastest">The quickest measured stop, or null when none carries a duration.</param>
    public static ImmutableArray<RacePitStopRow> Order(
        ImmutableArray<RacePitStopRow> rows,
        out double? fastest)
    {
        fastest = null;

        if (rows.IsDefaultOrEmpty)
        {
            return [];
        }

        foreach (var row in rows)
        {
            if (row.DurationSeconds is { } seconds && (fastest is null || seconds < fastest))
            {
                fastest = seconds;
            }
        }

        return [.. rows
            .OrderBy(static row => row.DurationSeconds is null)
            .ThenBy(static row => row.DurationSeconds ?? double.MaxValue)
            .ThenBy(static row => row.Lap ?? int.MaxValue)
            .ThenBy(static row => row.DriverName, StringComparer.Ordinal)];
    }
}
