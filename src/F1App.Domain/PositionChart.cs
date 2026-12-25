using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>One published position on a driver's trace.</summary>
/// <param name="RaceSeconds">Seconds since the first position sample of the race.</param>
/// <param name="Position">Classified place, 1 is first; null marks a published row with no usable position.</param>
public sealed record PositionPoint(double RaceSeconds, int? Position);

/// <summary>One driver's position over race time, from the samples the provider published.</summary>
/// <param name="DriverNumber">OpenF1 driver number.</param>
/// <param name="Label">Tricode when the session names the car, otherwise the driver number.</param>
/// <param name="TeamColourHex">Published team colour (six hex digits, no leading #), or null when absent.</param>
/// <param name="Points">Published samples in race-time order; gaps stay gaps and nothing is interpolated.</param>
public sealed record PositionTrace(
    int DriverNumber,
    string Label,
    string? TeamColourHex,
    ImmutableArray<PositionPoint> Points)
{
    /// <summary>True when at least one published point carries a place to plot.</summary>
    public bool HasPoints => !Points.IsDefaultOrEmpty && Points.Any(static point => point.Position is not null);

    /// <summary>Elapsed race time of the first published sample.</summary>
    public double FirstRaceSeconds => Points.IsDefaultOrEmpty ? 0 : Points[0].RaceSeconds;

    /// <summary>Elapsed race time of the last published sample.</summary>
    public double LastRaceSeconds => Points.IsDefaultOrEmpty ? 0 : Points[^1].RaceSeconds;

    /// <summary>Last published classified place, or null when the trace never carried one.</summary>
    public int? FinalPosition
    {
        get
        {
            if (Points.IsDefaultOrEmpty)
            {
                return null;
            }

            for (var index = Points.Length - 1; index >= 0; index--)
            {
                if (Points[index].Position is { } position)
                {
                    return position;
                }
            }

            return null;
        }
    }

    /// <summary>How many published samples the trace covers.</summary>
    public int SampleCount => Points.IsDefaultOrEmpty ? 0 : Points.Length;
}

/// <summary>A race's position changes over elapsed race time.</summary>
/// <param name="DurationSeconds">Elapsed race seconds of the last published sample.</param>
/// <param name="Traces">One trace per driver with a usable sample, final classified place first.</param>
public sealed record PositionChartData(double DurationSeconds, ImmutableArray<PositionTrace> Traces)
{
    /// <summary>True when the payload carried nothing to plot.</summary>
    public bool IsEmpty => Traces.IsDefaultOrEmpty || !Traces.Any(static trace => trace.HasPoints);

    /// <summary>Total published samples across every driver's trace.</summary>
    public int SampleCount => Traces.IsDefaultOrEmpty ? 0 : Traces.Sum(static trace => trace.SampleCount);
}
