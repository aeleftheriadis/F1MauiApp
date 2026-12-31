using System.Net;
using F1App.Features.Facts;
using F1App.Telemetry;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

internal static class CircuitVenueChecks
{
    public static async Task VenueExposesMapOnlyWithPublishedCoordinates()
    {
        using var http = new HttpClient(new CircuitTransport());
        var gate = RequestGate.ForRequestsPerMinute(600, TimeProvider.System, burst: 20);
        var calendar = new JolpicaClient(http, gate);
        var vm = new CircuitRecordViewModel(
            new JolpicaCircuitRecordClient(calendar, http, gate),
            new JolpicaCircuitWinners(http, gate, calendar, null, TimeProvider.System));

        vm.Select(2026, new DateOnly(2026, 5, 3), "Miami");
        Check(!vm.HasCoordinates && vm.CoordinatesText.Length == 0 && vm.MapActionDescription.Length == 0,
            "Map affordance was offered before coordinates loaded");

        await vm.LoadAsync(default);

        Check(vm.HasCoordinates && vm.Coordinates is not null, "Published coordinates did not expose the map entry");
        Check(vm.Coordinates!.Display == "52.0786, -1.01694", $"Coordinates rounded: {vm.Coordinates.Display}");
        Check(vm.CoordinatesText == "52.0786, -1.01694", "Coordinate text lost precision");
        Check(vm.MapActionDescription.Contains("Miami International Autodrome", StringComparison.Ordinal)
            && vm.MapActionDescription.Contains("latitude 52.0786, longitude -1.01694", StringComparison.Ordinal),
            $"Map action description is incomplete: '{vm.MapActionDescription}'");
        Check(vm.Facts.Any(fact => fact.Label == "coordinates" && fact.Value == "52.0786, -1.01694"),
            "Venue fact row did not show exact coordinates");
        Check(!vm.Facts.Any(fact => fact.Label.Equals("first raced", StringComparison.OrdinalIgnoreCase)),
            "Venue facts claim a first-race year even though the provider only supplied a selected race date");

        vm.Select(2026, new DateOnly(2026, 5, 3), "Next venue");
        Check(!vm.HasCoordinates && vm.CoordinatesText.Length == 0,
            "Selecting a new venue kept stale coordinates");
    }

    public static Task MapViewModelReportsLoadingReadyFailureAndMissingStates()
    {
        var vm = new CircuitLocationMapViewModel();
        Check(!vm.HasLocation && vm.Status == "no venue selected", "New map view model should have no venue");

        vm.Select("Miami Circuit", "Miami · USA", VenueCoordinates.TryCreate(52.0786, -1.01694));
        Check(vm.HasLocation && vm.IsBusy && vm.Status.Contains("loading", StringComparison.Ordinal)
            && vm.LatitudeText == "52.0786" && vm.LongitudeText == "-1.01694"
            && vm.MapAccessibleDescription == "Interactive map centred on Miami Circuit at latitude 52.0786, longitude -1.01694",
            $"Map did not enter the loading state with exact coordinates: '{vm.Status}'");

        vm.TileLayerSettled();
        Check(!vm.IsBusy && vm.Status.Contains("OpenStreetMap", StringComparison.Ordinal),
            $"Map ready state is wrong: '{vm.Status}'");

        vm.TileLayerFailed("timeout");
        Check(!vm.IsBusy && vm.Status.Contains("unavailable", StringComparison.Ordinal)
            && vm.Status.Contains("timeout", StringComparison.Ordinal)
            && vm.CoordinatesText == "52.0786, -1.01694",
            $"Tile failure state lost coordinates or reason: '{vm.Status}'");

        vm.Select("No Coordinates", "", null);
        Check(!vm.HasLocation && !vm.IsBusy && vm.Status == "map unavailable: coordinates not published"
            && vm.LatitudeText == "—", $"Missing-coordinate state is wrong: '{vm.Status}'");
        return Task.CompletedTask;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}

internal sealed class CircuitTransport : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        if (path.EndsWith("/2026.json", StringComparison.Ordinal))
        {
            return Task.FromResult(Json("""
                {"MRData":{"total":"1","RaceTable":{"season":"2026","Races":[
                  {"season":"2026","round":"6","raceName":"Miami Grand Prix",
                   "Circuit":{"circuitId":"miami","circuitName":"Miami International Autodrome",
                              "Location":{"lat":"25.7617","long":"-80.1918","locality":"Miami","country":"USA"}},
                   "date":"2026-05-03","time":"20:00:00Z"}
                ]}}}
                """));
        }

        if (path.EndsWith("/circuits/miami.json", StringComparison.Ordinal))
        {
            return Task.FromResult(Json("""
                {"MRData":{"total":"1","CircuitTable":{"circuits":[],"Circuits":[
                  {"circuitId":"miami","url":"https://en.wikipedia.org/wiki/Miami_International_Autodrome",
                   "circuitName":"Miami International Autodrome",
                   "Location":{"lat":"52.0786","long":"-1.01694","locality":"Miami","country":"USA"}}
                ]}}}
                """));
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static HttpResponseMessage Json(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body) };
}
