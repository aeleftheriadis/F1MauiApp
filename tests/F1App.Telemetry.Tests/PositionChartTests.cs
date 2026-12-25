using System.Collections.Immutable;
using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Tests;

public sealed class PositionChartBuilderTests
{
    private static readonly DateTimeOffset Start = new(2024, 7, 7, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Build_OrdersOutOfOrderSamplesByRaceTimeAndKeepsTheFullSeries()
    {
        var samples = ImmutableArray.Create(
            Sample(44, 3, 30),
            Sample(44, 1, 0),
            Sample(1, 2, 0),
            Sample(44, 2, 15),
            Sample(1, 1, 15),
            Sample(1, 1, 30));

        var drivers = ImmutableArray.Create(
            Driver(44, "HAM", "E8002D"),
            Driver(1, "VER", "3671C6"));

        var chart = PositionChartBuilder.Build(samples, drivers);

        Assert.Equal(30, chart.DurationSeconds);
        Assert.Equal(2, chart.Traces.Length);

        // Final place first: VER wins, HAM is third.
        var leader = chart.Traces[0];
        Assert.Equal("VER", leader.Label);
        Assert.Equal("3671C6", leader.TeamColourHex);
        Assert.Equal(new[] { new PositionPoint(0, 2), new PositionPoint(15, 1), new PositionPoint(30, 1) }, leader.Points);
        Assert.Equal(1, leader.FinalPosition);
        Assert.Equal(3, leader.SampleCount);

        var chaser = chart.Traces[1];
        Assert.Equal("HAM", chaser.Label);
        Assert.Equal(new[] { new PositionPoint(0, 1), new PositionPoint(15, 2), new PositionPoint(30, 3) }, chaser.Points);
        Assert.Equal(3, chaser.FinalPosition);
    }

    [Fact]
    public void Build_DuplicateTimestampsKeepTheBestPlaceRegardlessOfInputOrder()
    {
        var first = PositionChartBuilder.Build(ImmutableArray.Create(
            Sample(44, 4, 0),
            Sample(44, 2, 0),
            Sample(44, 3, 10)));
        var second = PositionChartBuilder.Build(ImmutableArray.Create(
            Sample(44, 2, 0),
            Sample(44, 4, 0),
            Sample(44, 3, 10)));

        Assert.Equal(2, first.SampleCount);
        Assert.Equal(new[] { new PositionPoint(0, 2), new PositionPoint(10, 3) }, first.Traces[0].Points);
        Assert.Equal(first.Traces[0].Points.ToArray(), second.Traces[0].Points.ToArray());
    }

    [Fact]
    public void Build_KeepsAPublishedRowWithoutAPlaceAsAGapInsteadOfZero()
    {
        var chart = PositionChartBuilder.Build(ImmutableArray.Create(
            Sample(44, 1, 0),
            Sample(44, 0, 10),
            Sample(44, 2, 20)));

        var trace = Assert.Single(chart.Traces);

        Assert.Equal(
            new[] { new PositionPoint(0, 1), new PositionPoint(10, null), new PositionPoint(20, 2) },
            trace.Points);
        Assert.Equal(2, trace.FinalPosition);
        Assert.True(trace.HasPoints);
    }

    [Fact]
    public void Build_OmitsDriversWithNoUsableSamplesAndFallsBackToNumbersWhenIdentityIsMissing()
    {
        var chart = PositionChartBuilder.Build(
            ImmutableArray.Create(Sample(99, 5, 0), Sample(44, 1, 0)),
            ImmutableArray.Create(Driver(44, "HAM", "E8002D"), Driver(1, "VER", "3671C6")));

        Assert.Equal(2, chart.Traces.Length);
        Assert.Equal("HAM", chart.Traces[0].Label);
        Assert.Equal("99", chart.Traces[1].Label);
        Assert.DoesNotContain(chart.Traces, static trace => trace.DriverNumber == 1);
    }

    [Fact]
    public void Build_PartialSeriesStopAtTheirLastPublishedSampleAndKeepTheirOwnCoverage()
    {
        var chart = PositionChartBuilder.Build(ImmutableArray.Create(
            Sample(1, 1, 0),
            Sample(1, 1, 100),
            Sample(44, 2, 0),
            Sample(44, 3, 12)));

        var retired = chart.Traces[1];

        Assert.Equal(100, chart.DurationSeconds);
        Assert.Equal(12, retired.LastRaceSeconds);
        Assert.Equal(2, retired.SampleCount);

        // No synthetic sample is added to stretch the retired driver across the remaining race time.
        Assert.DoesNotContain(retired.Points, static point => point.RaceSeconds > 12);
    }

    [Fact]
    public void Build_EmptyOrUnusableSamplesReportAnEmptyChart()
    {
        var empty = PositionChartBuilder.Build([]);
        var unusable = PositionChartBuilder.Build(ImmutableArray.Create(Sample(44, 0, 0)));

        Assert.True(empty.IsEmpty);
        Assert.Equal(0, empty.DurationSeconds);
        Assert.True(unusable.IsEmpty);
        Assert.Empty(unusable.Traces);
    }

    private static OpenF1Position Sample(int driver, int position, double seconds) =>
        new(driver, position, Start.AddSeconds(seconds));

    private static OpenF1Driver Driver(int number, string acronym, string colour) =>
        new(number, acronym, $"{acronym} Driver", "Team", colour, null);
}

public sealed class PositionChartServiceTests : IDisposable
{
    private static readonly DateOnly RaceDate = new(2024, 7, 7);
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"f1app-positions-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task GetAsync_Pre2023_ReportsTheCoverageEraWithoutAskingTheProvider()
    {
        var (service, handler) = Create();

        var missing = UnionAssert.Nothing(
            await service.GetAsync(1974, new DateOnly(1974, 1, 13), CancellationToken.None));

        Assert.Contains("2023", missing.Reason, StringComparison.Ordinal);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task GetAsync_ResolvesTheRaceSessionByDateAndReadsTheFullSeriesWithIdentities()
    {
        var (service, handler) = Create();
        handler
            .Map("sessions?year=2024", HttpStatusCode.OK, Sessions)
            .Map("position?session_key=9001", HttpStatusCode.OK, Positions)
            .Map("drivers?session_key=9001", HttpStatusCode.OK, Drivers);

        var chart = UnionAssert.Success(await service.GetAsync(2024, RaceDate, CancellationToken.None));

        Assert.Equal(3, handler.Requests.Count);
        Assert.Contains("sessions?year=2024", handler.Requests[0].ToString(), StringComparison.Ordinal);
        Assert.Contains("position?session_key=9001", handler.Requests[1].ToString(), StringComparison.Ordinal);
        Assert.Contains("drivers?session_key=9001", handler.Requests[2].ToString(), StringComparison.Ordinal);

        Assert.Equal(60, chart.DurationSeconds);
        Assert.Equal(2, chart.Traces.Length);
        Assert.Equal("VER", chart.Traces[0].Label);
        Assert.Equal("3671C6", chart.Traces[0].TeamColourHex);
        Assert.Equal(3, chart.Traces[0].SampleCount);
        Assert.Equal(2, chart.Traces[1].FinalPosition);
    }

    [Fact]
    public async Task GetAsync_NoRaceSessionOnThatDate_ReportsUnavailableWithoutAskingForPositions()
    {
        var (service, handler) = Create();
        handler.Map("sessions?year=2024", HttpStatusCode.OK, Sessions);

        var missing = UnionAssert.Nothing(
            await service.GetAsync(2024, new DateOnly(2024, 7, 8), CancellationToken.None));

        Assert.Contains("no OpenF1 race session", missing.Reason, StringComparison.Ordinal);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task GetAsync_EmptyPositionSeries_ReportsUnavailableWithoutReadingDrivers()
    {
        var (service, handler) = Create();
        handler
            .Map("sessions?year=2024", HttpStatusCode.OK, Sessions)
            .Map("position?session_key=9001", HttpStatusCode.OK, "[]");

        var missing = UnionAssert.Nothing(await service.GetAsync(2024, RaceDate, CancellationToken.None));

        Assert.Contains("no position samples", missing.Reason, StringComparison.Ordinal);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task GetAsync_SessionRestriction401_PropagatesTheFailure()
    {
        var (service, handler) = Create();
        handler
            .Map("sessions?year=2024", HttpStatusCode.OK, Sessions)
            .Map("position?session_key=9001", HttpStatusCode.Unauthorized, "{}");

        var failure = UnionAssert.Failure(await service.GetAsync(2024, RaceDate, CancellationToken.None));

        Assert.Equal(401, failure.StatusCode);
        Assert.True(OpenF1Access.IsSessionRestriction(failure));
    }

    [Fact]
    public async Task GetAsync_RateLimited429_PropagatesTheRetryDelay()
    {
        var (service, handler) = Create();
        handler
            .Map("sessions?year=2024", HttpStatusCode.OK, Sessions)
            .Map("position?session_key=9001", HttpStatusCode.TooManyRequests, "{}");

        // StubHttpHandler's Map has no Retry-After, so the client falls back to the provider's one-minute backoff.
        var limited = UnionAssert.Limited(await service.GetAsync(2024, RaceDate, CancellationToken.None));

        Assert.Equal(60, limited.RetryAfterSeconds);
    }

    [Fact]
    public async Task GetAsync_DriverFailure_PropagatesTheProviderError()
    {
        var (service, handler) = Create();
        handler
            .Map("sessions?year=2024", HttpStatusCode.OK, Sessions)
            .Map("position?session_key=9001", HttpStatusCode.OK, Positions)
            .Map("drivers?session_key=9001", HttpStatusCode.InternalServerError, "{}");

        var failure = UnionAssert.Failure(await service.GetAsync(2024, RaceDate, CancellationToken.None));

        Assert.Equal(500, failure.StatusCode);
    }

    [Fact]
    public async Task GetAsync_WithoutDriverIdentities_FallsBackToDriverNumbers()
    {
        var (service, handler) = Create();
        handler
            .Map("sessions?year=2024", HttpStatusCode.OK, Sessions)
            .Map("position?session_key=9001", HttpStatusCode.OK, Positions)
            .Map("drivers?session_key=9001", HttpStatusCode.OK, "[]");

        var chart = UnionAssert.Success(await service.GetAsync(2024, RaceDate, CancellationToken.None));

        Assert.All(chart.Traces, static trace => Assert.False(string.IsNullOrWhiteSpace(trace.Label)));
        Assert.Contains(chart.Traces, static trace => trace.Label == "44");
    }

    [Fact]
    public async Task GetAsync_HonoursCancellation()
    {
        var (service, handler) = Create();
        handler
            .Map("sessions?year=2024", HttpStatusCode.OK, Sessions)
            .Map("position?session_key=9001", HttpStatusCode.OK, Positions);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.GetAsync(2024, RaceDate, cancellation.Token));
    }

    [Fact]
    public async Task GetAsync_UsesTheSharedPayloadCacheForASecondRead()
    {
        var handler = new StubHttpHandler()
            .Map("sessions?year=2024", HttpStatusCode.OK, Sessions)
            .Map("position?session_key=9001", HttpStatusCode.OK, Positions)
            .Map("drivers?session_key=9001", HttpStatusCode.OK, Drivers);
        var client = new OpenF1Client(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System),
            cache: new SqlitePayloadCache(_path));
        var service = new PositionChartService(client);

        var first = UnionAssert.Success(await service.GetAsync(2024, RaceDate, CancellationToken.None));
        var requestsAfterFirst = handler.Requests.Count;
        var second = UnionAssert.Success(await service.GetAsync(2024, RaceDate, CancellationToken.None));

        Assert.Equal(3, requestsAfterFirst);
        Assert.Equal(requestsAfterFirst, handler.Requests.Count);
        Assert.Equal(first.DurationSeconds, second.DurationSeconds);
        Assert.Equal(first.Traces.Length, second.Traces.Length);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }
        }
        catch (IOException)
        {
            // A pooled SQLite handle can outlive the test; the temp file is disposable either way.
        }
    }

