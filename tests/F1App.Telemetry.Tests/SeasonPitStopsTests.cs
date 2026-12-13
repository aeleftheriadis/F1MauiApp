using System.Collections.Immutable;
using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

/// <summary>
/// The season pit-stop board: which stops it ranks, what it says when there is nothing to rank, and the era boundary.
/// </summary>
/// <remarks>
/// Measured 2026-11-29, and each of those measurements is a test here: one request serves a whole race at
/// <c>limit=100</c> (43 stops for 2024 Bahrain), an out-of-range round answers zero races rather than an error, and
/// <c>/2010/1/pitstops.json</c> answers 200 with <em>zero</em> stops — the boundary is an absence, not stops without
/// durations.
/// </remarks>
public sealed class SeasonPitStopsTests
{
    [Fact]
    public async Task GetRoundStopsAsync_ReadsAWholeRaceInOneRequestAndParsesTheDuration()
    {
        var handler = new StubHttpHandler().Map(
            "/2024/1/pitstops.json",
            HttpStatusCode.OK,
            """
            {"MRData":{"limit":"100","offset":"0","total":"2","RaceTable":{"Races":[{"round":"1","PitStops":[
              {"driverId":"hulkenberg","lap":"1","stop":"1","time":"18:05:33","duration":"36.604"},
              {"driverId":"max_verstappen","lap":"24","stop":"1","duration":"1:14.773"}]}]}}}
            """);

        var client = new JolpicaSeasonPitStopsClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10));

        var stops = UnionAssert.Success(await client.GetRoundStopsAsync(2024, 1, CancellationToken.None));

        Assert.Equal(2, stops.Length);
        Assert.Equal(36.604, stops[0].Seconds!.Value, 3);
        Assert.Equal(1, stops[0].Lap);

        // A stop over a minute is written m:ss.mmm; a plain TryParse loses it, which is a bug this project already
        // paid for once on the race detail screen.
        Assert.Equal(74.773, stops[1].Seconds!.Value, 3);
        Assert.Single(handler.Requests);
        Assert.Contains("limit=100", handler.Requests[0].Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetRoundStopsAsync_RateLimited_IsReportedRatherThanRead_AsAnEmptyRace()
    {
        var handler = new StubHttpHandler().Map(
            "/2024/2/pitstops.json",
            HttpStatusCode.TooManyRequests,
            "{}");

        var client = new JolpicaSeasonPitStopsClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10));

        var limited = UnionAssert.Limited(await client.GetRoundStopsAsync(2024, 2, CancellationToken.None));

        Assert.True(limited.RetryAfterSeconds > 0);
    }

    [Fact]
    public async Task GetAsync_ASeasonWithNoPublishedStops_NamesTheEraInsteadOfDrawingAnEmptyBoard()
    {
        var service = Service(
            season: 2010,
            rounds: [(1, "Bahrain Grand Prix")],
            stopsFor: _ => """{"MRData":{"total":"0","RaceTable":{"Races":[]}}}""");

        var missing = UnionAssert.Nothing(await service.GetAsync(2010, null, null, CancellationToken.None));

        Assert.Contains("2011", missing.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task GetAsync_WhenNoStopsWereRead_PreservesTheFailedRound(HttpStatusCode status)
    {
        var service = Service(
            2024,
            [(1, "Bahrain Grand Prix"), (2, "Saudi Arabian Grand Prix")],
            _ => """{"MRData":{"total":"0","RaceTable":{"Races":[]}}}""",
            statusFor: round => round == 2 ? status : HttpStatusCode.OK);

        var result = await service.GetAsync(2024, null, null, CancellationToken.None);

        if (status == HttpStatusCode.TooManyRequests)
        {
            Assert.Equal(60, UnionAssert.Limited(result).RetryAfterSeconds);
        }
        else
        {
            Assert.Equal(503, UnionAssert.Failure(result).StatusCode);
        }
    }

    [Fact]
    public async Task GetAsync_RanksTheQuickestStopsAcrossTheSeason_AndNamesTheRaceEachCameFrom()
    {
        var service = Service(
            season: 2024,
            rounds: [(1, "Bahrain Grand Prix"), (2, "Saudi Arabian Grand Prix")],
            stopsFor: round => round == 1
                ? """{"MRData":{"total":"2","RaceTable":{"Races":[{"PitStops":[{"driverId":"leclerc","lap":"20","stop":"1","duration":"24.400"},{"driverId":"norris","lap":"30","stop":"1","duration":"23.100"}]}]}}}"""
                : """{"MRData":{"total":"1","RaceTable":{"Races":[{"PitStops":[{"driverId":"hamilton","lap":"11","stop":"1","duration":"22.750"}]}]}}}""");

        var board = UnionAssert.Success(await service.GetAsync(2024, null, null, CancellationToken.None));

        Assert.Equal(3, board.Rows.Length);
        Assert.Equal("Hamilton", board.Rows[0].Driver);
        Assert.Equal("Saudi Arabian Grand Prix", board.Rows[0].Race);
        Assert.Equal(2, board.Rows[0].Round);
        Assert.Equal(22.750, board.Rows[0].Seconds, 3);
        Assert.Equal("Norris", board.Rows[1].Driver);
        Assert.Equal(3, board.MeasuredStops);
        Assert.Equal(2, board.Rounds);
    }

    private static SeasonPitStopsService Service(
        int season,
        (int Round, string Name)[] rounds,
        Func<int, string> stopsFor,
        Func<int, HttpStatusCode>? statusFor = null)
    {
        var handler = new StubHttpHandler();

        foreach (var (round, _) in rounds)
        {
            handler.Map($"/{season}/{round}/pitstops.json", statusFor?.Invoke(round) ?? HttpStatusCode.OK, stopsFor(round));
        }

        handler.Map(
            $"/{season}/drivers.json",
            HttpStatusCode.OK,
            """
            {"MRData":{"total":"3","DriverTable":{"Drivers":[
              {"driverId":"leclerc","code":"LEC","givenName":"Charles","familyName":"Leclerc"},
              {"driverId":"norris","code":"NOR","givenName":"Lando","familyName":"Norris"},
              {"driverId":"hamilton","code":"HAM","givenName":"Lewis","familyName":"Hamilton"}]}}}
            """);

        var http = new HttpClient(handler);
        var gate = RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10);

        return new SeasonPitStopsService(
            new JolpicaSeasonPitStopsClient(http, gate),
            new JolpicaLapTimesClient(http, gate),
            new FixedCalendar(season, rounds),
            cache: null,
            TimeProvider.System);
    }

    private sealed class FixedCalendar(int season, (int Round, string Name)[] rounds) : IRaceCalendarStore
    {
        public Task<FetchResult<ImmutableArray<RaceWeekend>>> GetSeasonAsync(
            int requested,
            bool refresh,
            CancellationToken cancellationToken) =>
            Task.FromResult<FetchResult<ImmutableArray<RaceWeekend>>>(
                rounds.Select(round => new RaceWeekend(
                    round.Round,
                    season,
                    round.Round,
                    new Circuit("circuit", "C", round.Name, "Country"),
                    round.Name,
                    DateTimeOffset.UnixEpoch)).ToImmutableArray());
    }
}
