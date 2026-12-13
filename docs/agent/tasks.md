# Tasks

Open items from docs/plan.md (source of truth for detail and status):

- [ ] [§7.1 Dependency refresh](../plan.md#71-dependency-refresh--planned) — agent: see the
      [version matrix and evidence](../research/2026-12-12-dependency-refresh.md).
  - [x] 2026-12-12: inventoried direct NuGet pins, sampled transitives, and prepared both Worker upgrades.
  - [x] 2026-12-12: Jolpica Wrangler 4.173.1 manifest/lock; Node 24 locked install and audit (scripts disabled),
        17/17 tests, local Wrangler/workerd version checks. No Worker deployment.
  - [ ] Blacktop: fix Node 24 test invocation, then review the new workerd lifecycle approval before the bump.
  - [x] 2026-12-12: Android Release baseline restored; SDK 11.0.101 downloaded Crossgen2 11.0.1 via NuGet, and
        the Android build passed with ReadyToRun and zero warnings/errors.
  - [ ] NuGet: test the native SQLite repair first, then validate the proposed independent batches with
        platform locks and an all-transitive audit.

- [x] Plan 1: historical session picker — DONE 2026-11-21, tap a Season round card; build 0w/0e, walk clean
- [x] Plan 2 (core): Archive tab — DONE 2026-11-21. All races since 1950 + all-time win records (ADR-013, race_vault table, live sync verified: 1,147 races / 76 seasons). Still open: worm chart, stint matrix, normalised points.
- [x] Plan 3 (part): teammate head-to-head in the Paddock dossier — DONE 2026-11-22, 111 tests, live data verified. Open: season radar (must not invent axes), PU/penalty tracker (no open source).
- [x] Plan 4 (aerials): DONE 2026-11-28. The Track screen's Commons photograph now shows only aerial imagery whose
      file title names the venue — measured 12/26 circuits, 1 known wrong (Las Vegas → Speed Vegas Motorsports
      Park), user chose to keep it with the file title in the caption. Commons 429s at 1.2 s spacing; measured
      numbers in docs/agent/findings.md. Still open: corner metadata (blocked, needs hand curation).
- [x] Plan 5 (part): "on this day" — DONE 2026-11-22 on the Archive header, computed from the vault. Open: session notifications (needs platform permission plumbing), what-if championship calculator.
- [~] Plan 6: live timing — READY to capture, waiting on a session. The observer was exercised on 2026-11-28
      between sessions: negotiate 200, socket connected, subscribe accepted, and exactly one `{"type":6}`
      keepalive frame in 20 s — the connection path works and an empty capture outside a session is the correct
      answer. `tools/live-probe/probe.cs` runs the same call headlessly:
      `dotnet run tools/live-probe/probe.cs -- <file.jsonl> <seconds>`.
      NEXT: run it through Qatar Practice 3 (2026-11-28 14:30 UTC) and Qualifying (18:00 UTC), keep the capture,
      then either promote `TimingDataParser` to a real source or retire it as "shape never observed".
      The probe already prints the verdict (data arrived / hub silent / file not one-JSON-per-line), and all three
      paths were exercised today, so the decision needs no further tooling.
- [x] OpenF1 `championship_drivers` — DONE 2026-11-22 (Paddock dossier: title position, points, race swing)
- [x] OpenF1 `overtakes` — DONE 2026-11-22 (Results "N made, M lost")
- [x] OpenF1 `starting_grid` — DONE 2026-11-22 (Results "places ±N", resolved via the qualifying session)
- [x] OpenF1 `race_control` — DONE 2026-11-22 (Pit wall: 4 newest messages). Open: flag-first ordering, Timing tower
- [x] OpenF1 `session_result` — DONE 2026-11-22 (Results OFFICIAL column: points + DNF/DNS/DSQ)
- [x] OpenF1 `weather` — DONE 2026-11-22 on the Pit wall header (latest sample, 1 request/session)
- [x] OpenF1 "unused" endpoints — **this line was wrong**, corrected 2026-11-29: `session_result`, `starting_grid`
      and `overtakes` are all in use (`OpenF1Client` lines 75/93/104, drawn by Results as the OFFICIAL column, places
      ±N and overtake counts), `race_control` and `weather` are on Timing and Pit wall, `championship_drivers` feeds the
      Paddock dossier, `championship_teams` was closed as redundant with Standings, and `team_radio` stays out on
      licensing. Nothing here is open — the inventory in `docs/plan.md` §K.1 had it right and this list did not.
- [ ] §E regulations reading list — the research says it **builds** (fia.com answers 200 server-rendered, 88 PDF
      links, 2018–2027, titles/dates/links only, no licence found so no text). Next piece of the section; the pit-stop
      board beside it is done.
- [x] Desktop visual pass via `F1APP_SHOTS=1` screenshots — 8 defects found and fixed 2026-11-22
- [x] Phone visual pass — DONE 2026-11-29 (§S.1), in two rounds. Every destination captured at 1080×2400 @420 dpi in
      both themes; eight screens reviewed read-only (17 findings, 6 P1 fixed), 51 sub-floor type sites raised to the 12 pt
      floor, keyboard insets and a real fling verified. Defects it found and closed: unpainted pickers on five screens, a
      clipped Track headline, `no races match` over an empty archive, `THR`/brake as colour-only signals, the Compare
      chart drawing nothing, an HTTP status used as an explanation, and the Season picker as loose text.
      **Still needs a person:** TalkBack order and announcements.
- [x] Crash clicking the pit-wall NEWS tab — fixed 2026-11-22 (hidden Media CollectionView was being repopulated)
- [x] F1.com look and feel, phase 1 — palette, Barlow Semi Condensed (OFL), media catalogue, image resolver,
      credited cutouts/cars on Paddock, circuit card on the Season hero (2026-11-22)
- [x] F1.com look and feel, phase 2 (HUD hero) — DONE 2026-11-28. `WeekendSchedule.MeetingName` now carries the
      race's published name (the loader joins the cached meetings payload; it held "LOSAIL 2026" before),
      `SessionRequest.MeetingName` carries it to the replay, and the pit wall shows its circuit card above the
      header, collapsing to nothing when the name is unknown. Verified by screenshot: the Qatar card renders.
      Still open: per-row imagery in the 1 100-row Archive stays deliberately out (SDD ruling).
- [x] Ailoha agent set up (2026-11-28): package + `#if DEBUG` registration, AutomationIds on the pit-wall tabs
      and the season picker, verified by a real tap + screenshot
- [x] Ailoha on Android — VERIFIED 2026-11-28 on the emulator: agent on 9233 inside the device, driven from the
      host through `adb forward`, screenshot confirmed. Fixed on the way: a WinUI-only harness block that broke the
      Android compile, `EmbedAssembliesIntoApk` for hand installs, and the template's purple Android chrome.
      Open: the environment itself — `ANDROID_HOME` points at an empty SDK folder
- [ ] Ailoha CLI 0.2.4 `ui tree` / `ui query` return `[]` against this app while the agent's HTTP API works — retry
      after a CLI update; until then use `curl .../api/v1/ui/tree?depth=16`
- [x] Static event leaks — fixed 2026-11-22 (correction: this line stayed open after the fix). All 15 pages now
      call `Themes.RebuildOnChange`, which subscribes on `Loaded` and releases on `Unloaded`, and the pit-wall news
      handler is bound to the same lifetime. Verified by a Light/Dark theme flip with screenshots.
- [ ] Visual checks queued in docs/plan.md ("Visual checks queued") — icons on device, light-theme contrast,
      status spinner feel, Row vs Card, Archive scroll with 1,158 rows, bottom tab bar, light theme
- [x] Responsive layout for desktop + phone — DONE 2026-11-22 (ADR-017; Paddock, Track, Season, Archive, width-driven via WidthSwitch)
- [~] Plan A: native look-and-feel — DONE: platform navigation (TabBar/phone + flyout/desktop, ADR-014), `Surfaces.Row` flat list rows on Season/Archive/Facts. OPEN: ActivityIndicator progress, RefreshView, haptics, device verification.
- [x] Plan B (detail): per-race classification/qualifying/pit stops — DONE 2026-11-22, on demand (ADR-018)
- [x] Plan B (core): complete archive 1950→ — DONE 2026-11-21, winner-level vault synced + searchable. Still open: full per-race detail screens (classification/qualifying/pit stops).
- [x] Plan C (core): record book — DONE 2026-11-21 on the Archive screen (all-time wins, drivers + constructors). Still open: poles/podiums/fastest-lap records, circuit/season records, milestones, on-this-day.
- [ ] Plan D: replay fallback removal — code done 2026-11-21; open question: remove empty replay screens?
- [ ] Plan E: driver/team/car dossiers, fastest pit stops, car changes through a season, FIA regulations — PLANNED
      ONLY 2026-11-28, not started, own branch later. Detail and the per-field source verdict table in docs/plan.md
      §E. Order when it starts: research pass (background agent, `research` skill) → docs/research/*.md → vault pass
      for poles/podiums/fastest laps (blocked: Jolpica answered 502 to every path on 2026-11-28) → pit-stop boards
      from data already fetched → car/team pages last, since they may have no licit open source. RULE (2026-11-28):
      a screen whose dataset research cannot verify is NOT built — no placeholder screens, no "not available" page.
      The research document records each drop.
- [~] Provider fallback when OpenF1 is restricted mid-session — 2026-11-28: the capability matrix is measured and
      written (docs/plan.md §F). Done: the OpenF1-only screens now name the paywall and point at Archive → race
      detail instead of saying "unavailable" (OpenF1Access + 3 tests). Open, deliberately: a Jolpica-backed Results
      screen, which would duplicate the existing race detail with fewer columns.
- [~] Combine OpenF1 + Jolpica + Blacktop — 2026-11-28: seam built and verified live (docs/plan.md §H). Done:
      `SessionSlot` carries an optional key + `Source`, `TimetableComposer` falls back OpenF1 → Blacktop and reports
      `TelemetryAvailable: false`, `BlacktopClient` speaks to either the provider or a personal proxy, and the proxy
      Worker lives in `tools/blacktop-proxy` (9 policy tests + a live MISS/HIT check). Open: the screens still call
      `OpenF1WeekendLoader` directly; wiring them needs proxy base + token in `SecureStorage` and a Settings field.
- [~] One API over three providers — 2026-11-28: the Worker composes `/v1/weekend`, `/v1/calendar`, `/v1/race`,
      `/v1/standings` with per-source cache lifetimes and stale-serving on refusal; verified locally against the real
      providers (OpenF1 401 → Blacktop timetable; Jolpica calendar and classification). Deploy steps are parked in
      docs/deploy/blacktop-proxy.md. Open: the app still calls the providers directly — pointing it at the gateway
      needs a base address + token in settings, and the duplicated `PickMeeting` rule has to stay in step.
- [~] Plan C (poles): DONE 2026-11-28 — `JolpicaSeasonPolesClient` (paged, position 1 only), `season_poles` +
      `season_poles_sync` tables, `ComputeRecords` pole table, Archive section "MOST POLES · DRIVERS · SINCE 1994".
      Verified live: 2024 = 24 poles, 1992 = none (Jolpica publishes no qualifying before 1994). Open: podiums and
      fastest laps, ~385 requests / ~48 min once, to be done together because one pass yields both.
- [ ] Plan K: full endpoint coverage of OpenF1 / Jolpica / Blacktop (docs/plan.md §K). Step 1 done, next is the lap chart.
      Out of scope: other series, team radio (closed, ADR-009 host), every Blacktop hobby-tier endpoint (402), odds.
- [x] Plan K step 1 — endpoint audit, done 2026-11-28. `docs/research/2026-11-28-endpoints.md`: Jolpica `laps`
      (1 129 rows/race, 12 paged reads), `status` (136 statuses), `sprint` (200 with total=0 when absent), and the
      identity endpoints all answer 200; `championship_teams` is usable (11 rows); `team_radio` is closed.
- [x] Cancelled rounds shown as upcoming — fixed 2026-11-28. `OpenF1Meeting.IsCancelled` added;
      `OpenF1WeekendLoader` drops cancelled meetings before choosing the round, failing open if the meetings
      request fails. 2 new tests, suite 195 green, Windows build 0 errors / 0 warnings.
- [x] Plan K step 2 — Lap chart + fastest laps on Race detail, done 2026-11-28. `JolpicaLapTimesClient` (12 pages per
      race, progress-reporting), `LapChartBuilder` (pure), `LapChartCanvas` (colour *and* dash per line, three direct
      labels), button-driven because of the cost. Verified on 2024 Bahrain: 1 129 rows, 57 laps, VER 1:32.608.
      Suite 205 green, Windows build 0/0, format clean.
- [x] Plan K step 3 — Standings screen (season picker, drivers + constructors) and retirements by cause, done
      2026-11-28. `JolpicaStandingsClient` (2 requests per season, 2 pages for the status archive), reached from a
      Toolbar item on Facts. Verified: 2024 VER 437 pts, McLaren 666 pts; 15 524 finishes vs 10 811 retirements.
      Suite 214 green, Windows build 0/0.
- [x] Lap chart cached in `SqliteFactsCache`, done 2026-11-28. New `lap_charts` table (schema v5), `LapChartService`
      with a 24 h TTL caching the **read** (rows + codes) rather than the picture. Measured on 2024 Bahrain: cold
      67.7 s / 12 pages, warm 0.01 s, identical chart.
- [x] Per-season non-finishes by status, done 2026-11-28. `StatusSummary` (pure) over rows the season-results client
      already caches, so no new endpoint or table: 2024 cold 22.3 s (5 pages), warm 0.02 s. All-time `/status.json`
      read removed — a season picker must not show all-time numbers.
- [x] Plan K step 4 — conditions and race control on Timing, and a pit-stop board, done 2026-11-28. One shared
      `SessionContextService` for both screens; the board orders by pit-lane time, marks the quickest and explains a
      race with no stops. Found and fixed: `duration` is the whole stop (~24 s) and can be `m:ss.mmm`; ids were shown
      as names. Verified on 2024 Bahrain: 30 stops, all measured, quickest 24.069 s.
- [x] Plan K step 5a — identity research + driver career sheet, done 2026-11-28. `docs/research/2026-11-28-identity-sources.md`
      verified per field; `JolpicaDriverCareerClient` reads identity, wins and seasons in three unpaged requests, titles
      come from the cached champions. Page reached from a standings row. Verified: Verstappen VER #3, 75 wins, 12 seasons.
- [x] Plan K step 5b — team page and the name-lineage table, done 2026-11-28. `TeamLineages` has eight chains;
      `tools/lineage-check.cs` validates every id and era against the provider (and caught Jolpica listing 2006 twice,
      ids spanning unrelated eras, and overlapping ids). The page sums wins over the chain and reads titles from the
      cached champions. Verified: Aston Martin = Jordan 4 + Racing Point 1 = 5 wins. Suite 232 green.
- [x] Plan K step 5c — circuit page, done 2026-11-28. Resolved by race date (the app holds no Jolpica circuit id),
      identity in one read, winners from the cached circuit history, reached from a race detail's Toolbar item.
      Verified: Silverstone, 61 races, 34 winning drivers, Hamilton 9. Suite 235 green.
- [x] Plan K step 6a — career-results table on the driver sheet, done 2026-11-28. `JolpicaDriverCareerClient.GetResultsAsync`
      (paged, progress-reporting) + `DriverResultsService` (24 h cache, `driver_results` table, schema 6). Verified:
      Verstappen 254 races, cold 2.3 s / 3 pages, warm 0.01 s. Suite 237 green.
- [x] Plan K step 6b — pit-stop coverage audit, done 2026-11-28. Sampled 1950–2012 one round each: **no stops at all
      before 2011**, 45 in 2011 and 41 in 2012, every one with a duration; `m:ss.mmm` durations appear only in later
      seasons. The race screen now names the era ("the archive's pit-stop data begins in 2011") instead of a bare
      "not published", and the stops-without-times branch is kept as a guard.
- [x] Driver career results are a virtualised `CollectionView` (2026-11-28): 254–500 rows no longer materialise every
      row on open; the facts card is the list's header, because a list inside a ScrollView scrolls inside a scroller.
- [x] Corrected `StatusClassifier`: result rows say "Lapped", not "+1 Lap" (138 such rows in 2024 were being counted as
      retirements). 2024 now reads 425 classified / 54 not; both spellings pinned by tests.
- [ ] Fan out lanes E (circuit page), F (career results table), G (pit-stop coverage audit), H (reviewer on the five
      2026-11-28 commits) — WAITING ON A PI RESTART. `~/.pi/agent/extensions/subagent/config.json` holds
      `{"toolActivation": "dynamic"}` and `npm:pi-subagents` 0.90.0 is in `packages`; the tools are still absent from the
      running session (0 subagent calls in 1 665 tool calls). After restarting and resuming: call `subagents_enable({})`
      first, then spawn from `docs/agent/delegation.md`. If `subagents_enable` is still missing, set `toolActivation` to
      `"always"` in that config and restart again.
- [x] Reviewer pass over the 13 commits of 2026-11-28, done inline (no subagent available). Fixed: a reused
      `CollectionView` re-parented on every content rebuild, and schema migrations replaying an older destructive step on
      an additive bump. Two weak test assertions tightened.
- [x] Plan J second half — podiums and fastest laps, done 2026-11-28. Parsed from the `FastestLap` block already in the
      season-results payload; `season_results` schema 7; Archive shows both tables labelled with the first synced season.
      Verified on 2024: VER 14 podiums, NOR 6 fastest laps, 462/479 rows carrying the block.
- [ ] Optional: 1950→ classification backfill (~385 requests, ~48 min once) so the podium and fastest-lap tables cover
      the whole sport rather than the seasons someone has opened.
- [x] Country flag on every race, done 2026-11-28. `CountryFlags` holds only probed slugs (31 of 34 countries); Korea,
      Argentina and Morocco have no asset and draw nothing. Shown on the Archive row with the Formula 1 media credit.
- [x] Weather per race, done 2026-11-28. `RaceConditionsClient` resolves the session by date and summarises the latest
      sample; pre-2023 races read "weather begins in 2023" without a request, because OpenF1 throws for those years.
      Verified: 2024 British GP, 147 samples.
- [x] CI and alpha releases, 2026-11-28: `ci.yml` (build, tests, format, live-check compilation) and
      `release-alpha.yml` (Android APK, Windows zip, optional iOS simulator, GitHub prerelease). Version derived as
      `0.1.0-alpha.<run>`; documented in `docs/deploy/ci.md`.
- [ ] Watch the first `release-alpha` run: `dotnet workload install maui-android` on a preview .NET 11 SDK is the step
      most likely to need adjusting, and nothing has executed these workflows yet.
- [x] Documentation for a dual audience, 2026-11-28: root `README.md` (plain-English part, developer part, data sources,
      limits, links, credits), six new ADRs (020–025) for the decisions taken this session, and a full Mermaid data-path
      diagram in `docs/architecture.md`. README relative links verified; Mermaid not rendered anywhere yet.
- [x] PR gate + master release, 2026-11-28: `ci.yml` retriggered to `pull_request: [master]` (it had named branches that do
      not exist), `release-alpha.yml` retriggered on `push: [master]` and given a `test` job that every build job needs.
      Both parse as YAML; the job graph was verified from the parsed structure. Not executed by any runner.
- [x] Agent skills setup closed out, 2026-11-28: `gh` 2.106.0 installed, authenticated as aeleftheriadis (`repo` scope),
      `gh repo view` prints `aeleftheriadis/F1MauiApp` (default branch `master`). Four labels created, `wontfix` already
      existed. `issue-tracker.md`, `triage-labels.md` and the `AGENTS.md` block corrected from "install pending".
- [x] Crash traces + issue reporting, 2026-11-28: no telemetry SaaS (ADR-001 rules them all out; App Center is retired).
      Local `logs/app.log` excerpted by `CrashDigest`, prefilled GitHub issue by `IssueReport`, `ReportIssuePage` for the
      form. 265 tests, Windows MAUI build green, format clean. ADR-027.
- [ ] Unverified by a human: `ReportIssuePage` has compiled and is routed as "report" in `Secondary` + DI, but nobody has
      opened it on a device. The crash excerpt shown there has only been exercised through unit tests.
- [x] Sentry + services doc, 2026-11-28: ADR-028 accepts Sentry, correcting ADR-027's over-application of ADR-001 (a DSN
      is a public write key). Wired via AssemblyMetadata from the SENTRY_DSN secret, so a build without a DSN sends
      nothing; frames scrubbed, toggle in Settings. `docs/deploy/services.md` documents every service. 269 tests.
- [x] Personal Worker and Sentry DSN setup reported by the owner on 2026-12-06; no credentials inspected.
- [ ] Verify the hosted Worker: `/health`, a token-authenticated data route, and the optional app timetable path.
- [ ] Verify Sentry end to end: use a DSN-enabled build to confirm one crash arrives with scrubbed frames.
- [x] Cache rollout order agreed 2026-12-06: Jolpica-F1 first, OpenF1 later; F1 media stays hotlinked.
- [x] Jolpica pilot audience confirmed 2026-12-06: all alpha users.
- [x] [Jolpica alpha cache design](../superpowers/specs/2026-12-06-jolpica-alpha-cache-design.md) approved 2026-12-06.
- [x] [§G.1 Jolpica implementation](../superpowers/plans/2026-12-06-jolpica-alpha-cache.md) — 2026-12-06.
      Worker, opt-in app reads, attribution and stale status implemented. Six Worker tests and an outage fixture pass;
      the alpha origin remains unset.
- [x] §G.1 parallel local follow-up — 2026-12-06. Outage rehearsal integrated into the normal Worker suite (7/7);
      independent Worker review and device acceptance map recorded in [findings](findings.md#2026-12-06--parallel-jolpica-follow-up).
- [x] §G.1 Worker validation — 2026-12-06. `Retry-After` recognizes HTTP dates in UTC and rejects non-HTTP dates;
      the Worker preserves the last good calendar if the new payload has a missing or mismatched table season.
      Four focused checks failed before the fix; all ten Worker tests passed after it.
- [x] §G.1 refresh gate local design approved 2026-12-06: one internal Durable Object, payloads remain in KV.
- [x] [§G.1 refresh gate](../superpowers/plans/2026-12-06-jolpica-refresh-gate.md) — locally complete 2026-12-06.
      17 Worker tests, local Wrangler binding smoke and scoped re-review passed. Checked-in cron is disabled.
- [ ] §G.1 before real upstream: approve and verify a private, audited operator recovery procedure for a pending
      Durable Object claim. No automatic expiry or public reset. See [the runbook](../deploy/jolpica-cache.md#pending-refresh-recovery).
- [x] **Local Worker deployment — 2026-12-13:** both Workers deployed from Wrangler and passed the
      [hosted smoke checks](findings.md#2026-12-13--local-worker-deployment). Existing Blacktop auth and KV retained;
      Jolpica is reachable with empty KV and cron off. No authenticated Blacktop upstream check, alpha change or CI.
- [x] **Controlled local Jolpica refresh — 2026-12-13:** [real upstream rehearsal](findings.md#2026-12-13--controlled-real-jolpica-refresh-local-only)
      produced five valid snapshots from six GETs. Hosted egress and Durable Object recovery remain open.
- [x] **Seed hosted Jolpica KV — 2026-12-13:** [published five real snapshots](findings.md#2026-12-13--real-jolpica-snapshots-served-from-cloudflare)
      to the existing namespace and verified every route returned 200. No cron or app activation in this step.
- [x] **Enable Jolpica cron — 2026-12-13:** [registered `0 * * * *` UTC](findings.md#2026-12-13--hourly-jolpica-cron-enabled)
      on the existing Worker with no version change.
- [ ] **Step 2 — Confirm the first scheduled Jolpica fill:** the 16:00 UTC tick on 2026-12-13 logged three fetch
      failures. At 17:33 UTC, anonymous calendar returned 401; enrolled calendar and standings returned 404 cache
      miss. Get the exception names from Cloudflare Logs or a scoped live tail; do not dispatch the build before a
      fresh scheduled calendar returns 200. See [production evidence](findings.md#2026-12-13--jolpica-production-refresh-and-observability).
- [x] **Jolpica private-alpha access — local implementation, 2026-12-13:** added a fail-closed read gate and
      per-installation key in platform SecureStorage. [Unit, local Worker and Ailoha evidence](findings.md#2026-12-13--jolpica-private-alpha-access-local-implementation).
- [x] **Private-alpha HTTPS enrollment rehearsal — 2026-12-13:** verified authorized, revoked, missing and cleared
      key scenarios on Windows and Android Standings. [Evidence](findings.md#2026-12-13--private-alpha-https-enrollment-rehearsal).
      Staging keys were revoked and staging ingress disabled; no staging cron.
- [x] **Jolpica live deployment config and key runbook — 2026-12-13:** added
      `tools/jolpica-cache/wrangler.live.toml`; checked active bindings and the live trigger diff without deploying.
- [x] **Protected production deploy — 2026-12-13:** created the approved replacement production KV and deployed
      the guarded Worker at 100% on `f1app-jolpica-cache`; anonymous and wrong-key GETs returned 401.
- [x] **Node 24 Worker test compatibility — 2026-12-13:** replaced `Uint8Array.toHex()` in the Worker. All 20
      tests passed locally on Node 24.22.3 and 26.15.0. The replacement GitHub Actions Worker check passed and
      PR #22 merged to `master`.
- [ ] **Private-alpha post-deploy verification:** owner's key returned 404 with the empty production KV, confirming
      it passed the guard on the calendar route. Confirm a fresh hosted fill and valid-key 200 before retiring the
      disabled rehearsal Worker; investigate direct standings HTTP 403 before enrolling testers. See
      [the runbook](../deploy/jolpica-cache.md#3-verify-and-enroll).
- [ ] **Worker app attestation after Google Play distribution:** implement for both Workers when a real Play-signed
      candidate can prove app identity; no Windows/other-store exception. See the [access design](../superpowers/specs/2026-12-13-worker-access-design.md).
- [x] **Worker CI implementation — 2026-12-13:** added the Blacktop PR check and manual version-only deploy
      workflow on `feature/worker-ci-deploy`. Both Worker suites, 17 deployment fixtures, workflow lint and
      lockfile Wrangler dry runs passed. See the [implementation plan](../superpowers/plans/2026-12-13-worker-ci-deploy.md).
- [x] **Worker CI environment setup — 2026-12-13:** owner reports the GitHub environment setup is done. No hosted
      run has validated the credentials yet. See [CI setup](../deploy/ci.md#deploy-workersyml--on-demand-cloudflare-deploys).
- [x] **Worker CI PR — 2026-12-13:** pushed `fc4c361` and opened [PR #23](https://github.com/aeleftheriadis/F1MauiApp/pull/23)
      against `master`. Local Worker tests and workflow lint passed; hosted checks were pending at handoff.
- [ ] **Worker CI activation (owner):** PR #23 merged to `master`; separately approve the first hosted dispatch.
      Worker runtime secrets stay in Cloudflare.
- [x] **Jolpica Workers Logs configuration — 2026-12-13:** captured the dashboard setting in `wrangler.live.toml`;
      locked Wrangler dry run passed. GitHub has not deployed this checkout.
- [x] **Encrypted private-alpha implementation — 2026-12-13:** added a manual GitHub Actions workflow, tested
      preflight, and documented ciphertext-only packaging and the separately encrypted device key. The public
      release workflow and installed APK are unchanged. See the [CI plan](../superpowers/plans/2026-12-13-encrypted-private-alpha-ci.md).
- [ ] **Step 3 — Private app packages:** after Step 2 and PR merge, configure the GitHub `private-alpha`
      environment and `PRIVATE_ALPHA_AGE_RECIPIENT` variable; dispatch on `master`. No local MAUI builds.
- [ ] **Step 4 — Enroll and verify:** check the hosted packages on Windows and Android separately. Do not remove
      the installed APK; use a separate emulator if the signature differs. Record Ailoha evidence or the blocker.
- [ ] **Step 5 — Record the hosted build and enrollment:** link the actual run and platform evidence. The
      [runbook](../deploy/jolpica-cache.md#4-build-and-download-the-encrypted-private-alpha) is ready, not execution evidence.
- [ ] §G.1 broader staging and activation: the HTTPS enrollment rehearsal covered Standings on both clients and all
      three routes at HTTP level. Still verify Season and Archive → Race on both clients, stale-age/TalkBack,
      the other staged outage cases, private Release candidates, and hosted upstream reachability and quota before
      activation. See [the runbook](../deploy/jolpica-cache.md).
- [ ] Revisit OpenF1 schedule caching only after measuring the Jolpica pilot; historical replay is a separate decision.
- [x] Android build verified locally 2026-11-28: `dotnet build -f net11.0-android -c Debug` succeeds with 0 errors and
      produces `com.companyname.f1mauiapp.apk` + `-Signed.apk`, with `Sentry.dll` and the Android bindings packed in.
- [ ] iOS build cannot be verified on Windows (needs a Mac); it is only exercised by the optional `build_ios` path.
- [ ] Native Android crash frames — planned in `docs/plan.md` §S.2. `ScrubPaths` walks only `SentryExceptions[].Stacktrace.Frames[].FileName`; an NDK crash arrives via `debug_meta.images[].code_file` and `contexts.android`, neither of which it looks at. Induce one with `kill -11`, decide per field, pin with a native-shaped fixture.
- [x] Secrets doc widened, 2026-11-28: three stores documented separately — GitHub Actions (`SENTRY_DSN`, optional),
      Cloudflare Worker (`BLACKTOP_KEY`, `PROXY_TOKEN`, `BLACKTOP_CACHE` id), and API keys (none). Counts verified against
      the register rows rather than asserted.
- [x] Testing strategy + all three phases, 2026-11-28: research file with primary sources; benchmarks project (6 classes,
      CI artifacts, no gating); `F1App.Visuals` extraction (ADR-029) with 5 offscreen golden tests; Appium Windows project
      with 3 smoke flows and `AutomationId`s. 274 tests total. Verified: both test suites, app builds for windows+android,
      format clean on 4 projects.
- [x] All four surfaces converted, 2026-11-28: `TrackRenderer` and `CompareRenderer` added (the Pit-wall focus chart
      shares the latter instead of duplicating it), `SpeedTrace` moved to Domain. 13 visual tests, three goldens.
      Measured: track 408 µs / 3 KB, compare 1.85 ms / 1 KB, lap chart 2.37 ms / 9 KB.
- [ ] Untested by any golden: the *interaction* side (selecting a driver actually changing the trace, a tap opening the
      right race). Note the correction of 2026-11-29: the Appium lane **has** now run (Windows 3 flows, Android 3 flows),
      but neither suite touches a renderer or a selection — so this line stays open for its original reason, not for a
      missing lane.
- [x] Appium lane executed 2026-11-29: Appium 4.0.2 + **WinCore 4.1.5** (no WinAppDriver — that requirement belonged to
      the deprecated windows driver). 3/3 flows pass, 592 ms total. Found and fixed a real bug: `Report a
      problem` was missing from the desktop flyout, so it was unreachable on desktop.
- [x] The report form is automated — on Android, 2026-11-29, where the phone's `More` list carries `AutomationId`s. Still
      not automated on Windows: its flyout entry sits behind a group whose chevron the WinCore driver does not expose.
- [x] Measured optimisation, 2026-11-28: dash effects cached per series and colours moved to a stack span → lap chart
      9.05 KB → 7.19 KB allocated, time unchanged; goldens byte-identical. Marker array on the animated track map replaced
      by a reused buffer (unmeasured by nature: app-side). ADR-029 corrected: only the map animates, so only its 408 µs is
      a frame cost.
- [x] Android UI lane RUNS 2026-11-29: `tests/F1App.UITests.Android` (3 flows) passes on AVD pixel_7_-_api_36_0 with
      uiautomator2 10.4.1. Root cause of the earlier "startup crash" was Fast Deployment, not the platform — a Debug APK
      installed with bare `adb install` aborts with `Failed to initialize CoreCLR 80070002`. Use `-t:Install`.
- [x] Two Android bugs found and fixed by that lane: `HapticFeedback.Perform` threw a PermissionException (no VIBRATE
      declared) *before* navigating, so the whole More list was dead and the season hub reported "replay unavailable";
      fixed via `Services.Feedback.Click()`, which swallows the two expected exceptions. `VIBRATE` is deliberately **not**
      requested — the app gives up the buzz rather than the permission. Manifest no longer declares INTERNET twice.
- [ ] iOS UI automation is not attempted: Apple's `xcuitest` driver requires macOS.
- [ ] Accepted, not fixed: `android.permission.USE_BIOMETRIC` appears in the APK although nothing uses biometrics — it comes
      from `Xamarin.AndroidX.Biometric` 1.1.0.33, pulled in transitively by MAUI. Removing it with `tools:node="remove"` was
      considered and **declined 2026-11-29**: it is a manifest-merger override against a library's own manifest, silently
      breaks on an SDK/MAUI bump, and dresses an upstream issue up as a local decision. Evidence in `findings.md`.
- [x] Records backfill, 2026-11-29: podiums and fastest laps were already shipped (my earlier reading of the vault
      client missed `JolpicaSeasonResultsClient`); the gap was **coverage** — a season's classifications are cached only
      once something opens it. `SeasonRecordsBackfill` now fetches the missing seasons through the existing client and
      table, explicitly and resumably (303 pages, ~38 min at the gate), and the records view states "classifications
      cover N of 77 seasons" with a "Fill in the rest" action. 273 telemetry tests pass.
- [x] `championship_teams` closed as **no screen**: its only increment is a constructors' in-race swing that equals the
      sum of the team's two drivers' `session_result` points (11/11 teams, deltas summing to the race's 101-point pot).
      Evidence: `docs/research/2026-11-29-endpoint-closure.md`.
- [x] `§G` heading corrected: the proxy decision was never pending — it was built and never deployed or wired.
- [ ] Revisit `dotnet/maui-labs` when its packages leave prerelease — survey in
      `docs/research/2026-11-29-maui-labs-tooling.md`. Nothing to do today: the useful parts are the **accessibility
      skill** (meets the TalkBack gap) and **`Microsoft.Maui.Build.AppProjectReference`** (would kill the hand-probed
      artifact paths in the Windows UI test and in the release workflow's upload steps). Its DevFlow agent is **not**
      wanted: `Ailoha.Agent.Maui` already is this app's in-app agent, and two would be one too many. Adopt only on all
      four conditions in the doc, pinned to exact versions.
- [ ] §T (docs/plan.md): the three 2026-11-30 reviews' leftovers. §T.1 code completed below. Next review items: T.2 (Pit wall hero
      passes a circuit name to a GP-name catalogue — never matches), T.3 (labels revisited by T.8; do not rename a
      recorded replay screen to **Live**), T.4 (Facts toolbar has four items against a measurement taken at three), T.5 (no page sets
      `SemanticProperties.HeadingLevel`), T.6 (the two self-explanatory gates, Gate B needs people), T.7 (the rest).
- [x] [§T.1 implementation](../superpowers/plans/2026-12-06-fetch-result-nothing-published.md) — 2026-12-06.
      331 telemetry, 13 visual and 6 Android Appium tests passed; Windows/Android Release, four format checks and 10
      C# tools passed. No C# 204 references. See [evidence](findings.md#2026-12-06--t1-execution).
- [x] §T.1 Timing failure announcement — managed path verified 2026-12-12 with a fixture against the Windows app
      assembly. Each distinct terminal attempt returns its visible reason once, including identical retries.
- [x] §T.1 Ailoha visual acceptance — 2026-12-12: confirmed two settled no-GPS-samples failures and unchanged
      reopen on Windows Debug and Android Debug (Pixel 7 emulator). See [Timing evidence](findings.md#2026-12-12--timing-announcement-verification).
- [x] §T.1 Results selection acceptance — 2026-12-12: Windows and Android verified populated → unpublished →
      HTTP 404 → populated, plus cold no-timetable state. [Ailoha evidence](findings.md#2026-12-12--results-selection-acceptance).
- [x] §T.1 Results recovery — 2026-12-12: Reload retries an empty timetable even when the previous empty response
      is cached. Windows and Android: cold absence → native Reload → 22 recorded drivers without reopening.
      [Verification](findings.md#2026-12-12--results-reload-recovery).
- [x] §T.1 native TalkBack — 2026-12-12: the Pixel 7 clone spoke the same reason once for each of two failures
      and only the page title on unchanged reopen. [Recorded speech and assertions](findings.md#2026-12-12--native-talkback-acceptance).
- [ ] §T.1 iOS compile (agent): run on a host with matching Xcode and .NET for iOS workload; see the
      [CI compatibility blocker](../deploy/ci.md#ciyml--the-pull-request-gate). Android Release baseline passes.
- [x] 2026-12-12: [full two-platform Ailoha walkthrough](../research/2026-12-12-windows-android-ailoha-review.md) —
      14 Windows and 15 Android shell destinations plus three Facts child routes per platform; open gates in report.
- [x] 2026-12-12: Android now registers global routes once per app. On the Pixel 7 clone, OS text scale 1.0→1.3
      kept PID 3567; More → Facts → Standings and Back worked at 1.3×. Physical device not checked.
- [x] 2026-12-12: Results reports the actual outcome; Timing clears stale rows after a populated Race → failed
      Qualifying switch on both platforms. Local managed probe covers stale rows and identical retries. Usable
      Yas Marina Race replay moves real GPS markers on both targets. The full §T.8 handoff is separate.
- [x] 2026-12-12: sampled mixed palettes no longer reproduced through Light/Dark switches on Windows and Android;
      checked Settings, revisited pages and the Report form. System-theme changes were not part of this regression run.
- [x] 2026-12-12: sampled Windows picker values, Results status/cells, Android Weekend wrapping, and Android
      Facts overflow at 1.3× inspected. [Builds and Ailoha evidence](findings.md#2026-12-12--ailoha-regression-recheck).
- [x] 2026-12-12: Android Timing/Pit wall no longer split the sampled headings, two-digit positions or gap/interval
      values at 1.3×. Verified at 1.0× and 1.3× on the Pixel 7 emulator, with a Windows smoke check.
      [Before/after screenshots](findings.md#2026-12-12--android-timing-table-text).
- [x] 2026-12-12: Track names the recorded session on the replay map and identifies the atlas without replay cars.
      Windows and Android verified Yas Marina replay → Melbourne atlas → Yas Marina replay.
      [Ailoha evidence](findings.md#2026-12-12--track-replay-and-atlas-caption).
- [x] 2026-12-12: `SessionRunner` shutdown cancels and drains its load, tolerates repeated disposal, and declines
      queued replay requests. [Red/green probe and two-platform startup smoke](findings.md#2026-12-12--replay-shutdown).
- [x] **§T.8 Navigation UX static review — done 2026-12-06:** all four reviews synthesized into the
      [navigation report](../research/2026-12-06-navigation-ux-review.md): 22 pages, five journeys, ranked findings,
      platform-specific checks. Spec Kit is useful for acceptance scenarios, not audit evidence; no install.
- [ ] **§T.8 Navigation UX device baseline and design — one journey at a time (agent + user):** start with
      Weekend → Results → replay → Timing/Track. Then verify Archive, Standings, Pit stops/FIA, and Settings/Report.
      Walk on Android and Windows, with iPhone when available; separate prior evidence from current behavior.
  - [x] Journey 1 baseline — done 2026-12-06: [Android and Windows evidence](../research/2026-12-06-replay-navigation-baseline.md)
        confirmed misleading replay success, missing contextual handoff and stale Track art. The 2026-12-12 recheck
        verified real Race replay/markers via Results; it did not cover the planned handoff or return focus.
  - [x] Journey 1 Spec Kit pilot — done 2026-12-06: pinned CLI init and template resolver succeeded in temp; manual
        Specify draft only, no plan/tasks. Separate checklist requires a plan. Borrow acceptance format, no repo adoption.
  - [x] Independent replay review — done 2026-12-06 on retry after provider quota failure. Keep native shells, make
        replay state truthful first, carry typed slot context into separate page state, and render matching geometry.
  - [x] Scope selection — 2026-12-06: user chose Weekend **and** Season. Both keep native Shell and use distinct
        open/replay actions.
  - [x] Design builder check — done 2026-12-06: keep startup behavior; retain only the current ended replay's final
        snapshot; show replaced state on a superseded visit; allow a pinned clock only in an isolated native test build.
  - [x] [Design](../superpowers/specs/2026-12-06-weekend-season-navigation-design.md) approved 2026-12-06 (“go”).
  - [x] [Implementation plan](../superpowers/plans/2026-12-06-weekend-season-navigation.md) approved 2026-12-06 (“yes”).
  - [x] Reconciled the shared baseline on 2026-12-12: §T.1 status/Results/Android speech contracts are verified;
        iOS remains a separate compile gate. [§T.8 baseline reconciliation](findings.md#2026-12-12--t8-baseline-reconciliation).
  - [ ] Task 1: authoritative generation-bound replay state and coherent Timing reads; preserve shutdown, explicit
        readiness and TalkBack behavior. Add deterministic runner regressions first.
  - [ ] Task 2: guard atlas selection against stale artwork/completions, and bind contextual Track to the exact replay.
  - [ ] Task 3: typed Weekend → Results → replay Timing/Map, including native Back and focus on both platforms.
  - [ ] Task 4: separate Season race-detail and replay actions; verify the originating year/row and race identity.
  - [x] Journeys 2–5 protocol — done 2026-12-06: four agents prepared the [device checklist](../research/2026-12-06-navigation-device-checklist.md).
  - [ ] Run journeys 2–5 on devices serially after journey 1: Archive, Standings, Pit stops/FIA, Settings/Report.
  - [ ] Journey 3 prerequisite defect: `JolpicaStandingsClient` drops the driver's `SubjectId`; even published rows
        cannot open Driver Career. Capture baseline, add an ID assertion to the existing fixture and fix the mapping
        as an isolated change. Validate row activation and Back separately.

