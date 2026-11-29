#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

// Real-data check: resolve a venue by race date, then read its identity and its winners.
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-circuit-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var calendar = new JolpicaClient(http, gate);
var records = new JolpicaCircuitRecordClient(calendar, http, gate);
var winners = new JolpicaCircuitWinners(http, gate, calendar, cache: null, timeProvider: TimeProvider.System);

var record = await records.GetForRaceDateAsync(2024, new DateOnly(2024, 7, 7), CancellationToken.None);

if (record is not CircuitRecord circuit)
{
    Console.WriteLine($"FAILED: {record}");
    return 1;
}

Console.WriteLine($"{circuit.Name} ({circuit.Id})");
Console.WriteLine($"  {circuit.Locality}, {circuit.Country}  {circuit.Latitude:F4},{circuit.Longitude:F4}");

var history = await winners.GetAsync(circuit.Id, circuit.Name, CancellationToken.None);

if (history is not CircuitWinners winnersHere)
{
    Console.WriteLine($"FAILED: {history}");
    return 1;
}

Console.WriteLine($"  {winnersHere.Races} races · {winnersHere.Winners.Length} winning drivers");
foreach (var winner in winnersHere.Winners.Take(3))
{
    Console.WriteLine($"    {winner.DriverName,-18} {winner.Wins,2} wins, last {winner.LastSeason}");
}

var ok = circuit.Id == "silverstone"
         && circuit.Latitude is > 51 and < 53
         && winnersHere.Winners.Length > 5;

Console.WriteLine(ok ? "OK: resolved by date, identity and winners both read" : "MISMATCH");
return ok ? 0 : 1;
