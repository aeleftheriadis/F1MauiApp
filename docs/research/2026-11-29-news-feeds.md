# News feed audit — 2026-11-29

Twenty-five candidate feeds were probed one by one, against the rule in `AGENTS.md` ("open APIs only: no key, no
OAuth, no account") and the app's existing contract (`NewsSources.All`, nine feeds, headlines as links only,
`NewsFeedReader` reads RSS 2.0 and Atom). **Four survive** every test and add coverage the current nine do not.
Everything else is listed with the status it answered, including two feeds that answer `200` and still must not be
added: one closed in 2024, one whose newest item is from March 2025.

The nine feeds already in the app were not re-probed in this pass; only the previously rejected `planetf1.com` was,
to confirm its rejection still stands.

## Method, and where it is weaker than a curl

This run had no shell, so no `curl`. Two independent anonymous HTTP clients were used instead, and their answers are
kept apart:

1. **Harness fetcher** — fetches the body, presents a browser-like user agent, does not expose status or headers.
   Used for the body, the item count and the newest `pubDate`.
2. **`api.hackertarget.com/httpheaders`** — a plain, non-browser HTTP client that follows redirects and returns the
   status line, `Content-Type` and `Location`. Used for every status and content type in the table.

Neither can be told to send a deliberately bot-shaped user agent, so "does it 403 a bot UA" is measured only in the
weaker sense of "does it 403 a plain non-browser client". That distinction turned out to matter for The Guardian
(below). Item counts are counted occurrences of `<item>` / item-level `<pubDate>` in the fetched body; the newest
date is the first item's `pubDate` (or `dc:date` where the feed uses that instead).

**The app's own client is not a plain client.** `MauiProgram.cs` sends
`Mozilla/5.0 (Windows NT 10.0; Win64; x64) f1telemetry/0.1` for every request, precisely because "some publishers 403
a non-browser agent" (`AGENTS.md`). A 403 to the plain client therefore does not by itself prove the in-app fetch
would fail — it is recorded as measured, not explained away.

## Candidates, measured

