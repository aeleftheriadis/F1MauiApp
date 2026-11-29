#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

// Real-data check: the 2024 tables and the archive's status history, through the shipped client.
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-standings-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var client = new JolpicaStandingsClient(http, gate);

var standings = await client.GetSeasonStandingsAsync(2024, CancellationToken.None);

if (standings is not SeasonStandings tables)
{
    Console.WriteLine($"standings FAILED: {standings}");
    return 1;
}

Console.WriteLine($"2024: {tables.Drivers.Length} drivers, {tables.Constructors.Length} teams");

foreach (var row in tables.Drivers.Take(3))
{
    Console.WriteLine($"  {row.Position,2}. {row.Name,-18} {row.Detail,-14} {row.Points,6:0.#} pts  {row.Wins} wins");
}

foreach (var row in tables.Constructors.Take(2))
{
    Console.WriteLine($"  team {row.Position}: {row.Name,-14} {row.Points,6:0.#} pts  {row.Wins} wins");
}

// Per-season retirements, through the cached season-results path: first call reads, second must not.
var database = Path.Combine(Path.GetTempPath(), $"f1app-standings-{Guid.NewGuid():N}.db");
var resultsClient = new JolpicaSeasonResultsClient(http, gate);
var statuses = new SeasonStatusService(resultsClient, new SqliteFactsCache(database), TimeProvider.System);

var coldClock = System.Diagnostics.Stopwatch.StartNew();
var coldCached = true;
var cold = await statuses.GetAsync(2024, force: false, cached => coldCached = cached, CancellationToken.None);
coldClock.Stop();

var warmClock = System.Diagnostics.Stopwatch.StartNew();
var warmCached = false;
var warm = await statuses.GetAsync(2024, force: false, cached => warmCached = cached, CancellationToken.None);
warmClock.Stop();

if (cold is not StatusFacts history || warm is not StatusFacts again)
{
    Console.WriteLine($"status FAILED: {cold}");
    return 1;
}

Console.WriteLine($"2024 statuses: cold {coldClock.Elapsed.TotalSeconds:F1}s (cached={coldCached}), " +
                  $"warm {warmClock.Elapsed.TotalSeconds:F2}s (cached={warmCached})");
Console.WriteLine($"  total={history.Total} finishes={history.Finishes} retirements={history.Retirements} " +
                  $"statuses={history.ByStatus.Length}");

foreach (var cause in history.ByStatus.Where(static row => !row.IsFinish).Take(4))
{
    Console.WriteLine($"  {cause.Count,4}  {cause.Status}");
}

// 2024's title was Verstappen on 437 points; the archive's first status row is "Finished", measured 2026-11-28.
var ok = warmCached
         && warmClock.Elapsed.TotalSeconds < 2
         && again.Total == history.Total
         && tables.Drivers.Length > 0
         && tables.Drivers[0].Name.Contains("Verstappen", StringComparison.Ordinal)
         && Math.Abs(tables.Drivers[0].Points - 437) < 0.01
         && tables.Constructors.Length > 0
         && history.Finishes > history.Retirements
         && history.ByStatus.Length > 3
         && history.Total == history.Finishes + history.Retirements;

Console.WriteLine(ok ? "OK: matches the published 2024 title and the archive split" : "MISMATCH");
return ok ? 0 : 1;
