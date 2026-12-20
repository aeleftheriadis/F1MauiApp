using System.Collections.Immutable;
using F1App.Domain;

namespace F1App.Telemetry.Tests;

public sealed class PaddockStandingsTests
{
    private static readonly PaddockRosterEntry[] Roster =
    [
        new(44, "HAM"),
        new(63, "RUS"),
        new(1, "VER"),
        new(81, "PIA"),
        new(12, "ANT"),
    ];

    [Fact]
    public void Order_UsesPointsThenPublishedRankAndKeepsUnrankedBelowRanked()
    {
        var checkpoints = new Dictionary<int, StandingCheckpoint>
        {
            [44] = new(3, 100),
            [63] = new(2, 120),
            [1] = new(1, 120),
            [81] = new(4, 80),
        };

        var ordered = PaddockStandings.Order(Roster, checkpoints, ImmutableDictionary<string, StandingRow>.Empty);

        Assert.Equal(["VER", "RUS", "HAM", "PIA", "ANT"], ordered.Select(static driver => driver.Code).ToArray());
    }

    [Fact]
    public void Order_FirstSprintUsesSprintPointsSnapshotNotPriorSeason()
    {
        var prior = new[]
        {
            new StandingRow(1, "Max Verstappen", "Red Bull", 400, 9, "max", "VER"),
            new StandingRow(2, "George Russell", "Mercedes", 300, 2, "george", "RUS"),
        }.ToImmutableDictionary(static row => row.DriverCode, StringComparer.OrdinalIgnoreCase);
        var checkpoints = new Dictionary<int, StandingCheckpoint>
        {
            [44] = new(1, 8),
            [63] = new(2, 7),
            [1] = new(3, 6),
        };

        var ordered = PaddockStandings.Order(Roster, checkpoints, prior);

        Assert.Equal(["HAM", "RUS", "VER", "PIA", "ANT"], ordered.Select(static driver => driver.Code).ToArray());
        Assert.Equal(
            "Championship rank: 1st · 8 pts · 2026 sprint start standings",
            PaddockStandings.Describe(checkpoints[44], null, "2026 sprint start standings", "2025 final standings"));
    }

    [Theory]
    [InlineData("Race", "Race", true)]
    [InlineData("Sprint", "Sprint", true)]
    [InlineData("Race", "Sprint Race", true)]
    [InlineData("Practice 1", "Practice 1", false)]
    [InlineData("Qualifying", "Qualifying", false)]
    [InlineData("Qualifying", "Sprint Qualifying", false)]
    [InlineData("Qualifying", "Sprint Shootout", false)]
    [InlineData("Practice", "Sprint Practice", false)]
    public void ChampionshipSessionIncludesRaceAndSprint(string type, string name, bool expected) =>
        Assert.Equal(expected, PaddockStandings.IsChampionshipSession(type, name));

    [Theory]
    [InlineData("Qualifying", "Sprint Qualifying", false)]
    [InlineData("Qualifying", "Sprint Shootout", false)]
    [InlineData("Sprint", "Sprint", true)]
    [InlineData("Race", "Sprint Race", true)]
    public void IsSprintSessionMatchesOnlyTheSprintRace(string type, string name, bool expected) =>
        Assert.Equal(expected, PaddockStandings.IsSprintSession(type, name));

    [Fact]
    public void IsCurrentRevisionRejectsLateStandingsCommit()
    {
        Assert.True(PaddockStandings.IsCurrentRevision(7, 7));
        Assert.False(PaddockStandings.IsCurrentRevision(7, 8));
    }

    [Fact]
    public void Order_AtTheOpenerUsesPriorFinalStandingsAndKeepsRookiesBelow()
    {
        var prior = new[]
        {
            new StandingRow(1, "Max Verstappen", "Red Bull", 400, 9, "max", "VER"),
            new StandingRow(2, "George Russell", "Mercedes", 300, 2, "george", "RUS"),
        }.ToImmutableDictionary(static row => row.DriverCode, StringComparer.OrdinalIgnoreCase);

        var ordered = PaddockStandings.Order(
            Roster,
            new Dictionary<int, StandingCheckpoint>(),
            prior);

        Assert.Equal(["VER", "RUS", "HAM", "PIA", "ANT"], ordered.Select(static driver => driver.Code).ToArray());
    }

    [Fact]
    public void Order_UnrankedDriversKeepTheirRosterOrderAndAreNeverGivenARank()
    {
        var checkpoints = new Dictionary<int, StandingCheckpoint>
        {
            [44] = new(null, null),
            [63] = new(0, 0),
        };

        var ordered = PaddockStandings.Order(Roster, checkpoints, ImmutableDictionary<string, StandingRow>.Empty);

        Assert.Equal(["HAM", "RUS", "VER", "PIA", "ANT"], ordered.Select(static driver => driver.Code).ToArray());
        Assert.Equal(PaddockStandings.Unavailable, PaddockStandings.Describe(new StandingCheckpoint(0, 0), null, "race start", "prior"));
        Assert.Equal(PaddockStandings.Unavailable, PaddockStandings.Describe(null, null, "race start", "prior"));
    }

    [Fact]
    public void Describe_UsesTheSelectedSnapshotNotPostRacePoints()
    {
        var line = PaddockStandings.Describe(
            new StandingCheckpoint(4, 99),
            null,
            "2026 race start standings",
            "2025 final standings");

        Assert.Equal("Championship rank: 4th · 99 pts · 2026 race start standings", line);
    }

    [Fact]
    public void Describe_UsesPriorFinalTableWhenNoCurrentRankIsPublished()
    {
        var line = PaddockStandings.Describe(
            null,
            new StandingRow(2, "George Russell", "Mercedes", 300, 2, "george", "RUS"),
            "2026 race start standings",
            "2025 final standings");

        Assert.Equal("Championship rank: 2nd · 300 pts · 2025 final standings", line);
    }

    [Theory]
    [InlineData(1, "1st")]
    [InlineData(2, "2nd")]
    [InlineData(3, "3rd")]
    [InlineData(11, "11th")]
    [InlineData(14, "14th")]
    public void Ordinal_HandlesTeensAndNormalPositions(int position, string expected)
    {
        Assert.Equal(expected, PaddockStandings.Ordinal(position));
    }
}
