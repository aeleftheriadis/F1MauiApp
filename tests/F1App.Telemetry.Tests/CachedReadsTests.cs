using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

/// <summary>Covers the two reads that used to repeat themselves: the lap chart, and a season's status split.</summary>
public sealed class CachedReadsTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"f1app-cache-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task LapChartService_ReadsTheNetworkOnceAndThenServesTheChartFromTheCache()
    {
        var handler = new StubHttpHandler()
            .Map("laps.json", HttpStatusCode.OK, Laps)
            .Map("drivers.json", HttpStatusCode.OK, Drivers);

        var client = new JolpicaLapTimesClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var service = new LapChartService(client, new SqliteFactsCache(_path), TimeProvider.System);

        var firstCached = true;
        var first = UnionAssert.Success(
            await service.GetAsync(2024, 1, null, cached => firstCached = cached, CancellationToken.None));

        var requestsAfterFirst = handler.Requests.Count;
        Assert.Equal(2, requestsAfterFirst);
        Assert.Equal(2, first.LapCount);

        var secondCached = false;
        var second = UnionAssert.Success(
            await service.GetAsync(2024, 1, null, cached => secondCached = cached, CancellationToken.None));

        Assert.True(secondCached);
        Assert.Equal(requestsAfterFirst, handler.Requests.Count);
        Assert.Equal(first.LapCount, second.LapCount);
        Assert.Equal(first.Series.Length, second.Series.Length);
        Assert.Equal(first.BestLaps[0].Name, second.BestLaps[0].Name);
    }

    [Fact]
    public async Task SeasonStatusService_ReadsTheSeasonOnceAndThenServesTheSplitFromTheCache()
    {
        var handler = new StubHttpHandler()
            .Map("results.json", HttpStatusCode.OK, SeasonResults);

        var client = new JolpicaSeasonResultsClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var service = new SeasonStatusService(client, new SqliteFactsCache(_path), TimeProvider.System);

        var firstCached = true;
        var first = UnionAssert.Success(
            await service.GetAsync(2024, force: false, cached => firstCached = cached, CancellationToken.None));

        var requestsAfterFirst = handler.Requests.Count;
        Assert.Equal(1, requestsAfterFirst);
        Assert.Equal(3, first.Total);
        Assert.Equal(2, first.Finishes);
        Assert.Equal(1, first.Retirements);

        var secondCached = false;
        var second = UnionAssert.Success(
            await service.GetAsync(2024, force: false, cached => secondCached = cached, CancellationToken.None));

        Assert.True(secondCached);
        Assert.Equal(requestsAfterFirst, handler.Requests.Count);
        Assert.Equal(first.Total, second.Total);
    }

    [Fact]
    public void StatusSummary_CountsEachStatusAndSplitsLappedFinishersFromRetirements()
    {
        var facts = StatusSummary.From(
        [
            new RaceResultRow(2024, 1, "max_verstappen", "VER", "Max Verstappen", "red_bull", 1, "1", 1, "Finished"),
            new RaceResultRow(2024, 1, "norris", "NOR", "Lando Norris", "mclaren", 2, "2", 2, "+1 Lap"),
            new RaceResultRow(2024, 1, "leclerc", "LEC", "Charles Leclerc", "ferrari", null, "R", 3, "Engine"),
            new RaceResultRow(2024, 1, "hamilton", "HAM", "Lewis Hamilton", "mercedes", null, "R", 4, "Engine"),
        ]);

        Assert.Equal(4, facts.Total);
        Assert.Equal(2, facts.Finishes);
        Assert.Equal(2, facts.Retirements);
        Assert.Equal("Engine", facts.ByStatus[0].Status);
        Assert.Equal(2, facts.ByStatus[0].Count);
        Assert.False(facts.ByStatus[0].IsFinish);
    }

    [Fact]
    public void StatusSummary_ReportsNothingRatherThanZeroesForAnEmptySeason()
    {
        var facts = StatusSummary.From([]);

        Assert.True(facts.ByStatus.IsDefaultOrEmpty);
        Assert.Equal(0, facts.Total);
        Assert.Equal(0, facts.Finishes);
        Assert.Equal(0, facts.Retirements);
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

    private const string Laps = """
        {"MRData":{"total":"4","limit":"100","offset":"0","RaceTable":{"Races":[{"round":"1","Laps":[
          {"number":"1","Timings":[{"driverId":"max_verstappen","position":"1","time":"1:37.284"},{"driverId":"norris","position":"2","time":"1:37.900"}]},
          {"number":"2","Timings":[{"driverId":"max_verstappen","position":"1","time":"1:36.500"},{"driverId":"norris","position":"2","time":"1:36.800"}]}
        ]}]}}}
        """;

    private const string Drivers = """
        {"MRData":{"total":"2","DriverTable":{"Drivers":[
          {"driverId":"max_verstappen","code":"VER","familyName":"Verstappen"},
          {"driverId":"norris","code":"NOR","familyName":"Norris"}
        ]}}}
        """;

    private const string SeasonResults = """
        {"MRData":{"total":"3","limit":"100","offset":"0","RaceTable":{"Races":[{"round":"1","raceName":"Bahrain","Results":[
          {"position":"1","positionText":"1","grid":"1","points":"25","Driver":{"driverId":"max_verstappen","code":"VER","givenName":"Max","familyName":"Verstappen"},"Constructor":{"constructorId":"red_bull"},"Status":"Finished"},
          {"position":"2","positionText":"2","grid":"2","points":"18","Driver":{"driverId":"norris","code":"NOR","givenName":"Lando","familyName":"Norris"},"Constructor":{"constructorId":"mclaren"},"Status":"+1 Lap"},
          {"position":"19","positionText":"R","grid":"3","points":"0","Driver":{"driverId":"leclerc","code":"LEC","givenName":"Charles","familyName":"Leclerc"},"Constructor":{"constructorId":"ferrari"},"Status":"Engine"}
        ]}]}}}
        """;
}
