# Architecture decision records

Numbered, append-only. Each records the decision that was made, the evidence behind it, and what it costs.
A decision here is only superseded by a later entry, never edited away.

---

## ADR-001 — Only keyless, anonymous public APIs

**Status:** accepted

**Context.** The app is sideloaded and open source, so it cannot keep a secret. Several attractive F1 data
products (live timing, high-resolution telemetry) are behind paid tiers.

**Decision.** Every data source must be public, free and anonymous: no key, no OAuth, no account, no credit
card. A capability that exists only behind a paid tier is not implemented — it is modelled as a port and left
unfulfilled.

**Evidence.** OpenF1's free tier serves history from 2023 onwards at 30 req/min with no key; real-time needs a
paid credential and an OAuth2 token, and OpenF1's own documentation says a client should never embed one.

**Consequences.** No live timing, no team radio, no onboard video. In exchange there is no credential to leak,
no billing surface, and the app works for anyone who clones it.

---

## ADR-002 — Nothing on screen is generated

**Status:** accepted

**Context.** The prototype for this app simulated 20 cars on a hand-drawn Las Vegas layout.

**Decision.** Delete the simulator. Coordinates, speeds, gaps, positions and pictures all come from payloads.
Where the data is missing the row shows an em dash and the screen says why. A simulated source may exist only
as a clearly labelled offline fixture.

**Evidence.** OpenF1's `/location` returns a real circuit trace: one car's 150 s of GPS closes a 5.31 km loop at
Bahrain (the venue is 5.412 km), and a 30 s window yields 2 380 samples across 20 cars.

**Consequences.** The Track screen cannot draw a circuit until a session is loaded, and the app is useless
before its first successful fetch. Both are visible states, not failures.

---

## ADR-003 — Latest-value telemetry store, not a queue

**Status:** accepted

**Context.** The original design pushed frames into an unbounded `Channel` drained by a fixed-cadence timer.

**Decision.** One slot per driver in `TelemetrySnapshotStore`; the writer keeps the newest sample and rejects
stale sequences; readers take a copy on a render tick.

**Evidence.** Free-tier OpenF1 emits ~3.7 Hz per car, roughly 75 messages a second in total, and a queue
drained at 30 FPS is behind by construction and grows without bound whenever the producer outruns the drain.
Measured cost of a 20-driver read: 309 ns, 0.0009 % of a 33 ms frame budget.

**Consequences.** No ordering guarantees beyond sequence numbers, and no history: charts that need a window
keep their own `RingBuffer`.

---

## ADR-004 — All UI in C#, no XAML

**Status:** accepted

**Context.** MAUI templates default to XAML, and the prototype's visual language is dense custom chrome.

**Decision.** Pages are built in C# with object initialisers and small `Surfaces` helpers. No `.xaml` files
exist in the app project apart from the Windows platform stub.

**Consequences.** A typo in a colour or a property is a compile error, and bindings use compiled paths; there
is no XAML hot reload, so layout iteration needs a rebuild. Theming has no resource dictionary to swap, which
is why ADR-008 exists.

---

## ADR-005 — SkiaSharp `SKCanvasView` (software), pre-rendered geometry

**Status:** accepted

**Context.** Two surfaces are custom-drawn: the circuit map and telemetry traces.

**Decision.** Use `SKCanvasView`, rebuild the path only when a new outline arrives, and keep per-frame work
proportional to the markers rather than the path.

**Evidence.** Microsoft's own documentation states `SKCanvasView` is software-rendered and `SKGLView` is the
GPU one; `SKGLView` has no Mac Catalyst handler. A 340-point outline is rebuilt once per session, not per frame.

**Consequences.** Software rasterisation on mobile — acceptable at this geometry density, and measured
before anything else changes: the trigger to move to `SKGLView` is a frame above 16 ms, not a hunch.

---

## ADR-006 — Hand-written SQL with `Microsoft.Data.Sqlite`, no ORM

**Status:** accepted

**Context.** Three caches: calendar, facts and media metadata. All are read-mostly and rebuildable.

**Decision.** Hand SQL with parameterised statements, schema created on open, one connection per call.

**Consequences.** No model-building cost at startup and no trim/AOT friction from an ORM; migrations are manual
(`PRAGMA user_version`). Every statement is parameterised — there is no string-built SQL anywhere.

---

## ADR-007 — Session-driven replay, one replay at a time

**Status:** accepted

**Context.** Earlier builds pinned the app to a hardcoded 2024 window while the atlas showed 2026.

**Decision.** `SessionRunner` owns one replay. `SwitchToAsync` cancels the current load or stream, clears the
store and starts again under a semaphore, so two quick taps cannot interleave. On start-up a
`DefaultSessionResolver` picks the current weekend's latest finished session, else the most recent completed
race of the season, else the recorded fallback.

**Evidence.** On 2026-11-15 the current meeting (Las Vegas) had no finished session, so the resolver selected
Interlagos 2026-11-08 (session 11412) — verified live.

**Consequences.** Screens that show replay data are coupled to one current session; comparing two sessions at
once is not possible.

---

## ADR-008 — Theming by palette swap, not `AppThemeBinding`

**Status:** accepted

**Context.** ADR-004 removed resource dictionaries, so `AppThemeBinding`/`DynamicResource` have nothing to bind
to. Users are expected to want a light theme in daylight.

**Decision.** `Palettes.Dark` and `Palettes.Light` hold every colour under role names; `Themes.Current` resolves
the active palette from `UserAppTheme` (or the OS, or a saved preference) and `Themes.Changed` tells screens to
rebuild from `BuildContent()`.

