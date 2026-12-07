using System.Net;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Tests;

/// <summary>
/// The free plan's real surface, pinned: a timetable with sessions and a classification, and a clear refusal for
/// everything it sells separately.
/// </summary>
/// <remarks>
/// Payloads below are trimmed copies of real answers with a free-plan key on 2026-11-28. The two shape traps are
/// deliberate: <c>?year=</c> filters and <c>?season=</c> does not (1 210 rows either way), and
/// <c>/standings/drivers</c> is a bare array where every other endpoint wraps its rows in <c>data</c>.
/// </remarks>
public sealed class BlacktopClientTests
{
    private const string EventsPayload = """
        {"data":[
          {"id":"c236dd00","name":"Abu Dhabi Grand Prix","dateStart":"2027-12-10","dateEnd":"2027-12-12",
           "status":"scheduled",
           "location":{"id":"l1","name":"Yas Marina Circuit","city":"Yas Island","country":{"name":"United Arab Emirates","twoCode":"AE","threeCode":"ARE"}},
           "sportId":"formula-1",
           "schedule":[]},
          {"id":"e2","name":"Las Vegas Grand Prix","dateStart":"2026-11-19","dateEnd":"2026-11-21",
           "status":"completed",
           "location":{"id":"l2","name":"Las Vegas Strip Circuit","city":"Las Vegas","country":{"name":"United States","twoCode":"US","threeCode":"USA"}},
           "schedule":[
             {"id":"s-race","name":"Race","type":"race","startTime":"2026-11-21T06:00:00.000Z","endTime":"2026-11-21T08:00:00.000Z","status":"completed"},
             {"id":"s-quali","name":"Qualifying","type":"qualifying","startTime":"2026-11-20T06:00:00.000Z","endTime":"2026-11-20T07:00:00.000Z","status":"completed"}]}],
         "meta":{"page":1,"limit":100,"total":2,"totalPages":1}}
        """;

    private const string ResultsPayload = """
        [{"id":"r1","position":"1","lapTime":"1:27:39.624","laps":50,"status":"Finished",
          "driver":{"id":"d1","firstName":"Max","lastName":"Verstappen","tla":"VER"},
          "team":{"id":"t1","name":"Red Bull Racing"}},
         {"id":"r2","position":"2","lapTime":"+8.412","laps":50,"status":"Finished",
          "driver":{"id":"d2","firstName":"Lando","lastName":"Norris","tla":"NOR"},
          "team":{"id":"t2","name":"McLaren"}}]
        """;

