#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

// Real-data check for the lap chart: reads a full race from Jolpica through the shipped client and builder.
// 2024 round 1 measured 1 129 timing rows in twelve pages; this prints what the screen would draw.
var season = args.Length > 0 ? int.Parse(args[0]) : 2024;
var round = args.Length > 1 ? int.Parse(args[1]) : 1;

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-lapchart-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var client = new JolpicaLapTimesClient(http, gate);

// A real SQLite file, so the second read exercises the schema, the JSON body and the TTL.
// Pass a path to reuse a database between runs; SQLite keeps the handle pooled, so the file is left behind.
var database = args.Length > 2 ? args[2] : Path.Combine(Path.GetTempPath(), $"f1app-lapchart-{Guid.NewGuid():N}.db");
var cache = new SqliteFactsCache(database);
var service = new LapChartService(client, cache, TimeProvider.System);

var pages = 0;
var firstClock = System.Diagnostics.Stopwatch.StartNew();
var firstCached = true;
var first = await service.GetAsync(season, round, (done, expected) => { pages = expected; }, cached => firstCached = cached, CancellationToken.None);
firstClock.Stop();

if (first is not LapChartData chart)
{
    Console.WriteLine($"FAILED: {first}");
    return 1;
}

Console.WriteLine($"cold read: {firstClock.Elapsed.TotalSeconds:F1}s pages={pages} fromCache={firstCached}");

var secondClock = System.Diagnostics.Stopwatch.StartNew();
var secondCached = false;
var second = await service.GetAsync(season, round, null, cached => secondCached = cached, CancellationToken.None);
secondClock.Stop();

Console.WriteLine($"warm read: {secondClock.Elapsed.TotalSeconds:F2}s fromCache={secondCached}");

// LapSeries holds an ImmutableArray, whose Equals compares array identity, so records are compared by content.
var same = second is LapChartData warm
           && warm.LapCount == chart.LapCount
           && warm.Series.Length == chart.Series.Length
           && warm.Series.Zip(chart.Series).All(pair =>
               pair.First.Label == pair.Second.Label
               && pair.First.Positions.SequenceEqual(pair.Second.Positions));

if (!same)
{
    Console.WriteLine("MISMATCH: the cached chart differs from the one just built");
    return 1;
}


Console.WriteLine($"laps={chart.LapCount} series={chart.Series.Length} bestLaps={chart.BestLaps.Length} " +
                  $"sessionBest={chart.SessionBestSeconds:F3}");

foreach (var best in chart.BestLaps.Take(5))
{
    Console.WriteLine($"  {best.Name,-12} lap {best.Lap,2}  {best.Seconds:F3}  +{best.GapToBest:F3}");
}

var leader = chart.Series[0];
Console.WriteLine($"series[0]={leader.Label} first three laps={string.Join(',', leader.Positions.Take(3))}");

var gaps = chart.Series.Sum(series => series.Positions.Count(static p => p is null));
Console.WriteLine($"missing positions across all series: {gaps} (retirements, pit-lane laps)");

// A chart with no holes would be suspicious for a race with retirements; a chart all holes would be broken.
return chart.IsEmpty ? 1 : 0;