**Evidence.** Contrast is computed, not eyeballed — light: primary 16.5:1, secondary 7.0:1, live-red text 6.4:1,
sector colours 7.1:1 and 5.0:1; dark: 18.8/7.7/6.5. Android declares `ConfigChanges.UiMode`, so an OS switch
does not restart the activity.

**Consequences.** A theme switch rebuilds the visible screen and loses scroll position. In exchange there is no
stale-colour class of bug, because nothing caches a colour on an element.

---

## ADR-009 — Formula 1's SignalR hub is observe-only, off by default

**Status:** accepted

**Context.** There is exactly one keyless live-timing endpoint: `livetiming.formula1.com/signalrcore`. It is
undocumented, F1's terms are unlikely to bless a third-party client, and its payload shapes are unverifiable
outside a session.

**Decision.** Wrap it in `OfficialLiveTimingClient`, which connects, subscribes and **reports what it saw**. It
never feeds the store. The Settings toggle defaults to off. Received frames are captured to
`live-frames.jsonl` so the first live session produces the fixture the parser needs.

**Evidence.** Negotiate answers 200 with a connection token, the WebSocket connects, the handshake is
acknowledged; 15 s of subscription produced zero frames off-session.

**Consequences.** The one interesting non-open source exists but is inert. `TimingDataParser` is unit-tested
against a hand-built fixture and its output is reported as a count, never rendered.

---

## ADR-010 — Freely licensed media from Wikimedia Commons, with attribution

**Status:** accepted

**Context.** The prototype's paddock is built on driver portraits, helmet galleries and car photography. Only
the first has a source that fits ADR-001.

**Decision.** Query Commons through its public API for portraits, cache the resolved URL with its author and
licence in SQLite, display the attribution under every picture, and state plainly when nothing free exists.

**Evidence.** A query for "Lewis Hamilton 2024" returns `File:Lewis Hamilton 2024 Chinese GP.jpg`, CC BY-SA 4.0,
with the author; the API needs no key. Results are not reliably recent (a plain "Max Verstappen" query returned
a 2017 photo), so the current year is tried first and the file title is shown alongside the attribution.

**Consequences.** Helmet galleries, livery studio shots and corner photograph galleries are not implemented;
those panels say so. Commons itself gets one request per subject, ever.

---

## ADR-011 — Lazy page construction for sections with heavy dependencies

**Status:** accepted

**Context.** Adding the paddock page as a constructor dependency of `App` broke start-up. Two separate causes
were found: an unregistered `Func<T>` factory (DI threw before any managed handler could log), and a missing
`RequestGate` registration that only surfaced when the page was first navigated to.

**Decision.** Destinations whose pages touch media or caches are added to the shell as a `DataTemplate` over a
DI-backed factory, so the page is built on first navigation. Start-up constructs only what the first screen needs.

**Consequences.** A broken section can no longer take down the shell, and start-up is measurably cheaper. The
cost is that a failure appears when the tab is opened rather than at launch — which the `F1APP_SMOKE` walk
covers.

---

## ADR-012 — Failures are logged to a file, and swallowed exceptions are recorded

**Status:** accepted

**Context.** An exception that reached the user left no trace, because `AddDebug()` only writes to the debugger.

**Decision.** `Diagnostics` installs a file logger plus handlers for unhandled and unobserved exceptions, writing
`logs/app.log`. Every page `catch` records the exception with its screen name. `F1APP_SMOKE=1` walks all
destinations and logs per-page failures.

**Evidence.** Three defects were located this way: a `NullReferenceException` inside
`SemanticScreenReader.Announce` on unpackaged WinUI (which re-threw from a catch block and became an unobserved
task exception), a font probe erroring on every label, and the two DI failures in ADR-011.

**Consequences.** The app writes to disk on the user's device; the log holds no personal data, only provider
status, counts and stack traces.

## ADR-013 — The archive is one request per season, persisted per season, and its records are computed

**Status:** accepted

**Context.** "All seasons, all races" reads as thousands of requests: Jolpica's per-race results endpoints
would cost ~7 400 requests for 1950→today. The user asked for the full archive on keyless sources, and
Jolpica self-budgets to bursts of four.

**Decision.** The vault syncs with one request per season: `/{season}/results/1.json` answers with the whole
season's races and their first-place results (measured against the live endpoint for 1950, 2023 and 2026).
Rows are written per season into `race_vault`, so an interrupted sync resumes at the first missing season
instead of starting over; past seasons are fetched once, the current season refreshes when a day old. The
record book (all-time wins by driver and constructor) is computed from the cached rows, never fetched.

**Evidence.** First live sync filled 989 races (1950-2020) before the process was stopped; the second run
added only the missing seasons, ending at 1,147 races across 76 seasons with the all-time win counts matching
the published record (Hamilton 106, Schumacher 91; Ferrari 246). Unit tests pin the same behaviour: parse
shape, per-season resume, failure reporting, and record computation.

