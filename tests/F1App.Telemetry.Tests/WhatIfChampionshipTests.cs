using System.Collections.Immutable;
using F1App.Domain;

namespace F1App.Telemetry.Tests;

/// <summary>Pure what-if championship projection over official standings and remaining rounds.</summary>
public sealed class WhatIfChampionshipTests
{
    private static StandingRow Standing(
        int position,
        string id,
        string name,
        double points,
        string detail = "Team") => new(
            position,
            name,
            detail,
            points,
            0,
            id,
            id.Length >= 3 ? id[..3].ToUpperInvariant() : id.ToUpperInvariant());

    private static WhatIfRound Round(int round) => new(
        round,
        $"Round {round} Grand Prix",
        new DateTimeOffset(2026, 6, 1, 14, 0, 0, TimeSpan.Zero).AddDays(round));

    [Fact]
    public void Build_AddsCurrentPointsForAssignedPositionsWithoutFastestLapBonus()
    {
        var standings = ImmutableArray.Create(
            Standing(1, "d1", "Driver 1", 0),
            Standing(2, "d2", "Driver 2", 0),
            Standing(3, "d3", "Driver 3", 0),
            Standing(4, "d4", "Driver 4", 0),
            Standing(5, "d5", "Driver 5", 0),
            Standing(6, "d6", "Driver 6", 0),
            Standing(7, "d7", "Driver 7", 0),
            Standing(8, "d8", "Driver 8", 0),
            Standing(9, "d9", "Driver 9", 0),
            Standing(10, "d10", "Driver 10", 0),
            Standing(11, "d11", "Driver 11", 0));
        var assignments = ImmutableArray.Create(
            new WhatIfAssignment(1, "d1", 1),
            new WhatIfAssignment(1, "d2", 2),
            new WhatIfAssignment(1, "d3", 3),
            new WhatIfAssignment(1, "d4", 4),
            new WhatIfAssignment(1, "d5", 5),
            new WhatIfAssignment(1, "d6", 6),
            new WhatIfAssignment(1, "d7", 7),
            new WhatIfAssignment(1, "d8", 8),
            new WhatIfAssignment(1, "d9", 9),
            new WhatIfAssignment(1, "d10", 10),
            new WhatIfAssignment(1, "d11", 11));

        var projection = WhatIfChampionship.Build(standings, [Round(1)], assignments);

        Assert.True(projection.IsAvailable);
        Assert.Null(projection.UnavailableReason);
        Assert.Equal(new double[] { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1, 0 }, projection.Rows.Select(static row => row.ProjectedPoints));
        Assert.Equal(new double[] { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1, 0 }, projection.Rows.Select(static row => row.Delta));
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }, projection.Rows.Select(static row => row.ProjectedPosition));
        Assert.Equal("d11", projection.Rows[10].DriverId);
        var coverage = Assert.Single(projection.Rounds);
        Assert.Equal(11, coverage.Assigned);
        Assert.Equal(11, coverage.TotalDrivers);
        Assert.False(coverage.IsPartial);
        Assert.False(projection.IsPartial);
    }

    [Theory]
    [InlineData(1, "Finished", 25)]
    [InlineData(2, "Finished", 18)]
    [InlineData(3, "Finished", 15)]
    [InlineData(4, "Finished", 12)]
    [InlineData(5, "Finished", 10)]
    [InlineData(6, "Finished", 8)]
    [InlineData(7, "Finished", 6)]
    [InlineData(8, "Finished", 4)]
    [InlineData(9, "Finished", 2)]
    [InlineData(10, "Finished", 1)]
    [InlineData(10, "Lapped", 1)]
    [InlineData(8, "+2 Laps", 4)]
    [InlineData(11, "Finished", 0)]
    [InlineData(1, "Disqualified", 0)]
    [InlineData(1, "Did not start", 0)]
    [InlineData(1, "Did not qualify", 0)]
    [InlineData(1, "Engine", 0)]
    [InlineData(null, "Finished", 0)]
    [InlineData(1, null, 0)]
    [InlineData(0, "Finished", 0)]
    public void Score_AppliesCurrentPointsAndNoFastestLapBonus(int? position, string? status, int expected)
    {
        Assert.Equal(expected, WhatIfChampionship.Score(position, status));
    }

    [Fact]
    public void Build_BlankAssignmentsScoreZeroAndMarkTheRoundPartial()
    {
        var standings = ImmutableArray.Create(
            Standing(1, "a", "Alpha Driver", 10),
            Standing(2, "b", "Beta Driver", 8),
            Standing(3, "c", "Gamma Driver", 0));

        var partial = WhatIfChampionship.Build(
            standings,
            [Round(1)],
            [new WhatIfAssignment(1, "a", 1), new WhatIfAssignment(1, "b", null)]);

        Assert.True(partial.IsAvailable);
        Assert.True(partial.IsPartial);
        var coverage = Assert.Single(partial.Rounds);
        Assert.Equal(1, coverage.Assigned);
        Assert.Equal(3, coverage.TotalDrivers);
        Assert.True(coverage.IsPartial);

        var rows = partial.Rows.ToDictionary(static row => row.DriverId, StringComparer.Ordinal);
        Assert.Equal(35, rows["a"].ProjectedPoints);
        Assert.Equal(25, rows["a"].Delta);
        Assert.Equal(8, rows["b"].ProjectedPoints);
        Assert.Equal(0, rows["b"].Delta);
        Assert.Equal(0, rows["c"].ProjectedPoints);
        Assert.Equal(0, rows["c"].Delta);

        var complete = WhatIfChampionship.Build(
            standings,
            [Round(1)],
            [
                new WhatIfAssignment(1, "a", 1),
                new WhatIfAssignment(1, "b", 2),
                new WhatIfAssignment(1, "c", 3),
            ]);

        var completeCoverage = Assert.Single(complete.Rounds);
        Assert.Equal(3, completeCoverage.Assigned);
        Assert.False(completeCoverage.IsPartial);
        Assert.False(complete.IsPartial);
    }

    [Fact]
    public void Build_ClassifiedNonFinishersAndNonFinishesScoreZero()
    {
        var standings = ImmutableArray.Create(
            Standing(1, "outside", "Outside Top Ten", 5),
            Standing(2, "dsq", "Disqualified Driver", 6),
            Standing(3, "dns", "Did Not Start Driver", 7),
            Standing(4, "dnq", "Did Not Qualify Driver", 8),
            Standing(5, "blank", "Blank Driver", 9));

        var projection = WhatIfChampionship.Build(
            standings,
            [Round(1)],
            [
                new WhatIfAssignment(1, "outside", 11),
                new WhatIfAssignment(1, "dsq", 1, "Disqualified"),
                new WhatIfAssignment(1, "dns", 1, "Did not start"),
                new WhatIfAssignment(1, "dnq", 1, "Did not qualify"),
                new WhatIfAssignment(1, "blank", 1, "Engine"),
            ]);

        Assert.All(projection.Rows, static row => Assert.Equal(0, row.Delta));
        Assert.Equal(35, projection.Rows.Sum(static row => row.ProjectedPoints));
        var coverage = Assert.Single(projection.Rounds);
        Assert.Equal(5, coverage.Assigned);
        Assert.False(coverage.IsPartial);
    }

    [Fact]
    public void Build_EqualProjectedTotalsStayEqualAndShareOnePosition()
    {
        var standings = ImmutableArray.Create(
            Standing(1, "a", "Alpha Driver", 10),
            Standing(2, "b", "Beta Driver", 10),
            Standing(3, "c", "Gamma Driver", 20));

        var projection = WhatIfChampionship.Build(
            standings,
            [Round(1)],
            [new WhatIfAssignment(1, "a", 1), new WhatIfAssignment(1, "b", 1)]);

        Assert.Equal(35, projection.Rows[0].ProjectedPoints);
        Assert.Equal(35, projection.Rows[1].ProjectedPoints);
        Assert.Equal(1, projection.Rows[0].ProjectedPosition);
        Assert.Equal(1, projection.Rows[1].ProjectedPosition);
        Assert.Equal(20, projection.Rows[2].ProjectedPoints);
        Assert.Equal(3, projection.Rows[2].ProjectedPosition);
        Assert.Equal(new[] { "a", "b", "c" }, projection.Rows.Select(static row => row.DriverId));
    }

    [Fact]
    public void Build_IsDeterministicForShuffledInputsAndResetRestoresOfficialTotals()
    {
        var standings = ImmutableArray.Create(
            Standing(1, "a", "Alpha Driver", 10),
            Standing(2, "b", "Beta Driver", 8),
            Standing(3, "c", "Gamma Driver", 8));
        var rounds = ImmutableArray.Create(Round(1), Round(2));
        var assignments = ImmutableArray.Create(
            new WhatIfAssignment(1, "c", 1),
            new WhatIfAssignment(2, "b", 2));
        var originalStandings = standings.ToArray();
        var originalRounds = rounds.ToArray();
        var originalAssignments = assignments.ToArray();

        var forward = WhatIfChampionship.Build(standings, rounds, assignments);
        var shuffled = WhatIfChampionship.Build(
            [.. standings.Reverse()],
            [.. rounds.Reverse()],
            [.. assignments.Reverse()]);

        Assert.Equal(forward.Rows.Select(static row => row.DriverId), shuffled.Rows.Select(static row => row.DriverId));
        Assert.Equal(
            forward.Rows.Select(static row => row.ProjectedPoints),
            shuffled.Rows.Select(static row => row.ProjectedPoints));

        Assert.Equal(originalStandings, standings);
        Assert.Equal(originalRounds, rounds);
        Assert.Equal(originalAssignments, assignments);

        var reset = WhatIfChampionship.Build(standings, rounds, []);
        Assert.Equal(new double[] { 10, 8, 8 }, reset.Rows.Select(static row => row.ProjectedPoints));
        Assert.All(reset.Rows, static row => Assert.Equal(0, row.Delta));
        Assert.Equal(new[] { 1, 2, 2 }, reset.Rows.Select(static row => row.ProjectedPosition));
        Assert.Equal("b", reset.Rows[1].DriverId);
        Assert.Equal("c", reset.Rows[2].DriverId);
    }

    [Fact]
    public void Build_MissingStandingsOrRemainingRoundsIsAnExplicitUnavailableReason()
    {
        var noStandings = WhatIfChampionship.Build([], [Round(1)], []);
        Assert.False(noStandings.IsAvailable);
        Assert.Empty(noStandings.Rows);
        Assert.Contains("standings", noStandings.UnavailableReason, StringComparison.OrdinalIgnoreCase);

        var noRounds = WhatIfChampionship.Build([Standing(1, "a", "Alpha", 10)], [], []);
        Assert.False(noRounds.IsAvailable);
        Assert.Empty(noRounds.Rows);
        Assert.Contains("remaining", noRounds.UnavailableReason, StringComparison.OrdinalIgnoreCase);

        var noDrivers = WhatIfChampionship.Build([new StandingRow(1, " ", " ", 0, 0)], [Round(1)], []);
        Assert.False(noDrivers.IsAvailable);
        Assert.Contains("standings", noDrivers.UnavailableReason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_IgnoresAssignmentsForUnknownDriversOrNonRemainingRounds()
    {
        var projection = WhatIfChampionship.Build(
            [Standing(1, "a", "Alpha", 10)],
            [Round(1)],
            [new WhatIfAssignment(1, "unknown", 1), new WhatIfAssignment(2, "a", 1)]);

        Assert.True(projection.IsAvailable);
        Assert.Equal(10, Assert.Single(projection.Rows).ProjectedPoints);
        var coverage = Assert.Single(projection.Rounds);
        Assert.Equal(0, coverage.Assigned);
        Assert.True(coverage.IsPartial);
    }

    [Fact]
    public void RemainingRounds_KeepsOnlyFutureRoundsInRoundOrder()
    {
        var now = new DateTimeOffset(2026, 6, 10, 12, 0, 0, TimeSpan.Zero);

        var calendar = ImmutableArray.Create(
            Race(3, now.AddDays(2)),
            Race(1, now.AddDays(-2)),
            Race(2, now),
            Race(4, now.AddDays(5)));

        var remaining = WhatIfChampionship.RemainingRounds(calendar, now);

        Assert.Equal(new[] { 3, 4 }, remaining.Select(static round => round.Round));
        Assert.All(remaining, round => Assert.True(round.RaceStart > now));
        Assert.Empty(WhatIfChampionship.RemainingRounds([], now));

        static RaceWeekend Race(int round, DateTimeOffset start) => new(
            round * 100,
            2026,
            round,
            new Circuit("c", "C", "Circuit", "Country"),
            $"Grand Prix {round}",
            start);
    }

    [Fact]
    public void Rule_DocumentsSimulationNoticeAndSprintExclusion()
    {
        Assert.Equal(new[] { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1 }, WhatIfChampionship.PointsByPosition);
        Assert.Contains("25-18-15-12-10-8-6-4-2-1", WhatIfChampionship.RuleDescription, StringComparison.Ordinal);
        Assert.Contains("no fastest-lap point", WhatIfChampionship.RuleDescription, StringComparison.Ordinal);
        Assert.Contains("blank", WhatIfChampionship.RuleDescription, StringComparison.Ordinal);
        Assert.Contains("sprint", WhatIfChampionship.RuleDescription, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not cached", WhatIfChampionship.RuleDescription, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Simulated", WhatIfChampionship.Notice, StringComparison.Ordinal);
        Assert.Contains("not published standings", WhatIfChampionship.Notice, StringComparison.Ordinal);
    }
}
