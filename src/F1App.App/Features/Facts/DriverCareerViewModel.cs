using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

namespace F1App.Features.Facts;

/// <summary>One line of a career sheet.</summary>
public sealed record CareerFactRow(string Label, string Value, string AccessibleText);

/// <summary>
/// One driver's career, in the terms the archive can count.
/// </summary>
/// <remarks>
/// Four small Jolpica reads, none paged. Nothing is estimated: a season the archive lacks is absent from the sheet,
/// and a field the source omits is absent too rather than filled with a zero.
/// </remarks>
public sealed partial class DriverCareerViewModel : ObservableObject
{
    private readonly JolpicaDriverCareerClient _client;
    private readonly DriverResultsService _results;
    private readonly SqliteFactsCache? _cache;
    private readonly TimeProvider _clock;

    public DriverCareerViewModel(
        JolpicaDriverCareerClient client,
        DriverResultsService results,
        SqliteFactsCache? cache,
        TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(clock);

        _client = client;
        _results = results;
        _cache = cache;
        _clock = clock;
        Headline = "driver";
        Subhead = string.Empty;
        Status = "no driver selected";
        ResultsStatus = "career results not loaded";
    }

    /// <summary>Jolpica's driver id for the sheet being shown.</summary>
    public string DriverId { get; private set; } = string.Empty;

    /// <summary>The name to show while the read is in flight.</summary>
    public ObservableCollection<CareerFactRow> Facts { get; } = [];

