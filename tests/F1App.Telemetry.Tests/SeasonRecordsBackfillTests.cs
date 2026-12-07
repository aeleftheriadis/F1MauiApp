using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

/// <summary>The explicit, resumable classification pass behind the podium and fastest-lap record tables.</summary>
public sealed class SeasonRecordsBackfillTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"f1app-records-{Guid.NewGuid():N}.db");

    private static ArchivedRace Race(int season) => new(
        season, 1, "R", "c", "Circuit", "UK", new DateOnly(season, 5, 13), "Winner", "Constructor", 70, "1:00:00");

    /// <summary>One classified row with the fastest-lap block the record book counts.</summary>
    private static string Results(int season) => $$"""
        {
          "MRData": {
            "total": "1",
            "limit": "100",
            "offset": "0",
            "RaceTable": {
              "Races": [
                {
                  "round": "1",
                  "Results": [
                    {
                      "position": "1",
                      "positionText": "1",
                      "grid": "1",
                      "status": "Finished",
                      "Driver": { "driverId": "drv", "givenName": "A", "familyName": "B{{season}}" },
                      "Constructor": { "constructorId": "team" },
                      "FastestLap": { "rank": "1", "lap": "10", "Time": { "time": "1:30.000" } }
                    }
                  ]
                }
              ]
            }
          }
        }
        """;

    private static SeasonRecordsBackfill Backfill(StubHttpHandler handler, SqliteFactsCache cache) => new(
        new JolpicaSeasonResultsClient(
            new HttpClient(handler),
            new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System)),
        cache,
        TimeProvider.System);

    [Fact]
    public async Task BackfillAsync_DoesNotReReadASeasonAlreadyStored()
    {
        var cache = new SqliteFactsCache(_path);
        var now = TimeProvider.System.GetUtcNow();
        await cache.WriteRacesAsync(2023, [Race(2023)], now, CancellationToken.None);
        await cache.WriteRacesAsync(2024, [Race(2024)], now, CancellationToken.None);
        await cache.WriteSeasonResultsAsync(
            2024,
            [new RaceResultRow(2024, 1, "drv", "DRV", "A B", "team", 1, "1", 1, "Finished", 1, 90)],
            now,
            CancellationToken.None);

        var handler = new StubHttpHandler().Map("2023/results.json", HttpStatusCode.OK, Results(2023));
        using var backfill = Backfill(handler, cache);

        var problem = await backfill.BackfillAsync(null, CancellationToken.None);

        Assert.Null(problem);
        Assert.Single(handler.Requests);
        Assert.Contains("2023/results.json", handler.Requests[0].ToString(), StringComparison.Ordinal);
        Assert.Equal(new[] { 2023, 2024 }, await cache.ReadSeasonResultSeasonsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task BackfillAsync_ResumesAtTheSeasonAfterTheOneThatFailed()
    {
        var cache = new SqliteFactsCache(_path);
        var now = TimeProvider.System.GetUtcNow();
        foreach (var season in new[] { 2022, 2023, 2024 })
        {
            await cache.WriteRacesAsync(season, [Race(season)], now, CancellationToken.None);
        }

        // Newest first: 2024 lands, 2023 fails, and the run stops rather than spending the rest of the budget.
        var first = new StubHttpHandler()
            .Map("2024/results.json", HttpStatusCode.OK, Results(2024))
            .Map("2023/results.json", HttpStatusCode.ServiceUnavailable, "down");
        using (var backfill = Backfill(first, cache))
        {
            var problem = await backfill.BackfillAsync(null, CancellationToken.None);

            Assert.Contains("2023", problem, StringComparison.Ordinal);
            Assert.Equal(2, first.Requests.Count);
            Assert.Equal(new[] { 2024 }, await cache.ReadSeasonResultSeasonsAsync(CancellationToken.None));
        }

        // A second attempt, as after a restart, reads only what is still missing.
        var second = new StubHttpHandler()
            .Map("2023/results.json", HttpStatusCode.OK, Results(2023))
            .Map("2022/results.json", HttpStatusCode.OK, Results(2022));
        using (var backfill = Backfill(second, cache))
        {
            Assert.Null(await backfill.BackfillAsync(null, CancellationToken.None));
        }

        Assert.DoesNotContain(second.Requests, uri => uri.ToString().Contains("2024/results.json", StringComparison.Ordinal));
        Assert.Equal(new[] { 2022, 2023, 2024 }, await cache.ReadSeasonResultSeasonsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task BackfillAsync_UnpublishedSeasonStaysPendingWithoutBlockingOlderClassifications()
    {
        var cache = new SqliteFactsCache(_path);
        var now = TimeProvider.System.GetUtcNow();
        await cache.WriteRacesAsync(2024, [Race(2024)], now, CancellationToken.None);
        await cache.WriteRacesAsync(2025, [Race(2025)], now, CancellationToken.None);
        var handler = new StubHttpHandler()
            .Map("2025/results.json", HttpStatusCode.OK, """{"MRData":{"total":"0","RaceTable":{"Races":[]}}}""")
            .Map("2024/results.json", HttpStatusCode.OK, Results(2024));
        using var backfill = Backfill(handler, cache);

        var problem = await backfill.BackfillAsync(null, CancellationToken.None);

        Assert.Equal("classifications not published for 2025", problem);
        Assert.Equal(new[] { 2025 }, await backfill.MissingSeasonsAsync(CancellationToken.None));
        Assert.Equal(new[] { 2024 }, await cache.ReadSeasonResultSeasonsAsync(CancellationToken.None));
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