**Correction (same day).** The Indianapolis 500 is championship-scoring 1950-1960 and Jolpica lists it among
each season's races; it is not a Grand Prix, so the vault now drops it at parse time (`circuitId ==
"indianapolis"` **and** season <= 1960, because the 2000-2007 US GP shares that circuit id) and a v3 schema
migration deletes the eleven rows an already-synced device holds. Measured after the migration: 11 rows
removed, the 8 US GPs kept, 0 duplicates, 1 158 races across 77 seasons.

**Consequences.** The first open of the Archive screen is the only one that pays for the network (~78
requests under a minute at burst four); every later open reads SQLite. A season that fails is skipped and
reported, not retried until the next open. "All details" per race (full classification, qualifying, pit
stops) is *not* what this stores - one row per race carries the winner; anything else stays on the Results
and Strategy screens, which have per-session data OpenF1 only publishes from 2023.

## ADR-014 — Platform navigation per idiom: bottom tabs on phones, flyout on desktop

**Status:** accepted

**Context.** Every screen was a `FlyoutItem` group holding one `Tab`, which on a phone is a hamburger menu -
a pattern iOS and Android users read as a web app, not a native one. The prototype that set the visual target
has five primary tabs.

**Decision.** `DeviceInfo.Idiom == Phone` selects a `TabBar` with five destinations (Season, Pit wall, Archive,
Paddock, More); the remaining nine screens are `Routing.RegisterRoute` entries pushed from `MorePage`, which is
generated from one table (`AppShell.Secondary`). Desktop and Mac keep the flyout, which is the desktop idiom for
a dozen screens. Routed pages are created by `ServicesRouteFactory` from the container, because the default
`Activator` path requires a parameterless constructor and every page takes its view model from DI.

**Evidence.** `F1APP_PHONE=1` forces the phone shell inside a desktop build, so the walk exercises it: 5 tabs and
9 pushed routes, 23 navigations, zero page failures. The desktop walk covers its 13 destinations, also clean.
The first attempt pushed `more/{route}` and every route failed with "Relative routing to shell elements is not
currently supported" - a registered route is pushed by its plain name, which the walk then verified.

**Consequences.** Two navigation wirings to keep, but one page set, one route table and one walk. A screen added
to `Secondary` appears in the More list automatically; a screen added as a tab needs a deliberate decision, which
is the point. The phone shell has not been seen on a phone - the forced-shell walk proves wiring, not appearance.

## ADR-015 — Teammate duels come from paged season classifications, counted only where both cars were classified

**Status:** accepted

**Context.** "Teammate head-to-head" is the first Paddock stat that is not a photo or a roster row, and it needs
every race of a season at driver level. Measured: `/{season}/results.json` returns 479 rows for 2024, and
Jolpica clamps `limit` to 100 (asking 500 or 1000 still answers 100), so a season is five paged requests.
`/{season}/results/1.json` - the archive's endpoint - carries only the winner, so it cannot answer this.

**Decision.** A `JolpicaSeasonResultsClient` pages the season and the rows land in `season_results` with a
24-hour TTL; `TeammateDuelService` computes duels from those rows. A pair is only compared when both cars of
one constructor finished with a numeric position, and the result is emitted both ways round so either driver can
be shown. Average position delta is a double division from the driver's own point of view (positive = ahead).

**Evidence.** Live run: 440 classifications cached for 2026. The computed numbers are symmetric and plausible -
Verstappen 16-4 over Hadjar with +1.7 places and 15-5 on grid; Norris 12-8 over Piastri; Hamilton/Leclerc 10-10
with deltas of exactly opposite sign. Two of these tests failed first and found real defects: integer division
reported every fractional average as 0, and the duel was keyed on a driver id that no open-f1 driver code
matches (both fixed).

**Consequences.** Five requests per season, once a day - far inside the self-imposed budget. A season whose page
fails is reported as unavailable rather than counted over the pages that succeeded: half a season would be a
wrong number, not a smaller one. Qualifying comparison uses the grid, which is the only qualifying data in the
classifications payload; real Q1/Q2/Q3 gaps would need the qualifying endpoint at one request per race.

## ADR-016 — Provider-supplied images come first, with the licence stated on screen

**Status:** accepted

**Context.** The OpenF1 payloads carry image URLs the app was ignoring: `drivers.headshot_url` (21 of 22 drivers
in the 2026 Las Vegas session), `meetings.circuit_image` and `meetings.country_flag`. Until now the Paddock
searched Commons for a portrait and the Track had no circuit artwork at all. Those URLs are Formula 1 media,
which is not an open licence - unlike every other source in this project.

**Decision.** The provider's headshot is shown first and labelled "Portrait: Formula 1 media, via OpenF1";
Commons stays the fallback and keeps its author-and-licence caption. The Track header shows the country flag
and the official track-layout icon from `meetings` (one extra request per season, best effort), credited
"track icon and flag: Formula 1 media, via OpenF1". The Commons aerial photograph stays on the same screen
with its full CC attribution.

**Evidence.** All three URL classes answered `200 image/png` with no key: headshot 93x93 (11 KB), circuit icon
960x720 (17 KB), flag 1000x563 (2.4 KB). `meetings?year=2026` returned 27 meetings, all with a circuit image.
The catalogue's extra request is one per season and is ignored when it fails, so a picture never blocks a map.

**Consequences.** Images are displayed as the provider serves them - never copied, cropped or bundled - and
every screen that shows them says whose they are. This is the one place where "open APIs" does not mean "open
licence", and AGENTS.md records that explicitly rather than letting the rule quietly mean less.

## ADR-017 — One content, two arrangements: a phone column and a wide two-pane

**Status:** accepted

**Context.** The layouts were designed against a phone-width prototype, and on a desktop they read as a
stretched phone app: a narrow column of rows across a wide window. The request was to support both without
maintaining two UIs.

**Decision.** `Responsive.Panes(primary, secondary, share)` returns a two-column grid on a wide window and a
single stacked column on a phone; the page, its bindings and its view model are shared, so only the arrangement
differs. `Responsive.IsPhone` is the single switch, and `AppShell` now uses the same one, so shell shape and page
arrangement can never disagree. Applied to Paddock (roster | dossier), Track (map | facts), Season (rounds |
hero) and Archive (races | record book); tables (Results, Timing) simply use the extra width.

**Evidence.** Both arrangements walk clean: 13 destinations wide, 23 navigations with `F1APP_PHONE=1`, and the
theme-switching stress run (36 navigations, 3 rounds x 2 themes x 6 screens) reports 0 exceptions, 0
`COMException`, 0 "already a child" warnings. Two defects were caught building this: the Archive wide branch
added a pane that was still parented (warning "Grid is already a child of RefreshView"), and it added the list
grid instead of the RefreshView that owns it - both fixed, and the second is why the list keeps its
pull-to-refresh in the wide layout instead of losing it.

**Update (same day) - the arrangement now follows the live width.** `Responsive.IsWideAt(width)` compares against
a 900 pt breakpoint, and each adapted page owns a `WidthSwitch` that reports only when the width *crosses* it:
a page rebuilds its content on a crossing, never on every resize event. The initial state comes from the idiom, so
the first layout pass does not rebuild anything. Verified by the stress harness, which now resizes the window to
700 then 1500 pt and walks Season and Paddock after each: 0 exceptions, 0 `COMException`, 0 re-parent warnings.

**Consequences.** A phone keeps one column whatever happens; a narrow desktop window (split screen, ~700 pt)
now falls back to one column instead of clipping two; and a window dragged across the breakpoint rebuilds once
per crossing rather than continuously. `Responsive.IsWide` (idiom only) is still what a page uses before its
first layout pass.

## ADR-018 — Race detail is fetched on demand, never bulk-synced

**Status:** accepted

**Context.** The archive holds every race since 1950 with its winner. Showing a race in full - classification,
qualifying, pit stops - from the same source needs three endpoints per race. For 77 seasons that is roughly
5 500 requests, most of them for races nobody will open.

**Decision.** A race's detail is fetched when the race is opened: three requests, then cached as raw payloads in
SQLite through the same `SqlitePayloadCache` the OpenF1 client uses. Each section is independent - qualifying is
only published from 1994 and pit stops from 2012 - so an empty section is reported as "not published", never as
"none happened".

**Evidence.** Live probe of 2026 round 20: results 22 rows, qualifying 22 rows, pit stops 30 rows. Unit tests
cover the three-section happy path, a 1970 race with neither optional section (both 404), a failing
classification, and a second open served entirely from cache (3 requests total for two opens).

**Consequences.** Opening a race cost 3 requests once; the archive itself still costs one request per season.
A user with no network can read every race they have already opened and no more - which is the same trade the
champions screen makes. The alternative, a bulk sync, would trade thousands of requests for a completeness the
UI cannot show faster than on-demand loading already does.

## ADR-019 — F1's own artwork, hotlinked and credited, never stored

**Context.** The app adopted F1.com's visual language. That language is carried partly by artwork: transparent
driver cutouts, team car cutouts, white team logos and 16:9 circuit cards. The project's standing rule is that
every source is public, keyless and anonymous, and that images are used as their publisher issues them.

**Decision.** `media.formula1.com` answers all four asset types with no key and no account, so it qualifies as a
source on the same terms as OpenF1's payload images. They are **hotlinked** from the CDN, held in a bounded
in-memory cache for the session, credited on screen ("Formula 1 media"), and never downloaded, resized locally,
cached to disk or redistributed. Nothing of F1's artwork survives the app closing.

URLs are built from `F1MediaCatalog`, a table of identifiers verified one by one with real requests: 24 driver
cutouts, 11 team cars and logos, 22 of 23 circuit cards today (the 2026 Abu Dhabi card returns 404 at the shared
slug pattern, and the official page publishes no card for that round either — so it is absent, not guessed). An
identifier that is not in the table resolves to `null` and **no request is made for it**: the screen draws the
OpenF1 track icon, the provider headshot, a Commons portrait, or a designed initials tile.

**Evidence.** Probes recorded in `docs/agent/findings.md`: every listed asset answered 200; the sizes are
real (driver cutout 124 KB at `w_720`, car 20–41 KB, circuit card 39 KB, logo 746 B). `F1MediaCatalogTests`
pins the exact URL strings so a tidy-up cannot invent a prettier path, and `F1ImageResolverTests` covers the
404-then-fallback path with a stub handler.

**Consequences.** This is F1's copyrighted artwork and the app is a personal, sideloaded build — the same
position ADR-016 already took for provider-supplied portraits, extended to cars, logos and circuit art. F1 can
change or withdraw these paths at any time; the fallback chain means a withdrawal degrades the screens rather
than breaking them, and a new season needs the tables extended and re-verified. The catalogue is the cost of
honesty here: an id we have not verified is an id we do not request.

---

## ADR-020 — A read that costs many requests is a deliberate action, cached afterwards

**Status:** accepted

**Context.** Three datasets are worth showing but are not free to fetch. Jolpica pages a race's lap timings by
*row*, not by lap — `limit=1000` still returns 100 rows, measured, so a 57-lap race is twelve requests and about
ninety seconds at the 8-a-minute gate. A driver's career is ~254 rows, three pages. A season's classifications
are five. Doing any of these when a screen appears makes the archive feel broken, and a user cannot tell "slow"
from "failed".

**Decision.** Long reads follow one shape: a **button** that names what it will fetch, **page progress** while it
runs (`lap chart: page 3 of 12`), a **cancel** by leaving the page, and a **cache** so the second visit is local.
The cache stores the *rows*, never the rendered view, so a change to formatting or computation still reaches
cached data. A failed page aborts the whole read: half a career presented as a career is a wrong fact, not a
smaller one.

**Evidence.** Lap chart: 2024 Bahrain cold 67.7 s / 12 pages, warm 0.01 s. Career table: cold 2.3 s / 3 pages,
warm 0.01 s. Both measured through the shipped client, both identical after the cache round trip. The cache lives
in `SqliteFactsCache` (`lap_charts`, `driver_results`, `season_results`) with a 24-hour TTL.

**Consequences.** Three screens carry a button where they could have carried a spinner for ninety seconds. The
cache is one more schema to migrate — v5 → v6 → v7 so far — and every migration is guarded by the version the step
belongs to, not by "this database is old", because an additive bump must never replay a destructive step.

---

## ADR-021 — Identity pages read unpaged, and a fact we cannot read is absent rather than zero

**Status:** accepted

**Context.** Driver, team and circuit pages need to be cheap on open, and the provider refuses several obvious
reads. Measured 2026-11-28: `/drivers/{id}/driverStandings/1.json` answers **400**, and a cross-season
`/drivers/{id}/driverStandings.json` answers **400** too (`Missing one of the required parameters
['season_year']`). A title count from the API would therefore be one request per season.

**Decision.** Each identity page is two or three **unpaged** reads: the driver/constructor/circuit, its seasons,
and — for wins — a one-row `results/1.json` whose `MRData.total` is the count (Verstappen 75, McLaren 202, one
request each). **Titles come from the champions list the Facts screen already caches**, matched on the published
name; an empty cache yields an empty array, which the sheet renders as *"not read (open Facts once to cache the
champions)"* — never as "0 titles". Circuits are resolved by **race date** against the season calendar, because the
app holds no Jolpica circuit id and inventing an alias table for one would be a second source of truth.

**Evidence.** Research file `docs/research/2026-11-28-identity-sources.md`: one real request per field, with the two
400s recorded. Verified through the shipped client: `Max Verstappen (VER) #3 Dutch born 1997-09-30`, 75 wins,
seasons 2015–2026; Silverstone by date, 61 races, 34 winning drivers.

