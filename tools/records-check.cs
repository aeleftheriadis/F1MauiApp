#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
using System.Collections.Immutable;
using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

// Real-data check: podiums and fastest laps for one season, counted from the classifications the archive syncs.
var season = args.Length > 0 ? int.Parse(args[0]) : 2024;

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-records-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var client = new JolpicaSeasonResultsClient(http, gate);

var rows = await client.GetSeasonResultsAsync(season, CancellationToken.None);

if (rows is not ImmutableArray<RaceResultRow> classified)
{
    Console.WriteLine($"FAILED: {rows}");
    return 1;
}

var withFastestLap = classified.Count(static row => row.FastestLapRank is not null);
var records = RaceVaultService.ComputeRecords([], [], classified);

Console.WriteLine($"{season}: rows={classified.Length} with fastest-lap block={withFastestLap} " +
                  $"since={records.ClassifiedSince}");

Console.WriteLine("  most podiums:");
foreach (var record in records.PodiumRecords.Take(5))
{
    Console.WriteLine($"    {record.Driver,-20} {record.Poles,3}");
}

Console.WriteLine("  most fastest laps:");
foreach (var record in records.FastestLapRecords.Take(5))
{
    Console.WriteLine($"    {record.Driver,-20} {record.Poles,3}");
}

// 2024: the champion took 14 podiums. The fastest-lap block is absent on some rows (measured: 17 of 479, the
// non-classified entries), so a fastest-lap total is bounded by the rows that carry the block, not by the race count.
var ok = classified.Length > 400
         && withFastestLap > classified.Length * 0.9
         && records.PodiumRecords.Length is > 5 and < 15
         && records.PodiumRecords[0].Poles >= 10
         && records.FastestLapRecords.Length > 5;

Console.WriteLine(ok ? "OK: podiums and fastest laps counted from the rows that carry the block" : "MISMATCH");
return ok ? 0 : 1;
