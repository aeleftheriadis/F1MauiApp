using System.Collections.Immutable;
using System.Net;
using F1App.Domain;
using Microsoft.Extensions.Logging;

namespace F1App.Telemetry.Facts;

/// <summary>The vault the Archive screen shows: every race since 1950, with its record book.</summary>
public sealed record RaceVaultSnapshot(
    ImmutableArray<ArchivedRace> Races,
    VaultRecords Records,
    string? Problem)
{
    /// <summary>F1DB release tag, or null when only Jolpica data is present.</summary>
    public string? SeedVersion { get; init; }

    /// <summary>The newest race included in the F1DB seed.</summary>
    public DateOnly? SeedThrough { get; init; }

    /// <summary>Cached Grand Prix classification rows read with the vault, for the normalised-points view.</summary>
    public ImmutableArray<RaceResultRow> Classifications { get; init; } = [];
}

/// <summary>Progress of the one-off archive sync, reported per completed season.</summary>
public sealed record VaultSyncProgress(int SeasonsDone, int SeasonsTotal, int Races);

/// <summary>
/// Keeps every world-championship race since 1950 in SQLite and computes the record book from it.
/// </summary>
/// <remarks>
/// <para>
/// One request per season through <see cref="JolpicaRaceVaultClient"/>: about eighty for the whole
/// history, written season by season so a sync interrupted at 1970 resumes at 1970. Past seasons never
/// change and are fetched once; the current season refreshes daily, when its rows are a day old.
/// </para>
/// <para>
/// <see cref="LoadAsync"/> never touches the network: it reads the cache and computes the record book
/// from it. <see cref="SyncAsync"/> is the only method that fetches, and the screen decides when to
/// call it, so the archive opens instantly even while a sync is due.
/// </para>
/// </remarks>
public sealed class RaceVaultService : IDisposable
{
    private const int FirstSeason = 1950;
    private const int MaxParallelSeasons = 4;
    private static readonly TimeSpan CurrentSeasonTtl = TimeSpan.FromHours(24);

    /// <summary>The first season Jolpica publishes qualifying for; earlier "poles" would be invented.</summary>
    public const int FirstPoleSeason = 1994;

