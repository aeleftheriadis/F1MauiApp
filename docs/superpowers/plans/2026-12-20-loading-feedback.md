# Data Loading Feedback Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give every user-visible data load clear progress and a distinct settled outcome without hiding valid cached content.

**Architecture:** Add one themed cold-load presentation in `Surfaces`; mount it in the affected data region, not over navigation. Derive visibility from an operation's existing busy flag and whether it has usable content for the current selection. Replay screens consume the published replay phase and generation, not status text or new timers.

**Tech Stack:** .NET 11, C# MAUI, existing view models, xUnit, Appium, Ailoha.

**Spec:** [Loading feedback across data screens](../specs/2026-12-20-loading-feedback-design.md).

## Global Constraints

- No shimmer, invented map tracks, chart traces, rows, values, or telemetry. Decorative shapes stay out of accessibility traversal; meaningful status remains readable.
- Keep same-selection data during refresh. Never use data from the previous selection as a placeholder. Do not change provider contracts, retry policies, navigation, or replay behavior.
- Keep existing explanations for unpublished data, permissions, rate limits, and other outcomes. Retry is explicit and only offered where it can help.
- Keep unrelated working-tree changes; no commit, push, or deployment is part of this plan. No new runtime dependency.

## Review Focus

- Empty local cache plus HTTP 403: the skeleton disappears and the actual refusal remains readable (Task 1).
- A valid cached response remains after a failed refresh, but is not labeled current (Task 1).
- Rapid session replacement and Back: late completion cannot replace state for the current session or leave it busy (Tasks 2–3).
- Track atlas is open while replay data loads, or a replay has ended: an independent view or a valid final frame must not be hidden (Task 3).
- Loading with narrow or enlarged text, plus screen-reader navigation: shapes are not reading stops, the text and retry action are not clipped (Task 4).

## Task 1: Shared cold-load presentation and first screen

**Files:** `src/F1App.App/Theme/Surfaces.cs`, `src/F1App.App/Features/Facts/FactsPage.cs`, `src/F1App.App/Features/Facts/FactsViewModel.cs` if needed; tests under the existing Windows/Android UI projects and `tests/F1App.Telemetry.Tests/JolpicaFactsClientTests.cs` for changed cache behavior only.

**Interface:** `Surfaces.LoadingPlaceholder(object source, string busyPath, string loadingText, string automationId) -> View`. Host it only in an empty data region; the host supplies current content availability. `Surfaces.StatusBar` remains the compact refresh indicator where it is already used.

- [x] Add a deterministic UI check `FactsColdLoadReplacesSkeletonWithProviderFailure`: hold the facts fetch, assert visible `facts.loading` and no fabricated champions; release the 403, then assert `facts.loading` is hidden, the provider refusal is visible, and Refresh remains reachable. Use a test-side controlled transport or a debug-only fixture at the existing HTTP boundary, never fixture data in shipping builds. Verify red because no placeholder exists.
- [x] Add the themed, non-animated presentation; expose its visible loading text to accessibility, but not decorative bars. Use Facts' busy state and empty content region. Show only one progress affordance for a given action; keep the intro visible.
- [x] Verify `FactsRefreshKeepsCachedChampionsVisible`: hold a refresh with populated same-selection rows, assert existing rows remain and no cold skeleton appears; release a refusal, assert unchanged rows and a cached/failure explanation. Reuse existing service behavior if it meets this requirement.
- [x] Run the focused check again and confirm both outcomes on Windows and Android before reusing the pattern.

## Task 2: Calendars, archive, lists, and detail pages

**Files:** Pages and corresponding view models under `src/F1App.App/Features/{Season,Weekend,Results,Strategy,Archive,Paddock,News,Races,Facts}`. Change a view model only where its current busy signal or stale result ownership is insufficient.

- [x] Inventory Season calendar, Weekend timetable, Results classification, Strategy stints, Archive browsing/download/records, Paddock roster and driver detail, News, RacePicker, RaceDetail, and the six Facts children (Standings, Pit Stops, Regulations, Driver Career, Team Career and Circuit Record). Include independent requested detail loads such as driver results, standings causes and lap chart. For each, record the owner, current busy indicator, empty/error state, and whether a change is required.
- [x] Add `ResultsSelectionLoadDoesNotShowPreviousClassification` and a cancellation/replacement check: while selecting session B, assert A rows are not presented as B; cancel or replace B, then complete B late and assert the current selection's status and content remain authoritative. Verify red for each uncovered behavior before editing its owner.
- [x] Apply Task 1's placeholder in genuinely empty content regions. Reuse correctly scoped native indicators for existing progress, downloads, and optional detail actions. Avoid duplicates between content, toolbar, footer, and pull-to-refresh; leave seeded Archive data and useful same-selection cached rows visible. Do not count optional photos as blocking loads.
- [ ] Verify both targets: cold list, populated same-selection refresh, no published data, refused request, and Archive seed during download. Verify selected empty search results do not spin.

