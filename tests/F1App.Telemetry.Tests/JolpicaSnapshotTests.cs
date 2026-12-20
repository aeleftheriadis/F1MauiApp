using System.Globalization;
using System.Net;
using System.Text.Json;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Tests;

public sealed class JolpicaSnapshotTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 18, 0, 0, TimeSpan.Zero);
    private static readonly Uri Origin = new("https://snapshot.test/");
    private static readonly string DummyKey = new('A', 43);
    private const string Calendar = """
        {"MRData":{"RaceTable":{"season":"2026","Races":[{"round":"1","raceName":"Bahrain GP","date":"2026-03-08","Circuit":{"circuitId":"bahrain","circuitName":"Bahrain"}}]}}}
        """;

    [Theory]
    [InlineData(null, false)]
    [InlineData("https://snapshot.test", true)]
    [InlineData("http://snapshot.test", false)]
    [InlineData("https://app@snapshot.test/", false)]
    [InlineData("https://snapshot.test/cache", false)]
    [InlineData("https://snapshot.test/?region=one", false)]
    [InlineData("https://snapshot.test/#cache", false)]
    public void IsValidOrigin_OnlyAcceptsABareHttpsOrigin(string? input, bool expected)
    {
        Uri.TryCreate(input, UriKind.Absolute, out var uri);
        Assert.Equal(expected, JolpicaSnapshotClient.IsValidOrigin(uri));
    }

    [Fact]
    public async Task DisabledOrOutOfScope_UsesDirectOnly()
    {
        var worker = new StubHttpHandler();
        var direct = new StubHttpHandler();
        direct.Enqueue(HttpStatusCode.OK, Calendar);
        direct.Enqueue(HttpStatusCode.OK, Calendar);
        direct.Enqueue(HttpStatusCode.OK, Calendar);
        var client = Create(direct, worker);

        UnionAssert.Success(await client.GetSeasonAsync(2026, CancellationToken.None));
        UnionAssert.Success(await client.GetSeasonAsync(2025, _ => Assert.Fail("Unexpected snapshot"), CancellationToken.None));
        UnionAssert.Success(await Create(direct, worker, disabled: true)
            .GetSeasonAsync(2026, _ => Assert.Fail("Unexpected snapshot"), CancellationToken.None));

        Assert.Empty(worker.Requests);
        Assert.Equal(3, direct.Requests.Count);
    }

    [Fact]
    public async Task MissingEnrollment_DoesNotCallWorker()
    {
        var worker = new StubHttpHandler().Enqueue(HttpStatusCode.Unauthorized, "");
        var direct = new StubHttpHandler().Enqueue(HttpStatusCode.OK, Calendar);
        using var workerHttp = new HttpClient(worker);
        using var directHttp = new HttpClient(direct);
        var client = new JolpicaClient(directHttp, Gate(), new JolpicaSnapshotClient(workerHttp, Origin, new FixedClock(), static () => Task.FromResult<string?>(null)));

        UnionAssert.Success(await client.GetSeasonAsync(2026, _ => Assert.Fail("Unexpected snapshot"), CancellationToken.None));

        Assert.Empty(worker.Requests);
        Assert.Null(Assert.Single(direct.Authorization));
    }

    [Theory]
    [InlineData("https://other.test/v1/2026/calendar")]
    [InlineData("http://snapshot.test/")]
    public async Task InvalidConfiguredOrigin_DoesNotCallWorker(string endpoint)
    {
        var worker = new StubHttpHandler().Enqueue(HttpStatusCode.OK, Envelope(Now, Calendar));
        var direct = new StubHttpHandler().Enqueue(HttpStatusCode.OK, Calendar);
        using var workerHttp = new HttpClient(worker);
        using var directHttp = new HttpClient(direct);
        var client = new JolpicaClient(directHttp, Gate(), new JolpicaSnapshotClient(workerHttp, new Uri(endpoint), new FixedClock(), GetDummyKey));

        UnionAssert.Success(await client.GetSeasonAsync(2026, _ => Assert.Fail("Unexpected snapshot"), CancellationToken.None));

        Assert.Empty(worker.Requests);
        Assert.Null(Assert.Single(direct.Authorization));
    }

    [Fact]
    public async Task UnauthorizedWorker_FallsBackOnceWithoutCredential()
    {
        var worker = new StubHttpHandler().Enqueue(HttpStatusCode.Unauthorized, "");
        var direct = new StubHttpHandler().Enqueue(HttpStatusCode.OK, Calendar);
        var client = Create(direct, worker);

        UnionAssert.Success(await client.GetSeasonAsync(2026, _ => Assert.Fail("Unexpected snapshot"), CancellationToken.None));

        Assert.Equal(new Uri(Origin, "v1/2026/calendar"), Assert.Single(worker.Requests));
        Assert.Equal($"Bearer {DummyKey}", Assert.Single(worker.Authorization));
        Assert.Null(Assert.Single(direct.Authorization));
    }

    [Fact]
    public async Task WorkerMatch_ReusesDirectMappingAndReportsFetchedAt()
    {
        var worker = new StubHttpHandler();
        var fetchedAt = Now.AddHours(-3);
        worker.Enqueue(HttpStatusCode.OK, Envelope(fetchedAt, Calendar));
        var direct = new StubHttpHandler();
        direct.Enqueue(HttpStatusCode.OK, Calendar);
        var client = Create(direct, worker);
        DateTimeOffset? seen = null;

        var cached = Assert.Single(UnionAssert.Success(await client.GetSeasonAsync(2026, at => seen = at, CancellationToken.None)));
        var live = Assert.Single(UnionAssert.Success(await client.GetSeasonAsync(2026, CancellationToken.None)));

        Assert.Equal(live, cached);
        Assert.Equal("bahrain", cached.Circuit.Id);
        Assert.Equal(fetchedAt, seen);
        Assert.Equal(new Uri(Origin, "v1/2026/calendar"), Assert.Single(worker.Requests));
        Assert.Equal("api.jolpi.ca", Assert.Single(direct.Requests).Host);
    }

    [Theory]
    [InlineData("miss")]
    [InlineData("invalid")]
    [InlineData("wrong season")]
    [InlineData("expired")]
    [InlineData("timeout")]
    public async Task WorkerMissTimeoutOrInvalid_MakesOneDirectReadPerEndpoint(string outcome)
    {
        var worker = new StubHttpHandler();
        worker.Enqueue(outcome == "miss" ? HttpStatusCode.NotFound : HttpStatusCode.OK, outcome switch
        {
            "wrong season" => Envelope(Now, Calendar.Replace("2026", "2025", StringComparison.Ordinal)),
            "expired" => Envelope(Now.AddHours(-72), Calendar),
            _ => Envelope(Now, "{}"),
        });
        using var workerHttp = outcome == "timeout" ? new HttpClient(new NeverResponds()) : new HttpClient(worker);
        var direct = new StubHttpHandler();
        direct.Enqueue(HttpStatusCode.ServiceUnavailable, "down");
        var client = new JolpicaClient(new HttpClient(direct), Gate(), new JolpicaSnapshotClient(workerHttp, Origin, new FixedClock(), GetDummyKey));

        var failure = UnionAssert.Failure(await client.GetSeasonAsync(2026, _ => Assert.Fail("Unexpected snapshot"), CancellationToken.None));
        Assert.Equal(503, failure.StatusCode);
        Assert.Single(direct.Requests);
        if (outcome != "timeout")
        {
            Assert.Single(worker.Requests);
        }
    }

    [Fact]
    public async Task CallerCancellation_DoesNotFallback()
    {
        using var cts = new CancellationTokenSource();
        using var worker = new HttpClient(new NeverResponds(cts));
        var direct = new StubHttpHandler();
        var client = new JolpicaClient(new HttpClient(direct), Gate(), new JolpicaSnapshotClient(worker, Origin, new FixedClock(), GetDummyKey));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetSeasonAsync(2026, _ => Assert.Fail("Unexpected snapshot"), cts.Token));
        Assert.Empty(direct.Requests);
    }

    [Fact]
    public async Task StaleWorkerCalendar_DoesNotReplaceLocalRows()
    {
        var direct = new StubHttpHandler();
        direct.Enqueue(HttpStatusCode.OK, Calendar);
        var worker = new StubHttpHandler();
        worker.Enqueue(HttpStatusCode.OK, Envelope(Now.AddHours(-3), Calendar.Replace("Bahrain GP", "Old GP", StringComparison.Ordinal)));
        using var temp = new TemporaryCalendar();
        var store = new SqliteRaceCalendarStore(temp.Path, Create(direct, worker));

        await store.GetSeasonAsync(2026, refresh: true, CancellationToken.None);
        var fromWorker = await store.GetSeasonAsync(2026, refresh: true, _ => { }, CancellationToken.None);
        var after = await store.GetSeasonAsync(2026, refresh: false, CancellationToken.None);

        Assert.Equal("Old GP", Assert.Single(UnionAssert.Success(fromWorker)).Name);
        Assert.Equal("Bahrain GP", Assert.Single(UnionAssert.Success(after)).Name);
        Assert.Single(direct.Requests);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Standings_UsesThePairOrFallsBackForBothTables(bool matchingRound)
    {
        var worker = new StubHttpHandler();
        var direct = new StubHttpHandler();
        var drivers = Standings("4", "DriverStandings", """{"position":"1","points":"25","wins":"1","Driver":{"driverId":"driver","givenName":"Worker"}}""");
        var teams = Standings(matchingRound ? "4" : "3", "ConstructorStandings",
            """{"position":"1","points":"25","wins":"1","Constructor":{"constructorId":"team","name":"Team"}}""");
        worker.Enqueue(HttpStatusCode.OK, Envelope(Now.AddHours(-3), drivers, teams));
        direct.Enqueue(HttpStatusCode.OK, drivers.Replace("Worker", "Direct", StringComparison.Ordinal));
        direct.Enqueue(HttpStatusCode.OK, teams);
        var client = new JolpicaStandingsClient(new HttpClient(direct), Gate(), Snapshot(worker));
        DateTimeOffset? seen = null;

        var rows = UnionAssert.Success(await client.GetSeasonStandingsAsync(2026, at => seen = at, CancellationToken.None));

        var driver = Assert.Single(rows.Drivers);
        Assert.Equal(matchingRound ? "Worker" : "Direct", driver.Name);
        Assert.Equal("driver", driver.SubjectId);
        Assert.Equal("team", Assert.Single(rows.Constructors).SubjectId);
        Assert.Equal(matchingRound ? Now.AddHours(-3) : (DateTimeOffset?)null, seen);
        Assert.Single(worker.Requests);
        Assert.Equal(matchingRound ? 0 : 2, direct.Requests.Count);
    }

    [Fact]
    public async Task StaleWorkerClassification_IsNotPersistedAsFresh()
    {
        var worker = new StubHttpHandler();
        worker.Enqueue(HttpStatusCode.OK, Envelope(Now.AddHours(-3), Classification));
        var direct = new StubHttpHandler();
        direct.Enqueue(HttpStatusCode.OK, EmptyRaces);
        direct.Enqueue(HttpStatusCode.OK, EmptyRaces);
        direct.Enqueue(HttpStatusCode.OK, Classification);
        using var temp = new TemporaryCalendar();
        var cache = new SqlitePayloadCache(temp.Path);
        var client = new JolpicaRaceDetailClient(new HttpClient(direct), Gate(), cache, new FixedClock(), Snapshot(worker));
        DateTimeOffset? seen = null;

        var cached = UnionAssert.Success(await client.GetAsync(2026, 1, at => seen = at, CancellationToken.None));
        var live = UnionAssert.Success(await client.GetAsync(2026, 1, CancellationToken.None));

        Assert.Equal(Assert.Single(live.Classification), Assert.Single(cached.Classification));
        Assert.Equal(Now.AddHours(-3), seen);
        Assert.Equal(new Uri(Origin, "v1/2026/1/classification"), Assert.Single(worker.Requests));
        Assert.EndsWith("/results.json", direct.Requests[2].AbsolutePath, StringComparison.Ordinal);
        Assert.Equal(3, direct.Requests.Count);
    }

    [Fact]
    public async Task CachedClassificationSurvivesOptionalSectionTransportFailure()
    {
        var worker = new StubHttpHandler();
        worker.Enqueue(HttpStatusCode.OK, Envelope(Now, Classification));
        using var direct = new HttpClient(new OptionalSectionFailure());
        var client = new JolpicaRaceDetailClient(direct, Gate(), null, new FixedClock(), Snapshot(worker));

        var detail = UnionAssert.Success(await client.GetAsync(2026, 1, _ => { }, CancellationToken.None));

        Assert.Equal("Max Verstappen", Assert.Single(detail.Classification).DriverName);
        Assert.True(detail.QualifyingUnavailable);
        Assert.False(detail.PitStopsUnavailable);
        Assert.Empty(detail.PitStops);
    }

    private const string EmptyRaces = """{"MRData":{"RaceTable":{"Races":[]}}}""";
    private const string Classification = """
        {"MRData":{"RaceTable":{"Races":[{"season":"2026","round":"1","raceName":"Bahrain GP","date":"2026-03-08","Circuit":{"circuitId":"bahrain","circuitName":"Bahrain"},"Results":[{"position":"1","Driver":{"driverId":"verstappen","givenName":"Max","familyName":"Verstappen"},"Constructor":{"constructorId":"red_bull","name":"Red Bull"}}]}]}}}
        """;

    private static string Standings(string round, string kind, string row) => $$$$"""
        {"MRData":{"StandingsTable":{"StandingsLists":[{"season":"2026","round":"{{{{round}}}}","{{{{kind}}}}":[{{{{row}}}}]}]}}}
        """;

    private static JolpicaSnapshotClient Snapshot(StubHttpHandler worker) => new(new HttpClient(worker), Origin, new FixedClock(), GetDummyKey);

    private static Task<string?> GetDummyKey() => Task.FromResult<string?>(DummyKey);

    private sealed class OptionalSectionFailure : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("qualifying.json", StringComparison.Ordinal))
            {
                throw new HttpRequestException("fixture connection lost");
            }

            Assert.EndsWith("pitstops.json", path, StringComparison.Ordinal);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(EmptyRaces) });
        }
    }

    private static JolpicaClient Create(StubHttpHandler direct, StubHttpHandler worker, bool disabled = false) =>
        new(new HttpClient(direct), Gate(), new JolpicaSnapshotClient(new HttpClient(worker), disabled ? null : Origin, new FixedClock(), GetDummyKey));

    private static RequestGate Gate() => new(TimeSpan.FromMilliseconds(1), TimeProvider.System);

    private static string Envelope(DateTimeOffset fetchedAt, params string[] bodies) =>
        JsonSerializer.Serialize(new { fetchedAt = fetchedAt.UtcDateTime.ToString("O", CultureInfo.InvariantCulture), bodies });

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class NeverResponds(CancellationTokenSource? caller = null) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            caller?.Cancel();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("The fake must be canceled.");
        }
    }

    private sealed class TemporaryCalendar : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"f1app-snapshot-{Guid.NewGuid():N}.db");

        public void Dispose()
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(Path);
        }
    }
}
