# Handling Jolpica 403 — 2026-12-19

> **Correction 2026-12-25:** The direct-path `403` measured here was caused by the app's spoofed browser User-Agent
> (`Mozilla/5.0 (Windows NT 10.0; Win64; x64) f1telemetry/0.1`), not by an unavoidable provider block. Measured on
> 2026-12-25: the honest identifying agent `f1telemetry/0.1 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)`
> returns `200` on Jolpica (and OpenF1, Wikimedia API, FIA and all 13 RSS feeds). `MauiProgram` now sends that honest
> agent. The Worker backoff, visible error handling and F1DB offline bundle remain valid; public-access and aggregate
> decisions remain open, but do not assume direct Jolpica is blocked. Do not reintroduce a spoofed browser agent;
> Jolpica's terms require an identifying User-Agent.

**Recommendation:** do not try to make a Cloudflare Worker defeat or bypass the `api.jolpi.ca` Cloudflare challenge. Treat `403` as a direct-path availability limit. Keep the existing private-alpha snapshot Worker as a read-only cache, make the client/Worker failure behavior honest and backed off, and choose between an offline F1DB detail bundle and a deliberately public, bounded cache only after an explicit access-policy decision.

## Measured state

- Direct `api.jolpi.ca` requests from this workstation, with the app User-Agent, returned `403 Forbidden`, `content-type: text/html`, `cf-mitigated: challenge`, no `Retry-After` for both `1950/results/1.json` and `2026/2/standings.json` at 17:06 UTC on 2026-12-19. This matches the earlier Android/Windows reports in [archive history sources](2026-12-18-archive-history-sources.md). **(Corrected 2026-12-25: the app User-Agent at that time was a spoofed Windows browser string; the honest app User-Agent returns 200. See the correction note above.)**
- The hosted Jolpica reader (`f1app-jolpica-cache`) returned `401` anonymously for `/v1/2026/calendar`; its snapshots are gated by `JOLPICA_ALPHA_KEY_DIGESTS`. Only enrolled private-alpha builds compile a cache origin and hold a key.
- Production snapshots are filled by the six-hour GitHub Actions workflow posting to the separate writer Worker; the reader's Cloudflare cron is disabled. Cloudflare cron history recorded `429` throttling on 2026-12-13/14 and a successful batch on 2026-12-17 14:17 UTC; no `cf-mitigated` challenge from Cloudflare egress is recorded.
- The reader currently serves only current-season calendar, current standings, and up to three recent classifications (`tools/jolpica-cache/src/policy.js`). All other Jolpica clients — historical seasons, race detail sections, careers, circuits, lap charts, poles, pit stops — call `api.jolpi.ca` directly and can receive the challenge.

## Why a Worker is not a bypass

Cloudflare's documentation states that cross-zone Worker subrequests use the shared Worker address `2a06:98c0:3600::103` and carry the owning zone in `CF-Worker`; a Worker has no browser to solve a Cloudflare challenge and receives the challenge HTML instead. Cloudflare also documents a zone-owner WAF skip rule as the legitimate machine-client remedy, not a client workaround. Jolpica merged a per-Worker-zone throttle on 2026-12-16, but a bounded cache still shares one zone's 500/hour anonymous budget on distinct misses.

## Terms and limits

- Jolpica data is CC BY-NC-SA 4.0; terms allow free non-commercial use and require an identifying User-Agent. Reselling, or wrapping/proxying/mirroring to charge, is prohibited; a free attributed cache is not an open proxy, but the terms are broad enough that a public mirror should be treated as an owner decision and should be ready to disable on provider request.
- Anonymous limits are 4 requests/second and 500/hour per credential; docs warn limits may decrease as token access rolls out. Cloudflare Workers Free has 100,000 requests/day and 10 ms CPU per invocation; Workers Cache is tiered with request collapsing but hits still count toward the daily request cap. KV Free has 100,000 reads/day and 1,000 writes/day with eventual consistency; Durable Objects (SQLite on Free) are the documented strict global limiter.

## Options

