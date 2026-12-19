# Jolpica alpha cache

A read-only snapshot Worker, separate from the personal Blacktop proxy. This source requires a privately issued
alpha key for HTTP reads; previously deployed anonymous versions do not change automatically. Jolpica itself is still
anonymous and the Worker is not a general Jolpica proxy.

## Provider contract

Source: [Jolpica-F1](https://api.jolpi.ca/ergast/f1/). Data: [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/), per [Jolpica's terms](https://github.com/jolpica/jolpica-f1/blob/main/TERMS.md) checked 2026-12-06. No charges for data or access. The Worker adds timestamped metadata around the original response JSON; it does not change the underlying data. Keep attribution and ShareAlike obligations separate from the repository's code license.

The published anonymous budget is [4 requests per second and 500 per hour](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md). Four anonymous GETs with the project user agent, 1.1 s apart, all succeeded on 2026-12-06: 2024 calendar (24 rounds, Bahrain first), driver and constructor standings (both round 24, `max_verstappen` and `mclaren`), and Bahrain classification (20 rows, winner `max_verstappen` / `red_bull`). Bodies were 2,286–14,944 bytes. The same calendar request with Node's default user agent initially returned 403; the configured project user agent returned 200. The hosted refresh later returned 429; see the [production findings](../../docs/agent/findings.md#2026-12-13--jolpica-production-refresh-and-observability).

## Read and refresh behavior

- `GET /v1/{year}/calendar` and `/v1/{year}/standings`; `GET /v1/{year}/{round}/classification` for up to three eligible rounds. Only the current UTC season is served. Send `Authorization: Bearer <enrollment key>`. `401` means missing or rejected key; `404` means a cache miss; `503` means auth configuration or KV is unavailable. Use the existing direct path on a failed read.
- Responses include `fetchedAt` and unchanged JSON texts in `bodies`. Driver and constructor standings belong to the same round and are stored as one snapshot. Entries expire after 72 h; a successful public read makes no upstream request. Classification costs two KV reads; calendar and standings cost one each.
- Each scheduled refresh makes at most six sequential upstream requests, at least one second apart. An upstream `403` (including a Cloudflare challenge) stops the batch and applies the same cooldown as a `429`, preserving retained snapshots; the collector persists that backoff through the writer. The live six-hour schedule caps this at 24 requests per day; the local-only cron is disabled. The internal SQLite-backed `JOLPICA_REFRESH` Durable Object claims each run before upstream access and persists the cooldown after a 429; a claim with an unknown outcome stays pending. Public routes use `JOLPICA_CACHE` only, with no refresh or unlock route. Invalid or empty results do not replace a retained snapshot. KV propagation means a newly written value may not be immediately visible at every edge.

## Local testing and rollout

```sh
npm test                    # unit fixtures, no network or install
```

For a binding smoke, run Wrangler locally on loopback with isolated storage and a copy of the config pointing to `test/wrangler-smoke-fixture.js`. That entry replaces upstream fetch with in-memory fixture responses. Supply a fixture-only JSON digest allowlist as
`JOLPICA_ALPHA_KEY_DIGESTS` and a matching test bearer key. An authorized cold read returns 404; invoking `/__scheduled`
in that fixture runtime fills local KV. An unauthorized read returns 401 both before and after the fill. Do not invoke `/__scheduled` on `npm run dev` with the checked-in config: it targets the real refresh entry point and can contact Jolpica even with `crons = []`.

Do not deploy the placeholder namespace or enable hosted previews. See the [pilot runbook](../../docs/deploy/jolpica-cache.md) for staging, pending-claim recovery and rollback. Local tests do not establish hosted behavior. The Blacktop Worker is not part of this rollout.
