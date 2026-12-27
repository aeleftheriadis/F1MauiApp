using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry.Replay;

namespace F1App.Features.Compare;

/// <summary>Head-to-head speed comparison for the session being replayed.</summary>
public sealed partial class CompareViewModel : ObservableObject
{
    private readonly SessionRunner _runner;
    private readonly RaceSelectionService _selection;
    private long _driverGeneration;

    public CompareViewModel(SessionRunner runner, RaceSelectionService selection)
    {
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(selection);
        _runner = runner;
        _selection = selection;

        Headline = string.Empty;
        Status = "waiting for a replay";
        LeftIndex = -1;
        RightIndex = -1;
    }

    /// <summary>Driver labels for the two pickers.</summary>
    public ObservableCollection<string> Drivers { get; } = [];

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowChart))]
    public partial bool IsLoading { get; set; }

    public bool ShowChart => !IsLoading;

    [ObservableProperty]
    public partial int LeftIndex { get; set; }

    [ObservableProperty]
    public partial int RightIndex { get; set; }

    [ObservableProperty]
    public partial SpeedTrace? Left { get; set; }

    [ObservableProperty]
    public partial SpeedTrace? Right { get; set; }

    public string LeftLegend => $"{Left?.Label ?? "—"}  —  solid line";

    public string RightLegend => $"{Right?.Label ?? "—"}  - -  dashed line";

    partial void OnLeftChanged(SpeedTrace? value) => OnPropertyChanged(nameof(LeftLegend));

    partial void OnRightChanged(SpeedTrace? value) => OnPropertyChanged(nameof(RightLegend));

    /// <summary>Rebuilds the driver list from the loaded replay, keeping the current picks when possible.</summary>
    /// <returns><see langword="true"/> when the list changed and the pickers need reselecting.</returns>
    public bool RefreshDriverList()
    {
        var state = _runner.State;
        var session = state.Session;
        var selection = _selection.Current;
        var matches = _selection.IsReplayForSelection(state.Request);
        IsLoading = selection?.IsResolvingSchedule == true || (matches && state.Phase == ReplayPhase.Loading);

        if (session is null || session.Samples.IsEmpty || !matches)
        {
            var hadDrivers = Drivers.Count > 0;
            if (hadDrivers)
            {
                Drivers.Clear();
            }

            Left = null;
            Right = null;
            Headline = selection?.Title ?? "compare";
            Status = selection?.IsResolvingSchedule == true ? "Loading the race timetable…"
                : matches && state.Phase is ReplayPhase.Loading or ReplayPhase.Unavailable ? state.Status
                : selection?.Problem ?? "No replay is selected for this race. Open Results or Season to replay a session.";
            EmptyReason = Status;
            return hadDrivers;
        }

        var numbers = session.Samples
            .Select(static sample => sample.DriverNumber)
            .Distinct()
            .OrderBy(static number => number)
            .ToArray();

        var labels = numbers
            .Select(number => session.DriverFor(number).Code)
            .ToArray();

        if (_driverGeneration == state.Generation && Drivers.Count == labels.Length
            && Drivers.SequenceEqual(labels, StringComparer.Ordinal))
        {
            return false;
        }

        _driverGeneration = state.Generation;
        Drivers.Clear();

        foreach (var label in labels)
        {
            Drivers.Add(label);
        }

        Headline = _selection.Current?.Title ?? session.Label;
        Status = $"{numbers.Length} cars · {session.Samples.Length} samples · {session.From.ToLocalTime():HH:mm:ss}";

        return true;
    }

    /// <summary>Builds the two traces for the current picks.</summary>
    public void Build()
    {
        var state = _runner.State;
        var session = state.Session;

        if (session is null || !_selection.IsReplayForSelection(state.Request))
        {
            Left = null;
            Right = null;
            return;
        }

        var numbers = session.Samples
            .Select(static sample => sample.DriverNumber)
            .Distinct()
            .OrderBy(static number => number)
            .ToArray();

        Left = TraceFor(session, numbers, LeftIndex);
        Right = TraceFor(session, numbers, RightIndex);

        // A flat trace is not a picture: at zero speed every point lands on the bottom axis and the plot reads as an
        // empty grid, which the renderer's own contract forbids. If the replay window carries no speed for a driver,
        // say so, and name it, rather than drawing a line along the floor.
        if (Left is not null && SpeedSpan(Left) == 0)
        {
            Left = null;
        }

        if (Right is not null && SpeedSpan(Right) == 0)
        {
            Right = null;
        }

        EmptyReason = (Left, Right) switch
        {
            (null, null) when session.Samples.Length == 0 => "no replay loaded",
            (null, null) when AnyCarMoved(session) => "both picked cars are stationary in this window — pick another",
            (null, null) => "this replay window carries no speed samples",
            _ => "no replay loaded",
        };
    }

    /// <summary>
    /// Sensible default picks: the two cars that actually moved in this window.
    /// </summary>
    /// <remarks>
    /// The pickers used to default to the first two entries of a list sorted by car number, which on Lusail qualifying is
    /// NOR and VER — both parked for the whole 30-second window (speed 0, gear 0, 104 samples each). Two flat traces draw
    /// as an empty plot, and the screen blamed the window: "this replay window carries no speed samples", when 19 of the
    /// 22 cars moved in it. Ordering by speed span makes the default the interesting comparison instead of a coincidence
    /// of car numbering.
    /// </remarks>
    public (int Left, int Right) SuggestPicks()
    {
        var session = _runner.Loaded;

        if (session is null || session.Samples.IsEmpty)
        {
            return (0, 0);
        }

        var moving = session.Samples
            .GroupBy(static sample => sample.DriverNumber)
            .Select(group => (Driver: group.Key, Span: group.Max(static s => s.SpeedKph) - group.Min(static s => s.SpeedKph)))
            .Where(static pair => pair.Span > 0)
            .OrderByDescending(static pair => pair.Span)
            .ThenBy(static pair => pair.Driver)
            .Select(static pair => (int)pair.Driver)
            .ToArray();

        var order = session.Samples
            .Select(static sample => (int)sample.DriverNumber)
            .Distinct()
            .OrderBy(static number => number)
            .ToArray();

        if (moving.Length < 2)
        {
            return (0, order.Length > 1 ? 1 : 0);
        }

        return (Array.IndexOf(order, moving[0]), Array.IndexOf(order, moving[1]));
    }

    /// <summary>The reason the plot is empty, for the renderer to print instead of a bare axis.</summary>
    [ObservableProperty]
    public partial string EmptyReason { get; set; } = "no replay loaded";

    /// <summary>True when at least one car in the window has a non-zero speed span.</summary>
    private static bool AnyCarMoved(ReplaySession session) =>
        session.Samples
            .GroupBy(static sample => sample.DriverNumber)
            .Any(group => group.Max(static s => s.SpeedKph) > group.Min(static s => s.SpeedKph));

    /// <summary>Highest speed minus lowest: zero means the trace is a flat line with no information in it.</summary>
    private static double SpeedSpan(SpeedTrace trace) =>
        trace.SpeedKph.Length == 0 ? 0 : trace.SpeedKph.Max() - trace.SpeedKph.Min();

    private static SpeedTrace? TraceFor(ReplaySession session, int[] numbers, int index)
    {
        if (index < 0 || index >= numbers.Length)
        {
            return null;
        }

        var driver = numbers[index];
        var samples = session.Samples
            .Where(sample => sample.DriverNumber == driver)
            .OrderBy(static sample => sample.Time)
            .ToArray();

        if (samples.Length == 0)
        {
            return null;
        }

        var origin = samples[0].Time;
        var seconds = new double[samples.Length];
        var speeds = new double[samples.Length];

        for (var i = 0; i < samples.Length; i++)
        {
            seconds[i] = (samples[i].Time - origin).TotalSeconds;
            speeds[i] = samples[i].SpeedKph;
        }

        return new SpeedTrace(session.DriverFor(driver).Code, seconds, speeds);
    }
}
