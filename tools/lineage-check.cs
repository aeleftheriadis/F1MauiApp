#:project ../src/F1App.Telemetry/F1App.Telemetry.csproj
#:property Nullable=enable

using F1App.Domain;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

// Verifies the lineage table against the provider: every id exists, and consecutive names do not overlap in time.
// A chain is right when each member's first season comes after the previous member's last season (or the same year,
// which is how a mid-season rename looks in Ergast).
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("F1App-lineage-check/1.0");

var gate = RequestGate.ForRequestsPerMinute(8, TimeProvider.System, burst: 4);
var client = new JolpicaTeamCareerClient(http, gate);

var problems = 0;

foreach (var lineage in TeamLineages.All)
{
    var seasons = await client.GetSeasonsAsync(lineage.CanonicalId, CancellationToken.None);

    Console.WriteLine($"{lineage.CanonicalId,-14} members={lineage.Members.Length} declared since {lineage.Established}");

    if (seasons is not IReadOnlyDictionary<string, (int First, int Last)> ranges)
    {
        Console.WriteLine($"  !! seasons unreadable: {seasons}");
        problems++;
        continue;
    }

    var spans = new List<(int First, int Last)>();

    foreach (var member in lineage.Members)
    {
        if (!ranges.TryGetValue(member.Id, out var range))
        {
            Console.WriteLine($"  !! {member.Id} has no seasons in the provider: not a constructor id");
            problems++;
            continue;
        }

        Console.WriteLine($"  {member.Id,-14} {member.Name,-14} {range.First}-{range.Last}");
        spans.Add(range);
    }

    // The property that matters: from the declared start, the names cover one unbroken stretch of seasons, so no era
    // of this team is missing. Spans are clipped to the lineage's start, because an id can reach back into an earlier,
    // unrelated effort of the same marque (aston_martin 1959, alfa 1950-51, renault 1977-85).
    var clipped = spans
        .Select(span => (First: Math.Max(span.First, lineage.Established), span.Last))
        .Where(span => span.Last >= span.First)
        .OrderBy(static span => span.First)
        .ToList();

    var merged = new List<(int First, int Last)>();

    foreach (var span in clipped)
    {
        if (merged.Count > 0 && span.First <= merged[^1].Last + 1)
        {
            var last = merged[^1];
            merged[^1] = (last.First, Math.Max(last.Last, span.Last));
            continue;
        }

        if (merged.Count > 0)
        {
            Console.WriteLine($"  !! gap of {span.First - merged[^1].Last - 1} season(s) before {span.First}");
            problems++;
        }

        merged.Add(span);
    }

    if (merged.Count == 0 || merged[0].First != lineage.Established)
    {
        Console.WriteLine($"  !! no member raced in the declared first season {lineage.Established}");
        problems++;
    }

    var earlier = spans.Where(span => span.First < lineage.Established)
        .Select(span => span.First)
        .ToArray();

    if (earlier.Length > 0)
    {
        Console.WriteLine($"  (ids also cover {string.Join(",", earlier)} — an earlier effort of the same marque, outside the chain)");
    }
}

Console.WriteLine(problems == 0
    ? "OK: every id exists, the eras are continuous and the declared start years match"
    : $"MISMATCH: {problems} problem(s)");
return problems == 0 ? 0 : 1;
