using System.Collections.Immutable;
using System.Globalization;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>Turns OpenF1 position samples into one race-time trace per driver.</summary>
/// <remarks>
/// Pure: no clock, no network, no formatting. OpenF1 publishes UTC timestamps, not lap numbers, so the x-axis is
/// elapsed seconds from the race's first sample. Samples are sorted by time, duplicate timestamps keep the best
/// published place, and a row without a usable place stays an explicit gap rather than becoming P0.
/// </remarks>
public static class PositionChartBuilder
{
    /// <summary>Builds the chart from the sample series and, when available, the session's driver identities.</summary>
    /// <param name="samples">Every position sample the payload carried, in any order.</param>
    /// <param name="drivers">Session drivers used for tricodes and team colours; drivers without samples are omitted.</param>
    public static PositionChartData Build(
        ImmutableArray<OpenF1Position> samples,
        ImmutableArray<OpenF1Driver>? drivers = null)
    {
        if (samples.IsDefaultOrEmpty)
        {
            return new PositionChartData(0, []);
        }

        var published = samples
            .Where(static sample => sample.DriverNumber > 0)
            .ToArray();

        if (published.Length == 0)
        {
            return new PositionChartData(0, []);
        }

        var origin = published.Min(static sample => sample.Date);
        var duration = 0d;

        foreach (var sample in published)
        {
            var elapsed = Math.Max(0, (sample.Date - origin).TotalSeconds);

            if (elapsed > duration)
            {
                duration = elapsed;
            }
        }

        var identities = (drivers ?? [])
            .Where(static driver => driver.DriverNumber > 0)
            .GroupBy(static driver => driver.DriverNumber)
            .ToDictionary(static group => group.Key, static group => group.First());

        var traces = ImmutableArray.CreateBuilder<PositionTrace>();

        foreach (var byDriver in published.GroupBy(static sample => sample.DriverNumber))
        {
            // Same timestamp can arrive twice: keep the lowest published place so the result does not depend on order.
            var points = byDriver
                .OrderBy(static sample => sample.Date)
                .GroupBy(static sample => sample.Date)
                .Select(static duplicates => duplicates
                    .OrderBy(static sample => sample.Position >= 1 ? 0 : 1)
                    .ThenBy(static sample => sample.Position)
                    .First())
                .OrderBy(static sample => sample.Date)
                .Select(sample => new PositionPoint(
                    Math.Max(0, (sample.Date - origin).TotalSeconds),
                    sample.Position >= 1 ? sample.Position : null))
                .ToImmutableArray();

            if (!points.Any(static point => point.Position is not null))
            {
                continue;
            }

            identities.TryGetValue(byDriver.Key, out var identity);
            var label = !string.IsNullOrWhiteSpace(identity?.Acronym)
                ? identity!.Acronym!
                : byDriver.Key.ToString(CultureInfo.InvariantCulture);
            var colour = string.IsNullOrWhiteSpace(identity?.TeamColour)
                ? null
                : identity!.TeamColour;

            traces.Add(new PositionTrace(byDriver.Key, label, colour, points));
        }

        return traces.Count == 0
            ? new PositionChartData(0, [])
            : new PositionChartData(
                duration,
                traces
                    .OrderBy(static trace => trace.FinalPosition ?? int.MaxValue)
                    .ThenBy(static trace => trace.DriverNumber)
                    .ToImmutableArray());
    }
}
