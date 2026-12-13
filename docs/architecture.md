# Architecture

A cross-platform Formula 1 companion: historical timing, real circuit geometry, strategy, champions and
news, built from keyless public APIs. This document describes what the code is, not what it should become —
the backlog lives in `plan.md`, the reasoning in `adr.md`.

## Diagram

The whole data path, end to end. Dependencies point inward: the app knows telemetry, telemetry knows the domain,
the domain knows nothing.

```mermaid
flowchart TB
    subgraph providers["Providers — public, keyless, anonymous"]
        OF1["OpenF1<br/>sessions, location, car_data, laps,<br/>intervals, position, stints, pit,<br/>weather, race_control · 2023+ · 30/min"]
        JOL["Jolpica (Ergast)<br/>calendar, results, qualifying, pitstops,<br/>laps, standings, status · 1950+ · 500/hour"]
        F1M["media.formula1.com<br/>portraits, cars, logos, circuit cards,<br/>country flags — hotlinked, credited"]
        WCM["Wikimedia Commons<br/>CC-licensed photos, attributed on screen"]
        RSS["9 news feeds<br/>headlines and links only"]
        F1L["livetiming.formula1.com<br/>observe-only, off by default (ADR-009)"]
    end

    subgraph gates["Rate limiting"]
        G1["RequestGate per provider<br/>burst then sustained rate"]
        G2["RequestGate per provider"]
        POL["OpenF1Resilience<br/>transient retry policy"]
    end

    subgraph clients["Provider clients — F1App.Telemetry/Providers + Facts"]
        C1["OpenF1Client<br/>LocationClient · TimingClient<br/>SessionTimingLoader"]
        C2["JolpicaClient · JolpicaFactsClient<br/>SeasonResults · SeasonPoles<br/>RaceDetail · LapTimes · Standings<br/>DriverCareer · TeamCareer · CircuitRecord"]
        C3["F1ImageResolver · F1MediaCatalog<br/>WikimediaImageClient · NewsFeedReader"]
        RES["FetchResult&lt;T&gt; = T | HttpFailure | RateLimited"]
    end

    subgraph state["State (F1App.Telemetry)"]
        SNAP["TelemetrySnapshotStore<br/>latest-value per driver, stale rejected"]
        CACHE1["SqlitePayloadCache<br/>responses by key + TTL"]
        CACHE2["SqliteFactsCache (schema 7)<br/>champions · poles · winners · vault ·<br/>season_results · lap_charts · driver_results"]
        CACHE3["SqliteMediaCache + ImageMemoryCache<br/>bounded, session-scoped for F1 art"]
        REPLAY["ReplayTelemetrySource<br/>ILiveTelemetrySource — the only ingest seam"]
    end

    subgraph domain["F1App.Domain — pure, no IO"]
        REC["Records &amp; closed hierarchies<br/>Circuit · WeekendSchedule · RaceResultRow<br/>LapChartData · TeamLineage · VaultRecords<br/>StandingRow · DriverCareer · CircuitRecord"]
        RULES["Rules: TimingText · StatusClassifier<br/>PitStopBoard · LapChartBuilder<br/>StatusSummary · TeamLineages"]
    end

    subgraph app["F1App.App — MAUI, all UI in C# (ADR-004)"]
        VM["View models<br/>Weekend · TimingTower · CircuitMap · PitWall<br/>Results · Strategy · Compare · Facts<br/>Archive · Standings · Driver/Team/Circuit · News · Settings"]
        PAGES["Pages: Surfaces · F1Components · Tokens/Palette<br/>Two arrangements, never two builds (ADR-017)"]
        SKIA["SkiaSharp SKCanvasView<br/>track outline · speed trace · lap chart"]
        THEME["Themes.RebuildOnChange<br/>palette swap, not AppThemeBinding (ADR-008)"]
    end

    OF1 --> G1 --> C1
    JOL --> G2 --> C2
    F1M --> C3
    WCM --> C3
    RSS --> C3
    F1L -.->|observe only| SNAP
    OF1 -.-> POL
    C1 --> RES
    C2 --> RES
    C3 --> RES
    RES --> SNAP
    RES --> CACHE1
    RES --> CACHE2
    RES --> CACHE3
    SNAP --> REPLAY
    REPLAY --> VM
    CACHE1 --> VM
    CACHE2 --> VM
    CACHE3 --> VM
    CACHE2 --> RULES
    RULES --> REC
    VM --> PAGES
    VM --> SKIA
    PAGES --> THEME

    subgraph delivery["Delivery (ADR-025)"]
        CI["ci.yml<br/>build · 249 tests · format · live checks compile"]
        REL["release-alpha.yml<br/>0.1.0-alpha.N → prerelease<br/>APK · Windows zip · iOS simulator"]
    end

    CI -.->|on push| domain
    REL -.->|on tag or manual| app
```

