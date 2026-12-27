using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using F1App.Telemetry.News;

namespace F1App.Features.News;

/// <summary>A headline prepared for display.</summary>
public sealed record NewsRow(string Title, string Source, string Age, string Kind, Uri Link)
{
    /// <summary>One sentence for the screen reader: what it is, who published it, how old it is.</summary>
    public string AccessibleText => $"{Title}. {Source}, {Age} old.";
}

/// <summary>Merged headlines from the public feeds.</summary>
public sealed partial class NewsViewModel : ObservableObject
{
    private readonly NewsService _service;
    private readonly TimeProvider _timeProvider;

    public NewsViewModel(NewsService service, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _service = service;
        _timeProvider = timeProvider;

        Status = string.Empty;
    }

    /// <summary>Headlines, newest first.</summary>
    public ObservableCollection<NewsRow> Items { get; } = [];

    [ObservableProperty]
    public partial string Status { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsColdLoading))]
    public partial bool IsBusy { get; set; }

    public bool IsColdLoading => IsBusy && Items.Count == 0;

    private string _snapshotCaption = string.Empty;

    /// <summary>Refreshes the merged feed. Headlines only; article bodies stay with the publisher.</summary>
    public async Task RefreshAsync(bool force, int max, CancellationToken cancellationToken)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Status = Items.Count == 0 ? "fetching feeds" : $"fetching feeds · {_snapshotCaption}";

        try
        {
            var snapshot = await _service.GetLatestAsync(max, force, cancellationToken).ConfigureAwait(true);
            var now = _timeProvider.GetUtcNow();

            if (snapshot.Items.IsEmpty && !snapshot.Failures.IsDefaultOrEmpty && Items.Count > 0)
            {
                Status = $"showing previous headlines · {_snapshotCaption} · every feed failed: {string.Join(", ", snapshot.Failures)}";
                return;
            }

            Items.Clear();

            foreach (var item in snapshot.Items)
            {
                Items.Add(new NewsRow(
                    item.Title,
                    item.Source,
                    Describe(item.Published, now),
                    item.Kind.ToString().ToLowerInvariant(),
                    item.Link));
            }

            var count = Items.Count;
            _snapshotCaption = $"{count} headlines · {snapshot.FetchedAt.ToLocalTime():HH:mm}";

            Status = snapshot.Failures.IsDefaultOrEmpty
                ? _snapshotCaption
                : count > 0
                    ? $"{Items.Count} headlines · unavailable: {string.Join(", ", snapshot.Failures)}"
                    : $"every feed failed: {string.Join(", ", snapshot.Failures)}";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            var problem = $"feeds unreachable: {F1App.Telemetry.Providers.FetchStatus.DescribeException(exception)}";
            Status = Items.Count == 0 ? problem : $"showing previous headlines · {_snapshotCaption} · {problem}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string Describe(DateTimeOffset? published, DateTimeOffset now)
    {
        if (published is null)
        {
            return "undated";
        }

        var age = now - published.Value;

        return age.TotalMinutes < 60
            ? $"{(int)Math.Max(1, age.TotalMinutes)}m"
            : age.TotalHours < 24
                ? $"{(int)age.TotalHours}h"
                : $"{(int)age.TotalDays}d";
    }
}
