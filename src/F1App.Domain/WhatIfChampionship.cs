using System.Collections.Immutable;

namespace F1App.Domain;

/// <summary>One remaining Grand Prix round that a what-if simulation can score.</summary>
/// <param name="Round">Round number in the season.</param>
/// <param name="Name">Published race name.</param>
/// <param name="RaceStart">Scheduled race start.</param>
public sealed record WhatIfRound(int Round, string Name, DateTimeOffset RaceStart);

/// <summary>A simulated finishing position for one driver in one remaining round.</summary>
/// <param name="Round">Remaining round number.</param>
/// <param name="DriverId">Official standings driver key, or display name when the id is absent.</param>
/// <param name="Position">Entered finishing position, or null when blank/unassigned.</param>
/// <param name="Status">
/// Status used for the scoring rule; numeric entries default to <c>Finished</c>. Non-finish statuses such as
/// <c>Did not start</c> and <c>Disqualified</c> score 0.
/// </param>
public sealed record WhatIfAssignment(
    int Round,
    string DriverId,
    int? Position,
    string? Status = "Finished");

/// <summary>How many drivers have an assigned position in one remaining round.</summary>
/// <param name="Round">Round number.</param>
/// <param name="Name">Published race name.</param>
/// <param name="Assigned">Drivers with a positive entered position in this round.</param>
/// <param name="TotalDrivers">Drivers in the official standings being simulated.</param>
public sealed record WhatIfRoundCoverage(int Round, string Name, int Assigned, int TotalDrivers)
{
    /// <summary>True when at least one driver has a blank assignment in this round.</summary>
    public bool IsPartial => Assigned < TotalDrivers;
}

/// <summary>One driver's official total and simulated projection.</summary>
/// <param name="DriverId">Official standings driver key, or display name when the id is absent.</param>
/// <param name="DriverName">Display name from the official standings.</param>
/// <param name="Detail">Team or other detail carried by the official standings row.</param>
/// <param name="OfficialPosition">Published championship position.</param>
/// <param name="OfficialPoints">Published championship points.</param>
/// <param name="ProjectedPoints">Official points plus simulated points from assigned remaining rounds.</param>
/// <param name="Delta">Simulated points added to the official total.</param>
/// <param name="ProjectedPosition">Simulated position with equal projected totals sharing one position.</param>
/// <param name="DriverCode">Three-letter code when published, otherwise empty.</param>
public sealed record WhatIfProjectedRow(
    string DriverId,
    string DriverName,
    string Detail,
    int OfficialPosition,
    double OfficialPoints,
    double ProjectedPoints,
    double Delta,
    int ProjectedPosition,
    string DriverCode = "");

/// <summary>Projected championship table and coverage for a what-if simulation.</summary>
/// <param name="Rows">Projected rows, highest projected points first.</param>
/// <param name="Rounds">Per-round assignment coverage.</param>
/// <param name="UnavailableReason">Why the simulation cannot run, or null when it is available.</param>
public sealed record WhatIfProjection(
    ImmutableArray<WhatIfProjectedRow> Rows,
    ImmutableArray<WhatIfRoundCoverage> Rounds,
    string? UnavailableReason)
{
    /// <summary>True when official standings and remaining rounds produced a simulation.</summary>
    public bool IsAvailable => UnavailableReason is null && !Rows.IsDefaultOrEmpty;

    /// <summary>True when at least one remaining round has a blank driver assignment.</summary>
    public bool IsPartial => !Rounds.IsDefaultOrEmpty && Rounds.Any(static round => round.IsPartial);
}

/// <summary>
/// Projects championship totals from official standings and simulated positions for remaining Grand Prix rounds.
/// </summary>
/// <remarks>
/// <para>
/// Scoring uses the same current-points rule as <see cref="NormalisedPoints"/>: 25, 18, 15, 12, 10, 8, 6, 4, 2, 1
/// for classified P1–P10, no fastest-lap point, and 0 for classified non-finishers outside the top 10,
/// blank/unassigned entries and DNS/DNQ/DSQ/other non-classified statuses. Cached sprint classifications do not
/// exist, so sprint points are excluded.
/// </para>
/// <para>
/// The builder is pure: inputs are never mutated, no network or cache is touched, and blank assignments are never
/// filled in from an official order. Rows are ordered by projected points descending, then official position, driver
/// display name and driver id ordinal; that is a stable display order, not a championship tie-break. Equal projected
/// totals remain equal and share one <see cref="WhatIfProjectedRow.ProjectedPosition"/>. The same deterministic order
/// is returned regardless of input order.
/// </para>
/// </remarks>
public static class WhatIfChampionship
{
    /// <summary>Visible and screen-reader notice distinguishing a simulation from published standings.</summary>
    public const string Notice = "Simulated championship — not published standings";

    /// <summary>Copy naming the points rule, blank handling and sprint coverage limit.</summary>
    public const string RuleDescription =
        "Simulated: current F1 points 25-18-15-12-10-8-6-4-2-1 for classified P1–P10 · no fastest-lap point · "
        + "blank positions are unassigned and score 0 · sprint classifications are not cached and excluded";

    /// <summary>Current Formula 1 Grand Prix points by classified position, P1–P10.</summary>
    public static readonly ImmutableArray<int> PointsByPosition = NormalisedPoints.PointsByPosition;

