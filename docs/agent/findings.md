# Findings

## 2027-01-01 — Journey 3: 2024 Standings to careers

Started `work/standings-career-device-acceptance` from fast-forwarded `master` at `92ab3b5` (PR #68, 9/9 GitHub
checks). The old checklist's missing driver-ID diagnosis describes the 2026-12-06 baseline, not this build:
`JolpicaStandingsClient.ReadDrivers` supplies it and the adapter regression asserts it. This was a guided run.

| Target | Observed journey and Back |
| --- | --- |
| Windows dark, 1424×745, build 26300, 0.4.9 Debug | Open Navigation → Records → Facts overflow → Standings. Selected 2024 (24 drivers, 10 teams). Pointer opened Driver → Max Verstappen (437 pts) and Team → McLaren (666 pts). Native Back retained the year and both respective row bounds. Native focus landed on the toolbar Back button after both returns. |
| Android 16, emulator-5580, ~411 dp, light, 1.0×, installed 0.4.8 Debug | More → Facts overflow → Standings. The same published 2024 totals loaded and touch opened both named children. System Back from Driver and toolbar Up from Team retained 2024 and the corresponding native row bounds. No input-focused row was reported on return. |

Windows used the PR #68 build; `ea091fd` and `92ab3b5` have identical source. The Android 0.4.9 fixture APK install
failed with `INSTALL_FAILED_INSUFFICIENT_STORAGE`, so the Android pass used the already-installed fixture. The
merge changes only the app version, Archive and Circuit in `src/`, not the Standings/career path. No emulator data
was cleared. Screenshots and UI trees are in `D:/F1Journey03.xhmmeh/`; see `windows-2024-settled.png`,
`windows-driver-open.png`, `windows-team-open.png`, `windows-team-back.png`, `android-2024-settled.png`,
`android-driver-open.png`, `android-team-open.png` and `android-team-back.png`. Both Driver captures and the Android
Team capture show the selected subject while still loading; they prove the push, not completed career data.

- **Incorrect team year:** Windows McLaren showed `records since 0` and a `since: 0` fact. The zero comes from
  `TeamLineages.ForCanonical` for a team without a curated lineage; `TeamCareerViewModel` renders the sentinel as
  a year. Omit the unverified year rather than guessing it. The team title list comes from cached champions and
  was not tested for completeness.
- **Activation and focus:** Standings uses a `TapGestureRecognizer` and hint on a Grid rather than an explicit
  native action. Windows exposed plain row text; Android exposed a named, focusable row with `clickable=false` in
  the automation dump despite working touch activation. The Windows Tab probe did not establish usable control
  focus; it is not a keyboard pass or a definitive keyboard failure. Narrator and TalkBack speech were not tested.
- Windows UI-test project compiled with 0 errors/warnings; 36 filtered Telemetry tests and all 40 managed checks
  passed. The previous Pi-lens unresolved framework and test references did not reproduce in those SDK runs.

## 2027-01-01 — McLaren team year and backlog audit

The Team Career subtitle and facts now omit the lineage year when Jolpica and the curated table do not establish
one. McLaren's public wins and cached title seasons still render; teams with a curated lineage still show its year.
Against the baseline assembly, the new McLaren regression failed on `British · records since 0`; against the updated
build, it and the same check for Mercedes's curated 1970 date pass. The independent reviewer found no code issues.

| Target | Observed on 0.4.9 Debug at default text size |
| --- | --- |
| Windows dark, 1424×745 | 2024 Standings → McLaren: British, 202 wins, and cached title seasons; no invented year. Facts overflow opened Pit stops and Regulations, and native Back returned from both. |
| Android 16 light, emulator-5584, ~411 dp | The same published 2024 McLaren row opened the settled career with British, 202 wins and cached title seasons, without a year. Facts overflow opened both destinations; toolbar Up from Pit stops and system Back from Regulations returned to Facts. |

Ailoha screenshots were inspected on both platforms. `D:/F1Backlog.1WVYsp/` contains `windows-team.png`,
`android-team.png`, their settled trees, and the `windows-`/`android-` screenshots for Pit stops and Regulations.
The existing Android emulator was not cleared: the new emulator used fresh `-data` on D: and had 4.9 GB free.
Its first More → Facts attempt was interrupted by an input ANR; restarting the isolated app allowed the route to
pass. The capture after the restart is not evidence that the earlier ANR was fixed or caused by the app change.

Pit stops settled at `calendar payload contained no races` for 2027. The anonymous `/ergast/f1/2027.json` response
confirms zero published direct-path rows (`jolpica-2027.json`), so the real-clock future-round trace remains blocked.
Regulations showed 227 FIA documents, including 2027 Section B (Sporting), Issue 02, published 10 Dec 2026.
The external PDF was not opened. These checks do not prove a populated board, 360 dp / 1.3×, or native speech.

Windows and Android app builds and the Windows UI-test project reported 0 errors/warnings. Telemetry 534/534,
Visuals 27/27 and managed checks 42/42 passed. The managed runner needs `ResultsAppBuild` plus the Windows app
output on `PATH` for native Windows App SDK DLLs. Pi-lens missing framework, Appium and xUnit references did not
reproduce under the SDK; no test imports or package versions were changed to satisfy the IDE-only reports.

Two parallel audits found no open execution items in Spec Kit 002–006. The remaining work is in the
[task ledger](tasks.md#2027-01-01--backlog-audit-and-facts-overflow), not the historical design checkboxes. In particular,
Facts already has overflow, the stale-result guards are in place, and native focus, untested runtime combinations,
published data, hosted approval and human/device gates still need separate evidence.

## 2026-12-31 — Archive and Circuit fixes: Journey 2 recheck

Windows now uses the native WinUI item invocation for mouse and keyboard rather than a second tap handler on the
row. The virtualized Archive rows measure to their text instead of requesting 64 dp. Circuit no longer reports the
selected race's year as the circuit's first year; the selected date still scopes its winner lookup.

| Check | Evidence in `D:/F1ArchiveFix.zP64Eb/` |
| --- | --- |
| Windows dark | Enter, Space and pointer opened the focused/clicked 2024 British GP (R12). `windows-v2-*-focus.json`, `windows-v2-*.txt`, `windows-enter-race.png` and `windows-archive-return.png`. After the two Back actions, `silverstone` / `2020s`, first visible row and target bounds matched; keyboard focus landed on Open Navigation, not the row. |
| Android light, emulator-5580, ~411 dp | Touch opened R12. Date and winner were visible at 1.0× and 1.3×; system Back (1.0×) and toolbar Up (1.3×) preserved the query, decade and 2024 row bounds. `android-10-archive-return.png`, `android-13-archive.png`, `android-13-archive-return.png` and paired UI texts. Long secondary times can still clip horizontally at 1.3×. |
| Circuit on both | `windows-circuit.png` / `android-13-circuit.png` show Silverstone, exact coordinates, map action and historical winners (Hamilton and Prost), without a first-race year. The managed assertion fails on the old app and passes on the new one. |
| Android scroll smoke | Twenty identical swipes on the 1,161-row Archive. `android-gfx-archive-red.txt` and `android-gfx-archive-green.txt`: p90 250 → 40 ms, 94/108 → 38/377 janky frames. The baseline was unusually slow and emulator load was not controlled: no regression observed in this run, not evidence of a general speedup. |

Windows and Android Debug builds and the Windows test project built with 0 warnings/errors. Telemetry 534/534,
Visuals 27/27 and Results/Archive/Circuit managed checks 40/40. The normal WinCore launcher could not locate the
new process's window here. The exact xUnit test body ran with a temporary copy of the session fixture attaching to
an already-open window: both cases failed at the focus assertion before the fix and passed through race navigation
after it (`windows-xunit-attach-red.log` / `windows-xunit-attach-v2.log`). The baseline direct UIA check independently
confirmed non-activation even when the native container held focus. No attachment workaround was added to the repo.
Pi-lens reported unresolved framework and test references, but the SDK builds and test runs resolved them. The
independent reviewer found no production issues. Native speech, exact row-focus restoration, and live theme switching
were not verified by this pass.

PR preflight on 0.4.9: Windows and Android Debug builds, Telemetry 534/534, Visuals 27/27 and managed 40/40 passed.
The focused WinCore rerun passed both keys after activating the test window; the initial unattended attach run failed
at `HasKeyboardFocus` without sending the keys. Direct UIA on the same rebuilt app opened R12 after focusing the row.
No production or test code changed for the preflight beyond the version bump.

## 2026-12-31 — Navigation Journey 2: Archive to Silverstone

Windows desktop (build 26300, 1424×745 capture, dark) and Android 16 (`emulator-5580`, ~411 dp, gesture navigation,
1.0× and 1.3× text) used the existing isolated 0.4.7 Debug fixtures from `b55ab75`. Archive, Race Detail and Circuit
page/view-model code matched the fixture source; prior Android HTTP rules targeted unrelated 2026 Results paths.
This was a guided route, not a first-use or native speech test.

| Check | Windows | Android |
| --- | --- | --- |
| Archive → 2024 British GP → Circuit | Pointer opened the correct round; Circuit listed Lewis Hamilton in **WINNERS HERE**. A focused Archive row did not open with Enter or Space. | Touch opened the same round and Circuit showed Lewis Hamilton. |
| Circuit → Race → Archive | The two native Back actions returned to R12, then `silverstone` / `2020s`, same first visible row and same 2024 row bounds. Focus landed on Back, then Open Navigation. | Toolbar Up at 1.3× and system Back at 1.0× each returned to R12, then the original query, decade and row bounds. No input-focused node in the final Archive trees. |

**Three defects to follow up:**

1. Windows keyboard activation stops at the Archive race row. UIA reports it focused; Enter and Space leave Archive
   open. Pointer click works. `ArchivePage.BuildRaceRow` wires the action to a `TapGestureRecognizer`.
2. Android Archive clips the date/winner line at 1.3×; 1.0× shows it. `BuildRaceRow` fixes row height at 64 dp;
   measure layout/performance before changing that constraint.
3. Both Circuit pages claimed Silverstone `first raced 2024` while the same screen showed winners in earlier years
   (for example Alain Prost in 1993). `CircuitRecordViewModel.Fill` formats the **selected race's** `Season` as
   `first raced`; it is not the circuit's inaugural season. Don't replace it with an unverified year.

Ailoha captures and native trees/focus traces: `D:/F1Journey02.eD4uov/`. Windows captures `01b`/`03`/`05` show the
focused row, the venue history, and the Archive return. Android captures `03`/`05` and `normal-archive-return-back`
show the history and both text scales. A startup System UI ANR cleared after restarting the fixture app; a swipe
opened the adjacent 2023 row during setup, so the accepted pass used the measured 2024 row. Scrolled-list restore,
Windows narrow layout, Android tabs under pushed pages, Narrator and TalkBack are still unverified. No app code changed.

## 2026-12-31 — Windows Results Replay Map Back focus

Used an isolated Windows Debug app and the published 2026 Abu Dhabi Practice 1 recording (`11429`). In contextual
Results, tabbed from Timing to **View replay map**, checked native keyboard focus, and pressed Enter. The child
showed `Replay ended · Practice 1` with real recorded GPS and car markers. Invoked the native Shell toolbar Back
(`NavigationViewBackButton`) once. Without setting focus after that Back, UI Automation reported
`results.replay.map` as the focused element and `HasKeyboardFocus=True`; `results.replay.timing` was not focused.
The map link stayed at `180,499,260,48`, and the Results list bounds were unchanged. This session had a playable
recording but no Results classification rows, so list bounds do not prove scroll retention in a populated list.

A second Back to Weekend kept `weekend.results.11429` at its original bounds. Keyboard focus on that separate
return went to **Open Navigation**, not the Weekend row. Ailoha captures `01`–`04`, UI Automation trees, and focus
JSON are in `D:/F1ReplayMapFocus.GXaVwb/`. The `01-focus-at-enter.json` file is a discarded setup attempt: foreground
activation cleared focus before any Enter was sent. The successful action checked focus and sent Enter in one
step (`01-focus-keyboard-activation.json`); the return was read without foreground activation.

Used the existing Windows 0.4.7 Debug fixture from `b55ab75`; Results focus code matched the fixture source and
Track probes were inactive. This closes the missing Windows Map-link check, not Weekend-row focus, Android
keyboard focus, Narrator/TalkBack speech or a fresh 0.4.8 build. No app code changed.

## 2026-12-31 — Windows venue map tiles unreachable

Opened Season → 2026 Chinese GP → Circuit → View on map in an isolated Windows Debug process. A process-only
HTTPS proxy dropped the tile connection before TLS; Jolpica and OpenF1 were bypassed by the proxy and stayed
reachable. No host network, firewall, app code or existing cache files were changed. No cached Shanghai tiles
rendered: the blank basemap kept the real Shanghai pin, exact Jolpica `31.3389, 121.22`, both credits and the three
map buttons, with `map tiles unavailable — showing published coordinates only`. The app did not log an unhandled
exception. Relaunched without the proxy and reopened the same venue: real OSM tiles and `map ready` appeared.

Inspected both Ailoha captures in `D:/F1VenueOffline.qLrtlp/`: `01-cold-tiles-unreachable.png` and
`02-online-control.png`. UI Automation trees, logs and the connection trace are beside them. The proxy logged
288 dropped OSM `CONNECT` attempts on open and no increase during a later three-second idle sample. Those are
local transport attempts, not 288 distinct tiles or requests sent to OSM. This measures the no-tiles UI under
connection loss, not an OS-wide offline boot, cached-tile use or recovery without relaunching the process.

Used the same 0.4.7 Windows Debug fixture from `b55ab75` as the theme run; the venue page, view model and entry
files matched the fixture source. No 0.4.8 build or new Android run is claimed. [Android airplane-mode evidence](#2026-12-26--spec-kit-feature-003-venue-map-acceptance-on-android)
is separate.

## 2026-12-31 — Windows venue map live theme switch

In an isolated Windows Debug process, opened Season → 2026 Australian GP → Circuit → View on map. Albert Park
used published Jolpica coordinates `-37.8497, 144.968` and live OpenStreetMap tiles. With the app following the
system theme, clicked **Zoom in**, then changed the Windows Colors setting Dark → Light → Dark while the map
remained open. The page and controls changed palette both times. The label, pin, exact coordinates, attribution
and `map ready` status remained visible; **Centre on pin** still worked after the switch. No exception was logged
in the app diagnostics or redirected output during the run. The original Windows theme was restored.

Ailoha screenshots and UI Automation trees: `D:/F1VenueTheme.JhLLVv/` (captures `01`–`05`). The rendered
1374 × 242 map crop, including the pin, had the same RGB SHA-256 in all three zoomed captures (`02`–`04`);
the initial and recentered captures (`01`, `05`) matched each other and differed from the zoomed view.
See `viewport-hashes.txt` and `theme-switch.log` in the same folder. The first UI Automation probe ran before
Windows created the app's window; polling for the handle resolved that tooling race and the app did not restart.

Used the existing Windows 0.4.7 Debug fixture from `b55ab75` with Track probes inactive and a fresh
`F1APP_DATA_DIR`. The venue, race entry and theme files matched the fixture source; the tracked app-source
change to `cfa6fbf` is the version number. No fresh 0.4.8 build, native title-bar contrast, Windows offline
or keyboard-focus result is claimed. [Android theme evidence is separate](#2026-12-26--spec-kit-feature-003-venue-map-acceptance-on-android).

## 2026-12-30 — Results Race fallback device acceptance

Both platforms passed the contextual **Weekend → View session results** flow for 2026 Abu Dhabi. The isolated Debug
HTTP fixture returned `401` on OpenF1 `/v1/laps` for Practice 1 (`11429`) and Race (`11436`), without changing the
published calendar or session discovery. The recorded Jolpica `/2026/23/results.json` response was genuine: round
23, date `2026-12-06`, 22 drivers, Max Verstappen P1. Only the HTTP refusal was induced.

| Scenario | Windows desktop (dark) | Android 16 emulator-5580 (dark, 1.3×) |
| --- | --- | --- |
| Practice 1 first | Restriction signpost, no rows or Jolpica classification request | Same |
| Race | Jolpica classification request, 22 drivers, source shown and unavailable timing cells `—` | Same |

Four Ailoha captures inspected: `D:/F1ResultsFallback.yyiMiE/{windows-final,android}-{practice,race}.png`.
Request traces, UI trees and the recorded Jolpica JSON are in the same folder. Windows required staging the rules
before launching a fresh `F1APP_DATA_DIR`; an earlier Race view had cached OpenF1 data and did not count. On the
cold rerun Windows also made a startup request for `11436`, distinct from the contextual Race tap; the Practice
checkpoint still had no Jolpica classification request. Android used the isolated fixture package and reached the
app after dismissing a startup ANR dialog.

Fresh fixture builds at `cfa6fbf` timed out. The acceptance run reused the successful 0.4.7 fixtures from `b55ab75`
([Spec Kit 006](#2026-12-30--track-stale-guard-runtime-acceptance)), with its Track probe inactive. The only tracked
app-source difference `b55ab75` → `cfa6fbf` is the version number; the Results page/view model, timing loader,
Jolpica client and fixture/wiring were also compared byte-for-byte against the artifact source. No 0.4.8 build pass,
real provider-wide live restriction, native speech or full UI-suite result is claimed.

## 2026-12-30 — Backlog unblock check

Reviewed the queue, ledger and linked specs at `cfa6fbf` with an independent read-only scout. The Track
Follow → Atlas overlap is closed by Spec Kit 006. Spec Kit 003 already covered Android map theme/offline,
Spec Kit 004 covered Android Position changes edge cases, and Spec Kit 001 verified Windows Results → Timing → Back
exact-link focus. Neither the focus check nor a UI tree is evidence of native speech. Android production identity
is already pinned; only the Windows manifest/data migration still needs a decision.

- **Best two-platform candidate: Results Race fallback.** The 2026-12-25 live-provider blocker is superseded by
  [the Debug HTTP fixture](../../specs/004-device-fixture-unblock/plan.md). Match only
  `api.openf1.org/v1/laps?session_key=<recorded key>` and return the documented `401`; this is the first request
  of `OpenF1SessionTimingLoader`, before `session_result` is fetched. Keep calendar and session discovery real.
  On a date-matched Race use real Jolpica classification, assert source text and unavailable timing columns;
  use Practice as the no-fallback control. No provider access change, invented timing rows or new app seam.
- **Smallest local check: Windows venue-map theme switch.** Use an isolated Debug session. Compare viewport,
  pin, published coordinates, attribution and controls before and after the theme change while the map is open.
  [Android equivalent passed](../../specs/003-venue-map-acceptance/tasks.md); Windows offline tile behavior is
  separate. Exact Windows Results → Map → Back focus and the non-speech parts of Journeys 2–5 can also run locally.
- **Future-round request trace still data-blocked.** The exact direct Jolpica calendar request used by Season,
  `GET https://api.jolpi.ca/ergast/f1/2027.json?limit=30`, returned `200` with zero races at 18:07 UTC using
  the app User-Agent. The 2026 season is complete. Retry [Ticket D](../superpowers/plans/2026-12-22-t8-navigation-acceptance.md#ticket-d-prove-a-future-round-makes-zero-detail-requests)
  when Jolpica lists a real future row; OpenF1's next-season catalogue alone cannot supply that Season row.
- **Tooling:** Windows isolated Debug agent on `11233` returned one root and 94,605 bytes via HTTP; Ailoha CLI
  `0.2.4 ui tree` timed out at 14 s. HTTP workaround is viable; the CLI defect is not closed. Evidence:
  `D:/F1Unblock-kxxi5rk7/{app.log,http-tree.json}`. Two Android AVDs are installed, none running at check time.

Native Narrator/TalkBack, Gate B, physical phone, native crash capture, iOS, a permitted live timing session and
Worker/identity owner decisions are not closed by this check. No app, workflow or hosted state changed.

## 2026-12-30 — Track stale-guard runtime acceptance

[Spec Kit 006](../../specs/006-track-stale-guard-runtime/spec.md), source `b55ab75`. Both isolated Debug fixture
builds succeeded with 0 warnings and 0 errors. Ran Windows desktop (dark theme) and Android 16 (`emulator-5580`,
light theme) with the `org.f1telemetry.devicefixture` app identity and independent storage. Windows used a fresh
`F1APP_DATA_DIR`. The disposable copy added barriers after real OpenF1 outline results and traced the existing
page continuation, catch, and explicit invalidation. The fixture injected an exception before Follow applied its
result, not an HTTP refusal interpreted as an exception. No shipping source or UI was modified in the worktree.

| Scenario | Windows | Android |
| --- | --- | --- |
| Current Follow control | Yas Marina, 335 GPS points; page generation `1 → 1`, explicit redraw observed | Same outcome, `1 → 1` |
| Stale Follow fault while Melbourne loads | Page catch at `2 → 4`, busy/status unchanged, no Follow redraw | Same outcome, `1 → 3` |
| Stale Follow success while Melbourne loads | Page return at `6 → 8`, busy/status unchanged, no Follow redraw | Same outcome, `5 → 7` |

Across all four overlaps, the checkpoint asserted Melbourne stays selected and busy, with its own status and no
outline or artwork from Follow. Both platforms then rendered Melbourne's published 316-point GPS lap when the
atlas barrier was released. Follow used OpenF1 race session `11436`; Melbourne used `11234`. The picker initially
started Yas Marina after switching to atlas, before Melbourne was selected. Both were explicitly held; only the
current Melbourne load published. The trace checker passed all six scenario assertions.

Local evidence: `D:/F1Track006.GeZoVg/verified-summary.txt`, `windows-{control,fault,success}.log`,
`android-{control,fault,success}.log`, and `captures/{win,android}-{control,fault-pending,fault-settled,
success-pending,success-settled}.png`. All ten Ailoha captures were inspected. Both Android settled screenshots
show Melbourne and 316 GPS points; they show the portion of the outline above the fold (not a full map framing
check). A cold-boot System UI ANR and a virtualized picker delayed Android setup but do not count as evidence.
The first Windows control timed out; the completed control used a fresh isolated root. Native speech, iOS,
other Track races, and the full UI suite were not rerun.

## 2026-12-29 — Spec Kit 006 Track stale-guard acceptance is ready

Owner chose the outstanding Track Follow → Circuit atlas overlap after PR #65 (`b55ab75`). The old late-photo
probe and managed stale-outline checks do not prove the guarded page continuation on a device. Current source
shows separate page and view-model generations; provider fixture refusals can settle as values and do not by
themselves prove the page catch ran. [Spec Kit 006](../../specs/006-track-stale-guard-runtime/plan.md) calls for
ordered late-fault and late-success runs and a current-load control, on both isolated targets. This checkpoint
contains planning and source evidence only, not a runtime pass. No app, workflow or provider configuration changed.

Evidence, measurements and dead ends. Newest last.

## 2026-11-21
- `SessionRunner` hardcoded Bahrain-2024 fallback removed (plan D): build 0w/0e; replay now reports
  "no finished session available to replay" when nothing resolves. Full smoke run still pending (previous
  run was aborted mid-command by the user).
- Prototype v4 copied to `docs/design/pitwall-prototype-4.html` as visual reference; 5 main tabs.
- **2026-11-21 Archive vault, measured:** `api.jolpi.ca/ergast/f1/{season}/results/1.json` answers one
  season's races+winners in a single request (verified 1950, 2023, 2026; ~22 KB per season). First live sync
  wrote 989 races (1950-2020) before the smoke-walk timeout killed the process; the second run resumed at
  2021 only and finished at 1,147 races / 76 seasons - the per-season resume path works against the real
  API, not just in tests. All-time wins from the table match the published record (Hamilton 106,
  Schumacher 91, Ferrari 246). The Indy 500 1950-60 was initially kept as-is; the user asked for it removed, so it is now
  filtered at parse time and a v3 migration purges it from synced devices (verified on the device DB: 11
  removed, 8 US GPs at the same circuit kept, 0 duplicates, 1 158 races / 77 seasons).
- 2026-11-21 plan item 1 (historical session picker): tapping a Season round card switches the replay to
  that round's race via the same `SwitchToAsync` path as Results; walk clean.
- 2026-11-21 SessionRunner fallback (plan D) fully verified this time: build 0w/0e, 100/100 tests,
  format clean, iOS 0 errors, 13-destination walk clean (the process stays alive by design after the walk;
  earlier "run=0" was the exception path, not the intended exit).
- 2026-11-21 native navigation (plan A step 1): `Routing.RegisterRoute(route, type)` constructs pages with
  `Activator`, which needs a parameterless constructor - every page takes its view model from DI, so the route
  factory must resolve from the container. Pushing uses the plain route name: `GoToAsync("more/weekend")`
  throws "Relative routing to shell elements is currently not supported". Verified with `F1APP_PHONE=1`:
  desktop walk 13/13, phone walk 23/23, both 0 PAGE/CRASH.
- 2026-11-22 layout defect found by the walk: Season and Results kept their `Picker` in a field and added it
  to content rebuilt on `Themes.Changed`, so MAUI warned "Picker is already a child of VerticalStackLayout".
  Fixed by detaching from the old parent first (`(_picker.Parent as Layout)?.Remove(_picker)`). The phone walk
  now reports 0 such warnings - the desktop walk never rebuilds, which is why this stayed hidden.
- 2026-11-22 dead feed, measured: `https://www.reddit.com/r/formula1/.rss` -> 404; `/r/formula1.rss` -> 429;
  `old.reddit.com/r/formula1/.rss` -> 302. Removed from `NewsFeedReader.All` (10 -> 9 feeds) and from the source
  table in `AGENTS.md`. Smoke run afterwards: 0 "feed could not be read" warnings on either shell.
- 2026-11-22 **the Paddock page showed the literal text "paddock"**: the constructor assigned
  `Content = new Label { Text = "paddock" }` and only a theme change rebuilt it into the real dossier. The smoke
  walk cannot catch this - it detects exceptions, not what a page displays - so this survived several walks.
  Its portrait `Image` and no-photo `Label` had the same re-parenting defect as the pickers (fixed by detaching).
  Lesson for the walk: construction with no exception is not "the screen works"; that is what a device check is for.
- 2026-11-22 Jolpica paging, measured: `limit` is clamped to 100 (`limit=500`, `limit=1000` both answered 100),
  so a 24-race season is 5 requests (479 rows for 2024). `/{season}/results/1.json` answers all races with only
  the P1 result (the archive's cheap shape), which cannot support teammate duels.
- 2026-11-22 two defects the duel tests caught before shipping: integer division turned every fractional average
  position delta into 0 (`-1/2 == 0`), and the duel lookup keyed on a driver id that no OpenF1 three-letter code
  matches (`max_verstappen` does not start with `VER`) - the record now carries the code both sources agree on.
- 2026-11-22 live duel sanity check (2026, 20 rounds): VER 16-4 HAD (+1.7 places, 15-5 grid), NOR 12-8 PIA,
  HAM/LEC 10-10 with deltas of exactly opposite sign - symmetric in both directions, as it must be.
- 2026-11-22 "on this day" needs no new source: the vault already holds every race date since 1950, so the
  lookup is a filter over cached rows. Deliberately excludes the current season (a race run earlier today is
  not an anniversary) and returns empty rather than inventing one.
- 2026-11-22 flyout icons: three defects, all visible only on screen. (1) `ic_results.svg` is a trophy and was
  used by the Championship group, Results and Archive at once - the flyout showed the same cup twice. Fixed by
  giving the trophy its own file (`ic_championship.svg`), drawing `ic_results` as a result sheet and `ic_archive`
  as a box. (2) `ic_paddock.png` was referenced but no SVG existed, so the Paddock slot was empty. (3) Nested
  `Tab` elements carried no icon at all - the flyout draws the group, the tab strip draws the tab, and an unset
  icon is a blank slot, not a fallback; the icons are now set on both. Stroke weight raised 1.6 -> 2 because a
  24 px icon drawn at 16 px loses a 1.6 px stroke.
- 2026-11-22 OpenF1 endpoint probes (meeting 1300, race session 11420, keyless): `weather` 148 rows,
  `race_control` 110, `session_result` 22 (carries **points**), `overtakes` 361, `championship_drivers` 25,
  `championship_teams` 11, `team_radio` 21. Two surprises worth remembering: `starting_grid` is keyed by the
  **qualifying** session (11416 answered 20 rows, race key 11420 answered `{"detail":"No results found."}` - an
  empty list, not an error, so a caller that assumes "no grid" would be silently wrong), and asking for a
  session key that has not happened yet returns the same empty-detail object as a successful empty query.
  Full inventory and priorities: `docs/plan.md` -> "OpenF1 endpoint inventory".
- 2026-11-22 **correction, my own error**: I first reported that OpenF1's `championship_drivers` disagreed with
  Jolpica (11 of 22 drivers differing). That was a wrong comparison, not a data conflict. `points_start` is the
  championship before the race and `points_current` includes it, while Jolpica's snapshot has not yet counted
  that race. Comparing `position_start`/`points_start` with Jolpica: **0 mismatches across 22 drivers**, and 10 of
  11 constructors matched ("Racing Bulls" needs a name map). The OpenF1 delta is therefore usable as a real
  in-race swing. Lesson: when two sources "disagree", check whether the fields describe the same instant before
  concluding the sources conflict.
- 2026-11-22 `weather` implemented: one request per session, latest sample only. The formatter (`TrackConditions
  .Describe`) is unit-tested for full, partial and empty field sets so an unpublishable field is left out rather
  than shown as 0; the JSON parse is tested against the provider's documented payload shape.
- 2026-11-22 `session_result` implemented on Results as an **added** OFFICIAL column (points, DNF/DNS/DSQ),
  joined by driver number, rather than replacing the derived table - replacing it would drop sectors, tyre age
  and pit counts that the lap data supplies. An empty array (published-nothing) is a normal answer, tested.
- 2026-11-22 `race_control` implemented on the Pit wall: the four newest messages, verbatim, trimmed at 48 chars.
  Known limitation recorded rather than hidden: with no category filter a busy session can fill all four slots
  with car events, so a yellow flag can scroll out of the strip; sorting flags/safety cars first is the fix.
- 2026-11-22 `starting_grid` implemented: Results resolves the qualifying slot from the same `WeekendSchedule`
  before asking, because the race key answers an empty list (measured). Delta appears only when grid and finish
  are both known, so an unclassified car shows no invented "-0".
- 2026-11-22 responsive layout (ADR-017): `Responsive.Panes` applied to Paddock, Track, Season, Archive. Two
  defects caught by the walk while building it - adding a pane whose parent was the RefreshView ("Grid is already
  a child of RefreshView"), and adding the list grid rather than the RefreshView that owns it. Both verified
  fixed: wide 13/13, phone 23/23, stress (36 theme-switched navigations) 0 exceptions.
- 2026-11-22 `overtakes` implemented on Results ("4 made, 2 lost" appended to OFFICIAL). Deliberately not called
  "on-track passes": the provider's own docs say the list mixes pit-stop/penalty position changes and may be
  incomplete, so the wording follows the data rather than the ideal.
- 2026-11-22 championship swing implemented in the Paddock dossier ("title P3 · 410 pts · +18 this race ·
  2 places gained"). Built on the beta endpoint that had been verified to reconcile with Jolpica. My own test
  expectation was wrong first (I asserted a 5th-to-3rd move as three places); the code was right and the test was
  corrected - the second time this session that an assertion, not the implementation, was the defect.
- 2026-11-22 width-driven arrangement: `WidthSwitch` fires only when the width crosses 900 pt, so a resize storm
  does not rebuild content repeatedly (a rebuild is a full page construction). The stress harness now resizes the
  window 700 -> 1500 pt and walks Season and Paddock after each: 0 exceptions, 0 COMException.
- 2026-11-22 race detail (ADR-018): three Jolpica requests per race on demand, cached as raw payloads. Live probe
  2026 round 20: results 22, qualifying 22, pit stops 30. Qualifying exists from 1994 and pit stops from 2012, so
  an empty section is "not published" - tested with a 1970 race whose optional endpoints 404.
- 2026-11-22 **screenshots**: `F1APP_SHOTS=1` captures a PNG of each screen during the walk. Desktop defects it
  found, all fixed and re-verified by a second screenshot: (1) `WidthSwitch` took the first observed width as its
  baseline, so the wide layout was never applied and the Season hero sat under the list on a 1400 pt window;
  (2) a forced `HeightRequest` on the theme Picker clipped "Dark" to half its height on WinUI; (3) dates used
  `CurrentCulture` in some places and invariant in others, giving "Kup 08 Map" beside "Sun 29 Nov"; (4) the hero
  card stretched down an empty column; (5) Paddock opened with `—` as the dossier while the duel lines already
  described a driver; (6) the provider headshot (93 px) was `AspectFill`-cropped to a chin; (7) race control
  showed four identical `CLEAR IN TRACK SECTOR` lines - `CLEAR` is itself a flag value, so "has a flag" ranked it
  first; (8) the archive decade picker collapsed to its text width.
- Lesson: "constructs and walks" hid all eight. A screenshot is cheap and found what no assertion did.
- 2026-11-22 **crash on the pit-wall NEWS tab** (`0xc000027b` in `CoreMessagingXP.dll`, identical fault offset
  in three user crashes and one reproduction). Root cause: **filling a CollectionView that is not on screen**.
  `RebuildNews()` populated both the News and the Media lists on every refresh; pressing NEWS refreshes the feeds,
  the hidden Media view received its two items, and XAML died inside its input machinery. Bisected in the harness:
  - real mouse click at the tab's screen position (`F1APP_CLICK=1`) reproduces in ~5 s; calling `ShowSection`
    directly does **not** - the crash only exists on the pointer path
  - `ShowSection` split: visibility only, colours only, both = fine; adding `EnsureSectionLoaded` = crash
  - refresh with news only (40 items) = fine; refresh with media only (2 items) = crash
  Fix: `RebuildNews()` fills only the list belonging to the visible section; switching tabs already refills the
  one it reveals. Verified by real clicks on NEWS → TIMING → MEDIA → NEWS: walk completes, 0 Application Error
  events, twice in a row, and a screenshot of the populated NEWS tab.
- Lesson: a synthetic handler call is not a click. Two days of "the walk visits every screen" hid an input-path
  crash that a real pointer event produced immediately.
- Found while bisecting, not fixed: `Themes.Changed` (a static event) and `NewsViewModel.PropertyChanged`
  (a singleton view model) are subscribed by every page constructor and never unsubscribed, so closed pages stay
  reachable and rebuild their content. Recorded as an open item in tasks.md.
- 2026-11-22 **Jolpica rate limit, verified**: the published figures are burst **4 requests/second** and
  sustained **500 requests/hour** (unauthenticated), from `jolpica/jolpica-f1/docs/rate_limits.md`. The app had
  been pacing Jolpica at **120/min (~7 200/hour) in one bucket plus a second 120/min bucket for the champions
  wall**, i.e. roughly fifteen times the published budget - and two buckets defeat the point of a gate, since
  the limit is counted per IP. Now one gate: `ProviderLimits.JolpicaPerMinute = 8` (480/hour) with burst 4,
  injected into every Jolpica client. `ProviderLimitsTests` asserts the arithmetic so the figure cannot drift
  back. Consequence, stated plainly: a first full vault sync (77 seasons) now takes about ten minutes instead
  of one, which is why the Archive reports "syncing archive: N/77 seasons" and the sync resumes where it stops.
- 2026-11-22 **F1 media CDN, measured** (all keyless): driver cutouts at
  `.../common/f1/2026/<team>/<drvid>/2026<team><drvid>right.webp` — 24/24 answered 200 at `w_720` (124 KB);
  team cars `2026<team>carright.webp` — 11/11 200, 20–41 KB, and `w_2000` also 200; team logos
  `2026<team>logowhite.webp` 746 B; circuit cards `fom-website/static-assets/2026/races/card/<slug>.webp` —
  22 of 23 200, **`united-arab-emirates` is 404** (the official calendar page publishes no card for that
  round either). Paths are constructed, not published as a contract: OpenF1's `headshot_url` is a different,
  older scheme (`content/dam/fom-website/drivers/...transform/1col/image.png`, the 93 px crop), so the good
  cutouts exist only in a table of verified ids, with fallbacks.
- 2026-11-28 **Ailoha set up** (CLI 0.2.4, package `Ailoha.Agent.Maui` 0.2.4 via CPM, registered `#if DEBUG`
  after `UseMauiApp`). Working end to end: `agent list`, `diagnose`, `device app`, `ui screenshot`,
  `ui tap <AutomationId>`, `logs`. Proven rather than assumed — `ui tap PitWallSection2` switched the pit wall to
  NEWS and the screenshot showed it.
  **Broken in the CLI, not the app:** `ui tree` and `ui query` both return `[]`, while the agent's own HTTP API
  answers with the full tree (`curl "http://127.0.0.1:11233/api/v1/ui/tree?depth=16"` → Window → AppShell →
  FlyoutItems → PitWallPage → Grids/Labels/Buttons). Passing `--agent-port` explicitly changes nothing, so the
  CLI is the failing layer. Workaround: read the tree over HTTP, address elements by AutomationId.
  **Side effect worth knowing:** this agent serialises a control's `AutomationId` into the tree's `text` field,
  so adding ids to the pit-wall section buttons made `ui query --text "TIMING"` stop matching them. Ids are the
  better handle; text queries simply will not match an element that has one.
- 2026-11-28 **Ailoha, debug-only verified both ways.** Debug: the three Ailoha assemblies are in the output,
  `agent wait` returns the agent on port 11233, `device app` names the app, `ui tap PitWallSection0` and a
  screenshot confirm it drives the app. Release: no Ailoha assembly in the output, the running process opens no
  port, and its stdout never mentions Ailoha. The package reference is conditioned on `Configuration == Debug`
  as well as the registration, so a release build cannot ship the agent even by accident.
  Note for whoever tests this next: `agent list` keeps stale entries after an app exits (it reported 2 agents
  with none running), so it is not evidence either way — the output folder and the process's own listening
  socket are.
- 2026-11-28 **the meeting name was missing from the app, not just from `SessionRequest`.** `WeekendSchedule`
  already had a `MeetingName` field, but the weekend loader filled it with `"LOSAIL 2026"` — a circuit and a year,
  not a race. OpenF1's *sessions* payload carries `meeting_key` but no name; the *meetings* payload carries
  `meeting_name` ("Qatar Grand Prix") and was already cached, so the loader now joins it by key. Consequence:
  the pit wall can show its circuit card, and the catalogue can be keyed on real race names. Names still differ
  per publisher — Jolpica says "Brazilian Grand Prix", OpenF1 says "São Paulo Grand Prix" — so the media catalogue
  accepts both and a test pins that they resolve to the same verified card.
- 2026-11-28 **"phone shell in a desktop window" was not a phone pass.** `F1APP_PHONE=1` switched the shell but
  left the window at ~1400 pt, so the screenshots showed the phone *arrangement* at desktop width and answered
  nothing; the harness even skipped its resize loop in phone mode. With the window at 390x844: Paddock's portrait
  ate a third of the screen, and the Results classification clipped four columns (S1/S2/S3 above all, plus GAP,
  TYRE, PIT and OFFICIAL off-screen) with no way to reach them. Both fixed and re-shot. The WinUI tab bar shows
  two of five tabs plus an overflow at that width — noted, not patched, because Android draws its own bar and is
  the shipping target.
- 2026-11-28 **Ailoha on Android, checked for real** (emulator `pixel_7_-_api_36_0`, API 36 x86_64). Four things
  had to be fixed to get there, and the last two are defects in this project rather than the environment:
  1. `ANDROID_HOME` points at `%LOCALAPPDATA%\Android\Sdk`, which holds **only platform-tools**. The real SDK
     lives at `C:\Program Files (x86)\Android\android-sdk` (build-tools 36/37, platforms 36/37, emulator,
     android-36 system image). Every tool inherits the wrong root, so pass `-p:AndroidSdkDirectory=...` and set
     `ANDROID_SDK_ROOT` for the emulator. This is why the earlier Android build failed with `XA5205 aapt2`.
  2. **My own bug:** the `F1APP_CLICK` real-pointer harness used `Microsoft.UI.Xaml` and `WinRT.Interop`
     unguarded, so the Android TFM did not compile at all (5 errors, all in `AppShell.cs`). Now `#if WINDOWS`.
  3. **Debug APKs use fast deployment**: `adb install` of a Debug APK ships a runtime with no
     `System.Private.CoreLib.dll`, and the app aborts at `host.cc:452` during runtime init with
     `CLR error: Failed to load System.Private.CoreLib.dll`. Build with `-p:EmbedAssembliesIntoApk=true` when
     installing by hand.
  4. **Android chrome was .NET purple** (`#512BD4` from the template's `colors.xml`), which Windows never showed
     because the Shell paints its own bar there. Now the app palette; verified by screenshot.
  Result: `[Ailoha.Agent] HTTP server started on port 9233` in logcat, `adb forward tcp:9233 tcp:9233`, and then
  `ailoha android device app` / `ui screenshot` work against the emulator. The Android tab bar draws **all five
  destinations with icons**, unlike WinUI at 390 pt which collapses to two plus an overflow.

- 2026-11-28 **official live-timing hub, probed between sessions.** `OfficialLiveTimingClient.ObserveAsync` ran for
  20 s at ~09:50 UTC (Qatar weekend, between Practice 2 and Practice 3): negotiate answered, the WebSocket
  connected, the subscribe was accepted, and exactly **one** frame arrived — `{"type":6}`, SignalR's keepalive.
  Nothing else, which is what the type's remarks already claimed but had never been measured with a capture file.
  An 8 s probe caught zero frames (the keepalive is every 15–30 s), so a short probe outside a session proves only
  that the connection works. `tools/live-probe/probe.cs` reproduces this without the UI.

- 2026-11-28 **Archive scroll measured, and the first measurement was worthless.** On the emulator with
  `-gpu swiftshader_indirect` (software) a 20-swipe scroll measured **72.5% janky, p50 65 ms** for the 740-row
  Archive — and **72.88%, p50 81 ms** for the 23-row Season screen. Identical, which means the instrument was the
  bottleneck and the comparison proved nothing. Re-run with `-gpu host` (Intel UHD 630):

  | screen | frames | janky | p50 | p90 |
  | --- | --- | --- | --- | --- |
  | Season, 23 rows | 336 | 9.52% | 31 ms | 46 ms |
  | Archive, 740+ rows | 299 | 24.08% | 34 ms | 57 ms |

  So the long list does cost about 2.5x the jank of a short one, on this hardware. Two honest limits: it is still
  an emulator with an integrated GPU, so a flagship phone will be better and a cheap one worse; and the baseline
  itself (9.5% on 23 rows) is not excellent, so the row template may be worth a look before blaming row count.
  Incremental loading is therefore **not** proven necessary — the numbers say "measurable", not "unusable".
- Lesson worth keeping: an A/B where both sides are equally bad is not evidence. Measure a control before
  concluding a screen is slow.

- 2026-11-28 **Archive row template: fixed height tested, floor not explained.** Each Archive row is seven labels
  inside six nested containers, and its height was a `MinimumHeightRequest`, so every row was measured. Setting a
  fixed 64 pt height (same 20-swipe run, hardware GPU) moved janky from 24.08% to **23.23%** and p90 from 57 ms to
  **48 ms**, p50 34 -> 32 ms. So the change is worth keeping for the tail and does **not** explain the ~9.5%
  baseline a 23-row screen also shows. The remaining suspect is element count per row; testing that means
  redesigning the row, which is a layout change rather than a knob, so it is left as a decision.

- 2026-11-28 **the capture tool now answers the parser question, and proved it can say yes.** `probe.cs` reads
  the capture and reports what `TimingDataParser` makes of it, with three distinct verdicts: real TimingData
  arrived, the hub was silent, or the file is not one JSON object per line. All three were exercised:
  a keepalive-only capture from the hub -> "sent no TimingData"; the unit-test fixture written pretty-printed ->
  "not one JSON object per line" (11 lines, none valid); the same fixture compacted to one line -> "real
  TimingData arrived, 3 standings across 3 drivers", matching what the unit test asserts.
  The middle case is the one worth keeping: without it, a pretty-printed capture would have read exactly like a
  silent hub at 14:30, and the wrong conclusion would have been recorded as fact.

- 2026-11-28 **Commons search cannot identify a circuit, only rank files that mention its name.**
  Plan 4's aerial photograph was already built (Track screen, cached per circuit) but never measured; measuring it
  changed the answer. All numbers below are real requests, one per circuit of the 2026 calendar from
  `api.openf1.org/v1/meetings`.
  - **The shipped query took the first result, and the first result is often a drawing.** "Montréal circuit
    aerial" returns `F1 1978 circuit ile notre dame.png` first and
    `Circuit Gilles-Villeneuve, May 29, 2018 SkySat.jpg` second. Jeddah and Miami Gardens return nothing at all.
  - **Filtering to aerial-titled files** (`SkySat`, `satellite`, `Sentinel`, `Landsat`, `aerial`, …) gives
    **19 of 26** circuits a photograph, of which **2 are the wrong place**: `Caesars Palace Grand Prix circuit
    aerial photo 1981.jpg` (a circuit abandoned in 1984) for Las Vegas, and a file titled only `Aerial view` for
    São Paulo.
  - **Requiring the venue's name in the title** — the rule now in `WikimediaImageClient.FindAerialAsync` — gives
    **12 of 26**, with **1 still wrong**: `Speed Vegas Motorsports Park aerial photo 20220611.jpg` for Las Vegas,
    a different venue in the same city. Name matching establishes a city, not a circuit.
  - **The guard's cost is measurable and arbitrary**: correct aerials are lost where Commons titles the file with
    the circuit's official name rather than the city — Montréal (`Circuit Gilles-Villeneuve`), Monte Carlo
    (`Circuit de Monaco`), Spielberg (`Red Bull Ring`), Austin (`Circuit of the Americas`), Mexico City
    (`Autódromo Hermanos Rodríguez`).
  - **Commons rate limit, measured:** `429` after nine requests at 1.2 s spacing. The app's own gate
    (30/min, burst 2 ⇒ at least 2 s apart) is why it is not throttled; 2.6 s spacing answered 26 requests clean.
  - **Decision 2026-11-28 (user): keep the guarded version.** The caption prints the file title, author and
    licence, so a wrong venue is visible rather than hidden. The cache key moved to `circuit-aerial:` so a layout
    diagram stored by an earlier build is not served again.
  - **Not solved, and not cheap to solve:** circuit identity from an open source. A curated slug→Commons-category
    map would fix it and would be data to maintain; the OpenF1 payload's own `circuit_image` already gives every
    circuit artwork, so the photograph is decoration, not information.

- 2026-11-28 **the tab icons failed contrast on the light theme, and one mid-grey fixes both themes.**
  The thirteen `Resources/Images/*.svg` files carried a baked `stroke="#94A3B8"`. Measured contrast:
  **7.07:1 on `#15151E`** (dark canvas) and **2.37:1 on `#F4F6F9`** (light canvas) — the light figure is under the
  3:1 WCAG 1.4.11 asks of a graphical object, which is why the icons read as faint on white.
  Because the two failing and passing ranges overlap in a narrow band (roughly relative luminance 0.12–0.27),
  one colour clears both: `#6B7280` gives **3.75:1 and 4.47:1**. Chosen over a per-theme pair, which would mean
  thirteen more assets plus a swap on `Themes.Changed`. `#7C8595` also passes both (4.88 and 3.44) but has the
  lower worst case, so it was rejected. Verified by arithmetic against the palette file, not by eye.

- 2026-11-28 **no image from Commons has ever rendered in this app, and the screenshot proved it four minutes after
  I said the icon fix was verified.**
  The Track screen showed the correct caption with an empty grey frame: the file had resolved, the picture had not.
  Cause, measured: Wikimedia now serves thumbnails from `thumb.wikimedia.org`, which answers **403 to a request with
  no User-Agent** and 200 with any agent (app UA and a browser UA both returned 464 821 bytes). The control was
  given a bare URL through `Image.Source`, so *it* made the request - agentless - and the frame stayed blank. The
  same held for the Commons fallback portraits on Paddock, which nobody had noticed because Commons is only the
  third choice there.
  **Fix:** render from the bytes the resolver already downloads with the app's own `HttpClient`
  (`ImageSource.FromStream` over `ImageMemoryCache`), never from a URL. `F1Images` now does this for every image,
  the Track screen takes `F1Images.RemoteAsync` instead of binding `PhotoUrl`, and `F1ImageResolver.TryGetBytes`
  hands the bytes over. ADR-019 still holds: a `UriImageSource` would have written them to disk, a stream does not.
  **Verified by screenshot, not by reasoning:** the Track screen now draws the Albert Park aerial, and Paddock's
  cutout and car still draw.
  **Side measurement:** `iiurlwidth=640` now returns a `960px-` thumbnail with `utm_*` parameters - Commons ignores
  the requested width - so one circuit photo is ~465 KB. Acceptable at 12 cached pictures; it would not be at 1 147.

- 2026-11-28 **Jolpica was down for the whole afternoon, and that decided what could be measured.**
  `api.jolpi.ca` answered **502 with a Cloudflare error body to every path** — `f1/2024.json`, `circuits/monza.json`,
  `results/1.json`, `pitstops`, `drivers`, `constructors` — with the app's User-Agent, with a browser UA, and with no
  User-Agent at all (so it is the origin, not agent blocking). OpenF1 stayed up throughout. Consequence: the Plan C
  records pass (poles, podiums, fastest laps) could not be verified and was not written; Plan E's per-field verdicts
  therefore rest on the app's existing verified usage plus Ergast's documented shape, and are marked unverified
  where they do. Re-probe before starting either.

- 2026-11-28 **OpenF1 has started charging for anonymous access *while a session is live* — measured, and it breaks
  this app's premise.** At ~15:50 UTC, during the Qatar weekend, every `/v1` request answered **401** with:

  > "Live F1 session in progress. Global API access (including past sessions) is restricted to authenticated users
  > until the session ends. Get an API key here: https://buy.stripe.com/…"

  The same endpoints answered 200 anonymously at 12:20 and 13:27 UTC the same day, so this is a policy that engages
  for the duration of a session, not an outage. Consequences, in order of severity:
  - `API key`, `account` and `credit card` are now on the provider's own path for the most interesting hours of a
    race weekend, which contradicts `AGENTS.md`'s "Auth: none" row for OpenF1. The row is corrected there, dated.
  - The app degrades to "season unavailable: OpenF1 returned 401" on Track, Timing and Pit wall during exactly the
    hours it exists for. That is a product decision to make, not a bug to fix: either say so in the UI, or accept
    that a paid credential is now mandatory for live sessions — which the project's first rule forbids in the client.
  - The SQLite payload cache did not serve the earlier response, so the archive was empty rather than stale; worth
    checking whether a 2026 meetings payload was ever cached and under which key.
  - Unrelated to the NuGet upgrade in progress: the same 401 comes back from a bare `urllib` request with no app code
    involved.

- 2026-11-28 **SkiaSharp 4 obsoletes `SKPath.MoveTo/LineTo/Close` (`CS0618`, an error in this repo), and the
  replacement is geometrically identical.** `SKPathBuilder` + `Detach()` (owned path) or `Snapshot()` (drawn at
  once) replaced the three call sites in TrackMapPage, ComparePage and PitWallPage. Verified by a standalone
  `dotnet run` script rather than by eye: legacy `SKPath` and builder produce the same bounds (`0,0,160,120`), the
  same point count (4), and the built path rasterises (1 288 painted pixels, 1 080-byte PNG).
  Note for later: the 4.158.0 package ships **net9.0/net10.0 assets only** and depends on `Microsoft.Maui.Controls
  >= 10.0.110`, so it is consumed from net11 by asset compatibility, not by a net11 build.

- 2026-11-28 **Blacktop (`api.ocblacktop.com/v1`) measured with a real free-plan key: it replaces a timetable and
  a classification, not a live tower.** Auth is the header `x-api-key`, base `https://api.ocblacktop.com/v1`.
  Budget is in the response headers on every call: `x-ratelimit-limit: 60` per minute, `x-ratelimit-remaining`,
  `x-ratelimit-limit-month: 7500`, `x-ratelimit-reset-month` — the monthly figure is the one a background sync
  must respect, and no gate can enforce it.
  - **200 on the free plan:** `/formula1/events` (1 210 rounds in total, each *with a full session schedule*:
    session id, name, type, start and end, status), `/formula1/drivers`, `/formula1/teams`, `/formula1/seasons`,
    `/standings/drivers`, `/standings/teams`, and `/events/{eventId}/sessions/{sessionId}/results` (22 rows for a
    completed race, with position, lapTime, laps, status, driver and team objects).
  - **402 "This endpoint requires a paid plan", `requiredTier: hobby`:** `lap-times`, `lap-chart`,
    `telemetry/drivers/{code}`, and `live/sessions/{sessionId}/timing`. So the free plan cannot fill the Timing
    tower, the Track map or the Pit wall telemetry — the same gap OpenF1's 401 leaves, minus the timetable.
  - **Two shape traps, both measured:** `?year=2026` filters (27 rounds) while `?season=2026` is silently ignored
    (still 1 210 rows) — a caller that trusts the wrong parameter pages the entire history; and
    `/standings/drivers` returns a **bare array** where every other endpoint returns `{data, meta}`.
  - **Their website answers 429 to anything less than a browser User-Agent** (an Astro page, not an API error), so
    a documentation probe with a minimal agent looks like an outage.
  - **Licensing and the project's first rule:** this source needs a key, account and a Stripe-linked plan beyond the
    free tier, which `AGENTS.md` excludes as a candidate and forbids embedding in the client. `BlacktopClient` is
    therefore keyed at construction, refuses to call without one (`403`, no request), and is wired to nothing in the
    app yet.

- 2026-11-28 **MAUI Controls was ten servicing releases behind, because the version was inherited from the workload.**
  `Directory.Packages.props` used `$(MauiVersion)`, which the installed workload set answers with **11.0.0**; NuGet
  had **11.0.10** (measured). MAUI ships servicing fixes as NuGet independently of the workload, so the workload is
  unchanged at `maui-windows 11.0.0/11.0.100` and only the libraries move. Pinned to `11.0.10` in the props file, so
  the version is reviewable in a diff instead of following whatever SDK happens to be installed.
  Release notes checked (11.0.10, 370 commits): the items that touch this app are CollectionView fixes - including
  `[NET 11][Windows] CollectionView crashes when multiple CollectionViews share the same ObservableCollection`, which
  is the shape of the NEWS-tab crash fixed here on 2026-11-22 - plus `MauiWinUIApplication` properties marked
  obsolete and `Microsoft.Maui.Graphics` obsolete projects removed. **Nothing we use is among the obsoletions**: the
  build reports 0 warnings, and this repo treats obsolete API as an error.
  Verified after the bump: 189/189 tests, Windows app build 0 errors 0 warnings, smoke walk 0 PAGE/CRASH, and the
  Archive screenshot draws its 1 100-row CollectionView plus the all-time wins table.

## 2026-11-28 — endpoint audit: two corrections, one defect

**Correction 1 (mine).** I wrote in the first draft of plan §K that `championship_teams`, `team_radio` and
`meetings?year=2026` answer 404. They answer 404 **only with `&limit=` appended** — OpenF1 does not document a `limit`
parameter and rejects it with `{"detail":"No results found."}`. All three answer 200 without it. Lesson that generalises:
a 404 from OpenF1 means a bad query or a session with no data, so it must be re-probed without invented parameters
before it is recorded as an endpoint being unavailable. Also: `curl` on this box fails every call with error 43
(`CURLE_BAD_FUNCTION_ARGUMENT`) — use Python for probes, not curl.

**Correction 2 (the plan's, now fixed in `AGENTS.md` and `plan.md` §K/§K.6).** The 2026 calendar disagreement was
attributed to Jolpica being incomplete. It is not: the two rounds it lacks are **cancelled** (Bahrain, race day
2026-04-12; Saudi Arabia, 2026-04-19), which OpenF1 keeps with `is_cancelled: true` and all five sessions published —
hence 25 race sessions for 23 races. OpenF1 owning the circuit list still holds; the reason does not.

**Defect found and fixed.** `is_cancelled` existed in the payload and nowhere in `src`, so `OpenF1WeekendLoader` picked
the current-or-next round from sessions alone. A clock inside 10–12 April 2026 selected a cancelled Bahrain Grand Prix
as "this weekend". Fixed: `OpenF1Meeting.IsCancelled`, filter before selection, fail open when the meetings request
fails, `OpenF1WeekendLoaderTests` covers both paths. 195 tests green, Windows build 0 errors / 0 warnings.

**Measured facts worth keeping** (full table in `docs/research/2026-11-28-endpoints.md`): Jolpica `laps` is 1 129 rows
per race and honours `limit`, so a full race is 12 paged reads — cache the assembled result for 24 h; `status` holds
136 distinct codes; `sprint` answers 200 with `total=0` on a weekend without one, so "no sprint" is a state, not an
error; `team_radio` rows are free but every URL is on `livetiming.formula1.com`, so it stays closed.

## 2026-11-28 — lap chart built, and what the real payload proved

`laps` pages by **timing row, not by lap**: `limit=1000` still returns 100 rows, which is five laps of a twenty-car
race, so a 57-lap race is 12 requests and about 95 s at the 8/min gate. That cost is why the chart is a button with
"page n of 12" progress instead of an on-appear load.

Run through the shipped client and builder (`tools/lapchart-check.cs`, 2024 round 1): 12 pages, **1 129 rows**,
57 laps, 20 series, 20 fastest laps, session best **VER 1:32.608** — which is Verstappen's real fastest lap that
evening, so the parse and the paging agree with a fact outside the code. **11 missing positions** across all series:
the arithmetic (57 × 20 = 1 140 − 1 129) says those are the retirements, so the gaps in the lines are the race, not a
parsing hole.

Known gap, deliberately left: the chart is held in a transient view model, so revisiting a race re-reads all twelve
pages. It belongs in `SqliteFactsCache` next.

## 2026-11-28 — standings and status history, measured

`/{season}/driverStandings.json` and `/{season}/constructorStandings.json` answer the **same payload shape as the
champions endpoint**, so `JolpicaChampionPayload` serves both reads: `/driverStandings/1.json` is just that read with a
filter. No second DTO was needed once the existing one gained `round`, `ConstructorStandings` and `nationality`.

`/status.json` is the **whole archive**, not a season: 136 statuses, 26 335 results, 15 524 classified finishes and
10 811 retirements, "Engine" the single biggest cause at 2 011. Two pages at the hundred-row cap. A per-season split
therefore needs that season's results — which `JolpicaSeasonResultsClient` already carries per row.

Real-data run (`tools/standings-check.cs`): 2024 → Verstappen 437 pts / 9 wins, Norris 374, Leclerc 356; McLaren 666,
Ferrari 652 — every one of them matches the published championship, so the parsers read the right fields.

`dotnet format` reports 1 592 findings in the App project, none of them in the files touched here: that project has
never been format-verified (its notes say it cannot be on a machine without the Android SDK). Files written by the
`write` tool land as CRLF and are normalised to LF by hand; `.gitattributes` says `eol=lf`, so git sees only the real
change.

## 2026-11-28 — the follow-ups, and a status vocabulary trap

Both follow-ups are closed and measured end to end:

* **Lap chart cache** — `lap_charts` table (schema v5) via `LapChartService`, 24 h TTL, caching the *read* (rows and
  codes) so a builder change still reaches cached races. 2024 Bahrain: cold **67.7 s / 12 pages**, warm **0.01 s**,
  chart identical. The comparison needed element-wise checks: `LapSeries` holds an `ImmutableArray`, whose `Equals`
  compares array identity, so record equality can never match across reads.
* **Per-season non-finishes** — `StatusSummary` over the season results the teammate-duel screen already caches, so no
  new endpoint and no new table: 2024 cold **22.3 s (5 pages)**, warm **0.02 s**. 2024 reads 479 results, 425
  classified, 54 not (49 Retired, 3 Did not start, 2 Disqualified).

**The trap, caught by real data and not by the tests:** the two Jolpica endpoints spell a lapped finisher differently.
`/status.json` says `+1 Lap`; result rows say **`Lapped`**. The first classifier only understood the former, so 138
lapped cars in 2024 were counted as retirements — a wrong fact on screen with green tests. `StatusClassifier` now
accepts `Finished`, `Lapped` and `+N Lap(s)`, and the test pins all three.

**Also corrected:** the earlier note in this file describing `/status.json` as the source for "retirements by cause"
is superseded — that read was removed from the app, because a season picker showing all-time totals is a false
statement about the chosen season.

## 2026-11-28 — pit stops: two payload facts that change what the screen may say

Measured on `/{season}/{round}/pitstops.json`, the endpoint the race-detail screen already consumed:

* **`duration` is the whole pit-lane stop, not the stationary time.** 2024 Bahrain's quickest is **24.069 s**; F1's own
  graphics show ~2.4 s of stationary time and that number is not in this payload. The screen now says "quickest
  pit-lane stop" and the domain doc says the same.
* **A long stop is written `m:ss.mmm`.** One 2024 stop is `1:14.773` (74.773 s), and `double.TryParse` returns false on
  it, so that stop was being shown as "not published". `TimingText.ParseSeconds` now accepts plain seconds *and*
  `m:ss.mmm`, and the lap-time path uses the same parser instead of keeping a copy.
* **Coverage starts in 2011, and before that there are no stops at all**: 1998, 2009 and 2010 answer with zero rows;
  2011 answers 45 rows, every one with a duration. So an old race's note says "no pit stops published", not "no times".
* **Pit-stop rows name drivers by id** (`max_verstappen`), because that is all the pitstops payload carries. The client
  now maps the id through the same race's classification, which it fetches anyway, so the board reads "Max Verstappen".

A board of 30 stops with 30 measured values and no ids was confirmed for 2024 Bahrain through `tools/pitboard-check.cs`.

## 2026-11-28 — identity pages: the API's two refusals, and what they cost

`/drivers/{id}/driverStandings/1.json` and `/drivers/{id}/driverStandings.json` both answer **400** (the second says
`Missing one of the required parameters ['season_year']`). So a driver's title count is one request per season if asked
of the API. The career sheet therefore reads titles from the **cached champions** the Facts screen writes, and prints
"not read" when that cache is cold instead of "none" — a distinction the tests keep.

Cheap facts confirmed: career wins are `MRData.total` of `results/1.json`, **one row, no paging** (Verstappen 75, McLaren
202 from a single call). Identity endpoints return name, code, number, birth date, nationality and a Wikipedia URL —
and for circuits, coordinates but **no geometry** (that stays OpenF1, 2023+).

Absent everywhere: chassis, engine, gearbox, weight, logos, mid-season upgrades, and any FIA rule text beyond titles and
links. The research file records each with the reason, so no car screen gets built on hope.

## 2026-11-28 — the lineage table: three provider quirks, each caught by a check

Building the team page meant building the join Jolpica lacks, and verifying it against the API rather than trusting the
history I know:

1. **The 2006 team is listed twice** — `mf1` and `spyker_mf1` both hold season 2006. Including both would count that
   season twice in any sum. Only `mf1` is in the chain, and a test pins it.
2. **An id can span unrelated eras of one marque** — `honda` 1964–68 *and* 2006–08, `mercedes` 1954–55 and 2010–,
   `alfa` 1950–51 and 2019–23, `aston_martin` 1959–60 and 2021–, `renault` 1977–85 and 2002–20. So a lineage total
   follows the **marque**, and `Established` is the start of the *unbroken* chain, not the earliest id season.
3. **Ids overlap in time** — `renault` reaches 2020 while `lotus_f1` covers 2012–15 — so a naive ordered comparison
   reports gaps of ten seasons that do not exist. The check merges spans first, then tests that the union is continuous
   from the declared start.

Result: Aston Martin's chain reads Jordan → MF1 → Spyker → Force India → Racing Point → Aston Martin and sums to **5
wins**, Jordan's 4 plus Racing Point's 1. That is the published record, which is the only reason to trust the table.

## 2026-11-28 — the circuit page, and why it resolves by date

The app never holds a Jolpica circuit id: OpenF1 names circuits after the town ("Sakhir", "Yas Marina") and Jolpica
after the venue ("bahrain", "yas_marina_circuit"). `JolpicaCircuitWinners` had already solved that by looking the race
up in the season calendar and matching the **race date**, so the circuit page reuses the same seam instead of inventing
an alias table — one calendar read, one identity read, and the winners come from a cache the Track screen already fills.

Verified through the shipped client on the 2024 British Grand Prix: `Silverstone Circuit (silverstone)`,
`Silverstone, UK 52.0786,-1.0169`, **61 races · 34 winning drivers**, Hamilton 9 (last 2024), Prost 5, Schumacher 3 —
all published figures.

Jolpica still publishes no geometry for a circuit, so the page states the venue and does not draw a shape; the outline
on the Track screen is a car's GPS loop and stays there.

## 2026-11-28 — the career table: 254 rows, and the season that is not in the season payload

`/drivers/{id}/results.json` returns races that each carry `season` and `round`, unlike the season-wide
`/{season}/results.json` whose race rows do not (the season is the request). Sharing one DTO for both meant adding
`season` to the race row, which is harmless for the season reader and necessary for the career one.

Cost measured: a modern career is **254 rows / 3 pages**, cold **2.3 s** — the burst allowance covers three requests, so
this read is much cheaper than the lap chart's twelve — and warm **0.01 s** from a `driver_results` cache (schema 6).
Rows come newest-first on screen; the debut row reads `2015 R1 Australian Grand Prix R Toro Rosso`, which is right.

## 2026-11-28 — virtualization, and the pit-stop era

The driver sheet listed a career in a `VerticalStackLayout`, which materialises every row: 254 rows for Verstappen, ~500
for a long career. It is now a `CollectionView` with the facts card as its **header** — the pattern the archive uses —
because a virtualised list nested inside a `ScrollView` scrolls inside a scroller. `MeasureFirstItem` is set so uniform
rows are measured once.

Pit-stop coverage, sampled one round per era: **no stops at all before 2011**, 45 in 2011 and 41 in 2012, every stop
with a duration, and `m:ss.mmm` durations only in later seasons. So the empty case is a property of the era, and the
screen says so; the "stops but no times" branch has never been observed and is kept only as a guard.

## 2026-11-28 — reviewer pass over the day's 13 commits

Run inline (the subagent tool is still absent from this session), in the shape lane H describes: read the diff, rank
findings, fix nothing that is only taste.

**Fixed, real:**

* `DriverCareerPage` rebuilt its content without detaching the views it reuses — and after virtualisation it reuses the
  `CollectionView` itself, so every rebuild re-parented a list the old tree still held. `Surfaces.Detach` now covers both
  the list and the button.
* `SqliteFactsCache.MigrateAsync` replayed its v3 purge on any version bump, because steps were guarded by "out of
  date" rather than by the version they belong to. An additive bump (v5 → v6, the `driver_results` table) would have
  deleted rows again — harmless because that delete is idempotent, but the next destructive step would not be.

**Fixed, test quality:** an assertion in `CachedReadsTests` that could never fail (`Assert.Null(x.IsDefault ? ... : null)`)
now asserts the array is empty and the totals are zero; a test named for two quirks asserted one, so it is renamed for
the one it checks.

**Checked and clean:** no `async void`, no `.Result`/`.Wait()`/`Thread.Sleep` in the added lines; no page nests a
`CollectionView` inside a `ScrollView`; every UI event handler awaits inside try/catch and logs through `Diagnostics`.

## 2026-11-28 — podiums and fastest laps: free, but bounded by the rows that carry the block

No new endpoint was needed. The `FastestLap` block already rides the classification rows the archive syncs, so:
`RaceResultRow` gained `FastestLapRank`/`FastestLapSeconds`, `season_results` gained two columns (schema 7), and one
`ComputeRecords` call counts podiums and fastest laps alongside wins and poles.

Two measured details matter:

* **17 of 479 rows in 2024 carry no `FastestLap` block** — the non-classified entries — so a fastest-lap total is
  bounded by the rows that publish it, not by the race count. Counting `rank == 1` is right; assuming one fastest lap
  per race would not be.
* **Coverage follows synced seasons, not the calendar.** The tables say "since {first synced season}" and grow as seasons
  are opened; a full 1950→ pass is priced at ~385 requests (~48 min) and remains a decision, not an assumption.

Verified on 2024: Verstappen 14 podiums (Leclerc 13, Norris 13, Sainz 9, Piastri 8), Norris 6 fastest laps — published
figures. `tools/records-check.cs` re-runs it.

Also fixed while doing this: the v7 migration first failed on every **new** database with *"duplicate column
fastest_lap_rank"*, because `CREATE TABLE` already had the columns and the `ALTER` ran anyway. The column add now reads
`PRAGMA table_info` first.

## 2026-11-28 — flags: deterministic paths, three real holes; weather: an era, not a gap

Flag URLs on F1's media host are `Flags 16x9/{slug}-flag.png`, so a slug table beats 1 100 requests. Probed every one of
the archive's 34 countries: **31 resolve**, and the three that do not — **Korea, Argentina, Morocco** — get no flag
rather than a placeholder. Three slugs differ from the country text because Jolpica abbreviates (UK → `great-britain`,
USA → `united-states`, UAE → `united-arab-emirates`); OpenF1's long forms map to the same images.

Weather comes from OpenF1's per-session samples, resolved by race date. Coverage begins in **2023**, so an older race
states the era. The trap: `OpenF1Client.GetSeasonSessionsAsync` **throws** `ArgumentOutOfRangeException` for a year before
2023 — it does not return an empty answer — so asking it for a 1974 race would have failed the entire race page. The
client now returns a 204 for that era without making a request, and a test asserts the handler saw none.

## `USE_BIOMETRIC` in the APK comes from MAUI, and is left alone, 2026-11-29 #android

Measured on the shipped APK (`aapt2 dump permissions`): besides our own `android.permission.INTERNET` the manifest carries
`android.permission.USE_BIOMETRIC`, which **nothing in this app calls**. Traced with `dotnet list package
--include-transitive -f net11.0-android` → `Xamarin.AndroidX.Biometric` **1.1.0.33**, a transitive MAUI dependency, and its
own merged manifest (`obj/Debug/net11.0-android/lp/182/jl/AndroidManifest.xml`) declares the permission for us.

**Dead end: removing it with `<uses-permission … tools:node="remove" />`.** It works — the permission disappears from the
APK — but it is a manifest-merger override aimed at a library's manifest. It depends on the library keeping the same
declaration shape, it produces no error when it stops matching, and it sits in our manifest looking like a decision about
biometrics. Declined (user, 2026-11-29) and reverted.

**Consequence:** the store listing shows a biometrics permission this app cannot use. The real fix is MAUI dropping the
dependency; `androidx.biometric` also brings `USE_FINGERPRINT` through `androidx.core`. Re-check after any MAUI bump.

## Fast Deployment's second failure mode: `/data/local/tmp` is not executable, 2026-11-29 #android #emulator

After a normal `-t:Install`, the app started and drew **nothing** — an empty `action_bar_root`, no text in the
accessibility tree — then died with `ANR in com.companyname.f1mauiapp … Reason: ProcessRecord{…} failed to complete
startup`. No managed exception, no tombstone, `logcat -b crash` empty.

The cause, from an SELinux audit line in the app's own log stream:

```
avc: denied { execute } for path="/data/local/tmp/fastdeploy2/com.companyname.f1mauiapp/0/x86_64/System.Net.Requests.dll"
scontext=u:r:untrusted_app:s0 tcontext=u:object_r:shell_data_file:s0
```

Fast Deployment had put the assemblies under `/data/local/tmp/fastdeploy2/...`, which is `shell_data_file` — an app may
not execute from there. Every assembly load failed, the UI thread never completed its first layout, and the watchdog
killed it.

`-p:EmbedAssembliesIntoApk=true` **did not work on an incremental build**: the resulting 153 MB APK contained no
`libassembly-store.so` at all (checked with a zip listing, not with optimism). A Release build produced a 45 MB APK with
`lib/x86_64/libassembly-store.so`, installed and ran. **When an Android build here misbehaves, list the APK's
`lib/*/libassembly-store.so` before investigating the app.**

This also re-frames the earlier `shellitem_coordinator not found` exception: it was a half-loaded assembly graph, not a
.NET 11 Shell defect. Nothing in this app needed fixing for it.

## A Release Android build rewrites `packages.lock.json`, 2026-11-29 #nuget #build

`src/F1App.App/F1App.App.csproj` references `Ailoha.Agent.Maui` with `Condition="'$(Configuration)' == 'Debug'"`, and
central package management keeps **one** lock file per project. So a `-c Release` restore records the Release graph and
silently deletes ~110 lines (the Android-targeted Debug-only package and its transitive closure) from the locked graph;
the next Debug restore puts them back.

Observed exactly that: a Release build to get an installable APK dropped them, and the change was briefly committed
before being reverted. **A lock-file diff that only removes `Ailoha.*` lines is this trap, not a real dependency change.**

Consequence to check before trusting CI: if `release-alpha.yml` builds `-c Release` and the workflow runs with
`Reinstate`/`LockedMode`, the mismatch surfaces as NU1004 rather than as churn. Either way, this is worth a look the first
time the release workflow actually runs — which it still has not.

## Two claims I got wrong by reading the layer below the one that mattered, 2026-11-29 #lesson #plan

Both were written into the plan as facts and both cost a lane of work to disprove. Recorded because the pattern is
mine, not the plan's:

1. **"The lap chart is uncached and re-reads twelve pages."** False. I read `JolpicaLapTimesClient`'s constructor — no
   cache — and never looked at `LapChartService`, which reads and writes `SqliteFactsCache` with a 24 h TTL and was
   already asserted by `CachedReadsTests`. *Read the consumer, not the collaborator.*
2. **"Podiums and fastest laps are not in what the app downloads."** False twice over: the vault does use
   `/{season}/results/1.json`, but `JolpicaSeasonResultsClient` separately reads the full `/{season}/results.json`,
   `RaceResultRow` already carries `FastestLapRank`/`FastestLapSeconds`, schema 7 already has the columns,
   `RaceVaultService.ComputeRecords` already counts podiums and fastest laps, the Archive already renders "MOST PODIUMS"
   and "MOST FASTEST LAPS", and `PodiumRecordsTests` covers it. The real gap is **coverage** — those rows exist only for
   seasons someone opened.
3. And a third, about a payload shape rather than code: §S.2 said native crashes carry a `contexts.android` block. No
   shipped Sentry SDK writes one; the install path lives only in `debug_meta.images[].code_file`, and the before-send
   hook never sees native events at all.

The rule that would have caught all three: **a claim about cost or payload shape is a claim about the code path that
executes, so trace it from the entry point** — the screen, the sync, the event that fires — instead of from the class
that looks like it should be involved.

## `release-alpha.yml` would have failed its first run in two jobs, 2026-11-29 #ci #measured

Never executed, so nobody found it. `-p:PublishDir=out/android/` is **project-relative**; measured here by publishing to
`out/probe/` on the windows target, which wrote to `src/F1App.App/out/probe/`. Every upload step in the workflow read
`out/...` from the workspace root, with `if-no-files-found: error` set — so the android job would have failed, and the
windows job would have failed in `Compress-Archive` before it got that far. The ios job had the same shape.

Fixed by publishing to `${github.workspace}/out/...`. Publish output also got a `.gitignore` entry, which it lacked.

**Second trap in the same file, not yet fixed:** `packages.lock.json` for the app project is **RID-sensitive** — a
restore with a different RuntimeIdentifier rewrites the file's per-RID sections (`iossimulator-x64` ↔ `ios-arm64`), just as
the Debug-only package did for configurations. Any publish therefore leaves a lock diff that looks like a dependency
change and is not one.

## Flattening a field also removed its fill, 2026-11-29 #android #ui #regression

`FlatFields.Install()` sets `handler.PlatformView.Background = null` for every Entry, Editor and **Picker** on Android.
That removes the Material underline — and it removes the fill with it, because `BackgroundColor` is painted by the same
drawable. Five pickers (Results, Strategy, Compare ×2, Settings) became invisible as controls: no edge, no chevron,
just body text where a control should be. The archive and the report form were fine only because they had already been
wrapped in `Surfaces.Field`.

Rule: **on Android, a flattened input must be given a surface.** `Surfaces.Field` is that surface, and it is now used by
every picker as well. A future `Entry` or `Picker` without it will look like a sentence.

## Compare was flat because its defaults were parked cars, 2026-11-29 #data #ui

The chart drew a grid and no traces. Three candidates were plausible — provider has no speeds, the loader pairs positions
with speedless rows, the renderer mis-maps — and the measurement killed all three for the general case:

* `/v1/car_data?session_key=11424` → **360 206 rows, 22 drivers × 16 373, 0 null speeds**;
* inside the replay's 30 s window: **2 288 car rows, 2 420 location rows, 0–312 kph**, and replaying the pairing rule
  exactly, **2 420 of 2 420** location rows pair within tolerance, none falling back to `?? 0`;
* cars **1 (NOR)** and **3 (VER)**: `speed 0 / gear 0 / rpm 0` for all 104 samples of that window.

The Compare pickers defaulted to the first two entries of a list sorted by car number. Those two cars. So the screen drew
two flat lines along the floor and said "this replay window carries no speed samples", which was false for 19 of 22 cars.

**Lesson:** a default chosen by ordering is an assumption about the data. When a screen's first view is empty, check what it
selected before checking what it drew.

## The Settings switch is not exposed as a checkable control, 2026-11-29 #android #accessibility #unverified

Looking for the switch's real tap area on the Settings screen (`uiautomator dump`, Android 16, 420 dpi):
`class="android.widget.Switch"` nodes → **0**; nodes with `checkable="true"` → **0**. The screen itself is up
(`APPEARANCE` and `LIVE FEED` are in the tree).

Two readings, and this dump does not distinguish them: MAUI's `Switch` on Android may map to a view that carries its state
in a drawable rather than in the accessibility node, or my filter missed it because attribute order in the XML differs.
**Not decided.** What would decide it: a TalkBack pass (does the switch announce its state and respond to a swipe), or a
`uiautomator dump` printed in full and read by eye.

Why it matters beyond cosmetics: the review's finding was that the switch is drawn ~29×14 dp against a 48 dp request. If it
is also unexposed to accessibility services, the defect is not "too small" but "unreachable without sight".

## 2026-12-06 — agy handoff

- Recovered `Pi Agent Harness Extras Usage` (`95b7eee5-1de4-41b4-80b5-7086b5f8e1ce`) from Antigravity's local
  transcript. The last user decision was `/plan`: draft and request approval, not implementation. The plan was not
  saved before the two review subagents stopped with quota errors. `master` was clean on recovery at `faa6c81`.
- Recovered baseline from Dec 5: telemetry 290 passed, visuals 13 passed, Windows app built with zero warnings and
  errors. These are historical logs, not fresh Pi runs. The local `agy` skills manifest is under ignored `.agents/`.
- **Correction (three independent Pi reviews, 2026-12-06):** the first count of 56 synthetic constructions missed
  the multiline branch in `SeasonPitStopsService.cs:177–179`: `rg -nU 'new HttpFailure\(\s*204\b' src` finds **57
  sites across 27 files** at `faa6c81`. These are sentinel sites, not genuine absences or one-to-one UI leaks. There
  are seven direct production sentinel checks, not five; the earlier review missed weather and team career.
- `FiaRegulationsClient` uses the sentinel for unrecognized markup. `JolpicaFactsClient` and `SeasonPitStopsService`
  can use it after failed reads, including throttling. The UI review also found broad 404 handling in Results and
  Strategy and previous-selection state that needs to be checked when adding the new case. The
  [implementation draft](../superpowers/plans/2026-12-06-fetch-result-nothing-published.md) covers these cases and leaves
  broader replay lifecycle and TalkBack work separate. No builds, tests or device checks were run in that planning pass.
- Execution checkpoint: 290 telemetry tests passed before edits. Four focused assertions failed as expected on fake
  204s; after preserving HTTP/throttle outcomes for champions and season stops, the focused suite passed (5) and
  the telemetry suite passed (293). The union is not yet migrated across producers/consumers; do not ship this slice.
- All four navigation/Spec Kit lanes completed. The [navigation review](../research/2026-12-06-navigation-ux-review.md)
  maps 22 pages and five fan journeys. Season row taps request replay without navigating; Track can retain outdated
  marker eligibility. Dead-looking Android tabs and hidden Windows children are historical findings to reproduce, not
  current device verification. **Correction:** §T.3's proposed `Pit wall → Live` would mislabel replay, so it was
  superseded. No app navigation changed. Spec Kit supports Pi and `agy`, but its project-local scaffold duplicates
  the existing workflow; borrow acceptance scenarios only. The user subsequently authorized an isolated Spec Kit
  pilot for the first journey; the recommendation above concerns adopting it in the app repo.
- Four follow-on reviewers produced the [device checklist](../research/2026-12-06-navigation-device-checklist.md).
  **Correction:** the route audit described career rows as actionable when they have IDs. At `faa6c81` none of the
  driver rows do: `JolpicaStandingsClient` omits `SubjectId`, unlike the constructor mapping. Verified in pinned
  source against the empty default and page tap guard. This blocks Driver Career via Standings regardless of device
  or provider; keyboard and Back still need the native walkthrough. No app fix or device pass in this prep batch.
- [Journey 1 baseline and pilot](../research/2026-12-06-replay-navigation-baseline.md): both native builds reproduced
  premature replay success, missing Weekend handoff, and stale map art after a Track failure. Android Season tab
  switching worked from pushed Weekend in this run. Isolated Spec Kit CLI init succeeded; a standalone checklist was
  blocked without a plan. The independent reviewer completed on retry; recommends truthful state first and contextual
  pushes with independent page state, not replacing Shell. Positive replay and nested native return remain unproven.
- Weekend and Season design builder check identified three ambiguities. The design now scopes explicit replay to the
  user actions, not startup; gives an ended recording a final-frame state until its generation is replaced; and allows
  the Weekend clock to be pinned only in a native acceptance build, with real provider data. User approved the design.
  The [implementation plan](../superpowers/plans/2026-12-06-weekend-season-navigation.md) separates four tasks and
  flags §T.1 overlap in the runner, status mapping and four view models; default integration order is §T.1 first.
  Windows/Android positive data and native return remain gates, not results from the planning pass.
- End-of-planning worktree check saw an unrelated `src/F1App.App/F1App.App.csproj` change (UTF-8 BOM and
  `UserSecretsId`) appear during the turn. No planning tool wrote that file; provenance was not established and the
  change was left intact. The navigation plan neither needs nor adds credentials.

## 2026-12-06 — T.1 execution

- User approved Weekend/Season plan execution. Follow its dependency order: finish §T.1 before starting replay
  generation and navigation. The existing standing preference and §T.1 ledger keep work in the current checkout.
- Calendar/cache, timetable and Commons: six expected regression failures before changes, then 299 telemetry tests
  passed. The old calendar refresh returned a successful empty list even when the last published rounds were still
  cached. A cold read now returns typed absence; missing or unusable calendar rows are failures, not publication state.
  The timetable preserves the OpenF1 absence reason with no gateway; Commons retries the plain search only on absence.
- Replay input loader: four expected failures before changes, then 303 telemetry tests passed. Empty outline, replay GPS
  and car data are distinguishable; HTTP 503 and retry-after still propagate. This is not a replay lifecycle fix or proof
  of real marker movement. Weather: three expected failures before changes; old-era, missing modern session, empty modern
  weather and genuine 404 retain distinct outcomes.
- Latest verification: 312 telemetry tests passed, Windows Release compiled (zero errors/warnings), and the weather
  diagnostic compiled without running provider probes. Telemetry library and telemetry-test format checks passed.
  LSP left stale `FetchStatus` reference findings; the subsequent compiler run passed. No new native session or iOS
  build was verified in this slice.
- The previous checkpoint had 34 synthetic `new HttpFailure(204, …)` sites. After the Facts, Blacktop, circuit,
  Strategy, Timing and race-detail pass, a multiline scan of `src`, `tests` and `tools` found no C# constructors
  using 204; one stale Vault XML comment remains. The race-detail and lap-chart regression cases failed as expected
  before wiring; afterwards 328 telemetry tests passed and Windows Release built with zero warnings and errors.
  The remaining consumer/cache and non-Windows verification gates are open. The externally appearing
  `F1App.App.csproj` and `tools/blacktop-proxy` edits were not touched.

- Follow-up: `JolpicaPublicationTests` reproduced null Vault bodies appearing as empty seasons and empty
  classifications appearing as zero non-finishes (2 failed, then 330 telemetry tests passed). Vault rejects an absent
  race list but keeps a published empty season non-fatal. The standings summary uses typed absence; backfill and duels
  still consume valid empty season lists without writing them. The 13 visual tests, four format checks, both local
  Release heads (Windows and Android, 0 warnings/errors), and all 10 top-level C# tools compiled or passed. A multiline
  C# scan found no 204 references. iOS and native selection/TalkBack checks were not run.
- Final local §T.1 pass: the backfill regression failed first (an unpublished season incorrectly returned null/success),
  then passed while older seasons still landed and the unpublished one stayed resumable. Standings clears all three
  lists on selection and guards late table/retirement responses. 331 telemetry, 13 visual and 6 Android Appium tests;
  Windows and Android Release compiled with 0 warnings/errors, all four format checks and 10 tool builds passed.
  Android Appium smoke is not the targeted empty-publication/replay fixture walk and did not verify TalkBack.

## 2026-12-06 — Worker and Sentry checkpoint

- The owner reports setting up the personal Worker and Sentry DSN. No credentials were examined, no hosted route
  was called, and no crash delivery was verified. The older “not deployed” and “DSN not provisioned” notes described
  the previous state, not the current report.
- The owner agreed to put Jolpica first and OpenF1 later in the roadmap. The local Jolpica follow-up is below.
  `tools/blacktop-proxy/src/index.js`
  already caches an OpenF1/Blacktop timetable and Jolpica calendar, classification and standings, behind the personal
  token. `src/F1App.App/MauiProgram.cs` wires that gateway only through the Blacktop client; the main data clients
  still call their providers directly. The second deployment would separate the anonymous cache from the Blacktop
  credential, not give Cloudflare-provider failover by itself.
- The [Jolpica-first pilot](../plan.md#g1-separate-cache-for-anonymous-data--planned-2026-12-06) calls for bounded,
  visibly stale last-known-good data and a direct/offline fallback. [Jolpica](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md) recommends caching but limits
  anonymous requests per IP; a shared cache must also pace cold fills. [Cloudflare KV](https://developers.cloudflare.com/kv/reference/faq/)
  is eventually consistent. [OpenF1](https://openf1.org/) documents a live-data access window; a keyless cache cannot
  supply data it has never fetched. Per `AGENTS.md`, keep Formula 1 artwork hotlinked, not rehosted.
- Owner selected all alpha users and approved the [design](../superpowers/specs/2026-12-06-jolpica-alpha-cache-design.md):
  scheduled refresh of a fixed set rather than letting public cache misses call upstream. The [implementation plan](../superpowers/plans/2026-12-06-jolpica-alpha-cache.md)
  caps normal hourly work at six Jolpica requests, treats the two standings bodies as one snapshot, and keeps Worker
  data out of existing durable local caches so stale data cannot become fresh on restart. The current
  [Jolpica terms](https://github.com/jolpica/jolpica-f1/blob/main/TERMS.md) (updated 2026-12-05) license data under
  CC BY-NC-SA 4.0 for non-commercial use; preserve attribution and keep the data terms separate from the app code
  license. No deployment was performed.

## 2026-12-06 — Jolpica pilot implemented locally

- Four real anonymous Jolpica probes at 1.1 s spacing returned the expected calendar, standings pair and classification
  for 2024. The default Node agent saw a 403 first; the configured project agent succeeded. See the
  [Worker README](../../tools/jolpica-cache/README.md) for bytes and IDs.
- Six Node tests verify zero public upstream fetches, staleness/expiry, no overwrite on invalid input, atomic standings,
  persisted retry delay and rollout boundaries. Wrangler’s loopback fixture returned 404 cold, filled on its local cron,
  and served 300/300 warm reads with zero public refresh calls while upstream returned 503. See the
  [runbook](../deploy/jolpica-cache.md) for p50/p95. Wrangler 4.169.0's development dependency audit was not clean;
  4.171.0 with the lock was audited at zero reported vulnerabilities. No Blacktop/package changes made by this pass.
- 355 telemetry tests, 13 visual tests and six Android Appium smoke tests passed. Windows and Android Release builds
  compiled with zero warnings/errors; four format checks, both workflow YAML checks and `git diff --check` passed.
  MSBuild item inspection proved the absent and present metadata cases; app tests pin invalid-origin rejection.
- Ruling: a configured miss leaves any usable direct SQLite payload in place; no Worker response is written to either
  durable cache. Optional race sections retain their direct calls and may delay classification display; staging must
  exercise a real throttle. A failed optional section does not erase the classification or become “not published.”
- No hosted resources, repository variables, release, or credentials were touched. Targeted stale-device and TalkBack
  behavior, iOS, hosted quota/reachability, and staging rollback are open.

## 2026-12-06 — Parallel Jolpica follow-up

- Three agents worked in parallel: one added `tools/jolpica-cache/test/outage-rehearsal.test.mjs`, one reviewed the
  Worker, and one mapped native acceptance. The normal `npm --prefix tools/jolpica-cache test` suite now runs the
  rehearsal: 7/7 passed, Node 26.14.0. It drives actual Worker handlers against fixture fetch and in-memory KV:
  calendar, standings and classification miss cold, fill on schedule, retain original timestamps through 503,
  and miss at hour 72. Each scheduled run made four fixture calls; public reads made none.
- Real-upstream cron is blocked. A local probe returned a fixture `429 Retry-After: 7200` with an injected KV write
  failure at tick zero; the Worker made another request at tick one hour. `tools/jolpica-cache/src/index.js` stores
  cooldown in eventually consistent KV; a failed write leaves no shared deadline. Keep snapshots in KV, but enforce
  the schedule against authoritative, fail-closed state before sending real requests. The runbook now requires a
  separately named, fixture-only staging Worker with cron disabled and explicit approval.
- Two additional local policy probes in `tools/jolpica-cache/src/policy.js`: ISO `2026-01-01` (not an HTTP date) yields a
  60 s cooldown instead of 1 h; a `RaceTable.season` of `2025` containing valid `2026` rows is accepted for `2026`,
  while the app requires the table season to match. Neither production behavior was changed in this follow-up.
- Native acceptance: reuse `SeasonYearPicker`, `more.facts`, `more.results`, `more.timing`, and the existing Android
  navigation helpers. The harness has no provider injection; use an isolated candidate with fixture HTTP handlers
  (including direct providers) or a trusted HTTPS fixture and controlled direct responses. Verify filled-to-unpublished
  selection, late-response isolation, stale timestamps and attribution, then empty GPS/car samples with a settled
  failure reason. `TimingTowerViewModel.Render` sets `HasFailed` before `StatusLine`; the page announces on the former,
  so prioritize the empty-replay TalkBack check. For iOS use a compatible Mac with matching Xcode/workload and a
  compile-only simulator build; the release workflow is not a compile-only test. No native or hosted checks ran here.

## 2026-12-06 — Worker policy corrections

- Calendar validation now checks `RaceTable.season` before caching, matching the app's acceptance rule. The regression
  asserts both the original payload and its timestamp survive a refresh where all individual race rows look valid but
  the enclosing season is missing or wrong. Local fixtures now include a table season.
- `Retry-After` now recognizes integer seconds and the three [RFC 9110 HTTP date forms](https://www.rfc-editor.org/rfc/rfc9110.html#section-5.6.7),
  interprets obsolete dates as UTC, and uses the existing 1 h fallback for invalid timestamps. All four focused tests
  showed the expected failures first. `TZ=America/Los_Angeles npm --prefix tools/jolpica-cache test` passed 10/10;
  the non-UTC timezone exercises the asctime case.
- This fixes parsing, not persistence. [Cloudflare's SQLite-backed Durable Object storage](https://developers.cloudflare.com/durable-objects/api/sqlite-storage-api/)
  is strongly consistent, unlike snapshot KV. Proposed: use a single internal refresh coordinator that persists an
  in-progress marker before any Jolpica call. If the run disappears or the completion write fails, the marker stays
  blocked pending operator recovery instead of allowing an early retry. No Durable Object binding, cloud resource,
  app change or device check in this pass.

## 2026-12-06 — Refresh gate implemented locally

- `tools/jolpica-cache/src/refresh-gate.js` commits a pending marker before upstream access; the SQLite-backed
  `RefreshGate` is bound in `tools/jolpica-cache/wrangler.toml` with `crons = []`. Public reads still use only snapshot
  KV. A write failure after a 429 leaves the marker pending across a fresh coordinator instance; an errored 429
  response body does not prevent saving its known deadline. Upstream budget and 72 h snapshot expiry are unchanged.
- The first implementation showed eight failing assertions before GREEN. After independent review the errored-body
  regression failed again before its fix. The follow-up review closed all three concerns (errored 429 body, truly
  asynchronous settlement rejection, and receipt-time calculation). Parent rerun: 17/17 with
  `TZ=America/Los_Angeles npm --prefix tools/jolpica-cache test`; Node syntax and `git diff --check` passed.
- The implementation agent's Wrangler 4.171.0 fixture smoke used isolated local KV and Durable Object state:
  calendar 404 → local `/__scheduled` RPC → calendar 200. It did not contact Jolpica; no hosted cron, provider quota,
  or rollback was verified. The [runbook](../deploy/jolpica-cache.md#pending-refresh-recovery) records the documented
  cron propagation delay, the limits of Data Studio for Durable Object KV data, and the still-unapproved private recovery.
- Timing failure identity: assignment order explains stale speech for the first failure, not a missed second failure.
  While Timing is hidden, the runner can clear failure A and fail B before the next render; `HasFailed` remains true
  in the view model and equal status text also gives no change. Next local work: publish one identifiable failure with
  its reason, show terminal text before dispatch, and verify one notification per distinct current failure (even with
  equal text), no repeat when reopening unchanged state, then verify actual speech with TalkBack. No app fix in that pass.

## 2026-12-12 — Timing announcement verification

- A fixture using the built Windows app assembly and an HTTP handler returning `[]` reproduced both bugs:
  the first notification carried `contacting OpenF1` and the second (same reason) never fired. No live service was used.
- `SessionRunner` now publishes one immutable failure with the label and reason. `TimingTowerViewModel.Render` returns
  a reason once per failure after updating the visible state, and the page passes it to the guarded announcer from
  its visible render timer. A local probe verified loading and unchanged ticks are silent, while A, B, and an
  identical retry of B each return precisely the reason shown. Rerun after building Windows Release x64:
  prepend its `win-x64` output directory to `PATH` and run `dotnet run --project .superpowers/debug/timing/TimingProbe.csproj`.
  The probe is local only; it does not drive MAUI controls or play speech. Windows Release and 355 telemetry tests passed.
- The first green probe exposed a separate teardown bug: `DisposeAsync` disposes `_switchLock` before releasing it
  in `finally`, throwing `ObjectDisposedException`. The probe originally left teardown out; the
  [shutdown follow-up](#2026-12-12--replay-shutdown) adds and verifies it.
- Android Release `--no-restore` compiled managed code but failed at ReadyToRun with `NETSDK1094` under SDK 11.0.101.
  A first restore rewrote three lockfiles' implicit SDK ILLink dependency; those generated changes were reverted.
  The subagent reproduced the failure: Android x64 and arm64 runtime packs resolve, but MSBuild requests host
  `Microsoft.NETCore.App.Crossgen2.win-x64` 11.0.1 and only 11.0.0 was cached. The assets have no Crossgen2 download
  entry. Next: restore with Release properties in an isolated copy, then rerun Release without disabling ReadyToRun.
- **Ailoha visual check passed for the no-samples state.** An isolated Debug build on native Windows x64 (dark)
  and a cloned Pixel 7 emulator (Android 16, light) intercepted exactly two empty GPS results per platform. The
  actual loader and Timing page showed the settled reason on A and B, and showed B on unchanged reopen, without
  fabricated rows or a stale loading label. Screenshot inspection showed one complete line on Windows (1424×745)
  and two unclipped lines on Android (411×913). Both Debug builds had zero warnings/errors. The CLI queried empty
  trees; the Ailoha agent's HTTP tree endpoint provided the assertions, and CLI navigation/taps/screenshots worked.
- Native TalkBack speech was **not heard** (service installed but disabled on the clone); the managed probe is not
  evidence of speech. Initial empty selection and iOS compile also remain open. No production app code, fixture
  behavior, provider configuration, or original AVD settings were changed during the visual check.
- Ailoha logs, screenshots (`windows-failure-{a,b}.png`, `android-failure-{a,b}.png`), fixture and build commands
  are in the Pi workflow `a3dc19cf-a337-4bd9-add2-660e88a253b6` output (`pending-checks.task-3.md`, `task3-evidence/`).
  Owner requires [two-platform Ailoha verification](../../AGENTS.md#required-ui-verification-with-ailoha) for
  user-visible changes. The parallel [dependency refresh findings](../research/2026-12-12-dependency-refresh.md)
  track the Worker and NuGet batches separately.

## 2026-12-12 — Full Windows and Android Ailoha walkthrough

- [Walkthrough report](../research/2026-12-12-windows-android-ailoha-review.md): 14 Windows and 15 Android shell
  screens plus Standings, Pit stops and Regulations per platform. Real recorded Yas Marina data populated Timing,
  Pit wall, Strategy and Compare. Detached Ailoha screenshots and native picker evidence are indexed in the report.
- The prior fixture established failure text and deduplication but started without timing rows. The live-provider
  walkthrough exposed a separate populated→failed switch defect: last Race rows survived under a Qualifying failure
  on both platforms. Also found mixed palettes after theme changes and a distinct Android font-scale relaunch crash
  (`Duplicated Route: "weekend"`). These are open, not regressions fixed by the prior announcement work.
- Android Release baseline is no longer blocked here. Matching Release/ReadyToRun NuGet restore resolved Crossgen2
  11.0.1 for SDK 11.0.101, with no tracked lock change. A separate `--no-restore` build passed with signed APK/AAB,
  0 warnings and 0 errors. The review report has commands and proof for both Android RIDs.

## 2026-12-12 — Ailoha regression recheck

Recheck of the [walkthrough](../research/2026-12-12-windows-android-ailoha-review.md) after the [corrective pass](../superpowers/plans/2026-12-12-ailoha-regression-fixes.md). Evidence is local at `%TEMP%\f1-ui-review.PAlkJSGL\evidence\fixes`; screenshots show actual recorded OpenF1 data, not a simulator feed. App source matched both isolated Debug copies. Windows x64 (1424×745 and 784×752) and Pixel 7 Android 16/API 36 emulator (411×913, including 1.3× text).

| Scenario | Windows | Android |
| --- | --- | --- |
| Shell recreation / Facts | `windows-final-facts.png`: title, Refresh and overflow affordance visible. | `android-font-scale-pids.log`: same PID 3567 at 1.0× and 1.3×; no new process exit recorded. `android-final-facts-menu.png` and its native XML show Facts/Refresh and three overflow actions. Opened Standings and backed out; its provider answered Forbidden. |
| Populated Race → unavailable Qualifying | `windows-final-results-qualifying-unavailable.png`, `windows-final-timing-qualifying-unavailable.png`: Results gives the incomplete GPS lap reason and Timing shows no old race rows. | Same with `android-final-results-qualifying-unavailable.png` and `android-final-timing-qualifying-unavailable.png`. Weather and race control for Qualifying can still be present without replay rows. |
| Usable Race on Track | `windows-track-race-{start,later}.png`: labeled car markers moved along the Yas Marina outline. | `android-final-track-moving-{1,2}.png`: car markers changed positions on the same recorded GPS circuit. |
| Theme and form | `windows-theme-verified-{settings,results}-{dark,light}.png`: Ailoha changed the Settings picker property and revisited the same Results state in both palettes. `windows-final-report-light.png` shows the Report form in Light. | Native Settings picker; `android-final-settings-{light,dark}.png`, `android-final-report-{light,dark}.png`, and `android-final-timing-{light,dark}.png`: sampled controls and backgrounds follow the selected theme. Report's historic crash text is not a new crash. |
| Clipped text and replay labeling | `windows-final-results-{light,narrow}.png`, `windows-final-{compare,strategy}.png`: picker selections visible; Results official details fit/wrap. `windows-final-pitwall.png` shows `RECORDED REPLAY`. | `android-final-results.png` and `android-final-weekend-large.png`: Results cells and Weekend timezone wrap. `android-final-pitwall.png` shows `RECORDED REPLAY`, not Live. |

- Debug builds exited 0 with zero warnings and errors (`windows-build.log`, `android-build.log`). Telemetry: 355 passed; Visuals: 13 passed; zero failed/skipped. The local `.superpowers/debug/timing/TimingProbe.csproj` seeds one previous row, then checks three terminal attempts (including an identical retry), zero retained rows, and one visible failure reason per attempt. It passed against the final Windows app assembly; it is not a CI test. The C# LSP probe was inconclusive on most sampled paths; compiler builds supplied the compilation check.
- Remaining evidence gaps: physical Android, native speech, iOS and Release UI, initial empty selection, System theme changes, populated Jolpica-dependent screens, and the full §T.8 Weekend/Season handoff and focus restoration. Windows theme interaction used property automation, not the native dropdown gesture. At 1.3× Android still split some tight Timing/Pit wall columns at the time of this recheck (fixed in the follow-up below). Track then still said `atlas geometry from recorded GPS` while replay markers were shown (fixed in the caption follow-up below). No new deployment or provider changes in this pass.

## 2026-12-12 — Android timing table text

At 1.3× text on the 411×913 Pixel 7 emulator, the original fixed columns were too narrow for Android's scaled monospace font. Ailoha captures of the real Yas Marina Race showed `DRIVER` split after `DRIVE`, the zero missing from position `10`, and Pit wall splitting gap/interval digits onto a second line. The Android-only layouts redistribute column widths and spacing, shorten Pit wall's position/driver headings, and give the tyre badge more room. System text scaling, full timing precision, all columns and the virtualized lists are unchanged.

- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\android-table-wrap`. Compare `android-before-{pit-wall,timing}-1.3.png` with `android-final-{pit-wall,timing}-{1.0,1.3}.png`: complete headings, Timing positions 10–12, and Pit wall examples `+15.802`, `+6.269` and `+50.671` remain readable on one line. Windows `windows-final-{pit-wall,timing}.png` show the original desktop columns with populated data.
- Both final Debug builds: zero warnings/errors. The telemetry and visuals suites passed 355 and 13 tests; the layout check itself was visual, not a unit-test assertion. No physical phone, narrower viewport, or higher text setting was checked. No Track, replay logic, or provider changes in this follow-up.

## 2026-12-12 — Track replay and atlas caption

The old Windows and Android screenshots showed replay cars next to the atlas success message. The view model reported the result of fetching atlas geometry, even though the canvas independently chose the matching replay outline. The visible caption and the canvas description now come from the same replay decision; atlas fetch failures still surface separately. Replay eligibility, GPS loading, and marker rendering did not change.

- Ailoha: Windows desktop (Light) and Pixel 7 emulator (Dark, 1.3×). On each, `*-replay.png` shows `Recorded replay: Yas Marina Circuit Race` and real car markers. Selecting Melbourne through the circuit picker's `SelectedIndex` shows `Circuit atlas · no replay cars` and only the red reference point in `*-atlas.png`. Returning to Yas Marina restored the replay caption in `*-replay-return.json`. On Windows, the tree also confirmed an exact match between the visible caption and the canvas accessibility name in both modes. Native screen-reader output was not checked.
- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\track-caption`. Early Debug commands hit their time limits; the completed runs (`windows-build-direct.log`, `android-build-direct.log`) both report zero warnings/errors. Telemetry: 355 passed; existing Visuals Release assembly: 13 passed. `git diff --check` passed. No provider, deployment, or broader navigation changes.

## 2026-12-12 — Replay shutdown

The Windows-assembly probe holds a replay's first HTTP response until cancellation has been observed, queues a switch and another disposal, then releases the response. Before the fix it failed with `ObjectDisposedException` in `SemaphoreSlim.Release` from `SessionRunner.DisposeAsync`. Moving `Dispose` after `Release` would still race the queued callers. Shutdown now marks the runner closed under its existing gate, drains the replay, and releases the gate so queued calls can observe closure. The private semaphore never exposes its native wait handle and lives with its owner; the replay cancellation source is still disposed. `Start` uses a nonblocking gate attempt so activity recreation cannot restart a closing runner.

- Probe: `.superpowers/debug/timing/TimingProbe.csproj` (`CheckShutdownAsync`), against the matching built Windows app assembly. `probe-red-runtime.log` captures the exception; `probe-green-runtime.log` confirms cancellation and draining, idempotent disposal, denial of the queued switch, no restart, disposal after a settled replay, and the original Timing status assertions. No network used by the probe; it is local, not CI.
- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\replay-shutdown`. Final Windows and Android Debug builds report 0 warnings/errors; 355 telemetry and 13 visuals tests passed. LSP returned a stale buffer (reported errors beyond current EOF); source copies were byte-identical and the actual builds supplied compilation evidence. Ailoha `windows-timing.png` and `android-timing.png` show startup replay populating Timing with 22 recorded Yas Marina cars (Pixel 7 emulator at 1.3×); this is a startup smoke, not a native lifecycle teardown test. No navigation, provider, or deployment changes.

## 2026-12-12 — Results selection acceptance

Ailoha exercised the existing Results screen on native WinUI Debug x64 (Light) and the Pixel 7 clone at 1.3× (Dark). The isolated Debug copies replayed recorded OpenF1 responses extracted from the clone's cache for the actual Abu Dhabi Race, and injected only the targeted empty and 404 responses. No mock results, synthetic telemetry, or fixture code entered the repo. Fixture networking was offline (uncaptured requests were refused); the Results and replay source was byte-identical to the worktree.

| Scenario | Observed on both platforms |
| --- | --- |
| Race | 22 drivers and visible classification rows (`*-race.png`). |
| Qualifying, HTTP 200 `[]` for laps | `no lap data published for that session`; neutral empty view, no old rows or spinner (`*-empty.png`). |
| Practice 1, HTTP 404 for laps | `results not found`, not an unpublished-data explanation; no rows or spinner (`*-not-found.png`). |
| Back to Race | 22 drivers again after both failures (`*-return.json`). |
| Cold launch, season sessions HTTP 200 `[]` | Empty picker, `no sessions published for that season`, no spinner or replay action (`*-cold.png` and Ailoha trees). |

- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\t1-selection`. Android took the More → Results path; both used Ailoha picker-property automation for switching. Screenshots were inspected. `android-requests.log` confirms the HTTP statuses/bodies. Both fixture and restored normal Debug builds reported zero warnings/errors; the normal APK was reinstalled on the clone.
- New follow-up: Android's native Reload tap did not change the cold state or make another request (`android-cold-after-reload.json`, identical `android-requests-after-reload.log`). `ResultsPage`'s toolbar requires a valid picker index and initial load is only kicked off once, so the control cannot recover the empty schedule. This was separate from correctly reporting absence; the subsequent [Reload recovery fix](#2026-12-12--results-reload-recovery) handles it.
- Native TalkBack speech was not verified; the emulator had the service installed but unbound. The iOS compile remains open: no local macOS/Xcode, and the checked-in CI note records an incompatible runner/workload pairing for the previously attempted lane. No workflow, deployment, or product changes.

## 2026-12-12 — Results Reload recovery

The prior Android acceptance supplied the red case: native Reload after a cold empty timetable made no request. The toolbar required a picker selection, and reusing only the first-load path would have read the cached HTTP 200 `[]` for another six hours. Now an explicit Reload without a selection requests fresh season sessions and meetings through the existing OpenF1 gate, resilience pipeline, and cache writer. Initial load and other consumers retain their cache-first behavior. A selected session still reloads only its classification. The picker event owns loading a newly selected default session, avoiding the previous duplicate classification load.

- `PayloadCacheTests.TimetableRefresh_ReplacesCachedAbsenceAndUsesCurrentMeetingMetadata` verifies that ordinary loads reuse the cached absence, explicit reload fetches both calendar endpoints through the real composer/client/SQLite path, and the next ordinary load reuses the successful response. No fallback calls. Telemetry: 356 passed; Visuals: 13 passed; non-MAUI format checks for the two changed projects and `git diff --check` passed.
- Ailoha evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\results-reload`. Native WinUI toolbar invocation and a native touch on the Pixel 7 clone at 1.3× both changed the settled empty Results screen (`*-before.png`) into the actual Abu Dhabi Race classification with 22 recorded drivers (`*-after.png`) without reopening. The Android request log shows the original `200 []`, one new populated sessions read after Reload, and no new timetable read on a subsequent selected-session Reload. On Windows the first recovered frame was scrolled just below the column headers; scrolling to the top restored them (`windows-after-scroll-top.png`).
- Both Debug fixture builds and the restored normal builds had 0 warnings and 0 errors; the normal APK was reinstalled. No replay, route, fallback-order, cache TTL or deployment changes. Native TalkBack was open at this checkpoint and was verified below; iOS still needs a compatible host.

## 2026-12-12 — Native TalkBack acceptance

Used the existing empty-location fixture rebuilt from current sources (Android Debug, zero warnings/errors) on the isolated Pixel 7 clone, Android 16, TalkBack 16.0.0. Ailoha opened Timing for failure A, left it to trigger distinct failure B with the same reason, opened B, and reopened B unchanged. The two `/v1/location` responses were intercepted empty arrays; no telemetry rows were generated or live requests made by the fixture.

| Visit | Native TalkBack speech overlay | Android TTS / audio |
| --- | --- | --- |
| Failure A | `Timing`, then `no GPS positions for that car in the outline window` | Two synthesis requests; one completed failure-length audio playback. |
| Failure B | Same title and exact reason, once again | Two synthesis requests; one completed failure-length playback. The recorded reason matches A (0.996 audio-envelope correlation). |
| Reopen B unchanged | `Timing` only; the failure reason stays visible in the app | One synthesis request; no failure-length playback and no matching phrase in recorded audio. |

- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\talkback`, including `timing-talkback.webm` (native emulator recording with audio), `failure-{a,b}-speech.png`, `reopen-title-only.png`, `tts-assertions.log` and `aligned-audio-check.log`. Ailoha trees and screenshots show the same settled reason on all three visits. This is native speech-output evidence, not a human listening or TalkBack gesture-navigation test. The raw continuous WAV collapses timestamp gaps; use `timing-talkback-aligned.wav` for comparisons against the video and device logs.
- Restored the clone's previous disabled TalkBack setting and turned its speech overlay back off, both checked afterward. Reinstalled the normal Debug APK. No product, provider, or workflow code changed. The previous Windows Ailoha visual result still applies; iOS compile remains blocked on a compatible Xcode/workload host.

## 2026-12-12 — T.8 baseline reconciliation

The approved [Weekend and Season plan](../superpowers/plans/2026-12-06-weekend-season-navigation.md) describes the pre-December baseline. The worktree at `94e6241` plus its local changes already has first-sample readiness, immutable failure notifications and drained shutdown in `SessionRunner`; stale-row clearing in Timing; real matching GPS geometry and replay/atlas captions in Track; and cold-retry recovery in standalone Results. Reuse those behaviors, not the older plan's starting assumptions. The §T.1 status contract is implemented and verified on the local targets; iOS still needs a compatible host and is not evidence for the desktop/mobile handoff.

| Approved task | What still needs work |
| --- | --- |
| 1 — replay identity | `SessionRunner` still publishes label, generation, loaded session, failure and snapshot separately. The switch currently resets the store before incrementing generation; Timing's context reads validate only the OpenF1 key, which can repeat. The final store snapshot exists but there is no explicit ended phase or generation-scoped read. Test the first-frame transition, same-key replacement, ended snapshot, failed replacement and shutdown against one coherent read. Keep existing Results/Season readiness semantics as callers move to the new state. |
| 2 — map | Standalone matching replay already draws its own GPS outline. `CircuitMapViewModel.SelectAsync` has no selection identity guarding later outline, winners or photo completions; a failed selection leaves old credits, and photo loading clears provider art set earlier in the same selection. Test the stale-art cases separately, then add a generation-scoped contextual map without an atlas fetch. |
| 3 — Weekend handoff | `SessionRow` carries display values, not the source schedule/slot. `AppShell`/`MauiProgram` currently resolve singleton Results/Timing/Track instances. Keep root state separate from pushed instances and make disposal ownership explicit for temporary pages. Existing Archive and Standings already use native Shell pushes. No reselect or replay request on Results entry. |
| 4 — Season actions | Keep the Jolpica race identity distinct from the OpenF1 key and do not implement this ahead of the Weekend return check. |

Workspace preflight: the current branch has unstaged product and evidence changes from §T.1 and the Ailoha fixes. A clean worktree at HEAD alone is not the verified baseline. Use the existing checkout explicitly, or isolate a copy of the current tracked delta without staging or committing it. No implementation or new native check in this reconciliation.

## 2026-12-13 — PR verification

Re-ran checks before publishing `feature/jolpica-cache-and-fetch-status` against `master`: 356 Telemetry,
13 Visuals, 17 Jolpica Worker and 13 Blacktop policy tests passed. Windows and Android Release builds each
reported zero warnings and errors. The four non-MAUI CI format checks and `git diff --check` passed.
The prior [Ailoha walkthrough](#2026-12-12--ailoha-regression-recheck) and
[TalkBack evidence](#2026-12-12--native-talkback-acceptance) cover the Debug UI; Appium and iOS were not rerun.
The Timing probe and screenshots remain local, as does the generated Wrangler cache. No hosted deployment or
§T.8 implementation in this batch.

## 2026-12-13 — Jolpica staging preflight

[PR #22](https://github.com/aeleftheriadis/F1MauiApp/pull/22) is open. The checked-in Worker config is local-only:
all-zero KV ID, no hostname, no cron. The test smoke entry is for loopback only; do not deploy it. The package
lock pins Wrangler 4.173.1, but this checkout's installed copy reports 4.171.0; use `npm ci` in the deployment
workflow. There is no Worker deployment workflow yet. A staging pipeline needs a separate Worker, KV namespace,
HTTPS hostname and Cloudflare credentials kept in a GitHub environment, never in the app. Keep scheduled upstream
refresh and `JOLPICA_CACHE_ORIGIN` off; follow the [staging and recovery gates](../deploy/jolpica-cache.md).
[Jolpica's terms](https://github.com/jolpica/jolpica-f1/blob/main/TERMS.md) and
[anonymous limits](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md) still specify non-commercial
CC BY-NC-SA 4.0, 4 req/s and 500 req/hour. No Cloudflare resources, secrets or GitHub settings changed.

## 2026-12-13 — Local Worker deploy preflight

Owner requested a first deployment from local Wrangler, with GitHub Actions to follow. Local Cloudflare auth is
active. The existing `blacktop-proxy` has both required secret names and its **current** deployment uses the
checked-in KV ID. The first read incorrectly inspected the oldest deployment; Wrangler returned the entries
oldest-first. Sorting by `created_on` verified the live binding and identified rollback version
`af03a336-2024-4772-96cc-54dab1971834`. For `f1app-jolpica-cache`, deployments returned script-not-found (10007)
and the selected account had no KV namespace with that exact title.

Fresh local check: 13 Blacktop and 17 Jolpica tests passed. Wrangler dry runs packaged both Workers, with
Blacktop at its locked 4.171.0 and an isolated install of Jolpica's locked 4.173.1. Jolpica's dry run confirms
the bundle and binding shape only; the bundled config still has the all-zero local KV placeholder. First hosted
deploy needs a real namespace and `workers.dev` enabled for that Worker, with cron off and the app disconnected.
No Cloudflare writes, CI changes or deployments during this preflight.

## 2026-12-13 — Local Worker deployment

After owner approval, deployed both Workers from the local Cloudflare login and read back 100% traffic on each
new version. The 13 Blacktop and 17 Jolpica local tests and both dry runs passed before deploy.

| Worker | Active version | Hosted verification |
| --- | --- | --- |
| [Blacktop](https://blacktop-proxy.f1mauiapp.workers.dev/health) | `9bbb858c-572f-4543-ae8a-198b5f5232a4` | `/health` → 200; valid timetable route without token → 401. Matching KV and both existing secret bindings verified on the uploaded version before activation. |
| [Jolpica](https://f1app-jolpica-cache.f1mauiapp.workers.dev/v1/2026/calendar) | `b4992281-c10c-47c9-899a-e91b75d1b5d8` | Cold calendar → 404 `cache miss`; POST → 405 with `Allow: GET`; real KV and SQLite Durable Object bound. |

Blacktop was promoted with `versions upload`/`versions deploy` without applying triggers or rotating secrets.
Its prior version `af03a336-2024-4772-96cc-54dab1971834` remains the rollback target. Jolpica's new namespace
is `f1app-jolpica-cache` (look up its ID with `wrangler kv namespace list`). The real deploy config is local in
`%TEMP%/f1-jolpica-wrangler.FjyEdhCY/wrangler.toml`, using the project source and Wrangler 4.173.1 with
`workers_dev = true`, `preview_urls = false`, and `crons = []`. The tracked config retains its local placeholder.
No live upstream check, cron activation, app origin, release, or GitHub Actions changes. Next: use the two
existing deployments in the [CI design](../superpowers/specs/2026-12-13-worker-ci-deployment-design.md).

Read-only recheck: Cloudflare lists exactly one namespace named `f1app-jolpica-cache`, and the active Worker
version above still binds that namespace as `JOLPICA_CACHE`. The public calendar still returns `404 cache miss`.
No duplicate namespace was created or bound.

## 2026-12-13 — Controlled real Jolpica refresh, local only

Ran the production `scheduled`, `runGatedRefresh`, `refreshSnapshots` and Worker read handlers in Node with
isolated in-memory KV and Durable Object adapters and the real anonymous Jolpica endpoint. One run made six
paced GETs with the app user agent: calendar, both standings and rounds 23, 22 and 21. All returned 200 and
the local claim settled with no throttle deadline. The local calendar changed from 404 to 200 (23 rounds);
standings returned 25 drivers and 11 constructors together; three classifications each returned 22 rows.
All five snapshots preserved the original bodies and included attribution headers; none of their public reads
made an upstream call. Snapshot timestamps span 08:35:30–08:35:37 UTC.

At the end of the local rehearsal the hosted calendar still returned `404 cache miss`. This did not prove
Cloudflare egress or hosted recovery.

## 2026-12-13 — Real Jolpica snapshots served from Cloudflare

Confirmed the existing Worker version `b4992281-c10c-47c9-899a-e91b75d1b5d8` was active at 100% and the dedicated
remote namespace was empty. Ran the production snapshot builder locally for one real batch (six GETs, all 200,
no throttle), validated all output using the Worker read handler, and used Wrangler `kv bulk put --remote` with the
existing `JOLPICA_CACHE` binding. Verified exactly five remote keys with original fetch time plus 72 h expiry.
The hosted calendar, standings and classifications for rounds 23, 22 and 21 all returned 200, with payloads matching
the uploaded data and the original attribution headers. POST still returns 405. The calendar expires at
approximately 2026-12-16 08:39 UTC absent a later refresh. Rechecked Jolpica's first-party terms (non-commercial,
CC BY-NC-SA 4.0) and rate limits (4/s, 500/hour anonymous).

This was a one-time seed, not a hosted scheduled run. The seed did not change the code version, cron, Durable
Object state, Blacktop, app or CI.

## 2026-12-13 — Hourly Jolpica cron enabled

Owner requested activation before completing the runbook's recovery rehearsal. Updated only the local deployment
config (`%TEMP%/f1-jolpica-wrangler.FjyEdhCY/wrangler.toml`) and used `wrangler triggers deploy --name f1app-jolpica-cache`.
The preflight diff showed only `0 * * * *` added, and the post-deploy dry run found no differences at 08:42 UTC.
Version `b4992281-c10c-47c9-899a-e91b75d1b5d8` remained at 100%; the public calendar still returned 200 with its
08:39 UTC seed timestamp. App, Blacktop, CI and tracked Wrangler config unchanged. The first expected tick is
09:00 UTC, subject to up to 15 minutes propagation. A tick has not been observed; compare hosted `fetchedAt` with the
seed, and check Cloudflare Cron Events if it does not advance. To pause, set `crons = []` in the same deployment
config and redeploy triggers only. A pause does not clear a pending Durable Object claim; follow the
[recovery runbook](../deploy/jolpica-cache.md#pending-refresh-recovery).

## 2026-12-13 — Worker access policy review

Source review only. Blacktop validates `x-proxy-token` before KV reads or upstream requests on valid data routes;
`/health` is public. The app already permits an operator-supplied gateway token in platform SecureStorage.
The upstream `BLACKTOP_KEY` stays in the Worker. Jolpica's anonymous fetch handler only reads snapshots from KV;
only the scheduled handler enters the refresh gate. The client exposes a build-time HTTPS origin, not a credential.

A key compiled into a distributed MAUI binary cannot prove app identity. A manually provisioned, revocable
credential can restrict the Worker to enrolled callers without shipping a credential. It authenticates possession,
not the app binary. Public anti-abuse limits can protect service capacity but do not deny anonymous access.
Cloudflare's [Worker rate-limiting binding](https://developers.cloudflare.com/workers/runtime-apis/bindings/rate-limit/)
is per location, not a hard global budget. Resolve private enrollment versus public use before modifying either
Worker or the app; do not reuse the upstream provider key or a Cloudflare deploy token for client authentication.

## 2026-12-13 — App identity is required

The owner clarified that both Workers must require proof of **app** identity, not just possession of an enrolled key.
This supersedes the earlier key-only private-alpha proposal. Neither deployment currently enforces app attestation.

- [Play Integrity verdicts](https://developer.android.com/google/play/integrity/verdicts) distinguish app/package and
  signing certificate recognition from Play entitlement. A Play testing track is the first rollout candidate if
  Play distribution is acceptable; validate the real signed alpha before relying on its verdicts.
- If Android must remain sideloaded, investigate hardware-backed [Android Key Attestation](https://developer.android.com/privacy-and-security/security-key-attestation)
  on supported physical devices. The [application ID field](https://source.android.com/docs/security/features/keystore/attestation#attestationapplicationid-schema)
  carries package and signer identity as reported by Android; the server must verify that evidence with trusted boot
  state, device support, certificate trust and revocation, then bind requests to proof of possession of the attested key.
- [Apple App Attest](https://developer.apple.com/documentation/devicecheck/validating-apps-that-connect-to-your-server)
  supports server-verified app identity and signed assertions on supported devices. Windows
  [Device Health Attestation](https://learn.microsoft.com/en-us/windows/security/operating-system-security/system-security/protect-high-value-assets-by-controlling-the-health-of-windows-10-based-devices)
  validates device and measured boot, not the identity of the calling MAUI app. No suitable Windows app-level proof
  is verified for the current desktop distribution.

Require verified, fresh, replay-resistant request evidence or an equivalent sender-bound session, deny by default, and
close alternate HTTP routes before declaring enforcement. Attestation is not a guarantee against automation of a genuine
app; retain abuse controls. The owner chose Google Play for future attestation and explicitly kept current HTTP access
while the design is prepared. The [access design](../superpowers/specs/2026-12-13-worker-access-design.md) separates an
interim Jolpica credential in SecureStorage from the eventual attestation gate. No code, secrets, Worker configuration,
or deployment changed in this review.

## 2026-12-13 — Jolpica private alpha access local implementation

Implemented the approved [private-alpha plan](../superpowers/plans/2026-12-13-jolpica-private-alpha-access.md)
inline in the existing feature checkout, as requested. The Worker checks a bearer key against the SHA-256 digest
allowlist before KV; absent/invalid config denies access. The app stores the operator-issued key in platform
SecureStorage, binds it to the build's HTTPS origin and resets to direct/local data when no Worker snapshot is usable.
The scheduled refresh, Blacktop, live Worker configuration, CI and release settings were not changed.

- RED: three Worker auth checks and two .NET transport regressions failed against the pre-change code. GREEN:
  20/20 Worker tests and 360/360 telemetry tests passed. Telemetry and its tests passed format verification.
- Isolated local Wrangler scheduled smoke: authorized calendar 404 → 200; no-key requests 401 before and after the
  scheduled fill. The fixture fetched no real upstream data. Builds of the Windows Debug and Android Debug test apps
  succeeded with 0 warnings and 0 errors. The C# design-time LSP misresolved debug Ailoha and the new type; the actual
  platform builds and running screens are the verification evidence.
- Windows desktop Ailoha: visited Settings, saved and cleared a dummy key. Inspected `windows-saved.png` and
  `windows-cleared.png` in `%TEMP%/f1-alpha-ui.hC9Wf0rf`. The field was blank after saving; status updated on both actions.
- Android emulator `emulator-5554` Ailoha: same Settings flow with a dummy key. Inspected `android-saved.png` and
  `android-cleared.png` in the same folder. The three controls and status fit without clipping.
- No production credentials were provisioned or used. The device UI runs exercised SecureStorage enrollment, not an
  end-to-end authorized HTTPS snapshot. Authorization/fallback was verified at the isolated Worker and transport layers;
  a private HTTPS candidate and hosted cutover remain open at this checkpoint. No peer agent was dispatched; review was inline.

## 2026-12-13 — Private-alpha HTTPS enrollment rehearsal

With owner approval for staging only, tested `f1app-jolpica-auth-check-3a11e2` on Cloudflare. It used a separate
KV (`e9d0f544004043a5ae547d1ee9b94573`) and Durable Object, `preview_urls = false`, and no cron or custom routes.
Its fixture entry cannot reach upstream. Seeded recorded real calendar, standings and round 23 classification from
read-only GETs to the existing public cache; kept the original response JSON, timestamps, license and 72 h expiry.
Rechecked the provider's noncommercial CC BY-NC-SA 4.0 terms and anonymous limits (4/s, 500/hour).

- Over HTTPS, both staged keys could read; the populated routes matched recorded snapshots and had source and license
  links. Anonymous returned 401; authorized unseeded round 22 returned 404. Wrangler's secret list confirmed
  `JOLPICA_ALPHA_KEY_DIGESTS` was `secret_text`. After removing one digest, that key returned 401 while the other still
  returned 200. No production key was issued or used.
- Windows desktop and Android emulator `emulator-5560`: Debug builds bound to the staging origin succeeded with zero
  warnings and errors. Ailoha inspected Settings and Standings: the accepted key loaded 25 drivers and 11 teams;
  absent, revoked and cleared keys all used the direct path, which displayed `standings unavailable: Forbidden`.
  A separate direct HTTP request with the app's user agent also returned 403. This proves fallback is attempted,
  not that the provider is available. The first emulator rejected installation for lack of space; the second had
  sufficient space and passed without clearing the first device's data.
- Inspected `windows-{no-key,authorized,revoked,cleared}.png` and `android-{no-key,authorized,revoked,cleared}.png`
  under `%TEMP%/f1-jolpica-https.pMGcSI8V`. No bearer values in screenshots. Calendar and classification were checked
  at the HTTP layer only; the staging device run did not cover their screens, stale-age/TalkBack, or Release builds.
- Cleared fixture enrollment on both devices, uploaded an empty allowlist (`e22e330d-c61e-4783-80c7-a62b28be3cd5`),
  and confirmed 503 with either former key or none. Disabled the staging route; its base and all three tested version
  URLs returned 404. Kept the isolated resources; seeded KV entries expire automatically. No live Worker, cron, CI,
  or release configuration changed.
- Read-only live checks: Blacktop health was 200; Jolpica calendar was 200, but at 09:53 UTC still carried the 08:39 UTC
  manual seed timestamp. That is not evidence that cron filled the cache. Investigate Cron Events and direct 403 before
  requesting production cutover. App identity remains out of scope for the API-key rehearsal.

## 2026-12-13 — PR readiness for private-alpha access

[PR #22](https://github.com/aeleftheriadis/F1MauiApp/pull/22) already targets `master`. Its eight successful checks
cover remote head `73e2cfc`, not the uncommitted enrollment change. Fresh local checks: 20 Worker tests and 360
telemetry tests passed; `git diff --check` was clean. Update the existing PR with a scoped commit if authorized;
exclude the local Blacktop observability config, live-probe lock churn and scratch directories. The Worker CI design
is a separate proposal. No commit, push or PR edit was made in this readiness check.

A merge into `master` triggers `release-alpha.yml`, but the repository has no `JOLPICA_CACHE_ORIGIN` variable and
there is no checked-in Worker deploy workflow. Keep the public builds direct-only and wait for CI on the updated
commit before merging. Treat hosted cutover as a separate approval, blocked on the direct 403 and hosted cron evidence.

## 2026-12-13 — Live Jolpica Wrangler config verified without deployment

Created `tools/jolpica-cache/wrangler.live.toml` from the last live config. Wrangler reported
`b4992281-c10c-47c9-899a-e91b75d1b5d8` still active at 100%; the active version's `JOLPICA_CACHE` and `JOLPICA_REFRESH`
bindings and compatibility date match. Wrangler 4.171.0 ran the bundle dry run with a disposable digest-only secrets
file. `triggers deploy --dry-run --show-diff` reported no differences; no cron, hostname or preview changes were made.
The [runbook](../deploy/jolpica-cache.md#private-alpha-access) now has copyable PowerShell issuance, dry-run, deploy,
verification and enrollment steps. The issuance snippet ran on PowerShell 5.1 and wrote only the digest JSON; the
raw test key did not leave that process. No production key, Cloudflare deploy, CI edit, release, commit, or push
was performed during that check. The owner subsequently reported deploying the protected Worker. That report
supersedes the pre-deploy status, but is not evidence of live 401/200 behavior or a scheduled cache fill.

**Post-deploy report:** The owner got `200` with no key, a wrong key, and the valid key on the calendar. Treat the
route as public until verified. The working-tree `src/worker.js` re-exports `src/index.js`, whose guard returns
`401` for missing or unrecognized keys and `503` for missing or invalid configuration before KV. The guard is
still uncommitted locally; deploying a clean checkout or only setting the secret does not deploy this code.
Compare the Cloudflare active version and traffic share with the version printed by the owner's deploy. The previous
anonymous version was `b4992281-c10c-47c9-899a-e91b75d1b5d8`. If a different version is active, inspect its deployed
bundle for `JOLPICA_ALPHA_KEY_DIGESTS` and check for caching if the bundle has the guard.

**Cloudflare deployment check:** Read-only Wrangler `deployments status` and `versions list` against
`tools/jolpica-cache/wrangler.live.toml` found only `b4992281-c10c-47c9-899a-e91b75d1b5d8`, serving 100% in
live deployment `85b46e7a-6b87-426a-9638-6973bbbce26d`. No newer version exists on this Worker to promote.
This accounts for anonymous `200` on the live target; it does not establish where the owner's command deployed.
No Cloudflare changes were made. To replace it, identify the intended newer version or deploy the guarded bundle
with the operator's intended digest allowlist; do not reuse the disposable dry-run digest.

The owner identified `f1app-jolpica-auth-check-3a11e2` as the newer deployment. Read-only Wrangler checks confirmed
its active version is still `e22e330d-c61e-4783-80c7-a62b28be3cd5`, the HTTPS rehearsal teardown version, with
separate staging KV and Durable Object bindings. Trigger comparison matched its disabled hostname, disabled previews,
and empty cron list. The equivalent check on `f1app-jolpica-cache` matched its live hostname and hourly cron.
The dashboard's `production` label refers to the staging Worker's default environment, not the live Jolpica service.
No Cloudflare changes were made. Consolidation needs the owner's choice of which Worker to keep; recommend deploying
the protected production bundle to the canonical hostname with a real allowlist before removing the staging Worker.

**Protected deploy blocked:** The owner chose the live hostname and supplied a digest-only file. The file shape and
bundle guard passed preflight, and the trigger diff was empty. Cloudflare rejected the version upload with `10041`
(`KV namespace not found`) for `d3ebaebfab774f918185a72b6cbda036`. The same account's namespace listing no longer
includes that ID; the only Jolpica-named namespace listed was the staging fixture namespace. Deployment status was
unchanged (`b4992281-c10c-47c9-899a-e91b75d1b5d8` at 100%), and an anonymous calendar GET still returned `200`.
The existing response does not prove that the old namespace can be rebound. No replacement namespace was created,
no staging data was promoted, and no Worker was removed during the failed attempt.

**Protected deploy completed after approval:** Created the dedicated `f1app-jolpica-cache` KV namespace
`eef150f806434773a47cc53fe93fb824`, updated the live config, and deployed the guarded bundle and owner-provided
allowlist. Cloudflare reports `3fe7877e-81cf-49b0-8c0e-7ad7fc03ceff` at 100% with the new KV binding, original
Durable Object namespace and secret binding. The post-deploy trigger diff was empty. Live calendar GETs with
no key and an unrecognized 43-character key both returned `401` with `WWW-Authenticate: Bearer`. The replacement
namespace listed zero keys. The raw key was not used by the agent; the owner still needs to verify it. Scheduled
fill and valid-key `200` are open. The old version is inactive in history; the disabled rehearsal Worker is intact.

The owner then reported `404` using the enrollment key on the calendar route. The guard precedes the snapshot lookup,
so this result is consistent with accepted authorization and a cache miss. The replacement production KV still listed
zero keys at 10:56 UTC, before the next hourly tick at 11:00 UTC. No manual refresh or staging removal was performed.

## 2026-12-13 — Jolpica Worker CI runtime compatibility

PR #22 [CI run 49101946436](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49101946436) failed four
Worker tests with `Uint8Array.toHex is not a function` on Node 24.22.3. The pre-push suite ran on Node 26.15.0,
so the result was accurate for that runtime but missed CI compatibility. Reproduced all four failures locally on
Node 24.24.0, then replaced `.toHex()` with portable lowercase, zero-padded hex encoding of the same SHA-256
bytes. All 20 Worker tests passed on the exact CI version (24.22.3) and on 26.15.0. No workflow change or live redeploy.
GitHub reran the Worker suite successfully at `1ef071d`; PR #22 merged as `3463ad8`.

## 2026-12-13 — Worker CI branch and baseline

Created `feature/worker-ci-deploy` from merged `master` in the current checkout at the owner's request, leaving
unrelated local Blacktop config, lockfile, and scratch changes untouched. On Node 24.22.3, the Jolpica npm suite
passed 20/20. Blacktop's npm script `node --test test/` failed with `MODULE_NOT_FOUND` before running assertions;
`node --test tools/blacktop-proxy/test/policy.test.js` passed all 13. The existing suite is viable without a bump.
Wrangler's `versions upload` help confirms `--dry-run`, `--keep-vars`, and additive secrets behavior. The revised
[design](../superpowers/specs/2026-12-13-worker-ci-deployment-design.md) uses upload, binding inspection and version
promotion to preserve triggers. No workflow, runtime config, app, or hosted resource was changed in this step.

**Implementation:** Blacktop's npm script now discovers 13 tests on Node 24.22.3; its standalone PR workflow avoids
reformatting the unchanged `ci.yml`. Jolpica's 20 tests and 17 deployment fixtures pass on that runtime. Actionlint
1.7.12 passed on all three workflow files. Clean scratch installs resolved Wrangler 4.171.0 (Blacktop) and 4.173.1
(Jolpica); both `versions upload --dry-run` calls passed against the checked-in production configs. The deploy adapter
checks runtime binding names/types and production KV/DO identity before promotion. The owner reported adding two
runtime secrets to GitHub; none of the workflows reference them. Provider keys remain outside the app. No hosted
dispatch, GitHub environment or secret change, release, commit, or push was performed in that implementation step.

## 2026-12-13 — Android settings after reinstall

The checked-in Android manifest sets `allowBackup="true"` without custom backup rules. Ordinary MAUI preferences
(such as the Blacktop gateway URL and app toggles) may return if [Android Auto Backup](https://developer.android.com/guide/topics/data/autobackup)
restores an eligible backup. The Blacktop token and Jolpica enrollment key use [MAUI SecureStorage](https://learn.microsoft.com/dotnet/maui/platform-integration/storage/secure-storage?view=net-maui-10.0);
restored encrypted values cannot be relied on after uninstall, so keep the original credentials available for
re-entry. An in-place update with the same package ID and signing key avoids uninstalling. This is based on the
source and platform docs, not an uninstall test on the user's device.

## 2026-12-13 — Jolpica production refresh and observability

After the owner corrected the Cloudflare allowlist, the canonical Worker returned anonymous `401` and enrolled
`404 cache miss`; the new production KV still held no current-season keys. The 16:00 UTC cron tail reported a
successful invocation and three upstream fetch failures from the refresh handler. Direct Jolpica from this
machine returned `200` and passed the calendar validator. The upstream exception types were not captured; the
stored-logs API returned `403` with the available Wrangler session. Step 2 still requires an enrolled `200` with a
fresh scheduled `fetchedAt`.

The owner enabled Workers Logs in the dashboard. Read-only script settings confirmed persisted invocation logs
at 100% and tracing disabled. `tools/jolpica-cache/wrangler.live.toml` now captures those log settings. On Node
24.22.3, the lockfile's Wrangler 4.173.1 parsed the configuration and the CI version-upload dry run passed. An
upload payload check showed that observability is absent from version metadata; the same Wrangler's `versions
 deploy` syncs `config.observability` separately as non-versioned settings. No live promotion from this change.
The owner requested GitHub Actions for private packages, not local builds. `F1MauiApp` is public, so its workflow
logs and artifact metadata are not private. The separate workflow uploads only `age` ciphertext and never publishes
an alpha release. Its preflight receives one dedicated environment secret and exports a separate encrypted file;
neither publish job receives the key. Node 24.22.3 tests, actionlint 1.7.12 and an age 1.4.0 fixture round trip passed
locally. No real app package or enrollment-key artifact was built or uploaded.

At 17:33 UTC, the live calendar rejected anonymous access with `401`; enrolled calendar and standings both returned
`404 cache miss`. The key reached the authorized read path; no fresh scheduled data can be verified. The GitHub
repository's environment list had no `private-alpha` entry, and its repository variables had no age recipient.
Steps 2–5 remain open in order. No live deploy, manual refresh, GitHub workflow dispatch, or device change.

**Sequencing correction, 17:44 UTC:** [PR #24](https://github.com/aeleftheriadis/F1MauiApp/pull/24) was opened
before operational acceptance. Closed it when the owner clarified the PR belongs after Steps 2–5. The feature
branch remains at `6b50f90`. The 17:42 UTC preflight still failed on enrolled calendar HTTP 404. The read-only
log tail `C:/Users/eleft/AppData/Local/Temp/f1app-jolpica-cron-3QSxMR/tail.txt` connected at 17:43:58 UTC and is
bounded to 18:05 UTC; it records only fixed labels and known fetch exception names, not raw logs. GitHub's
[workflow dispatch documentation](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows#workflow_dispatch)
requires the workflow on the default branch. The revised plan uses a separate restricted acceptance branch to
validate packages before the PR, without widening the final workflow's `master` restriction.

**Root cause confirmed at 18:00 UTC:** The hosted cron logged three upstream `TypeError`s and the enrolled calendar
stayed at `404`. The same three requests made directly from the workstation returned provider HTTP `200` and passed
snapshot validation. The active Worker `e2fc6068-7244-4359-a447-1e7a0fed73ed` has compatibility date `2026-12-06`
and no compatibility flags. On Wrangler 4.173.1's Workerd 1.20261208.1 with that date, `redirect: 'error'` throws
`Invalid redirect value` before the loopback origin sees a request. This corrects the earlier diagnosis: the
warning was in the fetch call, but did not prove the Cloudflare Worker had contacted Jolpica. The local fix uses
`redirect: 'manual'`; the existing non-2xx check still rejects redirects and never follows their destination.
The regression failed before the fix; all 56 Node 24 tests and the pinned Wrangler upload dry run passed afterward.
Under Workerd the fixed production refresh function stored a fixture calendar from HTTP 200 and discarded a
fixture HTTP 302 without following it. No provider, timeout, throttle, cron, auth, or storage shape change.
**Approved rollout:** promoted `c1b9f2ab-14f3-4ba5-ab26-67ca81389b44` at 18:10:13 UTC on 2026-12-13.
The candidate and prior version had identical auth/KV/Durable Object binding metadata and compatibility settings.
The trigger/route dry run found no changes before or after promotion, and the post-rollout probe returned anonymous
`401` and enrolled `404`, before the next hourly tick. The bounded read-only verification report is
`C:/Users/eleft/AppData/Local/Temp/f1app-jolpica-fill-e3NSMS/verify.txt`; checks start at 19:01:35 UTC and require
an enrolled `200` with `fetchedAt` at or after 19:00 UTC. No manual seeding, hosted app builds, or device change.

**19:00 UTC did not fill production:** Cloudflare lists the 19:00:51 invocation as successful with the fixed version
still at 100%. Probes at 19:01:35, 19:02:35, and 19:03:36 returned anonymous `401` and enrolled `404`, and the prefix
listing still contained zero current-season KV entries. Stored Workers Logs returned `403` again. The redirect fix
removed a reproduced error but did not prove end-to-end availability. Added red-to-green diagnostics locally for
upstream non-2xx, unreadable bodies, and invalid calendar payload without logging provider data, auth, or headers.
57 Node 24 tests and the pinned Wrangler upload dry run passed. With approval, promoted diagnostic-only version
`edc793f9-9853-4625-a920-041fe88ecfa8` at 19:39:28 UTC. Bindings, compatibility date, route, and cron matched;
anonymous still returned `401`. The sanitized tail and bounded preflight connected at 19:40:13 UTC for the
20:00 tick: `C:/Users/eleft/AppData/Local/Temp/f1app-jolpica-cron-wgbSFY/tail.txt`. No manual refresh or device change.

**20:00 UTC diagnosed:** the invocation completed, but the live refresh logged upstream `429`. All three
post-tick probes and the 20:34 UTC recheck returned anonymous `401` and enrolled `404`. The single anonymous
workstation comparison at 20:36 UTC returned `200` and passed the production calendar validator. These were
not simultaneous; the evidence establishes throttling of the hosted refresh, not its egress IP or whether the
limit was shared. [Jolpica documents](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md) anonymous
limits of 4/s and 500/hour, potentially shared by IP, and requires honoring `Retry-After`. The Worker already
stops the batch and persists its cooldown on `429`. Leave that protection in place and do not manually refresh.
The next bounded, read-only capture includes the cooldown deadline if logged:
`C:/Users/eleft/AppData/Local/Temp/f1app-jolpica-cron-ppp3Ew/tail.txt` (21:00 UTC tick, 21:05 UTC deadline).
If throttling persists, request upstream guidance on supported anonymous hosted access rather than routing
around it. No build, PR, configuration, or device change in this check.

**2026-12-14, 05:48 UTC:** the 21:00 capture contains only its connection record; it cannot establish that run's
upstream outcome. Cloudflare Analytics shows each hourly invocation from 18:00 to 05:00 marked successful;
production KV still had zero `2026/` keys, and a fresh probe returned anonymous `401` and enrolled `404`.
The 06:00 UTC read-only capture connected at 05:50:16 UTC:
`C:/Users/eleft/AppData/Local/Temp/f1app-jolpica-cron-V0woNZ/tail.txt`. No Worker or GitHub mutation.
Jolpica's [support channel](https://github.com/jolpica/jolpica-f1/discussions) can clarify supported anonymous
hosted use. Its [dump API](https://github.com/jolpica/jolpica-f1/blob/main/docs/endpoints/data/dumps.md) requires
authorization for latest dumps; delayed dumps cannot prove this plan's live scheduled-fill gate.

**2026-12-14, 06:00 UTC:** Cloudflare reported a successful scheduled invocation at 06:00:52 UTC; the
refresh logged upstream `429` and a computed cooldown deadline of `06:01:52.589Z`. All three public
HTTPS checks (06:01:35–06:03:35 UTC) returned anonymous `401` and enrolled `404`. The cooldown timestamp
is the Worker's calculation, not a capture of the raw `Retry-After` header. Two separate hosted ticks
are now confirmed throttled (20:00 and 06:00 UTC). This does not establish a shared-IP cause or prove
that all intervening ticks got `429`. Escalate to Jolpica for supported anonymous hosted access before
changing refresh architecture; do not seed the cache, increase retries, or weaken the build preflight.

**2026-12-14, 07:28 UTC:** the owner pointed to [Jolpica discussion #412](https://github.com/jolpica/jolpica-f1/discussions/412)
and suggested a sparser cron. The maintainer confirmed the shared-address explanation for that other client and
recommended an external IP of its own. They did not confirm the throttling layer. For clients they recommend
pacing, honoring `Retry-After`, and backoff with jitter if no header is present. Our enrolled check still returned
`404`. Proposed one schedule-only trial: `17 2,8,14,20 * * *` UTC (every six hours, at most 24 rather than 144
upstream attempts/day; unchanged per-run cap and cooldown). It reduces our traffic, but does not isolate a shared
quota. Keep the 90-minute build freshness gate and run acceptance shortly after a successful tick. No discussion
was posted.

**2026-12-14, 07:35 UTC:** with owner approval, Wrangler changed only the live cron to `17 2,8,14,20 * * *` UTC.
The before/after diff confirmed no routes, custom domains, or preview changes and version
`edc793f9-9853-4625-a920-041fe88ecfa8` remained at 100%; the anonymous probe returned `401`.
The read-only watcher was queued for the first 08:17 UTC tick, with a 08:22 UTC deadline:
`C:/Users/eleft/AppData/Local/Temp/f1app-jolpica-cron-qNfdvy/tail.txt`. No code promotion, KV mutation, manual
refresh, public post, or build. This schedule change does not complete Step 2.

**2026-12-14, 08:17 UTC:** the first six-hour schedule invocation completed at 08:17:34 UTC, but the refresh
logged upstream `429` and a computed cooldown deadline of `08:18:34.537Z`. All three post-run probes returned
anonymous `401` and enrolled `404`, as did a fresh check at 09:16 UTC. The schedule reduction did not resolve
throttling on this run. Stop treating further cron tuning as a fix: the [maintainer's recommendation in #412](https://github.com/jolpica/jolpica-f1/discussions/412)
is to fetch from an external IP of one's own. A scheduled collector on an approved operator-controlled host
would change the writer, not the private Worker read path or GitHub Actions build. This needs an explicit plan
change and host decision. No collector, manual seed, retry, build, or production mutation in this check.
The owner requested a no-cost host. See [the hosting comparison](../research/2026-12-14-jolpica-free-refresh-host.md)
for OCI Always Free (usually card verification) and an existing always-on host (no new account or card).

**2026-12-14, 12:29 UTC:** the owner selected Google Cloud Free Tier for the scheduled Jolpica collector only.
The canonical preflight again verified anonymous `401` but stopped on enrolled calendar `404`. No `gcloud` was
found on PATH or in the standard install locations checked; no local GCP CLI configuration was found. The Google
Cloud project and billing eligibility are not verified. No cloud resource, credential, app build, device or PR change.

**2026-12-14, 16:55 UTC:** the owner asked to try Oracle Cloud Always Free instead. Oracle's current documentation
confirms `VM.Standard.E2.1.Micro` with one public IP and a home-region boot-volume allowance; the account and
capacity are not verified. The read-only Worker preflight again returned anonymous `401`, enrolled `404`.
The [OCI setup notes](../research/2026-12-14-jolpica-free-refresh-host.md#oracle-cloud-setup-for-the-reachability-test)
record the console steps and anonymous reachability gate. No resource created, credential installed, or build started.

**2026-12-14, 17:39 UTC:** the owner reported they are not eligible for the free cloud offers discussed. The
canonical preflight still verified anonymous `401` and failed on enrolled `404`. A single anonymous GET from
this Windows workstation returned Jolpica `200` and passed `calendarRounds`. This verifies reachability from
one candidate host only, not uptime or a scheduled fill. No scheduler, credential, production write, or build
change. Await host approval before rehearsing a scheduled staging writer.

**2026-12-14, 17:46 UTC:** the owner approved the hosted reachability probe only. Published exact-branch push
workflow `jolpica-egress-probe.yml` at `53f7052` on `probe/jolpica-actions-egress-2026-12-14`. Actionlint 1.7.12
and six local fixture checks passed. [GitHub run 49351805657](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49351805657)
completed on the first attempt; logs show Jolpica `200` and calendar validation passed; the artifacts API showed
zero uploads. No configured secrets, retries, or KV writes. Remote `master` and private-alpha branch stayed at
`1eae742` and `6b50f90`. The 17:45 UTC production preflight still returned anonymous `401`, enrolled `404`,
so Step 2 remains open. No cron, app build, device or PR change.

**2026-12-14, 18:03 UTC:** owner selected Actions for the collector. The canonical preflight still returned
anonymous `401`, enrolled `404`. Cloudflare's public API token documentation describes scope by account or zone;
the KV namespace in the REST URL is not credential isolation. Proposed an [isolated staging intake](../superpowers/specs/2026-12-14-jolpica-actions-staging-design.md)
so the rehearsal uses no Cloudflare account token. No credential, schedule, deployment, build or enrollment changed.

**2026-12-14, 18:11 UTC:** the owner selected replacing the writer with GitHub Actions while keeping the deployed
read Worker unchanged. The live preflight was still anonymous `401`, enrolled `404`. The [cutover design](../superpowers/specs/2026-12-14-jolpica-actions-production-writer-design.md)
proposes a separate, constrained writer Worker instead of granting Actions account-wide KV write access. No
hosted staging, production mutation, secret configuration, workflow push, build or enrollment followed this decision.

**2026-12-14, 18:24 UTC — external writer local proof:** implemented the Node collector and the separately
configured authenticated writer with a persistent claim, validated batch, and `Retry-After` settlement. A red test
showed a failed KV batch could incorrectly advance calendar freshness; writing the calendar last fixed it.
KV is not transactional: a partial batch can leave individual keys updated, so the claim remains locked after an
ambiguous write. The pending-claim recovery procedure must be reviewed before production. Node 24.22.3: 35 tests
passed (29 Jolpica writer/reader, six private-alpha preflight). Workerd loopback with local KV and SQLite-backed DO
verified cold `404`, wrong writer key `401`, anonymous read `401`, enrolled calendar and standings `200`, and
no second upstream request after `429`. Disposable smoke script: `C:/Users/eleft/AppData/Local/Temp/f1-jolpica-wrangler.FjyEdhCY/external-writer-loopback.mjs`.
Wrangler 4.173.1 dry-run bundled only the local writer configuration and placeholder KV binding.

Canonical HTTPS remained anonymous `401`, enrolled calendar `404` at 18:24 UTC; Steps 2–5 remain open.
[GitHub Actions terms](https://docs.github.com/en/site-policy/github-terms/github-terms-for-additional-products-and-features#actions)
say Actions use is for development and testing. The earlier hosted reachability result does not clear a recurring
production-data refresh; obtain confirmation before scheduling one. No real writer secret, workflow, hosted
rehearsal, build or production mutation was made.

**2026-12-14, 18:35 UTC — approved hosted staging rehearsal passed:** [run 49361478765](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49361478765)
ran once from `e7c6771`, passed 29 Node tests, and published to a new staging KV with a distinct reader and writer.
The first workstation read at 18:33:33 UTC still returned enrolled `404`, even though the staging KV list had
calendar, standings and three classification keys. At 18:34:10 UTC the read-only recheck verified anonymous `401`,
enrolled calendar and standings `200` with `fetchedAt` `2026-12-14T18:33:00.098Z`, and a wrong-key write returning `401`
with both snapshots unchanged. [Cloudflare documents](https://developers.cloudflare.com/kv/concepts/how-kv-works/#consistency)
that negative KV lookups cache and can delay cross-location visibility for 60 seconds or more. Check read propagation
before considering a publication failed; do not retry an upstream refresh solely for an initial miss.

No artifacts. Disabled staging workers.dev (HTTPS `404`), disabled the temporary workflow, and removed its only
GitHub environment secret. Production versions/triggers matched before and after; `master` and the private-alpha
feature branch did not move. Canonical HTTPS at 18:35:17 UTC returned anonymous `401` and enrolled calendar `404`.
No APK, ZIP, enrollment or PR; Steps 2–5 remain open. [Actions terms review](../research/2026-12-14-jolpica-free-refresh-host.md#github-actions-proposal)
does not clear a production schedule.

**2026-12-17, 16:34 UTC — production now has a snapshot:** the read-only cron diff confirmed the existing
six-hour Cloudflare schedule (`17 2,8,14,20 * * *`) still matches production. The canonical Worker returned
anonymous `401` and enrolled `200` for both calendar and standings. `fetchedAt` was `14:17:34.521Z` for the
calendar and `14:17:42.926Z` for standings, consistent with the `14:17` tick. The calendar was 137 minutes old,
so the 90-minute alpha preflight still failed; this is no longer a cache-miss diagnosis. The next verification
window starts after the `20:17 UTC` tick and KV visibility. Owner prefers six-hour or less frequent refresh;
retain six hours for now, with one writer. No production Actions schedule, deploy, secret or build change.

**2026-12-17, 16:48 UTC — Actions cutover preparation:** owner reaffirmed Actions as the production scheduler.
Added a master-only six-hour workflow held off by a repository variable and a separate writer Wrangler config.
Actionlint 1.7.12, 35 Node 24 tests and Wrangler 4.173.1 dry-run passed; no production trigger delta. The
GitHub environment and enable variable are absent. The canonical preflight still yielded `401`/`200` with a
stale calendar, not a fresh fill by Actions. See the [cutover and rollback gates](../superpowers/plans/2026-12-17-jolpica-actions-cutover.md).
The owner approved a disabled PR only. Opened [PR #25](https://github.com/aeleftheriadis/F1MauiApp/pull/25) to `master`
from an isolated checkout (`110c1ac`): 29/29 cache tests, actionlint and Wrangler writer dry-run passed against the
exact PR files. At 18:09 UTC the live preflight again returned `401`/`200`, but the calendar was 232 minutes old
(90-minute limit). No live trigger, secret, deployment, or private-alpha change.

**2026-12-17, 18:52 UTC — activation request:** PR #25 remained open and its checks succeeded. The enable flag was
unset or off and the dedicated environment was absent. Wrangler's live-trigger dry run reported no changes.
The canonical calendar still returned anonymous `401` and enrolled `200`, but the snapshot was 274 minutes old
(90-minute limit). The [current GitHub Actions terms](https://docs.github.com/en/site-policy/github-terms/github-terms-for-additional-products-and-features#actions)
still restrict use to developing and testing applications; no GitHub clarification for recurring live cache writes
was available. Activation remained blocked under the cutover plan. No production settings or builds changed.

**2026-12-17, 18:56–19:00 UTC — approved cutover started:** owner reported GitHub's confirmation. PR #25 merged at
`7ce1c96` with the flag still off. The separate writer bound only the canonical KV and a separate DO. The GitHub
secret is in the exact-`master` `jolpica-refresh` environment; only its digest is held by the writer. Immediately
following deploy the writer briefly answered `404` and then `503`; read-only rechecks at 18:59:27 returned `401`
for anonymous and wrong-key POST. No authenticated claim was made. Cloudflare Analytics recorded the final
14:17 tick successful; KV calendar, standings and all three classifications were published in batch order by
14:17:50. Stored logs were `403`, but the complete final batch and completed invocation show no throttled
or in-flight batch. The trigger-only diff removed just `17 2,8,14,20 * * *` at `19:00:21.531 UTC`; readback matched
and the reader stayed at `edc793f9-9853-4625-a920-041fe88ecfa8` (100%). Canonical anonymous still `401`.
Raw trigger receipts (no secrets): `C:/Users/eleft/AppData/Local/Temp/f1-jolpica-prod-cutover.d1MLQasL`.
A one-shot guard passed its non-mutating check and started at 19:02 UTC (PID `16980`). It waits until
`19:16:21.531 UTC`, rechecks both trigger sets, reader version, workflow and credential scope, then creates the enable
flag if still absent. Its outcome is in `activation.txt` in the same folder. If the flag already exists, the guard
stops without changing it. The intended first Actions tick is `20:17 UTC`; no private build started.

**2026-12-18, 05:48 UTC — scheduled publication confirmed:** the activation receipt records enablement at
`2026-12-17T19:16:34.597Z`; GitHub readback confirms the flag is true. [Run 50185143173](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50185143173)
was the only scheduled run listed at the check. It ran at `23:39 UTC`, logged `published`, and uploaded zero
artifacts. The calendar and standings both returned anonymous `401` and enrolled `200` with the same `fetchedAt`
(`2026-12-17T23:39:46.099Z`), inside the collector step's `23:39:45`–`23:39:54 UTC` interval. The canonical reader
is still on `edc793f9-9853-4625-a920-041fe88ecfa8` and the empty trigger config matches live. One successful run does
not establish schedule regularity. At the probe the batch was 368 minutes old; the unmodified private-alpha
preflight failed. `PRIVATE_ALPHA_AGE_RECIPIENT` and the `private-alpha` environment were absent. No private build,
credential setup or device change in that check.

**2026-12-18, 05:56 UTC — Step 2 accepted; Step 3 queued:** owner accepted the overnight publication and waived
another manual probe. Hosted freshness, encryption, and admission checks are unchanged. Prepared isolated commit
`e12c87811b415bacaf87bcacf867c99807aa6c83` (only the workflow trigger, exact-ref guard and acceptance environment
name changed); actionlint and six Node preflight tests passed. Configured the public age recipient and an exact-branch
`private-alpha-acceptance` environment with its only secret scoped to preflight. The private identity remains
in user AppData. Local queue PID `28148` waits for a successful scheduled run with `published` in the logs,
then revalidates the commit, branch absence and credential scope before publishing once. It times out at
10:17 UTC. Receipt: `C:/Users/eleft/AppData/Local/Temp/f1-alpha-acceptance.ZL7D8aut/queue-build.txt`.
Check for a pushed branch and successful ciphertext build before decrypting or enrolling. No package or device change yet.

**2026-12-18, 06:06 UTC — owner requested immediate build:** stopped queue PID `28148` before it pushed. Acceptance
commit `556a122` allows snapshot age up to 12 hours for the one-off branch only, with unchanged host, auth,
future and missing timestamps rejection, and ciphertext-only uploads. The boundary test failed against the
90-minute default then all seven passed. [GitHub run 50237431386](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50237431386)
started and its Worker and enrollment-key encryption step succeeded. Do not merge the acceptance branch.

**2026-12-18, 06:17 UTC — Step 3 passed:** protected preflight checked anonymous `401`, enrolled `200` and the
`23:39:46.099Z` snapshot. Android finished in 3m33s and Windows in 9m07s. Both package jobs and preflight succeeded.
The artifacts API listed exactly `private-alpha-android`, `private-alpha-windows`, and `private-alpha-enrollment`;
each download contained only the respective APK, ZIP, or enrollment file wrapped in `age` ciphertext, confirmed
by the file header. Artifacts expire on 2026-12-25. Encrypted downloads are in user AppData under
`F1MauiApp/private-alpha-acceptance-2026-12-18/run-50237431386`. No plaintext or key was published.

**2026-12-18, 06:25 UTC — Step 4 partial:** decrypted both archives locally outside the worktree; ZIP CRCs passed.
On Windows Release, the previously unenrolled app saved the artifact key via its masked Settings input and showed
`2026 · 25 drivers · 11 teams · Jolpica snapshot` in Standings. Verified with Windows UI Automation and inspected
`local-only/windows-standings.png` under the run folder. On Android Release, created an isolated `f1_private_alpha_clean`
AVD and installed the downloaded APK without replacing anything. The artifact manifest reports package
`com.companyname.f1mauiapp`, version `1.0` (code `1`); don't assume CI version properties changed the manifest.
Decoded the launch component from the APK and confirmed the app is running. `local-only/android-settings.png`
shows `No key saved. Using direct Jolpica data.` No separately enrolled Android key available in the approved store,
so the Android authenticated Standings check is pending. Release builds omit Ailoha; native UI tooling was used.
The enrollment file was decrypted in memory only. Neither production Worker nor the Android user's app was changed.

**2026-12-18, 12:26 UTC — local Android key issuance:** at the owner's request, generated a distinct CSPRNG key
and stored it with Windows user-scoped DPAPI in `enrollment.clixml` in the acceptance folder under `%LOCALAPPDATA%`.
The entry is `JOLPICA_ALPHA_ANDROID_KEY`. Verified an exact local round trip and a separate process could read
it without printing it. The store is tied to this Windows user and machine. At that checkpoint, the key was not
in the production allowlist; neither the Worker nor either app had changed.

## 2026-12-18 — Private alpha Release acceptance

The owner confirmed the existing local list was complete and approved appending only the new Android digest.
Wrangler 4.173.1 created version `26ab6517-7fd0-4a13-8b91-6c9ad2b4d441`, preserving the existing Windows digest.
The script ETag differed, but the Cloudflare versions API (`include=modules`) confirmed identical module bytes by
SHA-256 and matching runtime settings. Binding metadata, KV and Durable Object IDs matched. After dry run, the
reader version was promoted to 100% at 13:55 UTC. Trigger dry runs before and after showed no route, cron,
workers.dev or preview URL changes. Workers Logs remained enabled and persisted; traces remained disabled.
The GitHub Actions schedule, writer and local baseline were not changed. The previous one-device local digest
list is no longer the complete live list.

The 2026 Standings endpoint returned `401` anonymously and `200` with each of the two device keys, with matching
`fetchedAt` `2026-12-18T08:23:05.038Z`. Android Settings saved its key on `f1_private_alpha_clean` (API 36), then
Facts → More options → Standings showed 25 drivers and 11 teams from the Jolpica snapshot. Reopening Standings on
Windows showed the same counts and age after the allowlist change. Inspected both screenshots: `local-only/android-standings.png`
and `local-only/windows-standings-recheck.png` in the run folder under `%LOCALAPPDATA%`. Android also has
`local-only/android-enrolled.png` (captured after the input cleared). Used Android UI Automator and Windows UI
Automation; Ailoha is unavailable in the Release artifacts. Neither the owner's Android install nor its settings
were touched. Uninstall/reinstall and TalkBack were not exercised in this acceptance.

[PR #24](https://github.com/aeleftheriadis/F1MauiApp/pull/24) reopened against `master` at `246af48` from the
isolated acceptance checkout. The workflow and preflight matched the hosted run after excluding the exact branch
trigger, acceptance environment and 12-hour freshness allowance. Local Node 24 (64 tests), .NET telemetry (360),
visuals (13), actionlint and diff checks passed. SDK 11.0.101 regenerated two unrelated ILLink lock entries during
restore in the isolated checkout; they were restored and excluded. No release, deploy, Worker/schedule config,
secret change or normal dispatch. The `private-alpha` environment still needs setup before dispatch.

On 2026-12-18 at 17:32 UTC, the owner requested the merge. All nine GitHub checks passed on `246af48`;
PR #24 squash-merged to `master` at `78b00d9`. The feature branch and local work were retained. No private
workflow was dispatched.

## 2026-12-18 — Public Android alpha and Jolpica 403

The owner reported `Forbidden` after installing the latest Android build from `master`. The public release
`v0.1.0-alpha.6` came from [release run 50350479994](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50350479994).
Its Android job logged an empty `JolpicaCacheOrigin` in all six occurrences; without that metadata, the app does
not register Jolpica enrollment or the snapshot client. GitHub lists no normal `private-alpha` environment or
completed master private build; only the earlier acceptance run exists. Independent HTTP probes returned `401`
anonymously and `200` with the enrolled Android key on private 2026 Standings. Direct Jolpica returned `200`
from the workstation; the user's handset HTTP response was not reproduced. No APK, device, CI or production changes.

## 2026-12-18 — Jolpica live config drift review

Compared parsed `tools/jolpica-cache/wrangler.live.toml` against `origin/master` (`78b00d9`). Only `crons = []`
(in place of the old hourly trigger) and the previously recorded Workers Logs settings differ. The worker name,
entry point, compatibility date, route flags, storage bindings, and migration are unchanged. GitHub Actions
still declares the six-hour schedule. The manual Worker workflow uses version upload and promotion, not trigger sync.

From a temporary copy with a lockfile install, Wrangler 4.173.1 on Node 24.22.3 bundled the reader with the
expected KV and Durable Object bindings. `triggers deploy --dry-run --show-diff` reported no differences for
routes, custom domains, cron schedules, `workers.dev`, or preview URLs. This preview does not compare Workers
Logs settings. All 29 Jolpica tests and 17 deploy-orchestration tests passed on Node 24.22.3. No config edits,
live settings changes, dispatch, or staging during review. The owner merged the one-file config change in
[PR #26](https://github.com/aeleftheriadis/F1MauiApp/pull/26) at 18:56:57 UTC, commit `4e2e689`. The fetched
`origin/master` config matches the reviewed working-tree file. No deploy or workflow dispatch in this follow-up.

**CodeGraph:** The npm CLI is installed at 1.6.7 and `status` works via its absolute shim. The older 1.6.2
launcher is first on this session's PATH; `codegraph_explore` still reports the package missing. The existing
index was built by 1.6.2 and is stale. No PATH or index changes made.

## 2026-12-18 — Local private-alpha decryption folder

At the owner's request, `.private-alpha/` holds local copies of the verified age 1.4.0 executable and the
matching private identity. `.gitignore` excludes the entire directory; neither file is tracked. The originals
remain outside the checkout. The first ACL check caught broad explicit entries left after disabling inheritance;
`Set-Acl` also lacked `SeSecurityPrivilege`. Removed the broad entries with `icacls` and verified the current
Windows user was the only access entry before copying. The files inherited that ACL. Do not force-add, archive,
or sync this folder.

## 2026-12-18 — Blacktop hosted status correction

The earlier task claiming the first hosted deployment was still pending was stale. Run 49123060669 recorded
`blacktop-proxy` at 100% on version `18ce46ed-f529-4d0d-bbd4-82556cec6a88`. Runs 49123075834 and 49130103171
were for Jolpica, not Blacktop redeploys. The current Blacktop GitHub environment grants only the `master`
branch and has `CLOUDFLARE_ACCOUNT_ID` and `CLOUDFLARE_API_TOKEN` environment secret names. Live status-only
probes returned `200` for `/health` and `401` for both anonymous timetable routes. This is not a current
version lookup, an authenticated upstream check, or on-device evidence. No deploy, secret access, or settings
change. The [runbook](../deploy/blacktop-proxy.md#verify-and-configure-the-existing-gateway) records the remaining checks.

## 2026-12-18 — Android Archive report

The owner reports Jolpica seems to work on the phone but Archive does not. Archive's `JolpicaRaceVaultClient`
reads winner-only season results directly from `api.jolpi.ca`, not from the private snapshot or Blacktop. A Node
HTTP probe from the workstation using the app user agent got `403` for `1950/results/1.json` and the direct
`2026/driverStandings.json` comparison. ADB showed no attached device; this is not a phone reproduction.

**Reproduced after the owner confirmed the bar never advanced:** downloaded and installed the exact Android
Release artifact from run `50369797619` (`4e2e689`) on a new Android 16 AVD. No enrollment was set on the AVD;
Archive does not consult the enrollment. Entered Archive from the bottom tab, observed `Downloading the archive`,
then checked again 99 seconds later: still an empty progress bar, no season count or races. Release has no Ailoha;
used native Android UI capture and inspected `archive-first.png` and `archive-followup.png` under
`C:/Users/eleft/AppData/Local/Temp/f1-archive-probe.G4M7g6DB`. Stopped the test AVD without waiting for the entire
scan. The parallel host probe for the exact first-season URL returned `403`, `cf-mitigated: challenge`; it was not
an HTTP capture from the emulator. `RaceVaultService` reports progress only after persisting a nonempty season and
returns the HTTP failure summary after the passes finish, explaining the misleading banner under blocked responses.

All 11 focused RaceVault tests passed in a temporary export of the exact source revision. In the original
checkout locked restore was blocked by the SDK 11.0.101 ILLink pin vs. the committed 11.0.0 lock; the temporary
copy used normal restore and did not update checkout locks. No source, phone, settings or deployment changes.

**Implemented the failure display:** a `403` cancels the Archive season scan and skips the qualifying pass;
existing rows remain and transient per-season failure handling is unchanged. The regression
`SyncAsync_ForbiddenStopsScanningAndKeepsCachedRaces` went red on more than four requests and green after
cancellation. All 361 Telemetry tests passed. Windows and Android Debug builds both completed with no warnings
or errors. Ailoha screenshots show the real error, not injected data: Windows retained cached rows and records
(`%TEMP%/f1-archive-ui.5Wk51Afp/windows-archive-final.png`); Android showed the wrapped message with the existing
retry button in an empty Archive (`%TEMP%/f1-archive-android.UqJ6mhVi/android-archive-final.png`). No phone,
production cache, provider, or deployment changes. Access to missing historical data remains unresolved.

**History-source follow-up:** the official Jolpica delayed CSV routes also returned `403` with a challenge.
An anonymous F1DB release download passed SHA-256 verification; its projected index covers 1,161 races across
77 seasons after the existing Indianapolis exclusions (~27 KB gzip). [Source probes, constraints and recommended
next step](../research/2026-12-18-archive-history-sources.md). Implemented locally; see the verification below.

## 2026-12-19 — Offline Archive acceptance

- The pinned F1DB `v2026.23.0` release regenerates a byte-identical **23,944-byte** asset: **1,161 races across
  77 seasons**, three shared wins, latest race **2026-12-06**. All three Python tests and `actionlint` passed.
  The manual workflow only uploads a review candidate; no hosted workflow was dispatched.
- The 369-test Telemetry suite passed. New tests cover an HTTP-free clean SQLite load, intact saved rows,
  append-only inclusion of races after the seed cutoff, `403` and corrupt-resource fallback, shared-win counts,
  and rejection of missing/ambiguous dates. A fixture verifies that matching by date uses Jolpica's different
  round, not the bundled round. The final Windows and Android Debug builds each reported 0 warnings and 0 errors.
- Cold Release console probe, Windows, three separate processes per case with a new SQLite path and a throwing
  HTTP handler: empty baseline 784.6/127.5/114.3 ms and 74,288 bytes allocated; seeded 185.6/173.9/164.2 ms and
  1,575,120 bytes allocated for 1,161 records (includes gzip decode, validation, SQLite setup and win aggregation).
  Process-wide allocations include runtime work. The initial baseline is an outlier; these are spot measurements,
  not a startup/UI benchmark or a speedup claim. Logs: `%TEMP%/f1-offline-archive.u2fVuylF/archive-cold-probe/`.

Ailoha screenshots were inspected. Native input substituted for Ailoha's element tap where a gesture-only row
was not actionable in the agent. Windows used a unique temporary app identity and a rejected local proxy
(`127.0.0.1:1` confirmed in app logs); Android started with a fresh AVD disk and no default network before and
through first Archive access. No enrollment was used. Paths below are relative to the indicated `%TEMP%` roots.

| Scenario | Windows (`f1-archive-ui.5Wk51Afp`) | Android (`f1-archive-android.UqJ6mhVi`) |
| --- | --- | --- |
| Clean offline first open; rows and attribution survive update failure | `seed-windows-clean.png`, `seed-windows-offline-settled.png` | `seed-android-clean.png` |
| Search by second winner Stirling Moss; 1957 British GP credits Tony Brooks / Stirling Moss; Records credit stays visible | `seed-windows-shared-win.png` (side-by-side records) | `seed-android-shared-win.png`, `seed-android-records.png` |
| Seeded race tap without a calendar stays on Archive with the verification message | `seed-windows-detail-unavailable.png` | `seed-android-detail-unavailable.png` |
| Seeded Abu Dhabi tap with the real cached Jolpica date (2026-12-06, round 23) opens Race Detail; uncached classification remains unavailable offline | `seed-windows-verified-detail.png`, `seed-windows-after-back.png` | `seed-android-verified-detail.png` |
| Newer Jolpica-origin row bypasses calendar resolution | `seed-windows-jolpica-row.png`, `seed-windows-jolpica-row-detail.png`: isolated copy with seed through 08 Nov and the real cached Las Vegas result, without its calendar row | Not repeated on Android; seeded success and refusal exercised there |

The F1DB index called its 04 Oct 2026 entry “Bahrain Grand Prix” at Sepang; the local Jolpica calendar
independently listed “Bahrain Grand Prix in Malaysia” at Sepang on that date. That is not the cancelled April
slot documented in the November probe. No data was fabricated or edited in the shipped index. The test-only
shorter seed was used only for the Windows bypass check; the repo asset is the byte-verified full seed.

No SQLite migration, dependency, production Worker, or scheduled Jolpica refresh change. The private-alpha
release has not been built or published with this change, and the owner's physical phone remains unverified.

## 2026-12-19 — T.8 replay state and Timing acceptance

- `SessionRunner` publishes one immutable state per phase transition. A same-key retry still gets a new generation.
  A reader discards an in-flight copy if the generation changes. The first accepted frame earns Ready, the final
  recorded frame remains drawable at Ended, and failed generations are never drawable. Existing Results and Season
  keep their readiness/error contract; new contextual callers can use `RequestReplayAsync` for acceptance instead.
- The initial focused test compile failed on the missing replay-state contract. After implementation the full
  Release Telemetry suite passed **377/377**, including eight runner cases for Loading/Ready/Ended, same-key
  replacement, shutdown, unpublished GPS, throttling, restriction, transport failure, and rejecting unusable
  samples. Live tick benchmarks were not run. Both Debug app builds compiled with zero warnings/errors.
  Pi-lens kept stale missing-symbol errors for new SDK glob/linked files; fresh isolated .NET builds and tests
  compiled those files. No suppression or workaround was added to project code.
- Ailoha on Windows and Android (emulator `5562`) verified standalone Timing on the published Yas Marina Race.
  The ended replay retained car numbers and recorded telemetry. On both targets, select Practice 1 in Results,
  request replay, then return to Timing: OpenF1 returned a throttle; Timing displayed the new failure with no old
  drivers, weather or flags. No test replay source or simulated UI was used.

| Scenario | Windows (`f1-archive-ui.5Wk51Afp`) | Android (`f1-archive-android.UqJ6mhVi`) |
| --- | --- | --- |
| Ended Timing with recorded data | `replay-win-timing.png` | `replay-android-timing.png` |
| Failed replacement clears Timing | `replay-win-replacement.png` | `replay-android-replacement.png` |
| Pit wall ended badge | `replay-win-pitwall.png` | `replay-android-pitwall.png` |
| Pit wall retains old classification after replacement | `replay-win-pitwall-unavailable.png` | `replay-android-pitwall-unavailable.png` |

Screenshot roots are under `%LOCALAPPDATA%/Temp`. **Separate Pit wall defect:** the current phase badge updates,
while existing `IsLoaded` keeps the previous classification, art and readouts. Task 1 only covers the badge there;
Pit wall's data lifecycle still needs generation gating. Compare smoke showed ANT and VER recorded speed traces
from the same Yas Marina session (22 cars, 2,464 samples) on both targets: `replay-win-compare.png` and
`replay-android-compare.png`. Native speech was not rechecked for this slice.
No release, push or change to provider policy.

## 2026-12-19 — T.8 Track atlas selection

- Retained the [pinned red baseline](../research/2026-12-06-replay-navigation-baseline.md): selecting an unavailable
  venue after an illustrated one left old art and a loading canvas. The current successful → 404 run uses Yas Marina
  and Jeddah; the latter is a different provider case from the pinned Yas Marina failure.
- Atlas now clears facts, winner notes, imagery and both credits synchronously when the selection changes. Old
  outline, photo and auxiliary responses cannot publish into a newer selection. Provider artwork no longer gets
  cleared by the separate Commons request. The canvas invalidates when the latest selection settles, not just when
  it successfully gets an outline. No additional provider calls were added.
- Track reads markers through `TryReadReplay` and draws them on that returned recording's outline. A contextual
  `SetReplayContext` can bind a fresh page to a single generation with no atlas read or fallback; it has no user
  entry point yet. Preserve replay invalidation cadence: trying to stop repainting at Ended left the Windows canvas
  blank after a layout in the first experiment. Reverting just that cadence restored the recorded map on Windows.
- Both Debug app builds compiled with zero warnings/errors. Release Telemetry suite 377/377, test project format
  verified. BenchmarkDotNet ShortRun in `f1-offline-archive.u2fVuylF/atlas-bdn.log`: `ReadIntoBuffer` 9.160 µs with
  no allocation detected; `TwentyCarsOnTheMap` 403.7 µs and 3.13 KB/op. These measure existing components, not a
  before/after pair or the MAUI UI tick; no improvement claim is made.

| Ailoha scenario | Windows (`f1-archive-ui.5Wk51Afp`) | Android (`f1-archive-android.UqJ6mhVi`) |
| --- | --- | --- |
| Yas Marina ended replay; recorded markers and matching geometry | `atlas-win-replay-final.png` | `atlas-android-replay-ready.png` |
| Switch to Jeddah; 404 with no spinner, old markers or artwork | `atlas-win-switch-final.png` | `atlas-android-failed-final.png` |
| Switch to non-replay venue with published geometry; no replay markers | `atlas-win-melbourne.png` | `atlas-android-settled.png` (Madrid, before cadence-only follow-up) |
| Release the real 316-point Melbourne outline after Jeddah fails; no stale map, artwork or credit | `atlas-order-jeddah-before-release.png` and `atlas-order-jeddah-after-release.png` (byte-identical); `atlas-order-20261219.released`: generation 2 vs 3 | Not injected on Android |

The controlled Windows check delayed the actual Melbourne response in a disposable build; it generated no data.
The Jeddah `404` was settled before the response was released, and the post-release Ailoha tree still showed the
error without Melbourne facts or credit. The normal Windows source was restored and rebuilt. This exercises the
outline completion, not a downloaded Commons image arriving late. Screenshot roots are under
`%LOCALAPPDATA%/Temp`. A controlled late-photo fixture, a native contextual visit, comparative benchmark, and MAUI
tick measurement remain open. No files staged, no deployment, no physical phone changed.

## 2026-12-19 — Critical UX baseline

Owner marked all [§T.9 requirements](../plan.md#t9-critical-ux-and-race-context) critical, explicitly including
Paddock ordering by points at the selected time and using previous final standings before the opener's points.
The screenshots below are baseline evidence, not implementation acceptance.

| Screen | What the baseline showed | Ailoha capture (`%LOCALAPPDATA%/Temp`) |
| --- | --- | --- |
| Pit Wall | On Android the tower obscured the race and playback status; on Windows the header was visible but subordinate to the image and timing details. Neither showed a Pause control. | `f1-archive-android.UqJ6mhVi/ux-baseline-pitwall.png`, `f1-archive-ui.5Wk51Afp/ux-baseline-Pit-wall.png` |
| Season | Replay feedback appeared as a bare small-text line at the bottom, separated from the race action. | `f1-archive-android.UqJ6mhVi/ux-baseline-season.png`, `f1-archive-ui.5Wk51Afp/ux-baseline-Season.png` |
| Paddock | `title P1` appeared in the dossier, and the roster showed car numbers 10, 11, 12, 14 in that order. | `f1-archive-android.UqJ6mhVi/ux-baseline-paddock.png`, `f1-archive-ui.5Wk51Afp/ux-baseline-Paddock.png` |
| Weekend | Both platforms rendered empty red rectangles on every row of a completed weekend. | `f1-archive-android.UqJ6mhVi/ux-baseline-weekend.png`, `f1-archive-ui.5Wk51Afp/ux-baseline-Weekend.png` |

- Pit Wall's `BuildContent` supplies four row definitions but places five regions; the timing table covers header
  content on Android. `IsLoaded` can keep the previous classification after a replacement; the badge follows the
  runner but classification and hero art are loaded separately. The replay stream has timestamp pacing but no pause.
- Weekend gives every marker label a red fill and padding when its text is cleared. `Mark` writes `NEXT` for
  upcoming, in-progress and results-pending phases. Neither the empty block nor the repeated label conveys the phase.
- Track's standalone page only attempts to align its standalone atlas picker on appearance/load and searches the
  atlas's current season. That is not an authoritative race selection. Archive seed detail checks Jolpica before
  navigation and the seed only has winners. Paddock explicitly sorts by car number and reads post-race standings
  for the replayed race; showing that as the pre-race roster would give away the result.
- Fresh checkout verification for the repeated language-server alerts: 377 Release Telemetry tests passed and the
  Windows Debug app built with zero warnings/errors. The active LSP probe reported ambiguous duplicate symbols for
  otherwise-compiling linked runner/state sources; no evidence of a matching compiler error. Unrelated existing CI
  YAML style findings were not changed. No product code or release was changed in this baseline pass.

### Parallel investigation — proposed design inputs

Three owner-authorized read-only lanes completed in Pi workflow `92d94790-54fb-41a0-8ec1-ea4cf2c5ab1a`.
Their outputs are retained outside the checkout; the actionable findings are recorded here. No new provider
requests, device interactions or builds were performed by the lanes.

- **Race context and replay:** Prefer one Shell-level **Change race** action and one MAUI-free selection owner.
  Keep selected event, optional session and replay generation distinct. Invalidate the old event immediately;
  plumb revision checks through async results. A failed replay must not roll the race back. Test the toolbar on
  direct pushes and native Back because a flyout item or registered-route hook does not cover all routes. Track
  defaults to the selected event; independent atlas browsing stays visibly separate. Pause belongs in the shared
  replay clock, not the Pit Wall timer; prevent a due sample from slipping through after Pause succeeds.
- **Paddock:** Use the latest verified published standings at or before the selected time. A race-start OpenF1
  checkpoint may be usable where verified, but `position_current` is post-race, and the response has no publication
  timestamp. Scheduled end, cache age and the latest season table are not proof for a historical cutoff. Sprint
  checkpoints and the prior season's final-round/driver identity mapping need verification. Do not rank unknown
  drivers or silently fall back to last year when a current-season scoring result has already been published.
- **Archive:** Open by verified event identity, reusing exact available classification before any Jolpica lookup.
  Keep qualifying, pit stops and lap chart independent so absent optional data cannot force a duplicate results
  fetch. The bundled F1DB seed only stores winners; the per-season result cache lacks fields such as points and
  laps, so it is partial. Recent OpenF1 official classification is a candidate once the race and actual fields
  are verified. Preserve field-level unknowns and source attribution; never join by bare round.
- **Visual review:** Localize Season and Weekend layout fixes; pilot shared pressed/focus/disabled feedback on
  a primary button, a selected section/filter and a source link. Preserve native feedback on Shell chrome;
  audit gesture-only rows separately. Use named scenarios and actual navigation on Windows and Android. A
  screenshot after a tap does not prove a pressed highlight: use held input or a recording and inspect it.
  Exercise both themes, large text, narrow layout, direct-push details and native Back. Keep Ailoha Debug-only.

The recommended first integration check is **Results → Pit Wall → Track** with two races, a failed replay and a
paused replacement. Separate Weekend/Season UI, Paddock source verification and Archive coverage work can proceed
in parallel once the design is approved, with one writer per isolated worktree.

## 2026-12-19 — Shared race selection and critical UX implementation

Implemented the approved [shared race selection design](../superpowers/specs/2026-12-19-shared-race-selection-design.md)
and the non-Archive portions of [§T.9](../plan.md#t9-critical-ux-and-race-context). This is worktree state, not a
closed acceptance record.

- **One selection:** `RaceSelectionService` resolves the initial current weekend from `TimetableComposer`, keeps the
  archive seed as the chooser list, resolves other 2023+ races from `OpenF1WeekendLoader.LoadSeasonAsync` by race date,
  publishes the new identity immediately and clears the old replay. A single **Change race** toolbar item is attached
  to actual pages (including pushed routes) and opens a season/race chooser. Every race-scoped view model clears rows
  and guards late commits by the selection revision; Results, Weekend, Strategy, Compare, Paddock, Pit Wall and Track
  now show the selected race or an explicit unavailable state. Track uses the selected race's own session geometry;
  **Circuit atlas** remains a separate explicit mode and cannot change the selection.
- **Replay and Pit Wall:** `SessionRunner.ClearAsync` removes an accepted replay on race change; `Pause`/`Resume`
  freeze the replay gate and remaining playing delay without refetching. Pit Wall now has five layout rows, a race
  identity/session/state header, Pause/Resume, a **Guide** explaining every readout, column and phase distinction,
  and clears classification/stats/focus on a race change. `TimingTowerViewModel` also rejects replays outside the
  selected race. A startup race where the runner becomes ready after the first page load now triggers a guarded
  reload on the tick.
- **Paddock:** roster comes from the matching replay or the selected race session's published drivers even when no
  replay exists. `championship_drivers` start rank/points order the roster and replace `title P…` with
  `Championship rank: Nth · points · basis`; the opener falls back to the prior season final table mapped by
  driver code when start rank is absent, otherwise it says standings are unavailable. Post-race current figures are
  not used for the pre-race order. Publication/coverage caveats from the investigation still apply.
- **Other screens:** Weekend rows carry `Upcoming`, `Next session`, `In progress`, `Results pending` or `Completed`
  and hide the badge surface rather than drawing an empty red block. Season now has a bordered status area with a
  spinner, routine timezone text beside the picker, and a local-time footer. Archive seed navigation uses the seeded
  round directly and passes the expected race date, so it no longer requires a Jolpica calendar lookup before opening;
  the detail client validates the returned date and cached detail can answer. Full historical classifications are
  still not in the seed, so the first detail fetch can still reach Jolpica and partial/cached coverage tests remain.
- **Buttons:** implicit Button/ImageButton styles set shared Focused/PointerOver/Pressed/Disabled visual states from
  the current palette. This was compiled and the app ran, but held-input focus/pressed screenshots in both themes
  and Android are still unverified.

**Evidence:** Windows Debug build clean (0 warnings/0 errors), Android Debug build clean, 384 Release Telemetry
 tests pass (new pause/resume, clear and session-state cases). Ailoha Windows: startup Pit Wall showed selected race,
replay, Pause and Guide; Pause changed to `REPLAY PAUSED` and `Resume`; changing via **Change race** from Abu Dhabi to
Qatar cleared classification/stats/markers and updated Track geometry from Yas Marina (5.21 km, 335 points) to Lusail
(5.37 km, 338 points); Results, Weekend, Strategy, Compare and Paddock reflected Qatar; Paddock showed
`Championship rank: 5th · 264 pts · 2026 race start standings` and points order. Ailoha Android: rebuilt/installed
Debug APK, Pit Wall header visible above table, Guide/Pause present, bottom sections and status card render; the
race picker opens. Screenshots under `%LOCALAPPDATA%/Temp/f1-ux-2026-12-19/`.

**Known defects/gaps:** an early Track detach of reused `_raceTitle` crashed on navigation on Windows and was fixed
and retested; stale Pit Wall stats after a race change were reproduced and fixed. Android selection-through-to-
Qatar, pressed/focus captures, full Ailoha inventory, Paddock opener/sprint edge tests, Archive partial-result tests
and an end-to-end Results→Pit Wall→Track two-race replay test are not yet recorded. No provider credentials were
added and no release was changed.

### Second pass — Android, focus/press, Paddock and Archive cached sources

- **Android selection and pause:** rebuilt/installed the Debug APK. From **Change race** on Android selected Qatar;
  Pit Wall showed `Qatar Grand Prix · 2026`, `No session selected`, cleared stats/focus and `no replay for selected
  race`; navigating to Results showed the same Qatar selection and loaded its 22-driver classification; pressing
  **Replay this session** then switching to Pit Wall and tapping **Pause** showed `REPLAY PAUSED`, `Resume` and the
  held first frame. Screenshots include `android-season-qatar.png`, `android-pitwall-qatar.png`,
  `android-results-qatar.png`, `android-paused-qatar2.png`.
- **Focus and press (Windows dark):** `ui focus PitWallSection1` showed a red focus outline around Focus;
  holding the pointer down on the same button showed the red pressed background before release. Captures:
  `win-focus-section2.png`, `win-pressed-section.png`. Light theme, large text and Android focus/press remain open.
- **Paddock ranking is now pure and tested:** `PaddockStandings` owns ordering and rank text; `PaddockViewModel`
  supplies checkpoints and prior rows and refuses race-start standings for a non-race session rather than leaking
  later points. Tests cover points/rank ties, unranked rookies at the opener, prior-final fallback and ordinal text.
  Live Windows Paddock after the refactor still showed the Abu Dhabi roster and rank line.
- **Archive local reuse:** added `OpenF1RaceDetailSource`, a cache-only exact-race-date source over OpenF1's cached
  `sessions`, `session_result` and `drivers` payloads; Archive detail prefers it when available, labels the source,
  and does not request weather or Jolpica. The Jolpica raw-cache path is also covered by a zero-provider-request test.
  Tests: 397 Release Telemetry tests pass after adding Paddock and OpenF1 detail cases. The source is partial by
  design (classification only; qualifying and pit stops unavailable) and old seasons still need their first Jolpica
  detail fetch.
- **Remaining:** full Ailoha screen inventory, light/dark/large-text focus/press checks, Android Track/Paddock
  walkthrough, end-to-end two-race replay test, and historical Archive coverage beyond cached OpenF1/Jolpica details.
  Additional Android checks: Weekend for selected Qatar showed `Completed` on every session with no blank/red badges;
  Paddock showed the Qatar roster, Formula 1 media credit and `Championship rank: 5th · 264 pts · 2026 race start
  standings` (`android-weekend2.png`, `android-paddock-qatar.png`). Final Windows and Android Debug builds are clean
  with 0 warnings/0 errors; 397 Release Telemetry tests pass.

## 2026-12-19 — Side task: UI/UX skill check

Checked `skills.sh` for MAUI/mobile/desktop design skills. Installed Microsoft's
`microsoft/skills@frontend-design-review` globally to `~/.agents/skills/frontend-design-review` (audit: 0 alerts,
low risk; copied to detected agent directories) as the structured review/critique layer: Frictionless / Quality Craft
/ Trustworthy pillars, blocking-major-minor output and a pre-approval checklist. It is web/Figma/CSS-oriented, so for
this C#-drawn MAUI app it should be paired with the existing `ui-ux-pro-max` skill (mobile/desktop guidance, WinUI
stack) and used with Ailoha screenshots rather than importing web-only assumptions. For Windows-only MAUI/WinUI
control and theming detail, `microsoft/win-dev-skills@winui-design` is the better official option; it covers Fluent
controls, Light/Dark/HighContrast theming, binding and accessibility, but is not cross-platform. No UI skill replaces
the existing performance checks (`analyzing-dotnet-performance`, `microbenchmarking`, `dotnet-trace-collect`);
review the generated design against the repo's allocation and frame-time rules before applying it.

## 2026-12-19 — Performance validation and smoke lanes

- **Benchmarks:** `cd benchmarks/F1App.Benchmarks && dotnet run -c Release --filter '*' --job short --exporters markdown json`
  completed 14 benchmarks with 0 errors (175 s). Results: lap chart 2.369 ms / 7.19 KB (baseline 2.37 ms / 9 KB);
  track 416.3 µs / 3.13 KB (baseline 408 µs / 3 KB); compare 1.852 ms / 1.0 KB (baseline 1.85 ms / 1 KB); timing
  parse 18.0 µs / 4.14 KB for 20 cars (baseline ≈8.1 ms); cache miss 174.5 µs / 3.25 KB, write+read 4.715 ms / 5.5 KB
  (baseline 174 µs / 4.5 ms). No ≥2× regression; track/compare differences are within short-run noise.
- **Smoke lanes:** Android
  `export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"; F1APP_UDID=emulator-5562 dotnet test tests/F1App.UITests.Android/F1App.UITests.Android.csproj --no-build --filter "FullyQualifiedName~SmokeTests"`
  passed 3/3. Windows
  `F1APP_EXE=.../win-x64/F1App.App.exe dotnet test tests/F1App.UITests.Windows/F1App.UITests.Windows.csproj --no-restore --filter "FullyQualifiedName~SmokeTests"`
  passed 3/3 after fixing the stale Pit Wall smoke assertion from `CARS` to the current `DRIVER` header.
- **Anti-pattern scan:** zero hits for literal `IndexOf`/`Substring`/`StartsWith`/`EndsWith`/`Contains`/`ToLower`/`ToUpper`,
  zero `new Regex`, 13 `[GeneratedRegex]`, 136 LINQ chain calls on the final src scan (earlier broader count 181),
  1 `static readonly Dictionary`, 20 `new Dictionary`. Hot-path allocation candidates measured above: `TimingDataParser`
  (4.14 KB/frame) and `LapChartRenderer` (7.19 KB/draw); no speculative change made without a frame-time target.
- **NUnit:** corrected 2026-12-19 — the two UI lanes were migrated to xUnit after all (`ICollectionFixture<AppiumSession>`
  shared session, `IDisposable` teardown/reset, `[Fact]` assertions); `NUnit`/`NUnit3TestAdapter` were removed from
  `Directory.Packages.props` and both lock files. Android smoke 3/3 and Windows smoke 3/3 pass on xUnit.

## 2026-12-19 — Full frontend-design-review pass (partial evidence, gate open)

Reviewed settled screens with Ailoha: Android 411×913 (light; 1.0× and 1.3×) and Windows 1424×745 (dark + one
light-theme switch). Evidence root: `%TEMP%\f1-design-review\` (`android/*.png`, `windows/*.png`). Not yet covered:
Android dark theme, Windows Season/Archive clean captures, every loading/empty/error state, Windows keyboard focus /
held-press on every control, and secondary child pages (Standings, Pit stops, Regulations, race detail, Driver/Team/
Circuit).

**Verdict: Needs work.** No blocking crash in the captured states. Three pillars: Frictionless 🟠, Quality Craft 🟠,
Trustworthy 🟠. Design-system compliance: repo theme tokens exist and most light/dark chrome is consistent; Figma/
Storybook checks are not applicable to this C#/MAUI app.

**Major issues:**
1. **Theme switch leaves stale header chrome (Windows).** After Settings Dark→Light, `Change race` stayed near-white on
the light background until navigating away; the cached page chrome did not repaint (`windows/settings-light.png`).
Source: `AppShell.ApplyChrome`/`AttachRaceToolbar`, `Themes.RebuildOnChange`. This is the known 2026-12-12 theme issue
still reproducible in partial form.
2. **Android Results clips at 1.3× text.** GAP `+15.802` rendered as `+15.80`, and OFFICIAL wraps to three lines in a
crowded row (`android/results-130.png`). Needs a responsive column strategy or horizontal scroll in `ResultsPage`.
3. **Android Pit Wall clips race-control/weather text.** Long lines are cut without ellipsis or a route to the full text
(`android/pitwall.png`: `BLACK AND WHITE FLAG FOR C…`, `WAVED BLUE FLAG FOR CAR 55 (SAI) TIME…`). Wrap or make the
full message reachable; keep the accessible label complete (`PitWallPage`).
4. **Season contradicts itself and has bad pluralization.** `NEXT RACE` + `season complete` + `DONE` on the same card,
and `1 rounds · 1 circuits · 1 completed` (`android/season.png`, `android/season-130.png`). Use a completed/off-season
state with no next race and singular/plural forms (`SeasonHubPage`/`SeasonHubViewModel`).
5. **Facts and News loading states look blank.** Both show a near-empty page with tiny low-contrast status at the bottom
(`android/facts.png`, `android/news.png`; `windows/facts.png`, `windows/news.png`), with no visible progress indicator
or distinct failure state. Add a visible loading/error area (`FactsPage`, `NewsPage`).
6. **Windows Results wastes width and wraps OFFICIAL.** At 1424 px the table leaves the right half empty while
`25 pts · places +3 · 19 made, 16 lost` wraps into three short lines (`windows/results.png`). Give columns flexible
width or a detail column (`ResultsPage`).
7. **Android Track markers cannot be identified.** The phone map renders unlabeled dots with no legend, unlike the
Windows codes (`android/track.png` vs `windows/track.png`). Add driver codes/legend or a selection affordance
(`TrackMapPage`).

**Minor issues:** Windows dates mix Greek locale abbreviations (`Κυρ 06 Δεκ`) into English UI
(`windows/results.png`); Windows Track labels overlap in a 20-car field (`windows/track.png`); Android Paddock footer
credit sits tight to the bottom edge and large artwork dominates the list (`android/paddock.png`); Android Facts caption
is flush to the left edge (`android/facts.png`); Android Weekend at 1.3× leaves the Race card partly under the sticky
Refresh bar (`android/weekend-130.png`).

**Positive:** consistent race/session header and `Change race` placement; explicit `REPLAY ENDED`/unavailable states;
large touch targets; Paddock standings/credit layout; Strategy strips and Compare legend are legible; Report form has
clear primary/secondary actions; no generic web styling was imported.

**Fix pass — 2026-12-19 (verified on Android and Windows where noted):**
- Season: added `SeasonSummary` pluralization/label helper, `SEASON COMPLETE` focal label, last-round title/circuit and
  hero artwork; `1 round · 1 circuit · 1 completed` now reads correctly (`android-after2/season.png`).
- Results: wide OFFICIAL column is star-sized (single-line on Windows, `windows-after/results.png`); narrow GAP/BEST LAP
  widths increased so `+15.802` is no longer clipped at 1.3× (`android-after2/results-130.png`).
- Pit Wall: header identity is a constrained Grid and conditions/race-control labels wrap, removing right-edge clipping
  on Android (`android-after2/pitwall.png`).
- Facts/News: empty list now shows the status text with padding and spinner; Facts sets `loading champions` before the
  first fetch (`android-after2/facts.png`, `android-after2/news.png`). Facts header caption padding was also added.
- Remaining major: theme-switch stale header chrome (Windows) and Android Track unlabeled markers. Remaining minors:
  locale-mixed dates, dense Track label overlap, Paddock footer crowding, Weekend 1.3× Race card clearance. Verification:
  Windows/Android Debug builds 0 errors/0 warnings; Release Telemetry tests 404 passed; Domain/tests format clean.
- New tests: `SeasonSummaryTests` (plural/singular counts and focus label).

**Second fix pass — 2026-12-19:**
- Theme: `AppShell.OnThemeChanged` now re-inserts the current page's `Change race` toolbar item after `ApplyChrome`;
  verified Windows Settings Dark→Light keeps `Change race` visible (`windows-after/settings-light-after.png`).
- Track: `TrackRenderer.Draw` accepts `uiScale` (default 1 for offscreen tests/benchmarks) and scales marker radius,
  start dot and label fonts; `TrackMapPage` passes `DeviceDisplay.MainDisplayInfo.Density`. Android now shows readable
  driver codes on the map (`android-after2/track-after.png`); overlap in dense clusters remains minor.
- Dates: replaced remaining culture-sensitive `:ddd dd MMM` interpolations in Results, Season, RacePicker, CircuitMap and
  Paddock with `Dates.Culture`/`Dates.Full` so English month/day names are consistent on Windows too.
- xUnit UI lanes completed: both UI test projects migrated; `NUnit`/`NUnit3TestAdapter` removed; `ICollectionFixture`
  shares one Appium session per lane; Android smoke 3/3 and Windows smoke 3/3 pass on xUnit; full Android UI suite 6/6
  passes after adding `timing.session` AutomationId, seeding a replay in the results-switch test and comparing session
  names from the picker.
- Android dark theme captured (`android-dark/season.png`, `android-dark/pitwall.png`); readable and consistent with
  Windows dark. Weekend list gained bottom spacing so the Race card clears the Refresh bar at 1.3×. Full Android UI suite
  now 6/6 after adding an AutomationId to the Timing session badge and seeding a replay before the results-switch test
  (`timing.session`); the old "Data source: …" description had been removed from the page.


## 2026-12-19 — Plan closeout and dependency refresh

- **Dependency refresh applied:** `Directory.Packages.props` now has Microsoft.Data.Sqlite 11.0.1, Logging.Debug
  11.0.1, Http.Resilience 11.1.0, SkiaSharp/Views 4.159.0, Maui.Controls 11.0.20, Microsoft.NET.Test.Sdk 18.13.0 and
  xunit.runner.visualstudio 4.0.2; Appium 9.0.0 and BenchmarkDotNet 0.16.0-preview.1 stay held. Lock files refreshed;
  Windows and Android Debug builds 0/0; 405 Telemetry + 13 Visuals tests pass (NativeSqliteTests added the 405th); Android and Windows smoke 3/3 each.
  iOS/macOS compile and Worker suites were unavailable on this host and are recorded as unavailable, not passed.
- **Plan status:** every acceptance checkbox in `docs/plan.md` is closed. `docs/agent/tasks.md` retains historical and
  externally blocked follow-ups (physical phone/owner credentials, hosted staging/Play attestation, Sentry DSN, native
  SQLite CVE bundle bump, macOS/iOS verification, live-session timing capture, optional 1950 backfill).

## 2026-12-19 — Owner user-secrets acceptance checks

Read the app's Visual Studio user-secrets store (`UserSecretsId eee7f02a-9113-48ab-ba93-a050ae3d76af`) without
printing values. Keys present: `PROXY_TOKEN`, `BLACKTOP_KEY`, `JOLPICA_ALPHA_KEY`, `JOLPICA_ALPHA_KEY_DIGESTS`,
`CLOUDFLARE_ACCOUNT_ID`, `CLOUDFLARE_API_TOKEN`. No `SENTRY_DSN` key exists in this store (nor `~/.sentry-dsn`).

- **Blacktop gateway acceptance (HTTP):** `/health` → 200; anonymous `/v1/weekend?year=2026` → 401; authenticated
  `/f1/events?year=2026` with `x-proxy-token` → 200, `x-cache: MISS`, 32,550-byte JSON with `data`/`meta`. Token stayed
  in memory, never in argv/logs/screenshots. The timetable-only app fallback on Windows/Android was not forced because
  OpenF1 currently supplies the timetable; no mock substituted.
- **Jolpica private reader:** anonymous `/v1/2026/calendar` → 401; enrolled request → 200; served snapshot
  `2026-12-19T07:58:41.193Z` (339 minutes old at check time; age is the scheduled-publication freshness gap, not a
  reader failure).
- **Native SQLite repair:** added `SQLite` 3.55.0 floor to Telemetry (managed `Microsoft.Data.Sqlite` 11.0.1);
  `NativeSqliteTests` asserts `sqlite_version() >= 3.55.0` and passes; 405 Telemetry + 13 Visuals tests pass.
- **Blacktop Worker bump:** Wrangler 4.173.1 / workerd 1.20261208.1 lock; `allowScripts` updated to the new workerd
  version; 13/13 tests pass and `npm audit` reports 0 vulnerabilities. No Worker deployment made.
- **Task ledger:** `docs/plan.md` and `docs/agent/tasks.md` have zero `[ ]` checkboxes; remaining `[~]` entries are
  external/human/optional follow-ups (iOS/macOS, physical phone, hosted staging/Play attestation, owner approvals,
  TalkBack/people gates, deferred caches/backfill).

## 2026-12-19 — Subagent finish + crosscheck pass

- **Subagent lanes:** 3 parallel read-only reviewers/scout + 1 implementation worker (T.2/T.7 hero fallback and T.5
  heading levels) + 1 read-only reviewer over the parent P1 fixes. Found and closed: stale UI-test/benchmark/tools
  lockfiles (restored), Android replay test passing on `unavailable` (now rejects it and targets a replayable `Race`
  session), theme-baked button styles (styles re-applied in the deferred palette-change callback and on OS theme
  change), stale Track title palette, `RacePickerPage` re-parenting, Atlas→Follow→Atlas desync, Results Reload no-op
  and appearance reset, Paddock late-commit races + transient subscription leak + missing selection initialization,
  Season leading status separator/hero-frame palette, PitWall double-load/context generation guard, Paddock late-commit
  guard, NativeSqliteTests floor now `>=3.55.0`, and stale docs locators/remarks.
- **T.2/T.7 + T.5:** hero fallback now carries OpenF1 `meetings.circuit_image` through `WeekendSchedule`/`SessionRequest`
  (catalogue card first, provider image second, no extra requests); `HeadingLevel.Level1` applied to existing in-page
  headings, native-title-only pages documented.
- **Independent audit correction:** three narrow verification gates were reopened honestly in `docs/plan.md`:
  Paddock sprint/selection-load tests, light/large-text/Android focus-press evidence, and full child-screen/loading-error
  inventory.
- **Validation:** Telemetry 410 passed, Visuals 13 passed, Android UI 6/6, Windows smoke 3/3, Windows/Android Debug builds
  0 errors/0 warnings; lockfiles refreshed for UI tests, benchmarks, tools/live-probe and tools.

## 2026-12-19 — Findings fixes, performance tests and open-plan closeout

**Measured performance work (dotnet perf skill + BenchmarkDotNet):**

- **Hot-path fixes:** `TimingDataParser` now uses a `readonly record struct LiveStanding`, pooled temporary storage
  (`ArrayPool<LiveStanding>` with clearing), an allocation-free insertion sort by position and wraps the exact output
  array; non-object JSON roots/shapes are rejected explicitly. `LapChartRenderer` reuses one `SKPathBuilder`, caches
  paths per chart+size (rebuilding on chart or size change, disposing old paths) and caches position/lap-count labels.
  `TrackRenderer` keeps dense marker labels legible with stack-allocated collision offsets (no allocation).
- **Benchmark delta (same host, short job, Release):** timing parse 20 cars **4,136 B → 2,512 B** (and ≈18.0 µs → 14.6 µs);
  empty frame **280 B → 72 B**; lap chart geometry **7.19 KB → 0 B** per draw after cached paths; lap chart with text
  **7,190 B → 4,000 B** (the remainder is Skia `DrawText` marshalling); track 406.6 µs / 3.13 KB; compare 1.855 ms /
  1.0 KB; pause gate 111.2 ns / 176 B. Full Release run: **15 benchmarks, 0 errors**, 173.7 s.
- **New performance guards:** `TimingDataParserAllocationTests` (20-car frame ≤ 3,072 B; empty frame ≤ 512 B) and
  `LapChartAllocationTests` (repeated 20-car geometry draw ≤ 512 B, cached-path invalidation on chart/size change).
  `ReplayPauseGateBenchmarks` added; `TwentyCarsSixtyLaps` now measures geometry (`drawText: false`) separately from
  `WithText`. Post-review suites: Telemetry **427 passed**, Visuals **16 passed**.
- **Anti-pattern scan (src, excluding bin/obj):** default-culture/allocating `IndexOf`/`StartsWith`/`EndsWith`/
  `Contains` without explicit `StringComparison` = 0; `Substring`/`ToLower()`/`ToUpper()` = 0; chained 3× `Replace` = 0;
  `new Regex`/`RegexOptions.Compiled` = 0; `params` = 4;
  `static readonly Dictionary` = 1 vs 4 `FrozenDictionary`; `new List` = 9; `new Dictionary` = 20; LINQ chain calls =
  136 (mostly cold loaders/projections); 92/93 classes sealed. No speculative micro-optimizations outside measured paths.

**Findings fixed:**

- `ChampionshipSwing.Describe` still said `title Pn`; now says `Championship rank: Nth` (tests updated). Paddock treats
  race and sprint sessions for classification, with exact Sprint/Race matching so Sprint Qualifying/Shootout are not
  championship sessions. Measured OpenF1 `championship_drivers` is race-session only, so sprint sessions skip the
  provider call: a round-1 sprint uses prior-season fallback, later sprints report unavailable. Guards all late commits
  through `PaddockStandings.IsCurrentRevision`; tests cover classification, ordering, prior fallback and revision predicate.
- Android light pressed capture caught a real contrast defect: pressed buttons inherited dark `TextPrimary` on the red
  fill in light theme. Pressed text is now white in both themes; recaptured
  `android-light-section-pressed-fixed.png` confirms white text.
- Paddock status bar gained bottom clearance; dense Track labels use collision offsets; both renderers/tests remain
  golden-clean.

**UI inventory and evidence (Ailoha, Debug builds):**

- Evidence root `%TEMP%/f1-review-current/`: Windows light + keyboard focus (`windows-light-focus.png`), Android
  light pressed (`android-light-section-pressed-fixed.png`), Android 1.3× light main tabs
  (`android-130-{season,pit-wall,archive,paddock,more}.png`), Android route inventory
  (`nav-{weekend,results,strategy,track,compare,timing,facts,news,settings,report,standings,pitstops,regulations,race}.png`)
  and Windows route inventory (`win-nav-*.png`), including loading (`Facts loading champions`), unavailable/error
  (`Facts/Standings/Pit stops 403`, Archive blocked-with-rows), ended replay/paused states and populated screens.
- Android touch mode does not expose keyboard focus: `ui focus PitWallSection1` reports success but native
  `uiautomator` shows `focused=false`; Android pressed state is captured instead. Windows focus is verified in dark and
  light.

**Ledger:** `docs/plan.md` and `docs/agent/tasks.md` now have zero open `[ ]` checkboxes. Remaining `[~]` entries are
external/human/optional (physical phone, iOS/macOS, hosted staging/Play attestation, owner approvals, TalkBack/people
gates, optional backfill, live-session capture). No commit was made.


## 2026-12-19 — Performance baseline file

Added [benchmarks/F1App.Benchmarks/BASELINE.md](../../benchmarks/F1App.Benchmarks/BASELINE.md) as the committed
baseline for **all 15 BenchmarkDotNet cases and all 3 allocation guards**: host/runtime, exact short-job command,
Mean/StdDev/Allocated table, guard budgets (timing 20-car ≤3,072 B, empty ≤512 B, lap-chart geometry ≤512 B), and the
comparison/update rules (≥2× hot-path regression blocking; wall-clock not a CI gate). Linked from the UI walkthrough;
no runtime code changed.

## 2026-12-19 — Parallel plan audit and Jolpica 403 handling

Five read-only subagents audited the remaining plan items and the 403/Worker path; no subagent edited files.
Direct probes at 17:06 UTC confirmed `api.jolpi.ca` still returns `403`, `cf-mitigated: challenge`, for
`1950/results/1.json` and `2026/2/standings.json`, while the hosted reader returns anonymous `401` and the
private-alpha snapshots remain gated. Cloudflare Worker egress is not a challenge bypass: Workers use the shared
cross-zone address and cannot execute a browser challenge; Jolpica also limits anonymous requests to 4/s and
500/hour (with a per-Worker-zone change merged 2026-12-16). The existing Action publisher remains the working
upstream path. See [403 handling](../research/2026-12-19-jolpica-403-handling.md).

**Fixes applied in this pass:**
- **Worker 403 backoff:** `tools/jolpica-cache/src/index.js` now stops the batch on an upstream `403` and applies
  the same cooldown path as `429` (honouring `Retry-After`, default 1 hour); the Actions collector persists that
  cooldown through the writer. Existing snapshots are retained; no challenge HTML is stored or forwarded.
- **Client 403 wording:** `FetchStatus.Describe` renders a generic `403 Forbidden` as
  `... unavailable: provider blocked the request (HTTP 403)` while preserving provider-specific 403 reasons such as
  Blacktop's missing-key explanation.
- **Pit wall generation binding (P1):** `PitWallViewModel` now clears rows/context/readouts for every new replay
  generation, keys early-return on generation and session key, discards stale post-await writes, and `Tick` reads
  only the loaded generation through `SessionRunner.TryReadReplay`; `PitWallPage` triggers loads on generation
  changes rather than only when `SessionKey` changes. Same-key failed replacements no longer retain the old
  classification or apply new frames to old rows. News/Media loading remains independent.
- **Ledger corrections:** Plan A is code-complete (device judgment only); Plan C poles/podiums/fastest laps were
  already done; the Appium interaction wording now records Android selection coverage; §T.8 Tasks 3 and 4 were
  recorded as unimplemented at audit time (core flows implemented later on 2026-12-19; see the F1DB detail section).

**Verified:** Node worker suite **31 passed** (including new Worker/collector 403 backoff tests); Telemetry
**429 passed**, Visuals **16 passed**; Windows and Android Debug builds 0 warnings/0 errors; format checks clean on
Domain/Telemetry/Visuals/tests; Android UI suite **6/6**, Windows smoke **3/3**. Ailoha captured Pit wall on Windows
and Android (`%TEMP%/f1-pitwall-ailoha/windows-pitwall.png`, `android-pitwall.png`); the forced same-key failed
replacement state was not injected on device (no test switch shipped); it is covered by the generation guard and
`SessionRunnerTests` plus review.

**Decision points (not changed without owner approval):**
1. Public/anonymous Worker access for 403 resilience vs the app-identity requirement.
2. Historical detail source: F1DB offline detail bundle (recommended for static data) vs expanded gated cache.
3. Aggregate adoption (`/v1/weekend`, `/v1/calendar`, `/v1/race`, `/v1/standings`); Weekend source/timings-only and
   §T.8 Task 3/4 core flows were subsequently implemented (see below).
4. Whether to build a Jolpica-backed Results fallback (currently deliberately left as a signpost).

## 2026-12-19 — F1DB offline detail and Weekend source label

Owner approved proceeding with the recommended 403 path. Added `f1db-archive-detail.json.gz` to the pinned F1DB
generator (same v2026.23.0 release, 1,161 races, 682,850 bytes gzip): each race carries classification, qualifying and
pit-stop rows with attribution. `RaceArchiveDetails` loads the embedded asset, validates shape/references, and
`RaceDetailViewModel` prefers the bundle for covered season/date lookups before OpenF1 cache or Jolpica. Seeded
Archive rows therefore open classification, qualifying and pit stops without the direct endpoints that answer 403;
the page shows `Data: F1DB` / `CC BY 4.0` when the bundle supplied the detail. The generator rejects missing drivers
or empty results without replacing the previous asset; both candidate assets are uploaded by the manual workflow.
`RaceSelectionSnapshot` now carries timetable source/telemetry availability; Weekend status shows
`· source OpenF1` or `· source Blacktop · this timetable is timings only`.

**Verified:** generator tests 5/5; Telemetry **432 passed**; Visuals **16 passed**; Node worker tests **31 passed**;
Android UI suite **6/6**; Windows smoke **3/3**; Windows/Android Debug builds 0/0; format clean on the five non-MAUI
projects. Ailoha Android and Windows opened a seeded Archive race with 22 classified / 22 qualifying / 36 pit stops
and F1DB credit while Jolpica returned 403; screenshots under `%TEMP%/f1-pitwall-ailoha/`
(`android-race-detail.png`, `windows-archive.png`). Windows also confirmed the bundled detail is preferred over an
older cached OpenF1 classification.

**§T.8 Tasks 3/4 and Weekend flow (2026-12-19):** implemented the shared Weekend context handoff and Season split.
`WeekendPage` session rows now carry typed `WeekendSchedule`/`SessionSlot` context and a `View session results`
action (`weekend.results.<key>`), omitting it and showing `this timetable is timings only` for keyless slots.
`ResultsPage`/`ResultsViewModel` are transient and support a fixed contextual visit (`SetSessionContext` /
`LoadContextAsync`) with no replay on entry; after `ReplaySelectedAsync` accepts a drawable generation it exposes
`results.replay.timing` / `results.replay.map` links to fresh contextual Timing/Map pages. Contextual Timing binds
to the accepted generation and reports `Replay replaced` instead of following a newer replay. `SeasonRound` carries
its originating `RaceWeekend`; Season rows now expose separate `Open race details` (`season.details.RR`) and
`Replay race` (`season.replay.RR`) actions, use the row's season/round rather than the picker index, and push a fresh
transient Race Detail page. Android Ailoha verified Weekend → Practice 1 contextual Results → replay → Timing → Map
(`android-weekend.png`, `android-context-results.png`); Windows verified Season → Australian GP Race Detail with F1DB
22/19/30 detail (`windows-season-race-detail.png`). Android clean-state Season had no calendar because direct Jolpica returned 403, so the Season split
device check was Windows-only; forced replaced-state/TalkBack/focus restoration remain follow-up evidence.
`tests/F1App.UITests.Android/InteractionTests.cs` also now tolerates stale elements in `Present` after transitions.
Remaining decisions are recorded in [403 handling](../research/2026-12-19-jolpica-403-handling.md); aggregate
adoption remains open.

## 2026-12-19 — Private-key acceptance checks

Read the Visual Studio user-secrets store for the app (`UserSecretsId eee7f02a-9113-48ab-ba93-a050ae3d76af`) in
memory; no value was printed, logged, or written. The store contains `PROXY_TOKEN`, `BLACKTOP_KEY`,
`JOLPICA_ALPHA_KEY`, `JOLPICA_ALPHA_KEY_DIGESTS`, `CLOUDFLARE_ACCOUNT_ID`, `CLOUDFLARE_API_TOKEN`.

- **Jolpica key:** format valid; SHA-256 of `JOLPICA_ALPHA_KEY` is present in `JOLPICA_ALPHA_KEY_DIGESTS`
  (boolean check only). `tools/private-alpha/check-worker.test.mjs` passed **6/6**.
- **Private worker:** anonymous `GET /v1/2026/calendar` → `401`; enrolled → `200` with
  `fetchedAt=2026-12-19T14:15:41.540Z`. `check-worker.mjs` therefore **failed only its freshness gate** (snapshot was
  ~249 minutes old; threshold 90 minutes), not authentication. The same enrolled key returned `200` for
  `/v1/2026/standings` (2 bodies) and `/v1/2026/23/classification` (1 body), with anonymous `401` for both.
- **Blacktop gateway:** `/health` `200`; anonymous `/v1/weekend?year=2026` `401`; authenticated
  `/f1/events?year=2026` `200` with `x-cache: HIT`. Direct provider `/v1/formula1/events?year=2026` with
  `BLACKTOP_KEY` returned `200` (`x-ratelimit-limit: 60`, remaining 59). No key was sent to logs or argv.
- No app/UI test reads these VS user secrets automatically; keyed verification is the Node preflight and the HTTP
  acceptance checks above. Snapshot freshness remains a scheduled-refresh/operational gap rather than a key problem.


## 2026-12-19 — Selected-race timetable fallback

`TimetableComposer.LoadForRaceAsync(year, raceDate, meetingKey)` now resolves a selected race with the same
OpenF1 → Blacktop precedence as the current weekend: it matches the OpenF1 season round by meeting key/race date,
and when OpenF1 refuses or has no matching round it matches a Blacktop event by its race session date (falling back
to the event date range). `RaceSelectionService` no longer calls `OpenF1WeekendLoader` directly for non-initial
selections; it carries `Source` and `TelemetryAvailable` from the resolved `WeekendTimetable`, so a Blacktop-selected
round reports `source Blacktop` and timings-only rather than falsely claiming OpenF1. Years before 2023 still resolve
to no timetable. Three composer tests cover OpenF1 selection, Blacktop fallback without telemetry, and a missing date.

**Verified:** Telemetry tests **435 passed**, Visuals **16 passed**; Windows and Android Debug builds **0 errors /
0 warnings**; format clean. No UI device check yet — the fallback path requires a configured Blacktop gateway and an
OpenF1 refusal, neither of which is set on this device.

## 2026-12-19 — Private-key recheck and gateway aggregates

At 19:08 UTC the scheduled refresh had published a fresh snapshot at `2026-12-19T18:35:09.622Z`. Re-ran the private
Worker preflight and Blacktop gateway acceptance in memory from the owner's Visual Studio user-secrets store; no
value or digest was printed.

- `verifyWorker`: **passed** — anonymous `401`, enrolled `200`, snapshot within the 90-minute gate. The earlier
  `14:15:41.540Z` failure was the six-hour refresh cadence relative to the preflight window, not a key error.
- Blacktop gateway: `/health` `200`; authenticated `/v1/weekend?year=2026` `200` (`source=OpenF1`, `x-cache: MISS`);
  `/v1/calendar?year=2026` `200` (`source=Jolpica`, `MISS`); `/v1/standings?year=2026&kind=drivers` `200`
  (`source=Jolpica`, `MISS`). Anonymous rejection and direct-provider `BLACKTOP_KEY` `200` were verified earlier.

Remaining: on-device timetable-only fallback observation when OpenF1 cannot supply a timetable.

## 2026-12-19 — Preflight freshness window aligned with schedule

Corrected the private-alpha preflight freshness gate from **90 minutes to 72 hours** in
`tools/private-alpha/check-worker.mjs`. Six-hour GitHub schedule ticks are delayed in practice (observed gaps between
successful runs reached 10.6 hours), so the old 90-minute window failed even with a healthy publisher. 72 hours matches
the Worker snapshot expiry, so any snapshot the Worker can still serve passes the preflight, while a dead scheduler
still fails with `404` once snapshots expire. Updated the Node boundary test, the private-alpha design note, the
Jolpica runbook, and the task ledger.

## 2026-12-19 — Superpowers plan audit

Audited the old Superpowers implementation checklists against the ledger. They were never maintained after execution;
none should be treated as a live todo list. Status banners were added to:
`2026-11-22-f1-look-and-feel.md` (historical; Archive row thumbnails deliberately out), `2026-12-06-fetch-result-nothing-published.md`
(implemented; iOS compile external), `2026-12-06-jolpica-alpha-cache.md` (superseded by production/private-alpha cutover),
`2026-12-06-weekend-season-navigation.md` (Tasks 1–4 core implemented; valid evidence/native-test follow-ups listed),
`2026-12-13-jolpica-private-alpha-access.md` (deployed; Play attestation deferred), and
`2026-12-13-worker-ci-deploy.md` (implemented and active). `docs/agent/tasks.md` remains the source of truth.

## 2026-12-19 — Weekend contextual Android UI smoke

Added `WeekendSessionOpensContextualResultsAndReplayLinks` to `tests/F1App.UITests.Android/InteractionTests.cs`.
It opens Weekend, taps **View session results**, asserts contextual Results opened with no replay-timing link before a
replay, taps **Replay this session**, waits for `results.replay.timing`, and presses native Back to the weekend
timetable. The full Android UI suite passed **7/7** against the emulator; Windows still has no contextual UI smoke.

## 2026-12-19 — Windows contextual UI smoke

Added `WeekendSessionOpensContextualResultsAndReplayLinks` to `tests/F1App.UITests.Windows/SmokeTests.cs`.
It opens the desktop flyout, selects Championship (Weekend), taps **View session results**, asserts no replay timing link
before replay, taps **Replay this session**, and waits for the timing link. The test needed a short settle delay before
the WinCore click; full Windows UI suite passed **4/4**.

## 2026-12-20 — Android private APK update failure

**Root cause:** the APK downloaded from private-alpha run `50595322773` was valid but could not update an installed
private alpha. Every GitHub Actions runner creates a fresh Android debug keystore, so runs had different signing
certificates (`8d8d33a8…` for 2026-12-20 vs `d93b533d…` for 2026-12-18). Android rejects an in-place update with a
different signature. The manifest also hardcoded the template package and version
(`com.companyname.f1mauiapp`, versionCode `1`, versionName `1.0`), overriding the csproj `ApplicationId` and workflow
version overrides.

**Fix:** removed the hardcoded manifest package/version so builds use `<ApplicationId>org.f1telemetry.companion</ApplicationId>`
and the workflow's `ApplicationVersion`/`ApplicationDisplayVersion`. Both `private-alpha.yml` and `release-alpha.yml`
now require the repository secrets `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` and
`ANDROID_KEY_PASSWORD`, decode the keystore to `$RUNNER_TEMP`, sign with `AndroidKeyStore=true`, and remove the
keystore afterwards. The stable signing key and password were generated locally in the ignored `.private-alpha/` folder
(`android-signing.p12`, `android-signing-password.txt`); back up both files, since losing them prevents future in-place
updates. The four repository secrets were set and verified with `gh secret list`.

**Verified locally:** a Release publish with a temporary keystore and `ApplicationVersion=123` produced
`org.f1telemetry.companion-Signed.apk`, badging `package='org.f1telemetry.companion'`, `versionCode='123'`,
`versionName='0.1.0-test.123'`, minSdk 24, ABIs `arm64-v8a`/`x86_64`, signed by the supplied certificate. One-time
migration: uninstall old `com.companyname.f1mauiapp`/runner-debug installs before installing a build with the new
package and key.

## 2026-12-20 — Master alpha Android signing failure

The four reported `release-alpha` runs (15–18) all failed in `AndroidApkSigner`, with `MSB6006: "java" exited with
code 2`. In [run 18](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50635379612), keystore preparation,
tests and the Windows package succeeded; Android artifact upload and prerelease publication did not run.
A mismatched key password or alias reproduces exit 2 locally, but the hosted log does not identify which input failed.

The repository secrets were re-uploaded at 14:31 UTC from the original `android-signing.p12` pair. The earlier local
`dotnet publish` probe used the separate `f1app-android.p12` key and did not verify the repository pair. A subsequent
Windows `apksigner` run signed and verified an APK using the original pair: one signer, certificate SHA-256
`11ebab8afeefb4724e7aca4c291b20d383c92633ce512c64a3e211e995cbc95f`. This does not verify the Linux runner.
Owner approved one fresh run. [Run 19](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50639014421) passed
435 tests, built Android and Windows, and published [v0.1.1-alpha.19](https://github.com/aeleftheriadis/F1MauiApp/releases/tag/v0.1.1-alpha.19).
The downloaded `org.f1telemetry.companion-Signed.apk` verified with the expected fingerprint, package ID,
version code `19`, and version name `0.1.1-alpha.19`. The run verifies recovery, not which old input was wrong.
The release also attached `org.f1telemetry.companion.apk`; `apksigner verify` rejected that separate asset with
`Missing META-INF/MANIFEST.MF`. Download the `-Signed.apk`. No iOS build or device install was tested.

**Packaging follow-up:** `release-alpha.yml` now selects `out/android/**/*-Signed.apk` at upload and retains
`if-no-files-found: error`. The local glob check loaded the workflow and reproduced both failure cases: unsigned-only
matched one file and mixed output matched two. After the change unsigned-only matched none and mixed output matched
only the signed APK. The old prerelease and private-alpha workflow were not changed; no new run was triggered.

## 2026-12-20 — Track late-photo acceptance

A disposable Debug build from `49f8f90` ran the existing Track view model on Windows and the Android emulator.
A real Montréal aerial was the fixture: [2018 SkySat photograph](https://commons.wikimedia.org/wiki/File:Circuit_Gilles-Villeneuve,_May_29,_2018_SkySat_(cropped).jpg),
Planet Labs, Inc., CC BY-SA 4.0. Commons search returned HTTP 200 with `cirrussearch-too-busy-error`, so the probe
used the bytes and attribution from the successful Commons file-info and image responses. This bypassed live
search/download during the probe; it did not substitute invented art or telemetry.

After the photo was ready, the probe changed the actual Track picker to Monte Carlo on the next dispatcher turn.
It waited until generation 3 entered its outline load, held that outline, then let the generation 2 photo complete.
Both platform logs showed `busy=True`, `outline=False`, `photoSet=False`, empty photo caption and image credit,
`status=tracing Monte Carlo from its recorded lap`, and `notifications=[]`. No outline, busy, or selection event
from the stale completion reached the canvas invalidation handler. The app then received Monte Carlo's real HTTP
404 and settled without Montréal art, attribution or replay markers. The first Windows probe selected too early
(`2->2`) and was invalid; the explicit new-generation handshake fixed the probe, not the app.

Evidence under `%LOCALAPPDATA%/Temp/f1-latephoto.EvASZy`: `track-photo-result-gated.txt` and
`android-track-photo-result-gated.txt`; inspected Ailoha screenshots on each platform:
`windows-photo-after-late.png`, `android-photo-after-late.png`, `windows-photo-settled.png` and
`android-photo-settled.png`. `windows-atlas.png` separately shows the existing ended Yas Marina replay's
matching geometry and car markers; the atlas at Monte Carlo shows none.

Release verification: Telemetry 435/435, Visuals 16/16, Android and Windows builds zero warnings/errors, both
listed format checks clean. No tracked product code or provider policy was changed. A second overlapping switch
and an independently held winner lookup were not injected; the previously observed late-outline case is separate.

## 2026-12-20 — MAUI replay tick baseline

The Windows Release **Timing** section's real Pit Wall dispatcher called `PitWallViewModel.Tick` against the
recorded Yas Marina Race (`11436`), 2,464 samples and 22 classification rows. After 20 successful warm-up ticks per
phase, 128 playing ticks measured median 37.55 µs and 2,824 managed B/tick; 128 ended ticks measured 18.20 µs and
2,936 B/tick. This includes synchronous view-model work and notifications, not a rendered frame or native allocations.
The wider playing tail (414.6 µs p95 vs 47.3 µs ended) is observational, not attributed to one function or GC event.

[Baseline, probe patch and repeat commands](../../benchmarks/F1App.Benchmarks/BASELINE.md#maui-pit-wall-replay-tick--2026-12-20).
Raw CSVs are in `%LOCALAPPDATA%/Temp/f1-replaytick.OEnr8b`. Existing BenchmarkDotNet suite: 15/15 executed,
15 benchmark processes exited zero, 163.21 s total. The Telemetry suite passed 435/435 in this batch. No product
code or performance gate was changed; no claim about Android, Focus rendering or end-to-end frame time.

## 2026-12-20 — Nightmanager readiness and branch consolidation

Audited all six `[ready]` entries in [the consolidated queue](../../TODOs.md), plus the four that are still `[ready]`
on `master` but already have block reasons in the consolidated working copy. This was a readiness review, not a
Nightmanager cycle: no ticket implementation, benchmarks, builds, tests or UI evidence were run.

| TODO (active spec) | Verdict | What Nightmanager needs |
| --- | --- | --- |
| [Windows UI interaction coverage](../../specs/ready-windows-ui-interaction-coverage.md) | Environment-gated | The test-only spec already authorizes both Appium suites. Start Appium with WinCore/UiAutomator2, use an unlocked Windows desktop and boot/install the Android app. Reuse Android selectors where WinCore exposes them; prove replay with cached/recorded data where possible or document the actual limitation. |
| [Track late-photo cancellation](../../specs/ready-track-late-photo-cancellation.md) | Runnable as evidence-only; UI fix is conditional | `CircuitMapViewModel.LoadPhotoAsync` already has generation checks. First exercise a controlled late completion through a deterministic seam with the listed suites. If a user-visible fix is needed, the spec mentions Ailoha evidence but its Testing Plan does not authorize concrete two-platform steps. Do not equate late-outline evidence with late-photo proof. |
| [Replay tick benchmark](../../specs/ready-replay-tick-benchmark.md) | Conditional | The listed BenchmarkDotNet run can measure a separable part of the real tick. The benchmark project references Telemetry/Visuals, not the MAUI head, and `PitWallPage` invokes `PitWallViewModel.Tick` on an `IDispatcherTimer`. If a real portion cannot be measured headlessly, explicitly add the runtime trace/capture command and procedure to the Testing Plan; do not relabel an existing renderer benchmark as a full UI tick. |
| [Navigation residual evidence](../../specs/ready-navigation-residual-evidence.md) | Not ready for autonomous closeout | The builds/Appium suites are listed, but the remaining forced replacement, future-row zero-request, focus/scroll and two-race captures need a concrete procedure authorized by the plan. Boot both targets and keep native speech/human checks separate. |
| [Self-explanatory Gate A audit](../../specs/ready-self-explanatory-gate-a.md) | Environment-gated | The Testing Plan explicitly invokes the [Ailoha walkthrough](../deploy/ui-review-walkthrough.md). Run it on available targets and record each destination with evidence or an explicit block. Gate B remains human-only. |
| [Document OpenF1/Jolpica round-number seam](../../specs/ready-round-number-seam.md) | Ready; best unattended candidate | Existing `ArchiveRaceDetailResolverTests` already cover unique date matching, missing dates and ambiguity; `CalendarReconcilerTests` show a date join despite differing circuit names. Check what is already satisfied, then add only the missing explicit provider-round documentation/regression. No UI change is requested. |

Other entries still tagged `[ready]` on `master`: **Archive worm chart** (choose placement and authorize two-platform
Ailoha in the plan); **Normalised points toggle** (approve scoring, sprint and fastest-lap rules; authorize Ailoha);
**Session notifications** (decide Windows support; authorize Android permission and two-platform Ailoha checks);
**What-if championship calculator** (spec restored but still draft in the consolidated history; decide position entry
and scoring/sprints, then authorize Ailoha). Retain those block reasons; no spec was promoted or rewritten.

Prerequisite inspection: Appium and Ailoha executables were present, but `adb devices -l` listed no devices and
`127.0.0.1:4723/status` was not reachable. The `pixel_7_-_api_36_0` AVD exists. An unlocked desktop was not verified;
no emulator, Appium server or app was started.

Integration: all eight local `ready-*` batch refs are already ancestors of `6826949`; the corresponding published refs
had the same history. `chore/nightmanager-consolidated` points at that tip, preserving commits `d3541fc`, `b3ed41d`,
`21ca7c9` and `6826949` without a merge commit. `feature/nightmanager-tasks` was already squash-merged as PR #30
(`3e3fe29`, tree identical to `b984792`), so its changes were not merged again. `master` and source refs were kept;
the pending calculator block was carried over uncommitted. No push or branch deletion.

## 2026-12-20 — Nightmanager Windows interaction: Android gate blocked

On `ready-windows-ui-interaction-coverage` from `master` at `03d654b`, Appium 4.0.2 was listening with WinCore
and UiAutomator2 installed. The current Android Release APK (`org.f1telemetry.companion`) was installed on the
`emulator-5554` test AVD. The test fixture now targets that package instead of the legacy package; the launcher
activity was verified unchanged.

- Ran `dotnet test tests/F1App.UITests.Android/F1App.UITests.Android.csproj --no-restore` with
  `F1APP_UDID=emulator-5554`. First run: 0 passed, 7 failed, 0 skipped; exit 1. A screenshot showed Android's
  **System UI isn't responding** dialog over the app. A prior test host briefly locked a build output.
- Dismissed the dialog, confirmed the app regained focus, and reran the same command. Retry: 6 passed, 1 failed,
  0 skipped; exit 1. `WeekendSessionOpensContextualResultsAndReplayLinks` could not find the Timing link after
  requesting replay. The first screenshot also shows the Season calendar unavailable with HTTP 403; it does not
  establish why the retry failed. Logs and screenshot: `%TEMP%/f1-nightmanager-ui-9epfbsy3/`.
- The branch records the fixture correction and blocker, not a completed batch. No Windows coverage was added,
  and the Windows build, suite and format checks were not run in this attempt. First determine why the current replay
  flow does not expose a Timing link; prefer a verified cached or recorded session over a live-provider dependency.

## 2026-12-20 — Navigation residual evidence on Windows and Android

Current `master` (`49f8f90`), Windows unpackaged Debug and Android Debug on `emulator-5554` with assemblies
embedded in the APK. Both MAUI builds reported 0 warnings and 0 errors. With Appium (`wincore@4.1.5`,
`uiautomator2@10.4.1`), ran the existing Windows and Android test project commands from
[the spec](../../specs/ready-navigation-residual-evidence.md#testing-plan) with `F1APP_EXE` and
`F1APP_UDID=emulator-5554`, respectively: Windows 4 passed, Android 7 passed, 0 failed/skipped. Raw logs:
`%TEMP%/tmp.JrJuXU1mTl/windows-appium.log`, `%TEMP%/tmp.b5Yl0L0Vw1/android-appium.log`.
This supersedes the earlier failing Android baseline for this build; it does not prove that provider-dependent
replay selection is deterministic or add the planned Windows interaction tests.

Ailoha screenshots and companion trees: `%TEMP%/f1-nav-evidence.GYxGFU/` (Windows agent port in
`windows-port.txt`; Android forwarded via `adb -s emulator-5554 forward tcp:11234 tcp:9233`).

| Platform and scenario | Observed result and evidence |
| --- | --- |
| Windows Season → China Race Detail → Back | `season.details.R02` opened the matching Chinese GP. `windows-season.png` and `windows-china-back.png` show the same rows at the same viewport positions. The origin was not reported focused in either tree; keyboard/Narrator restoration was not verified. |
| Windows Season → recorded Timing | China (`windows-china-timing.png`, ended with rows), Japan (`windows-japan-timing.png`, explicitly unavailable and no stale China rows; car 44 had no full outline lap), then Australia (`windows-australia-timing.png`, 22 cars with recorded samples). These are two successful recorded races plus a failed replacement in standalone Timing, not the forced replacement of a still-open contextual child. |
| Windows Weekend → Australia Race → Timing/Map → Back | `windows-context-timing.png` and `windows-context-map.png` captured the replay; each child returned to the same Australia Results (`windows-context-timing-back.png`, `windows-context-map-back.png`). Back to Weekend retained the top viewport (`windows-weekend-before.png`, `windows-context-results-back.png`); the Race row was below the fold both times and focus restoration was not measured. |
| Windows Change race from open contextual Map | Used Ailoha to set the existing Grand Prix picker's `SelectedIndex` to China, invoking the app's selection handler. The app returned to the fixed Australia Results without the old replay links (`windows-context-map-replaced.png`), rather than leaving Map open on its replaced state. No stale markers remained on screen, but this did not prove the still-open Map guard. |
| Android Season | `android-season-provider-403.png` shows no calendar and explicit HTTP 403. Current APK was updated in place without clearing app data; the earlier clean-state 403 is recorded in the Tasks 3/4 findings. Android Season Race Detail and its two-race replay route remain blocked on calendar availability. |
| Android Weekend → Abu Dhabi Practice 1 → Timing/Map → Back | `android-context-timing-settled.png` shows recorded rows; `android-context-map-settled.png` shows recorded car markers. Using one native Android Back at a time returned each child to the same Results (`android-context-timing-back.png`, `android-context-map-back-settled.png`) and Results to the Practice 1 row (`android-context-results-back.png`). Compare with `android-weekend-before.png`: the origin stayed in view. An earlier rapid Ailoha back sequence left More on screen; the settled native path above was verified separately. TalkBack focus/speech was not exercised. |

Still open: future-row reason and zero-request check, forced replacement while contextual Timing/Map stays open,
Android Season two-race replay, and native focus/speech on both platforms.
No app source changed and no simulated telemetry was used.

## 2026-12-20 — Gate A: first-screen comprehension

Audited the [15 destinations](../../specs/ready-self-explanatory-gate-a.md) at the initial viewport, without
scrolling the destination itself. Windows unpackaged Debug, dark, 1424×745 capture; Android Debug on
`emulator-5554`, light, 411 dp at 1.0× and a second pass at 360 dp / 1.3×. The emulator size and font scale
were restored. More is a phone destination; Windows uses the flyout, so its More cell is not applicable.
No alternate providers or fixtures were injected. **W/O/N** are what it shows, origin of data, and next action;
`+` means answered above the fold (intro and immediately visible controls/status), `–` means not stated or not
applicable. The intro or state needs to answer at least two; an explicit provider refusal does not establish that
populated data works.

Raw PNGs and trees: `%TEMP%/f1-gate-a.CGxYI6/`. Names in the table are PNG basenames. `*-360-*` are the narrow
Android captures; `*-after-*` are after the copy fixes. Contact sheets are derived crops, not substitute captures.

| Destination | Windows W/O/N | Android W/O/N | First-screen evidence and scenario |
| --- | --- | --- | --- |
| Season | +/+/+ | +/+/– | `windows-after-season` published rounds; `android-after-season` Jolpica 403, no calendar, no false season-complete claim. |
| Pit wall | +/+/+ | +/+/+ | `windows-pit-wall` no replay selected, with Guide; `android-pit-wall` held recorded frame, Guide. |
| Archive | +/+/+ | +/+/+ | `windows-after-archive`, `android-after-archive`: intro above list, F1DB seed credited separately from Jolpica download refusal. |
| Paddock | +/–/+ | +/–/+ | `windows-paddock`, `android-paddock`: selected race roster and driver dossier; Android standings unavailable for the sampled session. |
| More | N/A | +/–/+ | `android-after-more`: names what is in the menu and tells readers to choose a section. |
| Weekend | +/+/+ | +/+/+ | `windows-after-weekend`, `android-after-weekend`: timetable, OpenF1 credit, completed session Results action. |
| Results | +/+/+ | +/+/+ | `windows-after-results`, `android-after-results`: published Race classification and a conditional replay action. |
| Strategy | +/+/+ | +/+/+ | `windows-after-strategy`, `android-after-strategy`: published tyre stints and session choice. |
| Track | +/+/+ | +/+/+ | `windows-track-final`, `android-track`: recorded GPS and matching replay cars, plus separate Circuit atlas. |
| Compare | +/+/+ | +/+/+ | `windows-compare`: no replay selected and the next step names Results/Season; `android-compare`: two recorded speed traces with car choices. |
| Timing | +/+/– | +/+/– | `windows-after-timing`, `android-after-timing`: recorded telemetry, data source, and car numbers are not race positions. |
| Facts | +/+/+ | +/+/+ | `windows-facts-outcome`, `android-facts-outcome`: intro names the champions and Jolpica; the settled empty state explains that the provider blocked the request (HTTP 403). The duplicate footer is clipped on Android, but the main message is fully visible. Populated champions were not verified in this run. |
| News | +/+/+ | +/+/+ | `windows-news-settled`, `android-news-settled`: headline rows name their publishers; tapping opens the publisher. |
| Settings | +/–/+ | +/–/+ | `windows-after-settings`, `android-after-settings`: theme picker and optional connections; removed the hardcoded live feed count from the intro. |
| Report a problem | +/+/+ | +/+/+ | `windows-after-report-a-problem`, `android-after-report`: draft a GitHub issue; attaching a crash is opt-in. No report was sent. |

Before the fixes, Archive's list-header intro was missing from the first view on both platforms; Results described
replay but not classification; Strategy and Timing did not identify their source in the intro; Settings gave a fixed
feed count; Report implied the app log was always included. Season's Android failure said both `no calendar` and
`SEASON COMPLETE`. Archive now keeps its intro outside the scrollable list; the other changes are copy/status only.
Facts now uses the shared fetch-error wording, preserving cached rows and the original timestamp.

The narrow run kept the main intro/status text readable in the inspected captures. It surfaced pre-existing native
chrome constraints: Results and Report titles truncate and Facts' title is hidden by the toolbar at 360 dp / 1.3×;
Pit Wall's Timing tab text is clipped (`android-360-pit-wall`). These are not copy fixes or native focus/speech
verification. The original research's separate wrap-count, palette/contrast and TalkBack checks were not certified.
Gate B (five human cold reads) remains open.

Both final Debug builds completed with 0 warnings/errors (`windows-final-build.log`, `android-final-build.log`).
Telemetry: 436 passed, 0 failed/skipped (`telemetry-final.log`); `GetAsync_ExplainsAnHttpFailureWhenNothingIsCached`
checks the 403/503 copy through the service. Appium before the final Facts wording follow-up: Windows 4/4,
Android 7/7 including Archive search and segment (`windows-appium.log`, `android-appium.log`).

## 2026-12-20 — Data loading feedback discovery

`Surfaces.StatusBar` already binds a native activity indicator to a busy property. Facts uses it in the footer,
while its main empty view binds only to status text. Season has a separate inline indicator implementation;
Track has a busy property and textual circuit fallback. These are starting points, not a coverage claim. The owner
selected removal of the skeleton on terminal failure; the [design](../superpowers/specs/2026-12-20-loading-feedback-design.md)
proposes reusing existing indicators and checking every data-loading surface. No app code changed in discovery.

## 2026-12-20 — Facts loading pilot

On `feature/loading-feedback`, Facts uses the static shared placeholder when cold, replaces it with the actual
HTTP 403 on terminal refusal, and retains the current rows, Jolpica attribution, and original snapshot time on
failed refresh. Independent re-review confirmed the source/time fix. The Ailoha runner reproduced the missing
source/time on both platforms before the fix and passed afterward on Windows and Android; Android native pull
at 1.3× showed one spinner while retaining the footer. The original pilot also passed in both themes.

Commands, screenshots, and UI trees are in `.superpowers/sdd/2026-12-20-loading-feedback/task-1-report.md`
inside the feature worktree. Windows touch pull and native speech were not verified. The Android footer is
accessible, but its automatic success announcement omits source/time; track that in the final review.

## 2026-12-21 — Gate A and alpha artifact PR preflight

The residual local changes were reconciled in `fix/gate-a-and-alpha-artifacts` on top of merged PR #43
(`859448f`). Facts source/error copy, its Telemetry test, the calendar hero state, and the loader plan already
matched upstream; they were not copied over. Locked Windows and Android Debug builds succeeded, 436 Telemetry
tests passed, and the benchmark probe patch applied in check-only mode. The local YAML/filename check found
only the signed APK with mixed outputs and no match for unsigned-only; `if-no-files-found: error` stays in place.
No hosted packaging or release was triggered by this check.

Android Ailoha on the isolated `F1FactsPilot` emulator (411 dp, 1.3×, dark) verified the updated intros above the
fold in Season, Archive, More, Weekend, Results, Strategy, Timing, Settings, and Report. The seeded Archive stayed
visible with F1DB credit and the Jolpica 403; Season showed an explicit 403 and no calendar. Results was observed
while its classification was loading; native speech was not tested. See `D:/F1GatePrTest/ailoha/android-*-current.png`.
The fixed-height Archive rows still clip some secondary metadata at 1.3×, also visible in the earlier narrow capture;
row layout is outside this PR. No report was submitted or live feed enabled.

Fresh Windows Ailoha was blocked at preflight: both the candidate and a prior build with the same tree as the
merged `master` crashed in `Microsoft.UI.Xaml.dll` (`0xc000027b`) before the agent listened. The follow-up below
supersedes that launch status.

## 2026-12-21 — Windows launch recovery and replay loading feedback

Windows crash dumps unwrapped `0xc000027b` to `0x80070020` (sharing violation). After gracefully closing the
older debug window, the worktree build launched and answered Ailoha. A second concurrent launch reproduced
`0xc000027b`; a single launch succeeded again. The locked path was not isolated. No startup or provider code
changed; run one unpackaged Debug instance during verification. Check the actual Ailoha port: this build used 9233
on Windows; Android selected 9234 and was forwarded to 11265 on the host. The previously blocked Gate A screens
(Season, Archive, Weekend, Results, Strategy, Timing, Settings, Report) were captured and inspected on Windows
in `D:/F1GatePrTest/ailoha/windows-gatea-*.png`.

The `fix/replay-loading-feedback` worktree implements plan Task 3. Compare and Timing take cold progress from
replay phase/schedule resolution and reject prior generations. Timing keeps its last recorded frame at Ended.
Track Follow has inline progress without hiding usable geometry; Atlas remains independent, and no-outline stops
being busy. Pit Wall classification owns its status by request serial and generation, and News/Media show their
own feed status. Settings uses the existing feed-test busy flag, not a block on navigation or the live-feed toggle.

- Windows and Android Debug builds: zero warnings/errors (`D:/F1GatePrTest/replay-reviewed-*.log`).
  Windows regression executable: 10/10; Telemetry: 436/436; Visuals: 16/16; Windows Appium: 4/4;
  Android Appium: 7/7 (`D:/F1GatePrTest/replay-reviewed-android-appium-final.log`, about two minutes).
- Windows and Android Ailoha screenshots in `D:/F1GatePrTest/ailoha/reviewed-{windows,android}-*.png`.
  Dark mode, Android 411 dp at 1.3×. Inspected ended recorded timing/Compare and Track, switching Track to Atlas
  (markers cleared), and Pit Wall News/Media with their own feed progress. On Android News also settled to real
  headlines (`reviewed-android-news-settled.png`). Settings showed the test in progress without enabling the
  live feed; Windows settled to connected/no frames. Android was still negotiating at the 11 s capture.
- Android Appium's initial attempts had missing More/Season elements on the wrong device. A direct session probe
  returned `deviceUDID: emulator-5554` with `deviceName: emulator-5564` requested: UiAutomator2 treats that name
  as a label. The fixture now passes `F1APP_UDID` as `appium:udid`. The final run on 5564 passed all seven tests.
- Pi-lens analyzed the standalone Results executable without its project references (even `System.Object` was
  unresolved). CLI build/run with `ResultsAppBuild` supplied compiled and ran it; LSP coverage is incomplete.
- Ailoha did not exercise every cold/failed replay transition, light mode, or native screen-reader speech.
  Controlled test data stays in the test transport; UI captures used published recordings. Task 2 refresh fixtures
  and app-wide acceptance remain open.

## 2026-12-21 — Contextual navigation residual evidence

Base `f8751d9`; no production code changed. Ailoha captures and trees are under local `D:/F1GatePrTest/navigation/`.
Windows used one unpackaged Debug instance (port 9233); Android used `emulator-5564` (411 dp, 1.3×,
`adb -s emulator-5564 forward tcp:11265 tcp:9234` after the agent moved to 9234). Both were dark mode.

| Scenario | Windows | Android |
| --- | --- | --- |
| Abu Dhabi → China forced from inside a contextual child | Used **Change race** on Replay Map; the retained map cleared its outline and markers. Back → Results → Replay Timing showed **Replay replaced**, without rows. See `windows-contextual-{map,timing}*.png`. | Used **Change race** on Replay Timing (`adb -s emulator-5564 shell input tap 898 210` at 1080×2400). The retained Timing lost rows; Back → Results → Replay Map had no outline or markers. See `android-contextual-{map,timing}*.png`. |
| Contextual Back | Ailoha `ui navigate --back` returned through Results to Weekend, showing the newly selected China timetable after replacement (`windows-map-back-results.png`, `windows-back-weekend.png`). | Native Back (`adb -s emulator-5564 shell input keyevent 4`) returned both children to Results. Without changing race, China Results → Weekend retained the Sprint, Qualifying and Race viewport (`android-china-weekend-race.png`, `android-china-weekend-back-same-race.png`). |
| Two published Race recordings | Abu Dhabi `weekend.results.11436`, then China `season.replay.R02` → standalone Timing; both had 22 cars (`windows-contextual-timing.png`, `windows-china-standalone-timing.png`). | Abu Dhabi `weekend.results.11436`, then China `weekend.results.11245` through the shared race picker; both had 22 cars (`android-contextual-timing.png`, `android-china-contextual-{results,timing}.png`). This does not verify Season replay. |
| Season → Race Detail → Back | `season.details.R02` opened China. `ui focus` made the row action `IsFocused=True` before navigation and `ui prop get ... IsFocused` returned `False` after Back; the viewport stayed put. See `windows-season-focus-{before,after}.png`. Reselect the visible row to continue; no automatic focus claim. | Current install still showed no calendar and Jolpica HTTP 403 (`android-season-403.png`), consistent with the earlier clean-state check. Season Detail Back was blocked. App data was not wiped. |
| Future round | 2027 Jolpica calendar returned HTTP 403 (`windows-future-season.png`). No real future row to exercise. | Season was already provider-blocked. No real future row to exercise. |

Reproduce the forced transition after entering contextual Results: Ailoha `ui tap weekend.results.11436`, tap
**Replay this session**, then `ui tap results.replay.map` (Windows) or `ui tap results.replay.timing` (Android).
Open **Change race**, inspect the tree to find the Grand Prix picker, then use Ailoha
`ui prop set <picker-id> SelectedIndex 1` for the Chinese GP in the 2026 list. This runs the picker handler; it
changes neither telemetry nor app code. The chooser pops back to the original child. Inspect the screenshot and
then use Back to open the other replay child from the old Results.

- Source inspection only: `SeasonHubPage.OpenRaceDetailsAsync` returns with **Race details publish after the race
  starts** before resolving or selecting `RaceDetailPage`. No claim of a runtime zero-request check. Native speech
  and automatic focus restoration remain open.
- Locked Debug builds for Windows `-p:WindowsPackageType=None` and Android `-p:EmbedAssembliesIntoApk=true`:
  zero warnings/errors. Release Telemetry 436/436 and Visuals 16/16. Appium Windows 4/4 (`F1APP_EXE` set to this
  worktree build), Android 7/7 (`F1APP_UDID=emulator-5564`); see `{windows,android}-{build,appium}.log`.
- The 10-case `ResultsSelectionChecks` runner passed with `ResultsAppBuild` set to this worktree's Debug Windows
  output. `EndedContextualReplayRetainsFinalFrameUntilReplaced` now proves a populated ended child clears its row
  when a newer generation is loading. The same CLI runner in the old worktree also passed 10/10 despite the
  cached LSP missing-framework errors; no LSP result supersedes the successful compiler/run.

## 2026-12-22 — Replay tick evidence closeout

The T.8 plan owner recomputed the median, nearest-rank p95, max and median managed allocation from the two
original `pitwall-tick-{Ready,Ended}-11436.csv` captures (Yas Marina Race; 128 rows per phase). Both match the
[canonical 2026-12-20 metrics](../../benchmarks/F1App.Benchmarks/BASELINE.md#maui-pit-wall-replay-tick--2026-12-20).

- Archived `49f8f90` into a disposable directory and ran `git apply --check`, `git apply` and `git apply --reverse --check`
  against the saved probe patch. The patched copy is retained locally at `%TEMP%/f1-t8-task-2-probe.LXxEQqB6`.
- Historical suite evidence: the saved 2026-12-20 BenchmarkDotNet log (`%TEMP%/tmp.98JPvTrqDK/bdn.log`) confirms
  15 executed, all 15 processes exited zero, 163.21 s total. The separate 2026-12-19 baseline log
  (`%TEMP%/bench-all-review-fixed.log`) confirms 15 executed, all 15 processes exited zero, 174.25 s total.
- Current build: `dotnet build benchmarks/F1App.Benchmarks/F1App.Benchmarks.csproj -c Release -p:RestoreLockedMode=true`
  succeeded in the closeout worktree with zero warnings and errors (.NET SDK 11.0.101).
- Current suite runtime remains unverified: the approved closeout called for historical suite evidence and a
  current build, not a BenchmarkDotNet rerun.

These are checks of existing synchronous Windows dispatcher evidence, not a fresh app measurement, frame paint,
Android timing, or a target budget. No app, benchmark, or CI code changed.

## 2026-12-22 — Windows Season Detail Back keyboard focus

Fresh Ailoha red from `1aa0559` and green from the Season fix used the existing Windows cache for the published
2026 calendar and F1DB for the Chinese Grand Prix classification. Nothing was injected. Captures are under
`D:/F1GatePrTest/season-focus/`.

| Check | Result |
| --- | --- |
| Windows red | `season.details.R02` was focused before opening China and `IsFocused=False` after Back; the same rows stayed in place (`windows-red-{before,detail,after}.png`). |
| Windows green | Same action `IsFocused=True` before and after Back. Ailoha hit-testing found the same window rectangle `(28, 464, 121, 48)` both times; screenshots show the same viewport and focus ring (`windows-green-{before,detail,after}.png`). |
| Windows unrelated navigation | Season → Pit wall → Season did not refocus R02. Archive → published Abu Dhabi Race → Back to Archive → Season left R02 unfocused (`windows-tab-return.png`, `windows-archive-{detail,back,then-season}.png`). |
| Android | The Debug build reached Season through Ailoha on `emulator-5564`. No calendar: **provider blocked the request (HTTP 403)** (`android-season-403.png`). Season Detail and Back could not be exercised on Android. |

Season now consumes a Windows-only focus target on a pop from the exact detail page, provided the initiating
button is still attached and bound to the same row. This is keyboard-focus evidence, not Narrator or TalkBack
speech evidence. Future-round request evidence remains open.

Both Debug builds passed without warnings or errors. Telemetry 436/436, Visuals 16/16, Results selection 10/10,
and Windows Appium 4/4 passed. Android Appium could not locate even the Season/More controls: the emulator window
was covered by a `com.android.systemui` not-responding dialog (0/7; see `appium-android.log`,
`android-appium-window.log`, and `android-appium-anr.log`). This is separate from the provider refusal captured by Ailoha.

## 2026-12-22 — LOAD-2 data-loading inventory

[Task 2](../superpowers/plans/2026-12-20-loading-feedback.md#task-2-calendars-archive-lists-and-detail-pages) against
`93b9e15`, using the [loading design](../superpowers/specs/2026-12-20-loading-feedback-design.md). Feature paths are
relative to [`src/F1App.App/Features`](../../src/F1App.App/Features); shared paths are repo-relative. `*` means the matching
`Page.cs` and `ViewModel.cs` (for example, `Season/SeasonHub*`). **Status bar** means `Surfaces.StatusBar` with a busy-bound
native spinner, not a skeleton. All current behaviors are from source; device evidence is **prior** and was not rerun.

**Disposition:** **Keep** unless marked otherwise: no loading UI change identified from source, not a device pass.
**Change** marks a confirmed gap in the wiring; **Verify** marks a specific device check before deciding on a change.

| Operation / owner | Loading and settled state in source | Prior device evidence |
| --- | --- | --- |
| Season calendar (year change, appear, Refresh), `Season/SeasonHub*` | `season.loading` when cold; otherwise status bar (native pull spinner for a pull) with existing same-year rows and source/age. Switching year clears the rows and hero. No published calendar/refusal replaces the cold loader or labels the retained calendar as previous. The replay catalogue lookup shares the calendar load; its failure does not discard the calendar. | Gate A: Windows published rounds, Android 403/no calendar. |
| Season row actions, `Season/SeasonHub*` | **Replay race** uses status text (not the calendar spinner); reports no published telemetry, recorded replay ready, or the failure reason. **Open race details** just navigates to the detail loader; missing/future rounds are explained before any detail load, so no spinner there. | Windows China replay and detail open/Back; Android detail blocked by calendar 403. Future-round guard: source only. |
| Weekend timetable, `Weekend/Weekend*`; shared `src/F1App.App/Services/RaceSelectionService.cs` | `IsBusy`/status bar for schedule resolution; same-race previous timetable and source stay visible when the new schedule is unavailable. New race clears old slots; no timetable shows the selection's problem. The displayed refresh action revisits shared state, and the phase/countdown tick is local, not a network refresh. | Gate A: published timetable on both; Android same-race Back retained viewport. |
| Results timetable, `Results/Results*`; shared `src/F1App.App/Services/RaceSelectionService.cs` | Standalone resolve/Reload uses the Results busy presentation, retaining matching same-race state; missing schedule reports the selection's problem instead of loading classification. Contextual Results uses the supplied Weekend slot, not a second timetable read. | Gate A: populated Results both; timetable refresh/refusal not isolated. |
| Results classification and enrichment, `Results/Results*` | `results.loading` when cold; status bar keeps same-slot rows and identifies a retained classification on refusal/cancel. Replacement clears old rows; request serial guards late completions. No telemetry / not published / provider failure are separate outcomes. Official points, grid and overtakes share the classification load; no separate spinners. Missing official data is called out; absent grid/overtakes are omitted. | Android classification in-flight (Dec 21 preflight); Gate A published Results both. Historical `ResultsSelectionChecks` 10/10 includes replacement, cancellation and same-slot refusal at the VM level, not device coverage. |
| Results replay action, `Results/Results*` | Separate `ReplayStatus` text, so the classification stays on screen and does not spin. No telemetry or failed switch reports why; a ready drawable generation enables replay links. | Contextual navigation: published replay and replacement on both, not every failure path. |
| Strategy timetable and selected stints, `Strategy/Strategy*` | Shared selection resolution and stint load use the status bar; timetable replacement clears old rows and prompts for session. Different slot clears old strips; same-slot reread retains them and labels them previous on refusal. No timetable / no telemetry / no published stints and provider failures have status copy. | Gate A: published stints on both. Older Android unpublished example: `111-strategy-nodata.jpg`. |
| Archive initial vault read / browse, `Archive/Archive*` | **Change** — keep the status bar or native pull indicator, but suppress the premature **No races match**: the empty view binds the default `EmptyTitle` while the first vault read is pending, before any filter result is known. A settled empty vault says **The archive is empty** and offers Download. Existing/seeded rows and local records do not depend on network availability. | Seed and credit on both (Offline Archive, Gate A); initial pending-title issue identified from source. |
| Archive search, decade filter and Races/Records switch, `Archive/Archive*` | Local operations: no loader. **No races match** is correct when an already loaded vault has rows but the filters exclude them; that is not an empty vault or a pending load. | Android search/segment Appium; older filtered-empty screenshot `33-archive-no-match.jpg`. |
| Archive download / check for newer races, `Archive/Archive*` | `IsSyncing` panel shows determinate seasons/races progress; suppresses the footer and pull spinner so the same download isn't shown twice. Seeded/saved content and credit remain; only an actually empty downloading vault suppresses its empty message. On settlement show count or sync problem. | Both: seed retained after refusal (Gate A). Older Android `31-archive-syncing.jpg` / `33-archive-no-match.jpg` show download and filtered empty; not a current seeded in-flight pass. |
| Archive Records **Fill in the rest**, `Archive/Archive*` | Explicit resumable backfill, with `IsBackfilling` season/row count in the coverage panel rather than a list spinner. Existing records stay; missing classifications are stated by coverage. Rebuilds tables and reports returned problem or coverage afterward. | Older Android coverage card `61-records-coverage.jpg`; backfill in progress/refusal source only. |
| Archive row round resolution, `Archive/ArchivePage.cs` | **Verify** — known round opens detail directly; only rows without a round await date verification via `ArchiveRaceDetailResolver`. `_openingRace` guards taps but has no visible busy affordance; rows remain. Unverified round or exception stays on Archive with a status message. Check the fallback wait on device before choosing a row-local cue. | Historical Offline Archive verification cases predate the direct-round path; current fallback is source only. |
| Paddock roster, `Paddock/Paddock*` | `paddock.loading` cold, status bar with existing roster otherwise. Matching replay or published session drivers supply rows. Race change clears old roster; empty/unavailable explains why or labels same-race roster previous. | Gate A roster/dossier on both, not cold/retained refresh. |
| Paddock driver dossier, `Paddock/Paddock*` | Driver identity from the chosen row is immediate; teammate duels and championship read have a separate dossier status bar (`IsLoadingDossierData`). Roster/identity remain visible. Missing stats are omitted or labelled unavailable; the opener can use prior final standings. Optional portraits/cars do not block data; Commons lookup alone can report spinner/status, missing image or media failure. | Gate A dossier both; Windows published rank, sampled Android standings unavailable. Media fallback and stats refresh not isolated. |
| News appear / Refresh / pull, `News/News*` | Status bar unless the native pull gesture owns progress. Keeps existing headlines while fetching and labels them previous on total failure. Success without feed failures shows count (including zero) and fetch time; partial failure with headlines shows count and failed feeds, not fetch time. Opening a headline is a browser action, not an app data load. | Gate A settled headlines both; no controlled refresh/refusal on News. |
| Race Picker list and selection, `Races/RacePickerPage.cs`; shared `src/F1App.App/Services/RaceSelectionService.cs` | `racepicker.loading` while options are cold; empty index or exception ends the placeholder with text. Season filtering is local. Choosing a race keeps the options and says **Selecting…** rather than spinning the list; pops after resolution and destination owns no-timetable status, while an exception stays in the picker. | Picker used to change race on both (Contextual navigation); cold, empty index and chooser error source only. |
| Race Detail classification, qualifying and pit stops, `Races/RaceDetail*` | Main `IsBusy` status bar; matches bundled F1DB, cached OpenF1 or Jolpica data to the race. Load clears the old detail, not a retained refresh; no selection, date mismatch and fetch failure have status. Optional qualifying/pit stops share the detail load; missing sections state unavailable/not published without a second spinner. | Season focus: Windows F1DB China detail; Android Season entry blocked. Historical Archive detail open on both does not establish current cold/refusal UI. |
| Race Detail weather, `Races/RaceDetail*` | **Verify** — Jolpica detail publishes live-bound rows before awaiting OpenF1 conditions. Main busy ends; Weather says **reading conditions** without a second spinner. The pit-stop note is a snapshot (see correction below). Bundled/cached detail says weather is not included; no publication/refusal/restriction is reported in Weather. Check on device that rows render while conditions are pending and when the note appears. | Source only for these loading states. |
| Race Detail **Build lap chart**, `Races/RaceDetail*` | `IsBuildingChart` section status bar with page progress; explicit action because the cold read is paged. Race detail stays; successful chart/cached result reused, no plot on no publication/failure, and action available again. | Source only for loading UI; earlier lap-chart probes measured payload/cache, not UI. |
| Facts — Standings tables, `Facts/Standings*` | `IsBusy` status bar for driver/team tables; retain same-season rows and label them previous on failure, clear on season change. Row counts or not-published/provider reason settle the load. | Older Android populated `112-standings-rows.jpg`; current transitions source only. |
| Facts — Standings **Load non-finishes** (causes), `Facts/Standings*` | `IsLoadingCauses` section status bar for explicit paged read; tables stay visible, populated causes reused, year change clears causes and invalidates late work. Empty/not published/failure stays in section status. | Source only for loading UI; earlier cause probe was not a device check. |
| Facts — Pit Stops, `Facts/PitStopLeaders*` | `IsBusy` status bar with race count progress; retain same-season rows/label previous on failure; year change clears board. Settles to board, no timed stops, or provider reason. | Older Android cold/progress and populated `97-pit-loading.jpg` / `98-pit-leaders.jpg`; current failed refresh source only. |
| Facts — Regulations, `Facts/Regulations*` | `IsBusy` status bar on appear/Refresh; retains previously grouped FIA links on provider failure; count (including zero) or refusal/not published in status. Opening a PDF is a browser action, no app loader. | Older Android populated `109-regulations.jpg`; current transitions source only. |
| Facts — Driver Career profile, `Facts/DriverCareer*` | `IsBusy` profile status bar; select clears old facts/results. No driver/not published/fetch outcome in profile status; titles local from cache. | Source only for loading UI. |
| Facts — Driver Career **Load career results**, `Facts/DriverCareer*` | On-demand `IsLoadingResults` section status bar with page count; profile stays, populated results reused, empty/failure in results status. | Source only for loading UI; earlier probes measured result volume, not view states. |
| Facts — Team Career, `Facts/TeamCareer*` | `IsBusy` status bar for identity/lineage; select clears old facts. Missing team, no published record or fetch failure in status; titles from local champions cache, no separate wait indicator. | Source only for loading UI; earlier lineage probe did not exercise the view. |
| Facts — Circuit Record venue and winner history, `Facts/CircuitRecord*` | Venue `IsBusy` status bar for date-resolved identity; select clears prior facts/winners. No circuit or venue fetch failure ends that section. Winner history starts after venue success with its own `IsLoadingWinners` status bar; keeps venue facts and reports winner count, no publication or failure locally. | Source only for loading UI; earlier Silverstone data probe was not a device check. |

**Correction from independent review:** The initial inventory incorrectly said that Race Detail's classification,
qualifying, and pit-stop rows were snapshots that waited for weather. `RaceDetailPage.Section` attaches the observable
collections with `BindableLayout.SetItemsSource`, and `RaceDetailViewModel.LoadAsync` fills them before awaiting conditions.
The pit-stop *note* is passed by value at build time, so it can lag behind the rows until the rebuild. This establishes
source ordering, not what either device paints while weather is pending.

Controlled Task 2 cold, populated same-selection refresh, unpublished/refused results, in-flight Archive seed/download,
and settled zero-match cases remain open on Windows and Android. Prior captures do not cover all transitions. Task 1 Facts
pilot and Task 3 replay/Pit Wall/Track/Settings have their own evidence above; static More/Report and local actions need no loaders.

## 2026-12-25 — Remaining work sweep

Branch `work/combined-remaining-worktrees` (uncommitted working tree). Nightmanager queue items were inventoried under
`.superpowers/sdd/2026-12-25-remaining-sweep/` and implemented in eight reviewed tasks:

- **Track stale guards** — page/view-model generation guards; managed stale-outline regression passes. Page-level
  runtime evidence and Ailoha remain open.
- **Race Detail position changes** — on-demand OpenF1 full position series for 2023+ races; no invented samples.
- **Archive normalised points** — OFFICIAL/NORMALISED switch over cached Grand Prix classifications; 25-18-15-12-10-8-6-4-2-1,
  no fastest-lap point, sprints excluded, no network or official mutation.
- **Paddock season profile** — three cached-data axes (classified finishes, top-10 points-finish rate,
  position-minus-grid delta); missing axes omitted, no invented overtaking data.
- **Session notifications** — Android opt-in 15-minute reminders from the loaded timetable with permission/restore
  handling and pure calculator tests; Windows documented unsupported in the unpackaged build.
- **What-if championship calculator** — Standings opens a Simulated transient page over cached remaining Grand Prix
  rounds with numeric positions, blank=unassigned, reset and cached-only calendar; no write-back.
- **Windows UI interaction coverage** — three WinCore flows and six test-only AutomationIds compile in both UI projects;
  execution blocked on Appium/isolated desktop and emulator.
- **Loading-feedback reconciliation** — proved the final Task 2 Ailoha timeout came from the pre-fix fixture timetable lacking
  a Race session slot (not an app defect); added full-row and single-spinner regression checks. Live Ailoha and Task 4
  app-wide acceptance remain open.
- **Stint matrix decision** — Strategy remains the single home; no Archive matrix.

**Verification (2026-12-25 final sweep):** Telemetry 525/525 passed; Visuals 27/27 passed; Windows Release and Android
Release app builds 0 errors/0 warnings; Windows and Android UI test projects build 0 errors/0 warnings; `dotnet format
--verify-no-changes` passed for Domain, Telemetry, Visuals, Telemetry.Tests, Visuals.Tests, and both UI test projects;
`git diff --check` clean; no staged files. `ResultsSelectionChecks` passed 25/27 locally: the new
`FactsCachedRefreshKeepsFullRealizedRowsAndSource` and all Track/Results checks passed, while
`ArchiveFailedInitialReadCanRecoverOnRetry` and `ArchiveDownloadKeepsSeedRowsAndReportsProgressAndRefusal` failed with the
pre-existing runner-environment `SQLitePCL.raw.SetProvider()` limitation (not caused by this sweep).

**Blocked, not claimed as passed:** Windows/Android Ailoha screenshots and screen-reader checks for the new/changed
surfaces; Android device permission, delivery and restore checks for session notifications; Windows UI suite execution
(Appium `127.0.0.1:4723/status` unreachable and no approved isolated desktop); Android UI suite execution (`adb devices -l`
empty); Task 4 loading-feedback app-wide acceptance; live timing capture until a real live session; owner/hosted/device
items already listed in `TODOs.md`. Review verdicts: Task 1 PASS with notes, Task 2 PASS with notes, Task 3 PASS with notes,
Task 4 PASS with notes, Task 5 compliant/good, Task 6 compliant/good, Task 7 OK with notes (execution blocked), Task 8 OK
with notes. A leftover untracked `tests/F1App.UITests.Windows/__pycache__/` from Python verification is ignored by the
added `.gitignore` pattern and was not deleted (repository deletion approval rule).

## 2026-12-25 — Ledger and future-round guard reconciliation

Detached worktree `wave-ledger-navigation` based on `0a9b403`; documentation and one small test seam, no device or
Ailoha run.

- **Round-number seam:** existing `CalendarReconciler` remarks on `CalendarMatch`/`CalendarReconciler` state that
  OpenF1 and Jolpica rounds are independent and joined only by UTC race date, with `MeetingKey` distinct from
  Jolpica's `Round`. `CalendarReconcilerTests.Reconcile_MatchesOnDateNotOnNameOrMeetingKey` pins a wrong-date
  candidate whose round equals the meeting key and an unmatched meeting; `ArchiveRaceDetailResolverTests` covers the
  unique-date, ambiguous, missing and refused resolutions. `specs/ready-round-number-seam.md` was reconciled as done
  from those existing code comments/tests; no provider or UI behavior changed.
- **Gate A ledger:** the existing 2026-12-20/2026-12-21 findings already cover all 15 Android and 14 Windows
  destinations (More is phone-only), the copy fixes and the eight previously blocked Windows screens. The Gate A
  spec's status and checkboxes were reconciled against that evidence with no new Ailoha run; Gate B (five human cold
  reads) remains open.
- **Future-round guard:** extracted the pre-navigation checks from `SeasonHubPage.OpenRaceDetailsAsync` into
  `SeasonHubViewModel.TryOpenRaceDetailsAsync`, with the page's existing detail-open work passed as a callback. No
  behavior change: a missing race or a `RaceStart` after the supplied clock sets the same status and skips the
  callback; a started race runs the same page selection and push. `tests/ResultsSelectionChecks/Program.cs` adds
  `SeasonFutureRaceDetailsShowReasonAndDoNotOpen`, proving a future row reports `Race details publish after the race
  starts.` and never invokes the detail opener (zero detail opens/requests), a started row invokes it once, and a
  missing row reports its reason. This is a local deterministic check, not a device trace or Ailoha capture;
  `specs/ready-navigation-residual-evidence.md` keeps origin focus/scroll, Android Season Detail Back, device
  future-row capture and native Narrator/TalkBack open.

**Local verification (2026-12-25):** Telemetry 525/525 passed; Windows and Android Debug and Release app builds
completed with 0 errors / 0 warnings; `ResultsSelectionChecks` passed 26/28 with the new check passing and the two
pre-existing `SQLitePCL.raw.SetProvider()` Archive failures; `dotnet format --verify-no-changes` passed for Telemetry,
Telemetry.Tests and ResultsSelectionChecks; `git diff --check` clean; no staged files.

## 2026-12-25 — Post-merge follow-up wave

After PR #52 merged to `master` at `0a9b403`, six parallel subagents (five workers plus a read-only audit) completed
the remaining locally actionable follow-ups in detached worktrees; changes were applied to the master working tree
(uncommitted here; no GUI/device/live-provider run):

- **Archive/Paddock:** `NormalisedPoints.Ranks` now owns the shared displayed-rank logic (ArchiveViewModel just reads it),
  with `Ranks_EqualPointsShareARankAndTheNextTotalTakesItsRowPosition` covering 43,43,30 → 1,1,3 and empty input;
  Paddock constants renamed to `GridToFinishDelta*`. Telemetry suite now 526/526.
- **Session notifications:** `SessionNotificationCoordinator.RefreshStatus()` re-reads `CheckPermission()` from
  `SettingsPage.OnAppearing` via `SettingsViewModel.RefreshSessionNotificationsStatus()` without prompting, scheduling or
  fetching; denied/OS-disabled/permission-restored states update the status.
- **Loading feedback:** `FactsLoadingUiChecks.py` wraps the held single-spinner assertion in `wait_for`; the Facts test
  transport clears its hold latch after the held refusal and proves a second load is reusable; plan wording corrected to
  status-bar refresh indicator.
- **Windows UI selectors:** `InteractionTests` uses WinCore `windows:getValue` and `windows:setFocus`/`expand`/`keys` with
  guarded fallbacks; flyout destination lookup prefers list items over page titles; probe helpers zero implicit wait and
  restore it in `finally`; segment cleanup restores RACES and window size best-effort.
- **Ledger/navigation:** round-number seam and Gate A specs reconciled to existing evidence; `SeasonHubViewModel.TryOpenRaceDetailsAsync`
  extracted with `SeasonFutureRaceDetailsShowReasonAndDoNotOpen` proving future rows show a reason and open zero detail pages;
  device focus/Season-Back/native-speech gates remain open.
- **Local reconciliation:** `SQLitePCL.Batteries_V2.Init()` at `ResultsSelectionChecks` startup (plus existing app-output
  `SQLitePCLRaw.*` references in the check csproj) fixes the two Archive failures; `DefaultSessionResolver` remark and
  ADR-007 fallback wording corrected to latest-finished → most-recent-completed → no replay; current BenchmarkDotNet short
  suite rerun on `0a9b403` executed **15/15, 0 errors, exit 0, 184.93 s** (allocations identical; `WriteThenReadHit` noisy
  at 11,721.1 µs vs 5,044.2 µs baseline, SQLite file I/O), recorded in `benchmarks/F1App.Benchmarks/BASELINE.md` and the
  replay-tick spec.

**Correction:** the earlier 25/27 and 26/28 `ResultsSelectionChecks` counts in this file were the pre-fix runner
limitation; after the SQLitePCL initialization above, the final run passes **28/28**.

**Final verification (2026-12-25 post-merge wave):** Telemetry 526/526 passed; Visuals 27/27 passed;
`ResultsSelectionChecks` 28/28 passed; Windows Release and Android Release app builds 0 errors / 0 warnings; Windows and
Android UI test projects build 0 errors / 0 warnings; `dotnet format --verify-no-changes` clean for Domain, Telemetry,
Visuals, Telemetry.Tests, Visuals.Tests and both UI test projects; `git diff --check` clean; no staged files.

**Still externally blocked, not claimed passed:** Windows/Android Ailoha screenshots and screen-reader checks; Android
notification permission/delivery/restore device checks; Windows/Android UI suite execution (Appium/isolated desktop and
emulator unavailable); origin focus/scroll, Android Season Detail Back and native Narrator/TalkBack; Task 4 app-wide
loading acceptance; live timing capture; owner/hosted/device decisions listed in `TODOs.md`.

## 2026-12-25 — Android verification (emulator-5554, Debug APK)

Detached worktree `wave-android-verify` at `5fb1e1b`; no source or test edits, no commit/push, no staged files.
Host emulator AVD `pixel_7_-_api_36_0` (`emulator-5554`, boot completed) and Appium 4.0.2 on `127.0.0.1:4723`
were already running and were left running; emulator/Appium were not restarted. Evidence directory:
`%TEMP%/f1-android-evidence/` (`C:/Users/eleft/AppData/Local/Temp/f1-android-evidence/`). Ailoha CLI worked for
`ui screenshot`, `ui navigate` and `ui status`, while `ui query` returned empty and `ui tree` timed out on this
Android app; screen interaction used `adb shell uiautomator dump` plus `adb shell input tap`.

### Build and Android UI suite

- Commands: `export ANDROID_HOME='C:/Program Files (x86)/Android/android-sdk'`;
  `dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -p:EmbedAssembliesIntoApk=true -t:Install`;
  `adb -s emulator-5554 forward tcp:9233 tcp:9233`; app launched with `adb shell monkey -p org.f1telemetry.companion -c android.intent.category.LAUNCHER 1`.
  Build/install: 0 warnings, 0 errors, 4 m 45 s; package `org.f1telemetry.companion` version 0.2.1; app log
  `[Ailoha.Agent] HTTP server started on port 9233`.
- `F1APP_UDID=emulator-5554 dotnet test tests/F1App.UITests.Android/F1App.UITests.Android.csproj --logger "console;verbosity=normal"`:
  first run **6 passed, 1 failed** in 3.8 min — `WeekendSessionOpensContextualResultsAndReplayLinks` failed with
  `the accepted replay did not expose a timing link`. App logs recorded `Session 11429 was rate limited.` for
  the Weekend Practice 1 replay (OpenF1 429), not a product assertion defect; logs `uitests-first.log`.
  Rerun of the same command: **7 passed, 0 failed, 0 skipped** in 1.63 min (`uitests-rerun.log`). No test or app
  change was made. Season also showed `calendar unavailable: provider blocked the request (HTTP 403)` in this
  run, matching the earlier provider-blocked Android note.

### Ailoha Android observations

| Scenario | Observed result and evidence |
| --- | --- |
| Archive OFFICIAL/NORMALISED | Archive → RECORDS showed `classifications cover 0 of 77 seasons`, `Fill in the rest`, `F1DB v2026.23.0 · CC BY 4.0`, `1161 races`, and the official `ALL-TIME WINS · DRIVERS` record book (`archive-records-official.png`). **NORMALISED** showed the current-points/no-fastest-lap/Grand-Prix-only rule and `normalised points unavailable: no cached Grand Prix classifications · 0 of 77 seasons covered` (`archive-records-normalised-unavailable.png`). **OFFICIAL** restored the record book unchanged (`archive-records-official-back.png`). Populated totals were not observed; no network log was captured. |
| Standings What-if (simulated) | Facts → toolbar **More options** → Standings showed `loading 2026` with empty drivers/constructors tables (`standings-loading.png`, `standings-settled.png`). **What if? (simulated)** opened `Simulated what-if` with `SIMULATED WHAT-IF`, `Simulated championship — not published standings`, the rule text (blank=unassigned scores 0; sprints excluded), `2026 season · simulated`, and `Simulated unavailable: official standings unavailable for 2026: load Standings first` (`whatif-unavailable.png`). No round picker, numeric assignment, totals/deltas or reset was exercised. |
| Paddock season profile | Paddock showed Abu Dhabi Grand Prix · 2026 · 22 drivers with Lando Norris selected. The dossier showed `Season profile · 2026`, `Cached classifications: none for 2026`, and `Season profile unavailable: no cached Grand Prix classifications for 2026.`; the container accessible description repeated title, coverage and reason (`paddock-entry.png`). No populated axes or driver/race switch race was exercised. |
| Race Detail Position changes | Archive → RACES → 2026 Abu Dhabi GP (R23) → Race Detail scrolled to `POSITION CHANGES · OpenF1 2023+` with `position changes not loaded` (`archive-racedetail-position-section.png`). **Build position changes** produced a populated chart and 22-driver legend (line styles, final P, race time range and sample counts) with status `position changes: 22 drivers · 605 samples · race time 0:00–2:24:57 · OpenF1 2023+` (`archive-racedetail-position-mid.png`, `archive-racedetail-position-populated-bottom.png`, dump `archive-racedetail-position-populated.txt`). Pre-2023/401/429/empty/failed and mid-load race-switch states were not exercised. The initial Ailoha screenshot showed chart lines over legend text; after the fixed 280dp Grid canvas host was rebuilt/installed, direct adb screencap showed the chart fully above the legend with no overlap (see follow-up below), while Ailoha PNGs still served the old overlap bitmap. |
| Settings SESSION REMINDERS | Initial off state: switch off, `Session reminders are off.`, description `Session reminders, off. Session reminders are off.` (`settings-entry.png`). With `POST_NOTIFICATIONS granted=false`, toggling on raised `Allow F1MauiApp to send you notifications?` (system dialog captured via adb screencap `notifications-permission-prompt-adb.png`; Ailoha app-surface screenshot omitted the system dialog; dump `notifications-prompt-dump.txt`). Denial left switch off, status `Notification permission is not granted. Allow notifications for this app in Android settings, then turn session reminders on again.`, app alive, no app alarms (`notifications-denied.png`). After `pm grant ... POST_NOTIFICATIONS`, toggling on showed switch on and `Enabled, but no upcoming session in the loaded timetable has a reminder time still in the future.` with empty `dumpsys alarm` app list (`notifications-granted-toggle-on.png`); toggling off showed `Session reminders are off. Scheduled reminders were cancelled.` and no app alarms (`notifications-disabled.png`). `pm revoke` while enabled made Android kill the process (`Killing 8004 ... permissions revoked`); relaunch showed the persisted switch **on** with the denied-permission status (`notifications-revoked-relaunch.png`). A later prompt/deny left switch off (`notifications-denied-second.png`). No future session existed in the loaded completed Abu Dhabi weekend; no alarm was scheduled and no time was faked. Not observed: delivery, OS-level notification disablement, exact-alarm fallback, reboot/timezone restore, timetable-change removal, screen-reader notification announcement. |
| Track atlas / Race Detail entry | Track showed `Replay ended · Yas Marina Circuit Race`, `Yas Marina ... 335 GPS points ... 5 sessions`, and a **Circuit atlas** button (`track-atlas-entry.png`); tapping it showed `2026 season · 25 circuits` and the Yas Marina circuit picker with `Yas Marina, United Arab Emirates (Permanent) · 5.21 km measured · 335 GPS points · 5 sessions · race Sun 06 Dec 15:00` (`track-atlas-mode.png`). No delayed/stale completion was injected and no race was changed mid-load; no stale-guard proof is claimed. |
| Loading-feedback smoke | Facts showed `facts.loading` placeholder `Loading champions…` with the page intro visible (`facts-entry.png`, `facts-loading-again.png`) and was still in that state after ~22 s (`facts-after-wait.png`, `facts-after-wait.txt`); no second spinner was present in the dump, but the request did not settle in the observation window. Standings showed status `loading 2026` with empty tables (`standings-loading.png`, `standings-settled.png`). Full Task 4 loading-feedback acceptance is not claimed. |

Remaining blockers after this wave: Windows Ailoha and Windows UI suite execution (isolated desktop/owner profile not touched);
populated Normalised points, Paddock season profile and What-if states (device cache had 0 cached Grand Prix
classifications/standings and provider 403/loading prevented population); future-session Android reminder alarms,
delivery, OS-disabled state, exact-alarm fallback and reboot/timezone restore; Position changes unavailable/provider
error states; Track stale-guard race reproduction; full app-wide loading acceptance. Ailoha's app-window screenshot
omitting Android system dialogs and its empty `ui query`/timed-out `ui tree` should be noted for future Android
runs. The app was left running with Settings switch off and POST_NOTIFICATIONS denied; emulator and Appium remained running.

### Position-changes legend overlap re-check (2026-12-25, main checkout)

In `C:/projects/F1MauiApp` (branch `work/remaining-followups-2`, based on `5fb1e1b`), `RaceDetailPage.PositionSection`
wraps `_positionCanvas` in a fixed-height 280 `Grid`. Rebuilt/installed the Debug Android APK with
`dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -p:EmbedAssembliesIntoApk=true -t:Install`
(0 warnings, 0 errors, 1 m 56 s; package update 17:28:22) and relaunched (PID 10489). Repeated Archive → RACES →
2026 Abu Dhabi Grand Prix (R23) → Race Detail → **Build position changes**. The populated state stayed
`position changes: 22 drivers · 605 samples · race time 0:00–2:24:57 · OpenF1 2023+` with the 22-driver legend.
The UI dump places the canvas `View` at (67,814)–(1015,1549) and the legend `TextView` at (67,1560)–(1015,2068).
Direct `adb -s emulator-5554 exec-out screencap -p` screenshots (`%TEMP%/f1-android-evidence/position-fixed-adb-mid.png`,
`position-fixed-adb-bottom.png`; also the parent's `current-screencap.png`) show the chart fully above the legend
with no overlap. Ailoha CLI PNG screenshots from the same rerun (`position-fixed-populated.png`,
`position-fixed-mid-up.png`) still showed the old chart-over-legend image because Ailoha served a stale bitmap
(the parent measured the PNG md5 matching the old capture), so direct adb screencap is authoritative for this Skia
surface. Android position-changes verification stands; Windows Ailoha remains open. No other doc edits, no
commit/push; emulator left running.

## 2026-12-25 — Hosted metadata verification and blocked-decision briefs

Read-only follow-ups on `5fb1e1b`; no secrets printed, no workflow triggered, no values read:

- **GitHub Actions metadata verified (names/locations only):** `JOLPICA_ALPHA_KEY` in `private-alpha`,
  `JOLPICA_WRITER_KEY` in `jolpica-refresh`, `PRIVATE_ALPHA_AGE_RECIPIENT` and
  `JOLPICA_ACTIONS_REFRESH_ENABLED` repo variables, `CLOUDFLARE_ACCOUNT_ID`/`CLOUDFLARE_API_TOKEN` in both
  deployment environments, `SENTRY_DSN` repo secret; `JOLPICA_CACHE_ORIGIN` intentionally absent. Repo-level
  `PROXY_TOKEN`, `JOLPICA_ALPHA_KEY_DIGESTS` and duplicate repo `CLOUDFLARE_*` exist despite docs saying
  Cloudflare/owner-only — flagged for owner review, not deleted. Latest `private-alpha` run 50879808148 succeeded
  (`2026-12-21`, unexpired android/windows/enrollment artifacts); `release-alpha` 51801688733 succeeded
  (`2026-12-25`); `jolpica-refresh` 51760023561 succeeded (`2026-12-25`). Cloudflare/local values and
  authenticated/enrolled checks remain unverified.
- **Public boundary recheck:** `f1app-jolpica-cache.f1mauiapp.workers.dev/v1/2026/calendar` returned 401 anonymously; Blacktop proxy `/health` returned 200 and
  `/v1/weekend` + `/f1/events` returned 401 `unauthorized`, matching the documented anonymous boundary. Hosted
  staging/outage/stale-age/TalkBack/private-Release/quota checks remain owner-only.
- **Decision briefs prepared:** replay-only navigation already had a recorded decision (`tasks.md` Plan D: keep
  explicit unavailable states) and was reconciled in `TODOs.md`/`docs/plan.md` §D; Jolpica-backed Results fallback
  recommendation remains keep-signpost unless owner chooses optional Race-only fallback; Worker aggregate adoption
  recommendation remains direct+personal gateway until public access/identity is decided; public Worker 403 policy
  recommendation remains visible 403 + offline F1DB; production app identity needs owner choice of publisher and
  migration; exact unused-font deletion proposal is two TTFs only. These are documented for owner decision rather than
  inventing product choices. Docs corrected: `docs/plan.md` §D decision, §I deployed-gateway status, §J record-book
  heading, §S.2 Android package id (`org.f1telemetry.companion`).

## 2026-12-25 — Unblock wave: honest User-Agent, populated Android states, notifications, navigation

Branch `work/unblock-remaining` from merged `master` `1642958`; uncommitted product edit `src/F1App.App/MauiProgram.cs`.
No commit/push; emulator-5554 + Appium 4.0.2 were used and left running; evidence in
`C:/Users/eleft/AppData/Local/Temp/f1-android-evidence/` (`unblock-*.png/.xml`, `*.txt`, logs).

### Root cause and correction: Jolpica 403 was the app's spoofed User-Agent

Measured 2026-12-25: the app's `Mozilla/5.0 (Windows NT 10.0; Win64; x64) f1telemetry/0.1` agent made Jolpica's
Cloudflare challenge answer `403` for `2026.json`/`driverStandings`; the honest identifying agent
`f1telemetry/0.1 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)` returns `200` on Jolpica,
OpenF1, Wikimedia API, FIA and all 13 RSS feeds. `MauiProgram` now sends the honest UA; comment updated. This
corrects the earlier 2026-12-19 conclusion that direct Jolpica was intrinsically 403-blocked for this app; the
2026-12-19 research doc now carries a correction note. No F1DB cache seeding or invented data was used. No unit test
was added for the UA constant; `F1App.UITests.Android` passed **7/7** after the fix (rerun after a system-UI reboot;
first run was blocked by a stale system ANR dialog from the prior TalkBack probe, not a product failure).

### Populated Android states (real stored provider data)

With 2026 data loaded through the honest UA: Paddock/Standings fetched/cached 506 `season_results` rows (23 rounds,
25 drivers / 11 teams) and Season wrote 23 real `races`/`race_vault` rows. Provenance DB kept at
`%TEMP%/f1-android-evidence/f1app-mid.db`.

- **Archive NORMALISED** (`unblock-07-archive-normalised.png/.xml`): coverage `covers 1 of 77 seasons · 23 of
  1161 races · 76 seasons and 1138 races have no cached classification`; ranks 1 Antonelli 411, 2 Verstappen
  321, 3 Russell 260, 4 Hamilton 256, 5 Norris 251, 6 Leclerc 228. Cold-cache unavailable state remains recorded
  from the earlier wave.
- **Paddock Season profile** (`unblock-04-paddock-profile.png/.xml`): Kimi Antonelli, 2026, 23 races through round
  23, 23 ANT entries; `22 of 23 (95.7%)` classified finishes, `21 of 22 (95.5%)` points-finish rate, `-1.1 places`
  grid-to-finish delta over 22 classified races.
- **What-if** (`unblock-12`–`unblock-20`): Standings loaded at the real clock (25 drivers / 11 teams), then the
  emulator clock was moved while the process stayed alive to make cached 2026 rounds remain. R23 Abu Dhabi picker:
  Antonelli P1 `442 → 467 (+25)`, Verstappen P2 `341 → 359 (+18)`, partial `2 of 25`; Reset restored 0 deltas and
  `Simulated reset — projected totals match official standings; not published standings`. At 2026-11-28 09:00 UTC
  the picker showed R22 Qatar and R23 Abu Dhabi; R23 assignment `1` persisted across round switches while R22
  showed `no drivers assigned`. Caveat: official standings were fetched at the real clock before the shift; fresh
  HTTPS after the shift failed TLS `CertificateNotYetValidException` (cert notBefore 2026-12-07), so only cached
  data was used. The shift is documented as a test-clock provenance mismatch, not a claim of a final-round
  simulation at real time.

### Android session notifications (verified)

Clock moved to 2026-12-05 for real Abu Dhabi published sessions (restored after).

- Exact-alarm denied (`appops ... SCHEDULE_EXACT_ALARM deny`): switch on, fallback status, 3 `RTC_WAKEUP` alarms
  with window +54m37s/+1h/+1h for Practice 3 (10:15Z), Qualifying (13:45Z) and Race (Dec 6 12:45Z).
- Exact-alarm allowed: 3 alarms `window=0` `exactAllowReason=permission`; status 3 upcoming sessions.
- **Delivery**: at 10:15Z notification `Session reminder: Practice 3` / `Abu Dhabi Grand Prix · Practice 3 starts at
  Sat 05 Dec · 12:30 in your timezone.` (`notification-after-delivery.txt`, `unblock-29-notification-shade.png/.xml`);
  active alarms dropped to 2. Disable cancelled all active alarms.
- Changed timetable: selecting past Qatar removed all 3 alarms and showed no-upcoming-session status; returning to
  Abu Dhabi restored 3. Reboot (`BOOT_COMPLETED` ~+1m6s) restored 3 alarms with identical absolute epochs and no
  duplicates (`alarm-after-reboot2.txt`); Asia/Tokyo timezone restored identical absolute epochs in JST and was
  restored to Europe/Bucharest (`alarm-after-tz2.txt`).
- **Not observed**: OS-level notifications disabled with runtime permission still granted. On Android 16 Settings
  “All F1MauiApp notifications” revokes `POST_NOTIFICATIONS` (app killed, status permission-not-granted); AppOps UID
  ignore while granted did not flip `AreNotificationsEnabled()`. Notification screen-reader announcement not captured.

### Android navigation/TalkBack

- **Season Detail Back**: cached 2026 Season -> `season.details.R02` (Chinese GP) -> Back returned to Season with
  R01/R02 at the same bounds and no focused node in touch mode (`unblock-21-season-detail.xml`,
  `unblock-22-season-back.xml`).
- **Future-row device capture**: with cached 2026 calendar and emulator clock temporarily 2026-03-01, Season showed
  `NEXT RACE`/`IN 13d` rows; tapping Australian GP details stayed on Season and showed
  `Race details publish after the race starts.` (`unblock-23-future-season.xml`, `unblock-24-future-row-tap.xml/.png`).
- **TalkBack partial**: `TalkBackService` enabled/bound (`FEEDBACK_SPOKEN`, touch exploration true); logcat captured
  TalkBack TTS/SpeechController native utterances (`TalkBack on`, permission dialog). App-specific control utterances
  were blocked by TalkBack's own notification-permission dialog and not captured; UI accessibility descriptions for
  the new populated screens were captured in the XML dumps. Cleanup disabled accessibility/TalkBack.

### Windows blocker (verified)

A read-only probe confirmed the shell is in interactive console session 4 (`explorer.exe`/`dwm.exe`, no `LogonUI`,
1920x1080 screen capture succeeded). App storage is `FileSystem.AppDataDirectory` only; there is no app-data
environment override and Windows Known Folder API ignores redirected `LOCALAPPDATA`/`USERPROFILE` (measured). Built
Debug exe package identity is `com.companyname.f1mauiapp`; launching it would write `%LOCALAPPDATA%\User Name\...`
in the owner profile. No isolated local test account or Sandbox is available to the non-admin shell. Therefore Windows
Ailoha and `F1App.UITests.Windows` remain blocked on owner/admin creation of an isolated account or Sandbox; no
owner-profile data was touched and no Windows app was launched. Ailoha CLI on Windows also spawned a blocking
`ailoha broker start --foreground` even for `--help`; killed; direct adb/Appium used for Android instead. The
researcher brief [`docs/research/2026-12-25-isolated-windows-ui-verification.md`](../research/2026-12-25-isolated-windows-ui-verification.md) and this entry record
the prerequisites.

## 2026-12-25 — Unblock wave 2: isolated Windows lane, Android loading/navigation, both UI suites green

Branch `work/remaining-all` from `master` `3df3166`; no commit/push. Evidence:
`C:/Users/eleft/AppData/Local/Temp/f1-win-unblock-evidence/`, `f1-win-verify/`, `f1-android-evidence/`.

### Code changes

- `src/F1App.App/Services/AppDataPath.cs` moved to `src/F1App.Telemetry/AppDataPath.cs` (pure `Resolve`, Debug-only
  `F1APP_DATA_DIR` override) plus `src/F1App.App/Services/AppDataDirectory.cs`; `MauiProgram` database/logs,
  `SettingsViewModel` live-frames and `FactsLoadingFixture` now use it. Release ignores the variable. Ailoha file logging
  is disabled when the override is set because its logger otherwise uses the owner cache directory. Added
  `AppDataPathTests` (linked via Telemetry project) and removed the linked App-project copy to avoid duplicate symbols.
- `src/F1App.App/AppShell.cs`: desktop group tab now sets `Title = destination.Title` so the destination tab strip
  exposes named tabs (WinCore interaction flows need them).
- `tests/F1App.UITests.Windows/InteractionTests.cs`: flows now click the flyout group then the named destination tab;
  the replay-selection flow picks the first completed replayable session (Practice 1) rather than the previous
  entry, because Qualifying/later practices lack a drawable GPS lap.

### Windows UI/Ailoha

- Windows Appium WinCore: **7/7 passed in 29 s** (`uitests-windows-run3.log`) after two earlier failures exposed
  the outdated flyout/expand selector and the non-replayable previous-session assumption; Debug build 0 warnings/0
  errors; Telemetry seam tests pass Debug+Release; format checks clean.
- **Owner-profile caveat (recorded honestly):** the first pre-guard launch (run1) appended 482 bytes to the owner
  `%LOCALAPPDATA%\User Name\com.companyname.f1mauiapp\Cache\ailoha-logs\log-current.jsonl` via Ailoha's default
  file logger. App Data/Settings were untouched; after disabling Ailoha file logging under the override, owner
  snapshots before/after guarded launches and the full Appium run were byte-for-byte unchanged. No owner-profile
  data was deleted or rewritten.
- Windows Ailoha (Debug exe, `F1APP_DATA_DIR` temp; agent HTTP 9233; CLI not invoked): Position changes populated
  (`22 drivers · 605 samples · 0:00–2:24:57`; `f1-win-verify/rd-09-ad85e20f0152.png`), NORMALISED unavailable then
  populated after Paddock cached 506 rows (`run2-archive-normalised-populated.png`: Antonelli 411, Verstappen 321,
  Russell 260, Hamilton 256, Norris 251, Leclerc 228; OFFICIAL restore `archive-13-official-restored.png`), Paddock
  Max Verstappen populated 2026 profile (`paddock-04-max.png`: 19 of 23 classified 82.6%, 19 of 19 points-finish 100%,
  -3.1 places), What-if complete-season explicit unavailable (`run2-whatif.png`), Settings SESSION REMINDERS disabled
  unsupported state (`settings-00.png`).
- Ticket B Windows contextual Back: Timing/Map Back returned to Results with identical link bounds and Weekend row/
  CollectionView bounds preserved; native UIA focus remained `Open Navigation` rather than the exact replay link
  (screenshot focus ring on Replay; documented fallback keyboard tab/click). No Narrator speech claim.

### Android loading-feedback and Ticket B (2026-12-25)

- Android Appium suite **7/7 passed** in 1 m 30 s after a healthy boot (`2026-12-25-uitests-android.log`).
- Facts cold load settled before the first 0.6 s sample (20 real champions, cached 19:43, no `facts.loading`); cached
  refresh kept rows + compact spinner + `loading champions...` and settled after ~80–90 s paced Jolpica wall to
  cached 19:46. Season 2025 cold loading showed `season.loading`/`Loading calendar…` then settled in ~2.5 s to 2025
  24 rounds. Standings loading→settled 25 drivers/11 teams. News cold `fetching feeds`→60 headlines ~11 s; refresh
  kept rows but was not confirmed settled inside 25 s. Archive populated/empty search/records; Paddock populated
  roster/profile/unavailable championship rank; Results real unavailable states. Not exercised: Settings live-feed
  action, Race Detail/Position-changes loading (prior evidence), Archive download, News refused state.
- Ticket B Android: Weekend Practice 1 `weekend.results.11429` bounds `[88,969][456,1095]` → Results links at
  `results.replay.timing` `[42,701][1038,827]` / `results.replay.map` `[42,848][1038,974]` → Timing/Map native Back
  preserved links/bounds and active page; ended replay kept last frame/rows (`t8b-*`). No focused node in touch mode;
  no TalkBack speech claim.
- `docs/superpowers/plans/2026-12-20-loading-feedback.md` Tasks 1–3 checked off with existing evidence; Task 4 remains
  partially verified (above gaps + Windows Facts loading not captured).

### Final branch verification (2026-12-25, `work/remaining-all`)

- Telemetry: **527/527 passed**; Visuals: **27/27 passed**.
- Windows Debug build (0 warnings/0 errors) and Windows Debug Appium/WinCore: **7/7 passed** (44 s); Release builds Windows
  and Android: 0 warnings / 0 errors.
- Android Debug build/install with embedded assemblies: 0 warnings / 0 errors; Android Appium: **7/7 passed**
  (1 m 26 s).
- Seven `dotnet format --verify-no-changes` checks clean; `git diff --check` clean.

## 2026-12-25 — Unblock wave 3: Jolpica-backed Results fallback

Branch `work/jolpica-results-fallback` from `master` `aee4e0e`; uncommitted at capture.

- **Decision implemented:** Results falls back to Jolpica only when OpenF1 answers `HttpFailure 401` for a **Race**
  session. The weekend maps back to the selected `(season, round)` only when `round > 0`, the slot's UTC date/year match
  the selected race, and any shared meeting key agrees. `JolpicaRaceDetailClient.GetClassificationAsync` then fetches
  only `/{season}/{round}/results.json` (no qualifying or pit-stop requests) and verifies the returned date before use.
- **Rows:** position, driver code (published Jolpica `code`; `RaceClassificationRow.DriverCode`), constructor, and an
  official column with points, status and places when both grid/finish are numeric. OpenF1-only columns (best lap,
  sectors, gap, tyre, pit count) render as `—`; no timing value is invented. Status line reports
  `Jolpica classification · OpenF1 restricted`; the Results intro mentions the fallback source. Practice/qualifying and
  unresolvable races keep the existing OpenF1-only signpost. Archive → race detail remains the full source.
- **Tests added:** `RaceDetailClientTests.GetClassificationAsync_ReadsOnlyClassificationAndKeepsMissingSectionsEmpty`
  (plus DriverCode assertion); `ResultsSelectionChecks` cases `ResultsRestrictedRaceFallsBackToJolpicaClassification` and
  `ResultsRestrictedPracticeDoesNotFallback`. The fixture transport answers `results.json` with a two-row classification.
- **Verification:** Telemetry **528/528**, Visuals **27/27**, `ResultsSelectionChecks` **30/30**; Windows and Android
  Release builds 0 warnings / 0 errors; Windows Debug build 0 warnings / 0 errors and Windows Appium/WinCore **7/7**
  (43 s); Domain/Telemetry/Telemetry.Tests format checks clean; `git diff --check` clean.
  `ResultsSelectionChecks` requires the app output directory on `PATH` so `Microsoft.WindowsAppRuntime.dll` resolves.
- **Not exercised:** device/Ailoha fallback screenshot because an OpenF1 `401` cannot be induced without altering
  provider access; existing UI suites do not cover this branch. The Android UI suite on this branch was blocked by a
  fresh-boot `Application Not Responding: com.android.systemui` dialog covering the app (the activity was focused behind
  it; tests could not find tabs and timed out); Android Debug build/install itself succeeded 0 warnings / 0 errors.

## 2026-12-25 — Unblock wave 4: Circuit venue location map (Mapsui + OSM)

- Branch `work/circuit-location-map` from `master` `7baba2c`; planning artifacts `specs/ready-circuit-location-map.md` and
  the `TODOs.md` queue item added first. Research: `docs/research/2026-12-25-mapsui-circuit-location.md` (primary Mapsui
  sources + measured OSM request).
- **Dependency:** `Mapsui.Maui` **5.3.0** (MIT) added to central package management and `F1App.App.csproj`; restored and
  built for Windows and Android. `MapControl(RenderBackend.Software)` used because the app pins SkiaSharp 4.159.0, which
  Mapsui warns breaks the default SKGLView GPU backend.
- **Data/format:** `VenueCoordinates` in `F1App.Telemetry.Facts` validates finite WGS84 coordinates and formats invariant
  shortest round-trip values (`52.0786, -1.01694`); `CircuitRecordViewModel` exposes `Coordinates`, `HasCoordinates`,
  `CoordinatesText`, `MapActionDescription` and clears them on `Select`/reload; the venue fact row no longer rounds to F4.
- **UI:** `CircuitRecordPage` adds an explicit `circuit.open-map` **View on map** button only when coordinates exist,
  and pushes transient `CircuitLocationMapPage` (registered with `CircuitLocationMapViewModel` and route `circuit-map`).
  The page uses Mapsui OSM tiles with app User-Agent `f1telemetry/0.1 ...`, a 7-day BruTile `FileCache` under
  `FileSystem.CacheDirectory`, a red/white point marker + label at `SphericalMercator.FromLonLat`, Zoom in / Zoom out /
  Centre on pin, exact LAT/LON block, visible `© OpenStreetMap contributors` copyright link + `Surfaces.JolpicaCredit`,
  and status states driven by `TileLayer.DataChanged` (`Error` / settled). No location permission is requested.
- **Tests:** Telemetry **529/529** (new `VenueCoordinates` validation/format test); Visuals **27/27**;
  `ResultsSelectionChecks` **32/32** (new `CircuitVenueChecks`: exact coordinates/map action only with coordinates, and
  map view-model loading/ready/failure/missing states). Run the checks runner with `ResultsAppBuild` on `PATH` and
  `ResultsSelectionChecks` built with `-p:ResultsAppBuild=...` (standalone lens analysis lacks that property).
- **Runtime evidence:** Windows Debug isolated lane (`%TEMP%/f1-map-verify/map9.png`) opened Race Detail → Circuit →
  View on map for 2026 Abu Dhabi, showing Yas Marina at `24.4672, 54.6031`, rendered OSM tiles, pin/label, controls,
  attribution and `map ready · OpenStreetMap tiles`. Android Debug install (`%TEMP%/f1-map-verify-android/map.png`) opened
  Archive → 2026 British Grand Prix → Circuit → View on map, showing Silverstone at `52.0786, -1.01694` with OSM tiles,
  pin/label, controls, attribution and ready status. A fresh-boot `com.android.systemui` ANR dialog was dismissed via
  `adb shell input tap` (Wait) before the app was launched; no app failure occurred. Windows build was dark theme,
  Android screenshot was light theme; live theme toggle and offline tile-failure screenshots remain unexercised.
- **Builds/checks:** Windows and Android Release builds 0 warnings / 0 errors; Android Debug build/install 0 warnings /
  0 errors; Domain/Telemetry/Visuals/Telemetry.Tests/Visuals.Tests format checks clean; `git diff --check` clean.
  OSM tile request measured `200 image/png`, 6,788 bytes, cache headers on 2026-12-25 with the app User-Agent.

## 2026-12-26 — Latest private-alpha artifacts decrypted locally

Run `50879808148` ("Encrypted private alpha", master, dispatched 2026-12-21T19:23:29Z, conclusion success) is the
latest and still inside the 7-day artifact window (expires 2026-12-28). All three artifacts downloaded with
`gh run download` and decrypted with the checkout's ignored `.private-alpha/age.exe` + `private-alpha.agekey`
(identity verified first against the older 2026-12-18 ciphertext) into
`~/Downloads/f1app-private-50879808148/out/`, outside the repo. Checks: APK `unzip -t` clean (48,553,066 bytes,
arm64 libs dated 2026-12-21), `F1App-private-win-x64.zip` `unzip -t` clean with `F1App.App.exe` present
(149,293,825 bytes), `jolpica-enrollment.txt` one 43-character line. Not verified: APK signer identity (no
`apksigner`/`aapt2` run) and the assembled `ApplicationDisplayVersion` inside the package.


## 2026-12-26 — Global and project agent skills refreshed

- Refreshed 191 installed global skill folders from current upstream checkouts: `dotnet/skills` `33c0c74`,
  `microsoft/azure-skills` `0d4ddd4`, `mattpocock/skills` `688f28b`, `nextlevelbuilder/ui-ux-pro-max-skill` `05005b8`,
  `microsoft/aspire-skills` `e529b60`, `herdrdev/herdr` `fc0f99a`, `cloudflare/security-audit-skill` `ff8913c`,
  `richlander/dotnet-inspect` `44c2ec7`, `microsoft/skills` `a50fc3f`. `find-skills` was updated separately through the
  Skills CLI (`vercel-labs/skills`, `6cb3668`). `pi-lens` was updated 4.8.0 -> 4.9.0; the other Pi skill bundles and git
  packages (`ponytail` `c018488`, `superpowers` `522986d`) were already current. Ailoha CLI 0.2.4 and its four MAUI project
  skills were already up to date.
- Per the owner's approval, 29 retired/renamed global folders were moved out of discovery (24 consolidated .NET testing
  skills, 2 removed experimental testing skills, `chief-of-staff` -> `ea`, `setup-pre-commit`,
  `python-appservice-deploy` -> `azure-appservice-deploy`). Installed replacements: `dotnet-test-runner`, `test-authoring`,
  `test-review`, `test-evidence`, `dotnet-testability`, `ea`, `azure-appservice-deploy`. The retired archive, old refresh
  copies, and pi-lens 4.8.0 backup were then deleted at the owner's later request; no rollback archive remains.
- Restored the 12 missing `microsoft/skills` targets under the git-ignored project `.agents/skills/` so all 12 existing
  global junctions resolve. Validation: 192 real global skill dirs and 12 links, zero content differences against current
  upstream, all 12 project targets and links resolve, 204 `SKILL.md` frontmatter checks passed, `skills check -g` clean,
  Pi standalone `find-skills`/`herdr`/`security-audit` copies match global copies, `npm outdated --json` empty for Pi npm
  packages. Skills CLI emitted a Snyk advisory on `find-skills` (overwrite/third-party metadata warnings); the diff was
  reviewed before syncing.
- Cleanup later on 2026-12-26 at the owner's request: deleted the retired/old skill archive, stale v2
  `~/.agents/skills-lock.json`, stale `~/.claude/plugins/{installed_plugins,known_marketplaces}.json` (all 34 plugin and 5
  marketplace paths were nonexistent), and the temporary refresh backup directory. Kept current
  `~/.agents/.skill-lock.json`; active counts stayed 192 real global skill dirs + 12 links and 12 restored project targets,
  and `skills check -g` stayed clean.
- Left untouched: bespoke `~/.gemini/config/skills/{dotnet-init,sec-hunter-verifier}` (adapted locally, no upstream).
  No application source or workflow files were changed by this task.

## 2026-12-26 — Reviewer regression claims: two confirmed and fixed, one not reproduced

An independent reviewer (OpenAI) read `ea8b561` and gave a BLOCK verdict on two P1 claims. Each was reproduced
with a failing check before any fix; the remaining OpenAI workers then stopped on a subscription usage limit,
so the controller finished the checks in-session.

- **Facts partial refresh (confirmed, fixed).** `JolpicaFactsClient` returns the seasons that answered and drops
  the recorded HTTP failure whenever one season succeeds; `ChampionsService` then replaced the cached list and
  `SqliteFactsCache.WriteChampionsAsync` deleted the rows. Red: a 20-season cache refreshed with 19 refusals
  became one season, in memory and on disk. Fix: rows for seasons the provider refused are kept, the list keeps
  the age of its oldest row (so a partly refused refresh stays stale and is retried), the disk copy keeps the same
  age, and the status reads `showing cached champions · 1 of 20 seasons refreshed`. A cold partial fetch is unchanged
  (`showing 1 of 20 seasons`). `SqliteFactsCache.ReadChampionsAsync(CancellationToken)` is a new overload that
  returns rows of any age with their fetch time. Tests:
  `GetAsync_PartialRefreshKeepsCachedChampionsAndTheirAgeInMemoryAndOnDisk`,
  `GetAsync_PartialRefreshKeepsStaleChampionsPersistedByAnEarlierRun`. Not surfaced: the HTTP reason of the
  refused seasons (the client's result type cannot carry it beside a partial list).
- **Track atlas after a refused catalogue (partly confirmed, fixed).** `CircuitMapViewModel.LoadSeasonAsync` on
  failure already kept the picker, selection, outline and facts; what was missing is the loading-feedback rule
  that a still-visible earlier result is named separately from the failed refresh. Red:
  `TrackCatalogueRefusalKeepsTheLoadedCircuitAndNamesIt` (`tests/ResultsSelectionChecks`). Fix: status reads
  `showing the previously loaded circuit · <reason>` when an outline is on screen, unchanged otherwise.
- **Map tiles failure-then-idle (not reproduced).** Read Mapsui `5.3.0` source (`Mapsui.Tiling/Fetcher/TileFetchPlanner.cs`,
  `Mapsui.Tiling/Layers/TileLayer.cs`): `DataChanged` is raised once per completed tile with that tile's exception,
  and `CircuitLocationMapPage` reports `map ready` only for an error-free completion. No fix made. Unverified at
  runtime: the offline/airplane-mode tile-failure capture stays open.

Verification: Telemetry **531/531** (was 529), `dotnet format --verify-no-changes` clean for the two Telemetry
projects, Windows Debug app build 0 warnings/0 errors, `ResultsSelectionChecks` **39/39** (38 existing plus the
new Track check; run from the app output directory because the runner needs `Microsoft.WindowsAppRuntime.dll`
beside it); Android Debug build 0 warnings/0 errors). Not verified on a device: neither state can be induced on Windows or Android without a provider
refusal (OpenF1 `401` only during a live session; a partial Jolpica refusal cannot be forced), so the Ailoha
evidence for the two new status strings is open. The reviewer's P2 items (narrower Follow/Atlas race with
disposal, Results return focus, loading Task 4) are unchanged and open.

## 2026-12-26 — Microsoft Spec Kit Pi integration and Nightmanager removed

- Removed the Pi extension `npm:nightmanager` with `pi remove`; the settings entry and package directory are gone. No
  project Nightmanager docs, queue entries or historical findings were changed.
- Installed `specify-cli==1.5.1` from PyPI into the Python 3.15 user site (`%APPDATA%\Python\Python315\Scripts`) and
  added that directory to the User PATH. `specify --version` resolves from a refreshed user environment; new shells
  pick it up. Upstream latest release checked as `v1.5.1` (2026-12-15).
- Initialized the repository with `specify init --here --force --integration pi --script py --non-interactive`. It
  created 28 files under `.specify/` and 9 prompts under `.pi/prompts/speckit.*.md`; `.specify/integration.json` selects
  `pi` with Python scripts. `specify integration status` reports OK, with 0 modified, missing, invalid or unchecked
  managed files. No existing tracked project file was modified; both directories are added in the setup PR. The generated
  `.specify/memory/constitution.md` is still the placeholder template, so the first Spec Kit action should be
  `/speckit.constitution`; no feature spec, plan or task was generated.
- `find-skills` search for MAUI/.NET performance/C#/Azure DevOps returned current official matches already installed
  (`dotnet/skills` MAUI and .NET specialists); the third-party Spec Kit skill list was redundant with the official CLI
  setup, so no additional skills were installed.

## 2026-12-26 — Spec Kit feature 001: remaining local follow-ups

Spec: `specs/001-remaining-follow-ups/spec.md`; plan: `specs/001-remaining-follow-ups/plan.md`; branch
`001-remaining-follow-ups`. Constitution `.specify/memory/constitution.md` 1.0.0 written from `AGENTS.md` and the ADRs.

- **Track page (P1).** `TrackMapPage` now advances its load generation on both mode switches and in `Dispose`, so
  a Follow or Atlas load still in flight when the mode changes or the page is disposed cannot later set a status,
  invalidate the canvas or reach the picker; the header rebuild is wrapped so a failed rebuild reports a status
  instead of throwing out of a click handler. Check: Windows UI `SwitchingTrackModeAndReturningLeavesThePageUsable`
  (atlas -> follow -> leave -> return). The out-of-order completion and disposal-before-release scenarios cannot be
  produced from the UI harness; they are covered at view-model level by the existing managed Track checks and at
  page level by source review only.
- **Results return focus (P2).** `ResultsPage` remembers which replay link opened Timing or the map and, on Windows,
  refocuses it when the reader pops back to Results (same pattern as `SeasonHubPage`). Check: Windows UI
  `OpeningATimingReplayAndGoingBackReturnsToResults` (open Timing, Back, Results link present). The focused element
  itself could not be read from the harness (the driver's focus attribute was not usable), so the focus claim rests
  on the shared, previously observed Season Hub pattern.
- **Loading acceptance (P3): not run.** `FactsLoadingUiChecks.py` needs the Python Appium client, which is not
  installed in this machine's Python 3.15, and the Android build for the walkthrough was not repeated. Both themes,
  Android 1.3x text and the cold/refused/cached refresh states remain unverified for this feature.

Verification on `001-remaining-follow-ups`: Windows UI suite **9/9** (7 existing + 2 new; the first launch of the
app under a fresh `F1APP_DATA_DIR` can outlast the driver's 12 s window search and fails with "Failed to locate
window of the app"; a second run on the warmed folder passes), `ResultsSelectionChecks` **39/39**, Telemetry
**531/531**, Visuals **27/27**, Windows Debug build 0 warnings/0 errors, Android Debug build 0 warnings/0 errors
(after making the Results focus field Windows-only, which the Android build had rejected as an unused field).
Appium 4.0.2 was started locally for the run (`appium --relaxed-security`, default base path; Git Bash rewrites a
`--base-path /wd/hub` argument into a Windows path, so do not pass it from Git Bash).

### Correction and Windows loading run — 2026-12-26

**Correction:** the two entries above said the loading walkthrough was not run because
`FactsLoadingUiChecks.py` needs "the Python Appium client". That was wrong: the script imports only the Python
standard library (`urllib` for Ailoha's HTTP API, `subprocess` for the `ailoha` CLI and `adb`) and never needed
a Python Appium package. The owner pointed this out; the entry below records the run it unblocked.

- **Windows, fixture build (`-p:FactsLoadingUiTest=true`, separate `--artifacts-path`, package
  `org.f1telemetry.factsuitest`).** The build needed its own `dotnet restore --locked-mode --artifacts-path` first.
  The started app's Ailoha agent listened on `127.0.0.1:9233` (not the documented 11233; the port was read from
  `netstat`). Run: `py tests/F1App.UITests.Windows/FactsLoadingUiChecks.py --port 9233 --output <dir>`; exit 0.
  - `PASS FactsColdLoadReplacesSkeletonWithProviderFailure`: the skeleton is shown while the cold request is held
    and replaced by the real refusal with Refresh reachable.
  - `PASS FactsRefreshKeepsCachedChampionsVisible (source Jolpica · cached Sat 26 Dec · 19:34)`: a successful
    retry fills three leading rows; a held refresh keeps them with one compact indicator; a refused refresh keeps
    the rows, drops the indicator, says `showing cached champions · ...` and keeps the original timestamp.
  - Captures (five states, JSON tree and PNG each) in a temp folder created by `mktemp`, not kept in the repo.
- **Still open for story 3:** Android run of the same walkthrough (emulator-5576 is up), both themes, and Android
  1.3x text.

### Follow-up on the two unverified items — 2026-12-26 (evening)

- **Results return focus, now measured on Windows.** The earlier note said the focused element could not be read;
  the Wincore driver exposes the UIA property `HasKeyboardFocus` on the element. The test now asserts it directly on
  the Timing link after Back: with the focus restore, `HasKeyboardFocus='True'`; with `origin.Link.Focus()` removed
  and the app rebuilt, the same test fails with `HasKeyboardFocus='false'` (red), then passes again restored. The
  guarded attribute read from the morning was removed; the previous claim "focus rests on the Season Hub pattern"
  is superseded by this measurement. Windows UI suite: **9/9**.
- **Android UI suite for these changes: run.** Built the Debug APK with embedded assemblies from the branch
  (`-p:EmbedAssembliesIntoApk=true`, 0 warnings/0 errors), installed it on `emulator-5576` (the emulator running
  today, not 5554) and ran `F1APP_UDID=emulator-5576 dotnet test tests/F1App.UITests.Android`: **7/7 passed**
  (3 SmokeTests, 4 InteractionTests). The Android Track page does not use the Windows-only focus code; the shared
  `TrackMapPage` generation guards are compiled and exercised by the existing Track atlas flow.

## 2026-12-26 — Spec Kit feature 002: Android loading acceptance in both themes and at 1.3x

Spec: `specs/002-loading-acceptance-completion/spec.md`; branch `002-loading-acceptance-completion` from `2315094`.
Fixture APK built from the branch (`-p:FactsLoadingUiTest=true -p:EmbedAssembliesIntoApk=true`, separate
`--artifacts-path` with its own locked restore; package `org.f1telemetry.factsuitest`) and installed on
`emulator-5576`. The main app was running on agent port 9233, so the fixture process took 9234; the port was read
from logcat filtered to the fixture's pid. `FactsLoadingUiChecks.py --serial emulator-5576 --port <port>`:

- **Light (default):** exit 0, both checks passed (`FactsColdLoadReplacesSkeletonWithProviderFailure`,
  `FactsRefreshKeepsCachedChampionsVisible (source Jolpica · cached Sat 26 Dec · 20:23)`).
- **Dark** (`adb shell cmd uimode night yes`): exit 0, both checks passed; the cold-refusal capture is dark with
  the refusal and Refresh visible.
- **1.3x text** (`settings put system font_scale 1.3`, night off): exit 0, both checks passed; the cached-refused
  capture shows the rows wrapped and the status line in full (`showing cached champions · champions unavailable:
  provider blocked the request (HTTP 403) · source Jolpica · cached Sat 26 Dec · 20:25`), not clipped.
- Emulator restored afterwards (`font_scale` 1.0, night mode no), fixture app uninstalled, forwards removed.

**Track page-level race: not made deterministic.** `TrackMapPage` cannot be constructed in the managed check
runner (no page is constructed there, and the app assembly grants no internals); the out-of-order completion and
disposal-before-release scenarios cannot be produced from the Appium harness either. What covers them: the
view-model checks in `CircuitMapViewModelSeasonChecks` (stale outline failure, stale catalogue success/refusal/
agreement/next-season) and the Windows UI flow `SwitchingTrackModeAndReturningLeavesThePageUsable` (atlas, follow,
leave, return still usable). The page itself invalidates `_loadGeneration` on both mode switches and in `Dispose`.

## 2026-12-26 — Spec Kit feature 003: venue map acceptance on Android

Spec: `specs/003-venue-map-acceptance/spec.md`; branch `003-venue-map-acceptance` from `817dee6`. Debug APK built
from the branch and installed on `emulator-5576`; the main app's Ailoha agent on 9233 was driven with the `ailoha`
CLI and its HTTP tree. Screenshots via `adb exec-out screencap -p` (the reliable path for the Skia canvas).

- **Reached the map** through Archive → search "British" → 2026 British Grand Prix → Race toolbar `Circuit` →
  `circuit.open-map`; ready status `map ready · OpenStreetMap tiles`, Silverstone `52.0786, -1.01694`.
- **Controls and gesture:** `Zoom in` zoomed (capture differs), `Zoom out` restored, `Centre on pin` recentred after
  a pan; an `input swipe` inside the map moved the view. Pinch-zoom was not exercised (no multitouch gesture tool
  here).
- **Live theme switch:** zoomed in, then `adb shell cmd uimode night yes` while the map page was open: the page
  turned dark, the same zoomed map stayed, controls/coordinates/status unchanged; `night no` returned to the light
  page with the same view. No app exception in logcat or `files/logs/app.log` (only a pre-existing Glide warning
  that the `Circuit` ToolbarItem icon name is not an image file).
- **Offline tile failure:** went back to the Circuit page, removed `cache/osm-tiles`, enabled airplane mode and
  reopened the map. Status read `map tiles unavailable — showing published coordinates only (Connection failure)`;
  the map area was empty (no invented tiles), the pin/label, exact LAT/LON, attribution and controls stayed
  visible. Airplane mode off and tapping `Zoom in` brought tiles back and status returned to
  `map ready · OpenStreetMap tiles`. Emulator restored (airplane off, night mode no).
- **Not verified in this run:** pinch-zoom, copyright-link activation, Windows live theme switch or offline
  capture, keyboard focus, screen reader, large text. Those boxes stay unchecked in
  `specs/ready-circuit-location-map.md` with the updated notes.

No production code changed, so the existing suites were not re-run.

## 2026-12-26 — Spec Kit feature 004: device fixture unblocks Position changes states (and finds a retry bug)

Spec: `specs/004-device-fixture-unblock/spec.md`; branch `004-device-fixture-unblock`. Also added the later UI/UX
review task as draft `specs/005-ui-ux-review/spec.md` (in `TODOs.md` as `[draft]`).

- **Debug fixture:** `-p:DeviceUiFixture=true` (Debug only) defines `DEVICE_UI_FIXTURE`, sets package id
  `org.f1telemetry.devicefixture`, and gives the shared `HttpClient` a `DeviceHttpFixture` handler. Requests whose
  URL contains a line of `files/device-fixture/rules.txt` are held until `hold/rule<n>-<round>.reply` is written
  (`status`, `body`, `retryAfterSeconds`, `networkError`); all other requests pass through to the real provider.
  Normal builds compile none of it.
- **Harness:** `tests/F1App.UITests.Windows/PositionChartFixtureChecks.py` drives the emulator with `uiautomator dump`
  bounds, `adb shell input tap`, and `run-as` fixture files; `pm clear` gives a cold app each run. Six checks on
  `emulator-5554` passed (captures and UI text in `%TEMP%/f1-posfixture-out-*`):
  - pre-2023 (2022 British GP): `position changes unavailable: OpenF1 position data begins in 2023`, no request;
  - 401: `OpenF1 restricts anonymous access while a session is live ...`;
  - 500: `position changes unavailable: Internal Server Error`;
  - empty `[]`: `position changes unavailable: no position samples`;
  - mid-load switch (held first race, second race real load): second chart `position changes: 22 drivers · 445
    samples · race time 0:00–2:28:47 · OpenF1 2023+`; the late 401 reply to the held first race disturbed nothing;
  - 429 with Retry-After 60: `position changes unavailable: rate limited; retry in 60s`.
- **Real bug found and fixed:** with the fixture answering 500, the app showed `position changes unavailable:
  InvalidOperationException`. `OpenF1Client.GetArrayAsync` built one `HttpRequestMessage` and let Polly's retry
  re-send it, which throws "The request message was already sent" on the first 5xx retry — so every OpenF1 5xx
  failure surfaced as a type name instead of the provider failure. Fixed by creating the request per attempt.
  New `OpenF1ClientRetryTests` (two tests) failed first with that exception, then passed; Telemetry now 533/533.
- **Stale plan boxes reconciled:** `docs/superpowers/plans/2026-12-13-worker-ci-deploy.md` six boxes ticked
  (`node --test tools/cloudflare/deploy-worker.test.mjs` 17/17 passed; workflow/dispatch present);
  `2026-12-06-jolpica-alpha-cache.md` pin-display box ticked (`FetchStatusTests` 12/12 passed) with the rollback and
  100-request comparison boxes left open and noted; `2026-12-20-loading-feedback.md` Task 4 note updated (Facts
  walkthrough passed on both platforms per features 002/003; other surfaces and native speech remain open).
- **Not unblocked:** Track stale-guard race on device (the same fixture can hold `/v1/location`; a valid outline
  reply needs recording — left for the next pass); truly external items (live session, physical phone, macOS,
  owner decisions, native speech) remain blocked in `TODOs.md`.

Verification: normal Windows and Android Debug builds 0 warnings/0 errors; Telemetry 533/533; Visuals 27/27;
`ResultsSelectionChecks` 39/39; `dotnet format --verify-no-changes` clean for the two Telemetry projects;
`git diff --check` clean.


## 2026-12-27 — Spec Kit feature 005: UI/UX review and research

Research and findings only; no product code changed. Report: `docs/research/2026-12-27-ui-ux-review.md`.
Screenshots in `%TEMP%\f1-review-2026-12-27\` (Android 1080x2400 @420dpi light+dark; Windows 1424x745 @96dpi dark).
Scope resolved with owner: all nine screens + pushed detail pages, both platforms, existing Ailoha walkthrough
plus heuristic checklist and cited research, deliverables research/findings only, open accessibility items linked
not blocking.

- Walked Weekend, Timing, Track, Results, Strategy, Compare, Facts (+ Standings, Pit stops, Regulations), News,
  Settings, plus phone tabs (Season, Pit wall, Archive, Paddock, More) and Race detail. Captured loading states
  (Facts skeleton, Pit stops/Regulations/News blank-bottom status), an Android error state and both Android
  themes; theme picker exercised (Follow system -> Dark -> dark Season/Pit wall/Settings).
- Highest-impact observations: phone Results clips two-digit ranks (`0 BEA`, `1 COL`) and hides S1-S3/TYRE/PIT
  that Windows shows; Android Paddock stacks all 22 full dossiers (no master-detail); Compare distinguishes cars
  only by red vs green with no y-axis values and legend only in a tiny footer; Track markers/labels overlap at
  the start line; Facts error shows raw `HttpRequestException`; Pit stops/Regulations/News load as blank screens
  with tiny bottom-left progress text; Windows fonts are ~10-11px in many places (below the 12/14px Windows
  ramp) and several layouts stay phone-stretched to 1392px (Timing table uses ~350px of 1424px); `Change race`
  appears on Archive/Facts/News/Settings; phone More and Windows flyout use different group vocabularies.
- Measurements: Android buttons/rows 48dp and bottom tabs 56dp (meets Material/WCAG target guidance); Windows
  tabs 44px, toggles 40px; palette contrast contract in `Palette.cs` documents >=4.5:1 text contrast.
- Research sources cited: WCAG 2.2 (1.4.1 use of colour, 1.4.3 contrast, 2.5.8 target size), Material 3
  touch targets 48dp and typography roles, Microsoft Windows typography (14/12px minimum, 12/16, 14/20, 18/24),
  NN/g response times (0.1/1/10s), NN/g mobile tables and progressive disclosure.
- Prioritised list R1-R10 in the report with suggested follow-up split (006 tables/data parity, 007 chart &
  colour accessibility, 008 progressive disclosure, 009 design tokens/desktop density, 010 loading/error states).
  No follow-up spec created; owner decides next.
- Not verified: native TalkBack/Narrator speech, Gate B, Android 1.3x text, Windows light theme, iOS, Android
  populated News (loading capture only); Windows Shell tab sync after Ailoha direct route navigation noted as
  possible follow-up, not confirmed as a user-path defect.


## 2026-12-27 — UI/UX fixes from feature 005 implemented ("Fix everything")

Owner asked to fix everything after the 005 review. All R1–R10 fixes were applied on branch `005-ui-ux-review`
(no commit/PR instruction was given; changes left in the working tree). Corrected earlier claim: Android Paddock
was one dossier + roster list (not 22 stacked dossiers); the defect was the dossier sitting above the driver picker.

- **Shared failures:** `FetchStatus.DescribeException` maps TaskCanceled/Timeout/HttpRequestException to plain
  reasons; 45 raw exception-type status strings in `src/F1App.App` replaced. `FetchStatusTests` 13/13; Telemetry 534/534.
- **Results:** rank moved to its own column after the team rule; two-digit ranks no longer clipped; phone now keeps
  S1–S3/TYRE/PIT/OFFICIAL in a second line (main row single-line); desktop controls capped left; Reload in overflow.
  Verified on emulator rows 16–22 and Windows; new managed check in `Program.cs` (40/40 checks pass).
- **Charts:** Compare traces now solid red vs dashed cyan with Left/Right labels, legend beside pickers, 0–360 y-axis
  labels, mid x tick, density-scaled margins, no duplicate footer; Track two-pass markers then labels with 42-slot
  collision spiral, leader lines and pills; Strategy compound legend + lap axis + full-width desktop bars. Compare
  golden updated with F1APP_APPROVE_GOLDENS=1; Visuals 27/27.
- **Paddock:** phone driver picker above dossier (shows "#1 · NOR"), definitions behind "How this is calculated",
  desktop selected-row highlight, portrait 120dp phone. Verified emulator + Windows.
- **Navigation/context:** Windows flyout groups now Live + This race / The lap / Records / Elsewhere (same words as
  phone More); `Change race` excluded from Archive/Facts/Standings/Pit stops/Regulations/News/Settings/Report and
  Facts detail pages. Verified UIA on Windows: absent on Settings/Archive/Facts, present on Results/Compare/Strategy.
- **Polish:** Weekend status badge + title H1; Season hero 84dp phone + neutral SEASON COMPLETE + compact year;
  duplicate page headings removed from Standings/Pit stops/Regulations; Settings teal ON / reminders switch off when
  permission missing / 760dp column; Archive hides empty on-this-day and repeated years; News/Pit stops/Regulations
  loading placeholders; Race Detail Circuit in overflow and auto-width name column; Track raw 9px labels removed.
- **Verification:** Windows and Android Debug builds 0 warnings/0 errors; Telemetry 534, Visuals 27, managed 40/40;
  `dotnet format --verify-no-changes` clean for Telemetry/Visuals/tests/App; UI screenshots in
  `%TEMP%\f1-review-2026-12-27-fixed\` (Android dark+1.3x, Windows dark+light, Paddock picker, Results ranks,
  Compare/Track/Strategy, Settings). Version bump to 0.4.7 prepared; branch uncommitted awaiting instruction.
