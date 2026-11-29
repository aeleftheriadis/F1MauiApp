using System.Collections.Immutable;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>Turns a race's lap timings into the running order per lap and each driver's fastest lap.</summary>
/// <remarks>
/// Pure: no clock, no network, no formatting. The page decides how a gap reads; this decides what the numbers are,
/// which is the part worth testing.
/// </remarks>
public static class LapChartBuilder
{
    /// <summary>Builds the chart from one race's lap timings.</summary>
    /// <param name="rows">Every timing the payload carried, in any order.</param>
    /// <param name="labels">Driver ids to short codes and surnames, when the season's driver list was loaded.</param>
    public static LapChartData Build(
        ImmutableArray<LapTimeRow> rows,
        IReadOnlyDictionary<string, DriverLabel>? labels = null)
    {
        if (rows.IsDefaultOrEmpty)
        {
            return new LapChartData(0, [], [], null);
        }

        var lapCount = 0;

        foreach (var row in rows)
        {
            if (row.Lap > lapCount)
            {
                lapCount = row.Lap;
            }
        }

        var best = new Dictionary<string, BestLap>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            if (row.Seconds is not { } seconds)
            {
                continue;
            }

            if (!best.TryGetValue(row.DriverId, out var current)
                || seconds < current.Seconds
                || (seconds == current.Seconds && row.Lap < current.Lap))
            {
                best[row.DriverId] = new BestLap(row.DriverId, Name(row.DriverId, labels), row.Lap, seconds, 0);
            }
        }

        var sessionBest = best.Count == 0 ? (double?)null : best.Values.Min(static lap => lap.Seconds);

        var bestLaps = best.Values
            .Select(lap => lap with { GapToBest = sessionBest is { } sb ? lap.Seconds - sb : 0 })
            .OrderBy(static lap => lap.Seconds)
            .ThenBy(static lap => lap.DriverId, StringComparer.Ordinal)
            .ToImmutableArray();

        var ordered = bestLaps.Select(static lap => lap.DriverId)
            .Concat(rows.Select(static row => row.DriverId))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var positions = new Dictionary<string, int?[]>(StringComparer.Ordinal);

        foreach (var driverId in ordered)
        {
            positions[driverId] = new int?[lapCount];
        }

        foreach (var row in rows)
        {
            if (row.Position is { } place && row.Lap >= 1 && row.Lap <= lapCount)
            {
                positions[row.DriverId][row.Lap - 1] = place;
            }
        }

        var series = ordered
            .Select(driverId => new LapSeries(
                driverId,
                Label(driverId, labels),
                [.. positions[driverId]]))
            .ToImmutableArray();

        return new LapChartData(lapCount, series, bestLaps, sessionBest);
    }

    private static string Name(string driverId, IReadOnlyDictionary<string, DriverLabel>? labels) =>
        labels is not null && labels.TryGetValue(driverId, out var label) && label.FamilyName.Length > 0
            ? label.FamilyName
            : driverId;

    private static string Label(string driverId, IReadOnlyDictionary<string, DriverLabel>? labels)
    {
        if (labels is not null && labels.TryGetValue(driverId, out var label) && label.Code.Length > 0)
        {
            return label.Code;
        }

        var upper = driverId.ToUpperInvariant();

        return upper.Length <= 3 ? upper : upper[..3];
    }
}
