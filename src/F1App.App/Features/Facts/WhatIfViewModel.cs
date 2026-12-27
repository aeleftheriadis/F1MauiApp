using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry;

namespace F1App.Features.Facts;

/// <summary>One driver row in the simulated championship table.</summary>
public sealed partial class WhatIfDriverRow : ObservableObject
{
    /// <summary>Creates the row for one official standings driver.</summary>
    /// <param name="driverId">Official standings driver key.</param>
    /// <param name="driverName">Display name from the official standings.</param>
    /// <param name="detail">Team or other detail from the official standings.</param>
    /// <param name="officialPosition">Published championship position.</param>
    /// <param name="officialPoints">Formatted published points.</param>
    public WhatIfDriverRow(
        string driverId,
        string driverName,
        string detail,
        int officialPosition,
        string officialPoints)
    {
        DriverId = driverId;
        DriverName = driverName;
        Detail = detail;
        OfficialPosition = officialPosition;
        OfficialPoints = officialPoints;
        EntryAutomationId = $"whatif.position.{driverId}";
    }

    /// <summary>Official standings driver key used to match assignments.</summary>
    public string DriverId { get; }

    /// <summary>Display name from the official standings.</summary>
    public string DriverName { get; }

    /// <summary>Team or other detail from the official standings.</summary>
    public string Detail { get; }

    /// <summary>Published championship position.</summary>
    public int OfficialPosition { get; }

    /// <summary>Formatted published points.</summary>
    public string OfficialPoints { get; }

    /// <summary>Stable automation id for the round position entry.</summary>
    public string EntryAutomationId { get; }

    /// <summary>Simulated position, shared when projected totals are equal.</summary>
    [ObservableProperty]
    public partial string ProjectedPosition { get; set; } = "—";

    /// <summary>Formatted official points plus simulated points.</summary>
    [ObservableProperty]
    public partial string ProjectedPoints { get; set; } = "—";

    /// <summary>Formatted points added by the simulation.</summary>
    [ObservableProperty]
    public partial string Delta { get; set; } = "—";

    /// <summary>Summary line pairing official and simulated totals.</summary>
    [ObservableProperty]
    public partial string Summary { get; set; } = string.Empty;

    /// <summary>Screen-reader text that names the row as simulated, not published standings.</summary>
    [ObservableProperty]
    public partial string AccessibleText { get; set; } = string.Empty;
}

/// <summary>
/// Local what-if championship calculator for the official standings already loaded on the Standings screen.
/// </summary>
/// <remarks>
/// Assignment state lives only in this transient view model. The remaining rounds come from the cached calendar
/// without touching the provider, and the official standings rows are copied by reference as immutable records and
/// never written back. Re-entering the page starts from the official totals.
/// </remarks>
public sealed partial class WhatIfViewModel : ObservableObject
{
    private readonly SqliteRaceCalendarStore _calendar;
    private readonly TimeProvider _clock;
    private readonly Dictionary<(int Round, string DriverId), WhatIfAssignment> _assignments = [];
    private ImmutableArray<StandingRow> _standings = [];
    private ImmutableArray<WhatIfRound> _remaining = [];
    private WhatIfProjection _projection = new([], [], null);
    private int _season;
    private long _load;

    /// <summary>Creates the calculator over the cached calendar and the app clock.</summary>
    /// <param name="calendar">Cached season calendar; read without asking the provider.</param>
    /// <param name="clock">Clock used to decide which cached rounds are still remaining.</param>
    public WhatIfViewModel(SqliteRaceCalendarStore calendar, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentNullException.ThrowIfNull(clock);

        _calendar = calendar;
        _clock = clock;
        Headline = "SIMULATED WHAT-IF";
        SeasonLabel = string.Empty;
        Status = "Simulated unavailable: open Standings for a season first";
        RoundCaption = string.Empty;
    }

    /// <summary>Page heading naming the simulation.</summary>
    [ObservableProperty]
    public partial string Headline { get; set; }

    /// <summary>Season label under the heading.</summary>
    [ObservableProperty]
    public partial string SeasonLabel { get; set; }

    /// <summary>Status line, naming simulation or the explicit unavailable reason.</summary>
    [ObservableProperty]
    public partial string Status { get; set; }

    /// <summary>Partial/complete assignment caption for the selected remaining round.</summary>
    [ObservableProperty]
    public partial string RoundCaption { get; set; }

    /// <summary>True while the cached calendar is being read.</summary>
    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>Index of the selected remaining round, or -1 when unavailable.</summary>
    [ObservableProperty]
    public partial int SelectedRoundIndex { get; set; }

    /// <summary>Driver rows in official standings order; simulated position and totals update in place.</summary>
    public ObservableCollection<WhatIfDriverRow> Rows { get; } = [];

    /// <summary>Display labels for the remaining rounds picker.</summary>
    public ObservableCollection<string> RoundLabels { get; } = [];

