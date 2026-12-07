using System.Collections.Immutable;
using F1App.Domain;
using F1App.Telemetry.Providers;

namespace F1App.Telemetry.Facts;

/// <summary>
/// A season's retirements by cause, read from the same cached classifications the teammate duel uses.
/// </summary>
/// <remarks>
/// No new endpoint and no new table: the season-results client already carries every row's published status, and that
/// read is cached for a day. A season never read before costs its five paged requests; after that this is local.
/// </remarks>
public sealed class SeasonStatusService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

    private readonly JolpicaSeasonResultsClient _client;
    private readonly SqliteFactsCache? _cache;
    private readonly TimeProvider _clock;

    /// <summary>Creates the service.</summary>
    /// <param name="client">Paged season-results reader.</param>
    /// <param name="cache">Persistence, or null to always read the network.</param>
    /// <param name="clock">Clock used for the cache's age.</param>
    public SeasonStatusService(JolpicaSeasonResultsClient client, SqliteFactsCache? cache, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(clock);

        _client = client;
        _cache = cache;
        _clock = clock;
    }

    /// <summary>The season's status split, from the cache when it is still warm.</summary>
    /// <param name="season">Season.</param>
    /// <param name="force">Ignores the cache and re-reads the season.</param>
    /// <param name="fromCache">True when nothing was requested from the network.</param>
    /// <param name="cancellationToken">Cancels the read between pages.</param>
    public async Task<FetchResult<StatusFacts>> GetAsync(
        int season,
        bool force,
        Action<bool>? fromCache,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(season, 1950);

        if (_cache is not null && !force)
        {
            var stamp = await _cache
                .ReadSeasonResultsFetchedAtAsync(season, cancellationToken)
                .ConfigureAwait(false);

            if (stamp is { } fetchedAt && _clock.GetUtcNow() - fetchedAt < CacheTtl)
            {
                var cached = await _cache
                    .ReadSeasonResultsAsync(season, cancellationToken)
                    .ConfigureAwait(false);

                if (!cached.IsDefaultOrEmpty)
                {
                    fromCache?.Invoke(true);
                    return StatusSummary.From(cached);
                }
            }
        }

        var rows = await _client.GetSeasonResultsAsync(season, cancellationToken).ConfigureAwait(false);

        if (rows is not ImmutableArray<RaceResultRow> results)
        {
            return FetchResultForwarding.ForwardNonValue<ImmutableArray<RaceResultRow>, StatusFacts>(rows);
        }

        if (results.IsDefaultOrEmpty)
        {
            return new NothingPublished($"no classifications published for {season}");
        }

        fromCache?.Invoke(false);

        if (_cache is not null)
        {
            await _cache
                .WriteSeasonResultsAsync(season, results, _clock.GetUtcNow(), cancellationToken)
                .ConfigureAwait(false);
        }

        return StatusSummary.From(results);
    }
}
