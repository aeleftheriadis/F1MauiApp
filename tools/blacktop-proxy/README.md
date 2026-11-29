# gateway — one API in front of OpenF1, Jolpica and Blacktop

A Cloudflare Worker that composes three providers behind a single API, caches what it composes, and keeps the keyed
provider's key on the server.

**What it is for:** the key stays on Cloudflare; the app sends a token instead; responses are cached so the free
plan's monthly budget is not spent by accident. **What it is not:** a way to reach endpoints the free plan sells
separately — lap times, lap charts, telemetry and live timing answer `402` upstream and are not exposed here at all.

## Budget, measured not guessed

Blacktop's free plan advertises `x-ratelimit-limit-month: 7500` on every response = **250 requests a day**. The
lifetimes in `src/policy.js` are chosen from that:

| Route | Cache lifetime | Requests/day |
| --- | --- | --- |
| `/f1/events?year=` | 6 h | 4 |
| `/f1/standings/{drivers,teams}` | 1 h | 48 |
| `/f1/drivers`, `/f1/teams` | 24 h | 2 |
| `/f1/results?event=&session=` | 15 min, on demand | ~6 |

≈ 60 a day, with a hard stop at 7 000 a month (`MONTHLY_LIMIT`) so a mistake cannot exhaust the plan. A ten-minute
TTL on the same endpoints would be 432 a day — over budget before a second user appears.

## Deploy — exact commands

```powershell
cd tools/blacktop-proxy
npm install
npx wrangler login

# 1. Create the KV namespace and copy its id into wrangler.toml (replacing REPLACE_WITH_YOUR_KV_NAMESPACE_ID)
npx wrangler kv namespace create BLACKTOP_CACHE

# 2. The two secrets. Neither ever enters the repo or the app.
npx wrangler secret put BLACKTOP_KEY      # paste the key from ocblacktop.com when prompted
npx wrangler secret put PROXY_TOKEN       # paste a long random string you generate, e.g.
                                          #   node -e "console.log(require('crypto').randomBytes(32).toString('hex'))"

npm run deploy
```

Cloudflare prints the URL (`https://blacktop-proxy.<your-subdomain>.workers.dev`). Keep the `PROXY_TOKEN` you typed —
the app needs it, and it is the only thing standing between your 250/day and the open internet.

## Local run

```powershell
cd tools/blacktop-proxy
"BLACKTOP_KEY=<key>`nPROXY_TOKEN=<token>" | Out-File -Encoding utf8 .dev.vars   # gitignored
npm run dev                                                                      # http://127.0.0.1:8787
```

## Check it

```powershell
curl.exe -s -o NUL -w "%{http_code}`n" http://127.0.0.1:8787/health                                   # 200
curl.exe -s -o NUL -w "%{http_code}`n" "http://127.0.0.1:8787/f1/events?year=2026"                    # 401
curl.exe -s -H "x-proxy-token: <token>" -D - -o NUL "http://127.0.0.1:8787/f1/events?year=2026" | findstr x-cache   # MISS
# run it again: HIT, and the provider is not called twice
```

Verified 2026-11-28 against the real API: `401` without a token and no upstream call, `MISS` then `HIT` on a
32 553-byte calendar, `x-upstream-remaining-month` passed through, and `404` for `/f1/telemetry` and for an
open-proxy attempt on `/v1/formula1/events`.

## Tests

```powershell
npm test        # node --test, no dependencies beyond Node 20+
```

The route table, the identifier validation (nothing that could walk out of a path segment), the token comparison and
the month bucketing are pure functions in `src/policy.js` and are tested without a Worker runtime.

## One API over three providers

| Aggregate | Composed from | Lifetime |
| --- | --- | --- |
| `GET /v1/weekend?year=` | **OpenF1** sessions (telemetry-capable) → **Blacktop** events as the fallback, answering `telemetry: false` | 5 min / 30 min |
| `GET /v1/calendar?year=` | **Jolpica** season schedule | 6 h |
| `GET /v1/race?year=&round=` | **Jolpica** classification | 30 min |
| `GET /v1/standings?year=&kind=drivers\|teams` | **Jolpica** standings | 1 h |

Every aggregate answers with `source`, so the app never has to guess which provider supplied a number. When *every*
provider refuses, the gateway serves the last good answer with `x-cache: STALE` and a `warning` header — a stale
timetable beats an error page during a race weekend.

A 100 ms difference in one user's refresh rate costs the providers nothing: the cache lifetime decides the upstream
cost, not the number of clients. At the 5-minute lifetime the weekend aggregate is at most 288 fetches a day, and the
30-minute Blacktop fallback at most 48 — inside 250/day with room for everything else.

## Provider passthrough routes

| Public | Upstream |
| --- | --- |
| `GET /health` | — |
| `GET /f1/events?year=YYYY` | `/v1/formula1/events?year=YYYY&limit=100` |
| `GET /f1/drivers` | `/v1/formula1/drivers` |
| `GET /f1/teams` | `/v1/formula1/teams` |
| `GET /f1/standings/drivers` | `/v1/formula1/standings/drivers` |
| `GET /f1/standings/teams` | `/v1/formula1/standings/teams` |
| `GET /f1/results?event=&session=` | `/v1/formula1/events/{id}/sessions/{id}/results` |

## Limits worth knowing

- Free plan: **100 000 requests/day**, 10 ms CPU per request, **KV: 100 000 reads/day and 1 000 writes/day**. Each
  cache fill costs two writes (entry + counter), so ~60 fetches a day is 120 writes — inside 1 000 with room.
- KV writes to the *same* key are limited to 1 per second; the monthly counter is one key, so a burst of cache misses
  could contend. At 60 fetches a day this is theoretical, and the counter's failure mode is an undercount, not an
  overrun.
- A Worker has no cold start, which is the reason this was chosen over a sleeping free tier: a 50-second wake-up
  would ruin an F1 app.
- Serving this Worker to other people is redistribution of Blacktop's data, which their pricing sells separately.
  It is a *personal* proxy; the token is what keeps it that way.
