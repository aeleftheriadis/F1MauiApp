using System.Collections.Immutable;
using F1App.Domain;

namespace F1App.Telemetry.Facts;

/// <summary>
/// Fetches the classifications behind the record book's podium and fastest-lap tables, one archive season at a time.
/// </summary>
/// <remarks>
/// <para>
/// Explicit, not part of <see cref="RaceVaultService.SyncAsync"/>: the full pass is 303 pages over the 77 seasons
/// 1950–2026 (measured 2026-11-29), about 38 minutes at the shared Jolpica gate, and the archive sync must not make
/// a reader wait that long. The caller states how much of the vault is covered before it starts.
/// </para>
/// <para>
/// Resumable: each season is written in one transaction, so a stored season is never re-read and a failed or
/// cancelled run picks up at the next missing one. It reuses <see cref="JolpicaSeasonResultsClient"/> and the
/// <c>season_results</c> table, which already carry the podium position and the fastest-lap rank: there is no second
/// table and no second endpoint.
/// </para>
/// </remarks>
public sealed class SeasonRecordsBackfill : IDisposable
{
    private readonly JolpicaSeasonResultsClient _client;
    private readonly SqliteFactsCache? _cache;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _runLock = new(1, 1);

    /// <summary>Creates the backfill; a null <paramref name="cache"/> leaves nothing to resume from or write to.</summary>
    public SeasonRecordsBackfill(
        JolpicaSeasonResultsClient client,
        SqliteFactsCache? cache,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _client = client;
        _cache = cache;
        _timeProvider = timeProvider;
    }

    /// <summary>Vault seasons whose classifications are not stored yet, newest first; empty without a cache.</summary>
    public async Task<ImmutableArray<int>> MissingSeasonsAsync(CancellationToken cancellationToken)
    {
        if (_cache is null)
        {
            return [];
        }

        var vault = await _cache.ReadSeasonsAsync(cancellationToken).ConfigureAwait(false);
        var stored = (await _cache
            .ReadSeasonResultSeasonsAsync(cancellationToken)
            .ConfigureAwait(false)).ToHashSet();

        return
        [
            .. vault
                .Select(static row => row.Season)
                .Where(season => !stored.Contains(season))
                .OrderByDescending(static season => season),
        ];
    }

    /// <summary>Fetches every missing season, writing each one as it lands, and reports progress per season.</summary>
    /// <returns>The first failure, an unpublished season if any remain, or <see langword="null"/> when all landed.</returns>
    public async Task<string?> BackfillAsync(
        IProgress<VaultSyncProgress>? progress,
        CancellationToken cancellationToken)
    {
        if (_cache is null)
        {
            return "records backfill needs the cache";
        }

        await _runLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var missing = await MissingSeasonsAsync(cancellationToken).ConfigureAwait(false);
            var done = 0;
            var rows = 0;
            string? unpublished = null;

            foreach (var season in missing)
            {
                var loaded = await _client.GetSeasonResultsAsync(season, cancellationToken).ConfigureAwait(false);

                if (loaded is not ImmutableArray<RaceResultRow> found)
                {
                    return loaded switch
                    {
                        RateLimited limited => $"season {season}: rate limited, retry in {limited.RetryAfterSeconds}s",
                        HttpFailure failure => $"season {season}: {failure.StatusCode}",
                        _ => $"season {season}: unexpected provider result",
                    };
                }

                if (found.IsEmpty)
                {
                    unpublished ??= $"classifications not published for {season}";
                }
                else
                {
                    await _cache
                        .WriteSeasonResultsAsync(season, found, _timeProvider.GetUtcNow(), cancellationToken)
                        .ConfigureAwait(false);
                    rows += found.Length;
                }

                progress?.Report(new VaultSyncProgress(done + 1, missing.Length, rows));
                done++;
            }

            return unpublished;
        }
        finally
        {
            _runLock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _runLock.Dispose();
}