**Consequences.** A driver's titles appear only after the champions cache exists, which is a visible dependency
between two screens; the alternative was 12 requests per page open. Every count carries an era where coverage is
partial, and "absent" and "zero" are different states throughout the domain records.

---

## ADR-022 — Name lineage is a maintained table, because the provider keeps one id per name

**Status:** accepted

**Context.** Jolpica stores a constructor per name, so one team becomes several ids: Tyrrell, BAR, Honda, Brawn and
Mercedes; Jordan through Aston Martin; Minardi through RB. Summing titles or wins by name silently splits a team's
record across its own names — a wrong number that looks plausible.

**Decision.** `TeamLineages` (`src/F1App.Domain/TeamLineage.cs`) holds eight chains, each listing ids **and** the
names the champions cache can be matched against. It is **data to maintain**, not code: a rename needs a row. A team
page opens from any name in a chain, sums wins across the chain, and lists the names beside the total so the figure
can be checked. `tools/lineage-check.cs` validates the table against the provider on every run.

**Evidence.** The check earned its keep three times: Jolpica lists the 2006 team **twice** (`mf1` and `spyker_mf1`,
both season 2006 — including both would double-count it); ids span unrelated eras of one marque (`honda` 1964–68
*and* 2006–08, `alfa` 1950–51 and 2019–23, `aston_martin` 1959–60 and 2021–), so `Established` is the start of the
*unbroken* chain; and ids overlap in time (`renault` reaches 2020 while `lotus_f1` covers 2012–15), so a naive ordered
comparison reports phantom gaps. Verified: Aston Martin reads **5 wins** — Jordan's 4 plus Racing Point's 1.