    /// <summary>True when official standings and remaining rounds produced a simulation.</summary>
    public bool IsSimulationAvailable => _projection.IsAvailable && !_remaining.IsDefaultOrEmpty;

    private WhatIfRound? SelectedRound =>
        !_remaining.IsDefaultOrEmpty && SelectedRoundIndex >= 0 && SelectedRoundIndex < _remaining.Length
            ? _remaining[SelectedRoundIndex]
            : null;

    /// <summary>Sets the season and official standings handed over from the Standings screen.</summary>
    /// <param name="season">Season whose official standings were shown.</param>
    /// <param name="officialDrivers">Official drivers' standings rows; never modified.</param>
    public void Select(int season, ImmutableArray<StandingRow> officialDrivers)
    {
        _season = season;
        _standings = officialDrivers.IsDefault ? [] : officialDrivers;
        _remaining = [];
        _assignments.Clear();
        Rows.Clear();
        RoundLabels.Clear();
        SelectedRoundIndex = -1;
        RoundCaption = string.Empty;
        _projection = new WhatIfProjection([], [], null);
        _load++;
        SeasonLabel = string.Create(CultureInfo.InvariantCulture, $"{season} season · simulated");
        Status = string.Create(CultureInfo.InvariantCulture, $"Simulated — loading remaining {season} rounds from the cached calendar");
    }

    /// <summary>Reads the cached calendar for the selected season and builds the first projection.</summary>
    /// <param name="cancellationToken">Cancels the local cached read.</param>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var load = ++_load;
        if (_standings.IsDefaultOrEmpty)
        {
            ApplyUnavailable(string.Create(
                CultureInfo.InvariantCulture,
                $"official standings unavailable for {_season}: load Standings first"));
            return;
        }

        IsBusy = true;
        Status = "Simulated — reading remaining rounds from the cached calendar";