| # | Candidate | Feed URL | Status (plain client) | Content-Type | Items | Newest item | Parser | Verdict |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Sky Sports F1 | `https://www.skysports.com/rss/12433` | **200** | `application/xml` | 20 | `Sun, 29 Nov 2026 17:43:00 GMT` | RSS 2.0, `<pubDate>` — as-is | **add** |
| 2 | Formula Scout | `https://formulascout.com/feed/` | **200** (301 → 200 on `/feed`) | `application/rss+xml; charset=UTF-8` | 10 | `2026-11-29 17:21:54` | RSS 2.0, `<pubDate>` — as-is | **add** |
| 3 | FormulaPassion — F1 section | `https://www.formulapassion.it/f1/feed` | **200** | `application/rss+xml; charset=UTF-8` | 20 | `Sun, 29 Nov 2026 18:57:52 +0000` | RSS 2.0, `<pubDate>` — as-is | **add** |
| 4 | Racecar Engineering | `https://www.racecar-engineering.com/feed/` | **200** | `application/rss+xml; charset=UTF-8` | 10 | `Thu, 19 Nov 2026 15:01:57 +0000` | RSS 2.0, `<pubDate>`, full `content:encoded` — as-is | **add (optional: technical, low frequency)** |
| 5 | The Guardian — F1 | `https://www.theguardian.com/sport/formulaone/rss` | **403** to the plain client; **200** to the browser-like client | `text/xml; charset=UTF-8` (on the 200) | 20 | `2026-11-29T17:55:49Z` (`dc:date`) | RSS 2.0 but **no item `<pubDate>`** — dates parse as null | **rejected (403 to an anonymous plain client)** — see contradictions |
| 6 | Marca — Fórmula 1 | `https://e00-marca.uecdn.es/rss/motor/formula1.xml` | **200** | `text/xml` | ~108 | **`2025-03-31`** (`lastBuildDate` 2026-11-05) | RSS 2.0, `<pubDate>` — as-is | **rejected: stale** |
| 7 | The Checkered Flag | `https://www.thecheckeredflag.co.uk/feed/` | **200** | `application/rss+xml` (per rss2json) | ≥11 | **`2024-11-01`** — "A Farewell Message from The Checkered Flag" | RSS 2.0 | **rejected: the site closed** |
| 8 | FIA (all site pages) | `https://www.fia.com/rss.xml` | **200** | RSS 2.0 | 1.1 MB payload, hundreds | `2026-06-22` | RSS 2.0 but event-calendar pages, not news | **rejected: wrong content + 1.1 MB per poll** |
| 9 | FIA news | `https://www.fia.com/news/rss.xml` | **200** | `text/html` | — | — | not a feed | **rejected: HTML page** |
| 10 | PlanetF1 | `https://www.planetf1.com/feed/` | **404** (WordPress `wp_die` body carries `<status>404</status>`) | `text/xml` (error doc) | 0 | — | — | **rejected: 404** |
| 11 | GPFans | `https://www.gpfans.com/en/rss/` | **404** | `text/html` | 0 | — | — | **rejected: 404** |
| 12 | WTF1 | `https://wtf1.com/feed/` | **404** | `text/html` | 0 | — | — | **rejected: 404** |
| 13 | Pitpass | `https://www.pitpass.com/rss` | **404** | `text/html` | 0 | — | — | **rejected: 404** |
| 14 | RacingNews365 | `https://racingnews365.com/feed` | **404** | `text/html` | 0 | — | — | **rejected: 404** |
| 15 | Motorsport Magazine | `https://www.motorsportmagazine.com/feed/` | **403** (Cloudflare) | `text/html` | 0 | — | — | **rejected: 403** |
| 16 | SoyMotor (ES) | `https://soymotor.com/rss` | **403** (Cloudflare challenge, `cf-mitigated: challenge`) | `text/html` | 0 | — | — | **rejected: 403** |
| 17 | Ferrari — F1 | `https://www.ferrari.com/en-EN/formula1/rss` | **403** (CloudFront "Request blocked") | `text/html` | 0 | — | — | **rejected: 403** |
| 18 | McLaren — Racing | `https://www.mclaren.com/racing/rss/` | **404** | `text/html` | 0 | — | — | **rejected: 404** |
| 19 | FIA Formula 2 | `https://www.fiaformula2.com/rss` | **404** | `text/html` | 0 | — | — | **rejected: 404** |
| 20 | Mercedes-AMG F1 | `https://www.mercedesamgf1.com/rss` | **200** | `text/html` | — | — | the home page, not a feed | **rejected: not a feed** |
| 21 | Nextgen-Auto (FR) | `https://www.nextgen-auto.com/feed` | **200** | `text/html` | — | — | the home page | **rejected: not a feed** |
| 22 | Auto Motor und Sport (DE) | `https://www.auto-motor-und-sport.de/formel-1/rss/` | **200** | `text/html` | — | — | the section page | **rejected: not a feed** |
| 23 | Missed Apex (podcast site) | `https://missedapexpodcast.com/feed/podcast/` | **200** | `text/html` | — | — | the site, not the enclosure feed | **rejected: not a feed** |
| 24 | Beyond the Grid (Acast) | `https://feeds.acast.com/public/shows/beyond-the-grid` | **404** (`{"message":"Show not found"}`) | JSON | 0 | — | — | **rejected: 404** |
| 25 | Motorsport-Total (DE) | `https://www.motorsport-total.com/rss.php?rss=1` | **no response** — DNS/TLS failure from this machine | — | — | — | — | **rejected: unreachable** |

## Recommended to add

### 1. Sky Sports F1 — `https://www.skysports.com/rss/12433`

- **Evidence:** `HTTP/1.1 200 OK`, `Content-Type: application/xml`, `Content-Length: 3399`,
  `Cache-Control: max-age=110, s-maxage=120`; `ttl` in the body is `120`. 20 items, newest
  `Sun, 29 Nov 2026 17:43:00 GMT`, `lastBuildDate` `Sun, 29 Nov 2026 19:03:42 GMT`.