**Consequences.** A future rebrand needs a table row, and nothing detects that automatically except running the
check. In exchange the team record is right, and the number on screen is accompanied by the names it was summed over.

---

## ADR-023 — Country flags are a probed slug table, and a country with no asset gets no flag

**Status:** accepted

**Context.** The archive lists every race ever run; a flag on each row is a small thing that makes the list readable.
OpenF1 ships a `country_flag` URL per meeting, but only for meetings it covers — 21 countries, from 2023.

**Decision.** F1's media host serves flags at a deterministic path (`Flags 16x9/{slug}-flag.png`), so `CountryFlags`
is a table of **verified** slugs rather than a request per race. The table is generated from probe results, not typed
by hand: every one of the archive's 34 countries was requested, 31 answer 200, and the three that do not — Korea,
Argentina, Morocco — resolve to `null`, which the row hides. Three slugs differ from the country text because Jolpica
abbreviates (`UK` → `great-britain`, `USA` → `united-states`, `UAE` → `united-arab-emirates`), and OpenF1's long
spellings map to the same images.

**Evidence.** Probe results recorded in `docs/research/2026-11-28-endpoints.md` and `docs/agent/findings.md`; the
table was regenerated from those results after a hand-written version contained an entry nobody had probed.

**Consequences.** Flags are F1 artwork, hotlinked and credited like the rest (ADR-019). A new country on the calendar
shows no flag until someone probes its slug and adds a row — which is the intended behaviour: an unverified id is an
id we do not request.

---

## ADR-024 — Weather is era-bounded, and the era is answered before the provider is asked

**Status:** accepted

**Context.** OpenF1 publishes per-session weather from 2023, and the archive can show races back to 1950. Worse,
`OpenF1Client.GetSeasonSessionsAsync` **throws** `ArgumentOutOfRangeException` for a year before 2023 rather than
returning an empty answer, so asking it for a 1974 race fails the whole read, not just the weather line.

**Decision.** `RaceConditionsClient` answers the era itself for any season before 2023 — a 204 carrying
"weather begins in 2023" — **without making a request**, and the race page renders that as a sentence. From 2023 it
resolves the session by the race's own date and summarises the latest sample, stating how many samples the session
published. A 401 is reported as a paywall, not as missing data.

**Evidence.** 2024 British Grand Prix, through the shipped client:
`air 16.0 °C · track 26.2 °C · 68% humidity · wind 1.6 m/s · dry · 147 samples`. A test asserts the HTTP handler sees
**zero** requests for 1974.

