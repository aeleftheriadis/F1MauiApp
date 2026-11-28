#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

// Real-data check: one race's pit-stop board through the shipped client, including the stops over a minute.
var season = args.Length > 0 ? int.Parse(args[0]) : 2024;
var round = args.Length > 1 ? int.Parse(args[1]) : 1;

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-pitboard-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var client = new JolpicaRaceDetailClient(http, gate);

var detail = await client.GetAsync(season, round, CancellationToken.None);

if (detail is not RaceDetail race)
{
    Console.WriteLine($"FAILED: {detail}");
    return 1;
}

var board = PitStopBoard.Order(race.PitStops, out var fastest);
var measured = board.Count(static row => row.DurationSeconds is not null);
var oddShape = board.Where(static row => row.DurationSeconds is > 60).ToArray();

Console.WriteLine($"{race.Season} R{race.Round} {race.RaceName}: stops={board.Length} measured={measured} quickest={fastest:F3}");

foreach (var row in board.Take(4))
{
    Console.WriteLine($"  {row.DurationSeconds,7:F3}s  {row.DriverName,-20} lap {row.Lap} stop {row.StopNumber}");
}

if (oddShape.Length > 0)
{
    Console.WriteLine($"  stops over a minute (m:ss.mmm in the payload): {oddShape.Length}, e.g. " +
                      $"{oddShape[0].DriverName} {oddShape[0].DurationSeconds:F3}s");
}

// The point of this check: a stop over a minute must be a duration, not a missing value, and names must be names.
var ok = board.Length > 0
         && measured == board.Length
         && fastest is > 5 and < 90
         && board.All(static row => !row.DriverName.Contains('_', StringComparison.Ordinal));

Console.WriteLine(ok ? "OK: every stop measured, names resolved, quickest plausible" : "MISMATCH");
return ok ? 0 : 1;
