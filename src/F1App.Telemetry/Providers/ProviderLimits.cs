namespace F1App.Telemetry.Providers;

/// <summary>
/// The free-tier budget of every provider, in one place.
/// </summary>
/// <remarks>
/// These numbers are quoted from each provider's own documentation and re-verified before being relied on.
/// They are referenced by the request gates (pacing) and by the resilience pipelines (retry and circuit
/// breaking), so a provider's budget cannot end up written twice and drift.
/// </remarks>
public static class ProviderLimits
{
    /// <summary>OpenF1 free tier: 30 requests per minute, and a burst of 3 is what the docs demonstrate.</summary>
    /// <remarks>
    /// Measured: a burst of five requests in a second returns 429 from OpenF1, so the pacing is not optional.
    /// </remarks>
    public const int OpenF1PerMinute = 30;

    /// <summary>Requests allowed back to back before the gate starts spacing them out.</summary>
    public const int OpenF1Burst = 3;

    /// <summary>Jolpica unauthenticated: 500 requests per hour sustained.</summary>
    /// <remarks>
    /// Published, not guessed: <c>jolpica/jolpica-f1/docs/rate_limits.md</c> ("Burst Limit: 4 requests per
    /// second, Sustained Limit: 500 requests per hour", checked 2026-11-22). The limits are per IP, so every
    /// Jolpica client shares one gate - two buckets would send twice the budget the provider counts.
    /// </remarks>
    public const int JolpicaPerHour = 500;

    /// <summary>Blacktop (ocblacktop.com): 60 requests per minute and 7 500 per month on the free plan.</summary>
    /// <remarks>
    /// Read from the response headers, not from marketing: every answer carries <c>x-ratelimit-limit: 60</c>,
    /// <c>x-ratelimit-remaining</c>, <c>x-ratelimit-limit-month: 7500</c> and <c>x-ratelimit-reset-month</c>
    /// (measured 2026-11-28). The monthly figure is the binding one for a background sync, so it is named here
    /// rather than left in a comment.
    /// </remarks>
    public const int BlacktopPerMinute = 60;

    /// <summary>Requests allowed back to back before the gate spaces them: a tenth of the minute budget.</summary>
    public const int BlacktopBurst = 6;

    /// <summary>Requests per calendar month on the free plan; the gate cannot enforce this, the caller must.</summary>
    public const int BlacktopPerMonth = 7500;

    /// <summary>Wikimedia Commons asks clients to be conservative; this is deliberately low.</summary>
    public const int CommonsPerMinute = 30;

    /// <summary>RSS publishers vary wildly; one conservative bucket covers all of them.</summary>
    public const int NewsPerMinute = 20;

    /// <summary>The FIA regulations library publishes no rate limit at all; one screen load is one request.</summary>
    /// <remarks>
    /// Measured 2026-11-29: the library page answers an anonymous GET in full and documents no budget. Six a minute
    /// is well under what a hand-paced reader would send, and the client keeps the result for a day.
    /// </remarks>
    public const int FiaPerMinute = 6;

    /// <summary>
    /// Per-minute pacing that stays under the hourly cap: 8 x 60 = 480 requests an hour.
    /// </summary>
    /// <remarks>
    /// The gate paces per minute and the provider counts per hour, so the per-minute figure is derived
    /// from <see cref="JolpicaPerHour"/> with a margin rather than chosen.
    /// </remarks>
    public const int JolpicaPerMinute = 8;

    /// <summary>Burst allowed for each provider, matching the gate the client builds.</summary>
    public const int JolpicaBurst = 4;

    /// <summary>Burst allowed for Wikimedia Commons.</summary>
    public const int CommonsBurst = 2;

    /// <summary>Burst allowed for the news feeds.</summary>
    public const int NewsBurst = 10;

    /// <summary>Burst allowed for the FIA regulations library.</summary>
    public const int FiaBurst = 2;

    /// <summary>How many times a transient failure is retried before it is reported.</summary>
    public const int RetryAttempts = 3;

    /// <summary>First retry delay; each subsequent attempt doubles it, plus jitter.</summary>
    public static readonly TimeSpan RetryBaseDelay = TimeSpan.FromSeconds(2);

    /// <summary>Failures in a row that open the circuit before a provider is asked again.</summary>
    public const int CircuitBreakerFailures = 5;

    /// <summary>How long the circuit stays open once it trips.</summary>
    public static readonly TimeSpan CircuitBreakerDuration = TimeSpan.FromSeconds(30);
}
