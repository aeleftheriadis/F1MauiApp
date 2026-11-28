using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

public sealed class StandingsTests
{
    [Theory]
    [InlineData("Finished", true)]
    [InlineData("+1 Lap", true)]
    [InlineData("+2 Laps", true)]
    [InlineData("Engine", false)]
    [InlineData("Collision", false)]
    [InlineData("Disqualified", false)]
    [InlineData(null, false)]
    public void IsFinish_ReadsThePublishedTextNotTheRace(string? status, bool expected)
    {
        Assert.Equal(expected, StatusClassifier.IsFinish(status));
    }

    [Fact]
    public async Task GetAllTimeStatusAsync_PagesTheArchiveAndTotalsFinishAgainstRetirement()
    {
        // Measured shape on 2026-11-28: 136 statuses, so two pages at Jolpica's hundred-row cap.
        var handler = new StubHttpHandler()
            .Enqueue(HttpStatusCode.OK, StatusPage(1, total: 136, rows: 100))
            .Enqueue(HttpStatusCode.OK, StatusPage(2, total: 136, rows: 36));

        var client = Create(handler);
        var facts = UnionAssert.Success(await client.GetAllTimeStatusAsync(CancellationToken.None));

        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("offset=100", handler.Requests[1].ToString(), StringComparison.Ordinal);

        Assert.Equal(136, facts.ByStatus.Length);
        Assert.Equal(facts.Total, facts.Finishes + facts.Retirements);

        // The first stub row is "Finished"; every later one is a retirement spelling.
        Assert.Equal(10_000, facts.Finishes);
        Assert.Equal(135 * 7, facts.Retirements);
        Assert.Equal(10_000 + (135 * 7), facts.Total);
        Assert.True(facts.ByStatus[0].IsFinish);
        Assert.False(facts.ByStatus[^1].IsFinish);
    }

    [Fact]
    public async Task GetSeasonStandingsAsync_ReadsBothTablesAndKeepsTheConstructorsUnderEachDriver()
    {
        var handler = new StubHttpHandler()
            .Map("driverStandings.json", HttpStatusCode.OK, Drivers)
            .Map("constructorStandings.json", HttpStatusCode.OK, Constructors);

        var client = Create(handler);
        var standings = UnionAssert.Success(await client.GetSeasonStandingsAsync(2024, CancellationToken.None));

        Assert.Equal(2024, standings.Season);
        Assert.Equal(2, standings.Drivers.Length);
        Assert.Equal("Max Verstappen", standings.Drivers[0].Name);
        Assert.Equal("Red Bull", standings.Drivers[0].Detail);
        Assert.Equal(437, standings.Drivers[0].Points);
        Assert.Equal(9, standings.Drivers[0].Wins);

        Assert.Single(standings.Constructors);
        Assert.Equal("McLaren", standings.Constructors[0].Name);
        Assert.Equal("British", standings.Constructors[0].Detail);
    }

    private static JolpicaStandingsClient Create(StubHttpHandler handler) =>
        new(new HttpClient(handler), RequestGate.ForRequestsPerMinute(60, TimeProvider.System));

    private static string StatusPage(int page, int total, int rows)
    {
        var statuses = Enumerable.Range(0, rows)
            .Select(i => new
            {
                statusId = (((page - 1) * 100) + i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                count = page == 1 && i == 0 ? "10000" : "7",
                status = page == 1 && i == 0 ? "Finished" : $"Retired {((page - 1) * 100) + i}",
            })
            .ToList();

        return System.Text.Json.JsonSerializer.Serialize(new
        {
            MRData = new
            {
                total = total.ToString(System.Globalization.CultureInfo.InvariantCulture),
                StatusTable = new { Status = statuses },
            },
        });
    }

    private const string Drivers = """
        {"MRData":{"total":"2","StandingsTable":{"StandingsLists":[{"season":"2024","round":"24",
          "DriverStandings":[
            {"position":"1","points":"437","wins":"9","Driver":{"driverId":"max_verstappen","code":"VER","givenName":"Max","familyName":"Verstappen"},"Constructors":[{"constructorId":"red_bull","name":"Red Bull"}]},
            {"position":"2","points":"374","wins":"3","Driver":{"driverId":"norris","code":"NOR","givenName":"Lando","familyName":"Norris"},"Constructors":[{"constructorId":"mclaren","name":"McLaren"}]}
          ]}]}}}
        """;

    private const string Constructors = """
        {"MRData":{"total":"1","StandingsTable":{"StandingsLists":[{"season":"2024","round":"24",
          "ConstructorStandings":[
            {"position":"1","points":"666","wins":"6","Constructor":{"constructorId":"mclaren","name":"McLaren","nationality":"British"}}
          ]}]}}}
        """;
}