**Consequences.** One more client that knows a provider's coverage window, and one more era label. The alternative —
a blank panel — reads as a failure, and a request that throws takes the page with it.

---

## ADR-025 — Alpha delivery: derived versions, prereleases, and a debug-signed APK

**Status:** accepted

**Context.** The app is not 1.0 and should not look like it. Hand-edited version numbers drift, two runs can claim
one version and overwrite a release, and an Android artifact needs a signature that an alpha does not have.

**Decision.** Two workflows (`.github/workflows/`). `ci.yml` builds, tests and format-checks on every push and
compiles every `tools/*.cs` live check. `release-alpha.yml` publishes the app on a `v*` tag or manually and always
creates a GitHub **prerelease**: an Android APK (debug-signed, and named so), a Windows folder zip
(`WindowsPackageType=None`, no MSIX, no certificate), and an iOS simulator build behind a manual input because macOS
minutes cost ten times Linux on a private repo. The version is **derived**: `0.1.0-alpha.<run number>`, or the tag's
own name on a tag push.

**Evidence.** The version logic was exercised for both cases (`v0.1.0-alpha.7` → `0.1.0-alpha.7`; branch run 42 →
`0.1.0-alpha.42`). The workflows themselves have **not run yet** — no runner has executed them — and
`dotnet workload install maui-android` on a preview .NET 11 SDK is the step most likely to need adjusting, recorded
in `docs/deploy/ci.md` and in `docs/agent/tasks.md`.

**Consequences.** Nobody can mistake an alpha for a stable build, and a repeat run cannot overwrite an earlier
release. The cost is that the App is not covered by CI at all: its build is only proven by the release workflow, so a
compile break in `src/F1App.App` is found at release time rather than at push time.
---

## ADR-026 — One gate per commit: pull requests gate, `master` releases

**Status:** accepted

**Context.** The first version of the workflows filtered on `main`, `develop`, `feature/**` and `hotfix/**`. None of
`main` or `develop` exists in this repository — the default branch is `master` — so no pull request was ever gated and no
push to `master` ever ran CI. That went unnoticed because nothing had run yet (ADR-025). `release-alpha.yml` also never
ran the tests, so a push to `master` would have published an alpha from a commit that does not compile.

**Decision.** Two triggers, allocated so that **no commit is gated twice**:

* `ci.yml` → `pull_request: [master]`: build, tests, format, live checks compile. It publishes nothing, and it no longer
  runs on pushes, because there is nobody to block.
* `release-alpha.yml` → `push: [master]` (plus a `v*` tag and manual dispatch): a `test` job first, and `android`,
  `windows` and `ios` all `needs: [version, test]`. A red test on `master` therefore publishes nothing.

`concurrency` cancels a superseded pull-request run, so a PR's checks track its newest commit rather than queueing behind
old ones.

**Evidence.** `master` is `refs/remotes/origin/HEAD` (checked). Both files parse as YAML and the job graph was read back
from the parsed structure: `android`, `windows`, `ios` → `[version, test]`; `release` → `[version, android, windows]`,
which is transitively gated.

**Consequences.** Every merge to `master` produces an alpha prerelease and pays for two MAUI builds. That is the price of
"the newest APK is the tip of `master`"; the alternative — releasing from tags only — was the earlier design and is still
reachable by pushing a `v*` tag. Still unproven: no runner has executed either file, and the first `master` push is the
real test of `dotnet workload install maui-android` against a preview SDK.

---

## ADR-027 — No crash-reporting service: the trace stays on the device, the user files the report

**Status:** accepted, **partially superseded by ADR-028** — crash reporting now goes to Sentry when a build carries a
DSN. The local log, the scrubbed digest and the prefilled-issue path are unchanged and remain the only path when it does
not.

**Context.** The obvious way to capture stack traces from a phone is a crash-reporting SaaS. Each candidate was checked
against ADR-001 (public, keyless, anonymous) and each fails on the same clause — it needs an **account** and a project
credential shipped inside the app:

| Candidate | Why it is not a candidate |
| --- | --- |
| Visual Studio App Center | **Retired 2025-03-31**; Analytics/Diagnostics support ended 2026-06-30, so there is nothing left to point at |
| Sentry | Free tier needs a project and a **DSN** embedded in the client. A DSN is not an account takeover — Sentry says so itself — but it *is* a write credential that cannot be rotated without shipping a new build, and an open-source sideloaded app cannot keep even a write-only secret |
| Firebase Crashlytics | Needs a Google Cloud project, hence an account, plus `google-services.json` in the build |
| Bugsnag, Rollbar, Datadog RUM | Same shape: account, key, per-project ingestion endpoint |

Beyond the credential, every one of them means the app sends a user's machine paths, file names and session detail to a
third party by default. This is a personal build with no data-processing agreement, no retention policy and no way to
honour a deletion request.

**Decision.** The app has **no error-telemetry endpoint**. It keeps its own trace:

* `Diagnostics` already captured `AppDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException` into
  `logs/app.log` (ADR-012). What was missing was not capture but **extraction**, so `CrashDigest` (Telemetry) pulls the
  last `CRASH`/`UNOBSERVED` block out of the log, stops at the next entry, and **replaces the user's home directory with
  `%USERPROFILE%`** — the account name is the only part of a trace that identifies the person rather than the bug.
* `IssueReport` (Telemetry) builds a prefilled `github.com/aeleftheriadis/F1MauiApp/issues/new` URL with a title, a
  body, and the `bug` or `enhancement` label — labels that already exist in the tracker.
* `ReportIssuePage` shows the user the **exact** excerpt that would be attached, lets them turn it off, and opens that
  URL through `Launcher` — their browser, their GitHub account, no token in the app. If no browser can be opened, the
  body goes to the clipboard instead of being lost.

