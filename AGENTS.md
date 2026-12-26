# F1 Telemetry companion — project instructions

## Data sources: open APIs only

Every data source must be public, free and anonymous: **no API key, no OAuth, no account, no credit card**. If an endpoint needs any of those, it is not a candidate — the question is settled, not negotiable per feature.

- Rate limits are part of the contract, not an afterthought: one `RequestGate` per provider, because free-tier budgets are per credential.
- Never put a credential in the client. A sideloaded open-source app cannot keep a secret.
- Simulated data is labelled as simulated in the UI **and** in the screen-reader text. No mock may be mistakable for real timing.
- Before adding a source, record base URL, auth requirement, rate limit, coverage and licence/attribution terms. If any of those is unknown, verify it with one real request before writing the adapter — never infer it from a blog post.

### Current sources

| Source | Used for | Auth | Free-tier limit |
| --- | --- | --- | --- |
| OpenF1 (`api.openf1.org/v1`) — full endpoint inventory and the measured state of every unused endpoint are in `docs/plan.md` | meetings, sessions, `location`, `car_data`, `laps`, `intervals`, `stints`, `pit`, `position` — 2023 onwards, including the next season's calendar (verified: 2027 lists 24 circuits, Mar–Dec) | **none while no session is live; an API key while one is** (corrected 2026-11-28, measured: every `/v1` call answered 401 during the Qatar weekend — "restricted to authenticated users until the session ends", with a Stripe link; the same calls answered 200 anonymously hours earlier) | 3 req/s, 30 req/min (enforced: a burst of 5 returns 429) |
| Blacktop (`api.ocblacktop.com/v1`) — measured 2026-11-28, **not used by the app** | calendar with full session schedules, drivers, teams, seasons, standings, session results on the free plan; lap-times, lap-chart, F1 sub-lap telemetry and live timing are `402` (`requiredTier: hobby`) | **`x-api-key` header** — an account and, above the free plan, a paid tier. Present in `AGENTS.md` terms that is *not* a candidate, and a sideloaded app cannot keep the key; `BlacktopClient` takes it at construction and refuses to call without one | 60/min and 7 500/month, advertised in `x-ratelimit-*` headers (measured) |
| Jolpica-F1 (`api.jolpi.ca/ergast/f1`) | calendar, results, standings, champions, race vault, race detail | none | **published**: burst 4/s, sustained **500/hour** (`jolpica/jolpica-f1/docs/rate_limits.md`, checked 2026-11-22). One shared gate paced at 8/min (480/hour) with burst 4, because the cap is per IP; plus the 24 h cache |

**Measured disagreement, corrected 2026-11-28:** for 2026 OpenF1 lists 25 race sessions and Jolpica 23; the two
Jolpica lacks are 2026-04-12 and 2026-04-19 — **Bahrain and Saudi Arabia, both cancelled**, which OpenF1 keeps with
`is_cancelled: true` and their sessions still published. Jolpica is not incomplete here; OpenF1's 25 is inflated by
two races that will not run. **OpenF1 still owns the circuit list**, and `is_cancelled` is the flag to key on
(evidence: `docs/research/2026-11-28-endpoints.md`). `CalendarReconciler` joins on race date, never on
name ("Sakhir" vs "bahrain"), and the Track screen shows how many meetings the other calendar does not have.

Two Jolpica quirks, both measured: the cross-season filter `driverStandings/1.json` answers **400** — only
`/{season}/driverStandings/1.json` works, so the champions wall costs one request per season — and the
champions are cached for 24 hours rather than fetched per screen.
| OpenF1 image URLs (`drivers.headshot_url`, `meetings.circuit_image`, `meetings.country_flag`) | driver portraits, track-layout icons, country flags — served from `media.formula1.com` | none (the URLs ship in the OpenF1 payloads) | same OpenF1 budget; the media host itself answered 200 to every probe with no key |
| News feeds (13, see `NewsSources.All`) | headlines as links only, never article bodies | none | per-publisher; some publishers 403 a non-browser agent. Four added 2026-11-29 for coverage the nine lacked — broadcaster (Sky), junior formulae (Formula Scout), non-English technical (FormulaPassion), engineering (Racecar Engineering) — each re-verified with the app's own user agent; audit in `docs/research/2026-11-29-news-feeds.md` |
| OpenStreetMap tiles (`tile.openstreetmap.org`) | venue map basemap only — exact circuit coordinates come from Jolpica; tiles are not cached offline/pre-seeded; visible `© OpenStreetMap contributors` attribution + app User-Agent, 7-day local cache | none | Tile Usage Policy best-effort, no published SLA; identifying User-Agent, visible attribution, ≥7-day cache and no bulk/offline use required. Measured `GET /0/0/0.png` with app UA: `200 image/png`, 6,788 bytes, cache headers (2026-12-25); audit in `docs/research/2026-12-25-mapsui-circuit-location.md` |

**r/formula1 removed 2026-11-22, measured:** Reddit answers `404` for `/r/formula1/.rss`, `429` for
`/r/formula1.rss` and a `302` for `old.reddit.com` to anonymous clients — a feed behind a login is not a candidate.

Feeds verified one by one before being added; `f1technical.net`, `planetf1.com`, `gpblog.com`,
`crash.net` `/rss/news` and the Megaphone/Acast podcast URLs returned 404 and were left out. The
`The Race` podcast feed answers 200 but is 3.5 MB per poll, so the YouTube channel feed (24 KB) is used
for the audio/video affordance instead.