- **Why it adds coverage:** the only broadcaster feed today is BBC Sport. Sky's F1 desk is the UK rights holder's
  own newsroom and publishes through a race weekend — of the 20 items fetched, 8 were tagged `Video` and 3
  `Liveblog`, so it adds race-day velocity and the video affordance the app currently gets only from YouTube. BBC
  gives written reports; Sky gets there first and with clips.
- **Parsing:** plain RSS 2.0, absolute `<link>`, `<pubDate>` in RFC 822 — the existing reader handles it unchanged.
- **Terms/licence:** channel `<copyright>Copyright 2026, BSKYB. All Rights Reserved.`; `<ttl>120</ttl>`; no rate
  limit published. Headlines and links only, credited "Sky Sports", exactly as the app already treats the other
  publisher feeds.
- **Robots:** `https://www.skysports.com/robots.txt` was fetched; no `/rss` or `/feed` rule appears in it.

### 2. Formula Scout — `https://formulascout.com/feed/`

- **Evidence:** `HTTP/1.1 301` → `https://formulascout.com/feed`, then `HTTP/1.1 200`,
  `Content-Type: application/rss+xml; charset=UTF-8`, `last-modified: Sun, 29 Nov 2026 17:21:54 GMT`. 10 items,
  newest `2026-11-29 17:21:54` ("Dunne takes Formula 2 championship lead with victory in Qatar feature race").
- **Why it adds coverage:** **junior formulae** — F2, F3, F4, FRECA, and the Red Bull junior signings. None of the
  current nine covers the feeder ladder at all, which is where every F1 seat comes from.
- **Parsing:** RSS 2.0 with `<pubDate>`; links carry `?utm_source=rss` query strings, which the reader passes through
  unchanged (cosmetic, not a defect).
- **Terms/licence:** no copyright line or rate limit in the feed; standard WordPress caching headers only. Link-out
  with the source name, no bodies.
- **Robots:** `https://formulascout.com/robots.txt` fetched — a Yoast block with no `/feed` rule.

### 3. FormulaPassion — F1 section — `https://www.formulapassion.it/f1/feed`

- **Evidence:** `HTTP/1.1 200 OK`, `Content-Type: application/rss+xml; charset=UTF-8`,
  `Last-Modified: Sun, 29 Nov 2026 18:42:04 GMT`. 20 items, newest `Sun, 29 Nov 2026 18:57:52 +0000`, categories
  including `Analisi Tecnica`, `News`, `Classifiche`.
- **Why it adds coverage:** the app has **no non-English feed**; this is F1-only (the parent `/feed` mixes MotoGP
  and road cars, the `/f1/feed` category feed does not) and carries a technical-analysis desk, which no current
  English feed does as a category.
- **Parsing:** RSS 2.0 with `<pubDate>`; the reader shows Italian titles verbatim — that is the point, not a bug.
- **Terms/licence:** no rate limit or copyright line in the feed; `https://www.formulapassion.it/robots.txt` was
  fetched and has no `/feed` rule. Link-out, no bodies.

### 4. Racecar Engineering — `https://www.racecar-engineering.com/feed/` (optional)

- **Evidence:** `HTTP/1.1 200 OK`, `Content-Type: application/rss+xml; charset=UTF-8`, `Content-Length: 23714`,
  `sy:updatePeriod: hourly`. 10 items, newest `Thu, 19 Nov 2026 15:01:57 +0000`, `lastBuildDate`
  `Mon, 23 Nov 2026` — about ten days behind on the day of measurement.
- **Why it adds coverage:** engineering rather than paddock news — a monthly magazine's feed. Honest limit: none of
  the ten fetched items was an F1 race report; one was F1-adjacent (a former Renault/Alpine engine facility), the
  rest WRC/BTCC/Dakar/industry. The cadence is weekly at best.
- **Parsing:** RSS 2.0 with `<pubDate>`, plus `content:encoded` bodies which the reader ignores (it takes title/link
  only) — no change needed.
- **Terms/licence:** no rate limit; link-out only.

## Measured `200` but not recommended

