using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

public sealed class StandingsTests
{
    [Theory]
    [InlineData("Finished", true)]
    [InlineData("+1 Lap", true)]
    [InlineData("Lapped", true)]
    [InlineData("Did not start", false)]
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
        Assert.Equal("max_verstappen", standings.Drivers[0].SubjectId);
        Assert.Equal("norris", standings.Drivers[1].SubjectId);

        Assert.Single(standings.Constructors);
        Assert.Equal("McLaren", standings.Constructors[0].Name);
        Assert.Equal("British", standings.Constructors[0].Detail);
    }

    [Fact]
    public async Task GetSeasonStandingsAsync_NullRequiredTableIsAnUpstreamFailure()
    {
        var handler = new StubHttpHandler().Map("driverStandings.json", HttpStatusCode.OK, "null");

        var result = await Create(handler).GetSeasonStandingsAsync(2024, CancellationToken.None);

        Assert.Equal(502, UnionAssert.Failure(result).StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task GetSeasonStandingsAsync_EmptyDriverTableKeepsAvailableConstructorRows()
    {
        var handler = new StubHttpHandler()
            .Map("driverStandings.json", HttpStatusCode.OK, """{"MRData":{"total":"0","StandingsTable":{"StandingsLists":[]}}}""")
            .Map("constructorStandings.json", HttpStatusCode.OK, Constructors);

        var result = UnionAssert.Success(await Create(handler).GetSeasonStandingsAsync(2024, CancellationToken.None));

        Assert.Empty(result.Drivers);
        Assert.Equal("McLaren", Assert.Single(result.Constructors).Name);
    }

    private static JolpicaStandingsClient Create(StubHttpHandler handler) =>
        new(new HttpClient(handler), RequestGate.ForRequestsPerMinute(60, TimeProvider.System));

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