Both core types live in `F1App.Telemetry` rather than the app, so the extraction rule, the path scrubbing and the URL cap
are unit-testable without a device (16 tests).

**Evidence.** 265 tests pass, including: the digest is `null` for a log with no crash, so the screen says "no crash
recorded" instead of offering an empty box; `/Users/ada`, `/home/ada` and a Windows `D:\Users\ada` path all scrub; a
500-frame trace is capped with a visible marker and keeps its message; a 20 000-character body still produces a URL of
7 000 characters or fewer. `Uri.ToString()` returns the *unescaped* display form and breaks the query at the first `&`,
so `IssueReport` documents `AbsoluteUri` — that distinction is silent when wrong. The generated URL shape was checked
against GitHub itself: a request for the new-issue URL answers **302 to `/login?return_to=…`** with the whole query
(`title`, `body`, `labels`) preserved verbatim, so the route and the label parameter are right and only the account is
missing, which is the user's. The page builds for Windows in this repo; Android and iOS are only proven by
`release-alpha.yml`.

**Consequences.** No crash arrives unless a user decides to send it, so a bug nobody reports stays invisible and there
are **no aggregate crash statistics at all** — no crash-free rate, no "top exceptions", no breadcrumbs from sessions
that ended badly. That is the accepted cost of ADR-001, and it is why the app writes the log in the first place: a user
who *is* willing to report gets a complete trace in two taps. A crash that kills the process before the logger flushes is
still lost, because nothing buffers per frame.

---

## ADR-028 — Sentry is accepted as the crash reporter, opt-in per build by DSN

**Status:** accepted. **Supersedes the "no service" part of ADR-027**; the local log, the scrubbed digest and the
prefilled-issue path all remain and stay the default in any build without a DSN.

**Context.** ADR-027 refused every crash-reporting SaaS on the grounds that each needs an account and a credential in
the client. The owner pushed back with the fact that Sentry's free tier exists and has been used before — and on
re-reading, ADR-027 over-applied ADR-001. A Sentry **DSN** is not a secret: it is a public write key, Sentry documents a
visible DSN as not being a vulnerability, and it grants no read access. The genuine risk is quota abuse by whoever
extracts it, which inbound filters and a client-key rate limit address. That is a different risk class from "an API key
that reads data", which is what ADR-001 was written about.

**Decision.** Sentry is the error sink, with four constraints:

1. **Opt-in per build, not per repo.** `F1App.App.csproj` emits an `AssemblyMetadata` attribute only when `$(SentryDsn)`
   is non-empty. CI supplies it from the `SENTRY_DSN` secret; a local build has none and sends nothing. The DSN is never
   a constant in source, so it can be rotated without a code change.
2. **One place decides what a crash is.** `Diagnostics` already hooks `AppDomain.UnhandledException` and
   `TaskScheduler.UnobservedTaskException`; it now forwards those to `SentrySdk` *after* writing the file, then flushes
   for two seconds because an unhandled exception is usually the process's last act. The `Sentry` core package is used,
   not `Sentry.Maui`: a second set of platform hooks would make two definitions of "crash".
3. **Nothing identifying leaves.** `SendDefaultPii = false`, `ServerName` cleared, and every stack frame's `FileName`
   scrubbed through `CrashDigest.Scrub` in `SetBeforeSend` — the one client-side point where a frame can still be edited.
   No sessions (`AutoSessionTracking = false`), no transactions.
4. **A visible switch.** Settings shows a CRASH REPORTS toggle — only when the build can report at all — read at crash
   time, so turning it off takes effect without a restart.

**Evidence.** `Sentry` 7.1.0 restores and compiles for `net11.0-windows10.0.19041.0`; the app builds with 0 warnings.
The v7 API was read off the assembly rather than assumed: `SentryOptions.BeforeSend` **does not exist** (it is
`SetBeforeSend`) and `SentryEvent.SentryExceptionValues` **does not exist** (it is `SentryExceptions`) — both changed
from v5-era code that appears in most search results. The package's `Sentry.targets` injects `<Using Include="Sentry" />`,
which makes an explicit `using` an IDE0005 error, so its absence is deliberate. 269 tests pass, four of them pinning
`BuildMetadata`: a build with no property returns `null`, which is the mechanism that makes "sends nothing" true rather
than promised. Sentry's free Developer plan is one user and 5 000 errors/month with 30-day retention (checked at
sentry.io/pricing, 2026-11-28). The app also **builds for `net11.0-android`** with 0 errors, producing a debug-signed
APK, and that build reveals something worth knowing: on Android the core `Sentry` package pulls
`Sentry.Android.AssemblyReader`, `Sentry.Bindings.Android` and its own `res/drawable/sentry_*` UI assets — including a
user-feedback button we never show. Harmless, but it is weight in the APK and a native SDK initialising beside the
managed one.

**Not verified: no event has ever reached a Sentry project from this app** — no DSN has been provisioned yet, so the
forward path is covered by code review and by the `sentry on` line in the log, not by a received event. Nor has it been
shown that the `SetBeforeSend` scrub reaches **native** Android frames; scrubbing is proven for managed exceptions, which
is all that has ever been run.

**Consequences.** Crash data now exists where a bug report is not volunteered, which is the thing ADR-027 could not
offer — at the cost of a third-party processor receiving stack traces from a personal build, with the mitigations above
and no data-processing agreement. Reporting depends on the network, the quota and the project still existing; when any of
those fails the user experience is unchanged, because the file log and the GitHub-issue path do not go through Sentry. The
app also now carries a dependency whose SDK is initialised before anything else — a broken DSN is caught and degrades to
file logging, and `Diagnostics` never throws.

