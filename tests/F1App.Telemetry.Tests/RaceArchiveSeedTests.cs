using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;
using Microsoft.Extensions.Logging.Abstractions;

namespace F1App.Telemetry.Tests;

public sealed class RaceArchiveSeedTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"f1-seed-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task LoadAsync_CleanCacheShowsPinnedHistoryWithoutHttp()
    {
        using var handler = new StubHttpHandler();
        using var http = new HttpClient(handler);
        using var service = Service(http, new SqliteFactsCache(_path), RaceArchiveSeed.LoadBundled());

        var snapshot = await service.LoadAsync(CancellationToken.None);

        Assert.Empty(handler.Requests);
        Assert.Null(snapshot.Problem);
        Assert.Equal("v2026.23.0", snapshot.SeedVersion);
        Assert.Equal(new DateOnly(2026, 12, 6), snapshot.SeedThrough);
        Assert.Equal(1161, snapshot.Races.Length);
        Assert.Equal(77, snapshot.Records.Seasons);
        var first = Assert.Single(snapshot.Races, race => race.Season == 1950 && race.Round == 1);
        Assert.Equal("Nino Farina", first.Winner);
        Assert.True(first.IsSeeded);
        Assert.Equal(3, snapshot.Races.Count(race => !race.CoWinners.IsEmpty));
    }

    [Fact]
    public void ComputeRecords_SharedVictoryCreditsBothDriversAndOnlyOneConstructorWin()
    {
        var race = Race(1957, 7, 20, 5, "Stirling Moss") with
        {
            Constructor = "Vanwall",
            CoWinners = [new ArchiveWinner("Tony Brooks", "Vanwall")],
        };

        var records = RaceVaultService.ComputeRecords([race]);

        Assert.Equal(1, records.Races);
        Assert.Equal(new[] { "Stirling Moss", "Tony Brooks" }, records.DriverWins.Select(win => win.Name));
        Assert.All(records.DriverWins, win => Assert.Equal(1, win.Wins));
        var constructor = Assert.Single(records.ConstructorWins);
        Assert.Equal("Vanwall", constructor.Name);
        Assert.Equal(1, constructor.Wins);
    }

    [Fact]
    public async Task LoadAsync_AppendsOnlyNewerResultsWithoutOverwritingSqlite()
    {
        var cache = new SqliteFactsCache(_path);
        var old = Race(2026, 12, 6, 23, "Old Cache Winner");
        var newer = Race(2026, 12, 13, 24, "New Cache Winner");
        await cache.WriteRacesAsync(2026, [old, newer], new FixedClock().GetUtcNow(), CancellationToken.None);
        using var http = new HttpClient(new StubHttpHandler());
        using var service = Service(http, cache, RaceArchiveSeed.LoadBundled());

        var snapshot = await service.LoadAsync(CancellationToken.None);

        Assert.Equal(1162, snapshot.Races.Length);
        Assert.Equal(newer, Assert.Single(snapshot.Races, race => race.Date == newer.Date));
        Assert.DoesNotContain(snapshot.Races, race => race.Winner == "Old Cache Winner");
        var stored = await cache.ReadRacesAsync(CancellationToken.None);
        Assert.Contains(old, stored);
        Assert.Contains(newer, stored);
    }

    [Fact]
    public async Task SyncAsync_AttemptsOnlyStaleCurrentSeasonAndKeepsSeedOnRefusal()
    {
        var cache = new SqliteFactsCache(_path);
        await cache.WriteRacesAsync(2026, [Race(2026, 12, 6, 23, "Cached")],
            new FixedClock().GetUtcNow().AddDays(-2), CancellationToken.None);
        using var handler = new StubHttpHandler().Map("/results/1.json", HttpStatusCode.Forbidden, "blocked");
        using var http = new HttpClient(handler);
        using var service = Service(http, cache, RaceArchiveSeed.LoadBundled());

        Assert.True(await service.NeedsSyncAsync(CancellationToken.None));
        Assert.Contains("403", await service.SyncAsync(null, CancellationToken.None));
        Assert.EndsWith("/2026/results/1.json", Assert.Single(handler.Requests).AbsolutePath, StringComparison.Ordinal);
        Assert.Equal(1161, (await service.LoadAsync(CancellationToken.None)).Races.Length);
    }

    [Fact]
    public async Task LoadAsync_CorruptSeedFallsBackToSavedResults()
    {
        using var invalid = new MemoryStream([1, 2, 3]);
        var cache = new SqliteFactsCache(_path);
        var cached = Race(2026, 12, 6, 23, "Cached Winner");
        await cache.WriteRacesAsync(2026, [cached], new FixedClock().GetUtcNow(), CancellationToken.None);
        using var http = new HttpClient(new StubHttpHandler());
        using var service = Service(http, cache, RaceArchiveSeed.Read(invalid));

        var snapshot = await service.LoadAsync(CancellationToken.None);

        Assert.Null(snapshot.SeedVersion);
        Assert.Equal(cached, Assert.Single(snapshot.Races));
    }

    private static ArchivedRace Race(int year, int month, int day, int round, string driver) =>
        new(year, round, "Grand Prix", "circuit", "Circuit", "UK", new DateOnly(year, month, day), driver, "Team", 70, "1:30:00");

    private static RaceVaultService Service(HttpClient http, SqliteFactsCache cache, RaceArchiveSeed? seed) =>
        new(new JolpicaRaceVaultClient(http, RequestGate.ForRequestsPerMinute(6000, TimeProvider.System)), cache, new FixedClock(),
            NullLogger<RaceVaultService>.Instance, seed: seed);

    public void Dispose()
    {
        var connectionString = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
        {
            DataSource = _path,
            Mode = Microsoft.Data.Sqlite.SqliteOpenMode.ReadWriteCreate,
            Pooling = true,
        }.ToString();
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection(connectionString);
        Microsoft.Data.Sqlite.SqliteConnection.ClearPool(connection);
        File.Delete(_path);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
    }
}
