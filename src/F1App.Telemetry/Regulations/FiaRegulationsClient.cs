using System.Collections.Immutable;
using System.Net;
using F1App.Domain;

namespace F1App.Telemetry.Regulations;

/// <summary>Fetches the FIA regulations library, one anonymous page, into rows of titles, dates and PDF links.</summary>
/// <remarks>
/// <para>
/// One request returns the decade the library lists (measured 2026-11-29: 2018 to 2027 in one response), so a
/// refresh costs a single call and the result is kept for a day - the FIA republishes an issue at most weekly. The
/// page is server-rendered: no key, no account, no script.
/// </para>
/// <para>
/// No licence could be found for the library (its legal-notice page answers 404), so this reads only what the page
/// says about each document - title, section, issue, date and the PDF's address. Regulation text is never fetched
/// or reproduced; the app opens the FIA's own PDF in the browser.
/// </para>
/// </remarks>
public sealed class FiaRegulationsClient
{
    /// <summary>The library page for the FIA Formula One World Championship category.</summary>
    public const string LibraryUrl = "https://www.fia.com/regulation/category/110";

    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

    private readonly HttpClient _http;
    private readonly RequestGate _gate;
    private readonly TimeProvider _clock;
    private ImmutableArray<FiaRegulation> _cached = [];
    private DateTimeOffset _cachedAt = DateTimeOffset.MinValue;

    /// <summary>Creates the client over the shared HTTP client and the library's own gate.</summary>
    /// <param name="http">Transport.</param>
    /// <param name="gate">The library's request gate.</param>
    /// <param name="clock">Clock used for the cache's age.</param>
    public FiaRegulationsClient(HttpClient http, RequestGate gate, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(gate);
        ArgumentNullException.ThrowIfNull(clock);

        _http = http;
        _gate = gate;
        _clock = clock;
    }

    /// <summary>The library's rows in page order, or the reason it could not be read.</summary>
    /// <param name="refresh">Ignore the day-long cache.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<FetchResult<ImmutableArray<FiaRegulation>>> GetAsync(
        bool refresh,
        CancellationToken cancellationToken)
    {
        if (!refresh && !_cached.IsDefaultOrEmpty && _clock.GetUtcNow() - _cachedAt < CacheTtl)
        {
            return _cached;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        using var response = await _http
            .GetAsync(LibraryUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var backoff = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(1);
            _gate.Penalize(backoff);
            return new RateLimited((int)backoff.TotalSeconds);
        }

        if (!response.IsSuccessStatusCode)
        {
            return new HttpFailure((int)response.StatusCode, response.ReasonPhrase ?? "request failed");
        }

        var html = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var rows = FiaRegulationsReader.Read(html);

        // Scraping a page that can be restyled: no rows means the markup changed shape, not that the library is
        // empty, so it is reported as such instead of throwing or handing the screen zero rows.
        if (rows.IsDefaultOrEmpty)
        {
            return new HttpFailure(502, "the regulations page changed shape: no document rows were found");
        }

        _cached = rows;
        _cachedAt = _clock.GetUtcNow();

        return rows;
    }
}
