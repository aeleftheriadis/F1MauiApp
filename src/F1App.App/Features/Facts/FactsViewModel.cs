using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Telemetry.Facts;
using F1App.Theme;

namespace F1App.Features.Facts;

/// <summary>One champions row, pre-formatted.</summary>
public sealed record ChampionRow(string Season, string Driver, string Team, string Numbers, string AccessibleText);

/// <summary>The champions wall.</summary>
public sealed partial class FactsViewModel : ObservableObject
{
    private readonly ChampionsService _service;

    public FactsViewModel(ChampionsService service)
    {
        ArgumentNullException.ThrowIfNull(service);

        _service = service;
        Status = string.Empty;
    }

    /// <summary>Champions, newest season first.</summary>
    public ObservableCollection<ChampionRow> Champions { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FooterStatus))]
    public partial string Status { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FooterStatus))]
    public partial string SnapshotSource { get; private set; } = string.Empty;

    public string FooterStatus => SnapshotSource.Length == 0 ? Status : $"{Status} · {SnapshotSource}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsColdLoading))]
    public partial bool IsBusy { get; set; }

    public bool IsColdLoading => IsBusy && Champions.Count == 0;

    /// <summary>Loads the champions list, using the service cache unless <paramref name="force"/> is set.</summary>
    public async Task LoadAsync(bool force, CancellationToken cancellationToken)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Status = "loading champions";

        try
        {
            var snapshot = await _service.GetAsync(force, cancellationToken).ConfigureAwait(true);

            var rows = snapshot.Champions.OrderByDescending(static entry => entry.Season).Select(BuildRow).ToArray();
            if (!Champions.SequenceEqual(rows))
            {
                Champions.Clear();
                foreach (var row in rows)
                {
                    Champions.Add(row);
                }
            }

            SnapshotSource = rows.Length == 0 ? string.Empty : $"source Jolpica · cached {Dates.DayTime(snapshot.FetchedAt)}";
            Status = snapshot.Problem is { Length: > 0 } problem
                ? problem
                : $"{Champions.Count} seasons";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            Status = $"facts unreachable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static ChampionRow BuildRow(F1App.Domain.SeasonChampion champion)
    {
        var numbers = string.Create(CultureInfo.InvariantCulture, $"{champion.Points:F0} pts · {champion.Wins} wins");
        return new ChampionRow(
            string.Create(CultureInfo.InvariantCulture, $"{champion.Season}"),
            champion.DriverName,
            champion.ConstructorName,
            numbers,
            $"{champion.Season} world champion: {champion.DriverName} for {champion.ConstructorName}, {numbers}");
    }
}
