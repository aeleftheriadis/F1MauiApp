using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using F1App.Domain;
using F1App.Features.TrackMap;
using F1App.Telemetry.Providers;

internal static class CircuitMapViewModelSeasonChecks
{
    private const string Sessions = "api.openf1.org/v1/sessions?year=2026";
    private const string Next = "api.openf1.org/v1/sessions?year=2027";
    private const string Calendar = "api.jolpi.ca/ergast/f1/2026.json?limit=30";
    private const string Outline = "api.openf1.org/v1/location?session_key=32&";
    private const string CurrentPicker = "Miami · USA | Monte Carlo · Monaco";
    private const string CurrentHeadline = "2026 season · 2 circuits · 1 not in the Jolpica calendar";
    private const string Refusal = "season unavailable: provider blocked the request (HTTP 403)";
    private const string Tracing = "tracing Monte Carlo from its recorded lap";
    private const string CurrentSessions = """
        [{"meeting_key":1,"session_key":31,"session_name":"Race","circuit_short_name":"Miami","country_name":"USA","date_start":"2026-05-03T13:00:00Z"},
         {"meeting_key":2,"session_key":32,"session_name":"Race","circuit_short_name":"Monte Carlo","country_name":"Monaco","date_start":"2026-05-24T13:00:00Z"}]
        """;
    private const string OldSessions = """
        [{"meeting_key":3,"session_key":33,"session_name":"Race","circuit_short_name":"Montreal","country_name":"Canada","date_start":"2026-06-07T13:00:00Z"}]
        """;
    private const string MiamiCalendar = """{"MRData":{"RaceTable":{"Races":[{"round":"1","date":"2026-05-03","Circuit":{"circuitId":"miami"}}]}}}""";

    public static Task TrackObsoleteCatalogueSuccessKeepsActiveAtlasSelection() =>
        CheckObsoleteCatalogueAsync(HttpStatusCode.OK, OldSessions);

    public static Task TrackObsoleteCatalogueRefusalKeepsActiveAtlasLoading() =>
        CheckObsoleteCatalogueAsync(HttpStatusCode.Forbidden, "[]");

    private static async Task CheckObsoleteCatalogueAsync(HttpStatusCode code, string body)
    {
        var transport = new AtlasTransport();
        await using var fixture = new Fixture(transport);
        var track = fixture.Track();
        var held = transport.Hold(Sessions);
        var obsolete = track.LoadSeasonAsync(default);
        await held.Entered.Task;

        await LoadCurrentSeasonAsync(track);
        await CheckWhileSelectionLoadsAsync(track, transport, obsolete, () => held.Release(code, body));
    }

    public static async Task TrackObsoleteCalendarAgreementKeepsActiveAtlasHeadline()
    {
        var transport = new AtlasTransport();
        await using var fixture = new Fixture(transport);
        var track = fixture.Track();
        var sessions = transport.Hold(Sessions);
        var agreement = transport.Hold(Calendar);
        var obsolete = track.LoadSeasonAsync(default);
        await sessions.Entered.Task;
        sessions.Release(HttpStatusCode.OK, OldSessions);
        await agreement.Entered.Task;
        Check(track.Circuits.Single() == "Montreal · Canada", "The old catalogue did not reach its agreement lookup");

        await LoadCurrentSeasonAsync(track);
        await CheckWhileSelectionLoadsAsync(track, transport, obsolete, () => agreement.Release(HttpStatusCode.OK, MiamiCalendar));
    }

    public static async Task TrackObsoleteNextSeasonReturnsNoDefault()
    {
        var transport = new AtlasTransport();
        await using var fixture = new Fixture(transport);
        var track = fixture.Track();
        var next = transport.Hold(Next);
        var obsolete = track.LoadSeasonAsync(default);
        await next.Entered.Task;
        Check(ReadState(track) == new AtlasState(CurrentPicker, -1, CurrentHeadline, "pick a circuit", false, null),
            "The current catalogue and agreement did not settle before the next-season lookup");

        await CheckWhileSelectionLoadsAsync(track, transport, obsolete, () => next.Release(HttpStatusCode.OK));
    }

