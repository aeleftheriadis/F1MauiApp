using System.Net;
using F1App.Telemetry.Providers;
using Polly;

namespace F1App.Telemetry.Tests;

public sealed class OpenF1ClientRetryTests
{
    private static ResiliencePipeline<HttpResponseMessage> ZeroDelayRetry(int attempts) =>
        new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddRetry(new Polly.Retry.RetryStrategyOptions<HttpResponseMessage>
            {
                MaxRetryAttempts = attempts,
                Delay = TimeSpan.Zero,
                ShouldHandle = static args => ValueTask.FromResult(OpenF1Resilience.IsTransient(args.Outcome)),
            })
            .Build();

    [Fact]
    public async Task GetPositionsAsync_RetriesA500WithAFreshRequestEachAttempt()
    {
        var handler = new SequenceHandler(
            (HttpStatusCode.ServiceUnavailable, "{}"),
            (HttpStatusCode.ServiceUnavailable, "{}"),
            (HttpStatusCode.OK, "[]"));
        var client = new OpenF1Client(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 20),
            ZeroDelayRetry(2));

        var result = await client.GetPositionsAsync(1, CancellationToken.None);

        Assert.Equal(3, handler.Attempts);
        Assert.Empty(UnionAssert.Success(result));
    }

    [Fact]
    public async Task GetPositionsAsync_ReportsTheFinal500AfterRetries()
    {
        var handler = new SequenceHandler(
            (HttpStatusCode.ServiceUnavailable, "{}"),
            (HttpStatusCode.ServiceUnavailable, "{}"),
            (HttpStatusCode.ServiceUnavailable, "{}"));
        var client = new OpenF1Client(
            new HttpClient(handler),
            RequestGate.ForRequestsPerMinute(6000, TimeProvider.System, burst: 20),
            ZeroDelayRetry(2));

        var result = await client.GetPositionsAsync(1, CancellationToken.None);

        Assert.Equal(3, handler.Attempts);
        Assert.Equal(503, UnionAssert.Failure(result).StatusCode);
    }

    private sealed class SequenceHandler : HttpMessageHandler
    {
        private readonly Queue<(HttpStatusCode Status, string Body)> _replies;

        public SequenceHandler(params (HttpStatusCode Status, string Body)[] replies) => _replies = new(replies);

        public int Attempts { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Attempts++;
            var (status, body) = _replies.Count > 0 ? _replies.Dequeue() : (HttpStatusCode.OK, "[]");
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