---

## ADR-029 — Drawing moves to `F1App.Visuals` so the surfaces can be tested and measured offscreen

**Status:** accepted — **and complete: all four surfaces are converted.** The lap chart came first; `TrackRenderer` (the
map, with a centreline cached against its outline instance) and `CompareRenderer` (which the Pit-wall focus chart now uses
too, with its empty message and footer as parameters) followed the same day. `SpeedTrace` moved from the Compare view model
into `F1App.Domain` for the same reason: `F1App.Visuals` cannot reference the app.

**Context.** Every SkiaSharp call site lived inside `src/F1App.App`, which is `OutputType=Exe` with only platform TFMs
(`net11.0-android;net11.0-ios;net11.0-windows…`). A `net11.0` test project cannot reference it, so no drawing could be
asserted and none could be benchmarked. The only alternative was Appium on a device for every visual change — expensive,
flaky, and blind to the thing that actually breaks (geometry, not window chrome).

**Decision.** A new `src/F1App.Visuals` (`net11.0`, `SkiaSharp` only, no MAUI) holds the drawing:

* `LapChartRenderer.Draw(SKCanvas, width, height, LapChartData, ChartPalette, bool drawText = true)` — the moved body,
  unchanged;
* `ChartPalette` — a plain `SKColor` record, because the app's palette is a MAUI `Color` record. The app maps theme →
  palette in `Theme/ChartPalettes.cs`, so a renderer never reads a theme;
* `LapChartCanvas` (app) keeps the `SKCanvasView`, feeds the renderer and maps the palette. It is now ~40 lines of wiring.

`drawText` exists for one reason: glyph rasterisation is the least portable part of Skia, so goldens are rendered with
text off and the text path is asserted separately (`LabelsChangeTheImageOnlyWhenTextIsDrawn`). A golden containing text
would pass on the machine that made it and fail on the Ubuntu runner for a reason that is not a regression.

**Evidence.** `tests/F1App.Visuals.Tests` (5 tests, ~90 ms, no device): an empty chart is exactly the background colour; a
chart with no laps is treated as empty; two drivers produce their two distinct palette colours; a chart matching its
committed golden is byte-identical (`goldens/lapchart-two-drivers.png`, 5.7 KB, geometry only); and a label change moves no
pixel with text off while it does with text on. The app builds for `net11.0-windows10.0.19041.0` **and** `net11.0-android`
with 0 warnings, and `dotnet format --verify-no-changes` is clean on the new library and its tests.

The render benchmarks produced the first numbers this project has ever had for a draw call, all on a 320×200 raster
surface: the **lap chart 2.37 ms and 9 KB** for 20 cars over 60 laps; **track map 408 µs and 3 KB** for a 400-point
centreline and twenty cars; **compare 1.85 ms and 1 KB** for two 400-sample traces. Measured, not guessed.

**Correction, same day:** these were first written as "about 15% of a 60 fps budget", which was wrong about the shape of
the problem. The lap chart and the compare plot are **static** surfaces — they redraw when a selection changes, so 2.37 ms
is paid once and never noticed. Only the track map and the pit-wall focus chart are invalidated from a timer, and the map
is the one that matters: **408 µs per frame**. Budgets are only a budget for the surfaces that animate.

`tests/F1App.Visuals.Tests` grew to 13 tests covering all three renders. Two fixtures had to be corrected against the real
pipeline rather than a plausible one: track points are stored in **unit space** (the loader maps raw GPS through
`TrackBounds.ToUnitSpace`), so a fixture in metres drew off-canvas.

**An optimisation, and what it was worth.** The lap chart allocated the series colours as an array, a dash effect and a
path per series on every draw. Caching the dash effects per series and moving the colours to a stack span took the
allocation from **9.05 KB to 7.19 KB and left the time unchanged** (2.38 ms, inside the error bar) — the remaining cost is
rasterisation, not allocation, so the change is worth taking and not worth celebrating. The goldens were **byte-identical
after it**, which is the useful part: a behaviour-preserving optimisation proved by an image comparison rather than by
reading the diff. Separately, `TrackMapPage` was allocating a twenty-entry marker array on every timer tick; the renderer
already took a span, so it now fills a reused buffer — that one is *not* measured, because it lives in the app where no
benchmark can reach it, and it is recorded as such.

**Consequences.** Three goldens now guard the drawn UI (`lapchart-two-drivers`, `track-two-markers`,
`compare-two-traces`), all geometry-only and all regenerated deliberately with `F1APP_APPROVE_GOLDENS=1` — a legitimately
changed drawing is a red test until someone inspects and approves the new image, which is the intended friction. The app
keeps only view wiring: the four pages lost their paints, fonts and path caches. What this still does not cover is
*interaction* — a golden proves the chart draws its data, not that a tap selects the right driver. That is the Appium lane,
which now runs on Appium's WinCore driver (no WinAppDriver, `AutomationName = "Wincore"`) and passes three flows; and it
found a real bug the day it first ran: `Report a problem` was reachable from the phone's More list but absent from the
hand-built desktop flyout, so on a desktop the page could not be opened at all.

The Android lane then did the same thing, twice, on the platform that actually ships: `HapticFeedback.Perform` threw a
`PermissionException` (`VIBRATE` undeclared) *before* the navigation and replay it was acknowledging, so the entire `More`
list was dead and a weekend tap answered "replay unavailable"; and the manifest declared `INTERNET` twice. Both are now
fixed, and `tests/F1App.UITests.Android` passes three flows in about nine seconds. **`VIBRATE` is not requested**: a
vibration is not worth a permission, so Android simply has none — the fix was to stop treating feedback as a precondition,
not to ask for the permission.