    private static (PositionChartService Service, StubHttpHandler Handler) Create()
    {
        var handler = new StubHttpHandler();
        var client = new OpenF1Client(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        return (new PositionChartService(client), handler);
    }

    private const string Sessions = """
        [
          {"meeting_key":1,"session_key":9001,"session_name":"Race","session_type":"Race","year":2024,
           "circuit_short_name":"Silverstone","location":"Silverstone","country_name":"UK",
           "date_start":"2024-07-07T14:00:00+00:00","date_end":"2024-07-07T16:00:00+00:00"},
          {"meeting_key":2,"session_key":9002,"session_name":"Race","session_type":"Race","year":2024,
           "circuit_short_name":"Hungaroring","location":"Budapest","country_name":"Hungary",
           "date_start":"2024-07-21T13:00:00+00:00","date_end":"2024-07-21T15:00:00+00:00"}
        ]
        """;

    private const string Positions = """
        [
          {"driver_number":1,"position":1,"date":"2024-07-07T14:00:00+00:00"},
          {"driver_number":1,"position":1,"date":"2024-07-07T14:01:00+00:00"},
          {"driver_number":44,"position":2,"date":"2024-07-07T14:00:00+00:00"},
          {"driver_number":1,"position":2,"date":"2024-07-07T14:00:30+00:00"},
          {"driver_number":44,"position":1,"date":"2024-07-07T14:00:30+00:00"},
          {"driver_number":44,"position":2,"date":"2024-07-07T14:01:00+00:00"}
        ]
        """;

    private const string Drivers = """
        [
          {"driver_number":1,"name_acronym":"VER","full_name":"Max Verstappen","team_name":"Red Bull","team_colour":"3671C6"},
          {"driver_number":44,"name_acronym":"HAM","full_name":"Lewis Hamilton","team_name":"Ferrari","team_colour":"E8002D"}
        ]
        """;
}