## Task 3: Replay surfaces, Pit Wall sections, and Settings actions

**Files:** the pages and view models under `src/F1App.App/Features/{TimingTower,Compare,TrackMap,PitWall,Settings}`. Read `src/F1App.App/Services/ReplayState.cs` and `RaceSelectionService.cs`; keep provider/replay transport behavior unchanged.

- [x] Add `ReplayReplacementOnlyShowsLoadingForTheCurrentGeneration`: observe loading A, switch to B, finish A late, then settle B; assert the visible loading and displayed data track B. Include an idle/no-selection path and an ended replay that keeps its final real frame. Exercise Track atlas separately from the replay tab.
- [x] Use `ReplayPhase.Loading` and existing schedule-resolution/current selection signals for Timing, Compare, Track, and replay-related Pit Wall states. Keep Track atlas, Pit Wall News/Media, and replay data independently scoped. Reuse existing progress or add an inline indicator for a user-triggered Settings feed test. More and Report remain static; local toggles or optional artwork should not block a screen.
- [x] Verify no invented rows or traces; loading stops on refusal, cancellation, and completion, and a captured ended replay stays drawn. Check Track's atlas and Pit Wall section switching on both platforms.

## Task 4: Verification and handoff

**Update 2026-12-26:** the Facts loading walkthrough passed on Windows (fixture build) and Android (light, dark,
1.3x) — see findings 2026-12-26; the other surfaces, both-platform walkthrough and native speech remain open.

**Partial (2026-12-25).** Tasks 1–3 implemented; [Task 2 review passed](../../agent/tasks.md), but the corrected
Race-slot fixture still needs a live Ailoha rerun. [Wave 2](../../agent/findings.md#2026-12-25--unblock-wave-2-isolated-windows-lane-android-loadingnavigation-both-ui-suites-green)
recorded both Appium suites at 7/7 and Android Facts settling (cold before first sample, cached refresh ~80–90 s),
plus Season, Standings, News, Archive, Paddock and Results observations. This was not the full walkthrough.
Remaining: Windows Facts loading, Settings live-feed action, Race Detail/Position loading, Archive download,
News refusal and refresh settlement, and both platforms' cold/refused/cached, theme, text-size and native speech checks.

- [ ] Run non-MAUI suites and both UI suites using [the UI runbook](../../deploy/ui-tests.md). Build Windows unpackaged Debug and Android Debug with embedded assemblies. Check changed-file diagnostics and run `git diff --check`; retain exact summaries and distinguish unavailable LSP/platform coverage from a clean result.
- [ ] Run the [Ailoha walkthrough](../../deploy/ui-review-walkthrough.md) on Windows and Android for all changed surfaces. Inspect captured cold, sunny-day, refused, and cached refresh states where applicable; check light/dark, narrow Android at 1.3×, and semantic status access. Record any blocked state or native speech not exercised.
- [ ] Put the inventory and screenshot evidence in `docs/agent/findings.md`; update `docs/agent/context.md` and `docs/agent/tasks.md` to reflect what is verified and what remains open. Leave Gate B and unrelated Gate A chrome fixes out of scope.

## Verification notes

- 2026-12-25 (Task 8 reconciliation): the Task 2 final Ailoha logs timed out before `laps-1.2` because the fixture
  timetable lacked a Race session slot; the fixture fix landed after those runs and Ailoha was not rerun (Windows
  rebuild hit a running-app DLL lock; live GUI checks hang in the current environment and no Android target is
  attached at that checkpoint). Not an app defect. See Task 4 above for subsequent review and device evidence.
- 2026-12-25 deterministic checks: `FactsCachedRefreshKeepsFullRealizedRowsAndSource` passes in
  `ResultsSelectionChecks` (final post-merge run: 28/28 after SQLitePCL startup init; earlier 25/27 was the pre-fix runner
  limitation); `FactsLoadingUiChecks.py` now compares full values of three realized rows and requires exactly one status-bar
  refresh indicator/spinner while held (wrapped in `wait_for`). Windows Debug build clean; Telemetry 525/525 (526 after the post-merge
  rank test); Visuals 27/27. No Ailoha or native speech pass is claimed.
