using System.Net;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

/// <summary>The career table: paged by the client, remembered by the service.</summary>
public sealed class CareerResultsTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"f1app-career-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task GetResultsAsync_PagesTheCareerAndKeepsTheRaceEachResultBelongsTo()
    {
        var handler = new StubHttpHandler()
            .Enqueue(HttpStatusCode.OK, Page(page: 1, total: 150, rows: 100))
            .Enqueue(HttpStatusCode.OK, Page(page: 2, total: 150, rows: 50));

        var client = new JolpicaDriverCareerClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var progress = new List<(int Done, int Expected)>();
        var rows = UnionAssert.Success(
            await client.GetResultsAsync("max_verstappen", (done, expected) => progress.Add((done, expected)), CancellationToken.None));

        Assert.Equal(150, rows.Length);
        Assert.Equal([(1, 2), (2, 2)], progress);
        Assert.Contains("offset=100", handler.Requests[1].ToString(), StringComparison.Ordinal);

        // The season and race travel with the row: a career table without them is a list of numbers.
        Assert.Equal(2015, rows[0].Season);
        Assert.Equal("Australian Grand Prix", rows[0].RaceName);
        Assert.Equal("Red Bull", rows[0].Constructor);
    }

    [Fact]
    public async Task DriverResultsService_ReadsTheCareerOnceAndThenServesItFromTheCache()
    {
        var handler = new StubHttpHandler()
            .Map("/results.json", HttpStatusCode.OK, Page(page: 1, total: 4, rows: 4));

        var client = new JolpicaDriverCareerClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var service = new DriverResultsService(client, new SqliteFactsCache(_path), TimeProvider.System);

        var firstCached = true;
        var first = UnionAssert.Success(
            await service.GetAsync("max_verstappen", null, cached => firstCached = cached, CancellationToken.None));

        Assert.False(firstCached);
        Assert.Equal(4, first.Length);
        var requestsAfterFirst = handler.Requests.Count;

        var secondCached = false;
        var second = UnionAssert.Success(
            await service.GetAsync("max_verstappen", null, cached => secondCached = cached, CancellationToken.None));

        Assert.True(secondCached);
        Assert.Equal(requestsAfterFirst, handler.Requests.Count);
        Assert.Equal(first.Length, second.Length);
        Assert.Equal(first[0].RaceName, second[0].RaceName);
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

    private static string Page(int page, int total, int rows)
    {
        var results = Enumerable.Range(0, rows)
            .Select(i => new
            {
                position = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                positionText = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                grid = "1",
                points = "18",
                Driver = new { driverId = "max_verstappen", code = "VER", givenName = "Max", familyName = "Verstappen" },
                Constructor = new { constructorId = "red_bull", name = "Red Bull" },
                status = "Finished",
            })
            .ToList();

        var payload = new
        {
            MRData = new
            {
                total = total.ToString(System.Globalization.CultureInfo.InvariantCulture),
                limit = "100",
                offset = ((page - 1) * 100).ToString(System.Globalization.CultureInfo.InvariantCulture),
                RaceTable = new
                {
                    Races = new[]
                    {
                        new
                        {
                            season = "2015",
                            round = "1",
                            raceName = "Australian Grand Prix",
                            Results = results,
                        },
                    },
                },
            },
        };

        return System.Text.Json.JsonSerializer.Serialize(payload);
    }
}