    public static async Task TrackNewSeasonLoadSupersedesPendingSeasonBeforeSelection()
    {
        var transport = new AtlasTransport();
        await using var fixture = new Fixture(transport);
        var track = fixture.Track();
        var firstResponse = transport.Hold(Sessions);
        var first = track.LoadSeasonAsync(default);
        await firstResponse.Entered.Task;
        var secondResponse = transport.Hold(Sessions);
        var second = track.LoadSeasonAsync(default);
        await secondResponse.Entered.Task;
        var before = ReadState(track);
        Check(before == new AtlasState("", -1, "circuits", "loading the season", true, null), $"Unexpected pending state: {before}");
        firstResponse.Release(HttpStatusCode.Forbidden);
        var obsoleteIndex = await first;
        var after = ReadState(track);
        Check(!second.IsCompleted, "The second catalogue was not held");
        secondResponse.Release(HttpStatusCode.OK, CurrentSessions);
        CheckCurrentSeason(track, await second);
        Check(obsoleteIndex == -1 && after == before,
            $"Obsolete catalogue returned {obsoleteIndex} and changed the newer pending season: {before} -> {after}");
    }

    public static async Task TrackCurrentCatalogueRefusalSettles()
    {
        var transport = new AtlasTransport();
        await using var fixture = new Fixture(transport);
        var track = fixture.Track();
        var held = transport.Hold(Sessions);
        var current = track.LoadSeasonAsync(default);
        await held.Entered.Task;
        Check(track.IsBusy, "Current catalogue should be busy while held");
        held.Release(HttpStatusCode.Forbidden);
        var index = await current;
        var after = ReadState(track);
        Check(index == -1 && after == new AtlasState("", -1, "circuits", Refusal, false, null),
            $"Current refusal returned {index} and settled as {after}");
    }

    public static async Task TrackCatalogueRefusalKeepsTheLoadedCircuitAndNamesIt()
    {
        var transport = new AtlasTransport();
        await using var fixture = new Fixture(transport);
        var track = fixture.Track();
        await LoadCurrentSeasonAsync(track);

        var outline = transport.Hold(Outline);
        var selection = track.SelectAsync(1, default);
        await outline.Entered.Task;
        outline.Release(HttpStatusCode.OK, OutlineResponse());
        await selection;
        var drawn = track.Outline;

        var sessions = transport.Hold(Sessions);
        var reload = track.LoadSeasonAsync(default);
        await sessions.Entered.Task;
        sessions.Release(HttpStatusCode.Unauthorized);
        var index = await reload;

        var state = ReadState(track);
        Check(index == -1 && state == new AtlasState(CurrentPicker, 1, CurrentHeadline,
                "showing the previously loaded circuit · " + OpenF1Access.RestrictedDuringSession, false, drawn)
            && track.Facts.StartsWith("Monte Carlo, Monaco", StringComparison.Ordinal),
            $"A refused catalogue did not keep and name the drawn circuit: {state}");
    }

    public static async Task TrackObsoleteOutlineFailureKeepsActiveSelectionLoading()
    {
        var transport = new AtlasTransport();
        await using var fixture = new Fixture(transport);
        var track = fixture.Track();
        await LoadCurrentSeasonAsync(track);

        var obsoleteOutline = transport.Hold(Outline);
        var obsolete = track.SelectAsync(1, default);
        await obsoleteOutline.Entered.Task;

        var activeOutline = transport.Hold(Outline);
        var active = track.SelectAsync(1, default);
        await activeOutline.Entered.Task;
        var before = ReadState(track);
        Check(before == new AtlasState(CurrentPicker, 1, CurrentHeadline, Tracing, true, null),
            $"New selection was not active: {before}");

        obsoleteOutline.Response.SetException(new HttpRequestException("stale outline failure"));
        await obsolete;
        var after = ReadState(track);
        Check(!active.IsCompleted && after == before,
            $"Obsolete outline failure changed the current selection: {before} -> {after}");

        activeOutline.Release(HttpStatusCode.OK, OutlineResponse());
        await active;
        Check(track.SelectedIndex == 1 && !track.IsBusy && track.Status == "" && track.Outline?.Points.Length == 61
            && track.Facts.StartsWith("Monte Carlo, Monaco", StringComparison.Ordinal),
            "Current Monte Carlo outline did not settle");
    }

    private static async Task LoadCurrentSeasonAsync(CircuitMapViewModel track) => CheckCurrentSeason(track, await track.LoadSeasonAsync(default));

