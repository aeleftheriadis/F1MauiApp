using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry;

namespace F1App.Features.TimingTower;

/// <summary>
/// Projects the newest telemetry snapshot onto the timing tower rows.
/// </summary>
/// <remarks>
/// <see cref="Render"/> is driven by a UI-thread timer, not by the ingest loop. Repeated samples
/// between two ticks collapse into one update.
/// </remarks>
public sealed partial class TimingTowerViewModel : ObservableObject
{
    private readonly TelemetrySnapshotStore _store;
    private readonly SessionRunner _runner;
    private readonly SessionContextService _context;
    private readonly IClock _clock;
    private readonly Dictionary<int, TimingRow> _rowsByDriver = [];
    private int _contextSessionKey = -1;
    private long _rowGeneration = -1;
    private ReplayFailure? _lastReportedFailure;

    public TimingTowerViewModel(
        TelemetrySnapshotStore store,
        SessionRunner runner,
        SessionContextService context,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(clock);

        _store = store;
        _runner = runner;
        _context = context;
        _clock = clock;

        SessionLabel = "loading session";
        StatusLine = "contacting OpenF1";
        Conditions = string.Empty;
        RaceControl = string.Empty;
    }

    /// <summary>Rows in the order they are displayed.</summary>
    public ObservableCollection<TimingRow> Rows { get; } = [];

    /// <summary>Which session the numbers belong to. Never omitted, never implied.</summary>
    [ObservableProperty]
    public partial string SessionLabel { get; set; }

    [ObservableProperty]
    public partial string StatusLine { get; set; }

    /// <summary>Air and track conditions for this session, empty when the provider published none.</summary>
    [ObservableProperty]
    public partial string Conditions { get; set; }

    /// <summary>The session's most telling race-control messages: a yellow explains a slow sector.</summary>
    [ObservableProperty]
    public partial string RaceControl { get; set; }

    /// <summary>True when the load failed, so the page can style the banner as a problem.</summary>
    [ObservableProperty]
    public partial bool HasFailed { get; set; }

    /// <summary>
    /// Reads the session context once per session, and again when the replay is switched from another screen.
    /// </summary>
    /// <remarks>
    /// Two requests per session, not per tick: conditions and flags are context for the tower, not telemetry.
    /// </remarks>
    public void EnsureContext()
    {
        if (_runner.SessionKey == _contextSessionKey)
        {
            return;
        }

        _contextSessionKey = _runner.SessionKey;
        Conditions = string.Empty;
        RaceControl = string.Empty;
        _ = RefreshContextAsync(_contextSessionKey);
    }

    private async Task RefreshContextAsync(int key)
    {

        try
        {
            // One message, not two: the service ranks flags first and then newest, so a single line is the latest
            // flag. Two of them read as if both were current ("CHEQUERED · CHEQUERED FLAG" beside "GREEN · GREEN
            // LIGHT"), and nothing in the strip carries a timestamp to tell a reader which one still applies.
            var context = await _context.GetAsync(key, maxMessages: 1, CancellationToken.None).ConfigureAwait(true);

            if (key != _runner.SessionKey)
            {
                // The replay moved on while this read was in flight; the newer one wins.
                return;
            }

            Conditions = context.Conditions;
            RaceControl = context.RaceControl;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Context was cleared before the request; an older failure must not clear newer data.
        }
    }

    /// <summary>Pulls one snapshot and updates the rows. Must be called on the UI thread.</summary>
    /// <returns>The reason to announce for a newly rendered failure, or null.</returns>
    public string? Render()
    {
        var generation = _runner.Generation;
        var failure = _runner.Failure;
        SessionLabel = failure is null ? _runner.SessionLabel : $"no data · {failure.SessionLabel}";
        var loaded = _runner.Loaded;

        Span<TelemetryFrame> frames = stackalloc TelemetryFrame[TelemetrySnapshotStore.MaxDriverNumber];
        var count = failure is null ? _store.ReadInto(frames) : 0;
        if (generation != _runner.Generation)
        {
            count = 0;
        }

        if (generation != _rowGeneration || (count == 0 && Rows.Count != 0))
        {
            Rows.Clear();
            _rowsByDriver.Clear();
            _rowGeneration = generation;
        }

        for (var i = 0; i < count; i++)
        {
            ref readonly var frame = ref frames[i];

            if (!_rowsByDriver.TryGetValue(frame.DriverNumber, out var row))
            {
                var identity = loaded?.DriverFor(frame.DriverNumber);
                var colour = identity is null ? (Color?)null : Color.FromArgb(identity.TeamColorHex);

                row = new TimingRow(frame.DriverNumber, identity?.Code ?? $"CAR {frame.DriverNumber}", colour);
                _rowsByDriver.Add(frame.DriverNumber, row);
                Rows.Add(row);
            }

            row.Apply(frame);
        }

        for (var i = 0; i < count; i++)
        {
            if (_rowsByDriver.TryGetValue(frames[i].DriverNumber, out var row))
            {
                row.Position = i + 1;
            }
        }

        StatusLine = failure?.Reason
            ?? (count == 0
                ? "loading recorded session"
                : $"{count} cars · replay {_clock.UtcNow.ToLocalTime():HH:mm:ss}");
        HasFailed = failure is not null;

        // A retry can fail with the same reason before the tower renders the loading state.
        if (ReferenceEquals(failure, _lastReportedFailure))
        {
            return null;
        }

        _lastReportedFailure = failure;
        return failure?.Reason;
    }
}
