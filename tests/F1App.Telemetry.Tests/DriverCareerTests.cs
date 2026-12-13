using System.Net;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

public sealed class DriverCareerTests
{
    [Fact]
    public async Task GetAsync_ReadsIdentityWinsSeasonsAndTitleSeasonsFromFourSmallRequests()
    {
        var handler = new StubHttpHandler()
            .Map("/drivers/max_verstappen.json", HttpStatusCode.OK, Driver)
            .Map("/drivers/max_verstappen/seasons.json", HttpStatusCode.OK, Seasons)
            .Map("/drivers/max_verstappen/results/1.json", HttpStatusCode.OK, Wins);

        var client = new JolpicaDriverCareerClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var career = UnionAssert.Success(await client.GetAsync("max_verstappen", CancellationToken.None));

        Assert.Equal("max_verstappen", career.Profile.DriverId);
        Assert.Equal("VER", career.Profile.Code);
        Assert.Equal(1, career.Profile.Number);
        Assert.Equal("Max Verstappen", career.Profile.Name);
        Assert.Equal("Dutch", career.Profile.Nationality);
        Assert.Equal(new DateOnly(1997, 9, 30), career.Profile.DateOfBirth);

        // The win count is MRData.total of a one-row read, never a paged count of results.
        Assert.Equal(75, career.Wins);

        Assert.Equal(new[] { 2015, 2016, 2024 }, career.Seasons);

        // Titles are not this client's business: Jolpica has no cross-season standings for a driver.
        Assert.Empty(career.TitleSeasons);
        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task GetAsync_ReportsAMissingDriverRatherThanAnEmptyCareer()
    {
        var handler = new StubHttpHandler()
            .Map("/drivers/nobody.json", HttpStatusCode.NotFound, "{}");

        var client = new JolpicaDriverCareerClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var failure = UnionAssert.Failure(await client.GetAsync("nobody", CancellationToken.None));

        Assert.Equal(404, failure.StatusCode);
    }

    [Fact]
    public async Task GetAsync_NullProfileIsAnUpstreamFailure()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.OK, "null");
        var client = new JolpicaDriverCareerClient(
            new HttpClient(handler), RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        Assert.Equal(502, UnionAssert.Failure(await client.GetAsync("nobody", CancellationToken.None)).StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task GetAsync_EmptyIdentityListStopsBeforeRequestingWinsAndSeasons()
    {
        var handler = new StubHttpHandler()
            .Map("/drivers/nobody.json", HttpStatusCode.OK, """{"MRData":{"total":"0","DriverTable":{"Drivers":[]}}}""")
            .Map("/drivers/nobody/seasons.json", HttpStatusCode.OK, Seasons)
            .Map("/drivers/nobody/results/1.json", HttpStatusCode.OK, Wins);
        var client = new JolpicaDriverCareerClient(
            new HttpClient(handler), RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var result = await client.GetAsync("nobody", CancellationToken.None);

        Assert.Equal("no driver published for nobody", UnionAssert.Nothing(result).Reason);
        Assert.Single(handler.Requests);
    }

    private const string Driver = """
        {"MRData":{"total":"1","DriverTable":{"driverId":"max_verstappen","Drivers":[
          {"driverId":"max_verstappen","permanentNumber":"1","code":"VER","givenName":"Max","familyName":"Verstappen",
           "dateOfBirth":"1997-09-30","nationality":"Dutch","url":"http://en.wikipedia.org/wiki/Max_Verstappen"}
        ]}}}
        """;

    private const string Seasons = """
        {"MRData":{"total":"3","SeasonTable":{"driverId":"max_verstappen","Seasons":[
          {"season":"2015"},{"season":"2016"},{"season":"2024"}
        ]}}}
        """;

    private const string Wins = """
        {"MRData":{"total":"75","limit":"1","offset":"0","RaceTable":{"driverId":"max_verstappen","position":"1","Races":[]}}}
        """;

}
