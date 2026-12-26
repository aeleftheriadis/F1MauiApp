# Jolpica availability cache for alpha users

**Status:** Design approved 2026-12-06 for all alpha users. See the [implementation plan](../plans/2026-12-06-jolpica-alpha-cache.md). This is not approval to deploy or enable routing.

> **Rollout update:** The all-alpha pilot below was superseded by [private enrollment](../plans/2026-12-13-jolpica-private-alpha-access.md) and [Actions refresh](../plans/2026-12-17-jolpica-actions-cutover.md). Public `JOLPICA_CACHE_ORIGIN` stays unset; anonymous Worker reads return `401`.

## Goal and scope

Keep selected Jolpica calendars, race classifications and driver/constructor standings available through short upstream outages, with no account or credential for app users. Pilot the current season's calendar and standings and a bounded set of recent published classifications. Use the existing direct path for other seasons, rounds and endpoints. No OpenF1, Blacktop, F1 artwork, archive backfill or lap chart traffic goes through this Worker.

## Approaches

- **Scheduled read-only cache (recommended).** A separate Cloudflare Worker serves a bounded set of snapshots. A scheduled refresh, not public demand, determines Jolpica request volume. Cold or uncovered requests go direct. Smaller coverage than a general proxy, but a predictable upstream budget.
- **Fetch on cache miss.** Covers more history, but public traffic determines demand. Requires a shared limiter across isolates, duplicate-fill coordination and more failure handling. Defer unless demand measurements warrant it.
- **Extend the existing personal Blacktop Worker.** Less deployment setup, but couples the public path to an unrelated keyed service and rollback. Keep the two separate.

## Proposed behavior

- The scheduled path refreshes a fixed policy set through `https://api.jolpi.ca/ergast/f1/`: current calendar, both standings and recent race classifications selected from previously published calendar rounds. Bound the total rows/bytes, requests per run and refresh concurrency. Respect Jolpica's published 4/s and 500/hour anonymous limits, allow headroom, and stop refresh on a throttle for at least its `Retry-After`. No arbitrary URL or public force-refresh route.
- Store the original successful JSON and fetch timestamp in a separate KV namespace, only after validating the route-specific payload. Empty, malformed, throttled or failed reads never overwrite a good snapshot. Serve stale data only within an explicit maximum age; include source and fetch time. A missing or expired snapshot says **cache miss**, not **not published**.
- In a configured alpha build, use the cache only for supported reads and retain the existing SQLite path and provider gates. Label stale responses in visible and accessible text, e.g. “Jolpica standings · last updated 3 hours ago.” Propagate the original fetch time and do not promote a stale result to fresh local data. On a miss, Worker error or timeout, make at most one fallback call into the existing direct read path; never retry the Worker in a loop. Retain usable local data if the direct provider also fails. Disabling the endpoint restores direct-only behavior without a data migration.
- Display attribution to Jolpica, link to the source and CC BY-NC-SA 4.0, identify any modifications, and respect ShareAlike where applicable. No charges for data or access. The data terms apply independently of the app's code license. Verify the terms again before rollout.

## Verification and release gate

- Test fresh hit, bounded stale hit, cold miss and expiry; confirm invalid/empty refreshes preserve the last good snapshot and published time. Verify many public reads cannot trigger any upstream fetches, and a throttled refresh respects its delay.
- Verify app output matches the existing direct parsing for covered responses, including identifiers; simulate Worker loss and confirm direct/offline fallback and accessible stale text. Measure availability under injected upstream failures, warm/cold latency, and upstream request counts against the direct path. Check usage and remaining quota before default-enabling the Worker in alpha.
- Keep existing §T.1 acceptance separate; do not activate the cache for alpha users until approval, deployment verification and an exercised rollback path. Exact freshness windows, season/round bounds, refresh pacing and measurable rollout thresholds belong in the implementation plan.

References: [Jolpica terms](https://github.com/jolpica/jolpica-f1/blob/main/TERMS.md) (updated 2026-12-05), [rate limits](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md), [Cloudflare Cron Triggers](https://developers.cloudflare.com/workers/configuration/cron-triggers/), [KV consistency](https://developers.cloudflare.com/kv/reference/faq/).
