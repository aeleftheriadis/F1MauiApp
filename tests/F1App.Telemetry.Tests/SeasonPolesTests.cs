using System.Collections.Immutable;
using System.Net;
using F1App.Domain;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

/// <summary>
/// Poles come from a paginated endpoint that publishes only from 1994, and from a position field that is a string.
/// Both are pinned here, because either mistake produces a plausible-looking record that is simply wrong.
/// </summary>
/// <remarks>
/// Measured 2026-11-28: seasons 1991-1993 answer with zero rows, 1994 onwards with qualifying, and a season is 479
/// rows over five pages because <c>?limit=1000</c> is ignored.
/// </remarks>
public sealed class SeasonPolesTests
{
    [Fact]
    public async Task GetSeasonPolesAsync_WalksEveryPageAndKeepsOnlyPositionOne()
    {
        var handler = new PagingHandler();
        var client = new JolpicaSeasonPolesClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10));

        var poles = UnionAssert.Success(await client.GetSeasonPolesAsync(2024, CancellationToken.None));

        Assert.Equal(2, handler.PagesFetched);
        Assert.Equal(2, poles.Length);
        Assert.Equal("Max Verstappen", poles[0].Driver);
        Assert.Equal(1, poles[0].Round);
        Assert.Equal("Lando Norris", poles[1].Driver);
        Assert.Equal(2, poles[1].Round);
    }

    [Fact]
    public async Task GetSeasonPolesAsync_SeasonWithoutQualifying_IsAnAbsenceNotAFailure()
    {
        var handler = new FixedHandler("""{"MRData":{"limit":"100","offset":"0","total":"0","RaceTable":{"Races":[]}}}""");
        var client = new JolpicaSeasonPolesClient(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 10));

        var poles = UnionAssert.Success(await client.GetSeasonPolesAsync(1992, CancellationToken.None));

        Assert.Empty(poles);
    }

    [Fact]
    public void ComputeRecords_PolesBecomeARankedTableLabelledWithItsEra()
    {
        var races = new[]
        {
            Race(2024, 1, "Max Verstappen"),
            Race(2024, 2, "Max Verstappen"),
        }.ToImmutableArray();

        var records = RaceVaultService.ComputeRecords(
            races,
            [(2024, 1, "Max Verstappen"), (2024, 2, "Lando Norris"), (2023, 5, "Max Verstappen")]);

        Assert.Equal(RaceVaultService.FirstPoleSeason, records.PolesSince);
        Assert.Equal(1994, records.PolesSince);
        Assert.Equal("Max Verstappen", records.PoleRecords[0].Driver);
        Assert.Equal(2, records.PoleRecords[0].Poles);
        Assert.Equal(2023, records.PoleRecords[0].FirstSeason);
        Assert.Equal(2024, records.PoleRecords[0].LastSeason);
    }

    [Fact]
    public void ComputeRecords_NoPolesSynced_ShowsNoTableRatherThanZeros()
    {
        var records = RaceVaultService.ComputeRecords([Race(2024, 1, "Max Verstappen")], []);

        Assert.Empty(records.PoleRecords);
    }

    private static ArchivedRace Race(int season, int round, string winner) =>
        new(season, round, "Grand Prix", "circuit", "Circuit", "Country", new DateOnly(season, 3, 1), winner, "Team", 57, "1:30:00.000");

    /// <summary>Two pages of qualifying, of which only position 1 of each round is a pole.</summary>
    private sealed class PagingHandler : HttpMessageHandler
    {
        public int PagesFetched { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            PagesFetched++;
            var offset = request.RequestUri!.Query.Contains("offset=100", StringComparison.Ordinal) ? 100 : 0;

            var body = offset == 0
                ? """
                  {"MRData":{"limit":"100","offset":"0","total":"6","RaceTable":{"Races":[
                    {"round":"1","QualifyingResults":[
                      {"position":"1","Driver":{"givenName":"Max","familyName":"Verstappen"}},
                      {"position":"2","Driver":{"givenName":"Lando","familyName":"Norris"}},
                      {"position":"3","Driver":{"givenName":"Charles","familyName":"Leclerc"}}]}]}}}
                  """
                : """
                  {"MRData":{"limit":"100","offset":"100","total":"6","RaceTable":{"Races":[
                    {"round":"2","QualifyingResults":[
                      {"position":"1","Driver":{"givenName":"Lando","familyName":"Norris"}},
                      {"position":"2","Driver":{"givenName":"Max","familyName":"Verstappen"}},
                      {"position":"3","Driver":{"givenName":"Oscar","familyName":"Piastri"}}]}]}}}
                  """;

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }
    }

    private sealed class FixedHandler(string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
    }
}