Rate limits were read from the providers' own docs; re-verify before relying on the numbers.

## Images: two sources, one of them not open

Wikimedia Commons images are CC-licensed and carry author + licence in the UI, as the licence requires
(`docs/adr.md` ADR-010). The images OpenF1 returns in its payloads are **Formula 1's own artwork**, hosted on
`media.formula1.com`: they need no key, but they are not freely licensed. They are used here as the
provider publishes them - never copied, cropped or redistributed - with an on-screen credit
("Portrait: Formula 1 media, via OpenF1", "track icon and flag: Formula 1 media, via OpenF1"). Commons remains
the fallback for any driver the provider omits, so the app still has a freely licensed path for every subject.

## The one non-open source, and why it is off

`livetiming.formula1.com/signalrcore` is Formula 1's own live-timing hub. Verified: negotiate answers
200 with a connection token, the WebSocket connects, the JSON handshake is acknowledged, without any
key. It is undocumented, F1's terms are unlikely to permit third-party clients, and payload shapes are
unverified outside a live session — so `OfficialLiveTimingClient` only observes and reports, never feeds
the store, and the Settings toggle that enables it defaults to **off**. Nothing in the app depends on it.
`TimingDataParser` reads the community-documented `TimingData.Lines` shape and is unit-tested against a
fixture, but the hub has never been observed sending data from this project, so the parser's output is
reported as a count in Settings and never reaches a screen. Settings captures every received frame to
`live-frames.jsonl` in app data, so the first live session produces the fixture the parser needs.

## Build hygiene

Central package management is on: versions live in `Directory.Packages.props` and no csproj carries a
`Version` attribute. Restore writes `packages.lock.json` per project. `dotnet format --verify-no-changes`
must stay clean for the three non-MAUI projects; the app project cannot be format-verified on a machine
without the Android SDK.

## Versioning

Every PR we open to `master` bumps the app version before the PR is created. Keep these three base-version
locations in sync:

- `src/F1App.App/F1App.App.csproj` — `<ApplicationDisplayVersion>`
- `.github/workflows/release-alpha.yml` — `env.BASE_VERSION`
- `.github/workflows/private-alpha.yml` — `env.BASE_VERSION`

Bump the patch (the last number, for example `0.4.2` → `0.4.3`) for fixes and chores, and the minor (the middle
number, for example `0.4.2` → `0.5.0`) for user-facing features. Update current-version references in `README.md` and
`docs/deploy/ci.md` in the same PR; leave historical records (ADR evidence, past releases, test fixtures) unchanged.
Start from the version the csproj currently carries; do not copy the examples above.

## Required UI verification with Ailoha

For every user-visible change, use Ailoha on the running app on **Windows desktop and Android mobile** (device or
emulator). Navigate to the affected screen, exercise the changed interaction or state, and inspect a screenshot
on each platform. Record the platform, scenario, and screenshot path or finding. A build or a pass on one platform
is not a substitute for the other. If Ailoha or a target is unavailable, state what is blocked and leave that
platform unverified. See [Ailoha setup](docs/agent/context.md#ailoha-dev-only-ui-agent).

## Screens and what each one rests on

Weekend hub (timetable + phase) · Timing (replay tower) · Track (circuit atlas with live markers only for
the replayed session) · Results (session classification) · Strategy (stint strips) · Compare (two speed
traces) · Facts (world champions) · News (headlines) · Settings (live-feed opt-in).

One replay at a time: picking a session on Results and pressing "Replay this session" switches what the
Timing tower and the Track markers show. Nothing on any screen is generated.

## Where the timing data comes from

`ILiveTelemetrySource` is the only seam between ingest and state. It is fulfilled by
`ReplayTelemetrySource`, which replays a recorded session window loaded by `OpenF1ReplayLoader`:
circuit geometry from one car's GPS lap, positions and car telemetry from the same window. All three
requests are anonymous and inside the free tier (measured: 371 outline points and 2 380 samples for
a 30 s window, ~3.7 s cold).

Nothing on screen is generated. If a coordinate or a speed is not in the payload, it is not drawn, and
a failed load reports the reason instead of falling back to invented data.

## Agent skills

### Issue tracker

Issues live in GitHub Issues on `aeleftheriadis/F1MauiApp`, driven by the `gh` CLI (installed and authenticated; the
five labels exist).
See `docs/agents/issue-tracker.md`.

### Triage labels

The five canonical roles, with the default strings kept as-is: `needs-triage`, `needs-info`, `ready-for-agent`,
`ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one vocabulary for the repo, ADRs in the single `docs/adr.md` file, and `docs/plan.md` as the measured
record of what exists and why. See `docs/agents/domain.md`.

### Spec Kit

Spec Kit (CLI 1.5.1, Pi integration) is installed: scripts in `.specify/`, prompts as `/speckit.<step>`.
Order: constitution, then specify, clarify, plan, tasks, implement, one `specs/NNN-<feature>/` folder per feature.
The project's own specs in `specs/ready-*.md` and `specs/draft-*.md` stay where they are. See the
[2026-12-26 setup note](docs/agent/findings.md#2026-12-26--microsoft-spec-kit-pi-integration-and-nightmanager-removed).
