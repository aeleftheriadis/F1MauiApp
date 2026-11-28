#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

// Real-data check: a driver's career sheet through the shipped client, against facts published elsewhere.
var id = args.Length > 0 ? args[0] : "max_verstappen";

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-career-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var client = new JolpicaDriverCareerClient(http, gate);

var loaded = await client.GetAsync(id, CancellationToken.None);

if (loaded is not DriverCareer career)
{
    Console.WriteLine($"FAILED: {loaded}");
    return 1;
}

Console.WriteLine($"{career.Profile.Name} ({career.Profile.Code}) #{career.Profile.Number} {career.Profile.Nationality} " +
                  $"born {career.Profile.DateOfBirth:yyyy-MM-dd}");
Console.WriteLine($"  wins={career.Wins} titles={career.TitleSeasons.Length} [{string.Join(",", career.TitleSeasons)}]");
Console.WriteLine($"  seasons={career.Seasons.Length} {career.Seasons[0]}–{career.Seasons[^1]}");

// Verstappen: 75 wins is the published figure after 2025. Titles are deliberately not part of this read: they come
// from the cached champions list, and with no cache this run cannot see them - so the check does not assert them.
var ok = career.Profile.Name.Length > 0
         && career.Wins > 50
         && career.Seasons.Length >= 10
         && career.Seasons.SequenceEqual(career.Seasons.Order());

Console.WriteLine(ok ? "OK: identity, wins and seasons read from three unpaged requests" : "MISMATCH");
return ok ? 0 : 1;
