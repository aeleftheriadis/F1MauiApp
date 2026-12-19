using System.Net;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Weekend;

namespace F1App.Telemetry.Tests;

public sealed class PayloadCacheTests
{
    private static string DbPath() =>
        Path.Combine(Path.GetTempPath(), $"f1app-payloads-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task RaceDetail_ExactCachedRaceOpensWithoutAnyProviderRequest()
    {
        var path = DbPath();
        try
        {
            var cache = new SqlitePayloadCache(path);
            const string baseUrl = "https://api.jolpi.ca/ergast/f1/2024/1/";
            var now = new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
            await cache.WriteAsync(baseUrl + "results.json", Classification, now, CancellationToken.None);
            await cache.WriteAsync(baseUrl + "qualifying.json", """{"MRData":{"RaceTable":{"Races":[{"QualifyingResults":[]}]}}}""", now, CancellationToken.None);
            await cache.WriteAsync(baseUrl + "pitstops.json", """{"MRData":{"RaceTable":{"Races":[{"PitStops":[]}]}}}""", now, CancellationToken.None);
            var handler = new ThrowingHandler();
            var client = new F1App.Telemetry.Facts.JolpicaRaceDetailClient(
                new HttpClient(handler),
                RequestGate.ForRequestsPerMinute(600, TimeProvider.System),
                cache,
                new FixedNow(now));

            var detail = UnionAssert.Success(await client.GetAsync(2024, 1, CancellationToken.None));

            Assert.Equal("Bahrain Grand Prix", detail.RaceName);
            Assert.Equal(new DateOnly(2024, 3, 2), detail.Date);
            Assert.Equal("Max Verstappen", Assert.Single(detail.Classification).DriverName);
            Assert.Equal(0, handler.Requests);
        }
        finally
        {
            TryDelete(path);
        }
    }

    private const string Classification = """{"MRData":{"RaceTable":{"Races":[{"season":"2024","round":"1","raceName":"Bahrain Grand Prix","date":"2024-03-02","Circuit":{"circuitId":"bahrain","circuitName":"Bahrain International Circuit"},"Results":[{"position":"1","positionText":"1","points":"25","laps":"57","grid":"1","status":"Finished","Driver":{"driverId":"max_verstappen","code":"VER","givenName":"Max","familyName":"Verstappen"},"Constructor":{"constructorId":"red_bull","name":"Red Bull"}}]}]}}}""";

    private sealed class FixedNow(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromException<HttpResponseMessage>(new HttpRequestException("unexpected provider request"));
        }
    }

    [Fact]
    public async Task ReadAsync_ReturnsTheBodyWithinItsLifetimeAndNullAfter()
    {
        var path = DbPath();
        try
        {
            var cache = new SqlitePayloadCache(path);
            var now = new DateTimeOffset(2026, 11, 22, 12, 0, 0, TimeSpan.Zero);

            await cache.WriteAsync("weather?session_key=1", "[{\"a\":1}]", now, CancellationToken.None);

            Assert.Equal(
                "[{\"a\":1}]",
                await cache.ReadAsync("weather?session_key=1", now.AddMinutes(5), TimeSpan.FromHours(1), CancellationToken.None));

            Assert.Null(
                await cache.ReadAsync("weather?session_key=1", now.AddHours(2), TimeSpan.FromHours(1), CancellationToken.None));
        }
        finally
        {
            TryDelete(path);
        }
    }

    [Fact]
    public async Task WriteAsync_ReplacesRatherThanDuplicating()
    {
        var path = DbPath();
        try
        {
            var cache = new SqlitePayloadCache(path);
            var now = new DateTimeOffset(2026, 11, 22, 12, 0, 0, TimeSpan.Zero);

            await cache.WriteAsync("laps?session_key=1", "[1]", now, CancellationToken.None);
            await cache.WriteAsync("laps?session_key=1", "[2]", now, CancellationToken.None);

            Assert.Equal(1, await cache.CountAsync(CancellationToken.None));
            Assert.Equal("[2]", await cache.ReadAsync("laps?session_key=1", now, TimeSpan.FromDays(1), CancellationToken.None));
        }
        finally
        {
            TryDelete(path);
        }
    }

    [Fact]
    public void LifetimeFor_KeepsFinishedSessionDataLongerThanTheCalendar()
    {
        // A finished session cannot change; a calendar can.
        Assert.Equal(TimeSpan.FromDays(7), SqlitePayloadCache.LifetimeFor("weather?session_key=1"));
        Assert.Equal(TimeSpan.FromDays(7), SqlitePayloadCache.LifetimeFor("laps?session_key=1"));
        Assert.Equal(TimeSpan.FromHours(6), SqlitePayloadCache.LifetimeFor("sessions?year=2026"));
        Assert.Equal(TimeSpan.FromHours(6), SqlitePayloadCache.LifetimeFor("meetings?year=2026"));
    }

