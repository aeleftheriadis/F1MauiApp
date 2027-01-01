using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Facts;
using F1App.Telemetry.Providers;

namespace F1App.Features.Facts;

/// <summary>
/// One team's record, aggregated over every name it raced under.
/// </summary>
/// <remarks>
/// The names are part of the answer, not decoration: Jolpica keeps one id per name, so a title or win count only makes
/// sense next to the names it was summed across. Titles come from the cached champions, because the API has no
/// cross-season constructor standings either.
/// </remarks>
public sealed partial class TeamCareerViewModel : ObservableObject
{
    private readonly JolpicaTeamCareerClient _client;
    private readonly SqliteFactsCache? _cache;
    private readonly TimeProvider _clock;

    public TeamCareerViewModel(JolpicaTeamCareerClient client, SqliteFactsCache? cache, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(clock);

        _client = client;
        _cache = cache;
        _clock = clock;
        Headline = "team";
        Subhead = string.Empty;
        Status = "no team selected";
    }

    /// <summary>Jolpica's constructor id the sheet was opened with.</summary>
    public string ConstructorId { get; private set; } = string.Empty;

    public ObservableCollection<CareerFactRow> Facts { get; } = [];

    [ObservableProperty]
    public partial string Headline { get; set; }

    [ObservableProperty]
    public partial string Subhead { get; set; }

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>Sets which team to show; the page calls this before loading.</summary>
    public void Select(string constructorId, string displayName)
    {
        ConstructorId = constructorId;
        Headline = displayName;
        Subhead = string.Empty;
        Facts.Clear();
        Status = string.Empty;
    }

    /// <summary>Loads the record once.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (ConstructorId.Length == 0)
        {
            Status = "no team selected";
            return;
        }

        IsBusy = true;
        Status = "reading record";

        try
        {
            var loaded = await _client.GetAsync(ConstructorId, cancellationToken).ConfigureAwait(true);

            if (loaded is not TeamCareer career)
            {
                Status = loaded switch
                {
                    NothingPublished or HttpFailure or RateLimited => FetchStatus.Describe(loaded, "team record"),
                    _ => "team record unavailable",
                };
                return;
            }

            var titles = await ReadTitlesAsync(career.Lineage, cancellationToken);

            Headline = career.Name;
            Subhead = career.Lineage.Established > 0
                ? string.Create(CultureInfo.InvariantCulture, $"{career.Nationality} · records since {career.Lineage.Established}")
                : career.Nationality;
            Fill(career, titles);
            Status = string.Create(
                CultureInfo.InvariantCulture,
                $"{career.Wins} wins · {titles.Length} titles · {career.Lineage.Members.Length} names · source Jolpica");
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Seasons this team won, from the cached champions — no request.
    /// </summary>
    /// <remarks>
    /// Matched on the published names of the lineage, which is why the table carries them. Empty means "not known yet",
    /// so the sheet says that rather than printing nought titles.
    /// </remarks>
    private async Task<System.Collections.Immutable.ImmutableArray<int>> ReadTitlesAsync(
        TeamLineageEntry lineage,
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

            var names = lineage.Members
                .Select(static member => member.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return
            [
                .. champions
                    .Where(champion => names.Contains(champion.ConstructorName))
                    .Select(static champion => champion.Season)
                    .Order(),
            ];
        }
        catch (Microsoft.Data.Sqlite.SqliteException)
        {
            return [];
        }
    }

    private void Fill(TeamCareer career, System.Collections.Immutable.ImmutableArray<int> titles)
    {
        Facts.Clear();

        if (career.Nationality.Length > 0)
        {
            Add("nationality", career.Nationality);
        }

        if (career.Lineage.Established > 0)
        {
            Add("since", career.Lineage.Established.ToString(CultureInfo.InvariantCulture));
        }

        if (career.Lineage.Members.Length > 1)
        {
            Add("raced as", string.Join(" → ", career.Lineage.Members.Select(static member => member.Name)));
        }

        Add("grands prix won", string.Create(CultureInfo.InvariantCulture, $"{career.Wins}"));

        Add(
            "title seasons",
            titles.Length == 0
                ? "not read (open Facts once to cache the champions)"
                : string.Join(", ", titles.Select(static season => season.ToString(CultureInfo.InvariantCulture))));
    }

    private void Add(string label, string value) =>
        Facts.Add(new CareerFactRow(label, value, $"{label}: {value}"));
}
