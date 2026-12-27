using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Services;
using F1App.Telemetry;
using F1App.Telemetry.Circuits;
using F1App.Telemetry.Providers;
using F1App.Theme;

namespace F1App.Features.Season;

/// <summary>
/// One round on the season list. <c>SessionKey</c> is the OpenF1 session that can be replayed, or 0 when
/// none is published yet; <c>CircuitId</c> lets the map tell whether it belongs to the replay.
/// </summary>
public sealed record SeasonRound(
    string Round,
    string Name,
    string Circuit,
    string When,
    string State,
    bool IsNext,
    bool IsDone,
    int SessionKey,
    string CircuitId,
    DateTimeOffset RaceStart)
{
    /// <summary>Round number in the season, used to identify the selected race.</summary>
    public int RoundNumber { get; init; }

    /// <summary>Provider track-layout icon URL from the replay catalogue, when one was loaded.</summary>
    public string? CircuitImage { get; init; }

    /// <summary>True when this round has published telemetry to replay.</summary>
    public bool CanReplay => SessionKey != 0;

    /// <summary>The originating calendar round, carried so actions never read the picker index.</summary>
    public RaceWeekend? Race { get; init; }

    /// <summary>Stable per-row automation ids for the two native actions.</summary>
    public string DetailsAutomationId => $"season.details.{Round}";

    /// <summary>Stable per-row automation id for the replay action.</summary>
    public string ReplayAutomationId => $"season.replay.{Round}";
}

/// <summary>
/// The season hub: every round of a season in local time, with the next race called out.
/// </summary>
/// <remarks>
/// The calendar comes from the SQLite-backed store, so a second launch never waits on the network. Times
/// are converted once, here, so no view has to know about time zones.
/// </remarks>
public sealed partial class SeasonHubViewModel : ObservableObject
{
    private readonly SqliteRaceCalendarStore _calendar;
    private readonly OpenF1CircuitCatalogue _catalogue;
    private readonly SessionRunner _runner;
    private readonly RaceSelectionService _selection;
    private readonly TimeProvider _timeProvider;
    private long _calendarLoad;
    private int _roundsYear;
    private string _snapshotNote = string.Empty;

    public SeasonHubViewModel(
        SqliteRaceCalendarStore calendar,
        OpenF1CircuitCatalogue catalogue,
        SessionRunner runner,
        RaceSelectionService selection,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _calendar = calendar;
        _catalogue = catalogue;
        _runner = runner;
        _selection = selection;
        _timeProvider = timeProvider;

        var year = timeProvider.GetUtcNow().Year;
        // OpenF1 publishes sessions from 2023 onwards; a year outside that range has no calendar and
        // nothing to replay, so the picker starts there rather than at 1950.
        Years = Enumerable.Range(2023, year + 1 - 2023 + 1).ToList();
        YearIndex = Years.IndexOf(year);
        Headline = "season";
        Subhead = "loading calendar";
        HeroLabel = "CALENDAR";
        HeroTitle = "—";
        HeroCircuitImage = null;
        HeroDetail = string.Empty;
        HeroCountdown = string.Empty;
        Status = string.Empty;
    }

    /// <summary>Selectable seasons: last, current, next.</summary>
    public IList<int> Years { get; }

    /// <summary>Rounds of the selected season.</summary>
    public ObservableCollection<SeasonRound> Rounds { get; } = [];

    [ObservableProperty]
    public partial int YearIndex { get; set; }

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Subhead { get; set; }

    [ObservableProperty]
    public partial string HeroLabel { get; set; }

    [ObservableProperty]
    public partial string HeroTitle { get; set; }

    [ObservableProperty]
    public partial string? HeroCircuitImage { get; set; }

    [ObservableProperty]
    public partial string HeroDetail { get; set; }