    [Fact]
    public async Task OpenF1Client_ServesTheSecondCallFromCacheWithoutAskingTheProvider()
    {
        var path = DbPath();
        try
        {
            var handler = new StubHttpHandler().Map("weather?session_key=7", HttpStatusCode.OK, """
                [ { "air_temperature": 21.5, "track_temperature": 30.0, "rainfall": 0 } ]
                """);

            var client = new OpenF1Client(
                new HttpClient(handler),
                new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System),
                resilience: null,
                cache: new SqlitePayloadCache(path),
                timeProvider: TimeProvider.System);

            var first = UnionAssert.Success(await client.GetWeatherAsync(7, CancellationToken.None));
            var requestsAfterFirst = handler.Requests.Count;
            var second = UnionAssert.Success(await client.GetWeatherAsync(7, CancellationToken.None));

            Assert.Equal(1, requestsAfterFirst);
            Assert.Equal(requestsAfterFirst, handler.Requests.Count);
            Assert.Equal(21.5, first[0].AirTemperature);
            Assert.Equal(21.5, second[0].AirTemperature);
        }
        finally
        {
            TryDelete(path);
        }
    }

    [Fact]
    public async Task OpenF1Client_DropsACachedBodyThatNoLongerParses()
    {
        var path = DbPath();
        try
        {
            var cache = new SqlitePayloadCache(path);
            await cache.WriteAsync("weather?session_key=9", "not json at all", TimeProvider.System.GetUtcNow(), CancellationToken.None);

            var handler = new StubHttpHandler().Map("weather?session_key=9", HttpStatusCode.OK, "[ { \"air_temperature\": 19.0 } ]");
            var client = new OpenF1Client(
                new HttpClient(handler),
                new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System),
                cache: cache);

            var samples = UnionAssert.Success(await client.GetWeatherAsync(9, CancellationToken.None));

            Assert.Equal(19.0, Assert.Single(samples).AirTemperature);
            Assert.Single(handler.Requests);
        }
        finally
        {
            TryDelete(path);
        }
    }

    [Fact]
    public async Task TimetableRefresh_ReplacesCachedAbsenceAndUsesCurrentMeetingMetadata()
    {
        var path = DbPath();
        try
        {
            var cache = new SqlitePayloadCache(path);
            var gate = new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System);
            var openF1 = new StubHttpHandler()
                .Enqueue(HttpStatusCode.OK, "[]")
                .Enqueue(HttpStatusCode.OK, """
                    [{"meeting_key":1280,"session_key":9663,"session_name":"Race","session_type":"Race","year":2026,
                      "circuit_short_name":"Lusail","date_start":"2026-11-29T16:00:00Z","date_end":"2026-11-29T18:00:00Z"}]
                    """)
                .Enqueue(HttpStatusCode.OK, """[{"meeting_key":1280,"meeting_name":"Qatar Grand Prix"}]""");
            var fallback = new StubHttpHandler();
            using var openF1Http = new HttpClient(openF1);
            using var fallbackHttp = new HttpClient(fallback);
            var composer = new TimetableComposer(
                new OpenF1WeekendLoader(new OpenF1Client(openF1Http, gate, cache: cache), TimeProvider.System),
                new BlacktopClient(fallbackHttp, gate, string.Empty),
                TimeProvider.System);
            await cache.WriteAsync("meetings?year=2026", "[]", TimeProvider.System.GetUtcNow(), CancellationToken.None);

            var first = await composer.LoadAsync(2026, CancellationToken.None);
            var cached = await composer.LoadAsync(2026, CancellationToken.None);
            Assert.Equal("no sessions published for that season", UnionAssert.Nothing(first).Reason);
            Assert.Equal(UnionAssert.Nothing(first), UnionAssert.Nothing(cached));
            Assert.Single(openF1.Requests);

            var refreshed = UnionAssert.Success(await composer.LoadAsync(2026, refresh: true, CancellationToken.None));
            var cachedRefresh = UnionAssert.Success(await composer.LoadAsync(2026, CancellationToken.None));

            Assert.Equal(9663, Assert.Single(refreshed.Schedule.Sessions).SessionKey);
            Assert.Equal("Qatar Grand Prix", refreshed.Schedule.MeetingName);
            Assert.Equal(refreshed.Schedule.MeetingName, cachedRefresh.Schedule.MeetingName);
            Assert.Equal(9663, Assert.Single(cachedRefresh.Schedule.Sessions).SessionKey);
            Assert.Equal(["/v1/sessions?year=2026", "/v1/sessions?year=2026", "/v1/meetings?year=2026"],
                openF1.Requests.Select(static uri => uri.PathAndQuery));
            Assert.Empty(fallback.Requests);
        }
        finally
        {
            TryDelete(path);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Pooled handles can outlive the test.
        }
    }
}

public sealed class OpenF1ResilienceTests
{
    [Fact]
    public void IsTransient_HandlesTransportAndServerFailuresOnly()
    {
        Assert.True(OpenF1Resilience.IsTransient(OutcomeOf(new HttpRequestException())));
        Assert.True(OpenF1Resilience.IsTransient(OutcomeOf(status: HttpStatusCode.ServiceUnavailable)));
        Assert.True(OpenF1Resilience.IsTransient(OutcomeOf(status: HttpStatusCode.InternalServerError)));

        // A throttle is not a fault: retrying into it turns a minute's penalty into a longer ban.
        Assert.False(OpenF1Resilience.IsTransient(OutcomeOf(status: HttpStatusCode.TooManyRequests)));
        Assert.False(OpenF1Resilience.IsTransient(OutcomeOf(status: HttpStatusCode.OK)));
        Assert.False(OpenF1Resilience.IsTransient(OutcomeOf(status: HttpStatusCode.NotFound)));
    }

    [Fact]
    public void Create_BuildsAPipelineWithoutThrowing()
    {
        Assert.NotNull(OpenF1Resilience.Create());
    }

    private static Polly.Outcome<HttpResponseMessage> OutcomeOf(Exception? exception = null, HttpStatusCode status = HttpStatusCode.OK) =>
        exception is not null
            ? Polly.Outcome.FromException<HttpResponseMessage>(exception)
            : Polly.Outcome.FromResult(new HttpResponseMessage(status));
}
