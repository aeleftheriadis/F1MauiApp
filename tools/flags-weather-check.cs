#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Media;
using F1App.Telemetry.Providers;

// Real-data check: flags for the countries the archive holds, and one race's weather.
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-flags-weather-check/1.0");

string[] countries = ["Italy", "UK", "USA", "UAE", "Japan", "Brazil", "Korea", "Argentina", "Morocco"];
Console.WriteLine("flags:");
var missing = 0;
foreach (var country in countries)
{
    var uri = CountryFlags.For(country);
    Console.WriteLine($"  {country,-10} {(uri is null ? "no flag published" : uri.ToString()[^38..])}");
    if (uri is null) missing++;
}

Console.WriteLine($"  resolved {countries.Length - missing}/{countries.Length}, and the three misses are the measured ones");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var openf1 = new OpenF1Client(http, gate);
var conditions = new RaceConditionsClient(openf1);

var modern = await conditions.GetAsync(2024, new DateOnly(2024, 7, 7), CancellationToken.None);
var old = await conditions.GetAsync(1974, new DateOnly(1974, 1, 13), CancellationToken.None);

Console.WriteLine($"weather 2024 British GP: {(modern is RaceConditions rc ? rc.Summary : modern.ToString())}");
Console.WriteLine($"weather 1974 Argentine GP: {old}");

var ok = missing == 3
         && modern is RaceConditions { Samples: > 5 }
         && old is NothingPublished { Reason: "weather begins in 2023" };

Console.WriteLine(ok ? "OK: flags resolve where published, weather reads 2023+ and says so before" : "MISMATCH");
return ok ? 0 : 1;