    [ObservableProperty]
    public partial string HeroCountdown { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsColdLoading), nameof(ShowCalendar))]
    public partial bool IsBusy { get; set; }

    public bool IsColdLoading => IsBusy && Rounds.Count == 0;
    public bool ShowCalendar => !IsColdLoading;

    /// <summary>Loads the selected season, refreshing from the provider when the cache is empty.</summary>
    public async Task LoadAsync(bool refresh, CancellationToken cancellationToken)
    {
        if (YearIndex < 0 || YearIndex >= Years.Count)
        {
            return;
        }

        var year = Years[YearIndex];
        var load = ++_calendarLoad;
        if (_roundsYear != year)
        {
            _roundsYear = year;
            _snapshotNote = string.Empty;
            Rounds.Clear();
            Subhead = "loading calendar";
            HeroLabel = "CALENDAR";
            HeroTitle = "—";
            HeroCircuitImage = null;
            HeroDetail = string.Empty;
            HeroCountdown = string.Empty;
            OnPropertyChanged(nameof(IsColdLoading));
            OnPropertyChanged(nameof(ShowCalendar));
        }

        IsBusy = true;
        Headline = string.Create(CultureInfo.InvariantCulture, $"{year} season");
        Status = "loading calendar" + _snapshotNote;

        try
        {
            DateTimeOffset? fetchedAt = null;
            var loaded = await _calendar.GetSeasonAsync(year, refresh, at => fetchedAt = at, cancellationToken).ConfigureAwait(true);
            if (load != _calendarLoad)
            {
                return;
            }

            switch (loaded)
            {
                case System.Collections.Immutable.ImmutableArray<RaceWeekend> races:
                    // An unavailable replay catalogue must not hide a usable calendar.
                    System.Collections.Immutable.ImmutableArray<CircuitEntry> entries = [];
                    try
                    {
                        if (await _catalogue.LoadSeasonAsync(year, cancellationToken).ConfigureAwait(true)
                            is System.Collections.Immutable.ImmutableArray<CircuitEntry> sessions)
                        {
                            entries = sessions;
                        }
                    }
                    catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                    {
                        F1App.Services.Diagnostics.Write("PAGE", exception, "season replay catalogue");
                    }

                    if (load == _calendarLoad)
                    {
                        Build(races, entries, fetchedAt);
                    }

                    break;

                case NothingPublished or HttpFailure or RateLimited:
                    if (Rounds.Count == 0)
                    {
                        Subhead = "no calendar";
                        HeroTitle = "no calendar";
                    }

                    ReportUnavailable(FetchStatus.Describe(loaded, "calendar"));
                    break;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (load == _calendarLoad)
            {
                ReportUnavailable($"calendar unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}");
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "season calendar");
        }
        finally
        {
            if (load == _calendarLoad)
            {
                IsBusy = false;
            }
        }
    }

    private void ReportUnavailable(string problem) => Status = Rounds.Count == 0
        ? problem
        : $"showing previous calendar · {problem}{_snapshotNote}";

    /// <summary>
    /// Opens race details only for a started race. A future round has nothing published yet, so it
    /// reports why and returns false without calling <paramref name="open"/>, keeping detail requests at zero.
    /// </summary>
    public static async Task<bool> TryOpenRaceDetailsAsync(
        RaceWeekend? race,
        DateTimeOffset now,
        Func<RaceWeekend, Task> open,
        Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(report);

        if (race is null)
        {
            report("Race details are unavailable for this round.");
            return false;
        }

        if (race.RaceStart > now)
        {
            report("Race details publish after the race starts.");
            return false;
        }

        await open(race);
        return true;
    }

    /// <summary>Switches the app's replay to this round's race session, the same path Results uses.</summary>
    public async Task ReplayAsync(SeasonRound round, CancellationToken cancellationToken)
    {
        if (!round.CanReplay)
        {
            Status = $"{round.Name} has no published telemetry to replay";
            return;
        }

        var origin = round.Race;
        var season = origin?.Season ?? Years[YearIndex];
        var roundNumber = origin?.Round ?? round.RoundNumber;
        var raceStart = origin?.RaceStart ?? round.RaceStart;
        Status = $"loading {round.Name} {season} replay";

        await _selection.SelectAsync(
            new RaceReference(
                season,
                roundNumber,
                round.Name,
                round.CircuitId,
                round.Circuit,
                string.Empty,
                DateOnly.FromDateTime(raceStart.UtcDateTime),
                null),
            cancellationToken).ConfigureAwait(true);

        if (!IsCurrentRace(season, roundNumber))
        {
            return;
        }

        var reason = await _runner
            .SwitchToAsync(
                new SessionRequest(
                    round.SessionKey,
                    $"{round.Name} {season} · Race",
                    // Ten minutes in, the same offset Results uses: past the start and into running order.
                    raceStart.AddMinutes(10),
                    round.CircuitId,
                    round.Name,
                    DateOnly.FromDateTime(raceStart.UtcDateTime),
                    round.CircuitImage),
                cancellationToken)
            .ConfigureAwait(true);

        if (IsCurrentRace(season, roundNumber))
        {
            Status = reason is null
                ? $"recorded {round.Name} {season} ready in Timing"
                : $"could not replay {round.Name} {season}: {reason}";
        }
    }

    private bool IsCurrentRace(int season, int round) =>
        _selection.Current?.Race is { } current && current.Season == season && current.Round == round;

    private void Build(
        System.Collections.Immutable.ImmutableArray<RaceWeekend> races,
        System.Collections.Immutable.ImmutableArray<CircuitEntry> sessions,
        DateTimeOffset? fetchedAt)
    {
        var now = _timeProvider.GetUtcNow();
        _snapshotNote = FetchStatus.DescribeJolpicaAge(fetchedAt, now) ?? string.Empty;
        Rounds.Clear();

        // Join on the race date: the two sources do not share circuit identifiers (ADR-004 in calendar terms).
        var byDate = new Dictionary<DateOnly, CircuitEntry>();

        foreach (var entry in sessions)
        {
            byDate.TryAdd(DateOnly.FromDateTime(entry.RaceStart.UtcDateTime), entry);
        }

        var next = races.FirstOrDefault(race => race.RaceStart > now);
        var completed = races.Count(race => race.RaceStart <= now);
        var circuit = races.Select(race => race.Circuit.Id).Distinct().Count();

        foreach (var race in races)
        {
            var isNext = next is not null && race.Round == next.Round;
            var isDone = race.RaceStart <= now;
            byDate.TryGetValue(DateOnly.FromDateTime(race.RaceStart.UtcDateTime), out var session);

            Rounds.Add(new SeasonRound(
                Round: string.Create(CultureInfo.InvariantCulture, $"R{race.Round:00}"),
                Name: race.Name,
                Circuit: string.Create(CultureInfo.InvariantCulture, $"{race.Circuit.ShortName} · {race.Circuit.Country}"),
                When: Dates.DayTime(race.RaceStart),
                State: isNext ? "NEXT" : isDone ? "DONE" : $"IN {(int)(race.RaceStart - now).TotalDays}d",
                IsNext: isNext,
                IsDone: isDone,
                SessionKey: session?.RaceSessionKey ?? 0,
                CircuitId: race.Circuit.Id,
                RaceStart: race.RaceStart)
            {
                RoundNumber = race.Round,
                CircuitImage = session?.CircuitImage,
                Race = race,
            });
        }

        Subhead = string.Create(
            CultureInfo.InvariantCulture,
            $"{SeasonSummary.Count(races.Length, "round")} · {SeasonSummary.Count(circuit, "circuit")} · {completed} completed");

        if (next is null)
        {
            HeroLabel = SeasonSummary.FocusLabel(hasNextRace: false);
            HeroTitle = Rounds.Count > 0 ? Rounds[^1].Name : "season complete";
            HeroCircuitImage = Rounds.Count > 0 ? Rounds[^1].CircuitImage : null;
            HeroDetail = Rounds.Count > 0 ? Rounds[^1].Circuit : string.Empty;
            HeroCountdown = string.Empty;
            Status = "no further rounds scheduled" + _snapshotNote;
            return;
        }

        var until = next.RaceStart - now;

        HeroLabel = SeasonSummary.FocusLabel(hasNextRace: true);
        HeroTitle = next.Name;
        HeroCircuitImage = byDate.TryGetValue(DateOnly.FromDateTime(next.RaceStart.UtcDateTime), out var nextSession)
            ? nextSession.CircuitImage
            : null;
        HeroDetail = $"{next.Circuit.ShortName}, {next.Circuit.Country} · {next.RaceStart.ToLocalTime().ToString("ddd dd MMM HH:mm", Dates.Culture)} local";

        HeroCountdown = until.TotalDays >= 1
            ? string.Create(CultureInfo.InvariantCulture, $"T-{(int)until.TotalDays}d {until.Hours}h")
            : string.Create(CultureInfo.InvariantCulture, $"T-{until.Hours}h {until.Minutes}m");

        Status = _snapshotNote.TrimStart(' ', '·');
    }
}
