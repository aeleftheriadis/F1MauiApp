using System.Net;
using F1App.Features.Results;
using F1App.Services;
using F1App.Telemetry;
using F1App.Telemetry.Circuits;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;
using F1App.Telemetry.Replay;
using F1App.Telemetry.Timing;
using F1App.Telemetry.Weekend;
using Microsoft.Extensions.Logging.Abstractions;

var checks = new Func<Task>[]
{
    ResultsSelectionLoadDoesNotShowPreviousClassification,
    ResultsReplacementIgnoresLateCompletion,
    ResultsCancellationIgnoresLateCompletion,
    ResultsReloadKeepsSameClassificationAndReportsRefusal,
};
var failures = 0;
foreach (var check in checks)
{
    try
    {
        await check().WaitAsync(TimeSpan.FromSeconds(10));
        Console.WriteLine($"PASS {check.Method.Name}");
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"FAIL {check.Method.Name}: {exception}");
        failures++;
    }
}

return failures;

static async Task ResultsSelectionLoadDoesNotShowPreviousClassification()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var barrier = fixture.Transport.HoldLaps(2);
    var pending = fixture.ViewModel.SelectSessionAsync(1, default);
    await barrier.Entered.Task;
    Check(fixture.ViewModel.Rows.Count == 0 && fixture.ViewModel.IsBusy, "A was shown while B loaded");
    barrier.Response.SetResult(HttpStatusCode.OK);
    await pending;
    Check(fixture.ViewModel.Rows.Single().Code == "BBB", "B did not replace A");
}

static async Task ResultsReplacementIgnoresLateCompletion()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var b = fixture.Transport.HoldLaps(2);
    var pendingB = fixture.ViewModel.SelectSessionAsync(1, default);
    await b.Entered.Task;
    var c = fixture.Transport.HoldLaps(3);
    var pendingC = fixture.ViewModel.SelectSessionAsync(2, default);
    await c.Entered.Task;
    var cStatus = fixture.ViewModel.Status;
    b.Response.SetResult(HttpStatusCode.Forbidden);
    await pendingB;
    Check(fixture.ViewModel.IsBusy && fixture.ViewModel.Status == cStatus && fixture.ViewModel.Rows.Count == 0,
        "late B replaced C's loading state");
    c.Response.SetResult(HttpStatusCode.OK);
    await pendingC;
    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.Single().Code == "CCC", "C did not settle");
}

static async Task ResultsCancellationIgnoresLateCompletion()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    using var cancellation = new CancellationTokenSource();
    var b = fixture.Transport.HoldLaps(2);
    var pending = fixture.ViewModel.SelectSessionAsync(1, cancellation.Token);
    await b.Entered.Task;
    cancellation.Cancel();
    b.Response.SetResult(HttpStatusCode.Forbidden);
    await pending;
    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.Count == 0
        && fixture.ViewModel.Status.Contains("cancel", StringComparison.OrdinalIgnoreCase),
        $"late B published '{fixture.ViewModel.Status}' after cancellation");

    using var back = new CancellationTokenSource();
    var held = fixture.Transport.HoldLaps(2);
    var abandoned = fixture.ViewModel.SelectSessionAsync(1, back.Token);
    await held.Entered.Task;
    back.Cancel();
    await abandoned.WaitAsync(TimeSpan.FromSeconds(2));
    Check(!fixture.ViewModel.IsBusy, "cancelled B stayed busy waiting for transport");
    await fixture.ViewModel.SelectSessionAsync(2, default);
    var current = fixture.ViewModel.Status;
    held.Response.SetResult(HttpStatusCode.Forbidden);
    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Status == current && fixture.ViewModel.Rows.Single().Code == "CCC",
        "cancelled B replaced C");
}

static async Task ResultsReloadKeepsSameClassificationAndReportsRefusal()
{
    await using var fixture = new Fixture();
    await fixture.LoadAAsync();
    var row = fixture.ViewModel.Rows.Single();
    var status = fixture.ViewModel.Status;
    var index = await fixture.ViewModel.EnsureScheduleAsync(refresh: true, default);
    Check(index == 0, "Reload changed the default session");
    var a = fixture.Transport.HoldLaps(1);
    var pending = fixture.ViewModel.SelectSessionAsync(index, default);
    await a.Entered.Task;
    Check(fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.SingleOrDefault() == row
        && fixture.ViewModel.Status.Contains(status, StringComparison.Ordinal), "A lost its classification or metadata while refreshing");
    a.Response.SetResult(HttpStatusCode.Forbidden);
    await pending;
    Check(!fixture.ViewModel.IsBusy && fixture.ViewModel.Rows.Single() == row
        && fixture.ViewModel.Status.Contains(status, StringComparison.Ordinal)
        && fixture.ViewModel.Status.Contains("403", StringComparison.Ordinal), "A did not keep its classification and metadata alongside the refusal");
}

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

