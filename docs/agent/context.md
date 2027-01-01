# F1 Maui App — agent context

Entry point. Offline-first F1 companion, pure C# MAUI UI, open APIs only (OpenF1, Jolpica, Wikimedia Commons, RSS).
Data-source rules and per-source limits live in `AGENTS.md` (project root); architecture in `docs/architecture.md`,
decisions in `docs/adr.md`, the value-ordered work list in `docs/plan.md` (that file is the execution ledger:
items are marked done as they land).

- [Spec Kit 006 — Track stale-guard runtime](../../specs/006-track-stale-guard-runtime/tasks.md):
  controlled Follow → Circuit atlas acceptance passed on isolated Windows and Android fixture builds.
  [Device evidence](findings.md#2026-12-30--track-stale-guard-runtime-acceptance); no production code changed.
- [Agent tooling (2026-12-26)](findings.md#2026-12-26--microsoft-spec-kit-pi-integration-and-nightmanager-removed):
  Spec Kit CLI 1.5.1 and Pi integration replaced Nightmanager. Corrected 2026-12-29: the constitution is no
  longer a placeholder; [PR #61](https://github.com/aeleftheriadis/F1MauiApp/pull/61) adopted it for feature 001.
- [Remaining work sweep (2026-12-25)](findings.md#2026-12-25--remaining-work-sweep): eight reviewed implementations
  merged in PR #52 (`0a9b403`) (Track guards, Race Detail position changes, Archive normalised points, Paddock season
  profile, Android session reminders, What-if calculator, Windows UI interaction tests, loading-feedback reconciliation).
  A post-merge follow-up wave (same day) applied rank/selector/status-refresh hardening, deterministic future-row and
  SQLite runner fixes, ledger reconciliation and a 15/15 benchmark rerun; see
  [post-merge follow-ups](findings.md#2026-12-25--post-merge-follow-up-wave). Automated checks pass; Ailoha/device/UI-execution
  and owner/hosted decisions remain listed in [tasks](tasks.md#post-merge-follow-up-wave-2026-12-25) and [TODOs](../../TODOs.md).
- [Unblock wave 4 (2026-12-25)](findings.md#2026-12-25--unblock-wave-4-circuit-venue-location-map-mapsui--osm):
  added Mapsui.Maui 5.3.0 and a Mapsui + OpenStreetMap venue map opened from `CircuitRecordPage`'s exact-coordinate
  **View on map** action; `VenueCoordinates`, labelled pin, zoom/recenter controls, visible attribution and exact
  LAT/LON display. Verified by Telemetry 529/529, Visuals 27/27, `ResultsSelectionChecks` 32/32, clean Windows/Android
  builds, Windows dark and Android light runtime screenshots. Live theme switching passed on both platforms
  ([Windows evidence](findings.md#2026-12-31--windows-venue-map-live-theme-switch)). The
  [Windows tile-host failure check](findings.md#2026-12-31--windows-venue-map-tiles-unreachable) also passed;
  iOS remains open.
- [Unblock wave 3 (2026-12-25)](findings.md#2026-12-25--unblock-wave-3-jolpica-backed-results-fallback):
  implemented Race-only Jolpica classification fallback when OpenF1 returns `401`: date-verified selected
  `(season, round)`, classification-only fetch, explicit source status, `—` for OpenF1-only columns; Practice/qualifying
  remain signposted. Verified by Telemetry 528/528, Visuals 27/27 and `ResultsSelectionChecks` 30/30;
  [later device acceptance](findings.md#2026-12-30--results-race-fallback-device-acceptance) passed with the Debug HTTP fixture.
- [Unblock wave 2 (2026-12-25)](findings.md#2026-12-25--unblock-wave-2-isolated-windows-lane-android-loadingnavigation-both-ui-suites-green):
  added a Debug-only `F1APP_DATA_DIR` isolated app-data seam and fixed Windows flyout/tab interaction tests; Windows
  Appium/WinCore `F1App.UITests.Windows` **7/7** passed and Android `F1App.UITests.Android` **7/7** passed. Windows
  Ailoha captured populated Position changes, NORMALISED, Paddock profile, complete-season What-if unavailable and
  Settings reminders unsupported; Android loading/navigation pass captured contextual Back bounds/scroll, ended
  replay, loading and empty states. Owner Ailoha file log was appended 482 bytes by the first pre-guard launch;
  later owner snapshots were unchanged. Remaining external/human gates and Track Follow residual remain open.
- [Unblock wave (2026-12-25)](findings.md#2026-12-25--unblock-wave-honest-user-agent-populated-android-states-notifications-navigation):
  corrected the direct Jolpica 403 root cause (spoofed browser User-Agent; honest `f1telemetry/0.1` returns 200), which
  also unblocked populated Android Archive NORMALISED, Paddock Season profile, What-if, Android Season Detail Back and
  future-row device evidence. Android notification scheduling/delivery/exact fallback/reboot/timezone restore were
  verified on emulator-5554; `F1App.UITests.Android` passed 7/7. Windows Ailoha/UI remains blocked on an owner/admin
  isolated account or Sandbox (interactive session exists, but no app-data override and owner profile untouched);
  OS-disabled notification branch, app-specific TalkBack speech, Gate B, physical phone, iOS, live timing and owner
  decisions remain open.
- [Android verification wave (2026-12-25)](findings.md#2026-12-25--android-verification-emulator-5554-debug-apk):
  emulator-5554 + Appium unblocked the Android UI suite (7/7) and real Ailoha/adb evidence for the new features,
  settings notifications permission/status paths, Track atlas and loading states; the Position-changes overlap found
  there was fixed and confirmed via direct adb screencap. Windows Ailoha/UI execution, populated cached-data views,
  future-session notification delivery and native speech remain open. Hosted metadata/boundary checks and owner
  decision briefs are in [findings](findings.md#2026-12-25--hosted-metadata-verification-and-blocked-decision-briefs).
- [Backlog integration and open native checks](tasks.md#backlog-follow-through-2026-12-23): reviewed Track and Archive
  fixes, Results request checks, and loading inventory. Evidence and the isolated Windows-profile blocker are in the ledger.
- Alpha release: [Android signing recovered on hosted run 19](findings.md#2026-12-20--master-alpha-android-signing-failure).
  Use `org.f1telemetry.companion-Signed.apk`; the extra APK attachment is tracked in [tasks](tasks.md#master-alpha-release-recovery-2026-12-20).
- Nightmanager: [readiness audit and consolidated branch](findings.md#2026-12-20--nightmanager-readiness-and-branch-consolidation).
  The [queue](../../TODOs.md) keeps the detailed block reasons. The round-number seam is the best unattended candidate.
- Recovered the unfinished `agy` session on 2026-12-06. The [§T.1 plan](../superpowers/plans/2026-12-06-fetch-result-nothing-published.md)
  is implemented; the only open acceptance item is the iOS compile. See [tasks](tasks.md) and [handoff evidence](findings.md#2026-12-06--agy-handoff).
- [Approved loading feedback design](../superpowers/specs/2026-12-20-loading-feedback-design.md): skeletons for cold
  loads, explicit outcomes on failure, and progress without hiding usable cached data. The
  [implementation plan](../superpowers/plans/2026-12-20-loading-feedback.md) is partially implemented in merged PR #43;
  the [Facts pilot](findings.md#2026-12-20--facts-loading-pilot) passed Windows and Android and cleared re-review.
  [Replay loading follow-up](findings.md#2026-12-21--windows-launch-recovery-and-replay-loading-feedback) records
  the focused Windows/Android evidence, single-instance Windows recovery, and outstanding acceptance checks.
- [Archive → Silverstone fixes](findings.md#2026-12-31--archive-and-circuit-fixes-journey-2-recheck): Windows keyboard
  activation, Android scaled row heights and removal of the unsupported circuit year.
- [Journey 3 — 2024 Standings → careers](findings.md#2027-01-01--journey-3-2024-standings-to-careers):
  both career pushes and Back year/row retention observed. The unknown team year was fixed and checked on Windows
  and current Android; remaining keyboard and native speech checks are in the [task ledger](tasks.md#2027-01-01--journey-3-2024-standings-to-careers).
- [Backlog audit and Facts overflow](tasks.md#2027-01-01--backlog-audit-and-facts-overflow): shipped Spec Kit work,
  remaining UI checks, and provider/human/owner gates are tracked separately.
- [Navigation review](../research/2026-12-06-navigation-ux-review.md) and [approved §T.8 plan](../superpowers/plans/2026-12-06-weekend-season-navigation.md).
  [Replay-state acceptance](findings.md#2026-12-19--t8-replay-state-and-timing-acceptance) verified ended and failed
  replacement in standalone Timing on Windows and Android. The atlas, typed Weekend/Season handoffs and Pit Wall
  generation guard are implemented. The [residual evidence](findings.md#2026-12-21--contextual-navigation-residual-evidence)
  records forced replacement, Back and two recorded races on both platforms. Windows Results focus passed for
  Timing and [Replay Map](findings.md#2026-12-31--windows-results-replay-map-back-focus). Android Season Detail
  Back retained the viewport. Future-row traces, Windows Weekend-row focus and native speech remain open; see [tasks](tasks.md).
  No repo adoption of Spec Kit for the 2026-12-06 navigation work; see the [2026-12-26 Spec Kit setup](findings.md#2026-12-26--microsoft-spec-kit-pi-integration-and-nightmanager-removed).
- [Critical UX and race context](../plan.md#t9-critical-ux-and-race-context) is the owner’s current priority.
  [Baseline and screenshots](findings.md#2026-12-19--critical-ux-baseline) cover Pit Wall, Paddock, Season and
  Weekend. The shared race-selection contract must be settled before multiple screens implement it independently.
- [Jolpica alpha cache](../superpowers/plans/2026-12-06-jolpica-alpha-cache.md): approved Worker and opt-in app path
  are in this worktree. [Parallel verification](findings.md#2026-12-06--parallel-jolpica-follow-up) added a local outage
  rehearsal. The [Durable Object gate](findings.md#2026-12-06--refresh-gate-implemented-locally) is now locally verified;
  [Hourly cron is registered](findings.md#2026-12-13--hourly-jolpica-cron-enabled), but the first scheduled fill and
  hosted recovery remain unverified. The alpha origin remains unset. The owner requires
  [proof of app identity for both Workers](findings.md#2026-12-13--app-identity-is-required), not a client API key.
  [Private HTTPS enrollment rehearsal](findings.md#2026-12-13--private-alpha-https-enrollment-rehearsal): Windows and
  Android Standings loaded with an accepted key; fallback was attempted but direct Jolpica returned 403. Staging is
  disabled. The canonical Worker now serves the protected version at 100%; live anonymous and wrong-key requests
  returned 401. The owner's key passed the gate and reached a cache miss. Verify the first scheduled fill and
  authorized 200 before removing the rehearsal Worker. See the [operator runbook](../deploy/jolpica-cache.md#private-alpha-access).

- [Worker CI PR #23](https://github.com/aeleftheriadis/F1MauiApp/pull/23) merged to `master`; its first hosted
  deployment requires separate approval. The [encrypted private-alpha plan](../superpowers/plans/2026-12-13-encrypted-private-alpha-ci.md)
  is on `feature/jolpica-worker-observability`. Its GitHub Actions build is gated on a fresh production calendar:
  the 17:33 UTC probe on 2026-12-13 accepted the key, but calendar and standings both returned 404 cache miss.
  See the [CI enrollment runbook](../deploy/jolpica-cache.md#4-build-and-download-the-encrypted-private-alpha).
  The [external refresh writer](../superpowers/plans/2026-12-14-jolpica-actions-writer.md) passed a
  [one-off hosted staging rehearsal](../superpowers/plans/2026-12-14-jolpica-actions-hosted-rehearsal.md).
  Staging ingress is disabled. On 2026-12-17 [PR #25](https://github.com/aeleftheriadis/F1MauiApp/pull/25) merged;
  the separate production writer is deployed, the old Cloudflare cron is off, and the six-hour Actions schedule
  is enabled. The [first observed run](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50185143173) published
  successfully; its snapshot was already stale for the build at the 05:48 UTC check on 2026-12-18. See the
  [cutover plan](../superpowers/plans/2026-12-17-jolpica-actions-cutover.md) for the enable receipt. The
  [encrypted build and per-device enrollment](../deploy/jolpica-cache.md#acceptance-record) passed on Windows Release
  and an isolated Android Release emulator. [UI evidence](findings.md#2026-12-18--private-alpha-release-acceptance)
  records the digest-only update and the Release Ailoha limitation. The final workflow merged to `master`
  in [PR #24](https://github.com/aeleftheriadis/F1MauiApp/pull/24) at `78b00d9`. The normal `private-alpha`
  environment allows only `master` and contains `JOLPICA_ALPHA_KEY`. Confirm the live digest before dispatch.
  The [live reader config review](findings.md#2026-12-18--jolpica-live-config-drift-review)
  verified that the empty cron matches production. [PR #26](https://github.com/aeleftheriadis/F1MauiApp/pull/26)
  landed the config on `master` at `4e2e689`.
- [Archive history source evaluation](../research/2026-12-18-archive-history-sources.md): Jolpica's delayed dump
  was also challenged. The owner approved bundling a small F1DB seed. See the [design](../superpowers/specs/2026-12-18-offline-archive-index-design.md)
  and [implementation plan](../superpowers/plans/2026-12-18-offline-archive-index.md). The local implementation
  passed [offline Archive acceptance](findings.md#2026-12-19--offline-archive-acceptance) on Windows and Android
  emulator. The owner's phone still needs an updated private-alpha build; production was not changed.
- [Jolpica 403 handling](../research/2026-12-19-jolpica-403-handling.md) (2026-12-19): direct Jolpica remains
  `403 cf-mitigated: challenge`; a Worker cannot bypass it. Worker 403 backoff, clear client status, the Pit wall
  generation fix, and the owner-approved **F1DB offline detail bundle** (classification/qualifying/pit stops for
  1,161 races) are in the worktree. Weekend labels its timetable source/timings-only state. §T.8 Task 3/4 core flows
  (Weekend→contextual Results→Timing/Map; Season detail/replay split) are implemented with Android/Windows Ailoha
  evidence and residual replaced-state/Back/TalkBack follow-ups. Selected-race resolution now uses the same
  OpenF1 → Blacktop composer fallback as the initial Weekend load. Public Worker access and aggregate adoption remain
  decisions. See [F1DB detail findings](findings.md#2026-12-19--f1db-offline-detail-and-weekend-source-label).
- [Personal Blacktop gateway](../deploy/blacktop-proxy.md#verify-and-configure-the-existing-gateway): hosted
  deployment, anonymous rejection, authenticated timetable and aggregate HTTP checks verified; on-device fallback
  remains open because OpenF1 currently supplies the timetable.
- 2026-12-12: [full Windows/Android Ailoha review](../research/2026-12-12-windows-android-ailoha-review.md) found
  a duplicate-route crash on Android text-size change, stale Timing rows and mixed palettes. The
  [regression recheck](findings.md#2026-12-12--ailoha-regression-recheck) verified the fixes and real moving
  replay markers on Windows and Android Debug. The [Android timing-table follow-up](findings.md#2026-12-12--android-timing-table-text)
  verified the scaled-text fix at 1.0× and 1.3×. The [Track caption follow-up](findings.md#2026-12-12--track-replay-and-atlas-caption)
  verified replay and atlas labels on both platforms. The [shutdown probe](findings.md#2026-12-12--replay-shutdown)
  covers disposal with an in-flight replay and a queued switch. [Results selection acceptance](findings.md#2026-12-12--results-selection-acceptance)
  verified cold and changed selections. [Results Reload recovery](findings.md#2026-12-12--results-reload-recovery)
  then verified recovery from a cached empty timetable on both platforms. [Native TalkBack](findings.md#2026-12-12--native-talkback-acceptance)
  verified one spoken reason per new Timing failure and none on unchanged reopen. Android Release passed after
  an SDK-managed Crossgen2 restore; the iOS compile remains open. The
  [dependency refresh baseline](../research/2026-12-12-dependency-refresh.md) tracks the applied Jolpica bump and
  pending Blacktop/NuGet batches.
- Build gate: `dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0` → 0 warnings/0 errors.
- Smoke: run the built exe, then read the app log walk (`walk -> ... complete`).
- `docs/design/pitwall-prototype-4.html` — visual reference (5 tabs: Season, Pit wall, Paddock, Archive, Media).

## Ailoha (dev-only UI agent)

`ailoha` inspects the running app from a terminal: screenshots, taps, logs, network, device info.

- CLI at `~/.ailoha/bin/ailoha` (0.2.4); skills in `.claude/skills/ailoha-*`.
- App side: `Ailoha.Agent.Maui` 0.2.4 (version in `Directory.Packages.props`), referenced **only when
  `Configuration == Debug`** and registered with `builder.AddMauiDevFlowAgent(...)` inside `#if DEBUG` in
  `MauiProgram.cs`, placed **after** `UseMauiApp`. Verified 2026-11-28: Debug output carries
  `Ailoha.Agent.Core.dll` / `Ailoha.Agent.Maui.dll` / `Ailoha.Logging.dll` and the agent answers on 11233;
  Release output carries none of them and the running release process opens no agent port.
- Controls carry `AutomationId`s (`PitWallSection0..3`, `SeasonYearPicker`) because text is localisable and ids
  are not — and because this agent reports an id-bearing control's `text` as its id, so text queries no longer
  match it.
- Known CLI defect: `ui tree` / `ui query` return `[]` for this app; the agent's HTTP API works
  (`curl "http://127.0.0.1:11233/api/v1/ui/tree?depth=16"`).

## Android toolchain (this machine)

- Real SDK: `C:\Program Files (x86)\Android\android-sdk` — build-tools 36/37, platforms android-36/37.0/37.1,
  emulator, and the android-36 `google_apis_playstore/x86_64` system image the AVD `pixel_7_-_api_36_0` needs.
- `ANDROID_HOME` and `ANDROID_SDK_ROOT` are set at **User** scope to that path (fixed 2026-11-28). Before that they
  inherited `%LOCALAPPDATA%\Android\Sdk`, which holds only `platform-tools` — the cause of `XA5205: cannot find
  aapt2` and of the emulator failing with `Cannot find AVD system path`.
- Install by hand: build with `-p:EmbedAssembliesIntoApk=true`. A Debug APK otherwise uses fast deployment and
  aborts at runtime with `Failed to load System.Private.CoreLib.dll`.
- **JDK 25 LTS** (Microsoft Build of OpenJDK 25.0.5.1) installed 2026-11-28 at
  `C:\Users\eleft\jdk\jdk-25.0.5.1+2` (zip build; the MSI needs an admin prompt). `JAVA_HOME` (User) points at it
  and `%JAVA_HOME%\bin` is prepended to the User PATH.
- The Android build does **not** read `JAVA_HOME`: it picks `C:\Program Files\Android\openjdk\jdk-21.0.8`, a JDK
  bundled with Android Studio. Forcing ours works — `-p:JavaSdkDirectory=<jdk-25 path>` builds with 0 errors — so
  the toolchain accepts either.
- Plain `java` on a command line is **still 1.8**: Oracle's `java8path` / `javapath` shims live in the *Machine*
  PATH, and Windows composes Machine before User, so a User-scope entry can never win. Changing that needs an
  admin edit of the machine PATH and could affect software that expects `java` to be 8 — not done.
- The empty `%LOCALAPPDATA%\Android\Sdk` was deleted on request 2026-11-28; nothing pointed at it any more.

## Where the work stands, 2026-11-29 (evening)

* **Data coverage** — every usable endpoint of the three providers is either used or closed with a reason
  (`docs/research/2026-11-29-endpoint-closure.md`). `championship_teams` earns no screen; `team_radio` stays blocked.
* **Record book** — podiums and fastest laps ship, computed from classifications; coverage is now stated and fillable
  (§J).
* **Phone pass** — six screens reviewed in `docs/deploy/ui-tests.md` with fixes; eight more captured and awaiting review.
* **Android lane** — `tests/F1App.UITests.Android` passes; the Fast Deployment traps it exposed are in
  `docs/deploy/ui-tests.md`.
* **Deployment checkpoint (2026-12-06):** the owner reports setting up the personal Worker and Sentry DSN. Hosted
  gateway and crash-ingestion checks remain open; see [services](../deploy/services.md) and [tasks](tasks.md).

