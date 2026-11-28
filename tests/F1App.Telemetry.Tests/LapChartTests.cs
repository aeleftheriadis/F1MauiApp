using System.Collections.Immutable;
using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

public sealed class LapChartTests
{
    private static readonly DateTimeOffset Never = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Build_PlotsThePublishedOrderAndLeavesAGapWhereTheDriverHasNoTiming()
    {
        // Three laps, three drivers; HAM retires after lap 2, so lap 3 has no position for him.
        var rows = ImmutableArray.Create(
            new LapTimeRow(2024, 1, 1, "verstappen", 1, 97.284),
            new LapTimeRow(2024, 1, 1, "hamilton", 2, 97.900),
            new LapTimeRow(2024, 1, 2, "verstappen", 1, 96.500),
            new LapTimeRow(2024, 1, 2, "hamilton", 3, 98.100),
            new LapTimeRow(2024, 1, 3, "verstappen", 1, 96.100));

        var chart = LapChartBuilder.Build(rows);

        Assert.Equal(3, chart.LapCount);
        Assert.Equal(2, chart.Series.Length);
        Assert.Equal(new int?[] { 1, 1, 1 }, chart.Series[0].Positions);
        Assert.Equal(new int?[] { 2, 3, null }, chart.Series[1].Positions);
        Assert.False(chart.IsEmpty);
    }

    [Fact]
    public void Build_MarksTheFastestLapAndMeasuresEveryGapAgainstIt()
    {
        var rows = ImmutableArray.Create(
            new LapTimeRow(2024, 1, 5, "verstappen", 1, 97.000),
            new LapTimeRow(2024, 1, 1, "verstappen", 1, 98.000),
            new LapTimeRow(2024, 1, 7, "norris", 2, 96.500),
            new LapTimeRow(2024, 1, 8, "leclerc", 3, 99.500));

        var chart = LapChartBuilder.Build(rows);

        Assert.Equal(96.500, chart.SessionBestSeconds);
        Assert.Equal(3, chart.BestLaps.Length);
        Assert.Equal("norris", chart.BestLaps[0].DriverId);
        Assert.Equal(7, chart.BestLaps[0].Lap);
        Assert.Equal(0, chart.BestLaps[0].GapToBest);

        // Verstappen's best is lap 5, not the first lap the payload happened to list.
        Assert.Equal(5, chart.BestLaps[1].Lap);
        Assert.Equal(0.5, chart.BestLaps[1].GapToBest, 3);
        Assert.Equal(3.0, chart.BestLaps[2].GapToBest, 3);
    }

    [Fact]
    public void Build_UsesTheSeasonCodesWhenTheyAreKnownAndTheIdOtherwise()
    {
        var labels = new Dictionary<string, DriverLabel>(StringComparer.Ordinal)
        {
            ["max_verstappen"] = new("VER", "Verstappen"),
        };

        var chart = LapChartBuilder.Build(
            ImmutableArray.Create(new LapTimeRow(2024, 1, 1, "max_verstappen", 1, 97.0),
                                  new LapTimeRow(2024, 1, 1, "unknown_driver", 2, 98.0)),
            labels);

        Assert.Equal("VER", chart.Series[0].Label);
        Assert.Equal("UNK", chart.Series[1].Label);
    }

    [Fact]
    public void Build_ReportsAnEmptyChartRatherThanAPictureOfNothing()
    {
        var chart = LapChartBuilder.Build([]);

        Assert.True(chart.IsEmpty);
        Assert.Null(chart.SessionBestSeconds);
    }

    [Theory]
    [InlineData("1:37.284", 97.284)]
    [InlineData("0:59.999", 59.999)]
    [InlineData("12:34.567", 754.567)]
    [InlineData("24.599", 24.599)]
    [InlineData("1:14.773", 74.773)]
    [InlineData("bogus", null)]
    [InlineData("", null)]
    public void ParseSeconds_ReadsJolpicaLapTimes(string input, double? expected)
    {
        var actual = TimingText.ParseSeconds(input);

        Assert.Equal(expected is null, actual is null);

        if (expected is { } wanted)
        {
            Assert.Equal(wanted, actual!.Value, 3);
        }
    }

    [Fact]
    public async Task GetRaceLapsAsync_PagesByTimingRowUntilThePublishedTotalIsReached()
    {
        // Measured shape: a race is 1 129 rows, and limit=1000 still returns 100. Two stub pages stand in for that.
        var firstPage = Page(1, total: 150, rows: 100);
        var secondPage = Page(2, total: 150, rows: 50);
        var handler = new StubHttpHandler()
            .Enqueue(HttpStatusCode.OK, firstPage)
            .Enqueue(HttpStatusCode.OK, secondPage);

        var client = new JolpicaLapTimesClient(
            new HttpClient(handler),
            new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System));

        var progress = new List<(int Done, int Expected)>();
        var rows = UnionAssert.Success(
            await client.GetRaceLapsAsync(2024, 1, (done, expected) => progress.Add((done, expected)), CancellationToken.None));

        Assert.Equal(150, rows.Length);
        Assert.Equal([(1, 2), (2, 2)], progress);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Contains("offset=0", handler.Requests[0].ToString(), StringComparison.Ordinal);
        Assert.Contains("offset=100", handler.Requests[1].ToString(), StringComparison.Ordinal);
        Assert.Contains("limit=100", handler.Requests[1].ToString(), StringComparison.Ordinal);
    }

    private static string Page(int page, int total, int rows)
    {
        // Built from objects rather than braces: a hand-written 6 KB fixture is a bug waiting to happen.
        const int perLap = 20;
        var timings = new List<object>();

        for (var i = 0; i < rows; i++)
        {
            timings.Add(new { driverId = $"driver{i % perLap}", position = ((i % perLap) + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), time = "1:37.284" });
        }

        var laps = timings
            .Select((timing, index) => new { index, timing })
            .GroupBy(entry => (entry.index / perLap) + 1 + ((page - 1) * 100 / perLap))
            .Select(group => new { number = group.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), Timings = group.Select(entry => entry.timing).ToList() })
            .ToList();

        var payload = new
        {
            MRData = new
            {
                total = total.ToString(System.Globalization.CultureInfo.InvariantCulture),
                limit = "100",
                offset = ((page - 1) * 100).ToString(System.Globalization.CultureInfo.InvariantCulture),
                RaceTable = new { Races = new[] { new { round = "1", Laps = laps } } },
            },
        };

        return System.Text.Json.JsonSerializer.Serialize(payload);
    }
}