    private readonly JolpicaRaceVaultClient _client;
    private readonly JolpicaSeasonPolesClient? _poles;
    private readonly RaceArchiveSeed? _seed;
    private readonly SqliteFactsCache? _cache;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RaceVaultService> _logger;
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    /// <summary>Creates the service; a null <paramref name="cache"/> means no persistence and no syncing.</summary>
    public RaceVaultService(
        JolpicaRaceVaultClient client,
        SqliteFactsCache? cache,
        TimeProvider timeProvider,
        ILogger<RaceVaultService> logger,
        JolpicaSeasonPolesClient? poles = null,
        RaceArchiveSeed? seed = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _client = client;
        _poles = poles;
        _seed = seed;
        _cache = cache;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>Reads the vault from the cache and computes its record book. Never fetches.</summary>
    public async Task<RaceVaultSnapshot> LoadAsync(CancellationToken cancellationToken)
    {
        var races = _cache is null ? [] : await _cache.ReadRacesAsync(cancellationToken).ConfigureAwait(false);
        if (_seed is { } seed)
        {
            races = [.. seed.Races, .. races.Where(race => race.Date > seed.Through)];
        }

        var poles = _cache is null
            ? []
            : await _cache.ReadPolesAsync(cancellationToken).ConfigureAwait(false);

        // Podiums and fastest laps come from classifications already on disk, so this stays a local read.
        var classifications = _cache is null
            ? []
            : await _cache.ReadAllSeasonResultsAsync(cancellationToken).ConfigureAwait(false);

        return new RaceVaultSnapshot(
            races,
            ComputeRecords(races, poles, classifications),
            races.IsEmpty ? "archive not synced yet" : null)
        {
            SeedVersion = _seed?.Version,
            SeedThrough = _seed?.Through,
            Classifications = classifications,
        };
    }

    /// <summary>True when a season is missing from the cache or the current season is a day old.</summary>
    public async Task<bool> NeedsSyncAsync(CancellationToken cancellationToken)
    {
        if (_cache is null)
        {
            return false;
        }

        var seasons = await _cache.ReadSeasonsAsync(cancellationToken).ConfigureAwait(false);
        return !PendingSeasons(seasons).IsEmpty;
    }

    /// <summary>Fetches the missing or stale seasons, four at a time, and reports each one written.</summary>
    /// <returns>What went wrong, if anything; <c>null</c> when every season landed.</returns>
    public async Task<string?> SyncAsync(
        IProgress<VaultSyncProgress>? progress,
        CancellationToken cancellationToken)
    {
        await _syncLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var seasonsToFetch = await MissingSeasonsAsync(cancellationToken).ConfigureAwait(false);

            if (seasonsToFetch.Length == 0)
            {
                return null;
            }

            var done = 0;
            var races = 0;
            var failures = 0;
            string? firstFailure = null;

            using var seasonScan = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            try
            {
                await Parallel.ForEachAsync(
                    seasonsToFetch,
                    new ParallelOptions
                    {
                        MaxDegreeOfParallelism = MaxParallelSeasons,
                        CancellationToken = seasonScan.Token,
                    },
                    FetchSeasonAsync).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (seasonScan.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                return "Jolpica blocked the archive download (HTTP 403). Try again later.";
            }

            async ValueTask FetchSeasonAsync(int season, CancellationToken token)
            {
                var result = await _client.GetSeasonRacesAsync(season, token).ConfigureAwait(false);

                if (result is HttpFailure { StatusCode: (int)HttpStatusCode.Forbidden })
                {
                    // Every season uses the same endpoint; don't keep sending requests after access was denied.
                    await seasonScan.CancelAsync().ConfigureAwait(false);
                    return;
                }

                if (result is ImmutableArray<ArchivedRace> found && !found.IsEmpty && _cache is not null)
                {
                    // Written per season: an interrupted sync resumes where it stopped.
                    await _cache.WriteRacesAsync(season, found, _timeProvider.GetUtcNow(), token)
                        .ConfigureAwait(false);

                    var written = Interlocked.Add(ref races, found.Length);
                    var writtenSeasons = Interlocked.Increment(ref done);
                    progress?.Report(new VaultSyncProgress(writtenSeasons, seasonsToFetch.Length, written));
                    return;
                }

                if (result is ImmutableArray<ArchivedRace>)
                {
                    // An empty season: a future calendar placeholder. Not a failure, not written.
                    Interlocked.Increment(ref done);
                    return;
                }

                Interlocked.Increment(ref failures);
                Interlocked.CompareExchange(
                    ref firstFailure,
                    result switch
                    {
                        RateLimited limited => $"rate limited, retry in {limited.RetryAfterSeconds}s",
                        HttpFailure failure => $"season {season}: {failure.StatusCode}",
                        _ => "unexpected provider result",
                    },
                    null);
            }

            // Poles are a second, separate pass: qualifying is paginated and only exists from 1994, so it is fetched
            // per season and stamped per season, exactly like the winners above. A failure here does not fail the
            // archive - the record book simply shows no pole table.
            if (_poles is not null && _cache is not null)
            {
                var poleSeasons = await MissingPoleSeasonsAsync(cancellationToken).ConfigureAwait(false);

                foreach (var season in poleSeasons)
                {
                    var loaded = await _poles.GetSeasonPolesAsync(season, cancellationToken).ConfigureAwait(false);

                    if (loaded is ImmutableArray<SeasonPole> found)
                    {
                        await _cache
                            .WritePolesAsync(
                                season,
                                found.Select(static pole => (pole.Round, pole.Driver)),
                                _timeProvider.GetUtcNow(),
                                cancellationToken)
                            .ConfigureAwait(false);
                    }
                }

            }

            return failures == 0 ? null : $"{firstFailure}; {failures} of {seasonsToFetch.Length} seasons failed";
        }
        finally
        {
            _syncLock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _syncLock.Dispose();

    /// <summary>
    /// Races held on the same calendar day in earlier seasons, newest first.
    /// </summary>
    /// <remarks>
    /// Pure lookup over cached rows - no request, no invented anniversary: a day with no race in the vault
    /// returns an empty list and the screen says nothing rather than manufacturing an occasion.
    /// </remarks>
    public static ImmutableArray<ArchivedRace> OnThisDay(ImmutableArray<ArchivedRace> races, DateOnly today) =>
        races
            .Where(race => race.Date.Month == today.Month && race.Date.Day == today.Day && race.Date.Year < today.Year)
            .OrderByDescending(static race => race.Season)
            .ToImmutableArray();

    /// <summary>Computes the record book from the races and poles the vault holds.</summary>
    public static VaultRecords ComputeRecords(ImmutableArray<ArchivedRace> races) => ComputeRecords(races, []);

    /// <summary>Computes the record book, including poles where the provider publishes qualifying.</summary>
    /// <param name="races">Every race in the vault.</param>
    /// <param name="poles">Pole positions already synced; empty means "no qualifying data yet".</param>
    /// <param name="classifications">Synced classification rows; empty means podiums and fastest laps are not known.</param>
    public static VaultRecords ComputeRecords(
        ImmutableArray<ArchivedRace> races,
        ImmutableArray<(int Season, int Round, string Driver)> poles,
        ImmutableArray<RaceResultRow> classifications = default)
    {
        var seasons = races.Select(static race => race.Season).Distinct().Count();
        var driverWins = CountWins(races, static race => race.Winner, static winner => winner.Driver);
        var constructorWins = CountWins(races, static race => race.Constructor, static winner => winner.Constructor);

        var poleRecords = poles.IsEmpty
            ? []
            : poles
                .GroupBy(static pole => pole.Driver, StringComparer.Ordinal)
                .Select(static group => new PoleRecord(
                    group.Key,
                    group.Count(),
                    group.Min(static pole => pole.Season),
                    group.Max(static pole => pole.Season)))
                .OrderByDescending(static record => record.Poles)
                .ThenByDescending(static record => record.LastSeason)
                .ThenBy(static record => record.Driver, StringComparer.Ordinal)
                .ToImmutableArray();

        return new VaultRecords(
            races.Length,
            seasons,
            driverWins,
            constructorWins,
            poleRecords,
            FirstPoleSeason,
            CountFromClassifications(classifications, static row => row.Position is >= 1 and <= 3),
            CountFromClassifications(classifications, static row => row.FastestLapRank == 1),
            classifications.IsDefaultOrEmpty ? 0 : classifications.Min(static row => row.Season),
            classifications.IsDefaultOrEmpty
                ? 0
                : classifications.Select(static row => row.Season).Distinct().Count());
    }

    /// <summary>
    /// Counts how often each driver satisfied <paramref name="counts"/>, with the seasons spanned.
    /// </summary>
    /// <remarks>
    /// Podiums and fastest laps both come out of the classification rows the archive already syncs, so no extra endpoint
    /// is involved — only the seasons someone has actually synced. That is why the screen names the era instead of
    /// claiming all time.
    /// </remarks>
    private static ImmutableArray<PoleRecord> CountFromClassifications(
        ImmutableArray<RaceResultRow> rows,
        Func<RaceResultRow, bool> counts)
    {
        if (rows.IsDefaultOrEmpty)
        {
            return [];
        }

        var byDriver = new Dictionary<string, List<int>>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            if (!counts(row))
            {
                continue;
            }

            if (!byDriver.TryGetValue(row.DriverName, out var seasons))
            {
                seasons = [];
                byDriver[row.DriverName] = seasons;
            }

            seasons.Add(row.Season);
        }

        return byDriver
            .Select(static pair => new PoleRecord(pair.Key, pair.Value.Count, pair.Value.Min(), pair.Value.Max()))
            .OrderByDescending(static record => record.Poles)
            .ThenByDescending(static record => record.LastSeason)
            .ThenBy(static record => record.Driver, StringComparer.Ordinal)
            .ToImmutableArray();
    }

    private static ImmutableArray<WinRecord> CountWins(
        ImmutableArray<ArchivedRace> races,
        Func<ArchivedRace, string> name,
        Func<ArchiveWinner, string> sharedName)
    {
        var byName = new Dictionary<string, List<int>>(StringComparer.Ordinal);

        foreach (var race in races)
        {
            var first = name(race);
            Add(first, race.Season);

            if (!race.CoWinners.IsDefaultOrEmpty)
            {
                var credited = new HashSet<string>(StringComparer.Ordinal) { first };
                foreach (var winner in race.CoWinners)
                {
                    var shared = sharedName(winner);
                    if (credited.Add(shared))
                    {
                        Add(shared, race.Season);
                    }
                }
            }
        }

        void Add(string key, int season)
        {
            if (!byName.TryGetValue(key, out var seasons))
            {
                seasons = [];
                byName[key] = seasons;
            }

            seasons.Add(season);
        }

        return byName
            .Select(static pair => new WinRecord(
                pair.Key,
                pair.Value.Count,
                pair.Value.Min(),
                pair.Value.Max()))
            .OrderByDescending(static record => record.Wins)
            .ThenByDescending(static record => record.LastSeason)
            .ThenBy(static record => record.Name, StringComparer.Ordinal)
            .ToImmutableArray();
    }

    /// <summary>Seasons whose qualifying has not been read yet, newest first.</summary>
    private async Task<ImmutableArray<int>> MissingPoleSeasonsAsync(CancellationToken cancellationToken)
    {
        var current = _timeProvider.GetUtcNow().Year;

        if (_cache is null)
        {
            return [];
        }

        var present = await _cache.ReadPoleSeasonsAsync(cancellationToken).ConfigureAwait(false);
        var known = present.ToHashSet();
        var missing = new List<int>();

        for (var season = current; season >= FirstPoleSeason; season--)
        {
            if (!known.Contains(season))
            {
                missing.Add(season);
            }
        }

        return [.. missing];
    }

    private async Task<ImmutableArray<int>> MissingSeasonsAsync(CancellationToken cancellationToken)
    {
        var seasons = _cache is null ? [] : await _cache.ReadSeasonsAsync(cancellationToken).ConfigureAwait(false);
        return PendingSeasons(seasons);
    }

    private ImmutableArray<int> PendingSeasons(ImmutableArray<(int Season, DateTimeOffset FetchedAt)> seasons)
    {
        var now = _timeProvider.GetUtcNow();
        var bySeason = seasons.ToDictionary(static row => row.Season, static row => row.FetchedAt);
        var missing = ImmutableArray.CreateBuilder<int>();

        // The last seeded year may be incomplete, even after New Year's Day.
        for (var season = _seed?.Through.Year ?? FirstSeason; season <= now.Year; season++)
        {
            if (!bySeason.TryGetValue(season, out var fetched)
                || (season == now.Year && now - fetched > CurrentSeasonTtl))
            {
                missing.Add(season);
            }
        }

        return missing.ToImmutable();
    }
}