    /// <summary>Every race of the career, newest first, once someone asks for it.</summary>
    public ObservableCollection<CareerFactRow> Results { get; } = [];

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Subhead { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanLoadResults))]
    public partial bool IsLoadingResults { get; private set; }

    public bool CanLoadResults => !IsLoadingResults;

    /// <summary>Progress of the career read: three paged requests is a wait worth reporting.</summary>
    [ObservableProperty]
    public partial string ResultsStatus { get; set; }

    /// <summary>Sets which driver to show; the page calls this before loading.</summary>
    public void Select(string driverId, string displayName)
    {
        DriverId = driverId;
        Headline = displayName;
        Subhead = string.Empty;
        Facts.Clear();
        Results.Clear();
        Status = string.Empty;
        ResultsStatus = "career results not loaded";
    }

    /// <summary>Loads the career once.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (DriverId.Length == 0)
        {
            Status = "no driver selected";
            return;
        }

        IsBusy = true;
        Status = "reading career";

        try
        {
            var loaded = await _client.GetAsync(DriverId, cancellationToken).ConfigureAwait(true);

            if (loaded is not DriverCareer career)
            {
                Status = loaded switch
                {
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(loaded, "career"),
                    _ => "career unavailable",
                };
                return;
            }

            var withTitles = career with { TitleSeasons = await ReadTitlesAsync(career.Profile.Name, cancellationToken) };

            Headline = withTitles.Profile.Name;
            Subhead = Describe(withTitles.Profile);
            Fill(withTitles);
            Status = string.Create(
                CultureInfo.InvariantCulture,
                $"{career.Wins} wins · {career.TitleSeasons.Length} titles · {career.Seasons.Length} seasons · source Jolpica");
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Reads the whole career, a hundred rows per page, and lists it newest first. A second call after success does
    /// nothing, because the rows are already on screen.
    /// </summary>
    public async Task LoadResultsAsync(CancellationToken cancellationToken)
    {
        if (DriverId.Length == 0)
        {
            ResultsStatus = "no driver selected";
            return;
        }

        if (IsLoadingResults || Results.Count > 0)
        {
            return;
        }

        IsLoadingResults = true;
        ResultsStatus = "career results: starting";

        try
        {
            var fromCache = false;
            var loaded = await _results
                .GetAsync(DriverId, ReportProgress, cached => fromCache = cached, cancellationToken)
                .ConfigureAwait(true);

            if (loaded is not System.Collections.Immutable.ImmutableArray<CareerResultRow> rows)
            {
                ResultsStatus = loaded switch
                {
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(loaded, "career results"),
                    _ => "career results unavailable",
                };
                return;
            }

            Results.Clear();

            foreach (var row in rows.OrderByDescending(static race => race.Season).ThenByDescending(static race => race.Round))
            {
                var place = row.Position is { } position
                    ? position.ToString(CultureInfo.InvariantCulture)
                    : row.PositionText.Length > 0 ? row.PositionText : "—";

                var detail = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{row.Season} {row.RaceName} · {row.Constructor} · {row.Status}");

                Results.Add(new CareerFactRow(
                    place,
                    detail,
                    string.Create(CultureInfo.InvariantCulture,
                        $"{place}, {row.Season} {row.RaceName}, {row.Constructor}, {row.Status}")));
            }

            ResultsStatus = fromCache
                ? $"{rows.Length} races · cached"
                : string.Create(CultureInfo.InvariantCulture, $"{rows.Length} races");
        }
        finally
        {
            IsLoadingResults = false;
        }
    }

    private void ReportProgress(int done, int expected) =>
        ResultsStatus = string.Create(CultureInfo.InvariantCulture, $"career results: page {done} of {expected}");

    /// <summary>
    /// Seasons this driver won, from the cached champions list — no request.
    /// </summary>
    /// <remarks>
    /// Empty means "not known yet", which the sheet says rather than claiming nought titles: the champions cache is
    /// filled by the Facts screen, and a cross-season standings read does not exist on Jolpica.
    /// </remarks>
    private async Task<System.Collections.Immutable.ImmutableArray<int>> ReadTitlesAsync(
        string name,
        CancellationToken cancellationToken)
    {
        if (_cache is null)
        {
            return [];
        }

        try
        {
            var champions = await _cache
                .ReadChampionsAsync(_clock.GetUtcNow(), TimeSpan.FromDays(365), cancellationToken)
                .ConfigureAwait(true);

            return
            [
                .. champions
                    .Where(champion => string.Equals(champion.DriverName, name, StringComparison.OrdinalIgnoreCase))
                    .Select(static champion => champion.Season)
                    .Order(),
            ];
        }
        catch (Microsoft.Data.Sqlite.SqliteException)
        {
            // A cache that cannot be read is a missing fact, not a failed page.
            return [];
        }
    }

    private void Fill(DriverCareer career)
    {
        Facts.Clear();

        if (career.Profile.Code.Length > 0)
        {
            Add("code", career.Profile.Code);
        }

        if (career.Profile.Number is { } number)
        {
            Add("number", string.Create(CultureInfo.InvariantCulture, $"#{number}"));
        }

        if (career.Profile.Nationality.Length > 0)
        {
            Add("nationality", career.Profile.Nationality);
        }

        if (career.Profile.DateOfBirth is { } born)
        {
            Add("born", born.ToString("d MMM yyyy", CultureInfo.InvariantCulture));
        }

        Add("grands prix won", string.Create(CultureInfo.InvariantCulture, $"{career.Wins}"));

        // Titles are seasons whose final standing is 1, and the seasons are listed so the count can be checked.
        Add(
            "title seasons",
            career.TitleSeasons.Length == 0
                ? "not read (open Facts once to cache the champions)"
                : string.Join(", ", career.TitleSeasons.Select(static season => season.ToString(CultureInfo.InvariantCulture))));

        Add(
            "seasons",
            career.Seasons.Length == 0
                ? "none published"
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"{career.Seasons[0]}–{career.Seasons[^1]} ({career.Seasons.Length})"));
    }

    private void Add(string label, string value) =>
        Facts.Add(new CareerFactRow(label, value, $"{label}: {value}"));

    private static string Describe(DriverProfile profile)
    {
        var parts = new List<string>(3);

        if (profile.Code.Length > 0)
        {
            parts.Add(profile.Code);
        }

        if (profile.Number is { } number)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"#{number}"));
        }

        if (profile.Nationality.Length > 0)
        {
            parts.Add(profile.Nationality);
        }

        return string.Join(" · ", parts);
    }
}
