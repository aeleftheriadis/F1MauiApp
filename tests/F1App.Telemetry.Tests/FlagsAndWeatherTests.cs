using System.Net;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Media;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Tests;

public sealed class FlagsAndWeatherTests
{
    [Fact]
    public void CountryFlags_ResolvesTheAbbreviationsTheFeedsUse()
    {
        var britain = CountryFlags.For("UK");
        var unitedStates = CountryFlags.For("USA");
        var emirates = CountryFlags.For("UAE");

        Assert.NotNull(britain);
        Assert.Contains("great-britain-flag.png", britain.ToString(), StringComparison.Ordinal);
        Assert.Contains("united-states-flag.png", unitedStates!.ToString(), StringComparison.Ordinal);
        Assert.Contains("united-arab-emirates-flag.png", emirates!.ToString(), StringComparison.Ordinal);

        // OpenF1 spells the same three countries out in full; both spellings must reach the same image.
        Assert.Equal(britain, CountryFlags.For("United Kingdom"));
        Assert.Equal(unitedStates, CountryFlags.For("United States"));
    }

    [Theory]
    [InlineData("Korea")]
    [InlineData("Argentina")]
    [InlineData("Morocco")]
    [InlineData("Somewhere")]
    [InlineData("")]
    [InlineData(null)]
    public void CountryFlags_ReturnsNothingWhereTheMediaHostPublishesNothing(string? country)
    {
        // Measured 2026-11-28: these three are the countries the archive can show that the CDN does not serve. No flag
        // is drawn for them, rather than a placeholder that would read as a broken image.
        Assert.Null(CountryFlags.For(country));
        Assert.False(CountryFlags.Has(country));
    }

    [Fact]
    public async Task GetAsync_AnswersTheEraBeforeAskingTheProviderAnything()
    {
        // OpenF1 throws for a year before 2023; asking it would fail the whole race page, so nothing is asked at all.
        var handler = new StubHttpHandler();
        var client = new RaceConditionsClient(
            new OpenF1Client(new HttpClient(handler), RequestGate.ForRequestsPerMinute(600, TimeProvider.System)));

        var missing = UnionAssert.Nothing(
            await client.GetAsync(1974, new DateOnly(1974, 1, 13), CancellationToken.None));

        Assert.Equal("weather begins in 2023", missing.Reason);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(7, "no weather published for that session", 2)]
    [InlineData(8, "no session published for that race date", 1)]
    public async Task GetAsync_ModernRaceWithoutConditions_ReportsTheMissingInput(int day, string reason, int requests)
    {
        var handler = new StubHttpHandler()
            .Map("sessions?year=", HttpStatusCode.OK, Sessions)
            .Map("weather?session_key=", HttpStatusCode.OK, "[]");
        var client = new RaceConditionsClient(
            new OpenF1Client(new HttpClient(handler), RequestGate.ForRequestsPerMinute(600, TimeProvider.System)));

        var result = await client.GetAsync(2024, new DateOnly(2024, 7, day), CancellationToken.None);

        Assert.Equal(reason, UnionAssert.Nothing(result).Reason);
        Assert.Equal(requests, handler.Requests.Count);
    }

    [Fact]
    public async Task GetAsync_WeatherEndpointReturnsNotFound_PreservesTheHttpFailure()
    {
        var handler = new StubHttpHandler()
            .Map("sessions?year=", HttpStatusCode.OK, Sessions)
            .Map("weather?session_key=", HttpStatusCode.NotFound, "{}");
        var client = new RaceConditionsClient(
            new OpenF1Client(new HttpClient(handler), RequestGate.ForRequestsPerMinute(600, TimeProvider.System)));

        var result = await client.GetAsync(2024, new DateOnly(2024, 7, 7), CancellationToken.None);

        Assert.Equal(404, UnionAssert.Failure(result).StatusCode);
    }

    [Fact]
    public async Task GetAsync_ReadsTheRaceSessionsWeatherAndDescribesTheLatestSample()
    {
        var handler = new StubHttpHandler()
            .Map("sessions?year=", HttpStatusCode.OK, Sessions)
            .Map("weather?session_key=", HttpStatusCode.OK, Weather);

        var client = new RaceConditionsClient(
            new OpenF1Client(new HttpClient(handler), RequestGate.ForRequestsPerMinute(600, TimeProvider.System)));

        var conditions = UnionAssert.Success(
            await client.GetAsync(2024, new DateOnly(2024, 7, 7), CancellationToken.None));

        // Two samples published; the summary describes the later one, and says how many there were.
        Assert.Equal(2, conditions.Samples);
        Assert.Contains("air 16", conditions.Summary, StringComparison.Ordinal);
        Assert.Contains("dry", conditions.Summary, StringComparison.Ordinal);
        Assert.Contains("2 samples", conditions.Summary, StringComparison.Ordinal);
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

    private const string Weather = """
        [
          {"date":"2024-07-07T14:05:00+00:00","air_temperature":14.5,"track_temperature":22.0,"humidity":75,
           "pressure":1012.0,"rainfall":0,"wind_direction":210,"wind_speed":3.1},
          {"date":"2024-07-07T15:30:00+00:00","air_temperature":16.0,"track_temperature":26.2,"humidity":68,
           "pressure":1010.0,"rainfall":0,"wind_direction":200,"wind_speed":1.6}
        ]
        """;
}