- **The Guardian — `https://www.theguardian.com/sport/formulaone/rss`.** `403 Forbidden` to the plain client
  (`HTTP/1.1 403`, `content-type: text/plain`), `200` with `text/xml; charset=UTF-8` and 20 items to the browser-like
  client, newest `2026-11-29T17:55:49Z`. Two separate problems: (a) the rule in the brief says a 403 to an anonymous
  client is a rejection, and a plain client is the closest thing available here to "curl with a normal user agent";
  (b) **the items carry `dc:date` and no `<pubDate>`**, so `NewsFeedReader` would return every Guardian headline with
  `Published = null`, which sorts them below every dated item and shows no time. Adding it means teaching the reader
  `dc:date`. The Guardian's robots.txt also forbids a long list of named bots outright and states content is "made
  available under our terms and conditions of use" — headlines-and-links is the normal RSS use, but it is not a feed
  to add casually.
- **Marca — `https://e00-marca.uecdn.es/rss/motor/formula1.xml`.** `200`, `text/xml`, ~108 items, but the first item
  is `2025-03-31` ("Lawson está haciendo quedar al Checo Pérez muy bien") while `lastBuildDate` claims
  `2026-11-05`. A feed that rebuilds without new stories is a stale feed; a Spanish-language slot is better served by
  a live source or left empty.
- **The Checkered Flag — `https://www.thecheckeredflag.co.uk/feed/`.** `200`, RSS 2.0 — and the newest item, dated
  `2024-11-01`, is titled "A Farewell Message from The Checkered Flag": the site announced its closure in its own
  feed. HTTP health is not feed health.
- **FIA — `https://www.fia.com/rss.xml`.** `200`, real RSS 2.0, 1.1 MB in one response, items dated June 2026 and
  older, and the "items" are event-calendar and standings pages, not news. Too big for a 5-minute refresh cycle and
  not a news feed.

## Rejected, with the status

`planetf1.com` **404** · `gpfans.com/en/rss/` **404** · `wtf1.com/feed/` **404** · `pitpass.com/rss` **404** ·
`racingnews365.com/feed` **404** · `motorsportmagazine.com/feed/` **403** (Cloudflare) · `soymotor.com/rss` **403**
(Cloudflare challenge) · `ferrari.com/en-EN/formula1/rss` **403** (CloudFront "Request blocked") ·
`mclaren.com/racing/rss/` **404** · `fiaformula2.com/rss` **404** · `mercedesamgf1.com/rss` **200 but HTML** ·
`nextgen-auto.com/feed` **200 but HTML** · `auto-motor-und-sport.de/formel-1/rss/` **200 but HTML** ·
`missedapexpodcast.com/feed/podcast/` **200 but HTML** · `feeds.acast.com/public/shows/beyond-the-grid` **404** ·
`motorsport-total.com` **unreachable from this machine**.

That closes the obvious gaps as follows: **official team feeds do not exist** (Ferrari blocks, McLaren 404, Mercedes
publishes no feed), **official F2/F3 feeds do not exist** (404), and **no podcast enclosure feed survived** this pass —
the two candidates either 404 (Acast) or serve the website instead of the feed (Missed Apex). Podcast coverage stays
where it is: the F1 YouTube channel.

## Contradictions and things that do not line up

- **The Guardian answers 200 and 403 to the same URL within minutes**, depending on the client. Both measurements are
  real; the difference is user agent. This is the same class of publisher the app already handles by sending a
  browser-like UA (`MauiProgram.cs`), which is why the rejection is recorded rather than treated as settled fact.
- **Marca's `lastBuildDate` (2026-11-05) contradicts its content (newest item 2025-03-31).** Trust the item date.
- **Racecar Engineering's `Last-Modified` (2026-11-27) is newer than its newest item (2026-11-19)** — the feed is
  regenerated, not republished. Neither date is wrong; they measure different things.

## Missing evidence

- **Whether any of these 403 a *browser* user agent** cannot be tested here: the app's exact UA
  (`Mozilla/5.0 (Windows NT 10.0; Win64; x64) f1telemetry/0.1`) was not replayed. Sky, Formula Scout, FormulaPassion
  and Racecar Engineering answered the plain client, so the browser-UA question is moot for them; for the 403s it is
  open.