        try
        {
            var races = await _calendar.ReadCachedSeasonAsync(_season, cancellationToken).ConfigureAwait(true);
            if (load != _load)
            {
                return;
            }

            if (races.Length == 0)
            {
                ApplyUnavailable(string.Create(
                    CultureInfo.InvariantCulture,
                    $"calendar for {_season} is not cached: open Season once, then return"));
                return;
            }

            var rounds = WhatIfChampionship.RemainingRounds(races, _clock.GetUtcNow());
            if (rounds.IsDefaultOrEmpty)
            {
                ApplyUnavailable(string.Create(
                    CultureInfo.InvariantCulture,
                    $"no remaining rounds in {_season}: the cached calendar has no future race"));
                return;
            }

            _remaining = rounds;
            RoundLabels.Clear();
            foreach (var round in rounds)
            {
                RoundLabels.Add(string.Create(
                    CultureInfo.InvariantCulture,
                    $"R{round.Round:00} · {round.Name} · {round.RaceStart.ToLocalTime().ToString("ddd dd MMM", CultureInfo.InvariantCulture)}"));
            }

            SelectedRoundIndex = 0;
            _assignments.Clear();
            CreateRows();
            RebuildProjection();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (load == _load)
            {
                ApplyUnavailable($"simulation unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}");
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "what-if calculator");
        }
        finally
        {
            if (load == _load)
            {
                IsBusy = false;
            }
        }
    }

    /// <summary>Selects which remaining round's finishing positions are shown for entry.</summary>
    /// <param name="index">Index into the remaining rounds list.</param>
    public void SelectRound(int index)
    {
        if (_remaining.IsDefaultOrEmpty)
        {
            SelectedRoundIndex = -1;
            return;
        }

        SelectedRoundIndex = Math.Clamp(index, 0, _remaining.Length - 1);
        if (_projection.IsAvailable)
        {
            UpdateRows();
            UpdateRoundCaption();
        }
    }

    /// <summary>Text shown in the selected round's entry for one driver.</summary>
    /// <param name="driverId">Official standings driver key.</param>
    public string PositionText(string driverId)
    {
        var round = SelectedRound;
        return round is not null
            && _assignments.TryGetValue((round.Round, driverId), out var assignment)
            && assignment.Position is >= 1
            ? assignment.Position.Value.ToString(CultureInfo.InvariantCulture)
            : string.Empty;
    }

    /// <summary>Applies one numeric finishing-position entry; blank clears the assignment.</summary>
    /// <param name="driverId">Official standings driver key.</param>
    /// <param name="text">Entered text; blank means unassigned.</param>
    public void SetPosition(string driverId, string? text)
    {
        var round = SelectedRound;
        if (round is null || !_projection.IsAvailable)
        {
            return;
        }

        var key = (round.Round, driverId);
        var trimmed = text?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            _assignments.Remove(key);
            RebuildProjection();
            return;
        }

        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var position) && position >= 1)
        {
            _assignments[key] = new WhatIfAssignment(round.Round, driverId, position);
            RebuildProjection();
            return;
        }

        _assignments.Remove(key);
        RebuildProjection();
        Status = "Simulated: enter a finishing position of 1 or higher, or leave blank — treated as unassigned";
    }

    /// <summary>Clears every simulated position and restores the official totals.</summary>
    public void Reset()
    {
        if (!_projection.IsAvailable)
        {
            return;
        }

        _assignments.Clear();
        RebuildProjection();
        Status = "Simulated reset — projected totals match official standings; not published standings";
    }

    private void CreateRows()
    {
        Rows.Clear();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var row in _standings
            .OrderBy(static row => row.Position)
            .ThenBy(static row => row.Name, StringComparer.Ordinal)
            .ThenBy(static row => row.SubjectId, StringComparer.Ordinal))
        {
            var key = !string.IsNullOrWhiteSpace(row.SubjectId) ? row.SubjectId : row.Name;
            if (string.IsNullOrWhiteSpace(key) || !seen.Add(key))
            {
                continue;
            }

            var display = string.IsNullOrWhiteSpace(row.Name) ? key : row.Name;
            Rows.Add(new WhatIfDriverRow(key, display, row.Detail, row.Position, FormatPoints(row.Points)));
        }
    }

    private void RebuildProjection()
    {
        _projection = WhatIfChampionship.Build(_standings, _remaining, _assignments.Values.ToImmutableArray());
        if (!_projection.IsAvailable)
        {
            ApplyUnavailable(_projection.UnavailableReason ?? "no remaining rounds");
            return;
        }

        UpdateRows();
        UpdateRoundCaption();
        var rounds = _projection.Rounds.Length;
        Status = string.Create(
            CultureInfo.InvariantCulture,
            $"Simulated — not published standings · {rounds} remaining {(rounds == 1 ? "round" : "rounds")} scored at 25-18-15-12-10-8-6-4-2-1, no fastest-lap point");
    }

    private void UpdateRows()
    {
        var byDriver = _projection.Rows.ToDictionary(static row => row.DriverId, StringComparer.Ordinal);

        foreach (var row in Rows)
        {
            if (!byDriver.TryGetValue(row.DriverId, out var projected))
            {
                continue;
            }

            row.ProjectedPosition = string.Create(CultureInfo.InvariantCulture, $"P{projected.ProjectedPosition}");
            row.ProjectedPoints = FormatPoints(projected.ProjectedPoints);
            row.Delta = FormatDelta(projected.Delta);
            row.Summary = string.Create(
                CultureInfo.InvariantCulture,
                $"{row.Detail} · Official {row.OfficialPoints} → Simulated {row.ProjectedPoints} ({row.Delta})");
            row.AccessibleText = BuildAccessible(row, projected);
        }
    }

    private string BuildAccessible(WhatIfDriverRow row, WhatIfProjectedRow projected)
    {
        var detail = string.IsNullOrWhiteSpace(row.Detail) ? string.Empty : $", {row.Detail}";
        var round = SelectedRound;
        var position = PositionText(row.DriverId);
        var assignment = round is null
            ? string.Empty
            : position.Length == 0
                ? $", round {round.Round} simulated position unassigned"
                : $", round {round.Round} simulated position {position}";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{WhatIfChampionship.Notice}. Simulated position {projected.ProjectedPosition}: {row.DriverName}{detail}, "
            + $"official position {projected.OfficialPosition}, official {row.OfficialPoints} points, "
            + $"simulated {FormatPoints(projected.ProjectedPoints)} points, delta {FormatDelta(projected.Delta)}{assignment}.");
    }

    private void UpdateRoundCaption()
    {
        var round = SelectedRound;
        if (round is null)
        {
            RoundCaption = string.Empty;
            return;
        }

        var coverage = _projection.Rounds.FirstOrDefault(item => item.Round == round.Round);
        var assigned = coverage?.Assigned ?? 0;
        var total = Rows.Count;
        if (total == 0)
        {
            RoundCaption = string.Empty;
            return;
        }

        var state = assigned == 0
            ? string.Create(CultureInfo.InvariantCulture, $"partial assignment: no drivers assigned, all {total} score 0")
            : coverage?.IsPartial == true
                ? string.Create(CultureInfo.InvariantCulture, $"partial assignment: {assigned} of {total} drivers assigned, blank drivers score 0")
                : string.Create(CultureInfo.InvariantCulture, $"complete assignment: all {total} drivers assigned");

        RoundCaption = string.Create(
            CultureInfo.InvariantCulture,
            $"Simulated round {round.Round} · {state} · sprint classifications not included");
    }

    private void ApplyUnavailable(string reason)
    {
        _remaining = [];
        _assignments.Clear();
        Rows.Clear();
        RoundLabels.Clear();
        SelectedRoundIndex = -1;
        _projection = new WhatIfProjection([], [], reason);
        RoundCaption = string.Empty;
        Status = $"Simulated unavailable: {reason}";
        IsBusy = false;
    }

    private static string FormatPoints(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    private static string FormatDelta(double value) => value > 0 ? "+" + FormatPoints(value) : FormatPoints(value);
}