| Option | What it changes | Verdict |
| --- | --- | --- |
| **A. Keep the public direct path; handle 403 visibly** | App keeps cached/F1DB rows, stops repeated scans, shows a clear blocked message; Worker refresh stops and backs off on 403 | **Safe now.** Does not restore blocked live/historical sections on public builds. |
| **B. Extend the private snapshot Worker** | Add historical routes or more sections to the existing collector and validators | Reuses auth and 72 h caching, but increases upstream calls against 500/hour and does not help public builds (app-identity requirement remains). |
| **C. Offline F1DB detail bundle** | Generate a pinned, digest-checked projection of F1DB race results, qualifying and pit stops in GitHub Actions and bundle it like the existing 1,161-race index | **Recommended for static historical data and now implemented.** F1DB's release contains results, qualifying and pit stops; no credential, host, or challenge workaround. 1,161 races, 682,850-byte gzip asset. |
| **D. Public bounded cache on Cloudflare** | New public read-only route or cache-on-demand proxy, Workers Cache + Durable Object strict outbound gate, stale-on-error, allowlisted paths only | Possible only if the owner changes the access model; needs measured Worker egress against Jolpica, quota/abuse design, attribution, and an explicit deployment. Not a challenge bypass. |
| **E. Re-enable Cloudflare cron refresh** | Move upstream fetching back to Worker egress | Separate hosting decision; historical `429` and untested current challenge behavior make it inferior to the current Actions publisher. |
| **F. Browser/header/retry tricks** | Try to satisfy the challenge from the app | Rejected: provider bot mitigation, not a supported API contract. |

## Implemented (no deployment)

- `tools/jolpica-cache/src/index.js` now treats an upstream `403` like a block: it logs only the status, cancels the body, stops the rest of the batch and applies the same cooldown path used for `429` (honouring `Retry-After` if present, default 1 hour). Existing snapshots remain untouched.
- The GitHub Actions collector persists that cooldown through the writer so the next run is blocked instead of hammering Jolpica; tests cover the Worker and collector paths.
- `FetchStatus.Describe` maps a generic `403 Forbidden` to `... unavailable: provider blocked the request (HTTP 403)` while preserving provider-specific 403 reasons (for example Blacktop's missing-key explanation).
- The Pit wall replay-generation gap from the parallel plan review was fixed separately; see [findings](../agent/findings.md).
- **F1DB offline detail bundle (owner-approved 2026-12-19):** `tools/archive-seed/generate.py` now produces `f1db-archive.json.gz` (1,161 races, 23,944 B) and `f1db-archive-detail.json.gz` (1,161 races, 682,850 B) from the pinned v2026.23.0 release. The app embeds the detail bundle and `RaceDetailViewModel` prefers it for covered season/date lookups, so historical classification, qualifying and pit stops open without Jolpica and without a 403. Attribution is shown as `Data: F1DB` / `CC BY 4.0`. The Archive generator workflow uploads both candidates for review.
- **Weekend source label:** the shared race selection now carries the timetable source and telemetry availability; Weekend shows `· source OpenF1` or `· source Blacktop · this timetable is timings only` in its status line.

## Remaining decisions / limits

1. **Public read access:** public builds still compile no Worker origin and use direct Jolpica; the owner has not approved anonymous Worker access, and the app-identity requirement remains. Cached live/live-adjacent reads stay private-alpha/direct until Phase 2 (Play Integrity) and measured Cloudflare/Jolpica quotas.
2. **Tasks 3/4 and aggregate adoption:** the owner approved proceeding; §T.8 Task 3/4 core flows are now implemented
   (Weekend context → Results → Timing/Map; Season details/replay split) with Android/Windows Ailoha evidence and
   forced replaced-state/Back/TalkBack follow-ups. `/v1` aggregate consumption remains an architecture decision; the
   app still calls providers directly except the Blacktop gateway passthrough.
3. **Live/current-season access:** wait for Play Integrity (Phase 2) and measured Cloudflare/Jolpica quotas before exposing more than the already-approved private-alpha cache.