    [Fact]
    public async Task GetFormulaOneEventsAsync_ReturnsRoundsWithTheirSessionSchedule()
    {
        var client = Client(EventsPayload, HttpStatusCode.OK);

        var loaded = await client.GetFormulaOneEventsAsync(2026, CancellationToken.None);
        var events = UnionAssert.Success(loaded);

        Assert.Equal(2, events.Length);
        Assert.Empty(events[0].Sessions);
        Assert.Equal("Yas Island", events[0].City);

        var vegas = events[1];
        Assert.Equal("Las Vegas Strip Circuit", vegas.CircuitName);
        Assert.Equal(new DateOnly(2026, 11, 19), vegas.StartsOn);
        Assert.Equal(2, vegas.Sessions.Length);
        Assert.Equal("Race", vegas.Sessions[0].Name);
        Assert.Equal("completed", vegas.Sessions[0].Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 21, 6, 0, 0, TimeSpan.Zero), vegas.Sessions[0].StartsAt);
        Assert.Equal(new DateTimeOffset(2026, 11, 21, 8, 0, 0, TimeSpan.Zero), vegas.Sessions[0].EndsAt);
    }

    [Fact]
    public async Task GetFormulaOneEventsAsync_ASessionWithoutAnEndTime_ReadsAsNoEndNotAsNoDuration()
    {
        const string payload = """
            {"data":[{"id":"e1","name":"Round","dateStart":"2027-03-05","dateEnd":"2027-03-07",
              "status":"scheduled",
              "location":{"name":"Circuit","city":"City","country":{"name":"Country"}},
              "schedule":[
                {"id":"s1","name":"FP1","type":"practice","startTime":"2027-03-05T10:00:00.000Z","status":"scheduled"},
                {"id":"s2","name":"FP2","type":"practice","startTime":"2027-03-06T10:00:00.000Z","endTime":"","status":"scheduled"}]}]}
            """;

        var events = UnionAssert.Success(
            await Client(payload, HttpStatusCode.OK).GetFormulaOneEventsAsync(2026, CancellationToken.None));
        var sessions = events[0].Sessions;

        // Both start times are real; neither end is, and absent has to stay absent rather than become the start.
        Assert.Equal(new DateTimeOffset(2027, 3, 5, 10, 0, 0, TimeSpan.Zero), sessions[0].StartsAt);
        Assert.Null(sessions[0].EndsAt);
        Assert.Equal(new DateTimeOffset(2027, 3, 6, 10, 0, 0, TimeSpan.Zero), sessions[1].StartsAt);
        Assert.Null(sessions[1].EndsAt);
    }

    [Fact]
    public async Task GetSessionResultsAsync_ReadsPositionsAndRejectsAProvisionalGap()
    {
        var client = Client(ResultsPayload, HttpStatusCode.OK);

        var rows = UnionAssert.Success(
            await client.GetSessionResultsAsync("e2", "s-race", CancellationToken.None));

        Assert.Equal(2, rows.Length);
        Assert.Equal(1, rows[0].Position);
        Assert.Equal("Max Verstappen", rows[0].DriverName);
        Assert.Equal("VER", rows[0].DriverCode);
        // one hour, 27 minutes, 39.624 s - not the (days, hours, minutes, seconds) ctor, which reads differently
        Assert.Equal(new TimeSpan(0, 1, 27, 39, 624), rows[0].LapTime);

        // "+8.412" is a gap to the winner, not a lap time: presenting it as one would invent a number.
        Assert.Null(rows[1].LapTime);
    }

    [Fact]
    public async Task GetFormulaOneEventsAsync_NullPayloadIsAnUpstreamFailure()
    {
        var result = await Client("null", HttpStatusCode.OK).GetFormulaOneEventsAsync(2026, CancellationToken.None);

        Assert.Equal(502, UnionAssert.Failure(result).StatusCode);
    }

    [Fact]
    public async Task GetSessionResultsAsync_NullIsAFailureButAnEmptyListIsAValue()
    {
        var missing = await Client("null", HttpStatusCode.OK).GetSessionResultsAsync("e2", "race", CancellationToken.None);
        var empty = await Client("[]", HttpStatusCode.OK).GetSessionResultsAsync("e2", "race", CancellationToken.None);

        Assert.Equal(502, UnionAssert.Failure(missing).StatusCode);
        Assert.Empty(UnionAssert.Success(empty));
    }

    [Fact]
    public async Task AnyCall_WithoutAKey_AnswersWithoutTouchingTheNetwork()
    {
        var handler = new CountingHandler(EventsPayload, HttpStatusCode.OK);
        var client = new BlacktopClient(new HttpClient(handler), Gate(), apiKey: "  ");

        Assert.False(client.HasKey);
        var failure = UnionAssert.Failure(
            await client.GetSessionResultsAsync("e2", "s-race", CancellationToken.None));

        Assert.Equal(403, failure.StatusCode);
        Assert.Contains("opt-in", failure.Reason, StringComparison.Ordinal);
        Assert.Equal(0, handler.Requests);
    }

    [Fact]
    public async Task AnyCall_PaidEndpoint_Reports402AsAFailureNotAsEmptyData()
    {
        var client = Client(
            """{"message":"This endpoint requires a paid plan","requiredTier":"hobby","currentTier":"free"}""",
            HttpStatusCode.PaymentRequired);

        var failure = UnionAssert.Failure(
            await client.GetSessionResultsAsync("e2", "s-race", CancellationToken.None));

        Assert.Equal(402, failure.StatusCode);
    }

    [Fact]
    public async Task GetFormulaOneEventsAsync_SendsTheKeyInAHeaderAndNeverInTheUrl()
    {
        var handler = new CountingHandler(EventsPayload, HttpStatusCode.OK);
        var client = new BlacktopClient(new HttpClient(handler), Gate(), "secret-key-value");

        await client.GetFormulaOneEventsAsync(2026, CancellationToken.None);

        Assert.Equal("secret-key-value", handler.LastApiKeyHeader);
        Assert.DoesNotContain("secret-key-value", handler.LastUri!.ToString(), StringComparison.Ordinal);
        Assert.Contains("year=2026", handler.LastUri.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetFormulaOneEventsAsync_ThroughAGateway_SendsItsTokenToTheProxysRouteAndNoProviderKey()
    {
        var handler = new CountingHandler(EventsPayload, HttpStatusCode.OK);
        var client = new BlacktopClient(
            new HttpClient(handler),
            Gate(),
            "reader-token",
            "https://reader.workers.dev");

        await client.GetFormulaOneEventsAsync(2026, CancellationToken.None);

        // The Worker's own route, which holds the provider key server-side, and no x-api-key leaving the device.
        Assert.Equal("https://reader.workers.dev/f1/events?year=2026", handler.LastUri!.ToString());
        Assert.Equal("reader-token", handler.LastProxyTokenHeader);
        Assert.Null(handler.LastApiKeyHeader);
        Assert.DoesNotContain("reader-token", handler.LastUri.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetSessionResultsAsync_ThroughAGateway_UsesTheProxysResultsRoute()
    {
        var handler = new CountingHandler(ResultsPayload, HttpStatusCode.OK);
        var client = new BlacktopClient(
            new HttpClient(handler),
            Gate(),
            "reader-token",
            "https://reader.workers.dev/");

        var rows = UnionAssert.Success(
            await client.GetSessionResultsAsync("e2", "s-race", CancellationToken.None));

        Assert.Equal(2, rows.Length);
        Assert.Equal("https://reader.workers.dev/f1/results?event=e2&session=s-race", handler.LastUri!.ToString());
    }

    [Fact]
    public async Task AGatewayAddressWithoutAToken_IsOffAndMakesNoRequest()
    {
        var handler = new CountingHandler(EventsPayload, HttpStatusCode.OK);
        var client = new BlacktopClient(
            new HttpClient(handler),
            Gate(),
            apiKey: null,
            proxyBaseAddress: "https://reader.workers.dev");

        Assert.False(client.HasKey);
        var failure = UnionAssert.Failure(await client.GetFormulaOneEventsAsync(2026, CancellationToken.None));

        Assert.Equal(403, failure.StatusCode);
        Assert.Equal(0, handler.Requests);
    }

    private static BlacktopClient Client(string body, HttpStatusCode status) =>
        new(new HttpClient(new CountingHandler(body, status)), Gate(), "test-key");

    private static RequestGate Gate() => RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10);

    private sealed class CountingHandler(string body, HttpStatusCode status) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        public Uri? LastUri { get; private set; }

        public string? LastApiKeyHeader { get; private set; }

        public string? LastProxyTokenHeader { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests++;
            LastUri = request.RequestUri;
            LastApiKeyHeader = request.Headers.TryGetValues("x-api-key", out var keys) ? keys.FirstOrDefault() : null;
            LastProxyTokenHeader = request.Headers.TryGetValues("x-proxy-token", out var tokens)
                ? tokens.FirstOrDefault()
                : null;

            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body),
            });
        }
    }
}
