# Plan and measured record

This file is the measured record of what exists and why. Completed sections remain as evidence; open gaps are marked
inside their own section instead of being silently removed. The code and tests are the source of truth.

**2026-12-26 reconciliation:** PR #57 added race-only Jolpica fallback for restricted OpenF1 classification;
PR #58 added the venue map. Historical sections below record the state at measurement, not a second implementation
queue. See [current tasks](agent/tasks.md#remaining-work-review--2026-12-26) for cross-platform limits.

**Previous closeout: 2026-12-25** — remaining sweep implementation (Race Detail position changes, Archive normalised
points, Paddock season profile, Android session reminders, What-if calculator, Track stale guards, Windows UI
interaction tests, loading-feedback regression) merged in PR #52 (`0a9b403`); post-merge follow-up waves added
rank/selector/status-refresh hardening, deterministic future-row and SQLite runner fixes, a 15/15 benchmark rerun,
the honest User-Agent fix that resolved direct Jolpica 403s, populated Android verification, and unused-font
cleanup in PR #55 (`3df3166`). An isolated Debug `F1APP_DATA_DIR` lane enabled Windows Appium **7/7** and Windows
Ailoha captures for Position changes, NORMALISED, Paddock profile, What-if complete-season unavailable and Settings
reminders unsupported; Android loading/navigation acceptance also ran (Android suite **7/7**). Native speech,
OS-disabled notification branch, live timing, iOS, physical phone and owner decisions remain open; see `TODOs.md` and
`docs/agent/findings.md`.

## 1. Historical session picker (highest value) — DONE 2026-11-21

The Season hub year picker now spans every season OpenF1 publishes (2023 → next year), and tapping a round
card switches the replay to that round's race via `SessionRunner.SwitchToAsync` (the same path Results uses,
`From = race start + 10 min`). Rounds without published telemetry report so instead of switching. No new
data source, no new screen.

## 2. Archive tab — implemented; Windows and Android populated states observed 2026-12-25

The Archive screen exists: every WC race since 1950 (search, decade filter) plus the all-time win record
book for drivers and constructors, all from one `race_vault` SQLite table synced with one Jolpica request
per season (ADR-013; measured: 1,147 races, 76 seasons, records match the published numbers).

Prototype items and their disposition:

* **Worm chart: implemented.** Race Detail carries an explicit on-demand **Position
  changes** section using the OpenF1 full position series for 2023+ races, with unavailable states and no invented
  samples. See `specs/ready-archive-worm-chart.md`.
* **Stint matrix: Strategy only (decided 2026-12-25).** Strategy remains the single home for stint strips;
  no duplicate Archive matrix is added. See `specs/draft-archive-stint-matrix.md`.
* **Normalised points toggle: implemented.** Archive's record book offers OFFICIAL /
  NORMALISED scoring from cached Grand Prix classifications (25-18-15-12-10-8-6-4-2-1, no fastest-lap point,
  sprints excluded and stated); switching reads only the loaded snapshot. See `specs/ready-normalised-points-toggle.md`.
* **Stop if:** Jolpica's pagination for full results proves to cost more than a handful of requests per
  season above the winner level.

## 3. Paddock depth

The roster and portrait dossiers include teammate comparison and a cached season profile.

* **Head-to-head: DONE 2026-11-21.** The Paddock dossier now carries "vs teammate: races 16-4, average +1.7
  places, qualifying 15-5 over 20 races". Jolpica's season classifications (5 paged requests per season,
  cached in `season_results` for a day) are compared only between the two cars of one constructor, and only
  in races where both were classified - a retirement is excluded rather than counted as a defeat.
* **Season profile: populated on Windows and Android 2026-12-25.** Instead of a radar, the Paddock dossier shows a
  compact text/numeric **Season profile** built only from cached Grand Prix classifications: classified finishes,
  top-10 points-finish rate and mean(Position − Grid). Coverage is counted from cached rows, missing grid data
  omits an axis and fewer than three axes shows an unavailable note; "overtaking" is not in the data and is not
  invented. See `specs/ready-paddock-season-radar.md`.
* **PU components and penalty points:** no verified open dataset. No placeholder panel.

## 4. Circuit encyclopedia — venue map added in PR #58

Circuit Record opens a Mapsui map only for published coordinates. The pin identifies a venue, not the Track
replay outline. See the [map spec](../specs/ready-circuit-location-map.md) for remaining acceptance scenarios.

* Corner names and DRS zones are not in any open feed. Available open data: geometry (already used), measured lap
  length, race date, winner history (already used).
* **Aerial photograph: DONE, with a measured limit.** The Track screen shows a Commons aerial above the map, and
  only when the file's own title names the venue. That is 12 of the 2026 calendar's 26 circuits: Commons returns
  hand-drawn layouts for several venues (they rank *first* for Montréal), and for Las Vegas it returns a
  photograph of Speed Vegas Motorsports Park, a different circuit in the same city. Numbers in
  `docs/agent/findings.md`; the rule is pinned by `WikimediaImageClientTests`.
* The OpenF1 payload's own `circuit_image` already gives every circuit a track icon, so the photograph is
  decoration rather than information — which is why half the calendar having none is acceptable.
* **Stop if:** corner-level metadata is expected. It would have to be hand-curated, which is a licensing and
  maintenance question before it is a coding one. A curated slug→Commons-category map would also fix the wrong
  venue, and is the same kind of maintenance.

## 5. Weekend tools

* **Session notifications: Android delivery and restore verified; OS-disabled and speech checks open.** Settings offers an opt-in for
  15-minute local reminders from the loaded published timetable; Android schedules via `AlarmManager` with
  permission/restore handling, while Windows desktop notifications are explicitly unsupported in this unpackaged
  build. See `specs/ready-session-notifications.md`.
* **What-if championship calculator: populated on Android with a shifted clock; completed-season state on Windows.** Standings opens a transient Simulated
  **What if?** page for remaining cached Grand Prix rounds with numeric positions, blank = unassigned, reset and no
  provider request or write-back. See `specs/ready-what-if-championship-calculator.md`.
* **"On this day": DONE 2026-11-22.** The Archive list carries a header line such as "ON THIS DAY · 1988 Italian
  Grand Prix — Ayrton Senna", computed from the vault (no request) and hidden on a day with no race. It shows the
  most recent anniversary only; the rest of the matches are in the list below it.

## 6. Live timing (blocked)

Still blocked by ADR-009: the transport works, the payload is unverified. The first live session produces
`live-frames.jsonl`; a parser written against that fixture is the next step, and nothing before it.

## 7. Known gaps that are not features

* **Android cannot be built here** — historical note only; Android 16 Release/Debug builds and the emulator UI
  suite now pass on this host (`org.f1telemetry.companion`, embedded assemblies for Debug installs).
* **No visual verification.** — historical note only; Windows and Android Ailoha/emulator visual evidence now exists
  for the main screens and several new features, with the remaining Windows/device gaps recorded in `TODOs.md`.
* **iOS build and runtime unverified here.** This Windows host has neither macOS nor Xcode.
* **Calendar counts disagree** (OpenF1 25 vs Jolpica 23 for 2026) — reconciled in the UI, not in the sources.
* **`Resources/Fonts/OpenSans-*.ttf` removed 2026-12-25** — unused since the switch to system fonts; the two
  files were deleted with owner approval and `OFL.txt` (Barlow licence) remains.
* **App identity — Android fixed 2026-12-20.** The Android manifest no longer hardcodes the template package or version;
  Android builds use `<ApplicationId>org.f1telemetry.companion</ApplicationId>` and the workflow version code. Existing
  `com.companyname.f1mauiapp` installs must be uninstalled once; future builds use the stable signing keystore. The
  Windows unpackaged data folder still follows the template display name and needs a separate fix.

### 7.1 Dependency refresh — closed 2026-12-19

- [x] Inventory direct pins, review selected transitives and advisories, and propose upgrades for NuGet and both
  Worker npm projects. See the [2026-12-12 baseline](research/2026-12-12-dependency-refresh.md).
- [x] Apply and verify Jolpica's Wrangler 4.173.1 manifest and lock with Node 24 (17/17 tests; scripts disabled during
  locked install). Blacktop remains on its current lock pending the test-command fix and lifecycle approval review.
- [x] Update to the latest compatible stable releases in `Directory.Packages.props` and the Worker manifests, in
  small batches. Keep related packages aligned (especially SkiaSharp and its MAUI views); document any required
  prerelease or held version with its reason. Review major-version breaking changes separately. Do not silently
  upgrade the .NET SDK, MAUI workloads or app target frameworks as part of the package refresh. (2026-12-19: applied
  Microsoft.Data.Sqlite 11.0.1, Logging.Debug 11.0.1, Http.Resilience 11.1.0, SkiaSharp/Views 4.159.0, Maui.Controls
  11.0.20, Test.Sdk 18.13.0, xunit.runner.visualstudio 4.0.2; Appium 9.0.0 and BDN preview.1 stay held.)
- [x] Regenerate and review per-host lockfiles, verify locked restores and audit every restored transitive graph.
  Run test suites, format checks, Windows and Android Release builds, iOS compile on macOS, and both Worker suites.
  The [Android Release baseline](research/2026-12-12-windows-android-ailoha-review.md#crossgen2-restored-with-sdk-ownership)
  now passes with SDK-managed Crossgen2. Record unavailable checks; do not treat an unverified platform as passed.
  (2026-12-19: lockfiles refreshed; Windows/Android Debug builds 0/0; 405 telemetry + 13 visual tests pass; iOS/macOS
  compile and Worker suites unavailable on this Windows host — recorded, not passed. Native SQLite CVE repair is
  tracked separately in `tasks.md`.)

---

# Requested additions and outcomes

## A. Native look and feel — implemented; human feel checks remain

**Request.** The current screens read as a custom HUD, not as iOS/Android apps. The dark pit-wall styling was
translated literally; native conventions were not.

**Done**

1. **Navigation is platform-native.** Phones get a `TabBar` with five thumb-reachable destinations (Season,
   Pit wall, Archive, Paddock, More); the other nine screens are pushed routes from a More list that is built
   from `AppShell.Secondary`, so no second list to keep in step. Desktop keeps the flyout. `ServicesRouteFactory`
   makes routed pages come from the container (the default `Activator` path needs a parameterless constructor).
   `F1APP_PHONE=1` forces the phone shell on a desktop build, because an unexercised branch is an unverified one:
   the smoke walk now covers 13 destinations on desktop and 23 on phone (5 tabs + 9 pushes + returns), both clean.
2. **`Surfaces.Row`** replaces cards in list rows: full width, no radius, no shadow, hairline separator, 44 pt
   minimum. Applied to the three primary lists (Season rounds, Archive races/records, Facts champions). Cards are
   kept where content is genuinely a group — hero cards and the pit wall.

3. **`Surfaces.StatusBar`** — one status row, spinner bound to the view model's `IsBusy` plus the sentence.
   Applied to Archive, Facts, News, Season, Results, Strategy, Track, Weekend and Paddock. Compare and the
   Pit wall keep their own (both compute synchronously, so there is nothing to spin).
4. **`RefreshView`** — pull-to-refresh on Archive, Facts, News and Season, bound so the spinner *is* `IsBusy`
   and the pull runs the same load path as the toolbar item. Results, Strategy, Track and Paddock have no
   pull-to-refresh yet (Results reloads from its picker, the others load once per selection).
5. **Haptics** on the two actions that matter: switching the replayed session, and opening a More row. Desktop
   and emulators ignore it.

**Still to do**

6. **Verify on a device.** Every claim above is "constructs and walks", not "looks native". That gap is the
   remaining blocker, and no build log can close it.

## Responsive layout (ADR-017) — DONE 2026-11-22

`Responsive.Panes` gives a two-pane arrangement on a wide window and a stacked column on a phone, applied to
Paddock, Track, Season and Archive; the shell and the pages share one `IsPhone` switch. The arrangement also
follows the **live** width: a `WidthSwitch` per page rebuilds only when the width crosses the 900 pt breakpoint,
verified by the stress run resizing 1500 -> 700 -> 1500 pt with a walk after each crossing.

## Screenshots close most of this gap on desktop

`F1APP_SMOKE=1 F1APP_SHOTS=1` now saves a PNG of every screen to the app cache (`shots/`) as the walk visits it,
so the desktop UI can be looked at on a machine nobody can touch. Eight defects were found and fixed in the first
pass: the wide layout never applied (`WidthSwitch` compared against the first observed width instead of the one
that was built), the Settings theme picker clipped its text (a forced height on WinUI), dates rendered in two
cultures on one screen (`Kup 08 Map` next to `Sun 29 Nov`), the Season hero stretched down an empty column, the
Paddock opened with an empty dossier while its duel lines already named a driver, the 93 px headshot was
fill-cropped to a chin, the race-control strip showed four identical `CLEAR` lines because *CLEAR is itself a
flag value*, and the decade picker was squeezed to its text width.

## Credits and licences shipped in the app

- **Barlow Semi Condensed** — SIL Open Font License 1.1, Copyright 2017 The Barlow Project Authors. Files and
  `OFL.txt` live in `src/F1App.App/Resources/Fonts/`. It is the open substitute for F1's own display face.
- **Formula 1 media** — driver cutouts, team cars, team logos and circuit cards, hotlinked from
  `media.formula1.com` and credited on screen, never stored or redistributed (ADR-019).
- **Wikimedia Commons** — freely licensed portraits, used where F1 media has none, with author and licence
  printed beside the picture.
- **OpenF1** images — track icons and flags shipped in its payloads, credited the same way.

## Real clicks, not just navigation

`F1APP_CLICK=1` sends a **real mouse click** at a pit-wall tab's screen position (`SetCursorPos` +
`mouse_event` on the control's transformed bounds, then `ClientToScreen`). This exists because the reported
NEWS crash did not exist on the synthetic path: calling the handler directly was fine, a pointer click killed
the app in ~5 s. The cause was a hidden `CollectionView` being repopulated, which is now recorded in
`docs/agent/findings.md`.

## Visual checks queued (cannot be answered by a build log)

Pruned 2026-11-28. The Android emulator run answered four of the eight originally listed, so they came off
rather than sitting there implying work that is done:

- ~~Bottom tab bar never drawn~~ — **answered**: five tabs with icons, light theme.
- ~~Icons on device~~ — **answered**: drawn and legible at tab size.
- ~~Light theme overall~~ — **answered**: the app ran in Light; white cards, dark text and red accents read correctly.
- ~~`Surfaces.Row` vs `Card`~~ — **answered**: the More list reads as a list, not a cramped table.
- ~~Paddock placeholder~~ — stale since the dossier landed.

Still open, and both are measurements rather than opinions:

- ~~Archive scroll~~ — **measured 2026-11-28** (emulator, hardware GPU): 24.08% janky on 740+ rows against 9.52% on
  a 23-row screen, p50 34 ms. Real but not damning; incremental loading is not proven necessary, and the 9.5%
  floor suggests the row template deserves a look first. Numbers and caveats in `docs/agent/findings.md`.
- **Status bar and pull-to-refresh.** The spinner is bound to `IsBusy` on nine screens and refresh is wired on
  four; whether it appears at the right moments (and does not flash) is a feel question.

~~One known defect, unjudged: icon colour does not follow the theme~~ — **judged and fixed 2026-11-28.** The
baked stroke was `#94A3B8`: **7.07:1 on the dark canvas, 2.37:1 on the light one**, i.e. below the 3:1 that WCAG
1.4.11 asks of a graphical object. A per-theme pair would need thirteen more assets and a swap on
`Themes.Changed`; a single mid-grey covers both, because 3:1 against `#15151E` and against `#F4F6F9` overlap in one
narrow band. `#6B7280` sits in it at **3.75:1 and 4.47:1**. Every icon is now that shade in both themes — a
deliberate flattening, recorded here so nobody "restores" the old tint.

## B. Complete archive: every season, every race — CORE DONE 2026-11-21

**Request.** All seasons from 1950, with all races and their details.

* **Done:** the Archive screen holds every season's races since 1950, each with winner, constructor, circuit,
  country, date, laps and winning time, searchable and decade-filtered; the all-time record book is computed
  from it. One row per race (the P1 result), one request per season (ADR-013).
* **Seasons and races:** the Season hub's year picker now also spans 2023 → next year (every season OpenF1
  publishes). A 1950→ calendar browser is the Archive's job now, and it is done.