sealed class Fixture : IAsyncDisposable
{
    private readonly HttpClient _http;
    private readonly RaceVaultService _vault;
    private readonly SessionRunner _runner;

    public Fixture()
    {
        _http = new HttpClient(Transport);
        var time = new FixtureClock();
        var gate = new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System, burst: 50);
        var client = new OpenF1Client(_http, gate);
        var composer = new TimetableComposer(new OpenF1WeekendLoader(client, time), new BlacktopClient(_http, gate, null), time);
        _vault = new RaceVaultService(new JolpicaRaceVaultClient(_http, gate), null, time, NullLogger<RaceVaultService>.Instance);
        _runner = new SessionRunner(new OpenF1ReplayLoader(client, new OpenF1TrackOutlineLoader(client)),
            new DefaultSessionResolver(composer, new OpenF1CircuitCatalogue(client), time), new TelemetrySnapshotStore(), time,
            new SystemClock(), NullLogger<SessionRunner>.Instance);
        var selection = new RaceSelectionService(_vault, composer, _runner, time);
        ViewModel = new ResultsViewModel(selection, new OpenF1SessionTimingLoader(client), _runner, client, time);
    }

    public ResultsViewModel ViewModel { get; }
    public ResultsTransport Transport { get; } = new();

    public async Task LoadAAsync()
    {
        await ViewModel.EnsureScheduleAsync(refresh: false, default);
        await ViewModel.SelectSessionAsync(0, default);
        if (ViewModel.Rows.Single().Code != "AAA" || ViewModel.IsBusy)
        {
            throw new InvalidOperationException("failed to seed A");
        }
    }

    public async ValueTask DisposeAsync()
    {
        Transport.ReleaseAll();
        await _runner.DisposeAsync();
        _vault.Dispose();
        _http.Dispose();
    }

    private sealed class FixtureClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 5, 3, 10, 0, 0, TimeSpan.Zero);
    }
}

sealed class ResultsTransport : HttpMessageHandler
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<int, PendingLaps> _pending = new();
    private static readonly string[] Codes = ["", "AAA", "BBB", "CCC"];

    public PendingLaps HoldLaps(int key) => _pending[key] = new PendingLaps();

    public void ReleaseAll()
    {
        foreach (var pending in _pending.Values)
        {
            pending.Response.TrySetResult(HttpStatusCode.Forbidden);
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var uri = request.RequestUri!;
        var endpoint = uri.Segments[^1];
        var key = uri.Query.StartsWith("?session_key=", StringComparison.Ordinal) ? uri.Query[13] - '0' : 0;
        if (endpoint == "laps" && _pending.TryRemove(key, out var pending))
        {
            pending.Entered.SetResult();
            // Deliberately model a transport that can finish after the caller cancelled.
            var status = await pending.Response.Task;
            if (status != HttpStatusCode.OK)
            {
                return new HttpResponseMessage(status);
            }
        }

        var body = endpoint switch
        {
            "sessions" => "[" + string.Join(",", Enumerable.Range(1, 3).Select(i =>
                $$"""{"meeting_key":1,"session_key":{{i}},"session_name":"Session {{i}}","session_type":"{{(i == 3 ? "Race" : "Practice")}}","year":2026,"circuit_short_name":"Miami","location":"Miami","country_name":"USA","date_start":"2026-05-03T1{{i}}:00:00+00:00","date_end":"2026-05-03T1{{i}}:30:00+00:00"}""")) + "]",
            "meetings" => """[{"meeting_key":1,"meeting_name":"Miami Grand Prix","circuit_short_name":"Miami"}]""",
            "laps" => """[{"driver_number":44,"lap_number":1,"lap_duration":94.0}]""",
            "drivers" => $$"""[{"driver_number":44,"name_acronym":"{{Codes[key]}}","team_colour":"E8002D"}]""",
            "position" or "intervals" or "stints" or "pit" or "session_result" or "overtakes" => "[]",
            _ => throw new InvalidOperationException($"unexpected fixture request: {uri}"),
        };
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
    }

    public sealed class PendingLaps
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<HttpStatusCode> Response { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
