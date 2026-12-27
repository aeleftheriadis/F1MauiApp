using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

namespace F1App.Features.Facts;

/// <summary>One pre-formatted line of a championship table.</summary>
public sealed record StandingDisplayRow(
    string Position,
    string Name,
    string Detail,
    string Points,
    string AccessibleText,
    string SubjectId = "");

/// <summary>One pre-formatted line of the status history.</summary>
public sealed record StatusDisplayRow(string Count, string Status, string AccessibleText);

/// <summary>
/// Championship tables for any season, plus the archive's status history.
/// </summary>
/// <remarks>
/// Three cheap reads: two standing tables for the chosen season and one paged status history for all time. The
/// tables are per season because that is what Jolpica publishes — there is no cross-season standings endpoint
/// (a filter without a season answers 400, measured).
/// </remarks>
public sealed partial class StandingsViewModel : ObservableObject
{
    private readonly JolpicaStandingsClient _client;
    private readonly SeasonStatusService _statuses;
    private readonly TimeProvider _clock;

    public StandingsViewModel(JolpicaStandingsClient client, SeasonStatusService statuses, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(statuses);
        ArgumentNullException.ThrowIfNull(clock);

        _client = client;
        _statuses = statuses;
        _clock = clock;

        var latest = clock.GetUtcNow().Year;
        var seasons = new List<string>(latest - 1949);

        for (var season = latest; season >= 1950; season--)
        {
            seasons.Add(season.ToString(CultureInfo.InvariantCulture));
        }

        Seasons = seasons;
        SelectedSeason = 0;
        Status = string.Empty;
        CauseHeadline = string.Empty;
    }

    /// <summary>Seasons, newest first.</summary>
    public IReadOnlyList<string> Seasons { get; }

    public ObservableCollection<StandingDisplayRow> Drivers { get; } = [];

    public ObservableCollection<StandingDisplayRow> Constructors { get; } = [];

    public ObservableCollection<StatusDisplayRow> Causes { get; } = [];