* **Race details: DONE 2026-11-22 as on-demand, not a bulk sync.** Tapping a race in the Archive opens it in
  full - classification (position, driver, team, laps, status, points), qualifying (Q1/Q2/Q3) and pit stops
  (lap, stop number, stationary time) - from three Jolpica requests, cached in SQLite so a second open costs
  nothing. The bulk alternative (77 seasons x 24 races x 3 endpoints) stays rejected: it is ~5 500 requests for
  data almost nobody opens, and every race is reachable on demand instead.
* **Correction 2026-12-26:** the bundled F1DB detail now covers classification, qualifying and stops for
  seeded races. Lap charts are implemented on demand via paged Jolpica reads (§K); they are not a single request.
* **What "all details" cannot mean:** lap-by-lap telemetry (`car_data`, `location`) exists only from 2023 (OpenF1).
  For 1950–2022 the archive can show classification, grid, points, fastest lap and pit stops — not telemetry.
  Any screen implying otherwise would be fabricating.
* **Calendar reconciliation:** the two additional OpenF1 dates (2026-04-12 and 2026-04-19) were cancelled,
  not omissions from Jolpica's calendar.

## C. Dedicated Facts section — RECORD BOOK DONE 2026-11-21

**Request.** A separate section for F1 facts, not a single champions list.

Facts carries the champions wall. Archive has driver and constructor wins, poles, podiums, fastest laps,
normalised scoring and “On this day”. Circuit Record already lists winners for a selected venue.

**Product proposals, not approved implementation tasks:** starts, cross-venue leaderboards, season records
(points margins, wins and rookie seasons), milestones and streaks. Define eligibility, ties and minimum cache
coverage before adding another table. The §T.3 Facts label candidate also awaits a navigation decision.

## D. Replay: no hardcoded fallback

**Decided 2026-12-25.** `SessionRunner` no longer falls back to a hardcoded Bahrain 2024 window. When nothing
resolves, the replay does not start and the dependent screens report "no finished session available to replay".
The replay-only screens (Timing and Compare; Pit wall also carries News/Media) are kept with their explicit
unavailable states rather than removed from navigation; no empty/simulated replay screens and no deletion. See
`docs/agent/tasks.md` (Plan D) and `TODOs.md`.

---

# OpenF1 endpoint inventory — historical 2026-11-22 baseline; see §K for outcomes

Source: <https://openf1.org/docs/> (read 2026-11-22). Probes below were made against the live API with the
2026 Las Vegas meeting (`meeting_key` 1300; race session 11420, qualifying 11416) - keyless, no account.

## Used today

`car_data` · `drivers` · `intervals` · `laps` · `location` · `pit` · `position` · `race_control` ·
`sessions` · `session_result` · `starting_grid` · `overtakes` · `championship_drivers` ·
`stints` · `weather` · `meetings` (icons, flags, circuit type).

## Documented but unused, with what each would buy

| Endpoint | Measured (session 11420) | What it would enable | Cost / risk |
| --- | --- | --- | --- |
| ~~`weather`~~ **done 2026-11-22** | **148 rows** (air/track temp, humidity, pressure, rainfall, wind) | The Pit wall header now shows "air 27.8 °C · track 52.5 °C · 58% humidity · wind 2.4 m/s · dry" from the session's latest sample | One request per session; the latest sample is what a screen shows, so the history is fetched and discarded. Extending it to Timing is still open |
| ~~`race_control`~~ **done 2026-11-22** | **110 rows** (SessionStatus, CarEvent, Flag, SafetyCar, DRS; message, lap, scope, sector) | The Pit wall shows the four most recent messages above the table ("lap 61 · SafetyCar · SAFETY CAR DEPLOYED"), verbatim and trimmed | One request per session. `SessionContextService` now prioritises meaningful flags (not CLEAR) on Timing and Pit wall |
| ~~`session_result`~~ **done 2026-11-22** | **22 rows** (position, duration, gap, laps, **points**, dnf/dns/dsq) | Results now carries an OFFICIAL column: points and DNF/DNS/DSQ from the FIA classification, joined to the derived table by driver number | Additive, not a replacement - the derived table keeps sectors, tyres and pits. Published a few minutes after the session, so the column is empty until then and the status line says so |
| ~~`overtakes`~~ **done 2026-11-22** | **361 rows** (overtaker, overtaken, position, date) | The Results OFFICIAL column ends with "4 made, 2 lost" per driver | Counted as overtakes, never "on-track passes": the provider mixes in pit-stop and penalty position changes, and warns the list may be incomplete |
| ~~`starting_grid`~~ **done 2026-11-22** | **empty for the race (11420), 20 rows for qualifying (11416)** | Results appends "places +2" to the OFFICIAL column: grid vs finish, only where both are known | **Keyed by the qualifying session, not the race** - the Results screen resolves the sibling qualifying slot from the weekend schedule before asking. A race weekend with no qualifying session gets no delta at all |
| ~~`championship_drivers`~~ **done 2026-11-22** | **25 rows** (position/points start → current) | The Paddock dossier shows "title P3 · 410 pts · +18 this race · 2 places gained" | Beta; race sessions only, so other sessions leave the line empty. Verified to reconcile with Jolpica (0 mismatches on 22 drivers when compared like-for-like) |
| `championship_teams` (beta) | **11 rows** | Same for constructors | Same as above; **verified**: 10 of 11 teams matched Jolpica exactly (the 11th, "Racing Bulls", needs a name map) |
| `team_radio` | **21 rows** (recording_url per driver) | Radio clips on Pit wall | Recordings are hosted on `livetiming.formula1.com` - the same host as the SignalR hub ADR-009 keeps off, so the licensing question is the same and it is **not** an open asset |
| `meetings` | **27 rows for 2026** (`circuit_image`, `country_flag`, `circuit_type`, `gmt_offset`, `is_cancelled`) | Already used for icons and flags; still unused: `is_cancelled` (a cancelled round should not read as "upcoming") and `gmt_offset` | Free - one request per season |

## Cross-cutting capabilities the docs describe and this app does not use

- **Attribute filtering with operators.** Any field can be filtered, e.g. `speed>=315`, `position<=3`,
  `stop_duration<2.3`. Today every call fetches whole sets and filters in memory; pushing the predicate to the
  provider would cut payloads substantially on `car_data`, `laps` and `position`.
- **Time-range filtering on any endpoint.** `date>=...&date<...` on sessions and laps would make "all sessions
  in September 2023" one request.
- **CSV output** (`csv=true`). Not wanted in this app - JSON with source-generated serializers is the contract -
  but worth recording so nobody adds a CSV parser later thinking it is required.
- **Real-time data requires a paid subscription** (the docs say so plainly). That closes the last hope of a
  keyless live feed and agrees with ADR-009: nothing in this app may depend on live timing.
- **`latest` as a magic key** (`session_key=latest`, `meeting_key=latest`) exists. The app resolves "current"
  from its own clock and cache instead, which is testable; switching to `latest` would make the same call
  behave differently on different days.

## Verification of the claims in this table (2026-11-22)

The first pass compared OpenF1's `points_current` with Jolpica's standings and found 11 of 22 drivers differing -
which looked like two sources disagreeing about the championship. That comparison was wrong: `points_start` is
the table *before* the race, `points_current` includes it, and Jolpica's snapshot did not yet have that race.
Comparing like-for-like, all 22 shared drivers matched to the point, and 10 of 11 constructors matched (the
eleventh only because "Racing Bulls" needs a name map). So the beta endpoints are internally consistent with the
standings the app already shows, and the delta between the two fields is the in-race swing itself.

## If this list is worked through, the order that pays first

1. ~~`session_result` on Results~~ - **done 2026-11-22** as an added column (points + classified status) rather
   than a replacement; fully replacing the derived table is still open and would lose sectors/tyres/pits.
2. ~~`race_control` on Pit wall and Timing~~ - **done on the Pit wall** 2026-11-22; the Timing tower does not show
   it yet, and the strip does not yet prioritise flags over car events.
3. ~~`weather` on Timing~~ - **done 2026-11-28.** The Pit wall line and the Timing tower's now come from one
   `SessionContextService`, so a yellow flag reads the same on both; two requests per session, refreshed only when
   the replay is switched.
4. ~~`starting_grid` (+ `session_result`) for gained/lost places~~ - **done 2026-11-22**, keyed off the sibling
   qualifying session as measured.
5. ~~`overtakes` for a Facts record~~ - **done 2026-11-22** on Results; then `championship_*`, which **is** usable: the start snapshot matches Jolpica
   exactly, so a delta (points_current - points_start) is a real in-race swing and not a competing truth.
6. `team_radio` - last, and only if the licensing question is answered; it is F1-hosted audio, not open data.

## E. Dossiers: drivers, teams, cars, pit stops, regulations — field decisions and implementation record

**Request (2026-11-28).** More stats and detail about drivers and teams; fastest pit stops; details of each car;
how the cars changed through a season; the FIA regulations. Images only where the licence allows. Research and
UI/UX are part of the work, not a preface to it. **It starts on its own branch, after research** — nothing here is
begun, and this section exists so the research happens before the code.

### What is open data, what needs research, and what is probably impossible

Measured 2026-11-28 against the two providers the app already uses. Nothing below is planned on an unverified
source: a field whose source is not confirmed does not get a screen slot.

| Ask | Source | Verdict |
| --- | --- | --- |
| Driver career numbers: starts, wins, points, titles, per-season line | Jolpica `results` + `driverStandings` (both in use) | **Computable** from a paced pass over the seasons the vault already syncs. |
| Poles, podiums, fastest laps | Jolpica `qualifying` + `results` per season | **Computable, not yet verified**: ~77 seasons × 1–2 requests ≈ 150, paced at 8/min ≈ 20 min, resumable, cached like the vault. Jolpica returned **502 to every path** on 2026-11-28, so the exact payload was not confirmed — that is the first thing to do when it is back. |
| Team history: constructors' titles, wins, eras | Jolpica standings + the vault's winner/constructor columns | **Computable**, with one trap: the API has no name lineage (Toro Rosso → AlphaTauri → RB, Jordan → Force India → Racing Point → Aston Martin). Without a curated alias table the counts are silently split across names and therefore wrong. The table is data to maintain, not code. |
| Fastest pit stops | Jolpica `pitstops` (has `duration`; already consumed by the race-detail screen) and, 2023+, OpenF1 `pit` (`pit_duration`) | **Available now.** Per race, the fastest stop is a min over rows already fetched. A season leaderboard is one request per race; note that pre-2011 stop durations are largely absent, so any all-time figure must say "since 2011" or show nothing. |
| Car details: chassis, engine, gearbox, designer, weight | **neither API has any of it** | **Research required, may not exist in licit form — and if it does not, the car screen is not built.** Candidates to test: Wikidata items per car (CC0, machine-readable) and Wikipedia infoboxes (CC BY-SA, but scraping an infobox is a brittle non-API). F1.com car pages are all rights reserved — link out only. Expect gaps: the plan is a car section that shows the fields a source backs and says so when the list is short. |
| Mid-season changes and upgrades | **no open source** | **Almost certainly impossible, and therefore no screen.** Press releases are copyrighted and secondary summaries are unreliable; a timeline assembled from memory would be invented data. If the research pass finds no citable feed, this ask ends there — no screen, and the research document says why. |
| FIA regulations | fia.com document library: PDFs, no key, no account | **Free to read, not free to copy.** Titles, dates and links are fine; a short quoted excerpt with attribution at most. Reproducing rule text, or screenshots of it, is out. |