Three rules the diagram is there to make obvious:

* **no arrow crosses into `F1App.Domain` from a provider** — the domain never learns a URL, a payload or a status code;
* **every provider has exactly one gate**, because free-tier budgets are per credential;
* **the only ingest seam is `ILiveTelemetrySource`**, so a recorded session and a live one reach the screens through
  the same interface (ADR-007).

## Layers

```
src/F1App.Domain/        net11.0   pure records + closed hierarchies, no IO, no framework
src/F1App.Telemetry/     net11.0   providers (OpenF1, Jolpica, Wikimedia, RSS), state, caches
src/F1App.Visuals/       net11.0   SkiaSharp drawing, no MAUI: testable and benchmarkable offscreen (ADR-029)
src/F1App.App/           MAUI      pages, view models, SKCanvasView wiring, DI, theming
tests/F1App.Telemetry.Tests        xUnit over Domain + Telemetry
tests/F1App.Visuals.Tests          xUnit over the drawings: offscreen golden images, no device
tests/F1App.UITests.Windows        Appium smoke flows, opt-in, not in CI
benchmarks/F1App.Benchmarks        BenchmarkDotNet over Telemetry + Visuals
```

Dependencies point inward: `App → Telemetry → Domain`, and Domain references nothing. Every network call,
every database read and every parse lives in Telemetry, so the whole data path is unit-testable without a
device.

## Data flow

```
OpenF1 ─┐                    ┌─> TelemetrySnapshotStore ─> UI timer (15–30 Hz) ─> pages
        ├─> RequestGate ─> provider clients ─┤
Jolpica ┘   (per provider)                   └─> SQLite caches ─> pages
```

* **One gate per provider.** Free-tier budgets are per credential, so OpenF1, Jolpica, Wikimedia and the news
  feeds each own a `RequestGate` (token bucket: burst, then a sustained rate). A 429 from any provider
  penalises its own gate and returns `RateLimited`; nothing retries in a loop.
* **`FetchResult<T>` is a union** (`T | NothingPublished | HttpFailure | RateLimited`). Required data that
  is genuinely absent is distinct from a failed read or a retry delay. A valid empty optional list can still
  be a value; callers must handle the cases they consume explicitly.
* **The telemetry store is latest-value, not a queue.** One slot per driver, newest sample wins, stale
  sequences rejected. A queue drained at a fixed cadence accumulates latency without bound; a snapshot at
  most one frame old cannot.
* **Replay is paced by the samples' own timestamps**, so the consumer cannot tell it from a live feed.

## Screens

| Screen | Rests on |
| --- | --- |
| Season | Jolpica calendar via SQLite-backed `IRaceCalendarStore` |
| Weekend | OpenF1 `/sessions` for the current meeting + `WeekendPhase` closed hierarchy |
| Pit wall | classification (OpenF1 laps/position/intervals/stints/pit/drivers) + track conditions (`weather`) + race-control messages + live replay samples |
| Timing | replay samples only |
| Track | circuit atlas, geometry from one car's recorded GPS lap, provider track icon + flag, Commons aerial photo |
| Results | six OpenF1 endpoints folded into `SessionTiming`, plus `session_result` for official points and status, `starting_grid` (via the qualifying session) for places gained, and `overtakes` for passes made and lost |
| Strategy | `stints` + `drivers` |
| Compare | replay samples, speed against elapsed time |
| Paddock | session driver list + the provider's headshot (Commons fallback) + teammate duels from cached season classifications + the race's championship swing (`championship_drivers`, beta) |
| Archive | Jolpica `/{season}/results/1.json` vault in SQLite: every race since 1950 with its winner, all-time win records and "on this day", both computed from the same rows |
| Race detail | Jolpica `/{season}/{round}/results|qualifying|pitstops.json` on demand, cached as raw payloads |
| Facts | Jolpica champions, persisted |
| News | thirteen public RSS/Atom feeds (r/formula1 removed 2026-11-22: Reddit now requires a login; four added 2026-11-29 for broadcaster, junior-formula, non-English technical and engineering coverage) |
| Settings | theme, live-feed opt-in, diagnostics |
| Report a problem | `logs/app.log` on the device, excerpted by `CrashDigest`; the issue is opened in the user's own browser. No telemetry endpoint exists (ADR-027) |

