# Jolpica cache pilot runbook

**Status (2026-12-06):** Local Worker and app integration implemented. No hosted namespace, deployment or alpha activation. The personal Blacktop Worker is separate. This pilot never serves OpenF1 or Formula 1 artwork.

## Staging checks before activation

1. Recheck the [Jolpica terms](https://github.com/jolpica/jolpica-f1/blob/main/TERMS.md) and [limits](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md). The pilot is anonymous and non-commercial; preserve the CC BY-NC-SA 4.0 data credit. See the [provider probe and Worker contract](../../tools/jolpica-cache/README.md).
2. With approval, use a distinct staging Worker name, HTTPS hostname, KV namespace bound as `JOLPICA_CACHE`, and SQLite-backed `JOLPICA_REFRESH` binding. Use a separate staging configuration with `crons = []` and fixture responses, not the all-zero local namespace. Verify status codes, age, attribution, KV convergence and refresh gate behavior in staging. Do not enable a real-upstream schedule until the owner approves recovery and separate real-upstream verification; enabling it sends upstream requests even with no alpha clients. Measure the Cloudflare budget and Jolpica reachability only after that approval.
3. Build a private verification candidate with `-p:JolpicaCacheOrigin=https://<staging-host>/`. The origin is public, not a secret. The URL must be bare HTTPS; HTTP, paths, query strings, and credentials are rejected. An omitted or invalid value uses the direct/local paths. Do not set `JOLPICA_CACHE_ORIGIN` in the repository until activation is approved.
4. Walk Season, Standings, and Archive → Race on Android and Windows. Use a cache-aware staging fixture for the cases below. Verify iOS separately on macOS CI; a successful Windows/Android build is not iOS evidence.

| Staging case | Acceptance |
| --- | --- |
| Fresh and 2 h stale snapshot | Rows match the corresponding Jolpica fixture; stale status is visible without horizontal clipping and TalkBack announces the same age once. Tap both attribution links. Fixture data is for private verification, not an alpha release. |
| Superseded selection | Change from a filled current season to a season with no rows. The new selection owns all rows and status, and a delayed old snapshot cannot restore the old age or rows. A direct success clears prior snapshot status. |
| Worker down, cache miss or expired | Try the direct path once per needed endpoint, within the Worker transport’s 2 s budget plus the existing direct gate. Keep usable SQLite data; a Worker miss is never reported as “not published.” |
| Direct provider 429 | Preserve the direct rate-limit status if no local calendar is available. If an optional race section fails, keep the classification and report that section as unavailable. |
| §T.1 acceptance | Empty required results and an empty replay input end with a readable terminal reason, not a spinner; a real failure is distinct and the screen reader announces the same status. |

## Pending refresh recovery

Repeated `Jolpica refresh blocked: pending claim` warnings on later ticks signal a refresh whose outcome cannot be confirmed. A warning during an overlapping run can also mean the first run is still active. Check for a preceding scheduled exception and `Jolpica refresh throttled until <UTC timestamp>` in the affected environment. KV reads are independent of the gate and continue until the snapshots reach their normal expiry.

1. With approval, remove the affected environment's trigger explicitly with `crons = []`. [Cloudflare Cron Trigger changes](https://developers.cloudflare.com/workers/configuration/cron-triggers/) can take up to 15 minutes to propagate. Separately verify that no refresh is still running; trigger removal alone does not establish that the coordinator is idle.
2. Establish the earliest safe retry from the available throttle record and provider guidance. If the safe time is unknown, leave the trigger paused; do not assume waiting one hour or even until KV expiry is sufficient. Deploying with the same Durable Object identity does not reset a pending claim.
3. Before any hosted unblock, the owner must approve a private, audited way to update the existing coordinator state to a verified safe deadline, plus the time and conditions for resuming the trigger. The coordinator stores its marker through Durable Object KV methods; [Data Studio's documented SQL-only view](https://developers.cloudflare.com/durable-objects/observability/data-studio/) does not confirm that the marker can be inspected directly. No private reset code is implemented and no hosted operation is authorized here. Never expose a public unlock, rotate `jolpica-refresh`, or clear storage to resume.

## Rollback

- **New clients:** Remove the public `JOLPICA_CACHE_ORIGIN` workflow variable and rebuild. Verify the build has no matching `AssemblyMetadata` and that the three screens use their direct/local paths. Do not change Sentry or Blacktop.
- **Installed clients:** With approval, withdraw or disable the Worker route and its cron; installed clients cannot lose their compiled origin, but will do bounded direct fallback. Exercise it with a staging candidate first: confirm the HTTPS snapshot endpoint is no longer served, clients fall back within budget, and no refresh runs at the next former cron tick. Verify direct-provider request headroom before activating or rolling back broadly.
- Do not publish an alpha until staged measurements, device and rollback evidence are recorded, and the owner explicitly approves activation.

## Local evidence and limits

Run `npm --prefix tools/jolpica-cache test` from the repo root. The fixture-only suite verifies fail-closed admission and failed throttle settlement across a coordinator restart. The outage rehearsal calls the actual Worker handlers and checks cold miss, scheduled fill, preservation through upstream 503, and a miss at exactly 72 h. It makes no network requests and does not verify installed-client fallback or hosted KV behavior.

**Refresh gate locally verified (2026-12-06):** With Wrangler 4.171.0 on loopback and isolated local KV and Durable Object storage, the fixture's `/__scheduled` event resolved the `jolpica-refresh` RPC and filled the calendar. The public route, wired only to KV, went from 404 to 200. This is a synthetic development event, not an enabled cron or real provider request. It does not verify hosted outages, quotas, or rollback.

In the earlier pilot rehearsal on Windows with Wrangler 4.171.0 on loopback, a fixture-only scheduled run filled local KV, and a second run with upstream 503 preserved all snapshots. Each row below is 100 sequential reads; times are application-request p50/p95 in milliseconds. “Cold” is a **KV miss**, not a Cloudflare cold start. The direct standings fixture is two requests; both tables come in one Worker response.

| Route | Direct fixture p50/p95 (ms) | Cold KV miss p50/p95 (ms) | Warm Worker during outage p50/p95 (ms) |
| --- | ---: | ---: | ---: |
| Calendar | 5.39 / 6.91 | 7.12 / 12.55 | 6.60 / 9.17 |
| Standings pair | 10.77 / 16.16 | 6.38 / 8.70 | 6.83 / 10.39 |
| Classification | 5.66 / 7.68 | 6.11 / 8.51 | 7.87 / 11.66 |

**300/300 warm reads succeeded while the direct fixture returned 503.** The fixture counted four upstream calls in each scheduled run and zero from any public read. This demonstrates local outage behavior, not hosted latency, capacity, availability, or provider acceptance from a Cloudflare IP.
