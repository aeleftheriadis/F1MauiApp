using System.Net;
using F1App.Features.Races;

internal static class PositionChartChecks
{
    public static async Task Pre2023ExplainsCoverageWithoutRequests()
    {
        await using var fixture = new Fixture();
        var detail = fixture.RaceDetail();
        detail.Select(2022, 1);
        detail.RaceDate = new DateOnly(2022, 3, 20);

        await detail.BuildPositionChartAsync(default);

        CheckUnavailable(detail, "position changes unavailable: OpenF1 position data begins in 2023");
        Check(fixture.Transport.Requests.Count == 0, "Pre-2023 positions contacted the provider");
    }

    public static Task RestrictedPositionsExplainLiveSession() =>
        CheckResponseAsync(HttpStatusCode.Unauthorized, "OpenF1 restricts anonymous access while a session is live");

    public static Task ThrottledPositionsShowRetryDelay() =>
        CheckResponseAsync(HttpStatusCode.TooManyRequests, "position changes unavailable: rate limited; retry in 60s");

    public static Task EmptyPositionsExplainMissingSamples() =>
        CheckResponseAsync(HttpStatusCode.OK, "position changes unavailable: no position samples");

    public static Task FailedPositionsReportProviderReason() =>
        CheckResponseAsync(HttpStatusCode.InternalServerError, "position changes unavailable: Internal Server Error");

    private static async Task CheckResponseAsync(HttpStatusCode status, string reason)
    {
        var transport = new PositionTransport();
        await using var fixture = new Fixture(transport);
        var detail = fixture.RaceDetail();
        detail.Select(2023, 1);
        detail.RaceDate = new DateOnly(2023, 3, 5);
        transport.FirstResponse.SetResult(status);

        await detail.BuildPositionChartAsync(default);

        CheckUnavailable(detail, reason);
    }

    private static void CheckUnavailable(RaceDetailViewModel detail, string reason)
    {
        Check(detail.PositionChartStatus.StartsWith(reason, StringComparison.Ordinal),
            $"Expected '{reason}', got '{detail.PositionChartStatus}'");
        Check(!detail.IsBuildingPositionChart && detail.CanBuildPositionChart && !detail.HasPositionChart
            && detail.PositionChart is null && detail.PositionChartLegend.Length == 0,
            $"Unavailable positions kept a chart, legend or busy state: '{detail.PositionChartStatus}'");
    }

    public static async Task SwitchingRaceCancelsPositionsAndIgnoresLateResponse()
    {
        var transport = new PositionTransport();
        await using var fixture = new Fixture(transport);
        var detail = fixture.RaceDetail();
        detail.Select(2023, 1);
        detail.RaceDate = new DateOnly(2023, 3, 5);
        var first = detail.BuildPositionChartAsync(default);
        var firstToken = await transport.FirstRequested.Task;
        Check(!firstToken.IsCancellationRequested && detail.IsBuildingPositionChart && !detail.CanBuildPositionChart,
            "First race did not enter the loading state");

        detail.Select(2023, 2);
        Check(firstToken.IsCancellationRequested, "Race switch did not cancel the first position request");
        CheckUnavailable(detail, "position changes not loaded");
        detail.RaceDate = new DateOnly(2023, 3, 19);
        var second = detail.BuildPositionChartAsync(default);
        await transport.SecondRequested.Task;

        transport.FirstResponse.SetResult(HttpStatusCode.Unauthorized);
        await first;
        Check(!second.IsCompleted && detail.IsBuildingPositionChart && !detail.CanBuildPositionChart
            && detail.PositionChartStatus == "position changes: reading OpenF1 positions"
            && detail.PositionChart is null && detail.PositionChartLegend.Length == 0,
            $"Late first race response disturbed the second load: '{detail.PositionChartStatus}'");

        transport.FinishSecond.SetResult();
        await second;
        Check(detail.HasPositionChart && detail.PositionChart?.Traces.Single().DriverNumber == 11
            && detail.PositionChartLegend.Contains("PER", StringComparison.Ordinal)
            && detail.PositionChartStatus.Contains("2 samples", StringComparison.Ordinal)
            && !detail.IsBuildingPositionChart && detail.CanBuildPositionChart,
            $"Second race did not settle with its own positions: '{detail.PositionChartStatus}'");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class PositionTransport : HttpMessageHandler
    {
        public TaskCompletionSource<CancellationToken> FirstRequested { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<HttpStatusCode> FirstResponse { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource SecondRequested { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource FinishSecond { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            switch (request.RequestUri!.PathAndQuery)
            {
                case "/v1/sessions?year=2023":
                    return Json("""
                        [{"session_key":1,"session_name":"Race","date_start":"2023-03-05T15:00:00Z"},
                         {"session_key":2,"session_name":"Race","date_start":"2023-03-19T17:00:00Z"}]
                        """);
                case "/v1/position?session_key=1":
                    FirstRequested.SetResult(cancellationToken);
                    // A provider can still return a refusal after the selection has cancelled its request.
                    return new HttpResponseMessage(await FirstResponse.Task) { Content = new StringContent("[]") };
                case "/v1/position?session_key=2":
                    SecondRequested.SetResult();
                    await FinishSecond.Task.WaitAsync(cancellationToken);
                    return Json("""
                        [{"driver_number":11,"position":2,"date":"2023-03-19T17:00:00Z"},
                         {"driver_number":11,"position":1,"date":"2023-03-19T17:01:00Z"}]
                        """);
                case "/v1/drivers?session_key=2":
                    return Json("""[{"driver_number":11,"name_acronym":"PER"}]""");
                default:
                    throw new InvalidOperationException($"Unexpected position request: {request.RequestUri}");
            }
        }

        private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body) };
    }
}
