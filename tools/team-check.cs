#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

// Real-data check: a team's record summed over every name in its lineage.
var id = args.Length > 0 ? args[0] : "aston_martin";

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-team-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var client = new JolpicaTeamCareerClient(http, gate);

var loaded = await client.GetAsync(id, CancellationToken.None);

if (loaded is not TeamCareer career)
{
    Console.WriteLine($"FAILED: {loaded}");
    return 1;
}

Console.WriteLine($"{career.Name} ({career.Nationality}) since {career.Lineage.Established}");
Console.WriteLine($"  raced as: {string.Join(" -> ", career.Lineage.Members.Select(static m => m.Name))}");
Console.WriteLine($"  wins across those names: {career.Wins}");

var ok = career.Lineage.Members.Length > 1
         && career.Wins > 0
         && career.Lineage.Members.Any(m => m.Id == id);

Console.WriteLine(ok ? "OK: identity read, wins summed across the lineage" : "MISMATCH");
return ok ? 0 : 1;
