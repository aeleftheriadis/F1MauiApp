#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using System.Collections.Immutable;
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

var pages = 0;
var laps = await client.GetRaceLapsAsync(
    season,
    round,
    (done, expected) => { pages = expected; Console.WriteLine($"  page {done}/{expected}"); },
    CancellationToken.None);

if (laps is not ImmutableArray<LapTimeRow> rows)
{
    Console.WriteLine($"FAILED: {laps}");
    return 1;
}

Console.WriteLine($"rows={rows.Length} pages={pages}");

var labels = await client.GetDriverLabelsAsync(season, CancellationToken.None);

var map = labels is ImmutableDictionary<string, DriverLabel> known
    ? known
    : ImmutableDictionary<string, DriverLabel>.Empty;

var chart = LapChartBuilder.Build(rows, map);

Console.WriteLine($"laps={chart.LapCount} series={chart.Series.Length} bestLaps={chart.BestLaps.Length} " +
                  $"sessionBest={chart.SessionBestSeconds:F3}");

foreach (var best in chart.BestLaps.Take(5))
{
    var name = map.TryGetValue(best.DriverId, out var label) ? label.Code : best.DriverId;
    Console.WriteLine($"  {name,-4} lap {best.Lap,2}  {best.Seconds:F3}  +{best.GapToBest:F3}");
}

var leader = chart.Series[0];
Console.WriteLine($"series[0]={leader.Label} first three laps={string.Join(',', leader.Positions.Take(3))}");

var gaps = chart.Series.Sum(series => series.Positions.Count(static p => p is null));
Console.WriteLine($"missing positions across all series: {gaps} (retirements, pit-lane laps)");

// A chart with no holes would be suspicious for a race with retirements; a chart all holes would be broken.
return chart.IsEmpty ? 1 : 0;
