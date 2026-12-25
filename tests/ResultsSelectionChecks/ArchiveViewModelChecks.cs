using System.Globalization;
using System.Net;
using F1App.Features.Archive;
using F1App.Telemetry;
using F1App.Telemetry.Facts;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

internal static class ArchiveViewModelChecks
{
    public static async Task ArchiveDoesNotClaimNoMatchesBeforeFirstRead()
    {
        using var http = new HttpClient(new ResultsTransport());
        using var vault = Vault(http);
        var archive = new ArchiveViewModel(vault, null, TimeProvider.System);
        CheckUnknownVault(archive, "before first read");
        await archive.LoadAsync(default);
    }

    public static async Task ArchiveLoadRejectsReentryFromStartupStatus()
    {
        using var http = new HttpClient(new ResultsTransport());
        using var vault = Vault(http);
        var archive = new ArchiveViewModel(vault, null, TimeProvider.System);
        Task? reentrantLoad = null;
        var attempted = false;
        var loadStarts = 0;
        archive.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ArchiveViewModel.IsBusy) && archive.IsBusy)
            {
                loadStarts++;
            }
            else if (!attempted && args.PropertyName == nameof(ArchiveViewModel.Status) && archive.Status == "Reading the archive…")
            {
                attempted = true;
                reentrantLoad = archive.LoadAsync(default);
            }
        };

        await archive.LoadAsync(default);

        // The cache-less vault can finish synchronously even if the second load passes the guard.
        Check(reentrantLoad is { IsCompletedSuccessfully: true } && loadStarts == 1,
            $"Expected the status subscriber's load to return without starting; observed {loadStarts} load starts");
    }

    public static async Task ArchiveInitialReadDefersEmptyStateUntilFiltersHaveData()
    {
        var seed = RaceArchiveSeed.LoadBundled() ?? throw new InvalidOperationException("Missing bundled archive seed");
        using var http = new HttpClient(new ResultsTransport());
        using var vault = Vault(http, seed);
        var archive = new ArchiveViewModel(vault, null, TimeProvider.System);
        var readStarted = false;
        var readingCaptionPublished = false;
        archive.PropertyChanged += (_, args) =>
        {
            // Observe the synchronous loading transition before SQLite or a seed can yield a snapshot.
            if (args.PropertyName == nameof(ArchiveViewModel.IsBusy) && archive.IsBusy)
            {
                readStarted = true;
                archive.SearchText = "not a race in the archive";
                archive.DecadeIndex = -1;
                CheckUnknownVault(archive, "after filter edits at the start of the first read");
            }
            else if (args.PropertyName == nameof(ArchiveViewModel.Status) && archive.Status == "Reading the archive…")
            {
                readingCaptionPublished = true;
                Check(!archive.IsSyncing, "The local read used download progress");
            }
        };

        await archive.LoadAsync(default);

        Check(readingCaptionPublished, "The local read did not publish its loading caption");
        Check(readStarted && !archive.IsBusy && !archive.IsSyncing && archive.Races.Count == 0
            && !archive.CanDownload && archive.EmptyTitle == "No races match"
            && archive.EmptyMessage.Contains("Try another search", StringComparison.Ordinal),
            "A genuine filtered zero did not settle with search guidance and no download offer");
        archive.SearchText = string.Empty;
        Check(archive.Races.Count == seed.Races.Length && archive.Races.All(static row => row.IsSeeded),
            "Clearing the search did not restore the seeded races");
    }

    public static async Task ArchiveEmptyVaultOffersDownloadAfterReading()
    {
        using var http = new HttpClient(new ResultsTransport());
        using var vault = Vault(http);
        var archive = new ArchiveViewModel(vault, null, TimeProvider.System);

        await archive.LoadAsync(default);

        Check(!archive.IsBusy && !archive.IsSyncing && archive.Races.Count == 0 && archive.CanDownload
            && archive.EmptyTitle == "The archive is empty"
            && archive.EmptyMessage.Contains("kept on this device", StringComparison.Ordinal)
            && archive.Status == "archive not synced yet",
            "A confirmed empty vault did not keep its explanation and download action");
    }

    public static async Task ArchiveFailedInitialReadCanRecoverOnRetry()
    {
        using var http = new HttpClient(new ResultsTransport());
        var time = new FixtureClock(1949); // No seasons are due, so the retry only reads the local vault.
        using var vault = Vault(http, cache: new SqliteFactsCache(":memory:"), time: time);
        var archive = new ArchiveViewModel(vault, null, time);
        await archive.LoadAsync(new CancellationToken(canceled: true));

        var failure = archive.Status;
        Check(!archive.IsBusy && !archive.IsSyncing && failure == "archive unreachable: TaskCanceledException",
            $"Initial read did not settle with the existing failure reason: '{failure}'");
        CheckUnknownVault(archive, "after a failed initial read");
        archive.SearchText = "Silverstone";
        CheckUnknownVault(archive, "after a filter edit following a failed initial read");
        Check(archive.Status == failure, "A filter edit replaced the failure before a vault was read");

        await archive.LoadAsync(default);

        Check(!archive.IsBusy && !archive.IsSyncing && archive.Races.Count == 0 && archive.CanDownload
            && archive.EmptyTitle == "The archive is empty" && archive.Status == "archive not synced yet",
            $"Retry did not replace the failure with a confirmed empty vault: '{archive.Status}'");
    }

    public static async Task ArchiveDownloadKeepsSeedRowsAndReportsProgressAndRefusal()
    {
        var seed = RaceArchiveSeed.LoadBundled() ?? throw new InvalidOperationException("Missing bundled archive seed");
        var time = new FixtureClock(seed.Through.Year + 1);
        var database = $"file:archive-{Guid.NewGuid():N}?mode=memory&cache=shared";
        await using var anchor = new SqliteConnection($"Data Source={database};Pooling=False");
        await anchor.OpenAsync();
        using var transport = new ArchiveDownloadTransport(seed.Through);
        using var http = new HttpClient(transport);
        using var vault = Vault(http, seed, new SqliteFactsCache(database), time);
        var archive = new ArchiveViewModel(vault, null, time);
        var progress = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        archive.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ArchiveViewModel.SyncCaption))
            {
                progress.TrySetResult();
            }
        };

        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var pending = archive.LoadAsync(cancellation.Token);
        try
        {
            await progress.Task.WaitAsync(cancellation.Token);
            Check(archive.IsBusy && archive.IsSyncing && !archive.CanDownload && !pending.IsCompleted
                && archive.SyncTitle == "Checking for newer races" && archive.SyncFraction == 0.5
                && archive.SyncCaption == "1 of 2 seasons · 1 races so far",
                $"Expected determinate download progress; got '{archive.SyncTitle}: {archive.SyncCaption}'");
            CheckSeedRows(archive, seed);
        }
        finally
        {
            transport.Refuse.TrySetResult();
            await pending;
        }

        Check(!archive.IsBusy && !archive.IsSyncing && !archive.CanDownload
            && archive.Status.Contains("HTTP 403", StringComparison.Ordinal),
            $"Download did not settle with its provider refusal: '{archive.Status}'");
        CheckSeedRows(archive, seed);
    }

    public static async Task ArchiveNormalisedToggleUsesCachedReadAndPreservesOfficialRecords()
    {
        var seed = RaceArchiveSeed.LoadBundled() ?? throw new InvalidOperationException("Missing bundled archive seed");
        var transport = new ResultsTransport();
        using var http = new HttpClient(transport);
        using var vault = Vault(http, seed);
        var archive = new ArchiveViewModel(vault, null, TimeProvider.System) { IsNormalisedPoints = true };

        Check(archive.NormalisedCoverageCaption == "normalised points unavailable until the archive is read",
            $"Normalised mode claimed a state before the first read: '{archive.NormalisedCoverageCaption}'");

        await archive.LoadAsync(default);

        var official = archive.Records.ToArray();
        Check(official.Any(static row => !row.IsSection) && transport.Requests.Count == 0,
            "The archive read or normalised toggle issued an unexpected request");
        Check(archive.IsNormalisedPoints && archive.NormalisedRecords.Count == 0
            && archive.NormalisedCoverageCaption.Contains("unavailable", StringComparison.Ordinal)
            && archive.NormalisedCoverageCaption.Contains("Grand Prix classifications", StringComparison.Ordinal),
            $"Missing cached classifications did not show the explicit unavailable state: '{archive.NormalisedCoverageCaption}'");

        archive.IsNormalisedPoints = false;
        archive.IsNormalisedPoints = true;

        Check(archive.Records.SequenceEqual(official), "Toggling normalised points changed the official record book");
        Check(transport.Requests.Count == 0, "Toggling normalised points issued a provider request");
        Check(archive.NormalisedRuleCaption.Contains("no fastest-lap point", StringComparison.Ordinal),
            "Normalised mode did not state the rule");
    }

    private static RaceVaultService Vault(HttpClient http, RaceArchiveSeed? seed = null,
        SqliteFactsCache? cache = null, TimeProvider? time = null) => new(
        new JolpicaRaceVaultClient(http, new RequestGate(TimeSpan.FromMilliseconds(1), TimeProvider.System, burst: 2)),
        cache, time ?? TimeProvider.System, NullLogger<RaceVaultService>.Instance, seed: seed);

    private static void CheckUnknownVault(ArchiveViewModel archive, string phase) => Check(
        archive.Races.Count == 0 && archive.EmptyTitle.Length == 0 && archive.EmptyMessage.Length == 0 && !archive.CanDownload,
        $"Unexpected empty state {phase}: '{archive.EmptyTitle}', '{archive.EmptyMessage}', download={archive.CanDownload}");

    private static void CheckSeedRows(ArchiveViewModel archive, RaceArchiveSeed seed) => Check(
        archive.Races.Count == seed.Races.Length && archive.Races.All(static row => row.IsSeeded)
        && archive.Records.Any(static row => !row.IsSection) && archive.SeedCredit.Contains(seed.Version, StringComparison.Ordinal),
        "The download did not retain the seed rows, records and attribution");

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private sealed class FixtureClock(int year) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(year, 1, 1, 0, 0, 0, TimeSpan.Zero);
    }

    private sealed class ArchiveDownloadTransport(DateOnly lastSeedDate) : HttpMessageHandler
    {
        public TaskCompletionSource Refuse { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var season = request.RequestUri!.Segments[^3];
            if (season == FormattableString.Invariant($"{lastSeedDate.Year + 1}/"))
            {
                await Refuse.Task.WaitAsync(cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            Check(season == FormattableString.Invariant($"{lastSeedDate.Year}/"), $"unexpected archive request: {request.RequestUri}");
            // A race at the seed boundary advances the download without replacing any bundled rows.
            var date = lastSeedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$$$"""
                    {"MRData":{"RaceTable":{"Races":[
                      {"round":"1","raceName":"Fixture race","date":"{{{{date}}}}","Results":[{"laps":"1"}]}
                    ]}}}
                    """),
            };
        }
    }
}
