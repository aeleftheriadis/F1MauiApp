using System.Net;
using F1App.Telemetry.Facts;
using Microsoft.Extensions.Logging.Abstractions;

namespace F1App.Telemetry.Tests;

public sealed class JolpicaFactsClientTests
{
    private static string SeasonPayload(int season, int points, int wins) => $$"""
        {
          "MRData": {
            "StandingsTable": {
              "StandingsLists": [
                {
                  "season": "{{season}}",
                  "round": "24",
                  "DriverStandings": [
                    {
                      "position": "1",
                      "points": "{{points}}",
                      "wins": "{{wins}}",
                      "Driver": { "driverId": "max_verstappen", "givenName": "Max", "familyName": "Verstappen" },
                      "Constructors": [ { "constructorId": "red_bull", "name": "Red Bull" } ]
                    }
                  ]
                }
              ]
            }
          }
        }
        """;

    private static (JolpicaFactsClient Client, StubHttpHandler Handler) Create()
    {
        var handler = new StubHttpHandler();
        var client = new JolpicaFactsClient(
            new HttpClient(handler),
            new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System));

        return (client, handler);
    }

    [Fact]
    public async Task GetChampionsAsync_RequestsOneSeasonPerCallAndMergesThem()
    {
        var (client, handler) = Create();
        handler
            .Map("2023/driverStandings/1", HttpStatusCode.OK, SeasonPayload(2023, 575, 19))
            .Map("2024/driverStandings/1", HttpStatusCode.OK, SeasonPayload(2024, 437, 9));

        var champions = UnionAssert.Success(await client.GetChampionsAsync(2023, 2024, CancellationToken.None));

        Assert.Equal(2, champions.Length);
        Assert.Equal(2023, champions[0].Season);
        Assert.Equal(575, champions[0].Points);
        Assert.Equal(19, champions[0].Wins);
        Assert.Equal("Max Verstappen", champions[1].DriverName);
        Assert.Equal("Red Bull", champions[1].ConstructorName);

        // One request per season: Jolpica rejects the cross-season filter with 400.
        Assert.Equal(2, handler.Requests.Count);
        Assert.All(
            handler.Requests,
            uri => Assert.Contains("/driverStandings/1.json", uri.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetChampionsAsync_SkipsSeasonsThatFail()
    {
        var (client, handler) = Create();
        handler
            .Map("2023/driverStandings/1", HttpStatusCode.ServiceUnavailable, "down")
            .Map("2024/driverStandings/1", HttpStatusCode.OK, SeasonPayload(2024, 437, 9));

        var champions = UnionAssert.Success(await client.GetChampionsAsync(2023, 2024, CancellationToken.None));

        Assert.Single(champions);
        Assert.Equal(2024, champions[0].Season);
    }

    [Fact]
    public async Task GetChampionsAsync_ReportsRateLimitingWhenEverySeasonFails()
    {
        var (client, handler) = Create();
        handler.Enqueue(HttpStatusCode.TooManyRequests, "{}", TimeSpan.FromSeconds(7));

        var result = await client.GetChampionsAsync(2024, 2024, CancellationToken.None);

        Assert.Equal(7, UnionAssert.Limited(result).RetryAfterSeconds);
    }

    [Fact]
    public async Task GetChampionsAsync_WhenNoChampionWasRead_PreservesTheHttpFailure()
    {
        var (client, handler) = Create();
        handler
            .Map("2023/driverStandings/1", HttpStatusCode.OK, """{"MRData":{"StandingsTable":{"StandingsLists":[]}}}""")
            .Map("2024/driverStandings/1", HttpStatusCode.ServiceUnavailable, "{}");

        var result = await client.GetChampionsAsync(2023, 2024, CancellationToken.None);

        Assert.Equal(503, UnionAssert.Failure(result).StatusCode);
    }

    [Fact]
    public async Task GetChampionsAsync_RejectsAnImpossibleRange()
    {
        var (client, _) = Create();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => client.GetChampionsAsync(2020, 2019, CancellationToken.None));
    }
}

public sealed class ChampionsServiceTests
{
    private static (ChampionsService Service, StubHttpHandler Handler) Create(string body)
    {
        var handler = new StubHttpHandler().Map("driverStandings/1", HttpStatusCode.OK, body);

        var client = new JolpicaFactsClient(
            new HttpClient(handler),
            new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System));

        return (new ChampionsService(client, null, TimeProvider.System, NullLogger<ChampionsService>.Instance), handler);
    }

    private const string OneSeason = """
        {
          "MRData": {
            "StandingsTable": {
              "StandingsLists": [
                {
                  "season": "2024",
                  "DriverStandings": [
                    {
                      "position": "1",
                      "points": "437",
                      "wins": "9",
                      "Driver": { "givenName": "Max", "familyName": "Verstappen" },
                      "Constructors": [ { "name": "Red Bull" } ]
                    }
                  ]
                }
              ]
            }
          }
        }
        """;

    [Fact]
    public async Task GetAsync_CachesTheRangeAndReportsFullCoverage()
    {
        var (service, handler) = Create(OneSeason);

        var first = await service.GetAsync(force: false, CancellationToken.None);
        var requestsAfterFirst = handler.Requests.Count;
        var second = await service.GetAsync(force: false, CancellationToken.None);

        // Twenty seasons in the range, twenty answers, twenty rows.
        Assert.Equal(20, first.Expected);
        Assert.Equal(20, first.Champions.Length);
        Assert.Null(first.Problem);

        Assert.Equal(requestsAfterFirst, handler.Requests.Count);
        Assert.Equal(20, second.Champions.Length);
    }

    [Fact]
    public async Task GetAsync_ReportsAMissingSeasonRatherThanHidingIt()
    {
        var handler = new StubHttpHandler()
            .Map("2010/driverStandings/1", HttpStatusCode.ServiceUnavailable, "down")
            .Map("driverStandings/1", HttpStatusCode.OK, OneSeason);

        var client = new JolpicaFactsClient(
            new HttpClient(handler),
            new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System));

        using var service = new ChampionsService(client, null, TimeProvider.System, NullLogger<ChampionsService>.Instance);

        var snapshot = await service.GetAsync(force: false, CancellationToken.None);

        Assert.Equal(19, snapshot.Champions.Length);
        Assert.Equal(20, snapshot.Expected);
        Assert.Contains("19 of 20", snapshot.Problem, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetAsync_UnpublishedRefreshKeepsTheOriginalChampionsAndTimestamp()
    {
        var handler = new ChampionsHandler();
        var client = new JolpicaFactsClient(new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 20));
        var clock = new FixedTime { Now = new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.Zero) };
        using var service = new ChampionsService(client, null, clock, NullLogger<ChampionsService>.Instance);
        var before = await service.GetAsync(force: true, CancellationToken.None);
        Assert.Equal(20, before.Champions.Length);
        handler.Published = false;
        clock.Now = clock.Now.AddDays(1);

        var after = await service.GetAsync(force: true, CancellationToken.None);

        // ImmutableArray compares by reference, so compare the champions themselves.
        Assert.True(before.Champions.SequenceEqual(after.Champions), "seasons the provider refused were dropped from the cache");
        Assert.Equal(before.FetchedAt, after.FetchedAt);
        Assert.Equal("showing cached champions · no champions found in that range", after.Problem);
    }

    [Fact]
    public async Task GetAsync_PartialRefreshKeepsCachedChampionsAndTheirAgeInMemoryAndOnDisk()
    {
        var path = Path.Combine(Path.GetTempPath(), $"f1app-champions-{Guid.NewGuid():N}.db");
        var handler = new SeasonHandler();
        var client = new JolpicaFactsClient(new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 20));
        var clock = new FixedTime { Now = new DateTimeOffset(2026, 12, 26, 0, 0, 0, TimeSpan.Zero) };
        using var service = new ChampionsService(client, new SqliteFactsCache(path), clock, NullLogger<ChampionsService>.Instance);
        var before = await service.GetAsync(force: true, CancellationToken.None);
        Assert.Equal(20, before.Champions.Length);
        handler.Refusing = true;
        clock.Now = clock.Now.AddDays(2);

        var after = await service.GetAsync(force: true, CancellationToken.None);

        // ImmutableArray compares by reference, so compare the champions themselves.
        Assert.True(before.Champions.SequenceEqual(after.Champions), "seasons the provider refused were dropped from the cache");
        Assert.Equal(before.FetchedAt, after.FetchedAt);
        Assert.Equal("showing cached champions · 1 of 20 seasons refreshed", after.Problem);
        var stored = await new SqliteFactsCache(path).ReadChampionsAsync(clock.Now, TimeSpan.FromDays(3650), CancellationToken.None);
        Assert.Equal(20, stored.Length);
    }

    [Fact]
    public async Task GetAsync_PartialRefreshKeepsStaleChampionsPersistedByAnEarlierRun()
    {
        var path = Path.Combine(Path.GetTempPath(), $"f1app-champions-{Guid.NewGuid():N}.db");
        var handler = new SeasonHandler();
        var client = new JolpicaFactsClient(new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 20));
        var clock = new FixedTime { Now = new DateTimeOffset(2026, 12, 26, 0, 0, 0, TimeSpan.Zero) };
        using (var first = new ChampionsService(client, new SqliteFactsCache(path), clock, NullLogger<ChampionsService>.Instance))
        {
            Assert.Equal(20, (await first.GetAsync(force: true, CancellationToken.None)).Champions.Length);
        }

        handler.Refusing = true;
        clock.Now = clock.Now.AddDays(2);
        using var second = new ChampionsService(client, new SqliteFactsCache(path), clock, NullLogger<ChampionsService>.Instance);

        var after = await second.GetAsync(force: false, CancellationToken.None);

        Assert.Equal(20, after.Champions.Length);
        Assert.Equal(2026, after.Champions[^1].Season);
        Assert.Equal(new DateTimeOffset(2026, 12, 26, 0, 0, 0, TimeSpan.Zero), after.FetchedAt);
        Assert.Equal("showing cached champions · 1 of 20 seasons refreshed", after.Problem);
    }

    /// <summary>Answers each season with its own champion until <see cref="Refusing"/> is set.</summary>
    private sealed class SeasonHandler : HttpMessageHandler
    {
        public bool Refusing { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var season = request.RequestUri!.Segments[^3].TrimEnd('/');
            return Task.FromResult(Refusing && season != "2024"
                ? new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent("blocked") }
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(OneSeason.Replace("\"2024\"", $"\"{season}\"", StringComparison.Ordinal)) });
        }
    }

    private sealed class FixedTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class ChampionsHandler : HttpMessageHandler
    {
        public bool Published { get; set; } = true;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(Published ? OneSeason : """{"MRData":{"StandingsTable":{"StandingsLists":[]}}}"""),
            });
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "champions unavailable: provider blocked the request (HTTP 403)")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "champions unavailable: Service Unavailable")]
    public async Task GetAsync_ExplainsAnHttpFailureWhenNothingIsCached(HttpStatusCode statusCode, string expected)
    {
        var handler = new StubHttpHandler().Map("driverStandings/1", statusCode, "down");

        var client = new JolpicaFactsClient(
            new HttpClient(handler),
            new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System));

        using var service = new ChampionsService(client, null, TimeProvider.System, NullLogger<ChampionsService>.Instance);

        var snapshot = await service.GetAsync(force: false, CancellationToken.None);

        Assert.Empty(snapshot.Champions);
        Assert.Equal(expected, snapshot.Problem);
    }
}
