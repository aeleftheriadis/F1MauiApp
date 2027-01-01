# TODOs

Active implementation and acceptance queue. Historical tool-specific plan checkboxes are not a second queue.

## Status Tags

- `[bug]` — eligible urgent defect; may omit spec and then uses `specs/TEMPLATE.md ## Testing Plan`.
- `[ready]` — eligible only with a non-draft linked spec.
- `[draft]` — not eligible until human-promoted.
- `[blocked]` — not eligible until reason resolved.
- `[in-progress]` — currently being worked.
- `[done]` — complete; include commit hash, and PR URL only if PR creation succeeds.

## Queue

- [done] Track stale-guard runtime acceptance

  - Spec: [`specs/006-track-stale-guard-runtime/spec.md`](specs/006-track-stale-guard-runtime/spec.md).
  - Scope: Hold Follow, start Circuit atlas, then complete the stale Follow load before releasing atlas.
  - Acceptance: Windows and Android each record a positive control, a late fault and a late success, with
    checkpoint traces and inspected Ailoha captures. No stale status, busy state, outline, artwork or redraw.
  - Closeout 2026-12-30 at `b55ab75`: all six scenarios passed. See the
    [Spec Kit tasks](specs/006-track-stale-guard-runtime/tasks.md) and
    [device evidence](docs/agent/findings.md#2026-12-30--track-stale-guard-runtime-acceptance).

- [done] Circuit venue location map

  - Spec: `specs/ready-circuit-location-map.md`
  - Scope: Make the venue coordinates on `CircuitRecordPage` tappable to open a Mapsui interactive map centred on the exact published coordinates, with an OpenStreetMap-attributed tile layer.
  - Acceptance: Confirm Mapsui/tile-source terms in research first; explicit entry only when coordinates exist; pan/zoom, pin, labels, exact lat/lon display; visible OSM attribution; loading/offline/error states; accessibility and light/dark themes; no invented coordinates and no API key; unit/VM plus Windows and Android Ailoha verification.
  - Implemented 2026-12-25: Mapsui.Maui 5.3.0 (MIT), OSM standard tiles with app User-Agent and 7-day BruTile cache, `VenueCoordinates` exact invariant formatting, `CircuitRecordPage` **View on map** only with published coordinates, transient `CircuitLocationMapPage` with labelled pin, Zoom in/out/Centre on pin, exact LAT/LON, visible OSM + Jolpica credits and `map ready · OpenStreetMap tiles` status.
  - Verified: Telemetry 529/529, Visuals 27/27, `ResultsSelectionChecks` 32/32; Windows/Android Release builds and Android Debug build/install 0 warnings/0 errors; Windows dark map screenshot (`%TEMP%/f1-map-verify/map9.png`) and Android light map screenshot (`%TEMP%/f1-map-verify-android/map.png`) at Yas Marina / Silverstone exact coordinates; measured OSM GET 200 PNG with app UA.
  - Android theme switch, offline tiles and map controls passed in [Spec Kit 003](specs/003-venue-map-acceptance/tasks.md).
    Windows [live theme](docs/agent/findings.md#2026-12-31--windows-venue-map-live-theme-switch) and
    [tile-host failure](docs/agent/findings.md#2026-12-31--windows-venue-map-tiles-unreachable) passed; iOS still needs macOS.
  - Notes: Planning artifacts added 2026-12-25; research at `docs/research/2026-12-25-mapsui-circuit-location.md`; absent coordinates mean no map.

- [done] Archive worm chart

  - Spec: `specs/ready-archive-worm-chart.md`
  - Scope: OpenF1 position-series read, grouping and accessible Race Detail **Position changes** chart.
  - Acceptance: Real samples only; 2023+ coverage label; unavailable states; focused tests and both builds.
  - Implemented 2026-12-25; merged in PR #52 (`0a9b403`): Race Detail section, pure series/renderer, tests, review passed with notes.
  - Android Ailoha 2026-12-25 observed 2026 Abu Dhabi R23 populated chart (22 drivers, 605 samples) and explicit unavailable copy on emulator-5554; fixed a bottom-scroll canvas/legend layout overlap found there.
  - Windows Ailoha 2026-12-25 (Debug exe with `F1APP_DATA_DIR` temp isolation) verified the populated chart/legend/status for 2026 Abu Dhabi R23 (`22 drivers · 605 samples`; `f1-win-verify/rd-09-ad85e20f0152.png`).
  - Closeout 2026-12-25: both platforms verified the main path. Android also passed pre-2023/401/429/empty/failed
    and mid-load switch in [Spec Kit 004](specs/004-device-fixture-unblock/tasks.md); Windows has not run those cases.
  - Notes: Converted from `docs/plan.md` §2 and `docs/agent/tasks.md`; placement decision 2026-12-25.

- [done] Decide Archive stint matrix

  - Spec: `specs/draft-archive-stint-matrix.md`
  - Scope: Decide whether Strategy's existing stint strips make an Archive matrix duplicate work.
  - Acceptance: Record the owner decision; only build the matrix if approved.
  - Closeout 2026-12-25: Strategy remains the single home for stint strips; no Archive matrix is added.
  - Notes: Blocked decision closed; see `docs/plan.md` §2.

- [done] Normalised points toggle

  - Spec: `specs/ready-normalised-points-toggle.md`
  - Scope: Re-score cached historical classifications under the documented current-points rule.
  - Acceptance: Pure tested scoring; coverage labels; no silent backfill; official data unchanged.
  - Implemented 2026-12-25; merged in PR #52 (`0a9b403`): Archive OFFICIAL/NORMALISED switch, pure `NormalisedPoints`, tests, review passed with notes; post-merge rank helper covered by tests.
  - Android Ailoha 2026-12-25 observed the OFFICIAL/NORMALISED switch, rule, explicit unavailable state (0 of 77 cached) and OFFICIAL restore on emulator-5554; after the honest HTTP User-Agent fix, populated NORMALISED totals were verified from 506 cached 2026 `season_results` rows (coverage 1 of 77 seasons / 23 of 1161 races; ranks Antonelli 411, Verstappen 321, Russell 260, Hamilton 256, Norris 251, Leclerc 228).
  - Windows Ailoha 2026-12-25 verified unavailable state and OFFICIAL restore, then populated NORMALISED after Paddock cached 506 rows (coverage 1 of 77 seasons / 23 of 1161 races; Antonelli 411, Verstappen 321, Russell 260, Hamilton 256, Norris 251, Leclerc 228; `f1-win-verify/run2-archive-normalised-populated.png`).
  - Closeout 2026-12-25: both Android and Windows Ailoha evidence captured; narrow/1.3× and toggle-while-loading edge states remain unexercised.
  - Notes: Decisions 2026-12-25 — 25-18-15-12-10-8-6-4-2-1, no fastest-lap point, cached Grand Prix classifications only (sprints excluded).

- [done] Paddock season profile (was season radar)

  - Spec: `specs/ready-paddock-season-radar.md`
  - Scope: Show at least three honest axes from cached classifications on the Paddock dossier.
  - Acceptance: No invented axes; unavailable data is omitted; accessible representation.
  - Implemented 2026-12-25; merged in PR #52 (`0a9b403`): classified finishes, top-10 points-finish rate and position-minus-grid delta from cached rows; tests and review passed with notes.
  - Android Ailoha 2026-12-25 observed the Season profile coverage/unavailable reason, then after the honest HTTP User-Agent fix populated 3 axes for Kimi Antonelli (23 races through round 23; 22 of 23 classified 95.7%; 21 of 22 points-finish 95.5%; -1.1 places grid-to-finish) on emulator-5554.
  - Windows Ailoha 2026-12-25 verified populated 2026 Max Verstappen axes (23 races through round 23, 19 of 23 classified 82.6%, 19 of 19 points-finish 100%, -3.1 places; `f1-win-verify/paddock-04-max.png`) after the initial unavailable state.
  - Closeout 2026-12-25: both Android and Windows populated/unavailable evidence captured; cold/all-retirement/grid-missing and stale-read variants remain unexercised edge cases.
  - Notes: Converted from `docs/plan.md` §3.

- [blocked] Session notifications

  - Spec: `specs/ready-session-notifications.md`
  - Scope: Opt-in local reminders 15 minutes before published sessions, with platform permissions.
  - Acceptance: Real times only; denied/revoked permission safe; stale/cancelled reminders removed.
  - Implemented 2026-12-25; merged in PR #52 (`0a9b403`): Android `AlarmManager` scheduler/restore receiver, Settings opt-in, pure 15-minute calculator and tests; post-merge Settings-appear status refresh added; Windows documented unsupported; review compliant.
  - Android Ailoha 2026-12-25 exercised off/on/off, POST_NOTIFICATIONS prompt, denial, grant, no-upcoming-session status and post-revocation relaunch status; after the honest UA fix and clock moved to 2026-12-05, exact/alarm fallback, 3 real alarms, scheduled delivery (`Session reminder: Practice 3`), cancellation, changed-timetable removal, reboot restore and timezone restore were verified with real published times; emulator restored to real host clock.
  - Blocked: OS-notifications-disabled-with-permission branch (Android 16 toggle revokes POST_NOTIFICATIONS; AppOps UID ignore did not flip `AreNotificationsEnabled()`) and app-specific TalkBack notification speech remain open. Windows isolated Ailoha captured the disabled unsupported state (`f1-win-verify/settings-00.png`).
  - Notes: Converted from `docs/plan.md` §5.

- [done] What-if championship calculator

  - Spec: `specs/ready-what-if-championship-calculator.md`
  - Scope: Simulate remaining-round finishing positions over cached standings.
  - Acceptance: Clearly labelled simulated view; pure tested arithmetic; reset; no network or writes.
  - Implemented 2026-12-25; merged in PR #52 (`0a9b403`): Standings **What if? (simulated)** transient page, pure projection, cached calendar rounds, tests, review compliant.
  - Android Ailoha 2026-12-25 observed the Simulated page heading/rule and explicit unavailable state on emulator-5554; after the honest UA fix and real 2026 standings/calendar loaded, populated R23 Abu Dhabi picker, Antonelli P1 `442→467 (+25)`, Verstappen P2 `341→359 (+18)`, partial `2 of 25`, Reset and R22/R23 assignment persistence were verified (clock-shift provenance caveat in findings).
  - Windows Ailoha 2026-12-25 verified populated Standings (25 drivers/11 teams) and the explicit complete-season What-if state (`Simulated unavailable: no remaining rounds in 2026: the cached calendar has no future race`; `f1-win-verify/run2-whatif.png`).
  - Closeout 2026-12-25: Android populated assignments/reset verified with clock-shift caveat; Windows complete-season unavailable verified; Windows populated remaining-round simulation still needs a future calendar/clock shift.
  - Notes: Converted from `docs/plan.md` §5.

- [blocked] Live timing capture and parser decision

  - Spec: `specs/draft-live-timing-capture.md`
  - Scope: Capture a real live-session frame fixture; promote `TimingDataParser` or retire it.
  - Acceptance: Real capture or documented retirement; opt-in default off; no invented frames.
  - Notes: Blocked until a live session is available; see `docs/plan.md` §6 and `docs/agent/tasks.md`.

- [done] Windows UI interaction coverage

  - Spec: `specs/ready-windows-ui-interaction-coverage.md`
  - Scope: Add WinCore Windows tests for Results replay selection and Archive search/segment interactions.
  - Acceptance: Deterministic selectors; no live-provider dependency where avoidable; Android stays green.
  - Implemented 2026-12-25; merged in PR #52 (`0a9b403`): three Windows interaction flows and test-only AutomationIds; post-merge selector hardening; both UI projects compile; review OK with notes.
  - Android UI suite 2026-12-25: 7/7 passed on emulator-5554 (first run 6/7 due OpenF1 429 on session 11429; rerun 7/7; rerun after honest UA fix also 7/7).
  - Windows Ailoha/WinCore 2026-12-25 (Debug exe with `F1APP_DATA_DIR` temp isolation): **7/7 passed in 29 s** after fixing the interaction helper to use the flyout group + destination tab strip and the first replayable session, and adding the desktop tab `Title`. The first unisolated launch appended 482 bytes to the owner Ailoha log; debugging file logging is disabled under the override and subsequent owner snapshots stayed byte-for-byte unchanged.
  - Closeout 2026-12-25: full Windows suite **7/7**, Android suite **7/7**.
  - Notes: Converted from `docs/agent/tasks.md` UI-lane gap.

- [done] Controlled Track late-photo evidence

  - Spec: [Late-photo evidence and guard review](specs/ready-track-late-photo-cancellation.md).
  - Closeout commit: `a9e407d`.
  - Evidence: At `49f8f90`, the gated Montréal → Monte Carlo switch passed on Windows and the Android emulator:
    no stale photo, credit or canvas-triggering notification; busy/status stayed with Monte Carlo. The picker
    guards are unchanged at `8ef3617`; no product change was needed for this case.
  - Remaining [runtime scenarios](specs/ready-track-late-photo-cancellation.md#acceptance-criteria), not missing guard
    implementation: page/view-model guards and the stale-outline managed check landed 2026-12-25.
    [Spec Kit 006](specs/006-track-stale-guard-runtime/spec.md) verified the Follow → Atlas overlap on both platforms;
    it did not cover the separate picker and auxiliary-request cases in the late-photo spec.

- [done] Replay tick benchmark

  - Spec: [Replay tick evidence](specs/ready-replay-tick-benchmark.md).
  - Closeout commit: `1aa0559`.
  - Evidence: The Windows Release Timing dispatcher measurement at `49f8f90` used real Yas Marina frames;
    both saved CSV summaries match the baseline. The probe applied to a disposable copy, and the current benchmark
    project built. The saved 2026-12-20 BenchmarkDotNet log shows 15/15 passed. See the
    [T.8 closeout](docs/agent/findings.md#2026-12-22--replay-tick-evidence-closeout).
  - Limits: The current BenchmarkDotNet short suite was rerun on 2026-12-25 (`0a9b403`): 15/15 executed, 0 errors, exit 0,
    184.93 s; allocations match the baseline, while `WriteThenReadHit` wall time was noisy (11,721.1 µs vs 5,044.2 µs
    baseline, SQLite file I/O). No fresh app measurement, frame paint, Android timing, optimisation, or wall-clock CI gate.

- [blocked] Navigation residual evidence

  - Spec: `specs/ready-navigation-residual-evidence.md`
  - Scope: Close T.8 remaining evidence: forced replaced state, Back/focus/scroll, Android clean Season, future-row guard, two-race walkthrough.
  - Acceptance: Separate Windows/Android evidence; fix defects found; add tests where seams allow.
  - Evidence: [Windows and Android follow-up](docs/agent/findings.md#2026-12-21--contextual-navigation-residual-evidence)
    verified forced replacement, contextual Back and two recorded races. The Windows pre-fix state preserved the
    viewport but lost row focus. The [2026-12-22 Windows retest](docs/agent/findings.md#2026-12-22--windows-season-detail-back-keyboard-focus)
    confirmed that Chinese GP Detail Back restored keyboard focus to `season.details.R02` without moving the viewport.
    Future-round reason and zero detail-open behavior is covered deterministically by `SeasonFutureRaceDetailsShowReasonAndDoNotOpen`.
    Android Ailoha 2026-12-25 observed Track atlas entry and the Android UI suite passed 7/7 on emulator-5554. After the honest User-Agent fix, Android Season Detail Back returned to Season with R01/R02 bounds preserved (`unblock-21`/`unblock-22`), and future-row device capture (cached 2026 calendar, clock temporarily 2026-03-01) showed `NEXT RACE`/`IN 13d` rows and the visible `Race details publish after the race starts.` reason without opening details (`unblock-23`/`unblock-24`).
  - Windows Results → Timing → Back subsequently restored exact-link focus in a
    [red/green WinCore check](docs/agent/findings.md#follow-up-on-the-two-unverified-items--2026-12-26-evening).
    [Windows Map-link focus passed](docs/agent/findings.md#2026-12-31--windows-results-replay-map-back-focus) as well.
    Weekend-row focus, native speech and real-clock future-row traces remain open; the latter needs a published
    Jolpica Season row ([readiness check](docs/agent/findings.md#2026-12-30--backlog-unblock-check)).

- [done] Self-explanatory Gate A audit

  - Spec: `specs/ready-self-explanatory-gate-a.md`
  - Scope: Run the mechanical 15-destination Gate A comprehension audit and fix failing intro/source copy.
  - Acceptance: Per-destination pass/fail with platform and screenshot/evidence; both platforms where available.
  - Verified: [Gate A readout](docs/agent/findings.md#2026-12-20--gate-a-first-screen-comprehension) covers all 15
    Android and 14 Windows destinations and documents offline/blocked states and narrow Android chrome issues.
  - Notes: Gate B remains human-only; native speech was not tested.

- [done] Document OpenF1/Jolpica round-number seam

  - Spec: `specs/ready-round-number-seam.md`
  - Scope: Add a seam note/guard so provider round numbers are never passed across without date verification.
  - Acceptance: Comment plus regression guard; no behavior change to verified calendar matching.
  - Verified: 435 Telemetry tests passed, including `Reconcile_MatchesOnDateNotOnNameOrMeetingKey`.
    Windows and Android Release builds and both format checks passed. See `docs/plan.md` §T.7.

## Blocked decisions and external acceptance

- [done] Decide replay-only screen navigation when replay cannot load

  - Spec: —
  - Scope: Product decision: remove replay-only screens from navigation or keep them with explicit empty states.
  - Acceptance: Record the owner decision; apply only after approval.
  - Closeout 2026-12-25: decision is already recorded in `docs/agent/tasks.md` (Plan D): keep Timing/Compare/Pit wall with explicit unavailable states; no empty/simulated replay screens and no deletion.
  - Notes: Reconciled with `docs/plan.md` §D; no code change.

- [done] Decide Jolpica-backed Results fallback

  - Spec: —
  - Scope: Decide whether Results should fall back to Jolpica classification when OpenF1 is restricted.
  - Acceptance: Record the product decision; do not duplicate Archive race detail unless approved.
  - Closeout 2026-12-25: Race-only fallback implemented. When OpenF1 returns `401` for a Race session, Results maps the weekend back to the date-verified selected `(season, round)` and fetches Jolpica classification only (no qualifying/pit-stop requests). Rows show position, driver code, constructor, points, status and places; unavailable timing columns render as `—`; status names `Jolpica classification · OpenF1 restricted`. Practice/qualifying stay on the OpenF1-only signpost. Archive remains the full classification/qualifying/pit-stop detail screen.
  - Verified: Telemetry 528/528, Visuals 27/27, `ResultsSelectionChecks` 30/30 (restricted Race and Practice controls),
    Windows Appium 7/7, Windows/Android builds clean. On 2026-12-30 both platforms passed the device Race fallback
    and Practice control with the Debug HTTP fixture. [Evidence](docs/agent/findings.md#2026-12-30--results-race-fallback-device-acceptance).
  - Notes: Source `docs/plan.md` §F and `docs/agent/tasks.md`. Correction 2026-12-25: direct Jolpica is no longer 403 after the honest User-Agent fix; the decision is now whether Results should optionally use Jolpica when OpenF1 is restricted, not a 403 workaround.

- [blocked] Decide Worker aggregate adoption

  - Spec: —
  - Scope: Decide whether Weekend/Results/Calendar/Standings should consume the Worker `/v1/*` aggregates.
  - Acceptance: Record architecture decision including stale handling and duplicated meeting-selection rules.
  - Notes: Source `docs/plan.md` §H/§I and `docs/agent/tasks.md`. Blocked on architecture decision.

- [blocked] Decide public Worker access and 403 policy

  - Spec: —
  - Scope: Owner decision on public Worker access and direct Jolpica `403` behavior.
  - Acceptance: Record the decision; preserve anonymous/private boundaries and no credential leakage.
  - Notes: Source `docs/research/2026-12-19-jolpica-403-handling.md` and `docs/agent/tasks.md`. Blocked on owner decision.

- [blocked] Worker app attestation (Play Integrity)

  - Spec: —
  - Scope: Plan server-verified app identity after a real Play-signed candidate exists.
  - Acceptance: Real Play candidate and verifier evidence; no Windows/other-store exception invented.
  - Notes: Source `docs/superpowers/specs/2026-12-13-worker-access-design.md` and `docs/agent/tasks.md`. Blocked on Play distribution candidate.

- [blocked] Approve Jolpica refresh operator recovery procedure

  - Spec: —
  - Scope: Review and approve the Durable Object pending-claim recovery procedure in the runbook.
  - Acceptance: Owner-approved runbook; no automatic expiry or public reset.
  - Notes: Source `docs/deploy/jolpica-cache.md#pending-refresh-recovery` and `docs/agent/tasks.md`. Blocked on owner approval.

- [blocked] Verify owner-provided GitHub Actions secrets and variables

  - Spec: —
  - Scope: Verify `JOLPICA_ALPHA_KEY`, `PRIVATE_ALPHA_AGE_RECIPIENT`, `JOLPICA_WRITER_KEY`/`JOLPICA_ACTIONS_REFRESH_ENABLED` and deployment environment secrets.
  - Acceptance: Values stay in the approved stores; no values printed or written to the repo.
  - Metadata verified 2026-12-25 via GitHub API without values: `JOLPICA_ALPHA_KEY` in `private-alpha`, `JOLPICA_WRITER_KEY` in `jolpica-refresh`, `PRIVATE_ALPHA_AGE_RECIPIENT` and `JOLPICA_ACTIONS_REFRESH_ENABLED` as repo variables, `CLOUDFLARE_*` in both deployment environments, `SENTRY_DSN` as repo secret; `JOLPICA_CACHE_ORIGIN` intentionally absent. Latest private-alpha, release-alpha and jolpica-refresh runs succeeded.
  - Owner review needed: repo-level `PROXY_TOKEN` and `JOLPICA_ALPHA_KEY_DIGESTS` and duplicate repo `CLOUDFLARE_*` exist despite docs saying Cloudflare/owner-only; do not delete without approval. Cloudflare/local values and authenticated checks remain unverified.
  - Notes: Source `docs/agent/tasks.md`; several are recorded as already set. Blocked on owner/hosted value verification.

- [blocked] Broader hosted Worker verification follow-ups

  - Spec: —
  - Scope: Owner/external checks for staged outage cases, stale-age/TalkBack behavior, private Release candidates and hosted upstream reachability/quota.
  - Acceptance: Record actual hosted evidence or explicit unavailable reason; do not claim local checks as hosted.
  - Public boundary recheck 2026-12-25: jolpica-cache `/v1/2026/calendar` returned 401 anonymously; blacktop-proxy `/health` returned 200 and `/v1/weekend` + `/f1/events` returned 401 `unauthorized` — matches the documented anonymous boundary.
  - Still blocked: authenticated/enrolled 200, Cloudflare secrets, staging/outage/stale-age/TalkBack/private Release and upstream quota checks.
  - Notes: Source `docs/agent/tasks.md` and `docs/deploy/jolpica-cache.md`. Blocked on hosted/environment access.

- [blocked] Physical Android private-alpha acceptance

  - Spec: —
  - Scope: Owner physical-phone install of the private-alpha APK and Archive retest.
  - Acceptance: Owner-confirmed device evidence; emulator/Ailoha evidence remains separate.
  - Notes: Source `docs/agent/tasks.md`. Blocked on external physical device.

- [blocked] Human accessibility, comprehension and feel checks

  - Spec: —
  - Scope: TalkBack/Narrator order and announcements, Gate B five-person comprehension, Plan A spinner/pull/haptic feel.
  - Acceptance: Human-observed evidence; no automated screenshot claimed as speech/comprehension proof.
  - Notes: Source `docs/plan.md` §T.6/T.8 and `docs/agent/tasks.md`. Blocked on human/device sessions. Android TalkBack pipeline was partially observed on emulator-5554 2026-12-25 (bound service/TTS logs) but app-specific control speech was blocked by TalkBack's own permission dialog.

- [ready] Guided device verification: navigation Journeys 3–5

  - Protocol: [Device checklist](docs/research/2026-12-06-navigation-device-checklist.md).
  - Scope: Standings/careers, pit-stop leaders/regulations, and Settings/report, serially on Windows and Android.
  - Acceptance: Record route, published content, input and viewport observations separately for each platform.
  - Journey 3: [career route and Back evidence](docs/agent/findings.md#2027-01-01--journey-3-2024-standings-to-careers)
    captured on both platforms. See the [remaining work](docs/agent/tasks.md#2027-01-01--journey-3-2024-standings-to-careers)
    for input, focus and provider checks. Native speech and first-use comprehension need a human operator.

- [done] Archive race rows support Windows keyboard input

  - Closeout 2026-12-31: Enter, Space and pointer opened the correct 2024 British GP on Windows; Android touch still
    worked. Exact Back focus remains separate. [Recheck](docs/agent/findings.md#2026-12-31--archive-and-circuit-fixes-journey-2-recheck).

- [done] Android Archive shows date and winner at 1.3× text

  - Closeout 2026-12-31: date and winner were legible at 1.0× and 1.3×. No regression in the local scroll smoke;
    long secondary times can still clip horizontally. [Captures and probe](docs/agent/findings.md#2026-12-31--archive-and-circuit-fixes-journey-2-recheck).

- [done] Circuit history no longer labels the chosen race season as first raced

  - Closeout 2026-12-31: omitted the unverified year. Both devices retained Silverstone's venue facts and historical
    winners. [Evidence](docs/agent/findings.md#2026-12-31--archive-and-circuit-fixes-journey-2-recheck).

- [blocked] Native Android crash-frame observation

  - Spec: —
  - Scope: Observe a native crash/tombstone on a device and verify Sentry field scrubbing against the real payload.
  - Acceptance: Device evidence or explicit unavailable reason; follow `docs/plan.md` §S.2 commands.
  - Notes: Blocked on device crash capture.

- [blocked] iOS compile and UI automation

  - Spec: —
  - Scope: Compile the iOS app and exercise the iOS UI lane when macOS/Xcode tooling is available.
  - Acceptance: Real iOS build/UI evidence; report as blocked on this host, never as passed.
  - Notes: Source `docs/agent/tasks.md`; requires macOS/Xcode.

- [blocked] Pin Windows production app identity

  - Spec: —
  - Scope: Decide the Windows manifest identity and existing data-folder migration. Android already uses
    `org.f1telemetry.companion`; Windows still has `com.companyname.f1mauiapp` / `CN=User Name` metadata.
  - Acceptance: Owner-approved identity and migration/install plan; no silent data loss.
  - Notes: Source `docs/plan.md` §7. Blocked on owner decision/migration approval.

- [done] Remove unused OpenSans fonts

  - Spec: —
  - Scope: Remove unused `Resources/Fonts/OpenSans-*.ttf` and related references.
  - Acceptance: Explicit deletion approval first; build and format checks after removal.
  - Closeout 2026-12-25: owner approved deletion; removed `src/F1App.App/Resources/Fonts/OpenSans-Regular.ttf` and
    `OpenSans-Semibold.ttf` only. No source references; `OFL.txt` (Barlow licence) stays; Release builds and format
    checks pass.
  - Notes: Source `docs/plan.md` §7.

- [blocked] Optional full classification backfill

  - Spec: —
  - Scope: Run the optional 1950→ classification pass (~48 minutes upstream) to fill records coverage.
  - Acceptance: Resumable evidence and no fabricated seasons; owner may choose not to spend upstream quota.
  - Notes: Source `docs/plan.md` §J and `docs/agent/tasks.md`. Blocked/optional data operation.

- [blocked] Data-gap closures with no citable source

  - Spec: —
  - Scope: Paddock PU/penalty tracker (no open source) and circuit corner/DRS metadata (requires hand curation).
  - Acceptance: Only add a screen if a citable open source or approved curated dataset exists; otherwise record the drop.
  - Notes: Source `docs/plan.md` §3/§4 and `docs/research/2026-11-29-dossier-fields.md`. Blocked on source/curation decision.

- [blocked] Ailoha CLI `ui tree`/`ui query` defect

  - Spec: —
  - Scope: Recheck the external Ailoha CLI defect (`[]` results) after an update; use the documented HTTP tree workaround meanwhile.
  - Acceptance: Current CLI evidence; no app workaround that hides the limitation.
  - Notes: Source `docs/agent/tasks.md`; external tool defect, not an app blocker. Windows `ailoha.exe --help` also spawned a blocking `ailoha broker start --foreground` on 2026-12-25; direct adb/Appium remained the workaround.

- [done] UI and UX review, with research into better UI/UX

  - Spec: `specs/005-ui-ux-review/spec.md`; report: `docs/research/2026-12-27-ui-ux-review.md`.
  - Scope: Walk all nine screens plus pushed detail pages on Windows and Android, research cited UI/UX patterns
    for data-heavy companion apps, produce prioritised recommendations with evidence; no product code changed.
  - Closeout 2026-12-27: reviewed on emulator-5554 (light/dark, loading/error states) and Windows Debug
    (1424x745 dark); findings table, measurements, cited research and R1-R10 recommendations in the report.
  - Follow-ups proposed (not created): 006 table correctness & mobile data parity, 007 chart & colour
    accessibility, 008 progressive disclosure & copy diet, 009 design tokens & desktop density, 010
    loading/error state consistency.
  - Owner follow-up 2026-12-27 ("Fix everything"): all R1–R10 fixes implemented on the same branch and verified on
    Windows and Android; details in findings 2026-12-27 and the report's "Fixes applied" table.
  - Notes: evidence screenshots in `%TEMP%\f1-review-2026-12-27\` (review) and `%TEMP%\f1-review-2026-12-27-fixed\`
    (fixes), not committed.