    /// <summary>Points for one simulated assignment under the current rule; unassigned and non-classified entries score 0.</summary>
    /// <param name="position">Entered finishing position, or null when blank.</param>
    /// <param name="status">Published-style status; null or a non-finish status does not classify.</param>
    public static int Score(int? position, string? status) =>
        position is >= 1 ? NormalisedPoints.Score(position, status) : 0;

    /// <summary>
    /// Selects the remaining Grand Prix race rounds from a cached season calendar.
    /// </summary>
    /// <param name="calendar">Cached calendar races; sprint weekends are not separate rounds.</param>
    /// <param name="now">Current instant; only races starting strictly after it are remaining.</param>
    public static ImmutableArray<WhatIfRound> RemainingRounds(
        ImmutableArray<RaceWeekend> calendar,
        DateTimeOffset now)
    {
        if (calendar.IsDefaultOrEmpty)
        {
            return [];
        }

        return calendar
            .Where(race => race.RaceStart > now)
            .OrderBy(static race => race.Round)
            .Select(static race => new WhatIfRound(race.Round, race.Name, race.RaceStart))
            .ToImmutableArray();
    }

    /// <summary>
    /// Builds the projected table from official standings, remaining rounds and assigned positions.
    /// </summary>
    /// <param name="standings">Official drivers' standings rows; immutable and never modified.</param>
    /// <param name="remainingRounds">Remaining Grand Prix rounds; immutable and never modified.</param>
    /// <param name="assignments">Simulated per-round positions; unassigned drivers may be omitted or blank.</param>
    public static WhatIfProjection Build(
        ImmutableArray<StandingRow> standings,
        ImmutableArray<WhatIfRound> remainingRounds,
        ImmutableArray<WhatIfAssignment> assignments)
    {
        if (standings.IsDefaultOrEmpty)
        {
            return Unavailable("official standings are not loaded");
        }

        var drivers = new List<(string Key, StandingRow Row)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var row in standings
            .OrderBy(static row => row.Position)
            .ThenBy(static row => row.Name, StringComparer.Ordinal)
            .ThenBy(static row => row.SubjectId, StringComparer.Ordinal))
        {
            var key = !string.IsNullOrWhiteSpace(row.SubjectId) ? row.SubjectId : row.Name;
            if (string.IsNullOrWhiteSpace(key) || !seen.Add(key))
            {
                continue;
            }

            drivers.Add((key, row));
        }

        if (drivers.Count == 0)
        {
            return Unavailable("official standings have no drivers");
        }

        if (remainingRounds.IsDefaultOrEmpty)
        {
            return Unavailable("no remaining rounds in the cached calendar");
        }

        var rounds = remainingRounds.OrderBy(static round => round.Round).ToImmutableArray();
        var roundNumbers = rounds.Select(static round => round.Round).ToHashSet();
        var driverIds = drivers.Select(static driver => driver.Key).ToHashSet(StringComparer.Ordinal);
        var scores = new Dictionary<(int Round, string DriverId), int>();
        var assigned = new HashSet<(int Round, string DriverId)>();

        if (!assignments.IsDefaultOrEmpty)
        {
            foreach (var assignment in assignments)
            {
                if (!roundNumbers.Contains(assignment.Round) || !driverIds.Contains(assignment.DriverId))
                {
                    continue;
                }

                var key = (assignment.Round, assignment.DriverId);
                if (assignment.Position is >= 1)
                {
                    scores[key] = Score(assignment.Position, assignment.Status);
                    assigned.Add(key);
                }
                else
                {
                    scores.Remove(key);
                    assigned.Remove(key);
                }
            }
        }

        var coverage = rounds
            .Select(round => new WhatIfRoundCoverage(
                round.Round,
                round.Name,
                assigned.Count(key => key.Round == round.Round),
                drivers.Count))
            .ToImmutableArray();

        var ordered = drivers
            .Select(driver =>
            {
                var simulated = rounds.Sum(round => scores.GetValueOrDefault((round.Round, driver.Key)));
                var projected = driver.Row.Points + simulated;
                return (driver.Key, driver.Row, Projected: projected, Delta: projected - driver.Row.Points);
            })
            .OrderByDescending(static row => row.Projected)
            .ThenBy(static row => row.Row.Position)
            .ThenBy(static row => row.Row.Name, StringComparer.Ordinal)
            .ThenBy(static row => row.Key, StringComparer.Ordinal)
            .ToList();

        var rows = ImmutableArray.CreateBuilder<WhatIfProjectedRow>(ordered.Count);
        var projectedPosition = 0;
        double? previousPoints = null;

        for (var index = 0; index < ordered.Count; index++)
        {
            var item = ordered[index];
            if (previousPoints is null || item.Projected != previousPoints.Value)
            {
                projectedPosition = index + 1;
            }

            previousPoints = item.Projected;
            rows.Add(new WhatIfProjectedRow(
                item.Key,
                string.IsNullOrWhiteSpace(item.Row.Name) ? item.Key : item.Row.Name,
                item.Row.Detail,
                item.Row.Position,
                item.Row.Points,
                item.Projected,
                item.Delta,
                projectedPosition,
                item.Row.DriverCode));
        }

        return new WhatIfProjection(rows.ToImmutable(), coverage, UnavailableReason: null);
    }

    private static WhatIfProjection Unavailable(string reason) => new([], [], reason);
}