    private static void CheckCurrentSeason(CircuitMapViewModel track, int index)
    {
        var state = ReadState(track);
        Check(index == 0 && state == new AtlasState(CurrentPicker, -1, CurrentHeadline, "2027 calendar not announced yet", false, null),
            $"Current season returned {index} and settled as {state}");
    }

    private static async Task CheckWhileSelectionLoadsAsync(CircuitMapViewModel track, AtlasTransport transport, Task<int> obsolete, Action release)
    {
        var outline = transport.Hold(Outline);
        var selection = track.SelectAsync(1, default);
        await outline.Entered.Task;
        var before = ReadState(track);
        Check(before == new AtlasState(CurrentPicker, 1, CurrentHeadline, Tracing, true, null), $"New selection was not active: {before}");
        var notifications = new ConcurrentQueue<string>();
        track.PropertyChanged += (_, args) => notifications.Enqueue(args.PropertyName!);
        track.Circuits.CollectionChanged += (_, args) => notifications.Enqueue($"Circuits.{args.Action}");

        release();
        var obsoleteIndex = await obsolete;
        var after = ReadState(track);
        var obsoleteNotifications = string.Join(", ", notifications);
        Check(!selection.IsCompleted, "The current outline was not held");
        outline.Release(HttpStatusCode.OK, OutlineResponse());
        await selection;
        Check(track.SelectedIndex == 1 && !track.IsBusy && track.Status == "" && track.Outline?.Points.Length == 61
            && track.Facts.StartsWith("Monte Carlo, Monaco", StringComparison.Ordinal), "Current Monte Carlo outline did not settle");
        Check(obsoleteIndex == -1 && after == before && obsoleteNotifications.Length == 0,
            $"Obsolete load returned {obsoleteIndex}, notified [{obsoleteNotifications}], and changed state: {before} -> {after}");
    }

    private static AtlasState ReadState(CircuitMapViewModel track) =>
        new(string.Join(" | ", track.Circuits), track.SelectedIndex, track.Headline, track.Status, track.IsBusy, track.Outline);

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static string OutlineResponse() => JsonSerializer.Serialize(Enumerable.Range(0, 61).Select(index => new
    {
        driver_number = 44,
        date = new DateTimeOffset(2026, 5, 24, 13, 10, 0, TimeSpan.Zero).AddSeconds(index),
        x = 5000 * Math.Cos(Math.Tau * index / 60),
        y = 5000 * Math.Sin(Math.Tau * index / 60),
    }));

    private sealed record AtlasState(string Picker, int SelectedIndex, string Headline, string Status, bool Busy, TrackOutline? Outline);

    private sealed class AtlasTransport : HttpMessageHandler
    {
        private readonly ConcurrentDictionary<string, PendingResponse> _pending = new();

        public PendingResponse Hold(string route)
        {
            var pending = new PendingResponse();
            Check(_pending.TryAdd(route, pending), $"Already waiting for {route}");
            return pending;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            var route = uri.Host + uri.PathAndQuery;
            var key = route.StartsWith(Outline, StringComparison.Ordinal) && uri.Query.EndsWith("&driver_number=44", StringComparison.Ordinal)
                ? Outline : route;
            if (_pending.TryRemove(key, out var pending))
            {
                pending.Entered.SetResult();
                return await pending.Response.Task.WaitAsync(cancellationToken);
            }

            return route switch
            {
                Sessions => Respond(HttpStatusCode.OK, CurrentSessions),
                "api.openf1.org/v1/meetings?year=2026" or Next => Respond(HttpStatusCode.OK, "[]"),
                Calendar => Respond(HttpStatusCode.OK, MiamiCalendar),
                _ when uri.Host == "commons.wikimedia.org" && uri.AbsolutePath == "/w/api.php" => Respond(HttpStatusCode.Forbidden, "[]"),
                _ => throw new InvalidOperationException($"Unexpected Atlas fixture request: {route}"),
            };
        }
    }

    private static HttpResponseMessage Respond(HttpStatusCode status, string body) => new(status) { Content = new StringContent(body) };

    private sealed class PendingResponse
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<HttpResponseMessage> Response { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Release(HttpStatusCode status, string body = "[]") => Response.SetResult(Respond(status, body));
    }
}
