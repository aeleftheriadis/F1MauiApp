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
    private readonly SessionRunner _runner;
    private readonly RaceSelectionService _selection;
    private readonly SessionContextService _context;
    private readonly Dictionary<int, TimingRow> _rowsByDriver = [];
    private long _contextGeneration = -1;
    private long _rowGeneration = -1;
    private long _announcedFailureGeneration = -1;
    private ReplayState? _renderedState;
    private int _renderedCount;
    private long? _expectedGeneration;

    public TimingTowerViewModel(SessionRunner runner, RaceSelectionService selection, SessionContextService context)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(context);

        _runner = runner;
        _selection = selection;
        _context = context;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowTiming))]
    public partial bool IsLoading { get; set; }

    public bool ShowTiming => !IsLoading;

    /// <summary>Air and track conditions for this session, empty when the provider published none.</summary>
    [ObservableProperty]
    public partial string Conditions { get; set; }

    /// <summary>The session's most telling race-control messages: a yellow explains a slow sector.</summary>
    [ObservableProperty]
    public partial string RaceControl { get; set; }

    /// <summary>True when the load failed, so the page can style the banner as a problem.</summary>
    [ObservableProperty]
    public partial bool HasFailed { get; set; }

    private async Task RefreshContextAsync(long generation, int key)
    {
        try
        {
            // One message, not two: the service ranks flags first and then newest, so a single line is the latest
            // flag. Two of them read as if both were current ("CHEQUERED · CHEQUERED FLAG" beside "GREEN · GREEN
            // LIGHT"), and nothing in the strip carries a timestamp to tell a reader which one still applies.
            var context = await _context.GetAsync(key, maxMessages: 1, CancellationToken.None).ConfigureAwait(true);

            if (_runner.State is not { IsDrawable: true, Generation: var current } || current != generation)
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

    /// <summary>Limits this pushed visit to one accepted replay generation; it never follows a newer replay.</summary>
    public void SetReplayContext(long expectedGeneration)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(expectedGeneration);
        _expectedGeneration = expectedGeneration;
        Rows.Clear();
        _rowsByDriver.Clear();
        Conditions = string.Empty;
        RaceControl = string.Empty;
        _rowGeneration = -1;
        _contextGeneration = -1;
        _renderedState = null;
        _renderedCount = 0;
        SessionLabel = "Replay timing";
        StatusLine = "Loading replay";
        IsLoading = _runner.State is { Phase: ReplayPhase.Loading, Generation: var generation } && generation == expectedGeneration;
        HasFailed = false;
    }

    /// <summary>Pulls one snapshot and updates the rows. Must be called on the UI thread.</summary>
    /// <returns>The reason to announce for a newly rendered failure, or null.</returns>
    public string? Render()
    {
        Span<TelemetryFrame> frames = stackalloc TelemetryFrame[TelemetrySnapshotStore.MaxDriverNumber];
        _runner.TryReadReplay(_expectedGeneration, frames, out var state, out var count);
        if (_expectedGeneration is { } expected && state.Generation != expected)
        {
            IsLoading = false;
            if (Rows.Count != 0 || _renderedState?.Generation != state.Generation)
            {
                Rows.Clear();
                _rowsByDriver.Clear();
                Conditions = string.Empty;
                RaceControl = string.Empty;
                SessionLabel = "Replay replaced";
                StatusLine = "This replay was replaced by a newer request.";
                HasFailed = false;
                _renderedState = state;
                _renderedCount = 0;
            }

            return null;
        }

        var selection = _selection.Current;
        if (!_selection.IsReplayForSelection(state.Request))
        {
            IsLoading = !_expectedGeneration.HasValue && selection?.IsResolvingSchedule == true;
            StatusLine = IsLoading ? "Loading the race timetable…"
                : selection?.Problem ?? (state.Phase == ReplayPhase.Unavailable
                    ? state.Status
                    : "No replay selected for this race. Open Results or Season to replay a session.");
            if (Rows.Count != 0 || _renderedState?.Generation != state.Generation)
            {
                Rows.Clear();
                _rowsByDriver.Clear();
                Conditions = string.Empty;
                RaceControl = string.Empty;
                SessionLabel = selection?.Title ?? "Timing";
                HasFailed = false;
            }

            return null;
        }

        IsLoading = state.Phase == ReplayPhase.Loading;
        if (state.Generation != _rowGeneration || (count == 0 && Rows.Count != 0))
        {
            Rows.Clear();
            _rowsByDriver.Clear();
            Conditions = string.Empty;
            RaceControl = string.Empty;
            _rowGeneration = state.Generation;
        }

        if (count > 0 && _contextGeneration != state.Generation && state.Session is { } replay)
        {
            _contextGeneration = state.Generation;
            _ = RefreshContextAsync(state.Generation, replay.SessionKey);
        }

        for (var i = 0; i < count; i++)
        {
            ref readonly var frame = ref frames[i];

            if (!_rowsByDriver.TryGetValue(frame.DriverNumber, out var row))
            {
                var identity = state.Session?.DriverFor(frame.DriverNumber);
                var colour = identity is null ? (Color?)null : Color.FromArgb(identity.TeamColorHex);

                row = new TimingRow(frame.DriverNumber, identity?.Code ?? $"CAR {frame.DriverNumber}", colour);
                _rowsByDriver.Add(frame.DriverNumber, row);
                Rows.Add(row);
            }

            row.Apply(frame);
        }

        if (!ReferenceEquals(state, _renderedState) || count != _renderedCount)
        {
            SessionLabel = state.Phase switch
            {
                ReplayPhase.Ready => $"Recorded replay · {state.Label}",
                ReplayPhase.Paused => $"Replay paused · {state.Label}",
                ReplayPhase.Ended => $"Replay ended · {state.Label}",
                ReplayPhase.Unavailable => $"Replay unavailable · {state.Label}",
                _ => state.Label,
            };
            StatusLine = state.Phase is ReplayPhase.Ready or ReplayPhase.Paused ? $"{count} cars · recorded samples" : state.Status;
            HasFailed = state.Phase == ReplayPhase.Unavailable;
            _renderedState = state;
            _renderedCount = count;
        }

        if (!HasFailed || _announcedFailureGeneration == state.Generation)
        {
            return null;
        }

        _announcedFailureGeneration = state.Generation;
        return state.Status;
    }
}
