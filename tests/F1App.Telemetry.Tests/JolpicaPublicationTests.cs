using System.Net;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

public sealed class JolpicaPublicationTests
{
    private const string EmptyRaces = """{"MRData":{"total":"0","RaceTable":{"Races":[]}}}""";

    [Fact]
    public async Task RaceDetail_EmptyClassification_DoesNotLoadQualifyingOrPitStops()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.OK, EmptyRaces);
        var client = new JolpicaRaceDetailClient(new HttpClient(handler), Gate());

        var result = await client.GetAsync(2026, 12, CancellationToken.None);

        Assert.Equal("no classification published for 2026 round 12", UnionAssert.Nothing(result).Reason);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task LapChart_EmptyLapTimes_DoesNotReadDriverLabels()
    {
        var handler = new StubHttpHandler().Map("/laps.json", HttpStatusCode.OK, EmptyRaces)
            .Map("/drivers.json", HttpStatusCode.OK, """{"MRData":{"DriverTable":{"Drivers":[]}}}""");
        var client = new JolpicaLapTimesClient(new HttpClient(handler), Gate());
        var service = new LapChartService(client, null, TimeProvider.System);

        var result = await service.GetAsync(2026, 12, null, null, CancellationToken.None);

        Assert.Equal("no lap times published for 2026 round 12", UnionAssert.Nothing(result).Reason);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task SeasonRetirements_EmptyClassification_DoesNotReportZeroRetirements()
    {
        using var http = new HttpClient(new StubHttpHandler().Enqueue(HttpStatusCode.OK, EmptyRaces));
        var service = new SeasonStatusService(new JolpicaSeasonResultsClient(http, Gate()), null, TimeProvider.System);

        var result = await service.GetAsync(2027, false, null, CancellationToken.None);

        Assert.Equal("no classifications published for 2027", UnionAssert.Nothing(result).Reason);
    }

    [Fact]
    public async Task Vault_MissingRaceList_IsNotAnEmptySeason()
    {
        using var http = new HttpClient(new StubHttpHandler().Enqueue(HttpStatusCode.OK, "null"));
        var client = new JolpicaRaceVaultClient(http, Gate());

        var result = await client.GetSeasonRacesAsync(2026, CancellationToken.None);

        Assert.Equal(502, UnionAssert.Failure(result).StatusCode);
    }

    private static RequestGate Gate() => RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 2);
}
