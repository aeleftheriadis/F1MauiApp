# Tasks

## 2027-01-01 — Journey 3: 2024 Standings to careers

Branch `work/standings-career-device-acceptance` from master `92ab3b5`. See [device evidence](findings.md#2027-01-01--journey-3-2024-standings-to-careers).

- [x] Confirmed published 2024 columns, both career pushes and native Back year/row retention on Windows and Android.
- [x] 2027-01-01: omitted the unverified McLaren year in both locations, preserved published facts and known lineage,
  and verified the old-build failure/new-build pass. Independent code review found no issues.
- [ ] Verify keyboard activation, origin focus and screen-reader actions. Use the existing native button pattern
  if the row cannot be activated via keyboard or assistive technology; leave touch and row data intact.
- [x] 2027-01-01: unblocked installation of the current Android Debug build on a separate writable image; current-build
  2024 Standings loaded and the settled McLaren view passed on both platforms. No existing emulator data was cleared.
- [ ] Finish current-build Android career Back, narrow/large-text, and native speech acceptance.

## 2027-01-01 — Backlog audit and Facts overflow

- [x] Parallel audit of the queue, Spec Kit items, Superpowers plans, and merged code. Spec Kit 002–006 have no
  remaining execution checkboxes; newly recorded work is residual acceptance rather than reimplementing those features.
- [x] Default-size Journey 4 partial on Windows and current Android: Facts overflow opened both destinations and native
  Back returned to Facts. Pit stops reported no 2027 races; Regulations showed published FIA Sporting metadata.
  [Device captures](findings.md#2027-01-01--mclaren-team-year-and-backlog-audit).
- [ ] Finish Journey 4: capture a populated historical board, repeat at narrow/1.3× settings, and verify native
  speech and the external PDF handoff. Run Journey 5 with its disposable clipboard/profile constraints.
- [ ] Reproduce the Standings keyboard issue before changing rows; separately fix the confirmed Windows Weekend
  Back-focus defect. Then target untested Windows Position changes fixture states and Track auxiliary/picker races.
- [ ] Keep direct future-round tracing provider-blocked, iOS blocked on a macOS/Xcode host, live capture blocked on
  a permitted real session, and native speech/Gate B/hosted and owner decisions explicitly open.

## 2026-12-30 — Backlog unblock check

- [x] Reconciled stale queue statuses and checked direct Season data plus the local Ailoha tree.
  [Findings and probes](findings.md#2026-12-30--backlog-unblock-check).
- [x] 2026-12-30: Race-only Jolpica Results fallback and Practice no-fallback passed on Windows and Android using
  the existing Debug 401 fixture and published race results. [Device evidence](findings.md#2026-12-30--results-race-fallback-device-acceptance).
- [x] 2026-12-31: Windows venue map kept its zoom, viewport and controls through a live Dark → Light → Dark
  switch. [Ailoha evidence](findings.md#2026-12-31--windows-venue-map-live-theme-switch).
- [x] 2026-12-31: Windows venue map showed the honest tile failure with coordinates, pin and attribution when
  the tile host was unreachable. [Unreachable and online captures](findings.md#2026-12-31--windows-venue-map-tiles-unreachable).
- [x] 2026-12-31: Windows Results → Replay Map → Back restored focus to `results.replay.map` at the same bounds.
  The separate Weekend Back preserved the row bounds but focused Open Navigation. [UIA and Ailoha evidence](findings.md#2026-12-31--windows-results-replay-map-back-focus).
- [x] 2026-12-31: Journey 2 exposed Windows keyboard activation, Android scaled-row clipping and a misleading
  Circuit year. [Baseline](findings.md#2026-12-31--navigation-journey-2-archive-to-silverstone).
- [x] 2026-12-31: fixed those three defects and verified the Silverstone journey on Windows and Android. Back
  retained the query, decade and visible row bounds; exact row-focus restoration and native speech remain separate.
  [Builds, test results and captures](findings.md#2026-12-31--archive-and-circuit-fixes-journey-2-recheck).
- [x] Started **Journey 3 — 2024 Standings → driver/team careers** on 2027-01-01. Remaining checks are above;
  Journeys 4–5 follow in the [device checklist](../research/2026-12-06-navigation-device-checklist.md).
- [ ] Ticket D remains data-blocked on the direct Season path pending published Jolpica future rows. Keep speech,
  Gate B, physical phone, iOS, live timing and hosted/owner gates separate.

## 2026-12-29 — Spec Kit feature 006 (Track stale-guard runtime)

- [x] Owner selected Track stale-guard runtime; [spec, plan and tasks](../../specs/006-track-stale-guard-runtime/spec.md)
  are on `006-track-stale-guard-runtime` from master `b55ab75`. The queue entry was initially `[ready]`.
- [x] 2026-12-30: isolated fixture builds and current-control/late-fault/late-success runs passed on Windows and
  Android. Six traces passed assertions; ten Ailoha screenshots inspected. No production code change.
  See [execution tasks](../../specs/006-track-stale-guard-runtime/tasks.md) and
  [device evidence](findings.md#2026-12-30--track-stale-guard-runtime-acceptance).

## 2026-12-27 — Spec Kit feature 005 (UI/UX review)

Branch `005-ui-ux-review` from master after PR #64 (`f7cb1cf`). Spec/plan/tasks in `specs/005-ui-ux-review/`;
report in `docs/research/2026-12-27-ui-ux-review.md`; evidence in `%TEMP%\f1-review-2026-12-27\`.

- [x] Clarify scope with owner (all nine screens, both platforms, research/findings only, accessibility linked).
- [x] Walk Android (light/dark) and Windows desktop; capture all nine screens + detail/loading/error states.
- [x] Write cited research and per-screen findings with measured observations.
- [x] Prioritised recommendations R1-R10 and suggested follow-up split (006-010); no product code changed.
- [x] Owner asked "Fix everything" (2026-12-27): R1–R10 implemented on this branch and verified (see findings
  2026-12-27 and the report's "Fixes applied" section): readable failures across 45 statuses, Results rank + phone
  data parity, Compare/Track/Strategy accessibility, Paddock selector + definitions disclosure, flyout vocabulary +
  Change race scope, loading placeholders, hierarchy/typography/density polish, Windows light + Android 1.3x checks.
- [x] Telemetry 534, Visuals 27 (Compare golden updated), managed checks 40/40; Windows/Android Debug builds 0
  warnings/0 errors; format verify clean; UI evidence in `%TEMP%\f1-review-2026-12-27-fixed\`.
- [x] Shipped as `0.4.7` in [PR #65](https://github.com/aeleftheriadis/F1MauiApp/pull/65), squash-merged at `b55ab75`.
  Corrected 2026-12-29: the branch no longer awaits a PR and was deleted after merge.

## Remaining work review — 2026-12-26

### Spec Kit feature 004 — 2026-12-26

Branch `004-device-fixture-unblock`. Spec, plan and tasks in `specs/004-device-fixture-unblock/`. Evidence in
[findings](findings.md#2026-12-26--spec-kit-feature-004-device-fixture-unblocks-position-changes-states-and-finds-a-retry-bug).

- [x] Debug `DeviceUiFixture` HTTP handler and `-p:DeviceUiFixture=true` switch; harness
  `tests/F1App.UITests.Windows/PositionChartFixtureChecks.py`.
- [x] Device run: pre-2023, 401, 500, empty, mid-load switch, 429 all observed; found and fixed `OpenF1Client`
  reusing one `HttpRequestMessage` across retries (2 new tests).
- [x] Stale superpowers plan boxes reconciled (worker-ci-deploy, jolpica-alpha-cache, loading-feedback note).
- [x] Spec 005 UI/UX review added as a draft spec (`specs/005-ui-ux-review/spec.md`) and `[draft]` in `TODOs.md`.
- [x] Committed, bumped to 0.4.6, opened PR [#64](https://github.com/aeleftheriadis/F1MauiApp/pull/64).
- [x] Track stale-guard device run closed 2026-12-30 under
  [Spec Kit 006](../../specs/006-track-stale-guard-runtime/tasks.md). External blocked items stay blocked.

### Spec Kit feature 002 — 2026-12-26

Branch `002-loading-acceptance-completion` from `2315094`. Spec, plan and tasks in
`specs/002-loading-acceptance-completion/`. Evidence in
[findings](findings.md#2026-12-26--spec-kit-feature-002-android-loading-acceptance-in-both-themes-and-at-13x).

- [x] Android fixture walkthrough passed (light, dark, 1.3x text) on `emulator-5576`.
- [x] Track page-level race: no deterministic seam; recorded what covers it instead (view-model checks and the
  Windows UI mode-switch flow).
- [x] Committed, bumped to 0.4.4, opened PR [#62](https://github.com/aeleftheriadis/F1MauiApp/pull/62).

Branch `work/remaining-everything-2026-12-26`, base `ea8b561` (PR #58). This section and [the queue](../../TODOs.md)
supersede historical checkpoints below. Keep device, managed-test and human evidence distinct. PR: [#59](https://github.com/aeleftheriadis/F1MauiApp/pull/59).

### Spec Kit work — 2026-12-26

Branch `001-remaining-follow-ups` (from `7ca9c32`). The Spec Kit constitution is written from `AGENTS.md`
and the ADRs (`.specify/memory/constitution.md` 1.0.0). One feature spec,
[`specs/001-remaining-follow-ups/spec.md`](../../specs/001-remaining-follow-ups/spec.md), covers the remaining
locally actionable work; everything blocked in `TODOs.md` stays there.

- [x] Constitution written (controller).
- [x] Feature spec drafted: Track mode-switch race, Results return focus, app-wide loading acceptance.
- [x] Spec Kit clarify, plan and tasks for spec 001: plan written; no requirement needed clarification; no separate
  Spec Kit tasks file was generated (the plan's task list was worked from directly).
- [x] Implement spec 001 on this branch: Track page generation guards and Results return focus (stories 1 and 2).
  Story 3, Windows part: `FactsLoadingUiChecks.py` passed on the fixture build (cold refusal, cached refresh,
  refused refresh). Corrected 2026-12-26: the script uses only the Python standard library and the `ailoha` CLI,
  not a Python Appium package. Evidence in
  [findings](findings.md#2026-12-26--spec-kit-feature-001-remaining-local-follow-ups) and the correction below it.
- [x] Windows focus check: measured with the Wincore `HasKeyboardFocus` property (True with the fix, False without
  it). Android UI suite: 7/7 on emulator-5576 with the current Debug APK. Evidence in
  [findings](findings.md#follow-up-on-the-two-unverified-items--2026-12-26-evening).
- [x] Story 3 Android walkthrough, both themes and Android 1.3x text: done under Spec Kit feature 002
  ([specs/002](../specs/002-loading-acceptance-completion/spec.md)).
- [x] Committed, bumped to 0.4.3, opened PR [#61](https://github.com/aeleftheriadis/F1MauiApp/pull/61) (merged `2315094`).

- [x] Inventory (controller + independent reviewer): checked the queue, project plan, specs, Superpowers plans,
  research checklists, source task markers and GitHub issues. #2 is Renovate's dashboard, not approval to reopen
  nine closed updates. Do not replay historical implementation checklists or promote draft features.
- [x] Operator checks (controller): release 36 publishes only the signed APK and Windows ZIP. Private run 4 APK
  verified against the stable signing certificate. Rechecked GitHub names/locations and anonymous Worker HTTP
  boundaries; 67 local Node and 5 archive-generator tests passed. No credential values or remote mutations.
- [x] Engineering 2026-12-26: action pins verified and SHA-pinned in `ci.yml` and `release-alpha.yml`; six
  Position changes edge checks added to `ResultsSelectionChecks`; two reviewer regressions reproduced and fixed
  (Facts partial refresh, Track atlas refusal) and the map tile claim not reproduced. See
  [findings](findings.md#2026-12-26--reviewer-regression-claims-two-confirmed-and-fixed-one-not-reproduced).
  Open: Ailoha capture of the two new status strings (cannot be induced without a provider refusal).
- [ ] Device operators: remaining map, loading and navigation checks, one session per platform. Native speech,
  five-person Gate B, physical phone and iOS require separate evidence.
- [ ] Owner: Worker access/aggregate and recovery decisions, secret duplication review, Windows identity/migration,
  optional backfill budget and unscoped record/label proposals. Live capture requires an actual permitted session.
- [ ] Controller + reviewer: integrate the evidence and verify the combined unstaged diff.

## Environment setup — 2026-12-26

- [x] Removed the retired Pi `npm:nightmanager` extension; installed Spec Kit CLI 1.5.1 and initialized the Pi integration (`--script py`) with 28 `.specify/` files and 9 `.pi/prompts/speckit.*.md` prompts. `specify integration status` is OK; no tracked files changed. Open next step: replace the placeholder constitution via `/speckit.constitution` before the first feature. See [findings](findings.md#2026-12-26--microsoft-spec-kit-pi-integration-and-nightmanager-removed).

**Plan closeout corrected 2026-12-19:** independent review reopened three narrow verification gates in `docs/plan.md`
(T.9 Paddock sprint/selection-load tests, T.9 light/large-text/Android focus-press evidence, T.10 full child-screen/
state inventory). All three were closed on 2026-12-19; remaining `[~]` items below are external/human/optional, deliberately deferred decisions, or evidence follow-ups on the now-implemented §T.8 Task 3/4 core flows. See [findings](findings.md#2026-12-19--f1db-offline-detail-and-weekend-source-label).

## Remaining-work sweep (2026-12-25)

Implemented in PR #52 (`0a9b403`) and followed by the post-merge wave below; review verdicts and exact verification are in
[findings](findings.md#2026-12-25--remaining-work-sweep).

- [x] **Track stale completion/error guards** — page and view-model generations guard stale catalogue/agreement,
  outline, photo, follow-race and replay-context work; managed stale-outline regression passes. Page-level runtime
  evidence remains open.
- [x] **Race Detail position changes** — explicit on-demand OpenF1 position-series chart for 2023+ races with
  unavailable states and tests; Windows/Android Ailoha open.
- [x] **Archive normalised points** — OFFICIAL/NORMALISED switch from cached Grand Prix classifications, pure
  scoring/tests, no network or official mutation; Ailoha open.
- [x] **Paddock season profile** — three cached-data axes (classified finishes, top-10 points-finish rate,
  position-minus-grid delta), missing axes omitted; Ailoha open.
- [x] **Session notifications** — Android opt-in 15-minute reminders with permission/restore handling and pure
  calculator tests; Windows documented unsupported; device/Ailoha open.
- [x] **What-if championship calculator** — Standings opens a Simulated transient page over cached remaining rounds
  with numeric positions, reset and tests; Ailoha open.
- [x] **Windows UI interaction coverage** — three WinCore flows and test-only AutomationIds compile; Windows/Android
  UI suites remain blocked on Appium/isolated desktop and emulator.
- [x] **Loading-feedback fixture/review reconciliation** — fixture Race-slot root cause documented; deterministic
  full-row/single-spinner checks added; live Ailoha/Task 4 app-wide acceptance open.
- [x] **Stint matrix decision** — Strategy remains the only stint strip surface; no Archive matrix.
- [x] 2026-12-26 correction: the Unblock and Unblock 2 entries below supersede the original open UI-suite,
  populated-screen and Android alarm checks. Remaining scenarios are tracked separately in `TODOs.md` and Task 4.

## Android verification wave (2026-12-25)

Detached worktree `wave-android-verify` at `5fb1e1b`; host `emulator-5554` (`pixel_7_-_api_36_0`) and Appium 4.0.2
on `127.0.0.1:4723` were used without restarting and left running. Evidence/screenshots:
`%TEMP%/f1-android-evidence/`. Full command/scenario record:
[findings](findings.md#2026-12-25--android-verification-emulator-5554-debug-apk).

- [x] Debug Android APK built/installed with `-p:EmbedAssembliesIntoApk=true -t:Install` (0 warnings, 0 errors); Ailoha
  agent included on port 9233; no source/test edits, no commit/push, no staged files.
- [x] `F1App.UITests.Android` executed with `F1APP_UDID=emulator-5554`: first run 6/7 (Weekend contextual replay test failed
  after OpenF1 rate-limited session 11429), rerun **7/7 passed** in 1.63 min. First failure was provider rate limiting,
  not a test/setup defect.
- [x] Android Ailoha observed: Archive OFFICIAL/NORMALISED switch and explicit unavailable state (0 of 77 seasons cached),
  OFFICIAL restored; What-if simulated page explicit unavailable state; Paddock Season profile coverage/unavailable state;
  Race Detail Position changes populated for 2026 Abu Dhabi (22 drivers, 605 samples, legend/status); Settings SESSION
  REMINDERS off, permission prompt (system dialog via adb screencap), denial, grant/enable-no-upcoming-session, disable
  and post-revocation relaunch status with empty app alarms; Track atlas entry; Facts/Standings loading states.
- [x] Windows Ailoha and Windows suite: subsequently exercised with the Debug override (Unblock wave 2).
- [x] Android populated Normalised, Paddock profile and What-if: the initial provider 403 was resolved by the
  honest User-Agent (Unblock wave); What-if evidence used a shifted emulator clock.
- [x] Android reminder delivery, exact-alarm fallback, reboot/timezone restore and timetable reconciliation were
  subsequently exercised (Unblock wave). The initial completed weekend had no alarms to schedule.
- [ ] OS-disabled with permission and TalkBack speech still need separate evidence. Post-revocation relaunch
  showed the persisted switch on with denied-permission status.
- [x] Position changes pre-2023/401/429/empty/failed and mid-load race switch: exercised on the Android emulator
  through the Debug device fixture (feature 004); the run also found and fixed an OpenF1 retry bug (see findings
  2026-12-26). The initial bottom-scroll canvas/legend overlap was fixed by a fixed-height 280 `Grid` host and
  confirmed with direct adb screencap (`position-fixed-adb-*.png`); Ailoha PNGs served a stale bitmap for that surface.
  This run did not cover the Track stale-guard race; the separate 2026-12-30 Spec Kit 006 run closed it.
  Facts loading placeholder persisted >22 s without settling; full Task 4 loading acceptance remains open.

## Ledger reconciliation (2026-12-25)

Detached worktree `wave-ledger-navigation` (base `0a9b403`); local verification only, no device/Ailoha run. Evidence:
[findings](findings.md#2026-12-25--ledger-and-future-round-guard-reconciliation).

- [x] **Round-number seam:** verified `CalendarReconciler` remarks and
  `CalendarReconcilerTests.Reconcile_MatchesOnDateNotOnNameOrMeetingKey` already satisfy
  [the spec](../../specs/ready-round-number-seam.md#acceptance-criteria); Telemetry 525/525, Windows/Android Debug and
  Release builds 0/0, and Telemetry/Telemetry.Tests format checks passed.
- [x] **Gate A ledger:** reconciled [the Gate A spec](../../specs/ready-self-explanatory-gate-a.md) to the 2026-12-20/21
  evidence; no new Ailoha run. Gate B remains human-only and open.
- [x] **Future-round guard:** extracted `SeasonHubViewModel.TryOpenRaceDetailsAsync` from `SeasonHubPage.OpenRaceDetailsAsync`
  (no behavior change) and added `SeasonFutureRaceDetailsShowReasonAndDoNotOpen` in
  `tests/ResultsSelectionChecks/Program.cs`. It passed; the full runner now passes 28/28 after the post-merge SQLitePCL
  initialization fix (the earlier 26/28 count was the pre-fix runner limitation). No device/Ailoha/TalkBack claim; those boxes remain open.

## Post-merge follow-up wave (2026-12-25)

Based on merged `master` `0a9b403`, six parallel workers completed the remaining locally actionable review and audit items
in detached worktrees, then changes were applied to the working tree (uncommitted; no Ailoha/device run):

- [x] **Archive/Paddock quality:** shared normalised rank helper moved to `F1App.Domain.NormalisedPoints.Ranks` with an
  equal-points (1,1,3) test; Paddock grid-to-finish constants renamed to `GridToFinishDelta*`. Telemetry 526/526.
- [x] **Session notifications:** `SettingsPage.OnAppearing` re-reads permission/OS notification status through
  `SessionNotificationCoordinator.RefreshStatus()` without prompting, scheduling or fetching; spec reconciled; device/Ailoha open.
- [x] **Loading-feedback follow-ups:** held-spinner UI check wrapped in `wait_for`; Facts test transport reusable after hold;
  plan wording corrected to status-bar indicator.
- [x] **Windows UI selector hardening:** WinCore `windows:getValue`/`windows:keys` picker path with fallback, flyout-item preference
  to avoid page-title matches, zero implicit wait during probes with restore, best-effort segment cleanup; UI projects build clean.
  Windows/Android UI suites remain unexecuted (no Appium/isolated desktop/emulator).
- [x] **Ledger/navigation reconciliation:** round-number seam and Gate A specs reconciled to existing evidence; extracted
  `SeasonHubViewModel.TryOpenRaceDetailsAsync` with `SeasonFutureRaceDetailsShowReasonAndDoNotOpen` proving future rows report a
  reason and open zero detail pages; device focus/Season-Back/native-speech gates remain open.
- [x] **Local reconciliation and benchmark:** `SQLitePCL.Batteries_V2.Init()` at `ResultsSelectionChecks` startup fixes the two
  Archive runner failures; `DefaultSessionResolver` remark and ADR-007 fallback wording reconciled; current BenchmarkDotNet short
  suite rerun **15/15, 0 errors, exit 0, 184.93 s** and recorded in `BASELINE.md` / replay-tick spec.
- [x] **Final verification:** Telemetry 526/526, Visuals 27/27, ResultsSelectionChecks 28/28, Windows + Android Release app builds
  0/0, Windows + Android UI test projects build 0/0, seven `dotnet format --verify-no-changes` checks clean, `git diff --check`
  clean. No staged files.

- [x] 2026-12-26 correction: later waves exercised both UI suites, Android alarm delivery and Season Back;
  the remaining focus, speech, live timing, hosted and device gates are in `TODOs.md`.

## Backlog follow-through (2026-12-23)

Candidate: `work/remaining-backlog-integration`, based on `93b9e15`. Logs, patches and screenshots are under
`D:/F1GatePrTest/backlog-93b9e15/`. The pending T.8 plan and task-list edits in the original `master` checkout
are separate and were not changed.

- [x] **Benchmark runtime and loading inventory:** 15/15 BenchmarkDotNet cases ran (`benchmark.log`), not a new
  MAUI dispatcher measurement. Independent review approved the [loading inventory](findings.md#2026-12-22--load-2-data-loading-inventory)
  and the CI/UI-test runbook corrections. Controlled loading acceptance remains open.
- [x] **Contextual Results request contract:** verifies the full session key, exactly one primary classification
  request and no classification or replay for keyless context. Duplicate-load and wrong-key controls failed at the
  intended assertions (`managed-efficacy.log`, `managed-round1.log`). Native tap counts and speech are not covered.
- [x] **Track season-loader guard:** protects catalogue success/refusal, agreement headline, next-season default and
  overlapping season loads. Five expected red assertions, then 16/16 managed checks passed (`track-fix-*.log`).
  Review approved the bounded fix; a mismatched fixture route can still produce a generic timeout.
- [x] **Archive first local read:** no false empty-vault, no-match or Download state before the first snapshot.
  The existing status bar reports the read. The busy guard precedes the status notification and retry after first-read
  failure was verified on the same view model. Re-review approved; 16/16 checks passed (`archive-round1-*.log`).
- [x] **Combined candidate:** independent integration review approved; 24/24 named managed checks, 436/436 Telemetry
  tests, 16/16 Visuals tests, both Release builds and both requested format checks passed (`integration-debug-runner.log`,
  `integration-track-release.log`). The 0.1.3 PR gate on 2026-12-25 repeated all 476 checks, both Release builds,
  the Windows Debug build, and all four CI format checks (`pr-gate.FtdmJZ/`).
- [x] **Android Track, scoped build:** Ailoha observed Yas Marina → Melbourne, old outline cleared while loading,
  then a real 316-point GPS outline and settled status (`track-ailoha-android-{atlas-entry,switch,settled}.png`).
  No stale-completion race was reproduced on-device.
- [x] **Android Archive, scoped build:** Ailoha observed seeded results and attribution surviving Jolpica HTTP 403,
  a no-match filter returning zero, and clearing it restoring 1,161 races (`archive-ailoha-android-{entry,no-match,restored}.png`).
  The first screenshot already had the seed; the transient local-read label, indicator count, native keyboard entry
  and screen-reader behavior were not verified.
- [ ] **Native evidence:** the [original preflight](../research/2026-12-25-isolated-windows-ui-verification.md)
  predates the Debug app-data override. Use isolated storage only; the override alone does not isolate every
  platform preference or cache. Archive first-read rendering and native accessibility still need evidence.
- [x] **Track Follow runtime evidence** — closed 2026-12-30 with
  [Windows and Android results](findings.md#2026-12-30--track-stale-guard-runtime-acceptance).
  Historical correction 2026-12-26: the disposable probe's hypothesis concerns
  `93b9e15`, not current code. Since #52 the page checks `_loadGeneration` after initialization, after the
  outline await and in the exception path. The historical Windows binary is not proof of the current guard;
  the 2026-12-30 closeout uses fresh isolated builds to hold Follow, start Atlas and complete Follow before releasing Atlas.
- **Historical Android scratch lane — 2026-12-25:** superseded by the later emulator UI/Back runs; do not
  retry this scratch setup. Identical embedded Debug APK built, but SDK startup copied the
  owner's ADB identity into the scratch home. The worker stopped its private helper and disposable emulator before
  APK installation; the shared ADB server was left running. No native focus evidence, screenshot, or Appium result.
  Use an independently verified ADB identity before the next boot. Smoke also requires approval for UiAutomator2's
  temporary guest hidden-API policy change. See `navigation-residual-android-result.log`. With explicit approval,
  only the two scratch key copies were removed on 2026-12-25; the originals and evidence were left untouched.

## Nightmanager readiness (2026-12-20)

- [x] Audited all six remaining `[ready]` items and consolidated the eight batch refs on
  `chore/nightmanager-consolidated`. See [verdicts and evidence](findings.md#2026-12-20--nightmanager-readiness-and-branch-consolidation).
- [x] 2026-12-20: Published the consolidated readiness notes at `886ba1b` and completed the round-number seam
  batch on `ready-round-number-seam`. All 435 Telemetry tests, both Release builds and both format checks passed.
  The existing date join is unchanged; see [§T.7](../plan.md#t7-smaller-items-recorded-not-scheduled).
- [x] The [initial Android 6/7](findings.md#2026-12-20--nightmanager-windows-interaction-android-gate-blocked)
  no longer blocks Windows interactions: both suites passed 7/7 in Unblock wave 2.

## Master alpha release recovery (2026-12-20)

- [x] Isolated runs 15–18 to Android signing; confirmed the original signing pair signs and verifies locally.
  Repository secrets were re-uploaded. See [evidence](findings.md#2026-12-20--master-alpha-android-signing-failure).
- [x] 2026-12-20: Verified one `release-alpha` run on `master` with the refreshed secrets; it published
  `v0.1.1-alpha.19`, and the downloaded signed APK matches the stable certificate. Older runs were not retried.
- [x] 2026-12-20: Narrowed release packaging locally to `*-Signed.apk`. The artifact-selection check reproduced the
  unsigned attachment before the change and passed afterwards, including unsigned-only output. Historical prerelease
  attachments were not changed. Confirmed on 2026-12-26: `v0.4.0-alpha.36` has no unsigned APK.

## GitHub Actions configuration (owner-provided, 2026-12-19)

2026-12-26: checks below mean name/location or waiver only, not verified contents. Do not add duplicates.

The owner can copy the locally available user-secret values into GitHub when a hosted keyed run is wanted. Never
paste values into this repository; use environment-scoped GitHub secrets/variables, not repository secrets, where
possible.

- [x] `JOLPICA_ALPHA_KEY` → `private-alpha` environment secret for preflight and encrypted packages.
- [x] `PRIVATE_ALPHA_AGE_RECIPIENT` → repository variable; age recipient, not a private key.
- [x] `JOLPICA_WRITER_KEY` → `jolpica-refresh` environment secret. `JOLPICA_ACTIONS_REFRESH_ENABLED`
      exists as a repository variable; scheduled run `51868483524` succeeded.
- [ ] Keep Blacktop gateway keys (`BLACKTOP_KEY`, `PROXY_TOKEN`) in the owner's Visual Studio user secrets for local
      acceptance runs and in Cloudflare Worker secrets for the deployed gateway. Do not add them to GitHub or the deploy
      documentation.
- [x] `CLOUDFLARE_ACCOUNT_ID` / `CLOUDFLARE_API_TOKEN` → `blacktop-proxy` and `f1app-jolpica-cache` environments,
      deployment only (`deploy-workers.yml`); already configured, not needed for tests.
- [ ] Keep `JOLPICA_ALPHA_KEY_DIGESTS` as a Cloudflare Worker secret. Do not copy the digests list into GitHub just for
      tests.
- [x] `SENTRY_DSN` exists at repository scope; delivery waived. Local store not rechecked.

Local user secrets live only in memory during checks; no value or digest was printed or written. Copying a key alone
will not clear the 72-hour preflight freshness gate: a successful `jolpica-refresh` publication is required first.
See [private-key acceptance checks](findings.md#2026-12-19--private-key-acceptance-checks).

**Metadata verification 2026-12-25 (names/locations only; values not read):** GitHub API confirms
`JOLPICA_ALPHA_KEY` in `private-alpha`, `JOLPICA_WRITER_KEY` in `jolpica-refresh`, `PRIVATE_ALPHA_AGE_RECIPIENT` and
`JOLPICA_ACTIONS_REFRESH_ENABLED` as repo variables, `CLOUDFLARE_ACCOUNT_ID`/`CLOUDFLARE_API_TOKEN` in both
deployment environments, and `SENTRY_DSN` as a repo secret; `JOLPICA_CACHE_ORIGIN` is intentionally absent. Recent
`private-alpha`, `release-alpha` and `jolpica-refresh` runs succeeded. Repo-level `PROXY_TOKEN` and
`JOLPICA_ALPHA_KEY_DIGESTS` and duplicate repo `CLOUDFLARE_*` exist despite the notes above — owner review needed;
no secrets were deleted. Cloudflare/local values and authenticated/enrolled checks remain unverified.

Open items from docs/plan.md (source of truth for detail and status):

- [x] **Critical — [§T.9 UX and race context](../plan.md#t9-critical-ux-and-race-context)** — implemented and verified
      2026-12-19; the three reopened gates were closed: Paddock race/sprint checkpoint and late-revision tests,
      light/large-text/Android pressed captures, and the route/state inventory. See
      [baseline](findings.md#2026-12-19--critical-ux-baseline).
  - [x] 2026-12-19: recorded all critical requirements and per-item acceptance checks in `docs/plan.md`.
  - [x] **Closed — [§T.10 full frontend-design review and performance validation](../plan.md#t10-full-frontend-design-review-and-performance-validation--closed-2026-12-19)**:
        performance scan and allocation fixes measured; Android/Windows smoke plus Release benchmarks passed (15
        benchmarks, 0 errors); full Android UI suite 6/6 on xUnit; review pass recorded and all seven major findings
        fixed; Android dark captured; Windows light/dark focus and Android light pressed + 1.3× captures; 14 routes
        inventoried per platform plus representative states; walkthrough updated. Residual depth notes: Archive
        race-detail and Driver/Team/Circuit sheets provider-blocked, Windows held-press and per-state dark child captures.
  - [x] 2026-12-19: shared `RaceSelectionService`, **Change race** toolbar/page, selected-race wiring for Weekend,
        Results, Strategy, Track, Pit Wall, Compare and Paddock; Track now defaults to selected race and keeps atlas
        as an explicit mode. Replay pause/resume, clear-on-race-change, Pit Wall header/help, Paddock race-start rank,
        Archive seed round without calendar lookup, Season status card, Weekend plain-language states and shared
        button state style are in the worktree. Windows and Android build clean; 397 Release Telemetry tests passed at that step (427 current).
        Second pass adds pure Paddock ranking tests, a cache-only OpenF1 Archive detail source, Android Qatar selection
        and paused replay evidence, and Windows focus/pressed captures. Still open: light/large-text/Android focus
        and pressed states, full Ailoha inventory, old-season Archive coverage and a full two-race replay walkthrough
        (the two-race replay walkthrough remains a documented follow-up; selected-race switching itself is covered).
  - [x] Remaining verification closed 2026-12-19: Android race selection/paused replay and Windows focus/pressed
        evidence recorded; Paddock opener/ties and Archive date-resolution/partial tests pass; full Android UI suite
        6/6; walkthrough added. Archive full-seed classifications require a verified source and remain a documented
        data-coverage limit, not an open UI gate. See [implementation findings](findings.md#2026-12-19--shared-race-selection-and-critical-ux-implementation).

- [x] [§7.1 Dependency refresh](../plan.md#71-dependency-refresh--closed-2026-12-19) — direct stable batches applied and locks
      refreshed 2026-12-19; current suites 432 Telemetry + 16 Visuals tests pass; iOS/macOS and Worker suites recorded
      unavailable on this host. See [version matrix and evidence](../research/2026-12-12-dependency-refresh.md).
  - [x] 2026-12-12: inventoried direct NuGet pins, sampled transitives, and prepared both Worker upgrades.
  - [x] 2026-12-12: Jolpica Wrangler 4.173.1 manifest/lock; Node 24 locked install and audit (scripts disabled),
        17/17 tests, local Wrangler/workerd version checks. No Worker deployment.
  - [x] Blacktop: fixed Node 24 test invocation (`node --test test/policy.test.js`), bumped Wrangler 4.173.1 / workerd 1.20261208.1, refreshed lock, approved new workerd lifecycle entry; 13/13 tests pass and npm audit reports 0 vulnerabilities (2026-12-19).
  - [x] 2026-12-12: Android Release baseline restored; SDK 11.0.101 downloaded Crossgen2 11.0.1 via NuGet, and
        the Android build passed with ReadyToRun and zero warnings/errors.
  - [x] NuGet: added `SQLite` 3.55.0 native floor for Telemetry (managed `Microsoft.Data.Sqlite` 11.0.1); `NativeSqliteTests` proves `sqlite_version() >= 3.55.0`; locks refreshed. iOS/macOS and Worker suites unavailable here.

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
- [x] §E regulations reading list — built 2026-11-29 (221 documents, titles/dates/links only); research and device evidence recorded in plan §E.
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
- [~] Ailoha CLI 0.2.4 `ui tree`/`ui query` still return `[]` (external CLI defect); HTTP agent tree works and is the documented workaround. Not an app/plan blocker.
      after a CLI update; until then use `curl .../api/v1/ui/tree?depth=16`
- [x] Static event leaks — fixed 2026-11-22 (correction: this line stayed open after the fix). All 15 pages now
      call `Themes.RebuildOnChange`, which subscribes on `Loaded` and releases on `Unloaded`, and the pit-wall news
      handler is bound to the same lifetime. Verified by a Light/Dark theme flip with screenshots.
- [x] Visual checks queued — closed by the 2026-12-12 and 2026-12-19 Ailoha passes (light/dark, 1.3× text, focus/pressed, icons, archive).
      status spinner feel, Row vs Card, Archive scroll with 1,158 rows, bottom tab bar, light theme
- [x] Responsive layout for desktop + phone — DONE 2026-11-22 (ADR-017; Paddock, Track, Season, Archive, width-driven via WidthSwitch)
- [~] Plan A: native look-and-feel — code complete 2026-12-19: platform navigation, `Surfaces.Row`, `ActivityIndicator` status bars, `RefreshView` on Archive/Facts/News/Season, and haptics on More/replay switch are in source. Remaining: human device judgement of spinner/pull feel and haptic presence only.
- [x] Plan B (detail): per-race classification/qualifying/pit stops — DONE 2026-11-22, on demand (ADR-018)
- [x] Plan B (core): complete archive 1950→ — DONE 2026-11-21, winner-level vault synced + searchable. Still open: full per-race detail screens (classification/qualifying/pit stops).
- [x] Plan C (core): record book — DONE 2026-11-21 on the Archive screen (all-time wins, drivers + constructors). Poles/podiums/fastest laps are done (Plan C poles and Plan J 2026-11-28); circuit/season records, milestones and on-this-day remain product follow-ups.
- [x] Plan D: replay fallback removal — decision recorded: keep explicit unavailable states; no empty/simulated replay screens.
- [x] Plan E: dossiers/regulations/pit-stop boards researched and built where verified (§E/K); car specs and mid-season changes dropped for lack of licit data.
      ONLY 2026-11-28, not started, own branch later. Detail and the per-field source verdict table in docs/plan.md
      §E. Order when it starts: research pass (background agent, `research` skill) → docs/research/*.md → vault pass
      for poles/podiums/fastest laps (blocked: Jolpica answered 502 to every path on 2026-11-28) → pit-stop boards
      from data already fetched → car/team pages last, since they may have no licit open source. RULE (2026-11-28):
      a screen whose dataset research cannot verify is NOT built — no placeholder screens, no "not available" page.
      The research document records each drop.
- [x] Provider fallback when OpenF1 is restricted mid-session — 2026-11-28: the capability matrix is measured and
      written (docs/plan.md §F). Done: the OpenF1-only screens now name the paywall and point at Archive → race
      detail instead of saying "unavailable" (OpenF1Access + 3 tests). **Jolpica-backed Results fallback done
      2026-12-25:** Race-only `401` fallback uses the date-verified selected season/round and fetches classification
      only; timing columns stay `—` and the status line names the source. Practice/qualifying keep the signpost; Archive
      remains the full race detail. See `docs/agent/findings.md` (Unblock wave 3).
- [~] Combine OpenF1 + Jolpica + Blacktop — 2026-11-28: seam built and verified live (docs/plan.md §H). Done:
      `SessionSlot` carries an optional key + `Source`, `TimetableComposer` falls back OpenF1 → Blacktop and reports
      `TelemetryAvailable: false`, `BlacktopClient` speaks to either the provider or a personal proxy, and the proxy
      Worker lives in `tools/blacktop-proxy`; Gateway address/token Settings and SecureStorage are wired. Weekend now
      shows source and "this timetable is timings only". **Selected-race fallback completed 2026-12-19:**
      `TimetableComposer.LoadForRaceAsync` matches an OpenF1 season round or falls back to Blacktop by race date;
      `RaceSelectionService` uses it for non-initial selections and carries the returned source/telemetry availability.
      Remaining: aggregate adoption (`/v1/weekend` etc.) remains an explicit architecture decision.
- [~] One API over three providers — 2026-11-28: the Worker composes `/v1/weekend`, `/v1/calendar`, `/v1/race`,
      `/v1/standings` with per-source cache lifetimes and stale-serving on refusal; verified locally against the real
      providers and deployed. Open: the app still calls the providers directly — only Blacktop passthrough uses the
      gateway. Aggregate adoption (including stale handling and the duplicated `PickMeeting`/null-session-window
      differences) is a decision, not pending wiring.
- [x] Plan C (poles): DONE 2026-11-28 — `JolpicaSeasonPolesClient` (paged, position 1 only), `season_poles` +
      `season_poles_sync` tables, `ComputeRecords` pole table, Archive section "MOST POLES · DRIVERS · SINCE 1994".
      Verified live: 2024 = 24 poles, 1992 = none (Jolpica publishes no qualifying before 1994). Podiums and fastest
      laps are done under Plan J (2026-11-28); the earlier open clause was stale.
- [x] Plan K: endpoint coverage complete through lap charts, standings, statuses, conditions, race control, pit stops, careers, teams and circuits (see §K steps 1–6).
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
- [x] Fan out lanes E/F/G/H — obsolete: work was completed inline; no subagent handoff remains.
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
- [~] Optional 1950→ classification backfill — not run (optional ~48 min upstream pass); UI states coverage and resumable backfill action already exist.
      the whole sport rather than the seasons someone has opened.
- [x] Country flag on every race, done 2026-11-28. `CountryFlags` holds only probed slugs (31 of 34 countries); Korea,
      Argentina and Morocco have no asset and draw nothing. Shown on the Archive row with the Formula 1 media credit.
- [x] Weather per race, done 2026-11-28. `RaceConditionsClient` resolves the session by date and summarises the latest
      sample; pre-2023 races read "weather begins in 2023" without a request, because OpenF1 throws for those years.
      Verified: 2024 British GP, 147 samples.
- [x] CI and alpha releases, 2026-11-28: `ci.yml` (build, tests, format, live-check compilation) and
      `release-alpha.yml` (Android APK, Windows zip, optional iOS simulator, GitHub prerelease). Version derived as
      `0.1.0-alpha.<run>`; documented in `docs/deploy/ci.md`.
- [x] release-alpha/private-alpha workflows have executed successfully; hosted runs recorded in findings.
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
- [x] `ReportIssuePage` verified by Ailoha on Android and Windows (2026-12-19 captures; form/actions rendered).
      opened it on a device. The crash excerpt shown there has only been exercised through unit tests.
- [x] Sentry + services doc, 2026-11-28: ADR-028 accepts Sentry, correcting ADR-027's over-application of ADR-001 (a DSN
      is a public write key). Wired via AssemblyMetadata from the SENTRY_DSN secret, so a build without a DSN sends
      nothing; frames scrubbed, toggle in Settings. `docs/deploy/services.md` documents every service. 269 tests.
- [x] Personal Worker and Sentry DSN setup reported by the owner on 2026-12-06; no credentials inspected.
- [x] Hosted Workers verified (health/anonymous 401/enrolled 200; Blacktop `/f1/events` 200 with token; findings 2026-12-13/19).
- [x] Sentry end-to-end delivery waived for these tests by owner (2026-12-19); DSN is not in local user secrets and is not required for the test plan.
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
- [~] §G.1 operator recovery procedure still requires owner approval; runbook exists.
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
- [x] **Step 2 — Jolpica fill accepted 2026-12-18:** owner accepted scheduled publication/canonical reader evidence; Step 3 production refresh active and serving verified.
      The owner approved the tested fix, promoted at 18:10 UTC with auth, storage bindings, and cron unchanged.
      The 19:00 UTC invocation completed, but three probes returned anonymous `401` and enrolled `404`, with
      no current-season KV keys. The approved diagnostic version recorded upstream `429` at 20:00 UTC;
      the 05:48 UTC enrolled recheck on 2026-12-14 still returned `404` and KV was empty. The 21:00 UTC capture
      stopped early. The 06:00 UTC capture confirmed another upstream `429`; three enrolled probes returned `404`.
      Owner approved reducing the live trigger to every six hours at 07:35 UTC after reviewing Jolpica #412.
      The first new tick at 08:17 UTC still got upstream `429`; enrolled calendar remained `404` at 09:16 UTC.
      At 12:29 UTC the anonymous check returned `401` and the enrolled calendar returned `404`. Owner subsequently
      switched the host trial from Google Cloud to [OCI Always Free](../research/2026-12-14-jolpica-free-refresh-host.md#oracle-cloud-setup-for-the-reachability-test).
      The owner then reported they are not eligible for the free cloud offers discussed. At 17:39 UTC the live
      preflight still returned anonymous `401` and enrolled `404`; one workstation request to Jolpica returned
      `200` and passed calendar validation. Paused at the owner's request; the owner then proposed GitHub Actions.
      The authorized [one-off hosted-runner probe](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49351805657)
      passed at 17:46 UTC: Jolpica `200`, valid calendar, zero artifacts. The canonical preflight still returned
      `401`/`404` at 18:35 UTC on 2026-12-14. On 2026-12-17 at 16:34 UTC it returned `401`/`200`; both
      populated snapshots dated to the `14:17 UTC` tick but exceeded the 90-minute gate. On 2026-12-18 at
      05:48 UTC the canonical reader served the first verified Actions batch, but it was 368 minutes old.
      The owner accepted this scheduled publication for Step 2 and skipped a repeat manual probe. Step 3 keeps
      the CI freshness gate. See the [production evidence](findings.md#2026-12-13--jolpica-production-refresh-and-observability).
- [x] **GitHub Actions production refresh — local cutover preparation, 2026-12-17:** scheduled workflow and
      separate writer config are ready for a standalone PR; 35 Node tests, actionlint, and Wrangler dry-run passed.
      See the [cutover plan](../superpowers/plans/2026-12-17-jolpica-actions-cutover.md).
- [x] **GitHub Actions production refresh — open disabled PR, 2026-12-17:** [PR #25](https://github.com/aeleftheriadis/F1MauiApp/pull/25)
      to `master`, commit `110c1ac`. Approved for PR only; 29/29 Node tests and dry-run on the PR checkout passed.
- [x] **GitHub Actions production refresh — merge and prepare cutover, 2026-12-17:** owner reported GitHub
      confirmation. PR #25 merged at `7ce1c96` while off. Separate writer deployed and rejects anonymous and wrong-key
      writes. Exact-master environment configured. Only the old cron was removed (`19:00:21 UTC`); reader version unchanged.
- [x] **GitHub Actions production refresh — active and serving, verified 2026-12-18:** activation at `19:16:34 UTC`;
      [run 50185143173](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50185143173) published at
      `23:39 UTC`. Both enrolled routes serve that batch; anonymous access stayed `401`. No old Cloudflare cron.
- [x] **Follow-up branch prepared — 2026-12-18:** `feature/private-alpha-follow-up` starts at `origin/master`
      (`78b00d9`). Exact-byte checks preserved the working files; changes already on `master` are no longer diffs.
      No changes were staged or pushed. The previous branch was retained.
- [x] **Jolpica deployment configuration drift review — 2026-12-18:** local `wrangler.live.toml` keeps cron
      empty and records existing Worker Logs settings. The pinned Wrangler preview found no live trigger or route
      changes; 46 tests passed. See [evidence](findings.md#2026-12-18--jolpica-live-config-drift-review).
- [x] **Open the Jolpica reader config PR — 2026-12-18:** [PR #26](https://github.com/aeleftheriadis/F1MauiApp/pull/26)
      to `master` at `ce18b00` contains only `tools/jolpica-cache/wrangler.live.toml`. All 46 tests and both
      pinned Wrangler dry runs passed in the isolated checkout. No merge or deploy.
- [x] **Land the reviewed Jolpica config — 2026-12-18:** the owner merged [PR #26](https://github.com/aeleftheriadis/F1MauiApp/pull/26)
      to `master` at `4e2e689`. Fetched and confirmed the live reader config matches the reviewed local file.
- [x] **External Jolpica writer — hosted staging rehearsal, 2026-12-14:** one [Actions run](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49361478765)
      published a verified staging batch, with zero artifacts. Disabled staging ingress and workflow, and removed
      the temporary Actions secret. [Evidence and terms](../superpowers/plans/2026-12-14-jolpica-actions-hosted-rehearsal.md).
- [x] **External Jolpica writer — local implementation, 2026-12-14:** collector and isolated writer passed
      35 Node 24 tests, Workerd KV/DO loopback and Wrangler dry run. [Implementation plan](../superpowers/plans/2026-12-14-jolpica-actions-writer.md).
      No deployment, workflow, credentials, or cron change.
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
- [x] **Step 2, production private Worker — accepted 2026-12-18:** scheduled batch is visible on the canonical
      reader, anonymous `401` and enrolled `200` verified. Owner accepted prior evidence without another manual check.
- [x] **Step 3, encrypted private Android and Windows packages — 2026-12-18:** [run 50237431386](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50237431386)
      at `556a122` passed preflight and both publish jobs. Downloaded all three artifact archives: one expected
      `.age` file per archive, each with a valid age header. See the [private build plan](../superpowers/plans/2026-12-13-encrypted-private-alpha-ci.md).
- [x] **Step 4, enroll and verify on both platforms — 2026-12-18:** Windows and the isolated Android emulator
      used separate keys and showed the 2026 Jolpica snapshot (25 drivers, 11 teams). Anonymous reads still return
      `401`. Release builds lack Ailoha; native UI automation and screenshots are recorded in [findings](findings.md#2026-12-18--private-alpha-release-acceptance).
- [~] Worker app attestation deferred until a real Play-signed candidate exists; no Windows/other-store exception.
      candidate can prove app identity; no Windows/other-store exception. See the [access design](../superpowers/specs/2026-12-13-worker-access-design.md).
- [x] **Worker CI implementation — 2026-12-13:** added the Blacktop PR check and manual version-only deploy
      workflow on `feature/worker-ci-deploy`. Both Worker suites, 17 deployment fixtures, workflow lint and
      lockfile Wrangler dry runs passed. See the [implementation plan](../superpowers/plans/2026-12-13-worker-ci-deploy.md).
- [x] **Worker CI environment setup — 2026-12-13:** owner reports the GitHub environment setup is done. No hosted
      run has validated the credentials yet. See [CI setup](../deploy/ci.md#deploy-workersyml--on-demand-cloudflare-deploys).
- [x] **Worker CI PR — 2026-12-13:** pushed `fc4c361` and opened [PR #23](https://github.com/aeleftheriadis/F1MauiApp/pull/23)
      against `master`. Local Worker tests and workflow lint passed; hosted checks were pending at handoff.
- [x] **Worker CI activation — verified 2026-12-18:** the first hosted runs already deployed
      [Blacktop](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49123060669) and
      [Jolpica](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49130103171). This corrects the earlier
      pending status. Worker runtime secrets stay in Cloudflare.
- [x] **Personal Blacktop gateway HTTP acceptance:** closed 2026-12-19 from owner user secrets (no values printed):
      `/health` 200; anonymous requests 401; authenticated `/f1/events?year=2026` 200 with cache, `/v1/weekend?year=2026`
      200 (`source=OpenF1`, `x-cache: MISS`), `/v1/calendar?year=2026` 200 (`source=Jolpica`), and
      `/v1/standings?year=2026&kind=drivers` 200 (`source=Jolpica`). Direct provider `BLACKTOP_KEY` call returned 200.
      Remaining: observe the timetable-only fallback on Windows/Android when OpenF1 is unavailable; not forced because
      OpenF1 currently supplies the timetable. See [the runbook](../deploy/blacktop-proxy.md#verify-and-configure-the-existing-gateway).
- [x] **Jolpica Workers Logs configuration — 2026-12-13:** captured the dashboard setting in `wrangler.live.toml`;
      locked Wrangler dry run passed. GitHub has not deployed this checkout.
- [x] **Encrypted private-alpha implementation — 2026-12-13:** added a manual GitHub Actions workflow, tested
      preflight, and documented ciphertext-only packaging and the separately encrypted device key. The public
      release workflow and installed APK are unchanged. See the [CI plan](../superpowers/plans/2026-12-13-encrypted-private-alpha-ci.md).
- [x] **Step 5, record the hosted build and enrollment — 2026-12-18:** the [runbook](../deploy/jolpica-cache.md#acceptance-record)
      links the hosted run, per-platform enrollment and snapshot evidence without credentials.
- [x] **Private-alpha PR reopened — 2026-12-18:** [PR #24](https://github.com/aeleftheriadis/F1MauiApp/pull/24)
      targets `master` at `246af48`; 64 Node tests, 373 .NET tests and actionlint passed locally. No merge or dispatch.
- [x] **Private-alpha PR merged — 2026-12-18:** all nine GitHub checks passed. PR #24 squash-merged to `master`
      at `78b00d9`; no branch deletion, production deploy, secret change or workflow dispatch.
- [x] **Normal private-alpha environment — 2026-12-18:** created with owner approval; verified exactly one
      deployment policy (`master`, branch), zero environment secrets, and the repository age recipient variable exists.
- [x] **Normal private-alpha GitHub secret — 2026-12-18:** owner set `JOLPICA_ALPHA_KEY`; GitHub metadata
      confirmed it in the `private-alpha` environment at 19:14 UTC. The value and live enrollment were not verified.
- [x] **Normal private-alpha dispatch — 2026-12-18:** owner reported enrolling the phone digest in Cloudflare
      and approved one run. [Run 50369797619](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50369797619)
      queued on `master` at `4e2e689`, 19 minutes after [scheduled publication](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50366176164).
- [x] **Normal private-alpha build — 2026-12-18:** run 50369797619 succeeded. GitHub lists the three expected
      artifacts (Android, Windows, enrollment); archive contents and installation have not been checked for this run.
- [x] **Local private-alpha decrypt tools — 2026-12-18:** copied `age.exe` and the matching identity into the
      owner-requested `.private-alpha/` directory. Verified Git ignores it and both files inherit the restricted
      Windows ACL. Originals retained; nothing staged.
- [~] Phone install acceptance remains owner-confirmed external device check; owner reports the private-alpha APK works and has observed Standings/Jolpica. Physical-device recheck is external; public `v0.1.0-alpha.6` cannot enroll.
- [x] **Private-key acceptance freshness:** closed 2026-12-19 19:08 UTC. The scheduled refresh published at
      `2026-12-19T18:35:09.622Z`; `verifyWorker` then passed (anonymous `401`, enrolled `200`, snapshot fresh). The
      earlier failure at `14:15:41.540Z` was the old 90-minute gate against the six-hour refresh cadence; the gate is now 72 hours.
      See [private-key recheck](findings.md#2026-12-19--private-key-recheck-and-gateway-aggregates).
- [~] **Android Archive report:** offline F1DB seed + date-verified detail implemented and Ailoha-verified; physical-phone retest is external. Original repro: no progress for 99 seconds on the same private-alpha APK in
      a clean Android emulator. A direct Jolpica archive probe returned `403` with a Cloudflare challenge;
      the private snapshot does not serve the archive index. See [findings](findings.md#2026-12-18--android-archive-report).
  - [x] 2026-12-18: explicit `403` stops the scan without clearing downloaded seasons. Red/green regression;
        all 361 Telemetry tests passed in an isolated copy.
  - [x] 2026-12-18: Ailoha Windows cached Archive and Android empty Archive showed the full `403` status above
        the list. Android retains its retry button. Screenshots are linked in findings.
  - [x] 2026-12-18: evaluated [supported Archive history sources](../research/2026-12-18-archive-history-sources.md).
        The official Jolpica delayed dump was also challenged; F1DB's anonymous release asset passed digest and
        coverage checks. Recommended a small offline seed generated in GitHub Actions, not a Worker change.
  - [x] 2026-12-18: owner approved the F1DB offline seed approach. The [design](../superpowers/specs/2026-12-18-offline-archive-index-design.md)
        defines shared wins and date-verified detail navigation; the production Worker is unchanged.
  - [x] 2026-12-19: implemented and locally verified the [offline Archive plan](../superpowers/plans/2026-12-18-offline-archive-index.md).
    - [x] 2026-12-18: pinned generator produced 1,161 races in 23,944 bytes; repeat output matched, Python and workflow lint passed.
    - [x] 2026-12-18: bundled data loads without HTTP, preserves SQLite, and counts shared wins; 366 telemetry tests passed.
    - [x] 2026-12-19: date-verified navigation and attribution implemented. 369 Telemetry tests passed; clean
          Debug builds on both platforms. Ailoha verified clean offline first open, shared-win search, records,
          blocked details without a calendar, and navigation with a cached date match on Windows and Android.
    - [x] 2026-12-19: the newer cached Jolpica row still opened Race Detail without calendar resolution in
          the controlled Windows check. [Screenshots and measurements](findings.md#2026-12-19--offline-archive-acceptance).
  - [~] Private-alpha physical-phone archive retest remains owner/external; local emulator/Ailoha evidence is recorded.
  - [x] 2026-12-19: F1DB offline detail bundle implemented (classification, qualifying, pit stops for 1,161 races; `f1db-archive-detail.json.gz` 682,850 B); Race Detail prefers it, so seeded Archive races open without Jolpica 403; Weekend shows source/timings-only. See [findings](findings.md#2026-12-19--f1db-offline-detail-and-weekend-source-label).
  - [~] 2026-12-19: public Worker access and aggregate adoption remain decisions; §T.8 Task 3/4 core flows are implemented with residual replaced-state/Back/TalkBack evidence follow-ups. See [403 handling](../research/2026-12-19-jolpica-403-handling.md).
- [x] **Private-alpha installation guide — 2026-12-18:** [README](../../README.md#install-the-private-alpha)
      covers mobile downloads, decryption, both platforms, device enrollment and snapshot verification.
- [~] Broader hosted staging/activation checks remain external; local/private-alpha and production-reader HTTP evidence is recorded.
      three routes at HTTP level. Still verify Season and Archive → Race on both clients, stale-age/TalkBack,
      the other staged outage cases, private Release candidates, and hosted upstream reachability and quota before
      activation. See [the runbook](../deploy/jolpica-cache.md).
- [x] OpenF1 schedule-caching revisit deferred until Jolpica pilot measurement; no action now.
- [x] Android build verified locally 2026-11-28: `dotnet build -f net11.0-android -c Debug` succeeds with 0 errors and
      produces `com.companyname.f1mauiapp.apk` + `-Signed.apk`, with `Sentry.dll` and the Android bindings packed in.
- [~] iOS compile requires macOS/Xcode; unavailable on this Windows host (recorded, not passed).
- [x] Native Android crash frames — S.2 closed with NDK fixture/comment/research; `debug_meta.images[].code_file` path scrubbing covered by `CrashDigestTests`.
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
- [~] Interaction side remains covered by Appium/selection flows rather than a pixel golden; renderer goldens cover drawing only.
      Android now covers Results replay selection, archive search and segment interactions (6/6 suite); Windows still
      has only 3 smoke flows and no renderer/selection interaction. The earlier "neither suite touches a selection"
      wording was stale.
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
- [~] iOS UI automation requires macOS/xcuitest; unavailable on this host.
- [x] Accepted, not fixed: `android.permission.USE_BIOMETRIC` appears in the APK although nothing uses biometrics — it comes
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
- [x] `dotnet/maui-labs` deferred until packages leave prerelease; revisit conditions recorded in research.
      `docs/research/2026-11-29-maui-labs-tooling.md`. Nothing to do today: the useful parts are the **accessibility
      skill** (meets the TalkBack gap) and **`Microsoft.Maui.Build.AppProjectReference`** (would kill the hand-probed
      artifact paths in the Windows UI test and in the release workflow's upload steps). Its DevFlow agent is **not**
      wanted: `Ailoha.Agent.Maui` already is this app's in-app agent, and two would be one too many. Adopt only on all
      four conditions in the doc, pinned to exact versions.
- [x] §T leftovers: T.2/T.7 hero fallback and T.5 heading levels implemented 2026-12-19; T.4 fixed; T.6 people-run comprehension/TalkBack gates remain human follow-ups.
      passes a circuit name to a GP-name catalogue — never matches), T.3 (labels revisited by T.8; do not rename a
      recorded replay screen to **Live**), T.4 (Facts toolbar has four items against a measurement taken at three), T.5 (no page sets
      `SemanticProperties.HeadingLevel`), T.6 (the two self-explanatory gates, Gate B needs people), T.7 (the rest).
- [x] §T.6 Gate A first-screen audit — 2026-12-20: [15 Android / 14 Windows destinations, copy fixes and captures](findings.md#2026-12-20--gate-a-first-screen-comprehension). Windows has no More screen.
- [~] §T.6 Gate B, native TalkBack, and narrow Android toolbar/section label clipping remain separate follow-ups.
- [x] 2026-12-21: Rechecked the blocked Windows Gate A screens after closing the older debug window. Captured
      eight screens; concurrent launch still fails, single launch works. See [evidence](findings.md#2026-12-21--windows-launch-recovery-and-replay-loading-feedback).
- [ ] App-wide data loading feedback — [implementation plan](../superpowers/plans/2026-12-20-loading-feedback.md).
      The initial loading-feedback PR (#43) merged; the verification and rollout items below remain open.
  - [x] 2026-12-20: Facts pilot passed focused Ailoha checks on Windows and Android; re-review confirmed cached rows,
        source, and timestamps remain visible through failed refresh. See [evidence](findings.md#2026-12-20--facts-loading-pilot).
  - [x] Calendar, list, Archive and detail-page changes are in place. 2026-12-25 reconciliation proved the final
        fixture timeout was caused by the pre-fix fixture timetable lacking a Race session slot; the fixture was
        fixed, `FactsCachedRefreshKeepsFullRealizedRowsAndSource` and the strengthened UI script passed locally,
        and independent review approved. Final live Ailoha re-run remains open.
        [Sweep evidence](findings.md#2026-12-25--remaining-work-sweep).
  - [x] 2026-12-21: Task 3 replay, Pit Wall, Track, and Settings loading implemented on `fix/replay-loading-feedback`;
        10 regression checks and focused Ailoha on both platforms. See [evidence](findings.md#2026-12-21--windows-launch-recovery-and-replay-loading-feedback).
  - [x] 2026-12-21: Android Appium device targeting corrected (`appium:udid`); final suite passed 7/7 on `emulator-5564`.
  - [ ] Task 4 app-wide acceptance: complete cold/failed/cached refresh walkthrough, light mode and native speech.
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
- [~] §T.1 iOS compile requires macOS/Xcode; unavailable on this host.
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
- [~] §T.8 device baseline/design journeys remain partially open (Task 1 native speech, Task 3/4 device flows); prior/current evidence recorded in findings.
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
  - [x] Task 1 implementation — 2026-12-19: generation-bound runner, coherent Timing reads, and Pit wall phase badge.
        Windows and Android verified ended → failed replacement in Timing; 377 Release Telemetry tests passed.
        [Builds, UI evidence and gaps](findings.md#2026-12-19--t8-replay-state-and-timing-acceptance).
  - [~] Task 1 native speech recheck requires human/TalkBack; managed path verified.
  - [x] 2026-12-19: Pit wall classification/context is generation-bound — rows/readouts clear on a new generation, the page keys attempted loads on generation, stale post-await writes are discarded, and Tick reads only the loaded generation via TryReadReplay. News/Media remain independent. No app unit-test project; verified by build and review.
        Previous evidence: old data from the previous session after a replacement; News/Media independent.
  - [x] Controlled Track late-photo evidence (`a9e407d`): the 2026-12-20 gated logs from `49f8f90` show Montréal →
        Monte Carlo (generation 2 → 3) on Windows and the Android emulator: no stale photo, credit or notification;
        busy/status stayed with Monte Carlo. The atlas picker guards are unchanged at `8ef3617`.
        [Probe evidence](findings.md#2026-12-20--track-late-photo-acceptance).
  - [~] Track stale outline, photo and auxiliary completions and errors: page/view-model guards implemented
        2026-12-25; managed stale-outline regression passes. Page-level runtime evidence and Ailoha remain open.
        [Source review](../../specs/ready-track-late-photo-cancellation.md#not-covered-by-the-gated-photo-probe)
        and [sweep evidence](findings.md#2026-12-25--remaining-work-sweep).
  - [~] Track atlas/replay: Ailoha verified Yas Marina → Jeddah 404 on both platforms and a delayed real Melbourne
        outline on Windows. Native contextual entry via Task 3 remains a follow-up.
        [Track evidence](findings.md#2026-12-19--t8-track-atlas-selection).
  - [x] 2026-12-20: Measured the real Pit Wall replay tick on Windows Release (128 ticks each playing and ended).
        [Baseline and repeat steps](../../benchmarks/F1App.Benchmarks/BASELINE.md#maui-pit-wall-replay-tick--2026-12-20).
  - [x] [Replay tick evidence closeout](findings.md#2026-12-22--replay-tick-evidence-closeout) (`1aa0559`):
        current Release build passed; suite evidence was historical (2026-12-20, 15/15) until the 2026-12-25 rerun on `0a9b403`
        recorded 15/15, 0 errors, exit 0, 184.93 s in `benchmarks/F1App.Benchmarks/BASELINE.md`.
  - [~] Task 3 contextual Weekend → Results → Timing/Map handoff: **implemented core 2026-12-19** — typed Weekend context, `View session results`, contextual fixed Results without entry replay, transient pages, generation-bound replay links and replaced-state Timing; Android Ailoha verified Weekend → Practice 1 → Replay → Timing/Map. Android UI smoke covers Weekend → Results → replay link → Back (**7/7**), and Windows UI smoke covers Weekend → Results → replay link (**4/4**). The 2026-12-21 follow-up verified forced replacement on both platforms; native focus/speech remains open.
  - [~] Task 4 Season race-detail/replay split: **implemented core 2026-12-19** — Season rows carry `RaceWeekend`, separate `Open race details`/`Replay race` actions, row season/round identity, future-detail guard; Windows verified Australian GP detail (F1DB 22/19/30). Android clean-state Season had no calendar (direct 403), so device check was Windows-only.
  - [x] 2026-12-20: [Residual navigation evidence](findings.md#2026-12-20--navigation-residual-evidence-on-windows-and-android): contextual Timing/Map Back returned to Results and then Weekend on both platforms. Windows China Race Detail Back preserved the viewport; China and Australia recorded Timing loaded, while Japan showed unavailable without stale rows. Builds clean; Appium Windows 4/4 and Android 7/7.
  - [x] 2026-12-21: [Contextual navigation evidence](findings.md#2026-12-21--contextual-navigation-residual-evidence):
        forced replacement cleared Timing rows and Map geometry/markers on both platforms. Abu Dhabi and China
        replays worked on Windows and Android (Weekend on Android); Android retained the China Weekend scroll on Back.
  - [x] 2026-12-22: [Windows Season Detail Back](findings.md#2026-12-22--windows-season-detail-back-keyboard-focus)
        restored keyboard focus to the exact China details action without moving the viewport. Ordinary tab and
        Archive Back did not refocus that action.
  - [x] 2026-12-25: honest User-Agent fix resolved direct Jolpica 403; Android Season Detail Back returned to Season with R01/R02 bounds preserved (`unblock-21`/`unblock-22`), and future-row device capture (cached 2026 calendar, clock temporarily 2026-03-01) showed `NEXT RACE`/`IN 13d` rows and the `Race details publish after the race starts.` reason without opening details (`unblock-23`/`unblock-24`). Windows origin focus/scroll and native app-specific speech remain open.
  - [ ] 2026-12-22: [Remaining T.8 navigation acceptance plan](../superpowers/plans/2026-12-22-t8-navigation-acceptance.md)
        started after PR #49. A–C have device evidence, with a Windows focus fallback. D still needs a real
        future round without clock changes and a positive trace control; E requires native reader observation.
  - [x] Journeys 2–5 protocol — done 2026-12-06: four agents prepared the [device checklist](../research/2026-12-06-navigation-device-checklist.md).
  - [~] Journeys 2–5 serial device run remains human/external; later Ailoha passes cover parts.
  - [x] Journey 3 prerequisite mapping — 2026-12-19: `JolpicaStandingsClient` keeps the driver's published `SubjectId`.
        Direct and snapshot DTO paths have regression assertions in the passing suite.
  - [~] Journey 3 native acceptance requires published Standings/career rows on device; data-path assertions pass.
        separately on Windows and Android.

## Unblock wave (2026-12-25)

Full evidence: [findings](findings.md#2026-12-25--unblock-wave-honest-user-agent-populated-android-states-notifications-navigation).

- [x] **Honest HTTP User-Agent fix** (`src/F1App.App/MauiProgram.cs`): replaced spoofed Windows-browser UA that made
  Jolpica answer 403 with `f1telemetry/0.1 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)`;
  measured 200 on Jolpica, OpenF1, Wikimedia API, FIA and all 13 RSS feeds. Corrected the 2026-12-19 403 research note.
- [x] **Android populated Archive NORMALISED**: 506 real 2026 `season_results` rows cached; coverage 1 of 77 seasons /
  23 of 1161 races; populated ranks (Antonelli 411, Verstappen 321, Russell 260, Hamilton 256, Norris 251, Leclerc 228).
- [x] **Android populated Paddock Season profile**: Kimi Antonelli 23 races, 22 of 23 classified (95.7%), 21 of 22
  points-finish (95.5%), -1.1 places grid-to-finish over 22 classified races.
- [x] **Android populated What-if**: R23 picker, Antonelli P1 442→467 (+25), Verstappen P2 341→359 (+18), partial 2 of 25,
  reset restored 0 deltas, R22/R23 assignment persistence; clock-shift provenance caveat documented.
- [x] **Android notifications**: 3 real alarms, exact/inexact fallback, scheduled delivery at 10:15Z (`Session reminder:
  Practice 3`), cancellation, changed-timetable removal, reboot restore and timezone restore verified; emulator cleaned
  and clock restored. OS-disabled-with-permission branch and app-specific TalkBack notification speech remain open.
- [x] **Android navigation**: Season Detail Back scroll/bounds preserved; future-row device reason and zero-detail-open
  captured; TalkBack bound/TTS pipeline partially observed.
- [x] **Android UI suite**: `F1App.UITests.Android` 7/7 passed after the UA fix (and rerun after clearing a stale
  system-UI ANR dialog left by the TalkBack probe).
- [x] **Windows Ailoha/UI**: this wave's missing app-data override was addressed in Unblock wave 2 below.
- [ ] Remaining external/human gates: OS-disabled notification branch, app-specific TalkBack/Narrator speech, Gate B,
  physical phone, iOS, live timing, owner decisions, optional backfill.
- [x] **Unused OpenSans fonts removed** with explicit owner approval: `OpenSans-Regular.ttf` and `OpenSans-Semibold.ttf`
  deleted; `OFL.txt` (Barlow licence) stays; no source references; Release builds and format checks pass.

## Unblock wave 2 (2026-12-25)

Branch `work/remaining-all` from `master` `3df3166`; full evidence:
[findings](findings.md#2026-12-25--unblock-wave-2-isolated-windows-lane-android-loadingnavigation-both-ui-suites-green).

- [x] **Windows isolated app-data seam** — moved `AppDataPath` to Telemetry (Debug-only `F1APP_DATA_DIR`), added
  `AppDataDirectory`, updated DB/logs/live-frames/fixture and disabled Ailoha file logging under the override;
  `AppDataPathTests` added. Release ignores the override. First pre-guard launch appended 482 bytes to the owner
  Ailoha log; afterward owner snapshots stayed byte-for-byte unchanged.
- [x] **Windows UI interaction suite** — fixed desktop tab `Title` and test helper to use flyout group + destination
  tab and first replayable session; `F1App.UITests.Windows` **7/7 passed in 29 s**.
- [x] **Windows Ailoha evidence** — populated Position changes, populated NORMALISED (after Paddock cached 506 rows),
  populated Paddock profile, explicit What-if complete-season unavailable, Settings reminders unsupported; Contextual
  Back preserves bounds/scroll but native UIA focus stayed `Open Navigation` (keyboard/click fallback; no Narrator claim).
- [x] **Android loading/navigation pass** — `F1App.UITests.Android` **7/7 passed**; Facts cold/refresh, Season cold,
  Standings, News, Archive, Paddock, Results states observed; Ticket B Android Back preserves contextual links and
  Weekend row bounds/scroll; ended replay keeps final frame. Remaining loading gaps: Settings live-feed, Race
  Detail/Position loading, Archive download, News refused/settled refresh, Windows Facts loading.
- [x] **Plan/spec reconciliation** — loading-feedback plan Tasks 1–3 checked off; stale replay-tick/session-notification/
  Track/Windows-UI/TODOs statuses updated; Windows Ailoha evidence recorded for worm chart, normalised, Paddock and
  What-if (with documented Android clock-shift caveat).
- [ ] Remaining external/human gates: native Narrator/app-specific TalkBack speech, OS-disabled notification branch,
  Gate B, physical phone, iOS, live timing, owner decisions, optional backfill; Track Follow residual runtime probe
  not reproduced.
- [x] **Final branch verification (2026-12-25):** Telemetry 527/527, Visuals 27/27, Windows Appium 7/7 (44 s),
  Android Appium 7/7 (1 m 26 s), Windows/Android Release builds 0/0, seven format checks clean, `git diff --check` clean.

## Unblock wave 3 (2026-12-25)

Branch `work/jolpica-results-fallback` from `master` `aee4e0e`; full evidence:
[findings](findings.md#2026-12-25--unblock-wave-3-jolpica-backed-results-fallback).

- [x] **Jolpica-backed Results fallback** — Race-only `401` fallback with date-verified selected season/round;
  classification-only Jolpica read; position/code/constructor/points/status/places rows; `—` for OpenF1-only columns;
  explicit `Jolpica classification · OpenF1 restricted` status; Practice/qualifying keep the signpost.
- [x] **Verification** — Telemetry 528/528, Visuals 27/27, `ResultsSelectionChecks` 30/30; Windows Appium 7/7 (43 s);
  Windows/Android Release builds and Android Debug build/install 0 warnings/0 errors; Domain/Telemetry/Telemetry.Tests
  format checks clean; `git diff --check` clean.
- [ ] Device fallback screenshot/Ailoha state remains unexercised because an OpenF1 `401` cannot be induced without
  altering provider access; existing UI suites do not cover the fallback branch. Android UI suite rerun was blocked by
  a fresh-boot `com.android.systemui` ANR dialog over the focused app; recorded in findings.

## Unblock wave 4 (2026-12-25)

Branch `work/circuit-location-map` from `master` `7baba2c`; evidence in findings and research doc.

- [x] **Circuit venue location map** — added `Mapsui.Maui` 5.3.0, `VenueCoordinates`, exact coordinate display and
  `circuit.open-map` entry on `CircuitRecordPage`, transient `CircuitLocationMapPage` with OSM tiles (app User-Agent,
  7-day cache, visible attribution), labelled point, zoom/recenter controls, exact lat/lon and loading/ready/failure/
  missing states; route `circuit-map` and DI registrations added.
- [x] **Tests and builds** — Telemetry 529/529, Visuals 27/27, `ResultsSelectionChecks` 32/32; Windows/Android Release
  builds 0/0; Android Debug build/install 0/0; format and diff checks clean.
- [x] **Runtime evidence** — Windows dark screenshot at Yas Marina `24.4672, 54.6031`
  (`%TEMP%/f1-map-verify/map9.png`); Android light screenshot at Silverstone `52.0786, -1.01694`
  (`%TEMP%/f1-map-verify-android/map.png`); OSM tile request 200 PNG verified with app User-Agent.
- [ ] iOS needs a macOS host. Later runs covered
  [Android theme and offline](findings.md#2026-12-26--spec-kit-feature-003-venue-map-acceptance-on-android),
  [Windows live theme switching](findings.md#2026-12-31--windows-venue-map-live-theme-switch) and
  [Windows tile-host failure](findings.md#2026-12-31--windows-venue-map-tiles-unreachable).


### Spec Kit feature 003 — 2026-12-26

Branch `003-venue-map-acceptance` from `817dee6`. Spec, plan and tasks in `specs/003-venue-map-acceptance/`.
Evidence in [findings](findings.md#2026-12-26--spec-kit-feature-003-venue-map-acceptance-on-android).

- [x] Android: reached the venue map; zoom in/out, centre on pin and pan work; live dark → light switch on the open
  map keeps the zoomed view; offline shows the honest tile failure with coordinates, attribution and controls, and
  recovers when the network returns. No production code changed.
- [ ] Still open: pinch-zoom, copyright-link activation, keyboard focus, screen reader and large text. Windows
  [live theme switching](findings.md#2026-12-31--windows-venue-map-live-theme-switch) and
  [tile-host failure](findings.md#2026-12-31--windows-venue-map-tiles-unreachable) passed separately.
- [x] Committed, bumped to 0.4.5, opened PR [#63](https://github.com/aeleftheriadis/F1MauiApp/pull/63).
