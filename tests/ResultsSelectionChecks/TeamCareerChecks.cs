using System.Net;
using F1App.Features.Facts;
using F1App.Telemetry;
using F1App.Telemetry.Facts;

internal static class TeamCareerChecks
{
    public static async Task TeamWithoutEstablishedYearDoesNotDisplayZero()
    {
        using var http = new HttpClient(new TeamTransport("mclaren", "McLaren", "British"));
        var vm = await LoadAsync(http, "mclaren", "McLaren");

        Check(vm.Headline == "McLaren" && vm.Subhead == "British",
            $"Expected nationality without an unknown year, got '{vm.Subhead}'");
        Check(!vm.Facts.Any(fact => fact.Label == "since"), "Unknown year was shown as a career fact");
        Check(vm.Facts.Any(fact => fact.Label == "grands prix won" && fact.Value == "2"),
            "Published wins were lost when the year was unavailable");
    }

    public static async Task TeamWithEstablishedYearKeepsTheCuratedYear()
    {
        using var http = new HttpClient(new TeamTransport("mercedes", "Mercedes", "German"));
        var vm = await LoadAsync(http, "mercedes", "Mercedes");

        Check(vm.Subhead == "German · records since 1970", $"Curated lineage summary changed: '{vm.Subhead}'");
        Check(vm.Facts.Any(fact => fact is { Label: "since", Value: "1970", AccessibleText: "since: 1970" }),
            "Curated year was missing from the visible or accessible record");
    }

    private static async Task<TeamCareerViewModel> LoadAsync(HttpClient http, string id, string name)
    {
        var client = new JolpicaTeamCareerClient(http, RequestGate.ForRequestsPerMinute(600, TimeProvider.System, burst: 10));
        var vm = new TeamCareerViewModel(client, null, TimeProvider.System);
        vm.Select(id, name);
        await vm.LoadAsync(CancellationToken.None);
        return vm;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class TeamTransport(string id, string name, string nationality) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var body = path switch
            {
                _ when path.EndsWith($"/constructors/{id}.json", StringComparison.Ordinal) => $$$$"""
                    {"MRData":{"total":"1","ConstructorTable":{"Constructors":[{"constructorId":"{{{{id}}}}","name":"{{{{name}}}}","nationality":"{{{{nationality}}}}"}]}}}
                    """,
                _ when path.EndsWith("/results/1.json", StringComparison.Ordinal) => """
                    {"MRData":{"total":"2","RaceTable":{"Races":[]}}}
                    """,
                _ => throw new InvalidOperationException($"Unexpected team career request: {path}"),
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }
}
