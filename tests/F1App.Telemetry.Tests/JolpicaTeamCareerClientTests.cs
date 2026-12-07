using System.Net;
using F1App.Telemetry.Facts;

namespace F1App.Telemetry.Tests;

public sealed class JolpicaTeamCareerClientTests
{
    private const string Identity = """
        {"MRData":{"total":"1","ConstructorTable":{"Constructors":[{"constructorId":"test_team","name":"Test Team"}]}}}
        """;

    [Fact]
    public async Task GetAsync_ZeroPublishedWins_IsAValue()
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.OK, Identity)
            .Enqueue(HttpStatusCode.OK, """{"MRData":{"total":"0","RaceTable":{"Races":[]}}}""");

        var career = UnionAssert.Success(await Client(handler).GetAsync("test_team", CancellationToken.None));

        Assert.Equal(0, career.Wins);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "null", 502)]
    [InlineData(HttpStatusCode.OK, "{}", 502)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "{}", 503)]
    public async Task GetAsync_UnusableWinCountIsNotZeroWins(HttpStatusCode status, string body, int expected)
    {
        var handler = new StubHttpHandler().Enqueue(HttpStatusCode.OK, Identity).Enqueue(status, body);

        var result = await Client(handler).GetAsync("test_team", CancellationToken.None);

        Assert.Equal(expected, UnionAssert.Failure(result).StatusCode);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task GetAsync_EmptyIdentityList_IsUnpublished()
    {
        var handler = new StubHttpHandler()
            .Enqueue(HttpStatusCode.OK, """{"MRData":{"total":"0","ConstructorTable":{"Constructors":[]}}}""");

        var result = await Client(handler).GetAsync("test_team", CancellationToken.None);

        Assert.Equal("no constructor published for test_team", UnionAssert.Nothing(result).Reason);
        Assert.Single(handler.Requests);
    }

    private static JolpicaTeamCareerClient Client(StubHttpHandler handler) =>
        new(new HttpClient(handler), RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 2));
}
