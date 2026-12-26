# Weekend and Season Navigation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: use `superpowers:subagent-driven-development` or `superpowers:executing-plans` after plan approval. Track steps below. One owner per worktree. No staging, commits, pushes or file deletion without explicit authorization.

**Goal:** A fan can open the selected race or session, explicitly replay published data, and return to the original selection without confusing a request, a replay, or a failure.

**Architecture:** Keep Shell roots and the one shared runner. Contextual visits push fresh instances of the existing screens; use typed calendar context for Results/Race detail and a generation-bound read of recorded data for Timing/Map. Finish replay-state correctness before exposing the new links.

**Tech Stack:** .NET 11, C# 15, MAUI Shell/WinUI/Android, xUnit/VSTest, existing Appium and ADB, BenchmarkDotNet.

**Spec:** [Approved Weekend and Season design](../specs/2026-12-06-weekend-season-navigation-design.md). Evidence: [baseline and pilot](../../research/2026-12-06-replay-navigation-baseline.md).

> **Status (2026-12-19): Tasks 1–4 core flows implemented.** Contextual Weekend → Results → replay-link smoke added on Android (suite 7/7) and Windows (suite 4/4). Checkboxes below are historical and not maintained.
>
> **2026-12-25:** [Forced replacement and two-race replay](../../agent/findings.md#2026-12-21--contextual-navigation-residual-evidence),
> [controlled late photo](../../../specs/ready-track-late-photo-cancellation.md) and [Windows dispatcher tick](../../../specs/ready-replay-tick-benchmark.md) are verified. The tick probe did not measure frame paint.
> Season Detail Back is verified on both platforms. See [A–E outcomes](2026-12-22-t8-navigation-acceptance.md#closeout) for contextual focus, future-row traces and speech still open. Track page-level race verification is separate.

## Global constraints

- Before editing shared app files, finish and verify §T.1 or have the user choose a separately isolated baseline and integration order. The current §T.1 slice is partial, and both plans touch `SessionRunner`, Results, Season, Weekend and Track. Default is sequential after §T.1. Do not copy its unfinished changes, change its absence contract, or ship a half-migrated tree.
- Keep existing phone tabs, Windows flyout, root routes, provider gates, cache policy and startup default recorded-session resolution. Scope explicit replay to the new user actions. No new dependencies, provider credentials, cross-provider round mapping, parallel writers, fabricated screen data or Spec Kit scaffold.
- No new storage or retained older replay histories. Keep typed outcomes: unpublished, restricted anonymous access, throttled and failed are distinct. All animation and geometry are from published data; synthetic fixtures run only in unit tests.
- Keep root route and existing automation IDs unless an old control is actually removed. Name new actions visibly and accessibly. An iPhone release requires its own native check. Do not bundle the separate Standings defect, other four navigation journeys or Windows icon-only root tab regrouping.

## Review focus

1. Two requests for the **same OpenF1 key** still create distinct generations; old success cannot redeem a later failed request. Task 1.
2. A user arrives after the ~15 s playback; the final frame stays viewable until replaced. Context cannot follow a later replay. Tasks 1, 3.
3. Changing atlas selection from an illustrated venue to a failed venue while photo IO is in flight must not retain old art/credit or loading. Task 2.
4. A keyless published slot and a failed initial official-results read must not start a replay or be misrepresented as its failure. Task 3.
5. A Season row's displayed provider numbers or current picker index must not redirect an action from the originating race. Task 4.

---

### Task 1: Make replay readiness and snapshot identity authoritative

**2026-12-19 checkpoint:** generation state, Timing and Pit wall badge implemented; the existing readiness/error
contract remains `SwitchToAsync`, and `RequestReplayAsync` accepts a generation. The [acceptance record](../../agent/findings.md#2026-12-19--t8-replay-state-and-timing-acceptance)
includes 377 Release tests, both Debug builds and Ailoha Timing/Compare checks. Native speech rerun remains open;
Pit wall's existing classification lifetime is tracked separately.

**Files:** `src/F1App.App/Services/SessionRunner.cs`, `src/F1App.App/Services/ReplayState.cs` (new), `src/F1App.App/Features/TimingTower/{TimingTowerViewModel,TimingTowerPage}.cs`, `src/F1App.App/Features/PitWall/PitWallPage.cs` (replay badge only); tests `tests/F1App.Telemetry.Tests/SessionRunnerTests.cs` (new), `F1App.Telemetry.Tests.csproj` for test-only source links.

**Interfaces:** `SessionRunner.State : ReplayState`; immutable `ReplayState` carries `Generation : long`, `Request : SessionRequest?`, `Phase : ReplayPhase`, `Session : ReplaySession?`, `Status : string`. `ReplayPhase` values: `Idle`, `Loading`, `Ready`, `Ended`, `Unavailable`. `SwitchToAsync(SessionRequest request, CancellationToken cancellationToken) : Task<long>` returns the accepted generation, not load success; existing await-only statements remain valid. `TryReadReplay(long? expectedGeneration, Span<TelemetryFrame> frames, out ReplayState state, out int count) : bool` returns true only for a coherent drawable current generation. `null` follows the current replay for standalone readers, not for pushed screens.

- [ ] **RED:** Link only MAUI-free `SessionRunner.cs`, `DefaultSessionResolver.cs` and `ReplayState.cs` into existing telemetry tests; do not make test project reference MAUI. Use existing stub HTTP/recorded replay fixtures, time control and `TaskCompletionSource` barriers (no fixed sleeps). Assert `SwitchPublishesLoadingThenReadyAfterFirstAcceptedSample`, `EndedKeepsFinalFrame`, `SameKeyReplacementMakesPreviousGenerationUnreadable`, `FailedReplacementDoesNotReadOldFrames` and `SupersededCompletionCannotReopenOldGeneration`. An outline/success response with zero accepted frames never earns `Ready`. Assert distinct terminal copy for `NothingPublished`, restricted OpenF1, `429` and transport error using the §T.1 status contract.
- [ ] Run `dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --filter FullyQualifiedName~SessionRunnerTests`. Record initial missing-contract or behavior failure; after scaffolding, demonstrate the regression asserts fail on the old behavior rather than mistaking a fixture/setup failure for red.
- [ ] Publish an immutable state reference with `Volatile` read/write at transitions, not every frame. Keep the existing switch semaphore and stop-before-restart ordering. Assign a new generation for every accepted request, even with the same key; publish non-drawable state before clearing the store and drawable state only after the first accepted sample. Retain the final frame for `Ended`; old reads are invalid after replacement. Guard late terminal completion by captured generation. Retain legacy getters as projections for readers not touched in this task, with existing `Start()` default resolution. On disposal stop the loop and release the acquired switch semaphore before disposing it; include `DisposeAsyncStopsAndCompletes` rather than suppressing a shutdown exception in the fixture. `TryReadReplay` reads state, copies into caller span through the existing store, then verifies generation and drawable phase again; discard the copy across a switch. Don't add another per-frame lock or allocating snapshot.
- [ ] Timing renders only the coherent read. Clear rows, driver cache and optional conditions/flags on generation change or non-drawable state. Guard context completion and failure by generation, including same-key replay. Don't display driver-number ordering as official position. Replace **Live timing** and fixed “loaded” accessible description with meaningful state; remove Pit wall's unconditional LIVE/“Replay running” badge claim using the same state, without changing its layout or sections. Announce transitions, not frame cadence. Do not bypass the existing WinUI announcement guard.
- [ ] **GREEN:** Repeat the focused command, run the full telemetry suite, and build Windows. Exercise standalone startup and Timing success→failure/replacement, then confirm Compare and Pit wall still read the expected session in the existing smoke. Independently review readiness vs load completion and no stale rows before Task 2.

### Task 2: Render matching maps and settle atlas failures

**2026-12-19 checkpoint:** standalone selection and generation-bound map implemented. [Ailoha evidence](../../agent/findings.md#2026-12-19--t8-track-atlas-selection)
shows both platforms clearing the old illustration when Jeddah returns 404, and a controlled delayed outline
on Windows. Late-photo completion and tick measurement are not verified; the contextual map is not yet exposed
by a user action.

**Files:** `src/F1App.App/Features/TrackMap/CircuitMapViewModel.cs`, `TrackMapPage.cs`; `src/F1App.Visuals/` renderer unchanged unless verification demonstrates a renderer defect; `tests/F1App.UITests.Android/InteractionTests.cs` and `tests/F1App.UITests.Windows/` for visible UI checks.

**Interfaces:** `TrackMapPage.SetReplayContext(long expectedGeneration) : void` sets one immutable contextual mode before display. Uses Task 1's `SessionRunner.TryReadReplay`. Keep `CircuitMapViewModel.SelectAsync(int index, CancellationToken cancellationToken) : Task` for standalone atlas selection.

- [ ] **RED:** Record current failed atlas behavior with the pinned baseline (Melbourne → Yas Marina 404 then stale Melbourne art/credit and loading). Define native assertions: a failed outline selection after an illustrated venue clears the old art and both credits and settles instead of loading; a late previous image cannot restore them. A controlled infrastructure-only completion order should test the late-result branch without requiring a live provider race. Preserve the baseline observation as red even if that specific provider window is no longer unavailable.
- [ ] Reset outline/image/credit/winner/fact state synchronously at selection change. Cancel or ignore every stale outline, photo and auxiliary completion using the selection generation, including errors and busy/status publication. Invalidate the canvas on terminal busy/status changes, not just outline changes. Preserve source-specific valid artwork attribution. Do not introduce a new image or outline request pattern.
- [ ] In contextual mode do not load/pick the atlas; reuse its existing canvas and buffer with the loaded replay's exact `Session.Outline` and coherent frames. Use the context's own label and loaded/ended/replaced status, never an ambient fallback. Atlas browsing still works: show replay markers there only when current coherent replay, selected entry identity and the loaded outline topology are used together; otherwise show a static outline with a clear cue. No markers projected on separate atlas geometry and no matching by display name. Contextual mode doesn't need to fetch extra map geometry or media to show published points.
- [ ] **GREEN:** Recheck the failed selection and delayed completion. Build Android/Windows and verify that the standalone atlas still works independently with no replay; Task 3 completes user-driven contextual entry. Compare existing `SnapshotStoreBenchmarks` and `TrackRenderBenchmarks` before/after; measure replay render ticks and allocations for any new hot per-frame check rather than claiming none by inspection.

### Task 3: Push Weekend Results, then replay Timing or Map

**2026-12-19 checkpoint:** contextual Weekend row action, fixed contextual Results, transient Results/Timing/Map
registrations, replay generation links and generation-bound Timing implemented; Android Ailoha verified the push/replay/
Timing/Map flow. Forced replaced-state, TalkBack/focus restoration and a native UI regression test remain follow-up.

**Files:** `src/F1App.App/Features/Weekend/{WeekendViewModel,WeekendPage}.cs`, `src/F1App.App/Features/Results/{ResultsViewModel,ResultsPage}.cs`, `src/F1App.App/Features/TimingTower/{TimingTowerViewModel,TimingTowerPage}.cs`, `src/F1App.App/MauiProgram.cs`; existing Android/Windows UI tests and `docs/deploy/ui-tests.md`.

**Interfaces:** Preserve the selected `WeekendSchedule` and `SessionSlot` in the displayed `SessionRow` as typed context. `ResultsPage.SetSessionContext(WeekendSchedule schedule, SessionSlot slot) : void` sets one pre-appearance context, initializes through `ResultsViewModel.LoadContextAsync(WeekendSchedule schedule, SessionSlot slot, CancellationToken cancellationToken) : Task`. `TimingTowerPage.SetReplayContext(long expectedGeneration) : void` and Task 2's `TrackMapPage.SetReplayContext` scope the push; `ResultsViewModel.ReplaySelectedAsync(CancellationToken cancellationToken) : Task` stores the generation it requested without replacing classification status.

- [ ] **RED:** Add the contextual navigation smoke in the existing UI lanes. From Weekend choose a named qualifying action (`weekend.results.<session-key>`), assert the selected label and that no replay was requested by entry; on the standalone Results route verify the independent picker remains. Anchor the one initial read and keyless/no-attempt branches in observable request logs or deterministic existing HTTP fixtures. Baseline has no such action; a missing/blocked provider is not a valid test failure signal for action wiring. Define a native verification step for the exact Back path and origin focus for each push.
- [ ] Add **View session results** to keyed rows and a short unavailable reason to timetable-only rows. Use a typed contextual instance; when moving the six Results/Timing/Track page + view-model registrations to transient, resolve the standalone instances only once per existing `ShellContent` template lifetime and verify its original state survives a contextual visit. Preserve route IDs in `AppShell`; use real Shell `Navigation.PushAsync` with fresh resolved pages, not relative tab jumps. Review DI callers before changing lifetimes; attach state callbacks only during visible page lifetime. Do not add a generic navigation service for these direct pushes.
- [ ] Exactly one owner initializes Results. Context loads the chosen slot directly with no clock-based repick; contextual Results displays the fixed slot, standalone keeps its picker. Guard initial picker assignment from a duplicate fetch, explicit reload goes through the same selection code, and older completion cannot populate a newer slot. Cancellable page-owned classification work must not cancel an accepted replay when leaving Results. Keep classification status independent from a replay line tied to generation.
- [ ] Bind **Replay this session**, **View replay timing** (`results.replay.timing`) and **View replay map** (`results.replay.map`) to the owned request. Links show when the generation is drawable (`Ready` or `Ended`), not while loading, failed or replaced. Contextual Timing/Map show replaced if the user tab-switches, starts another replay elsewhere and returns. Under normal focus/stack callbacks restore the originating action or row; if native restoration is insufficient, keep only the origin key/index needed for explicit restoration. No silent auto-replay or auto-navigation.
- [ ] **GREEN:** Run the new native flows, the existing independent Results→Timing smoke, and verify one classification read (excluding its distinct established optional enrichments) with zero replay reads on entry. Test unpublished classification with usable replay, keyless/no request, unavailable replay, ended, replaced, and Back from both destinations. Use the final verification gate below for the real recorded path. Do not pass an absent dataset as green.

### Task 4: Split Season's race details and replay actions

**2026-12-19 checkpoint:** Season rows carry `RaceWeekend`; separate `Open race details`/`Replay race` actions, row
identity and future-detail guard implemented; Windows Ailoha verified Australian GP Race Detail. Back/focus/scroll and
Android evidence remain follow-up (Android clean calendar was 403-blocked).

**Files:** `src/F1App.App/Features/Season/{SeasonHubViewModel,SeasonHubPage}.cs`, reuse `src/F1App.App/Features/Races/RaceDetailPage.cs` without changing its `Select(int season, int round)` contract; `tests/F1App.UITests.Android/InteractionTests.cs`, Windows UI tests and device notes.

**Interfaces:** `SeasonRound` retains the originating `RaceWeekend` as `Race : RaceWeekend` alongside the existing OpenF1 replay selection (`SessionKey`, `RaceStart`, `CircuitId`); `SeasonHubViewModel.ReplayAsync(SeasonRound round, CancellationToken cancellationToken) : Task` uses the row's season, never the active picker index. Open calls transient `RaceDetailPage.Select(round.Race.Season, round.Race.Round)` before pushing.

- [ ] **RED:** From Season 2024 target British GP, assert that **Open race details** shows **2024/R12 · Silverstone · 07 Jul 2024**, then native Back returns to the same year and row. Capture active replay identity before and after the detail visit. Include a Jolpica row with a different reconciled OpenF1 round and a valid detail row without a replay key. Assert a future race triggers zero detail requests and has a visible reason. Tests that cannot obtain the necessary native data are blocked, not successful.
- [ ] Replace implicit row replay tap with two native actions. Opening uses only the Jolpica identity carried by the row; don't parse `R12`, read `YearIndex` or derive round from the OpenF1 meeting. Keep no prefetch. Compare the chosen row's original race start against the clock before opening; after start, leave publication/failure to existing Race detail reads. Expose actual replay eligibility separately; reuse Task 1 status including replaced/ended rather than saying Timing/Track follow the race after accepting the request. Keep the two actions discriminable in UI and accessibility trees.
- [ ] **GREEN:** Recheck identity, explicit replay, no replay mutation on open, future and unavailable evidence, and origin scroll/focus. Benchmark or collect frame/scroll evidence for the Season list with the two controls; don't claim unchanged scroll performance from a build. Confirm existing Archive detail route/selection is unchanged.

## Final verification and acceptance

- [ ] With the approved integration baseline, run the telemetry and visuals suites, non-MAUI format gate, Windows and Android Release builds, and relevant renderer/snapshot benchmarks. Check actual test counts and failures. Probe LSP for changed source; prefer current compiler output over stale editor errors.
- [ ] Preflight a completed anonymous qualifying session: UTC window, meeting/session keys, matching outline and two real timestamps with different marker positions. Verify classification separately, avoid provider probes that circumvent the app's rate gates, and record any unavailable gate. If Weekend cannot reach that real meeting, pin only the timetable clock in an **isolated native acceptance build** (Weekend, `TimetableComposer` and `OpenF1WeekendLoader` date decisions); do not change the root `TimeProvider` for the process. Use real data and unchanged routes, keep request-gate and playback clocks real, and verify normal current/next behavior in an unmodified build. Do not ship the test clock.
- [ ] Run the existing Appium/ADB protocol on Android then Windows, including actual pushed native Back, return focus/scroll, compact/large text and TalkBack/Narrator. Finish iPhone verification if shipping that head. Record failed conditions separately from data restrictions, including zero unexpected requests, false success, stale labels/markers and wrong turns. Include a first-time fan walkthrough before release sign-off. Link evidence in `docs/agent/findings.md` and close only verified items in `docs/agent/tasks.md` and `docs/plan.md`.