### Images, and what each licence actually permits

Four classes, and only three of them can be shown:

1. **Formula 1 media**, from OpenF1 payloads (`headshot_url`, `circuit_image`, `country_flag`): hotlinked, credited
   on screen, never copied, cropped or stored (ADR-010, in use since 2026-11-22).
2. **Wikimedia Commons** (CC BY / CC BY-SA): author and licence on screen, memory only (ADR-019). Verified
   2026-11-28: thumbnails now come from `thumb.wikimedia.org`, which answers 403 to an agentless request, so the
   image must be fetched by the app and rendered from memory, never bound as a bare URL.
3. **Wikidata images**: the same Commons files, so the same rule — resolve to the Commons file and show its author.
4. **FIA and team press material**: **no reuse.** Not a logo, not a regulation page screenshot. Link out.

### UI/UX (designed later, on that branch)

The shape follows what exists rather than a new vocabulary: `Surfaces.Row` for factual lines, `HeroCard` for the
subject, `DriverRow` for lists, the credited-image block for artwork, ADR-017's two arrangements for desktop and
phone, and the palette tokens for colour. The screens this asks for:

- **Driver page** — the Paddock dossier grown up: career table, per-season line, team history, and the records it
  holds, all computed from the vault.
- **Team page** — from the constructor card: titles, wins, seasons, driver line, and a car section that lists only
  the specifications a verified source states.
- **Pit-stop leaderboard** — fastest stop per race (already computed on Results), plus a season and archive board,
  always labelled with the era limitation.
- **Regulations reading list** — titles, dates, links out; no reproduction. It exists only if the fia.com document
  library serves those links without a key, which the research pass checks.

**A screen is only built when research found data for it (decision 2026-11-28).** No data, no screen — not a screen
that explains its own emptiness. So the car section appears only if the research pass verifies car specifications
against a citable source; the mid-season-changes screen does not appear at all unless a citable feed exists, and
that is the expected outcome. Inside a screen that *does* exist, a missing field is simply not drawn; it is never
filled with a plausible-looking guess.

### Status 2026-11-29: the research pass is done, and two of the four screens are settled

`docs/research/2026-11-29-dossier-fields.md` answers the three open rows with real requests, and the answers are not the
ones this section hoped for:

- **Car specifications: no screen.** Wikidata has 573 car items; an engine is recorded for **30** of them and a weight
  for **7** (1.2 %), a gearbox for none — the property does not exist. Wikipedia's infobox has the whole set for the
  RB20, but it is HTML rendered from a template, unversioned and unvalidated, and §E's own rule says a field with no
  citable machine-readable source is not built. A car section showing an engine for a tenth of the grid and nothing
  else would be a screen that explains its own emptiness.
- **Mid-season changes: no screen**, unchanged: no citable feed exists, and inventing a timeline is out.
- **Regulations reading list: BUILT 2026-11-29.** `fia.com/regulation/category/110` answers 200 server-rendered with 88
  PDF links per fetch, and the shipped reader turns them into **221 documents covering 2018–2027** — season groups, then
  the FIA's own title, section, issue and date per row, each opening the PDF at fia.com. No licence was located
  (`legal-notice` is a 404), so titles, dates and links only, which is what §E permits; the screen says so in its own
  intro. Verified on the device (`docs/deploy/phone-pass/109-regulations.jpg`). The parser is regex-anchored on the PDF
  href plus the row's own text, and a page whose shape changes reports "the regulations page changed shape" rather than
  showing an empty list.
- **Pit-stop board: built 2026-11-29.** A season's quickest stops, from the endpoint the race screen already reads, with
  the era stated on screen. The 2011 boundary is an *absence*, not missing durations: `/2010/1/pitstops.json` answers
  200 with zero stops. One request per race (43 stops of 2024 Bahrain arrive in one page at `limit=100`), so a season is
  ~23 paced reads, kept for a day. Verified on the device against 2026: 901 timed stops over 23 races, the Dutch
  Grand Prix's 12.1 s first (a short pit lane) and Azerbaijan's five 15.1 s stops on lap 36 (a safety-car scramble).
  What it shows is the **whole pit-lane stop**, because that is what Jolpica publishes — about 24 s, not the ~2.4 s
  stationary time F1's graphics show — and the screen says so once rather than on every row.

### Order, when this starts on its own branch

1. **Research pass first**, as a background agent per the `research` skill, writing
   `docs/research/2026-11-28-dossiers.md`: one row per field with source URL, licence, a real sample request, and a
   verified/unverified flag. No field gets built from an unverified row.
2. **Vault pass** for poles, podiums, fastest laps and the constructor alias table — blocked until Jolpica answers.
3. **Pit-stop boards** from data the app already fetches: no new source, no new licence.
4. **Car and team pages last**, because they are the ones most likely to have no licit source at all.

Skills to use on that branch: `research` (the pass above), `brainstorming` → `writing-plans` (spec before code),
`plan-ui-change` (decomposing the new screens), `ui-ux-pro-max` (visual decisions), `code-testing` (parsers and
queries), and `dotnet-breaking-changes` if the domain records for drivers and teams have to be split.

**Stop if:** the dataset behind a screen has no citable open source — then that screen is dropped, not stubbed.
No curated-from-memory facts, no scraped infoboxes, no regulation text, and no placeholder screens for data that
does not exist. The research document is what records the drop, so the decision is visible later rather than
looking like something nobody got round to.

## F. When OpenF1 is unavailable: what Jolpica can and cannot replace — MEASURED 2026-11-28

