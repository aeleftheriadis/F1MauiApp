using System.Net;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Tests;

public sealed class CircuitRecordTests
{
    [Fact]
    public async Task GetAsync_ReadsTheVenueIdentityIncludingCoordinates()
    {
        var handler = new StubHttpHandler()
            .Map("/circuits/silverstone.json", HttpStatusCode.OK, Circuit);

        var client = new JolpicaCircuitRecordClient(Calendar(handler), new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var record = UnionAssert.Success(await client.GetAsync("silverstone", CancellationToken.None));

        Assert.Equal("silverstone", record.Id);
        Assert.Equal("Silverstone Circuit", record.Name);
        Assert.Equal("Silverstone", record.Locality);
        Assert.Equal("UK", record.Country);
        Assert.Equal(52.0786, record.Latitude!.Value, 4);
        Assert.Equal(-1.01694, record.Longitude!.Value, 4);
    }

    [Fact]
    public async Task GetForRaceDateAsync_ResolvesTheCircuitFromTheCalendarRatherThanAnIdTheAppDoesNotHold()
    {
        var handler = new StubHttpHandler()
            .Map("/2024.json", HttpStatusCode.OK, Calendar2024)
            .Map("/circuits/silverstone.json", HttpStatusCode.OK, Circuit);

        var client = new JolpicaCircuitRecordClient(Calendar(handler), new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var record = UnionAssert.Success(
            await client.GetForRaceDateAsync(2024, new DateOnly(2024, 7, 7), CancellationToken.None));

        Assert.Equal("silverstone", record.Id);
    }

    [Fact]
    public async Task GetForRaceDateAsync_SaysSoWhenNoRaceFellOnThatDate()
    {
        var handler = new StubHttpHandler()
            .Map("/2024.json", HttpStatusCode.OK, Calendar2024);

        var client = new JolpicaCircuitRecordClient(Calendar(handler), new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

        var result = await client.GetForRaceDateAsync(2024, new DateOnly(2024, 7, 8), CancellationToken.None);

        Assert.Equal("no calendar entry matches that race date", UnionAssert.Nothing(result).Reason);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public void VenueCoordinates_KeepPublishedPrecisionAndRejectMissingOrInvalidValues()
    {
        var coordinates = VenueCoordinates.TryCreate(52.0786, -1.01694);

        Assert.NotNull(coordinates);
        Assert.Equal("52.0786, -1.01694", coordinates.Display);
        Assert.Equal("latitude 52.0786, longitude -1.01694", coordinates.Accessible);
        Assert.Equal("0, 0", VenueCoordinates.TryCreate(0, 0)!.Display);
        Assert.Null(VenueCoordinates.TryCreate(null, 1));
        Assert.Null(VenueCoordinates.TryCreate(1, null));
        Assert.Null(VenueCoordinates.TryCreate(91, 0));
        Assert.Null(VenueCoordinates.TryCreate(0, -181));
        Assert.Null(VenueCoordinates.TryCreate(double.NaN, 0));
        Assert.Null(VenueCoordinates.TryCreate(0, double.PositiveInfinity));
        Assert.Null(VenueCoordinates.FromRecord(new CircuitRecord("x", "X", "", "", null, 1)));
    }

    private static JolpicaClient Calendar(StubHttpHandler handler) =>
        new(new HttpClient(handler), RequestGate.ForRequestsPerMinute(600, TimeProvider.System));

    private const string Circuit = """
        {"MRData":{"total":"1","CircuitTable":{"circuits":[],"Circuits":[
          {"circuitId":"silverstone","url":"https://en.wikipedia.org/wiki/Silverstone_Circuit",
           "circuitName":"Silverstone Circuit",
           "Location":{"lat":"52.0786","long":"-1.01694","locality":"Silverstone","country":"UK"}}
        ]}}}
        """;

    private const string Calendar2024 = """
        {"MRData":{"total":"1","RaceTable":{"season":"2024","Races":[
          {"season":"2024","round":"12","raceName":"British Grand Prix",
           "Circuit":{"circuitId":"silverstone","circuitName":"Silverstone Circuit",
                      "Location":{"lat":"52.0786","long":"-1.01694","locality":"Silverstone","country":"UK"}},
           "date":"2024-07-07","time":"14:00:00Z"}
        ]}}}
        """;
}
