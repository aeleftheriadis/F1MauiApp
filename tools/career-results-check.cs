#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

// Real-data check: a career table read page by page, then again from the cache.
var id = args.Length > 0 ? args[0] : "max_verstappen";

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-career-results-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var client = new JolpicaDriverCareerClient(http, gate);
var database = Path.Combine(Path.GetTempPath(), $"f1app-career-check-{Guid.NewGuid():N}.db");
var service = new DriverResultsService(client, new SqliteFactsCache(database), TimeProvider.System);

var coldClock = System.Diagnostics.Stopwatch.StartNew();
var pages = 0;
var coldCached = true;
var cold = await service.GetAsync(id, (done, expected) => pages = expected, cached => coldCached = cached, CancellationToken.None);
coldClock.Stop();

if (cold is not System.Collections.Immutable.ImmutableArray<CareerResultRow> rows)
{
    Console.WriteLine($"FAILED: {cold}");
    return 1;
}

var warmClock = System.Diagnostics.Stopwatch.StartNew();
var warmCached = false;
var warm = await service.GetAsync(id, null, cached => warmCached = cached, CancellationToken.None);
warmClock.Stop();

Console.WriteLine($"{id}: cold {coldClock.Elapsed.TotalSeconds:F1}s ({pages} pages, cached={coldCached}), " +
                  $"warm {warmClock.Elapsed.TotalSeconds:F2}s (cached={warmCached})");
Console.WriteLine($"  rows={rows.Length} seasons={rows.Min(static r => r.Season)}-{rows.Max(static r => r.Season)}");

foreach (var row in rows.Take(3))
{
    Console.WriteLine($"    {row.Season} R{row.Round,-2} {row.RaceName,-22} {row.PositionText,3} {row.Constructor}");
}

var ok = warmCached
         && warmClock.Elapsed.TotalSeconds < 2
         && rows.Length > 100
         && rows.All(static row => row.Season >= 1950)
         && rows.All(static row => row.RaceName.Length > 0);

Console.WriteLine(ok ? "OK: every row carries its season and race, and the second read is local" : "MISMATCH");
return ok ? 0 : 1;
