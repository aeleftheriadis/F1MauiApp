using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>One driver's timing on one lap, as Jolpica publishes it.</summary>
/// <param name="Season">Season the race belongs to.</param>
/// <param name="Round">Round within the season.</param>
/// <param name="Lap">Lap number, from 1.</param>
/// <param name="DriverId">Jolpica's stable driver id, e.g. <c>max_verstappen</c>.</param>
/// <param name="Position">Running position at the end of that lap, when published.</param>
/// <param name="Seconds">Lap time in seconds, null when the payload carries no time.</param>
public sealed record LapTimeRow(
    int Season,
    int Round,
    int Lap,
    string DriverId,
    int? Position,
    double? Seconds);

/// <summary>How a driver is named on a lap chart: a short code for the plot, a surname for the table.</summary>
public sealed record DriverLabel(string Code, string FamilyName);

/// <summary>One line of a lap chart: the driver's running position on every lap, null where there is none.</summary>
/// <param name="DriverId">Jolpica's driver id.</param>
/// <param name="Label">Short code for legends and axis labels.</param>
/// <param name="Positions">Index 0 is lap 1; null means the driver has no timing on that lap.</param>
public sealed record LapSeries(string DriverId, string Label, ImmutableArray<int?> Positions);

/// <summary>A driver's fastest lap of the race.</summary>
/// <param name="DriverId">Jolpica's driver id.</param>
/// <param name="Name">Surname for the table, the id when the season's driver list was not read.</param>
/// <param name="Lap">Lap the time was set on.</param>
/// <param name="Seconds">The time itself.</param>
/// <param name="GapToBest">Seconds behind the session best, 0 for the fastest driver.</param>
public sealed record BestLap(string DriverId, string Name, int Lap, double Seconds, double GapToBest);

/// <summary>
/// A race's running order by lap, plus each driver's fastest lap.
/// </summary>
/// <remarks>
/// The chart is the order the payload published, never an inferred one: a lap with no timing is a gap in the line,
/// and a driver who retired simply stops. Nothing here reconstructs a position that the source did not state.
/// </remarks>
/// <param name="LapCount">Number of laps the race has timings for.</param>
/// <param name="Series">One line per driver, fastest first.</param>
/// <param name="BestLaps">Fastest lap per driver, fastest first.</param>
/// <param name="SessionBestSeconds">The race's fastest lap, null when no time was published.</param>
public sealed record LapChartData(
    int LapCount,
    ImmutableArray<LapSeries> Series,
    ImmutableArray<BestLap> BestLaps,
    double? SessionBestSeconds)
{
    /// <summary>True when the payload carried nothing to plot.</summary>
    public bool IsEmpty => LapCount == 0 || Series.IsDefaultOrEmpty;
}