- **Publisher rate limits:** none of the four recommendations publishes one. Their cache hints are recorded instead
  (Sky `ttl` 120 / `max-age` 110; Formula Scout WordPress `max-age=604800`; FormulaPassion no cache directive;
  Racecar `sy:updatePeriod` hourly). The app's own `newsGate` (20/min, burst 10) is what actually paces them — adding
  four feeds takes a refresh from 9 to 13 requests, still inside that budget.
- **Licence beyond copyright:** none of the four states an RSS reuse licence. Headlines-plus-links with an on-screen
  source name is the same position the app already takes for its nine publishers; it is an operating position, not a
  written permission.

## Sources

- Kept:
  - Sky Sports F1 feed — <https://www.skysports.com/rss/12433> — 200 / `application/xml` / 20 items / newest
    2026-11-29 17:43 GMT.
  - Formula Scout feed — <https://formulascout.com/feed/> — 200 / `application/rss+xml` / 10 items / newest
    2026-11-29 17:21.
  - FormulaPassion F1 feed — <https://www.formulapassion.it/f1/feed> — 200 / `application/rss+xml` / 20 items /
    newest 2026-11-29 18:57.
  - Racecar Engineering feed — <https://www.racecar-engineering.com/feed/> — 200 / `application/rss+xml` / 10 items
    / newest 2026-11-19.
  - Status oracle — <https://api.hackertarget.com/httpheaders/?q=…> — the plain-client status/header lines quoted
    above.
  - Guardian robots — <https://www.theguardian.com/robots.txt> — the named-bot disallows and the terms sentence.
- Rejected/deprioritised:
  - Marca F1 feed — 200 but newest item 2025-03-31.
  - The Checkered Flag — 200 but the feed's newest item is the site's 2024 closure notice.
  - FIA `/rss.xml` — 200 but 1.1 MB of event pages, newest June 2026.
  - The Guardian — 403 to the plain client and `dc:date`-only items.
  - Team, F2, podcast and non-English alternates — the statuses in the table; every one is a 403, a 404 or an HTML
    page.

## Next steps

1. If the browser-UA question matters for The Guardian, replay it with the app's exact UA once a shell is available;
   if it answers 200, teach `NewsFeedReader` `dc:date` and add it as a fifth feed. Otherwise leave it rejected.
2. Add Sky, Formula Scout and FormulaPassion F1 to `NewsSources.All` — no parser change, no new gate.

---

## Independent re-check with `curl` and this app's user agent, 2026-11-29

The pass above had no shell, so each of the four recommended feeds was measured again here before any of them was
added to `NewsSources.All`:

| Feed | Status | Content-Type | Items | Newest |
| --- | --- | --- | --- | --- |
| `https://www.skysports.com/rss/12433` | **200** | `application/xml` | 20 | `Sun, 29 Nov 2026 17:43:00 GMT` |
| `https://formulascout.com/feed/` | 301 → **200** | `application/rss+xml; charset=UTF-8` | 10 | `2026-11-29 17:21:54` |
| `https://www.formulapassion.it/f1/feed` | **200** | `application/rss+xml; charset=UTF-8` | 20 | `Sun, 29 Nov 2026 18:57:52 +0000` |
| `https://www.racecar-engineering.com/feed/` | **200** | `application/rss+xml; charset=UTF-8` | 10 | `Thu, 19 Nov 2026 15:01:57 +0000` |

All four reproduce the pass's findings, and all four are now in `NewsSources.All` — thirteen feeds, thirteen entries in
Settings' per-source list.

**A measurement trap worth recording, hit twice in one session:** on this machine `curl -w 'status=%{http_code}\s=%{size_download}\n' -o file url`
prints `status=000` with `bytes=0` and writes no file, for sites that answer perfectly well. The same URL without
`-w`, or with `-D headers.txt`, answers `200` immediately. The cause is this box's curl build rejecting something in
the write-out; the lesson is not to read a `000` in that form as "the site is down" — `curl -sS` without `-w` prints
the real reason (`curl (43) A libcurl function was given a bad argument`) and `-D` gives the status line.