    [ObservableProperty]
    public partial int SelectedSeason { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    /// <summary>The one-line split between finishes and retirements behind the cause list.</summary>
    [ObservableProperty]
    public partial string CauseHeadline { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanLoadCauses))]
    public partial bool IsLoadingCauses { get; private set; }

    public bool CanLoadCauses => !IsLoadingCauses;

    private long _tableLoad;
    private long _causeLoad;
    private int _tablesSeason;
    private string _tablesCaption = string.Empty;
    private ImmutableArray<StandingRow> _officialDrivers = [];

    private int Season => int.Parse(Seasons[Math.Clamp(SelectedSeason, 0, Seasons.Count - 1)], CultureInfo.InvariantCulture);

    /// <summary>Season currently shown; screens pushed from Standings simulate this season.</summary>
    public int CurrentSeason => Season;

    /// <summary>Official drivers' standings last loaded for <see cref="CurrentSeason"/>; empty when not loaded.</summary>
    public ImmutableArray<StandingRow> OfficialDrivers => _officialDrivers;

    /// <summary>Loads the chosen season's tables. The status history is loaded once.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var season = Season;
        var load = ++_tableLoad;
        if (_tablesSeason != season)
        {
            _tablesSeason = season;
            _tablesCaption = string.Empty;
            ++_causeLoad;
            Drivers.Clear();
            Constructors.Clear();
            Causes.Clear();
            CauseHeadline = string.Empty;
            IsLoadingCauses = false;
            _officialDrivers = [];
        }

        IsBusy = true;
        Status = WithTables(string.Create(CultureInfo.InvariantCulture, $"loading {season}"));

        try
        {
            DateTimeOffset? fetchedAt = null;
            var standings = await _client.GetSeasonStandingsAsync(season, at => fetchedAt = at, cancellationToken).ConfigureAwait(true);
            if (load != _tableLoad)
            {
                return;
            }

            switch (standings)
            {
                case SeasonStandings tables:
                    _officialDrivers = tables.Drivers;
                    Fill(Drivers, tables.Drivers.Select(ToRow));
                    Fill(Constructors, tables.Constructors.Select(ToRow));
                    _tablesCaption = string.Create(
                        CultureInfo.InvariantCulture,
                        $"{season} · {Describe(tables.Drivers.Length, "drivers")} · {Describe(tables.Constructors.Length, "teams")}")
                        + FetchStatus.DescribeJolpicaAge(fetchedAt, _clock.GetUtcNow());
                    Status = _tablesCaption;
                    break;

                case NothingPublished or HttpFailure or RateLimited:
                    Status = WithTables(FetchStatus.Describe(standings, "standings"), retained: true);
                    break;

                default:
                    Status = WithTables("standings unavailable", retained: true);
                    break;
            }

        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (load == _tableLoad)
            {
                Status = WithTables($"standings unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}", retained: true);
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "standings page");
        }
        finally
        {
            if (load == _tableLoad)
            {
                IsBusy = false;
            }
        }
    }

    private string WithTables(string message, bool retained = false) => Drivers.Count + Constructors.Count == 0
        ? message
        : $"{message} · {(retained ? "showing previous standings · " : string.Empty)}{_tablesCaption}";

    /// <summary>
    /// Loads the chosen season's retirements. Five paged reads the first time a season is asked for, then cached, so
    /// this is a button rather than something the screen does on appear.
    /// </summary>
    public async Task LoadCausesAsync(CancellationToken cancellationToken)
    {
        var season = Season;
        if (IsLoadingCauses || Causes.Count > 0)
        {
            return;
        }

        var load = ++_causeLoad;
        IsLoadingCauses = true;
        CauseHeadline = string.Create(CultureInfo.InvariantCulture, $"reading {season}");

        try
        {
            var fromCache = false;
            var facts = await _statuses
                .GetAsync(season, force: false, cached => fromCache = cached, cancellationToken)
                .ConfigureAwait(true);
            if (load != _causeLoad)
            {
                return;
            }

            if (facts is not StatusFacts history)
            {
                CauseHeadline = facts switch
                {
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(facts, "retirements"),
                    _ => "retirements unavailable",
                };
                return;
            }

            Fill(
                Causes,
                history.ByStatus
                    .Where(static row => !row.IsFinish)
                    .Take(12)
                    .Select(row => new StatusDisplayRow(
                        row.Count.ToString("N0", CultureInfo.InvariantCulture),
                        row.Status,
                        $"{row.Status}: {row.Count:N0} results in {season}")));

            CauseHeadline = string.Create(
                CultureInfo.InvariantCulture,
                $"{season} · {history.Finishes:N0} classified · {history.Retirements:N0} did not finish " +
                $"across {history.ByStatus.Length} statuses{(fromCache ? " · cached" : string.Empty)}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (load == _causeLoad)
            {
                CauseHeadline = $"retirements unavailable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            }

            F1App.Services.Diagnostics.Write("PAGE", exception, "standings causes");
        }
        finally
        {
            if (load == _causeLoad)
            {
                IsLoadingCauses = false;
            }
        }
    }

    private static string Describe(int count, string what) =>
        count == 0 ? $"{what} not published" : $"{count} {what}";

    private static void Fill(ObservableCollection<StandingDisplayRow> target, IEnumerable<StandingDisplayRow> rows)
    {
        target.Clear();

        foreach (var row in rows)
        {
            target.Add(row);
        }
    }

    private static void Fill(ObservableCollection<StatusDisplayRow> target, IEnumerable<StatusDisplayRow> rows)
    {
        target.Clear();

        foreach (var row in rows)
        {
            target.Add(row);
        }
    }

    private static StandingDisplayRow ToRow(StandingRow row)
    {
        var position = row.Position > 0 ? row.Position.ToString(CultureInfo.InvariantCulture) : "—";
        var points = string.Create(CultureInfo.InvariantCulture, $"{row.Points:0.#}");

        return new StandingDisplayRow(
            position,
            row.Name,
            row.Detail,
            points,
            $"{position}. {row.Name}, {row.Detail}, {points} points, {row.Wins} wins",
            row.SubjectId);
    }
}
