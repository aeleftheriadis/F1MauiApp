using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Domain;
using F1App.Telemetry.Regulations;
using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>One regulation document, pre-formatted for the list.</summary>
public sealed record RegulationRow(string Title, string Meta, string Date, string AccessibleText, Uri Link);

/// <summary>One season's documents, in the shape a grouped list needs.</summary>
public sealed class RegulationSeason : List<RegulationRow>
{
    /// <summary>Groups one season's rows under the season's own label.</summary>
    /// <param name="header">What the group header says: the season, or that the page did not state one.</param>
    /// <param name="rows">The season's documents.</param>
    public RegulationSeason(string header, IEnumerable<RegulationRow> rows)
        : base(rows) => Header = header;

    /// <summary>The season, or the sentence that replaces it when the page did not say.</summary>
    public string Header { get; }
}

/// <summary>The FIA regulations library as a reading list, newest season first.</summary>
/// <remarks>
/// Titles, dates and links only: the library carries no licence this app could find, so every row opens the FIA's own
/// PDF and no regulation text passes through here.
/// </remarks>
public sealed partial class RegulationsViewModel : ObservableObject
{
    private readonly FiaRegulationsClient _client;

    /// <summary>Creates the view model.</summary>
    /// <param name="client">Reader for the FIA regulations library.</param>
    public RegulationsViewModel(FiaRegulationsClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        _client = client;
        Status = string.Empty;
    }

    /// <summary>Documents grouped by season, newest season first.</summary>
    public ObservableCollection<RegulationSeason> Seasons { get; } = [];

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    /// <summary>Reads the library, from the client's day-long cache unless <paramref name="refresh"/>.</summary>
    /// <param name="refresh">Ignore the cache.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    public async Task LoadAsync(bool refresh, CancellationToken cancellationToken)
    {
        IsBusy = true;
        Status = "reading the FIA regulations library";

        try
        {
            switch (await _client.GetAsync(refresh, cancellationToken).ConfigureAwait(true))
            {
                case ImmutableArray<FiaRegulation> found:
                    Fill(found);
                    break;

                case HttpFailure failure:
                    Seasons.Clear();
                    Status = failure.StatusCode == 204
                        ? failure.Reason
                        : $"regulations unavailable ({failure.StatusCode}): {failure.Reason}";
                    break;

                case RateLimited limited:
                    Status = $"rate limited, retry in {limited.RetryAfterSeconds}s";
                    break;
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Fill(ImmutableArray<FiaRegulation> rows)
    {
        Seasons.Clear();

        var ordered = rows
            .OrderByDescending(static row => row.Season)
            .ThenByDescending(static row => row.Published ?? DateOnly.MinValue)
            .ThenBy(static row => row.Title, StringComparer.Ordinal);

        foreach (var season in ordered.GroupBy(static row => row.Season))
        {
            Seasons.Add(new RegulationSeason(
                season.Key > 0
                    ? season.Key.ToString(CultureInfo.InvariantCulture)
                    : "Season not stated",
                season.Select(ToRow)));
        }

        var filed = rows
            .Select(static row => row.Season)
            .Where(static season => season > 0)
            .ToArray();

        Status = filed.Length > 0
            ? string.Create(
                CultureInfo.InvariantCulture,
                $"{rows.Length} documents · {filed.Min()}–{filed.Max()} · fia.com")
            : string.Create(CultureInfo.InvariantCulture, $"{rows.Length} documents · fia.com");
    }

    private static RegulationRow ToRow(FiaRegulation regulation)
    {
        var meta = string.Join(
            " · ",
            new[] { regulation.Section, regulation.Issue.Length > 0 ? $"Iss {regulation.Issue}" : string.Empty }
                .Where(static part => part.Length > 0));

        var date = regulation.Published is { } published ? Dates.Day(published) : string.Empty;
        var spoken = regulation.Published is null ? "no publication date" : $"published {date}";

        return new RegulationRow(
            regulation.Title,
            meta,
            date,
            $"{regulation.Title}. {(meta.Length > 0 ? meta + ". " : string.Empty)}{spoken}. Opens the PDF at fia.com.",
            regulation.Link);
    }
}
