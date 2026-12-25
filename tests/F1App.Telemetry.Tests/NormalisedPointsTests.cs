using F1App.Domain;
using F1App.Telemetry.Facts;
using Microsoft.Extensions.Logging.Abstractions;

namespace F1App.Telemetry.Tests;

/// <summary>Normalised current-points totals built from cached Grand Prix classifications.</summary>
public sealed class NormalisedPointsTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"f1app-normalised-{Guid.NewGuid():N}.db");

    private static ArchivedRace Race(int season, int round) => new(
        season, round, $"Round {round}", "c", "Circuit", "UK", new DateOnly(season, 5, 1), "Winner", "Team", 70, "1:00:00");

    private static RaceResultRow Row(
        int season,
        int round,
        string driverId,
        string driverName,
        int? position,
        string status,
        int? fastestLapRank = null,
        string constructorId = "team") => new(
            season,
            round,
            driverId,
            driverId.ToUpperInvariant(),
            driverName,
            constructorId,
            position,
            position?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "R",
            1,
            status,
            fastestLapRank);

    [Fact]
    public void Build_ScoresAKnownHistoricalRaceUnderCurrentPointsWithoutFastestLapBonus()
    {
        var rows = new[]
        {
            Row(2024, 1, "max_verstappen", "Max Verstappen", 1, "Finished"),
            Row(2024, 1, "perez", "Sergio Perez", 2, "Finished", fastestLapRank: 1),
            Row(2024, 1, "sainz", "Carlos Sainz", 3, "Finished"),
            Row(2024, 1, "leclerc", "Charles Leclerc", 4, "Finished"),
            Row(2024, 1, "russell", "George Russell", 5, "Finished"),
            Row(2024, 1, "norris", "Lando Norris", 6, "Finished"),
            Row(2024, 1, "hamilton", "Lewis Hamilton", 7, "Finished"),
            Row(2024, 1, "piastri", "Oscar Piastri", 8, "Finished"),
            Row(2024, 1, "alonso", "Fernando Alonso", 9, "Finished"),
            Row(2024, 1, "stroll", "Lance Stroll", 10, "Finished"),
            Row(2024, 1, "zhou", "Zhou Guanyu", 11, "Finished"),
        };

        var table = NormalisedPoints.Build([Race(2024, 1)], [.. rows]);

        Assert.True(table.IsAvailable);
        Assert.Equal(11, table.Rows.Length);
        Assert.Equal(new[] { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1, 0 }, table.Rows.Select(static row => row.Points));
        Assert.Equal("Max Verstappen", table.Rows[0].DriverName);

        // Fastest lap rank 1 is present but current rules award no bonus point.
        Assert.Equal(18, table.Rows[1].Points);
        Assert.Equal(1, table.Rows[1].ClassifiedFinishes);
        Assert.Equal(0, table.Rows[10].Points);
        Assert.Equal(1, table.Rows[10].ClassifiedFinishes);
        Assert.Equal(1, table.CoveredSeasons);
        Assert.Equal(1, table.TotalSeasons);
        Assert.Equal(1, table.CoveredRaces);
        Assert.Equal(1, table.TotalRaces);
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
    [InlineData(1, "Engine", 0)]
    [InlineData(null, "Finished", 0)]
    [InlineData(1, null, 0)]
    public void Score_AppliesTheCurrentPointsOnlyToClassifiedP1ToP10(int? position, string? status, int expected)
    {
        Assert.Equal(expected, NormalisedPoints.Score(position, status));
    }

    [Fact]
    public void Rule_IsDocumentedInCodeAndTests()
    {
        Assert.Equal(new[] { 25, 18, 15, 12, 10, 8, 6, 4, 2, 1 }, NormalisedPoints.PointsByPosition);
        Assert.Contains("25-18-15-12-10-8-6-4-2-1", NormalisedPoints.RuleDescription, StringComparison.Ordinal);
        Assert.Contains("no fastest-lap point", NormalisedPoints.RuleDescription, StringComparison.Ordinal);
        Assert.Contains("sprints not included", NormalisedPoints.RuleDescription, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_KeepsNonFinishersAtZeroPointsAndZeroClassifiedFinishes()
    {
        var rows = new[]
        {
            Row(1950, 1, "farina", "Nino Farina", 1, "Finished"),
            Row(1950, 1, "disq", "Disqualified Driver", 1, "Disqualified"),
            Row(1950, 1, "dns", "Did Not Start", null, "Did not start"),
            Row(1950, 1, "dnf", "Retired Driver", null, "Engine"),
            Row(1950, 1, "lapped", "Lapped Driver", 10, "Lapped"),
        };

        var table = NormalisedPoints.Build([Race(1950, 1)], [.. rows]);

        Assert.Equal(5, table.Rows.Length);
        Assert.Equal(25, Assert.Single(table.Rows, row => row.DriverId == "farina").Points);
        Assert.Equal(1, Assert.Single(table.Rows, row => row.DriverId == "lapped").Points);

        foreach (var id in new[] { "disq", "dns", "dnf" })
        {
            var row = Assert.Single(table.Rows, candidate => candidate.DriverId == id);
            Assert.Equal(0, row.Points);
            Assert.Equal(0, row.ClassifiedFinishes);
        }
    }

    [Fact]
    public void Ranks_EqualPointsShareARankAndTheNextTotalTakesItsRowPosition()
    {
        var table = NormalisedPoints.Build(
            [Race(2024, 1), Race(2024, 2)],
            [
                Row(2024, 1, "alpha", "Alpha Driver", 1, "Finished"),
                Row(2024, 1, "beta", "Beta Driver", 2, "Finished"),
                Row(2024, 1, "gamma", "Gamma Driver", 3, "Finished"),
                Row(2024, 2, "beta", "Beta Driver", 1, "Finished"),
                Row(2024, 2, "alpha", "Alpha Driver", 2, "Finished"),
                Row(2024, 2, "gamma", "Gamma Driver", 3, "Finished"),
            ]);

        Assert.Equal(new[] { 43, 43, 30 }, table.Rows.Select(static row => row.Points));
        Assert.Equal(new[] { 1, 1, 3 }, NormalisedPoints.Ranks(table.Rows));
        Assert.Empty(NormalisedPoints.Ranks([]));
    }

    [Fact]
    public void Build_OrdersEqualPointsByDisplayNameThenIdWithoutInventingATieBreak()
    {
        var races = new[] { Race(2024, 1), Race(2024, 2), Race(2024, 3) };
        var rows = new[]
        {
            Row(2024, 1, "zed", "Zed Driver", 1, "Finished"),
            Row(2024, 2, "beta", "Beta Driver", 1, "Finished"),
            Row(2024, 3, "alpha", "Alpha Driver", 1, "Finished"),
        };

        var forward = NormalisedPoints.Build([.. races], [.. rows]);
        var shuffled = NormalisedPoints.Build([.. races], [.. rows.Reverse()]);

        Assert.All(forward.Rows, static row => Assert.Equal(25, row.Points));
        Assert.Equal(new[] { "Alpha Driver", "Beta Driver", "Zed Driver" }, forward.Rows.Select(static row => row.DriverName));
        Assert.Equal(forward.Rows.Select(static row => row.DriverId), shuffled.Rows.Select(static row => row.DriverId));

        var sameName = NormalisedPoints.Build(
            [.. races],
            [
                Row(2024, 1, "z_id", "Same Name", 1, "Finished"),
                Row(2024, 2, "a_id", "Same Name", 1, "Finished"),
            ]);
        Assert.All(sameName.Rows, static row => Assert.Equal(25, row.Points));
        Assert.Equal(new[] { "a_id", "z_id" }, sameName.Rows.Select(static row => row.DriverId));
    }

    [Fact]
    public void Build_ReportsPartialAndMissingCoverageRatherThanImplyingAllSeasons()
    {
        var races = new[] { Race(2022, 1), Race(2023, 1), Race(2024, 1), Race(2024, 2) };
        var rows = new[]
        {
            Row(2024, 1, "one", "Driver One", 1, "Finished"),
            Row(2024, 1, "two", "Driver Two", 2, "Finished"),
        };

        var table = NormalisedPoints.Build([.. races], [.. rows]);

        Assert.Equal(1, table.CoveredSeasons);
        Assert.Equal(3, table.TotalSeasons);
        Assert.Equal(2, table.MissingSeasons);
        Assert.Equal(1, table.CoveredRaces);
        Assert.Equal(4, table.TotalRaces);
        Assert.Equal(3, table.MissingRaces);
        Assert.Equal(25, table.Rows[0].Points);
        Assert.Equal(18, table.Rows[1].Points);
    }

    [Fact]
    public void Build_NoCachedClassificationsIsAnExplicitUnavailableState()
    {
        var table = NormalisedPoints.Build([Race(2024, 1), Race(2024, 2)], []);

        Assert.False(table.IsAvailable);
        Assert.Empty(table.Rows);
        Assert.Equal(0, table.CoveredSeasons);
        Assert.Equal(1, table.TotalSeasons);
        Assert.Equal(0, table.CoveredRaces);
        Assert.Equal(2, table.TotalRaces);
        Assert.Equal(1, table.MissingSeasons);
        Assert.Equal(2, table.MissingRaces);
    }

    [Fact]
    public void Build_IgnoresRowsOutsideTheVaultRaces()
    {
        var table = NormalisedPoints.Build(
            [Race(2024, 1)],
            [
                Row(2024, 1, "one", "Driver One", 1, "Finished"),
                Row(2023, 1, "outside", "Outside Vault", 1, "Finished"),
            ]);

        var row = Assert.Single(table.Rows);
        Assert.Equal("one", row.DriverId);
        Assert.Equal(1, table.CoveredRaces);
        Assert.Equal(1, table.TotalRaces);
    }

    [Fact]
    public async Task LoadAsync_ExposesCachedClassificationsWithoutHttpForTheNormalisedView()
    {
        var cache = new SqliteFactsCache(_path);
        var now = new DateTimeOffset(2024, 12, 1, 12, 0, 0, TimeSpan.Zero);
        await cache.WriteRacesAsync(2024, [Race(2024, 1)], now, CancellationToken.None);
        await cache.WriteSeasonResultsAsync(
            2024,
            [Row(2024, 1, "max_verstappen", "Max Verstappen", 1, "Finished")],
            now,
            CancellationToken.None);

        using var handler = new StubHttpHandler();
        using var http = new HttpClient(handler);
        using var service = new RaceVaultService(
            new JolpicaRaceVaultClient(http, new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System)),
            cache,
            TimeProvider.System,
            NullLogger<RaceVaultService>.Instance);

        var snapshot = await service.LoadAsync(CancellationToken.None);
        var table = NormalisedPoints.Build(snapshot.Races, snapshot.Classifications);

        Assert.Empty(handler.Requests);
        Assert.Equal("max_verstappen", Assert.Single(snapshot.Classifications).DriverId);
        Assert.Equal(25, Assert.Single(table.Rows).Points);
        Assert.Equal(1, snapshot.Records.Races);
        Assert.Equal(1, snapshot.Records.ClassifiedSeasons);
        Assert.Equal("Winner", snapshot.Records.DriverWins[0].Name);
    }

    public void Dispose()
    {
        try
        {
            File.Delete(_path);
        }
        catch (IOException)
        {
            // Pooled sqlite handles can outlive the test on some platforms.
        }
    }
}