The two providers do not overlap by accident: Jolpica is a *results* archive, OpenF1 is a *telemetry and session*
feed. Measured during the Qatar weekend, when OpenF1 answered `401` to every call ("Live F1 session in progress …
restricted to authenticated users until the session ends … buy.stripe.com") and Jolpica answered `200` for the same
race in the same minute.

| What a screen needs | OpenF1 | Jolpica | Verdict |
| --- | --- | --- | --- |
| Season calendar, rounds, circuit names, race dates | `sessions`, `meetings` | `/{season}.json` | **Already Jolpica.** Verified by screenshot during the outage: Season rendered 23 rounds and the next-race card. |
| Race classification (positions, points, status, fastest lap) | `session_result` | `/{season}/{round}/results.json` | **Jolpica**, and the screen for it already exists: Archive → race → CLASSIFICATION. |
| Qualifying | — | `/{season}/{round}/qualifying.json` | **Jolpica** (Archive → race → QUALIFYING). |
| Grid, pit stops | `starting_grid`, `pit` | `results.grid`, `/{season}/{round}/pitstops.json` | **Jolpica**, already shown on the same screen. |
| Lap-by-lap times, fastest lap | `laps` | `/{season}/{round}/laps.json`, `results.FastestLap` | **Jolpica**, heavier payloads. |
| Standings, champions, records | `championship_drivers` | `/driverStandings`, `/constructorStandings` | **Jolpica.** |
| GPS track geometry (the Track map) | `location`, `car_data` | — | **OpenF1 only.** Without it there is no circuit drawn, and nothing to substitute: an outline is not a classification. |
| Car telemetry: speed, rpm, gear, DRS, throttle, brake | `car_data` | — | **OpenF1 only.** |
| Live positions and intervals (the Timing tower) | `position`, `intervals` | — | **OpenF1 only.** |
| Tyre stints and compounds | `stints` | — | **OpenF1 only** (pit stops give stop counts, not compounds). |
| Weather, race-control messages, overtake counts | `weather`, `race_control`, `overtakes` | — | **OpenF1 only.** |
| Driver portraits, circuit artwork | `drivers`, `meetings` payload URLs | names only, no images | **Partial:** Jolpica gives the names, Commons gives the portrait, F1's artwork does not exist there. |

**So "the other API has the same info" is true for the results half of the app and false for the telemetry half.**
What was missing was not a data source but a signpost: the screens that only OpenF1 can fill said "unavailable",
with no hint that the same race's classification, qualifying and pit stops were one tap away on Archive. They now
say so (`OpenF1Access`, pinned by `OpenF1AccessTests`), and only the `401` case claims it — a `503` is still an
outage and reads as one.

**Decided and built 2026-12-25:** making Results itself fall back to a Jolpica race classification. When OpenF1 returns `401` for a Race session, Results maps the weekend back to the date-verified selected `(season, round)` and fetches only `/{season}/{round}/results.json` (no qualifying or pit-stop requests). It shows position, driver code, constructor, points, status and places; columns OpenF1 alone fills (best lap, sectors, gap, tyre, pit count) render as `—`, and the status line names `Jolpica classification · OpenF1 restricted`. Practice and qualifying sessions stay on the OpenF1-only signpost; Archive → race detail remains the full classification/qualifying/pit-stop screen. On 2026-12-30 the Debug-only HTTP fixture exercised the Race fallback and Practice control on Windows and Android
without altering provider access; see the [device evidence](agent/findings.md#2026-12-30--results-race-fallback-device-acceptance).

## G. A backend in front of a keyed source? — DECIDED 2026-11-28, HEADING CORRECTED 2026-11-29

**Wired 2026-11-29:** the four screens now read `TimetableComposer` instead of `OpenF1WeekendLoader` — Results, Strategy,
the Weekend hub and `DefaultSessionResolver` — and a timetable that came from Blacktop says so: the replay button is
**absent** rather than disabled (an explicitly-coloured MAUI button keeps its colours when disabled, so absence is the
unambiguous "nothing to replay"), and one shared sentence — "this timetable is timings only" — appears in all three
screens' status lines. A refused round keeps the composer's reason instead of collapsing into "no timetable"; Results had
been dropping `HttpFailure.Reason` entirely, so a `502` would have read as a bare code. The token moved from
`Preferences` to `SecureStorage`, with a one-time migration of anything an older build left behind, a cached read (the
API has no synchronous form and the client factory is synchronous), and a failure that reads as "no gateway" rather than
crashing or dropping the address. The restart is stated on the screen rather than engineered away. The Worker's own
`endTime ?? startTime` is fixed for parity. Untestable here: the whole path against a deployed Worker — while the default,
no-gateway behaviour is pinned by a test comparing the composer's output with the old loader's.

**Deployment update 2026-12-18:** the personal Cloudflare Worker has a successful GitHub deployment and the
public-health/anonymous-rejection checks pass. The authenticated `/f1/events?year=2026` route returned 200 on
2026-12-19; on-device timetable-only fallback is still unobserved because OpenF1 currently supplies the timetable.
`MauiProgram` registers `BlacktopClient` and `TimetableComposer`; with the gateway left unconfigured there is no
Blacktop fallback. A distributed build must not point at the owner's Worker. Weekend now surfaces the source label and
`this timetable is timings only`; `RaceSelectionService.ResolveScheduleAsync` still uses `OpenF1WeekendLoader` for
non-initial races because the composer picks one meeting, not a selected round. See the
[deployment checks](deploy/blacktop-proxy.md#verify-and-configure-the-existing-gateway).

The question: Blacktop needs a key, a sideloaded app cannot keep one, so does the data have to be served from a
server? Three shapes, and only one of them needs hosting at all.

**The budget decides it.** Blacktop's free plan is 7 500 requests a month = **250 a day** for everything, measured
from `x-ratelimit-limit-month`. A cached proxy with sensible TTLs (calendar every 6 h, standings hourly, results on
demand) spends **36 a day**, 14 % of the budget. A naive proxy with a ten-minute cache on three endpoints spends
**432 a day**, 1.7× over. So a proxy is viable only if it caches, and the cache TTLs are part of the design, not a
tuning detail.

**Free hosting, checked against each vendor's own limits on 2026-11-28:**

| Option | Free allowance | Card | Cold start | Fits? |
| --- | --- | --- | --- | --- |
| **Cloudflare Workers + KV** | 100 000 requests/day, 128 MB, 10 ms CPU; KV 100 000 reads/day but only **1 000 writes/day** | no | none (isolates) | **Yes** — 36 cache fills/day is well inside 1 000 writes, and requests are three orders of magnitude above need |
| Deno Deploy | 1 M requests, 20 GiB egress, 10 CPU-hours/month | no | none | Yes, TS/JS only |
| Render free | 512 MB, sleeps after 15 min idle | no | **~50 s** | No: a live-timing app cannot wake for 50 s |
| Vercel Hobby | generous, but Terms §4: personal/non-commercial only, and §11 forbids making the service available to a third party | no | none | No for a shared proxy |
| Azure Functions (C#) | 1 M executions/month — **but the grants apply to paid pay-as-you-go subscriptions only**, and each app bills a storage account | **yes** | none | No, on the card requirement |

**Two things a proxy does not fix.** It does not lift OpenF1's live-session paywall (401 during sessions) nor
grant Blacktop's `hobby`-tier endpoints (lap times, telemetry, live timing are 402 on the free plan): it hides a key
and aggregates the budget, nothing else.

**The licensing question outranks the hosting question.** Serving Blacktop's data to other people is
redistribution; their pricing sells commercial use separately. A Worker that only serves *your own* devices is a
personal proxy; a Worker behind a public app is a re-publication, and a free host's terms (above) may object before
Blacktop does.

**The option that needs no server:** each user enters their own key into `SecureStorage`. Nothing is shipped, nothing
is redistributed, every user's own 250/day applies, and no host's terms are involved. It does make "no account, no
key" untrue for the app — which is a promise in `AGENTS.md` that the owner of this repository would have to change,
not something to work around quietly.

### G.1 Separate cache for anonymous data — planned 2026-12-06

**Phase 1 — Jolpica-F1, after §T.1.** Pilot a separate Worker for calendars, race results and standings. Keep the
personal Blacktop gateway independent. Serve the last known good response on an upstream outage within a bounded
stale window, display its age, and preserve the app's direct and on-device cache paths. Empty or failed reads must
not replace good data. The owner selected **all alpha users** and approved the [scheduled-refresh design](superpowers/specs/2026-12-06-jolpica-alpha-cache-design.md).
The [approved implementation plan](superpowers/plans/2026-12-06-jolpica-alpha-cache.md) has local Worker and app wiring.
The [Durable Object refresh gate](superpowers/plans/2026-12-06-jolpica-refresh-gate.md) is locally verified. Cron stays
explicitly disabled pending approved hosted recovery and fixture staging; see the [runbook](deploy/jolpica-cache.md).
Before rollout, verify licensing and provider limits again,
cache hits, stale reads during an outage, and app fallback when the Worker is unreachable. Compare availability and
upstream request counts against the direct path before enabling it broadly.

**Phase 2 — OpenF1, later.** Revisit schedules once the Jolpica pilot demonstrates a benefit. Evaluate historical
replay separately; a keyless cache cannot fetch new live telemetry during OpenF1's restricted window. Formula 1
media stays hotlinked under `AGENTS.md`; neither phase proxies or rehosts artwork.

**403 handling — investigated 2026-12-19; corrected 2026-12-25:** the direct `403 cf-mitigated: challenge` was caused
by the app's spoofed Windows-browser User-Agent, not an unavoidable provider block. The honest identifying agent
`f1telemetry/0.1 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)` returns `200` on Jolpica,
OpenF1, Wikimedia API, FIA and all 13 RSS feeds; `MauiProgram` now sends it. The Worker still stops and backs off on a
`403` and preserves snapshots. Public access, historical detail source and aggregate adoption remain owner decisions;
do not assume direct Jolpica is blocked. See [403 handling](research/2026-12-19-jolpica-403-handling.md).

## H. Combining the three providers — seam built 2026-11-28; composer wired, aggregates not adopted

Three sources, three different jobs. They are not interchangeable, so "combining" means a precedence per *kind* of
data, with every value carrying the provider that produced it.

| Data | Authority | Why |
| --- | --- | --- |
| Session timetable with replayable keys | **OpenF1** | the only source whose session id unlocks telemetry, positions and intervals (and it refuses anonymous callers for the whole of a live session — 401 measured 2026-11-28) |
| Session timetable without telemetry | **Blacktop** `formula1/events` | published names, types, start and end for every session; free plan; no ids the telemetry screens can use |
| Race dates | **Jolpica** | open and anonymous; no sessions, so it cannot be a timetable and is never tried as one |
| Classification, qualifying, pit stops, standings, records | **Jolpica** | open, complete to 1950, already the source of Archive and race detail |
| GPS geometry, car telemetry, live timing, weather, race control | **OpenF1 only** | nothing else publishes them; Blacktop sells live timing separately (`402`, `requiredTier: hobby`) |

**Built (this branch):**

* `SessionSlot` carries `int? SessionKey` and a `Source`. A null key means *no telemetry exists for this session*, and
  `SessionSlot.HasTelemetry()` makes the screens say so instead of asking for a key that cannot exist. Seven call
  sites were changed to guard it: Results, Strategy, the replay resolver, the race-detail grid.
* `TimetableComposer`: OpenF1 first, Blacktop second, and it reports `TelemetryAvailable: false` when it falls back.
  Jolpica is deliberately not a fallback for the timetable.
* `BlacktopClient` can address either the provider directly (dev, with a key) or a personal proxy (the Worker in
  `tools/blacktop-proxy`), sending `x-proxy-token` instead of `x-api-key` so the provider key never reaches a device.
* **Verified live, not reasoned about:** with OpenF1 answering `401`, the composer returned `source: Blacktop`,
  `telemetry: False`, and the Qatar weekend's five sessions through the local Worker — FP3 at 14:30Z, the session
  actually running at the time.

**Updated 2026-12-19:** the screens call `TimetableComposer`, and selected-race resolution now uses
`TimetableComposer.LoadForRaceAsync` (OpenF1 season match → Blacktop date match) so a non-initial race selection
carries the same source/telemetry availability as the initial Weekend load. The app still needs a proxy base address
and token (`SecureStorage` plus Settings) for Blacktop fallback; Results / Pit wall / Strategy already render a
`Blacktop` timetable as timings only. Aggregate adoption remains the open decision.

## I. One API in front of three providers, with a shared cache — BUILT 2026-11-28

`tools/blacktop-proxy` is no longer only a key-hider: it is the single API the app can talk to, and it is where the
precedence rules from §H now live server-side.

| Aggregate | Composed from | Lifetime | Why that lifetime |
| --- | --- | --- | --- |
| `/v1/weekend?year=` | OpenF1 sessions, else Blacktop events (`telemetry: false`) | 5 min / 30 min | session state changes during a weekend; published *times* do not |
| `/v1/calendar?year=` | Jolpica | 6 h | a calendar moves once a season |
| `/v1/race?year=&round=` | Jolpica | 30 min | classifications are final once published |
| `/v1/standings?year=&kind=` | Jolpica | 1 h | standings move only on race weekends |

**The cache is what makes "always free" true for more than one user.** Cost is decided by the lifetime, not by the
number of clients: the weekend aggregate is at most 288 fetches a day at five minutes, the Blacktop fallback at most
48 at thirty. A hundred devices in the same half hour cost one fetch. Without the cache the same three endpoints at a
ten-minute TTL would be 432 a day against a 250/day budget — over before a second user appears.

**A refusal is not an error page.** When every provider refuses, the last good answer is served with
`x-cache: STALE` and a `warning` header. That is the case that matters: OpenF1 answers 401 for the whole of a live
session, and a stale timetable is worth more than an apology during a race.

**Verified locally** (`wrangler dev --local`, real providers, 2026-11-28):
`/v1/weekend?year=2026` → `source: Blacktop`, `telemetry: false`, Qatar's five sessions (OpenF1 was 401);
second call `x-cache: HIT`; `/v1/calendar?year=2026` → Jolpica, 23 rounds; `/v1/race?year=2026&round=21` → Las Vegas,
22 rows, while round 22 (Qatar, running at the time) correctly answered with no classification yet.

**Deployment completed later:** the personal gateway is deployed and HTTP-verified (health anonymous 200;
protected routes anonymous 401; authenticated timetable/aggregate checks recorded in `docs/agent/tasks.md` and
`docs/deploy/blacktop-proxy.md`). Public access and app aggregate adoption remain explicit owner/architecture
decisions; commands, KV/secret setup and rollback remain in `docs/deploy/blacktop-proxy.md`.

**Duplication to watch:** the meeting-selection rule now exists twice — `TimetableComposer.PickMeeting` in C# (used
when the app has no gateway) and `pickMeeting` in the Worker (used when it has one). Both are tested; if one changes,
the other must.

## J. Record book, part two: poles, podiums and fastest laps — DONE 2026-11-28/29

**Measured before writing code** (2026-11-28): Jolpica publishes qualifying from **1994** onwards and nothing before
(1991, 1992 and 1993 all answered with zero rows), the endpoint paginates at 100 rows and ignores a larger `limit`
(2024: 479 rows over five pages). A 2024 season is 24 poles, so the pass is 33 seasons × ~5 pages ≈ 165 requests,
paced at 8 a minute — under 20 minutes once, then cached forever.

**Built:** `JolpicaSeasonPolesClient` walks the pages, keeps only `position == 1` (never `grid == 1`, which in older
eras was set by ballot rather than by qualifying), stores per season in `season_poles` with a `season_poles_sync`
stamp so an interrupted sync resumes, and `RaceVaultService.ComputeRecords` turns them into a ranked table the
Archive shows as **"MOST POLES · DRIVERS · SINCE 1994"** — the era, not "all time", because the data says otherwise.

**Verified against the live provider**, not a fixture: 2024 returns 24 poles across rounds 1–24 (Verstappen 10,
Norris 8, Russell 3, Leclerc 2), and 1992 correctly returns none rather than an error.

**Podiums and fastest laps — BUILT 2026-11-28.** They need no new endpoint: the payload's `FastestLap` block rides the
same result rows the archive already syncs, so `RaceResultRow` gained `FastestLapRank`/`FastestLapSeconds`, the
`season_results` table gained two columns (schema 7, an `ALTER` guarded by the table's own description), and
`RaceVaultService.ComputeRecords` counts podiums (`position` 1–3) and fastest laps (`rank` 1). The Archive shows
**"MOST PODIUMS · SINCE {year}"** and **"MOST FASTEST LAPS · SINCE {year}"**, where the year is the first *synced*
season — the table grows as seasons are opened, and never claims to be all-time.

Verified on 2024 through the shipped client: 479 rows, **462 carrying the fastest-lap block** — the 17 that do not are
the non-classified entries — giving Verstappen 14 podiums (Leclerc 13, Norris 13, Sainz 9, Piastri 8) and Norris 6 fastest
laps. Those match the published season.

**Measured again 2026-11-29, and priced exactly:** `/2024/results.json` is 479 rows over **5 pages** at 0.8–1.8 s a page;
1950→2026 is **77 seasons, 26 335 rows, 303 pages** ≈ **38 minutes** at the app's 8/min gate (0.6 h at Jolpica's published
500/hour). 462 of 479 rows carry the `FastestLap` block; the 17 that do not are the non-classified entries.

**Coverage — the actual gap, and what closed it (2026-11-29).** Nothing was missing from the implementation: my own note
above said so, and a later plan entry wrongly claimed the two tables were unbuilt because I had read the *vault* client
(`/{season}/results/1.json`, winners only) instead of `JolpicaSeasonResultsClient` (the full payload). What was missing is
**coverage**: a season's classifications are cached only once something opens that season, so a reader who has looked at
one race saw a "MOST PODIUMS" table computed from one season, labelled as if it were the sport. Now:

* `SeasonRecordsBackfill` fills the missing seasons through the **existing** client and the **existing** `season_results`
  table — no second client, no second table, no second source of truth — newest first, one season per transaction, so a
  stopped run resumes at the next missing one.
* It is an **explicit** action on the records view, never part of the archive sync: 38 minutes is not a wait a screen may
  impose on its own.
* The records view states its coverage — "classifications cover 1 of 77 seasons" — beside a **Fill in the rest** button,
  because a ranked table over part of the sport must never read as the record book of all of it. The section headers say
  the count of seasons rather than a start year, since the synced seasons are whichever were opened, not a run.

## K. Full coverage: every endpoint of all three providers, each with the screen it earns — steps 1–6 complete

**Request.** Research and use every endpoint of OpenF1, Jolpica and Blacktop; add the screens the data needs; match
F1.com's UI/UX; do it with this harness's skills.

**Three rules outrank the request**, all decided earlier in this document:

1. **No data, no screen** (§E, 2026-11-28). A field with no citable source loses its screen; it does not become a
   placeholder.
2. **No completeness claim the data cannot support.** An era label is mandatory wherever coverage starts late
   (poles: "since 1994", §J).
3. **A keyed or paid endpoint is not a candidate** unless the owner changes that rule. Blacktop stays behind the
   personal gateway (§I), and everything it sells as `hobby` is out.

### K.1 OpenF1 — 18 documented endpoints

| Endpoint | State | Feeds |
| --- | --- | --- |
| `meetings` | used | circuit icons, flags, circuit type, and (since 2026-11-28) `is_cancelled`: a cancelled round used to read as "upcoming", see K.6. `gmt_offset` still unused |
| `sessions`, `drivers` | used | timetable, session picker, Paddock list |
| `location`, `car_data` | used | Track map geometry, Pit wall speed trace, Compare |
| `laps`, `intervals`, `position` | used | Timing tower, Results sectors |
| `stints`, `pit` | used | Strategy strips, Results pit counts |
| `race_control`, `weather` | used | Pit wall **and Timing** (2026-11-28, one shared reader), flags ranked ahead of car events |
| `session_result`, `starting_grid`, `overtakes` | used | Results OFFICIAL column, places ±N, overtake counts |
| `championship_drivers` | used | Paddock dossier title/points/swing |
| `championship_teams` | **no screen, closed 2026-11-29**: re-measured, 11 rows for Hungary 2026 | **Redundant with Standings.** Its only increment is a constructors' in-race swing, and that swing equals the sum of the team's two drivers' `session_result` points — checked for 11 of 11 teams, and the eleven deltas sum to the race's whole 101-point pot. The line it was meant to feed ("title seasons" on the team card) is already drawn from the cached champions. Evidence: `docs/research/2026-11-29-endpoint-closure.md` |
| `team_radio` | **verified 2026-11-28 and blocked**: 36 rows for Budapest 2026, and every `recording_url` points at `livetiming.formula1.com/static/…` — the host ADR-009 keeps off | no screen: the rows are free, the audio is not an open asset |

Cost: OpenF1 is anonymous **except during a live session**, when every call answers 401 (§F). Anything built on it
must degrade to the Blacktop timetable with `telemetry: false`, which the seam already supports (§H).

### K.2 Jolpica — the results archive, about a dozen endpoint families

| Endpoint family | State | Feeds |
| --- | --- | --- |
| `/{season}.json`, `/{season}/{round}.json` | used | calendar, Season hub, race detail header |
| `/{season}/{round}/results.json` | used | classification, race detail, 2026 season rows |
| `/{season}/{round}/qualifying.json` | used | race-detail qualifying, poles pass (§J) |
| `/{season}/{round}/pitstops.json` | used | race detail pit stops |
| `driverStandings`, `constructorStandings` | used | champions wall, Paddock dossier |
| `circuits/{id}/results/1` | used | winners-per-circuit on the Track screen |
| **`/{season}/{round}/laps.json`** | **verified 2026-11-28**: 1 129 rows for 2024 R1, `limit` honoured | per-lap times and a **lap chart** — the one big Jolpica feature with no screen yet. Cost: **12 paged reads per race** at 100 rows |
| **`/status.json`** | **verified**: 136 distinct statuses | retirements and finishes by status: a real fact table from one cheap endpoint |
| **`/drivers/{id}`, `/constructors/{id}`, `/circuits/{id}`** | **verified**: 200 with `DriverTable` / `ConstructorTable` / `CircuitTable` | identity pages: names, nationality, dates. No images, no specifications |
| **`/seasons.json`** | **verified**: `SeasonTable` | a seasons index; the Archive already implies one and may not need a screen |
| `sprint` results | **verified 2026-11-28**: 20 rows for 2024 R5, and `total=0` with HTTP 200 for a weekend without one | sprint classification, with a stated "no sprint this weekend" state rather than an error |
| Paging | measured | results and qualifying cap at 100 rows and `?limit=1000` is ignored; every season-wide read must page |

### K.3 Blacktop — 43 documented paths, of which the free plan answers twelve

| Group | Free? | Screen it would earn |
| --- | --- | --- |
| `/formula1/events`, `/drivers`, `/teams`, `/seasons`, `/standings/*`, `/events/{id}/sessions/{id}/results` | **yes**, measured | the timetable fallback, identity lists, standings — all behind the gateway |
| `lap-times`, `lap-chart`, `telemetry/drivers/{code}`, `live/sessions/{id}/timing` | **no** — 402, `requiredTier: hobby` | Timing tower, lap chart and sub-lap telemetry **if** the owner buys a tier; not a plan item until then |
| `formula2`, `formula3`, `nascar*`, `indycar`, `moto-gp`, `moto2`, `moto3`, `formula-e`, `wrc`, `erc`, `wec` | free, same shape | a series selector — see K.5, out of scope for now |
| `odds/*`, webhooks, WebSocket | paid tiers | no screen: betting data is not this app's subject |

### K.4 The screens that follow, and their UI/UX

Every new screen reuses the existing vocabulary: `Surfaces.Row` for factual lines, `HeroCard` for the subject, the
credited-image block for artwork, ADR-017's two arrangements, and the tokens in `Palette.cs` (F1 red `#E10600`,
canvas `#15151E`, Barlow Semi Condensed). Matching F1.com means **its density and hierarchy**, not its layout copied
literally: dark canvas, one red accent, condensed numerals for anything timed, everything else quiet.

| Screen | Data | Why it exists |
| --- | --- | --- |
| **Lap chart** (new) | Jolpica `laps` | the running order by lap is the most obvious F1 visual the app lacks |
| **Lap times** (new, or a tab of the above) | Jolpica `laps` | per-driver lap list with the session best marked |
| **Standings** (extend Facts) | Jolpica standings | drivers *and* constructors for any season, not only the champion |
| **Status facts** (extend Facts) | Jolpica `status` | retirements by cause and finishes by status, from one cheap endpoint |
| **Circuit page** (Plan 4/E) | Jolpica `circuits/{id}`, OpenF1 geometry, Commons aerial, OSM tiles for the Mapsui location map | the venue's identity, its winners and its measured lap |
| **Driver and Team pages** (Plan E) | Jolpica identity and stats, OpenF1 portrait | only fields a citable source backs |
| **Sprint classification** | Jolpica sprint, unverified | only if measured to exist |

**Design guidance used, and its limits, verified rather than assumed.** This harness's `ui-ux-pro-max` dataset has no
MAUI stack (nearest is `winui`) and its UX rows are web-flavoured, so it informs *principles*, not markup. What the
dataset actually returned for these problems, and what this plan adopts:

* for the lap chart, a **line chart with distinct line styles plus direct series labels, never hue alone**, fewer
  than six series before it becomes noise, and a visible data-table fallback with keyboard-reachable values;
* for density, the palette and hierarchy stay ours — the dataset's "Enterprise Gateway" pattern and its slate/green
  palette describe a marketing page and would fight the F1 red canvas;
* its accessibility expectations (4.5:1 text, visible focus, reduced motion) are already this app's own bar
  (`A11y.cs`, the 3:1 icon rule from the icon fix).

Skills to use, per job: `research` for every endpoint verdict; `writing-plans` before code; `plan-ui-change` to
decompose a screen; `ui-ux-pro-max` for chart and interaction guidance; `maui-collectionview`, `maui-data-binding`,
`maui-theming`, `maui-shell-navigation`, `maui-safe-area`, `maui-dependency-injection` for implementation;
`code-testing` for parsers and paging; `microbenchmarking` before any performance claim; `dotnet-breaking-changes`
if the domain records move again.

### K.5 Order, with the cost of each step

1. **Endpoint audit — DONE 2026-11-28.** `docs/research/2026-11-28-endpoints.md` holds one real request per row: every
   Jolpica gap answers 200, sprint is buildable, `laps` costs 12 paged reads per race, `championship_teams` is usable,
   `team_radio` is blocked by its host, and `is_cancelled` turned out to be the cause of the calendar disagreement —
   fixed in `OpenF1WeekendLoader` with two tests.
2. **Lap chart and lap times — DONE 2026-11-28.** `JolpicaLapTimesClient` pages the race, `LapChartBuilder` turns the
   timings into the published running order and each driver's fastest lap, and the Race detail screen plots it with a
   fastest-laps table under the chart. Because the read is twelve paged requests, it is a button with page progress,
   not something the screen does on appear. Verified against 2024 Bahrain through the shipped code: 12 pages,
   1 129 rows, 57 laps, 20 lines, fastest lap VER 1:32.608, and 11 missing positions — the retirements, not a hole in
   the parse. **Follow-up, closed 2026-11-29:** this note claimed the chart lived in a transient view model and belonged
   in the SQLite facts cache. That was already untrue when it was written — `LapChartService` reads and writes
   `SqliteFactsCache` with a 24 h TTL, `MauiProgram` hands it the cache, and `CachedReadsTests` asserts the second read
   makes **zero** requests and reports `fromCache: true` (4/4 in that fixture, re-run to confirm). The note described the
   client underneath the service: read the consumer before trusting a cost claim.
3. **Standings and status facts — DONE 2026-11-28.** A pushed Standings screen behind a tap from Facts (that page
   keeps its 76-row champions list virtualised, so it is not folded into it): a season picker, the drivers' and
   constructors' tables as Jolpica published them, and retirements by cause from `/status.json`. Verified: 2024 reads
   Verstappen 437 pts / 9 wins and McLaren 666 pts, both correct, and the archive splits 15 524 finishes from 10 811
   retirements across 136 statuses. **Revised the same day**: the all-time `/status.json` read was dropped for a
   per-season split derived from the season results the app already caches, because a picker that says "2024" must not
   show all-time numbers. 2024 measures 479 results: 425 classified, 54 not (49 retired, 3 did not start, 2 disqualified).
4. **Pit-stop boards, and weather/race control on Timing — DONE 2026-11-28.** The Timing tower shows the conditions
   line and two ranked race-control messages, refreshed when the replay changes rather than per tick, and the race
   detail's pit stops became a board: quickest first, the fastest marked, unmeasured stops last, with a note when the
   race predates the data. Two payload facts came out of doing it: Jolpica's `duration` is the **whole pit-lane stop**
   (about 24 s, `1:14.773` for a long one) — not the ~2.4 s stationary time F1's graphics show — and a stop over a
   minute is written `m:ss.mmm`, which a plain `double.TryParse` silently loses. Both fixed and pinned; pit-stop
   names now come from the same race's classification instead of showing `max_verstappen`.
5. **Identity pages — research DONE, driver page DONE 2026-11-28.** `docs/research/2026-11-28-identity-sources.md` is
   one real request per field. The driver sheet is built (`JolpicaDriverCareerClient` + a page reached from a standings
   row): identity, career wins and seasons from **three unpaged requests**, titles from the cached champions because
   Jolpica refuses a cross-season standings read (`season_year` required, 400 twice). The team page waits on a curated
   name-lineage table — **DONE 2026-11-28**: `TeamLineages` holds eight chains and `tools/lineage-check.cs` validates
   every id and every era against the provider, which caught three quirks (Jolpica lists 2006 twice; ids span unrelated
   eras of one marque; ids overlap in time). The team page sums wins over the chain — Aston Martin reads 5, Jordan's 4
   plus Racing Point's 1 — and titles from the cached champions. **The circuit page is done too (5c, 2026-11-28):** one
   calendar read resolves the venue from the race date (the app holds no Jolpica circuit id), one identity read brings
   locality, country and coordinates, and the winners come from the circuit history the Track screen already caches.
   Verified on the 2024 British Grand Prix: Silverstone, 52.0786/-1.0169, 61 races, 34 winning drivers, Hamilton 9.
   No car screen: no source carries chassis, engine or weight.
6. **Identity pages — all three done 2026-11-28** (driver, team, circuit), each from two or three unpaged reads plus
   something the app already cached. The **career-results table** landed the same day: three paged reads behind a
   button, cached for a day (Verstappen: 254 races, cold 2.3 s, warm 0.01 s, every row carrying its season and race).
   The **pit-stop coverage audit** closed the same day: stops exist only from 2011 and every stop since carries a
   duration, measured one round per era, so the race screen now says which era rather than a bare "not published".
7. **Explicitly out of scope**: other racing series (Blacktop's free endpoints would allow it, but this app is F1 and
   a series selector is a product decision, not an endpoint), `team_radio` (licensing), every `hobby`-tier endpoint,
   and odds.

### K.6 What the audit changed, and the one defect it found

Measured 2026-11-28, full table in `docs/research/2026-11-28-endpoints.md`:

* **OpenF1 has no `limit` parameter.** Appending one returns 404 `{"detail":"No results found."}`. Three rows in the
  first draft of §K were therefore wrong, and by this project's own rule a 404 from OpenF1 means "bad query or empty
  session", never "endpoint gone".
* **The calendar disagreement was misattributed.** The two 2026 rounds Jolpica lacks are **cancelled** (Bahrain and
  Saudi Arabia, race days 2026-04-12 and 2026-04-19), which OpenF1 keeps in the list with `is_cancelled: true` and all
  five sessions still published — hence its 25 race sessions against 23 real races. Jolpica is not incomplete here; it
  is right to omit races that will not run.
* **Defect fixed:** `OpenF1Meeting` gained `IsCancelled` and `OpenF1WeekendLoader` drops cancelled meetings before
  choosing the current-or-next round. Until 2026-11-28, a clock inside 10–12 April 2026 chose a cancelled Bahrain
  Grand Prix. Fails open: if the meetings request itself fails, selection behaves as before. `OpenF1WeekendLoaderTests`
  covers both paths; the suite is 195 tests, the Windows build 0 errors and 0 warnings.
* **`team_radio` closed for good:** 36 free rows, every audio URL on `livetiming.formula1.com` — the host ADR-009 keeps
  off. Not a licensing question left open; the answer is no.

## L. Flags and race weather — DONE 2026-11-28

**Flag on every race.** Formula 1's media host serves country flags at a deterministic path
(`Flags 16x9/{slug}-flag.png`), so this is a table of **probed** slugs rather than a request per race: all 34 countries
the archive can show were checked, **31 answer 200**. Three of those needed a different slug from their text because
Jolpica abbreviates — `UK` is `great-britain`, `USA` is `united-states`, `UAE` is `united-arab-emirates` — and OpenF1's
long spellings are accepted too. **Korea, Argentina and Morocco have no asset**, so those races draw no flag: nothing is
invented to fill the gap. Shown on the Archive row, 22x15 like the Track screen, credited as Formula 1 media.

**Weather per race.** `RaceConditionsClient` finds the race session by its date (two requests: the season's sessions,
then that session's weather) and summarises the latest sample — air, track, humidity, wind and whether it was wet, plus
how many samples the session published. It is on the Race detail screen under the pit-stop board.

**Coverage is the era, and the screen says it:** OpenF1 publishes weather from **2023**, so a 1974 race reads
"no weather published — the provider's weather begins in 2023". A measured defect shaped this: `OpenF1Client` *throws*
for a year before 2023 rather than returning an empty answer, which would have failed the whole race page; the client
now answers the era before asking anything.

Verified live: 2024 British Grand Prix → `air 16.0 °C · track 26.2 °C · 68% humidity · wind 1.6 m/s · dry · 147 samples`;
1974 Argentine Grand Prix → the era message.

## M. CI and alpha releases — DONE 2026-11-28

Two workflows. `ci.yml` runs on every push and pull request: the domain and telemetry projects restore, build in
Release, the 249-test suite runs, and `dotnet format --verify-no-changes` holds; a second job compiles every
`tools/*.cs` live check so the audit tools cannot rot. The MAUI app is deliberately excluded — it needs the Android
workload, which is what the release workflow pays for.

`release-alpha.yml` publishes the app and creates a **prerelease** (never stable), on a `v*` tag or by hand:
an Android APK (signed with the repository keystore), a Windows folder zip (`WindowsPackageType=None`, no MSIX,
no certificate), and an optional iOS simulator build behind a manual input because macOS minutes cost ten times Linux.
The version is derived — `0.1.1-alpha.<run number>`, or the tag's own name — after the PR bump, so two runs cannot
claim one version.

Details and the honest gaps: `docs/deploy/ci.md`.

## N. README, ADRs and the architecture diagram — DONE 2026-11-28

`README.md` at the root exists for the first time. It is in two parts on purpose: a plain-English part (what the app
is, what each screen gives you, what it deliberately does not do and why), then a developer part (stack, layout, quick
start, live checks, CI and releases) with a small Mermaid flow and a link to the full diagram.

`docs/adr.md` grew from 19 to **25** entries, in the file's existing shape — context, decision, evidence, consequences:
020 long reads are deliberate and cached · 021 identity reads are unpaged and an unreadable fact is absent, not zero ·
022 name lineage is a maintained table · 023 flags are a probed slug table · 024 weather states its era before asking ·
025 alpha delivery with derived versions and a debug-signed APK.

`docs/architecture.md` gained a **detailed Mermaid diagram**: every provider, its gate, the clients, `FetchResult<T>`,
the three caches, the snapshot store, the replay seam, the domain, view models, Skia surfaces and the two workflows —
drawn so that three invariants are visible: no provider arrow reaches the domain, one gate per provider, and
`ILiveTelemetrySource` as the single ingest seam.

## O. Triggers: a pull-request gate and a `master` release — DONE 2026-11-28

`ci.yml` filtered on `main`/`develop`, neither of which exists here (default branch is `master`), so no pull request was
ever gated; and `release-alpha.yml` never ran the tests, so a `master` push could have published a broken alpha. Now:
pull requests into `master` run build · test · format · live-check compilation, and a push to `master` runs the same
tests, then publishes an alpha prerelease **only if they pass** (`android`/`windows`/`ios` all need `[version, test]`).
Neither file has executed yet.

## P. Crash traces and issue reporting — DONE 2026-11-28

The request was a free service that captures stack traces. Every candidate fails `ADR-001` on the same clause — an
account and a project credential inside the app: App Center is **retired** (2025-03-31, Diagnostics support ended
2026-06-30), Sentry needs a project and a **DSN** embedded in the client, Crashlytics needs a Google Cloud project and
`google-services.json`. So there is no endpoint. The trace stays on the device (it already did, `logs/app.log` via
`Diagnostics`) and the user files the report themselves.

* `CrashDigest` (Telemetry): last `CRASH`/`UNOBSERVED` block, stops at the next entry, home directory → `%USERPROFILE%`,
  1 800-character cap that keeps the message.
* `IssueReport` (Telemetry): prefilled `issues/new` URL with title, body, and the existing `bug`/`enhancement` label;
  whole URL under 7 000 characters. `AbsoluteUri`, not `ToString()` — the latter unescapes and breaks the query.
* `ReportIssuePage`: kind chips, title, details, "attach the last crash" switch that shows the **exact** excerpt before
  sending, and "Open on GitHub" with a clipboard fallback when no browser exists.

265 tests (16 new), MAUI Windows build succeeds, `dotnet format --verify-no-changes` clean on both verifiable projects.
GitHub answers the generated URL with 302 → `/login?return_to=…`, query intact. Recorded as ADR-027.

## Q. Sentry as the crash sink, and the services doc — DONE 2026-11-28

ADR-027 refused every crash SaaS on ADR-001 grounds; the owner objected that Sentry's free tier is usable, and that was
right — a DSN is a **public write key**, not a readable credential, which is a different risk class from an API key. So
ADR-028 supersedes that part of ADR-027 and keeps everything else.

* `Sentry` 7.1.0 (core, not `Sentry.Maui`: the app already owns its unhandled-exception hooks).
* DSN arrives as `-p:SentryDsn=` from the `SENTRY_DSN` secret → `AssemblyMetadata` **only when non-empty**, so a local
  build reports nothing. `BuildMetadata` reads it; four tests pin the absent case.
* `Diagnostics` forwards `CRASH`/`UNOBSERVED` to `SentrySdk` after the file write, flushes 2 s, scrubs every frame's
  `FileName`, clears `ServerName`, `SendDefaultPii = false`.
* Settings shows a **CRASH REPORTS** toggle only when the build can report.
* `docs/deploy/services.md`: the provision register — five of seven services need no account at all, Sentry and GitHub are
  the two that do, with exact steps, verification commands, quota behaviour and rotation.

The v7 API was read off the assembly, not remembered: `BeforeSend` → `SetBeforeSend`, `SentryExceptionValues` →
`SentryExceptions`. 269 tests, app builds with 0 warnings at that checkpoint. On 2026-12-06, the owner reported setting
up the DSN; crash delivery from a DSN-enabled build remains unverified.

### Q1. Android build verified, 2026-11-28

`dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug` → **0 errors**, producing both APKs. So the
report page, the Sentry reference and the whole app compile on the platform that actually ships. Two facts recorded:
the core `Sentry` package brings native Android bindings and `res/drawable/sentry_*` assets on that TFM (a user-feedback
button the app never shows), and iOS still cannot be built here — it needs a Mac, so it stays behind the optional
`build_ios` input.

### Q2. Secrets across all three stores, 2026-11-28

`docs/deploy/secrets.md` now separates the three places a credential can live, because conflating them is the usual
mistake: **GitHub Actions** (one, optional — `SENTRY_DSN`), **Cloudflare Worker** (`BLACKTOP_KEY`, `PROXY_TOKEN`, plus the
`BLACKTOP_CACHE` KV id which is config not a secret), and **API keys** (none). The Worker section is real, not
speculative: `tools/blacktop-proxy` is written and verified locally, `BlacktopClient` already sends `x-proxy-token`, and
the doc records that the token must never be baked into a released build if the app is ever wired to it.

## R. UI tests and performance tests — DONE 2026-11-28

Researched first (`docs/research/2026-11-28-testing.md`), then built all three phases.

* **Benchmarks** (`benchmarks/F1App.Benchmarks`, 6 classes): timing-frame parse, snapshot store, ring buffer,
  `CrashDigest`/`IssueReport`, payload cache, lap-chart render. CI job uploads artifacts and never gates on timing. First
  real numbers: lap chart redraw **2.36 ms / 9 KB** for 20 cars × 60 laps; parse of a 20-car frame 8.1 ms single-shot;
  cache miss 174 µs vs write+read 4.5 ms.
* **Visual tests** (`src/F1App.Visuals` + 5 xUnit tests): the drawing moved out of the MAUI exe (ADR-029), rendered
  offscreen, compared to a committed geometry-only golden. ~90 ms, no device.
* **Appium** (`tests/F1App.UITests.Windows`, 3 flows + `AutomationId`s + `docs/deploy/ui-tests.md`): compiles, has never
  run, needs WinAppDriver 1.2.1 — an archived component, which is why it stays out of CI.

Two of my own research claims were wrong and are corrected in the research file: BDN 0.15.8 cannot run net11 (preview
needed), and `Task`-returning benchmarks report `NA` (blocked instead; plus a SQLite pooling bug that discarded whole runs).

### R2. All four surfaces converted, 2026-11-28

`TrackRenderer` (centreline cached against its outline, markers as ring + background dot + code), `CompareRenderer` (shared
with the Pit-wall focus chart: its empty message and footer became parameters rather than a second near-identical plot),
and `SpeedTrace` moved into `F1App.Domain` because `F1App.Visuals` cannot reference the app. The four pages lost their
paints, fonts and path caches.

Measurements on a 320×200 raster surface: lap chart **2.37 ms / 9 KB** (20 cars × 60 laps), track map **408 µs / 3 KB**
(400-point centreline, 20 cars), compare **1.85 ms / 1 KB** (two 400-sample traces). 13 visual tests, three goldens.
282 tests in total; app builds for windows and android; format clean on five projects.

### R3. Measured optimisation, and a framing correction, 2026-11-28

The lap chart's per-draw colour array, dash effect and path are the allocation story: caching the dash effects and moving
the colours to a stack span took it from **9.05 KB to 7.19 KB with no change in time** (2.38 ms, inside the error bar) —
so the remaining cost is rasterisation, not allocation. The goldens stayed **byte-identical**, which is the proof that the
change did not move a pixel.

Corrected my own framing: the ADR called 2.37 ms "15% of a 60 fps budget", but the lap chart is static — it redraws on
selection. Only the map (408 µs) and the pit-wall chart animate. `TrackMapPage` was also allocating a marker array per
timer tick; it now fills a reused buffer. That one is unmeasured by nature (app-side), and is recorded that way.

### R4. The Appium lane runs, on WinCore — and found a bug, 2026-11-29

The owner pointed at Appium's **WinCore** driver. Its docs are decisive: WinCore spawns a built-in .NET UI Automation
server per session and needs **no WinAppDriver** — the archived dependency I had recorded as unavoidable belongs to the
deprecated `appium-windows-driver`. Only `AutomationName` changes, from `Windows` to `Wincore`; Appium 4 pairs with
WinCore 4.x.

Installed here and exercised end to end: Appium 4.0.2, WinCore 4.1.5, app published unpackaged, **3/3 flows green in
592 ms**. What the tree actually looks like had to be measured, because no document says it: the pane toggle is named
`Open Navigation`, flyout items are found by `Name` (an `AutomationId` on a `ShellContent` does not reach them), and a
group exposes only its first item until expanded — clicking the group's name navigates instead of expanding.

That last measurement exposed a **product bug**: `Report a problem` existed only in the phone's `More` list and was
missing from the hand-built desktop flyout, so a desktop user had no way to open it. Fixed in `AddDesktopFlyout`.

### R5. Android lane attempted, blocked by the environment, 2026-11-29

Set up: SDK at `C:\Program Files (x86)\Androidndroid-sdk` (the `ANDROID_HOME` env var points at a nonexistent path),
AVD `pixel_7_-_api_36_0` headless, `uiautomator2` 10.4.1, session created, APK installed and launched.

`F1App` crashes at startup: `System.InvalidOperationException: shellitem_coordinator not found`, from MAUI's
`ShellItemWrapperFragment.OnCreateView` — the .NET 11 handler-based Android Shell. Eliminated one variable per build: one
tab instead of five, flyout instead of TabBar, and `Microsoft.Maui.Controls` 11.0.0 instead of 11.0.10. All crash.

Decisive: a stock `dotnet new maui` app cannot start on this emulator either — `Failed to initialize CoreCLR. Error code:
80070002`. With the runtime failing under a template, the Shell exception is not evidence about this app. Recorded in
`docs/deploy/ui-tests.md` with the next steps (physical device, arm64 image, or API 35) — and with the honest consequence
that the published Android APK is unverified on a device.

### R6. Android UI lane runs, and pays for itself immediately, 2026-11-29

`tests/F1App.UITests.Android` passes 3/3 (~9 s) on AVD `pixel_7_-_api_36_0`. The earlier "startup crash" was **Fast
Deployment**: a Debug APK installed with bare `adb install` has no managed assemblies inside it and aborts with
`Failed to initialize CoreCLR 80070002`. `-t:Install` fixes it, and the session uses `noReset` so the deployment survives.

Two bugs fell out of the first run, both Android-only and invisible to every other test:

1. `HapticFeedback.Perform` threw `PermissionException` (no `VIBRATE` permission) **before** the work it acknowledged: every
   row in `More` was dead on Android, and the season hub reported a weekend tap as "replay unavailable: PermissionException".
   Fixed with `Services.Feedback.Click()` swallowing `PermissionException`/`FeatureNotSupportedException`. `VIBRATE` is
   deliberately **not** requested: the app gives up the buzz rather than the permission.
2. `INTERNET` was declared twice in the manifest.

Verified after the fix: 269 telemetry, 13 visual, 3 Windows, 3 Android — all green; app builds both TFMs; format clean.

## S. The two things no Windows build can answer — PLANNED 2026-11-29

Both are open in `docs/agent/tasks.md` and neither is a feature: they are claims the repo currently makes without
evidence. Each ends with something written down, which is the point.

### S.1 Phone visual pass

**What is already proven.** Every page renders in the phone *arrangement*: `F1APP_PHONE=1` forces it inside a desktop
build, so 5 tabs and 23 navigations walk clean (ADR-017), and the Android lane opens three of those screens on an
emulator.

**What is not.** The forced arrangement is a layout claim, not a device claim. A real phone still has three things a
desktop window cannot show:

| Unverified | Why the desktop cannot answer it |
| --- | --- |
| Status-bar and gesture-bar insets | MAUI 11's `SafeAreaEdges` is per-edge and per-platform; overlapping the status bar or the navigation pill is invisible in a window |
| Touch targets at 5-6" | a 44 px row is comfortable at 24" and marginal at 6" |
| System light theme | the palette was chosen against a window's title bar, and the phone's is not the same surface |
| Scroll feel with 1 158 rows (Archive) | a mouse wheel hides a virtualisation problem that a thumb discovers in one flick |
| Bottom tab bar legibility | the labels sit over the content they belong to |

**How.** Screenshots at 1080×2400 on the AVD already booted for the Android lane (`adb exec-out screencap -p`), per
destination, in both themes — plus one flick on Archive with `adb shell input swipe` to see whether the list keeps up.
The emulator is x86_64 at `dpi 420`, which is a real density, so insets and target sizes are honest there; only
device-specific haptics and OEM chrome are not.

**Cost.** An hour, no code. **Done means** a table of the ten destinations × (phone screenshot, verdict, what changed) in
`docs/deploy/ui-tests.md`, and every "changed" item either fixed or recorded as accepted.

**Status 2026-11-29: DONE, over two rounds.** Every destination captured in both themes; eight screens reviewed read-only by
a separate pass, which produced 17 findings with file and line — six P1, all fixed and re-captured. The pass also proved
its own worth the hard way: one of the P1s was **mine**, a flattening helper that removed five pickers' fills. Keyboard
insets and a real 80 ms fling were checked on the device. §S.1's "done means" table is in `docs/deploy/ui-tests.md`; what
remains is TalkBack, which no screenshot can answer.

### S.2 Native Android crash frames

**What is already proven.** Managed exceptions are scrubbed before they leave: `Diagnostics.ScrubPaths` walks
`SentryExceptions[].Stacktrace.Frames[].FileName` and `CrashDigest.Scrub` removes the account segment of Windows, macOS
and Linux home paths (unit-tested, pure text in/out).

**What is not — MEASURED 2026-11-29, and my first description of it was wrong.** An Android *native* crash is a different
payload shape: it arrives through `debug_meta.images[]`, each with its own `code_file`. **There is no
`contexts.android` block** — no class in `sentry-android-core` 8.65.1 writes that context key, sentry-native 0.17.6
contains no such key, and the payload docs have no Android context — so the install path exists in one place only. And
`ScrubPaths` does not see native events at all, because they never reach that hook: `Native.EnableBeforeSend` is false
by default while NDK handling is on. Per-field decision, with package evidence, in
`docs/research/2026-11-29-native-frames.md`.

**The decision: nothing to scrub, and the reason pinned by a test.** `/data/user/0/` is the same string on every device
(the `0` is Android's primary profile) and `/data/app/~~<x>/<pkg>-<y>/` is regenerated per install, so those paths name
the app plus one installation, never the reader — unlike `/home/<account>`, which the existing rule already replaces.
`CrashDigestTests` now carries an NDK-shaped payload asserting they pass through unchanged, with a control proving the
rule is the path *shape* and not the payload key. Flipping `EnableBeforeSend` was considered and rejected: it is
experimental, would remove nothing, and would not affect Android-SDK-originated events anyway.

The paths in question are `/data/user/0/<package>/…` and `/data/app/~~<random>/…`. They identify the **app**, not the
person — unlike a home directory, `/data/user/0/` is the same string on every device. That is why this is a *check*, not
an alarm: the likely outcome is "nothing identifying is in there, the scrubber should say so in a comment and a test".

**How.**

1. Produce one real native crash: `adb shell kill -11 $(adb shell pidof org.f1telemetry.companion)` → tombstone.
2. Read what the client would have sent (`SENTRY_DSN` unset, so read the payload from the log/Sentry test hook rather than
   the wire).
3. Decide per field — `debug_meta.images[].code_file`, `contexts.android`, `tags`, `extra` — whether it identifies the
   person; scrub or document.
4. Pin the decision with a fixture in `CrashDigest`'s tests, native-shaped rather than managed-shaped.

**Cost.** Half a day, most of it waiting on the tombstone. **Done means** either `ScrubPaths` also walks the native
fields, or a test and a comment state why they need no scrubbing — plus the emulator's tombstone path recorded in
`findings.md` so the next session does not have to re-induce a crash to find it.

**Status 2026-11-29:** the second branch is done — a comment on `ScrubPaths`, an NDK-shaped fixture, and the research
doc. Still open, and honestly the smaller half: no native event has ever been observed on a device, so the field
inventory is read from the SDK packages rather than from a payload this project produced. §5 of the research doc holds
the exact commands (`pidof`, `kill -11`, `run-as cat cache/sentry/outbox`, `logcat -s Sentry:*`).


## T. What the three reviews of 2026-11-30 left open — PLANNED 2026-11-30

Three passes ran the same day — `docs/research/2026-11-30-architecture-review.md`,
`docs/research/2026-11-30-self-explanatory-screens.md` and `docs/research/2026-11-29-images-and-404s.md` — and the fixes
that came out of them are in the tree. This section is everything they found that **was not fixed**, with the reason, so
none of it reads later as "nobody noticed".

### T.1 The structural finding — distinguish "nothing published" from failure (implemented 2026-12-06)

`FetchResult<T>` is `T | HttpFailure | RateLimited`. There is no case for *the provider answered correctly and there is
nothing*. So 56 sites manufacture an HTTP status to mean it:

| Fiction | Sites | Example |
| --- | --- | --- |
| `HttpFailure(204, sentence)` = nothing published | **56, across 27 files** | `Providers/JolpicaClient.cs:71`, `Weekend/TimetableComposer.cs:95` |
| `HttpFailure(0, …)` = the transport died | 5 | `Providers/BlacktopClient.cs:186,229`, `Replay/OpenF1ReplayLoader.cs:212` |
| `HttpFailure(502, …)` = the body did not parse | 3 | `Providers/OpenF1Client.cs:270` |
| `HttpFailure(403, …)` = no key configured | 1 | `Providers/BlacktopClient.cs:250` |

Only **5 of 56** consumers read the 204 as a sentinel; the other **51 render the fiction to a person**, through the
status line and through the screen reader — *"standings unavailable (204): no standings published for 2026"* is a status
code for a request that was never made. Two compensation layers already exist because the vocabulary is missing:
`Providers/OpenF1Access` exists only to re-derive "401 means paywall, not outage", and every screen invents its own
wording — the 2026-11-30 fix to Strategy is merely the twelfth.

**Done means** a `NothingPublished` case (or an `Empty` success), the 32-site identical switch collapsed, and one
status-wording function that the 51 sites call. **Order matters:** this goes first, because every later screen fix
otherwise inherits the same lie.

**Implementation, 2026-12-06:** [§T.1 plan](superpowers/plans/2026-12-06-fetch-result-nothing-published.md). The
baseline was **57 across 27 Telemetry files** (one multiline site was missed). `NothingPublished` now separates genuine
absence from malformed bodies and real failures; the C# source and tests no longer use 204 as an absence sentinel.
331 telemetry, 13 visual and 6 Android Appium tests passed; Windows and Android Release builds and format checks passed.
The targeted selection/replay fixture walk, TalkBack and iOS build remain open. See [evidence](agent/findings.md#2026-12-06--t1-execution).

### T.2 The Pit wall's hero can never find its picture — FIXED 2026-12-19

`DefaultSessionResolver` passes `mostRecent.Circuit.Name` (`Services/DefaultSessionResolver.cs:84-89`) as a *meeting*
name, and `F1MediaCatalog.Meetings` is keyed by Grand Prix names — so `CircuitForMeetingAsync("Lusail")` always misses
and the Pit wall strip is never drawn. Two ways out, and it is a **product decision, not a bug fix**: change what the
resolver passes (which also changes the header a reader sees, `Lusail 2026 · Race`), or give `F1Images` a hero fallback
chain like `DriverAsync` already has (catalogue → OpenF1 `meetings.circuit_image` → nothing). The second is the durable
one: it also covers a future venue missing from the catalogue, which is exactly what broke the Season hero on 2026-11-30.

### T.3 Two labels are the problem, not the sentence

**Correction, 2026-12-06:** the earlier pass proposed **Pit wall → Live** because Windows already has a Live group.
Do not ship that rename: the label would imply live timing where the screen uses recorded sessions. **Facts → Champions**
is still a candidate, but it doesn't make Standings discoverable. Test labels with the whole navigation journey (§T.8).
Keep route IDs and `AutomationId`s stable for label-only work; update the smoke assertions and screenshots that display names.

### T.4 Facts' toolbar is the real defect behind its paragraph

`Facts` carries **four** toolbar items now (Standings, Pit stops, Regulations, Refresh). `docs/deploy/ui-tests.md`
records "three toolbar items still fit at 360 dp", a measurement that predates the fourth; the paragraph that listed
them was written to compensate and has since been cut back to one sentence. **Done means** measured on a 360 dp phone,
then either an overflow menu or one item moved into the page body.

### T.5 Accessibility: no screen declares a heading level — PARTIAL 2026-12-19 (existing in-page headings; native-title-only pages documented)

No page sets `SemanticProperties.HeadingLevel`, so the page title is not a heading a screen reader can jump to. Cheap
and mechanical, and it belongs with the TalkBack pass only a person can run (§S.1) — whether the Settings switch is
reachable at all is still unresolved, because it exposes no `checkable` node and a dump cannot distinguish "unexposed"
from "my filter missed it".

### T.6 Self-explanatory screens — Gate A audited; Gate B open

[Gate A evidence and copy fixes](agent/findings.md#2026-12-20--gate-a-first-screen-comprehension) cover all 15
Android destinations and all 14 corresponding Windows destinations; the
[2026-12-21 Windows recovery](agent/findings.md#2026-12-21--windows-launch-recovery-and-replay-loading-feedback)
recaptured the eight previously blocked Windows screens. Provider-limited states, narrow Android
chrome issues and unverified native speech are called out separately. The [Gate A spec](../specs/ready-self-explanatory-gate-a.md)
records the reconciled status; no new Ailoha run was made for that reconciliation. The research defines two gates:

- **Gate A** (mechanical, ~15 minutes on one phone): for each of the fifteen destinations, answer three questions
  without scrolling — *what is this, where does the data come from, where do I go next* — and pass only if the intro
  line answers at least two.
- **Gate B** (cold read, five people, ~2 hours): the comprehension test in §4 of that document.

Run Gate A after any intro change. **Gate B needs people**, like TalkBack does.

### T.7 Smaller items, recorded not scheduled

- **Two numbering schemes across one seam — documented and covered by regression tests.** OpenF1 calls Qatar round 23;
  Jolpica calls it 22 (measured 2026-11-30). Never pass a raw OpenF1 round to a Jolpica client. `CalendarMatch` keeps
  the OpenF1 meeting key (not a round) and supplies Jolpica's round only on a UTC race-date match within the season;
  otherwise it reports no match and round 0. `CalendarReconcilerTests` covers both a wrong-date candidate whose
  round equals the meeting key and an unmatched meeting. Archive race-detail resolution and timetable loading are unchanged.
  The [round-number spec](../specs/ready-round-number-seam.md) is reconciled as done from these 2026-12-25 checks.
- **The Debug APK cannot run.** A plain `adb install` of the Debug build dies with *"Failed to load
  System.Private.CoreLib.dll"* — fast deployment keeps the assemblies out of the APK. Two reproduction attempts were
  wasted on it on 2026-11-30 before switching to Release. **Test on Release, or use `dotnet build -t:Run`.**
- **Hero art has no fallback candidate** (`Services/F1Images.cs:47` passes a single URL, unlike `DriverAsync`'s chain).
  The same fix as T.2's second option covers both.
- **`F1ImageResolver` cannot tell a fallback graphic from a portrait.** OpenF1's `headshot_url` now carries a
  `d_driver_fallback_image.png/` prefix and both forms return the identical 11 206 bytes. A valid PNG is accepted and
  cached as if it were a cutout. Worth a size or URL-shape check only if a screen is seen drawing the generic figure.
- **Architecture items explicitly not worth doing**, listed so they are not re-litigated: deepening `OpenF1Client`; an
  interface in front of `SqliteFactsCache` (25 `_cache is not null` checks are ugly, not wrong); merging the five typed
  table families; touching `Themes`, `WidthSwitch`, `TimetableComposer` or `NewsService`.

### T.8 Navigation and wayfinding — plan approved 2026-12-06; §T.1 verified 2026-12-12; Tasks 3/4 core implemented

[Full navigation review](research/2026-12-06-navigation-ux-review.md): 22 screens and five first-use journeys across
phone and Windows. The [first device baseline](research/2026-12-06-replay-navigation-baseline.md) reproduced the
missing session handoff and misleading replay status. The [approved design](superpowers/specs/2026-12-06-weekend-season-navigation-design.md)
keeps both shells and adds contextual Weekend/Season actions. The [implementation plan](superpowers/plans/2026-12-06-weekend-season-navigation.md)
orders replay state, Track, Weekend and Season; finish §T.1 first to avoid edits against inconsistent status contracts.
The isolated Spec Kit pilot is complete; no repo adoption. **2026-12-19 checkpoint:** Tasks 3/4 core implemented
(typed Weekend→contextual Results→Timing/Map, Season detail/replay split, transient page lifetimes); Android Ailoha
verified the Weekend replay flow and Windows verified Season → Race Detail F1DB detail. Forced replaced-state,
TalkBack/focus restoration and Android Season (403-blocked clean calendar) remain evidence follow-ups. See
[F1DB detail findings](agent/findings.md#2026-12-19--f1db-offline-detail-and-weekend-source-label).
**Task 2, 2026-12-20:** [controlled Track late-photo completion](agent/findings.md#2026-12-20--track-late-photo-acceptance)
passed on Windows and Android; the current generation guard was sufficient, so no UI or provider code changed.
[Tasks 3/4 residual evidence](agent/findings.md#2026-12-21--contextual-navigation-residual-evidence): both platforms
verified contextual Back, forced replacement without stale Timing/Map data, and two published races. Android used
Weekend because Season still reported HTTP 403. At that checkpoint Windows Season Detail Back retained the viewport,
not row focus. The [2026-12-22 Windows fix](agent/findings.md#2026-12-22--windows-season-detail-back-keyboard-focus)
restored keyboard focus to the same race action without moving the viewport. Android Season Detail Back was initially
blocked by HTTP 403; the 2026-12-25 honest User-Agent fix resolved direct Jolpica access and Android Season Detail Back
returned with scroll/bounds preserved, future rows showed `Race details publish after the race starts.`, and TalkBack
pipeline evidence was partial. Later Windows checks verified exact Results focus on Back from both Timing and
[Replay Map](agent/findings.md#2026-12-31--windows-results-replay-map-back-focus). The separate Results → Weekend
Back still focused Open Navigation, despite preserving the source row bounds. Neither is native speech evidence.
The clock-shifted Android observation does not
satisfy Ticket D's no-clock-change and positive request-trace requirements. The future-round
guard (`SeasonHubViewModel.TryOpenRaceDetailsAsync`) is covered deterministically by
`SeasonFutureRaceDetailsShowReasonAndDoNotOpen` in `tests/ResultsSelectionChecks/Program.cs` (visible reason, zero
detail opens). See the [2026-12-25 reconciliation](agent/findings.md#2026-12-25--ledger-and-future-round-guard-reconciliation)
and the [unblock wave](agent/findings.md#2026-12-25--unblock-wave-honest-user-agent-populated-android-states-notifications-navigation).

### T.9 Critical UX and race context

Owner requirements recorded 2026-12-19. **All six items were implemented; the verification limits below are recorded honestly.** See the
[Windows and Android baseline](agent/findings.md#2026-12-19--critical-ux-baseline). Checkboxes are acceptance gates,
not implementation claims. Start with shared race identity so the screens do not each build their own picker or
infer the race from whichever replay happens to be loaded. Prioritize a verified vertical slice over a redesign.

1. **One selected race, changeable from every screen.**
   - [x] Make **Change race** available from every screen on Windows and Android. Show the selected event and year
     consistently on race-specific screens. Keep race identity separate from the selected session and replay state:
     an upcoming race, an archival race without telemetry or a failed replay load is still a valid selection.
   - [x] Apply it to Weekend, Pit Wall, Timing, Track, Results, Strategy, Compare, Paddock and race-specific Archive
     detail. Switch between two races from more than one screen, including Track and Results, then navigate and
     go Back. Every race-scoped view must show only the selected race's data or a clear unavailable state, never
     old rows, artwork or late responses from the previous race. Archive search, News, Settings and other
     non-race-specific content can still offer the picker without filtering or changing their unrelated data.
   - [x] Track follows the selected event even if the existing atlas is on another circuit, a different season or
     a repeated venue. Use the exact matching recording for car markers; show only verified geometry or an explicit
     unavailable state when there is no replay. Keep independent browsing explicitly labelled **Circuit atlas**.
2. **Pit Wall: unmistakable race and real playback controls.**
   - [x] Put the published race, season, session and replay state in a readable header above Timing/Focus on phone
     and desktop. Fix the layout so the table cannot cover this header. Loading, failed replacement and ended
     states stay distinct. Keep artwork optional and tied to the same race; clear old context immediately.
   - [x] Add visible **Pause** and **Resume** while playback is available. Pause stops the shared replay clock and
     holds the recorded frame; Resume continues the same recording from that point without fast-forwarding, even
     after switching tabs. Test pause during pacing, resume, natural end and race change while paused. An ended
     clip is not a full race. Do not fetch a new recording just to resume or invent telemetry.
   - [x] Add in-app **How to read Pit Wall** help and descriptive accessibility labels. Explain session and replay
     state; weather and race-control timestamps; cars sampled, fastest sampled car in the current snapshot, DRS
     active count and recorded window length; each timing column (position, driver/team mark, leader gap, interval
     to the car ahead, compound and tyre age in laps, sectors, speed and gear); and the Focus readouts and full-window
     speed trace. Define all sector colors in text: best, within 0.3 s of best, slower, missing. Explain dashes and
     unknown values, and label session classification separately from replay-frame telemetry. Make **Timing**,
     **Focus**, **News** and **Media** clear as section choices, not timing metrics.
3. **Paddock: standings at the selected point in time.**
   - [x] Replace `title P14` with **Championship rank: 14th** (with points and the standings date or event).
     Display roster order by points from the most recent published championship snapshot at or before the selected
     session time. For equal points use published rank; do not make up championship tie-breaks or rank unlisted drivers.
     (2026-12-19: `PaddockStandings` owns the format and ordering; `ChampionshipSwing.Describe` now also says
     `Championship rank: Nth` (legacy, no production caller). Session classification excludes Sprint Qualifying/Shootout;
     measured OpenF1 `championship_drivers` is race-session only, so sprint sessions do not query it — a round-1 sprint
     falls back to the prior-season final table and later sprints report standings unavailable. `PaddockStandingsTests`
     pins classification, ordering, prior fallback and late-revision predicate; the view-model guards are code-reviewed
     (no App test project).)
   - [x] At the start of the championship, before the first points-scoring result is published, use the prior
     season's final standings and label their year clearly. Keep current-season rookies and other unranked drivers
     below ranked drivers. Once points are available, use current-season points, not car number or today's standings.
     Do not show the selected race's eventual points during a replay of an earlier moment. If the correct snapshot
     is missing, label standings unavailable and keep unranked roster rows accessible. Test ties, opener, first
     sprint, an old event versus the current table, and selection changes during a standings load.
4. **Archive: use matching results already available.**
   - [x] Open race details from a verified local or other approved source when it already has the requested data;
     do not require a Jolpica calendar lookup or fetch the same results again. Match the event before using provider
     results, not by sharing an unverified round number. Attribute the source and use Jolpica only for data not
     otherwise available. Test an exact match with zero Jolpica calls, partial coverage and a wrong-event candidate.
     The current bundled F1DB index contains race winners, not full classification, so it is not sufficient by itself.
5. **Season and Weekend: readable status.**
   - [x] Season: replace the bare bottom status text with a readable status area that separates routine info from
     loading, success and failure. Keep source credit visible, put routine timezone info next to the schedule and
     make replay feedback obvious without clipping on a small phone.
   - [x] Weekend: replace the empty red blocks with plain-language session states such as **Next session**,
     **In progress**, **Results pending** and **Completed**; no blank badge and no color-only meaning. Test more than
     one phase. A current or completed session must not say **NEXT**.
6. **All buttons and continuous UI review.**
   - [x] Add a consistent visible highlight for keyboard focus and pressed feedback to every app-owned button and
     button-like action, including icon actions, links, filter chips and navigation actions. Keep platform focus cues
     where they work, distinguish selected and disabled states, and avoid layout shifts. Audit both light and dark themes.
     (2026-12-19: shared implicit `Button`/`ImageButton` visual states applied on palette changes; selected/pressed fills
     use white text in both themes after the light capture caught dark-on-red contrast. Verified Windows dark
     (`%TEMP%/f1-ux-2026-12-19/win-focus-section2.png`) and light keyboard focus (`windows-light-focus.png`), Android light
     pressed (`android-light-section-pressed-fixed.png`) and 1.3× layouts (`android-130-*.png`). Scope limit: Grid
     `TapGestureRecognizer` navigation rows (More/Season/Archive/Standings) do not receive the shared visual states and
     rely on platform feedback; Android touch mode does not expose keyboard focus (`ui focus` succeeds but native
     `focused=false`).)
   - [x] Use **UI UX Pro Max + Ailoha** for a repeatable screen-by-screen review on Windows and Android. Inventory all
     reachable destinations, not only the tabs; exercise changed interactions and capture and inspect screenshots in
     both themes, including narrow/mobile layout, large text and keyboard focus where supported. Add a reusable local
     walkthrough and rerun it after relevant changes. Record scenario, platform, screenshot and unresolved issues;
     a build or one platform alone does not close a UI gate. Keep Ailoha Debug-only.

### T.10 Full frontend-design review and performance validation — closed 2026-12-19

Owner requested a full `frontend-design-review` pass plus a measured `analyzing-dotnet-performance` pass. Neither is a
build-only gate: every UI finding needs a real screenshot/state and every performance claim needs a smoke or benchmark
run. Use the MAUI/C#/Skia implementation in this repo; do not import web-only Figma, Storybook, CSS or ARIA steps from
the review skill.

1. **Full `frontend-design-review` Mode 1 audit.**
   - [x] Inventory every reachable screen and its loading, empty, unavailable/error and populated states on Windows and
     Android. Capture settled Ailoha screenshots in light and dark themes, at narrow/mobile width and 1.3× text; on
     Windows also capture keyboard focus and held-pressed states for buttons, icon actions, links, chips and navigation.
     (2026-12-19: 14 routes captured per platform in light (`%TEMP%/f1-review-current/nav-*.png`, `win-nav-*.png`), plus
     prior dark shell captures, Android 1.3× main tabs (`android-130-*.png`) and representative
     loading/empty/unavailable/error/populated states (Facts loading + 403, Standings/Pit stops 403, Archive
     blocked-with-rows, Pit wall ended/paused, empty News). Windows light focus + Android light pressed captured;
     Archive race detail and Driver/Team/Circuit sheets were not individually captured because provider data is blocked
     on this device (their unavailable/403 state is represented); Windows held-press and dark child recaptures remain
     documented depth notes.)
   - [x] Review each screen against all three pillars — **Frictionless Insight to Action**, **Quality is Craft**, and
     **Trustworthy Building** — plus design-token/theme consistency, contrast, focus visibility, target size, error
     transparency and race/session identity. Record findings as blocking/major/minor with platform, scenario, screenshot
     path, file/line and a concrete fix; keep unresolved issues visible instead of reporting a clean pass. (2026-12-19
     partial pass: 7 major + 5 minor issues recorded in `findings.md#2026-12-19--full-frontend-design-review-pass-partial-evidence-gate-open`;
     Android dark captured; child pages, full focus/pressed and all loading/error states remain review-depth notes.)
   - [x] Fix blocking and major findings, then rerun the affected screens on both platforms. Record before/after evidence
     and update the reusable walkthrough. A pass on one platform or a build alone does not close this gate. (2026-12-19
     fix pass: Season wording/pluralization + hero, Results wide/narrow clipping, Pit Wall wrapping, Facts/News empty
     loading status and Facts header padding fixed and re-captured; theme-switch stale header chrome and Android Track
     unlabeled markers and date-locale consistency fixed in the second pass; remaining minors are recorded.)

2. **Measured `analyzing-dotnet-performance` audit.**
   - [x] Run the standard/comprehensive anti-pattern scan over the hot paths: timing-frame parse, snapshot store, ring
     buffer, payload cache, replay tick and pause state, timing/track/compare/lap-chart renderers, race selection and
     Archive/cache reads. Report exact scan counts, severity and file/line; do not flag non-hot-path LINQ or propose
     speculative micro-optimizations without measurement. (2026-12-19 final scan: zero default-culture/allocating
     `IndexOf`/`StartsWith`/`EndsWith`/`Contains` calls without explicit `StringComparison`, zero `Substring`, zero
     `ToLower()`/`ToUpper()`, zero chained 3× `Replace`, zero `new Regex`; 13 `[GeneratedRegex]`; 136 LINQ chain calls
     mostly in cold loaders; 1 `static readonly Dictionary` vs 4 `FrozenDictionary`; 92/93 classes sealed. Measured
     allocation candidates `TimingDataParser` and `LapChartRenderer` were fixed and guarded.)
   - [x] Run the existing smoke lanes and record the exact command and literal `Passed/Failed/Skipped`: Android
     `tests/F1App.UITests.Android` against the emulator and Windows `tests/F1App.UITests.Windows` through the WinCore
     Appium session. If an environment prerequisite is missing (emulator, Appium server/driver, unlocked desktop or
     `F1APP_EXE`), record the lane as blocked with the reason rather than substituting a build. (2026-12-19 Android
     smoke 3/3 passed; Windows smoke 3/3 passed after correcting the stale `CARS` header assertion to `DRIVER`.)
   - [x] Run the Release benchmark job (`benchmarks/F1App.Benchmarks`, short job, markdown/json exporters) and compare
     results and allocations with the recorded baseline. Treat a throwing benchmark or a ≥2× regression on a hot path as
     blocking; do not turn wall-clock CI into a hard gate. Record commands, results and any follow-up benchmark in
     `docs/agent/findings.md` and update `docs/agent/tasks.md`. (2026-12-19: 15 benchmarks completed, 0 errors; current
     numbers and all 3 allocation budgets are in [BASELINE.md](../benchmarks/F1App.Benchmarks/BASELINE.md); no ≥2×
     regression.)

3. **Evaluate xUnit for the UI test projects.**
   - [x] NUnit is acceptable for the two Appium UI lanes for now; keep it until a replacement is proven. Assess switching
     `tests/F1App.UITests.Android` and `tests/F1App.UITests.Windows` to xUnit: shared Appium session lifecycle
     (`[SetUpFixture]` / `[OneTimeSetUp]` → collection or class fixtures), per-test teardown, parallelization/ordering,
     and NUnit constraint assertions → xUnit assertions. If the one-session-per-lane model survives, migrate both
     projects and remove `NUnit`/`NUnit3TestAdapter` from `Directory.Packages.props`; otherwise record the concrete
     blocker and keep NUnit documented as the UI-lane exception. (2026-12-19: migrated both lanes to xUnit with a
     shared `ICollectionFixture<AppiumSession>`, per-test `IDisposable` reset/teardown, and `[Fact]`/`Assert.True`
     assertions; removed `NUnit`/`NUnit3TestAdapter` and refreshed both lock files. Android smoke 3/3 and Windows smoke
     3/3 pass on xUnit; full Android suite 6/6 after adding `timing.session` AutomationId and seeding a replay in the
     results-switch interaction test.)