## Navigation

| Idiom | Shape | Screens |
| --- | --- | --- |
| Phone | `TabBar`, five bottom tabs | Season, Pit wall, Archive, Paddock, More |
| Desktop / Mac | flyout, five groups | every screen, grouped Live / Championship / Circuit / People / Media |

Content is shared and the arrangement is not: `Responsive.Panes` draws two columns on a wide window and one
stacked column on a phone (ADR-017), and `Responsive.IsPhone` is the switch both the shell and the pages read. A page's arrangement follows the live
width through `WidthSwitch`, which rebuilds only when the 900 pt breakpoint is crossed.

The nine non-tab screens are registered routes pushed from `MorePage` on phones and shown directly in the flyout
on desktop; both read the same `AppShell.Secondary` table (ADR-014). `F1APP_PHONE=1` forces the phone shell so
the smoke walk can exercise it on a desktop build.

## State that survives a restart

| Table | Contents | Why persisted |
| --- | --- | --- |
| `races` | calendar per season | a screen that needs the network to open is not offline-first |
| `champions` | season champions | historical, changes once a year |
| `circuit_winners` | winners per circuit | historical, changes once a year |
| `race_vault` | every WC race since 1950 with its winner | historical: one request per season, ever; the current season refreshes daily |
| `season_results` | full classification of the current season | head-to-head needs every race at driver level; refreshed daily, five paged requests |
| `media` | resolved Commons image + attribution | one request per subject, ever |

`Preferences` holds the theme mode and the live-feed opt-in.

## Theming

`Palettes.Dark` / `Palettes.Light` are the only sources of colour; `Themes.Current` answers with the palette
for the effective mode and `Themes.Changed` asks open screens to rebuild from `BuildContent()`. That is the
C# equivalent of a resource-dictionary swap, chosen because every screen here is built in code. Both
palettes are contrast-checked (light: primary 16.5:1, secondary 7.0:1, live-red text 6.4:1).

## Diagnostics

`Services/Diagnostics.cs` writes `logs/app.log` in app data and installs handlers for unhandled exceptions and
unobserved task exceptions; every page catch records what it swallowed. `F1APP_SMOKE=1` walks every
destination once and logs any page that throws — that is how the last three defects were found, including a
start-up failure that never reached a managed handler.

## Data sources and their limits

| Source | Used for | Constraint |
| --- | --- | --- |
| OpenF1 | sessions, location, car data, laps, intervals, stints, pit, position, drivers | anonymous; 3 req/s, 30 req/min (enforced); historical only — live needs a paid credential, which the project forbids |
| Jolpica | calendar, champions, circuit winners | anonymous; limit unpublished, self-limited to 120/min + burst 4, cached 24 h |
| Wikimedia Commons | driver photographs | anonymous; CC licences, attribution displayed |
| 9 RSS/Atom feeds | headlines as links | per publisher; some publishers 403 a non-browser agent |

Measured disagreements are recorded rather than papered over: for 2026 OpenF1 lists 25 race sessions and
Jolpica 23 (the two Jolpica lacks are 2026-04-12 and 2026-04-19), so OpenF1 owns the circuit list and
Jolpica supplies round numbers where it agrees. `CalendarReconciler` joins on date, never on name.

## Build

Central package management (`Directory.Packages.props`), lock files per project, warnings as errors,
`dotnet format --verify-no-changes` clean on the three non-MAUI projects. Verified targets:

```
dotnet build src/F1App.App -f net11.0-windows10.0.19041.0     # 0 warnings, 0 errors
dotnet build src/F1App.App -f net11.0-ios                    # 0 errors
dotnet test  tests/F1App.Telemetry.Tests                     # 92 passed
```

The Android target cannot be built on this machine (no SDK build-tools, `XA5205`).
