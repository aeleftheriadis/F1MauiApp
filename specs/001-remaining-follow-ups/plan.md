# Implementation Plan: Remaining local follow-ups

**Branch**: `001-remaining-follow-ups` | **Spec**: [spec.md](spec.md) | **Date**: 2026-12-26

## Summary

Close the three locally actionable stories of the spec: make the Track page ignore work that was outstanding
when its mode changed or the page was disposed (P1), return keyboard focus on Results to the replay link that
opened a child page on Windows (P2), and record the app-wide loading acceptance run on both platforms (P3).

## Technical Context

- .NET 11, .NET MAUI, C# only. Pages are built in code; no XAML (constitution: Technology Constraints).
- Track page state lives in `TrackMapPage` (`_loadGeneration`, `_expectedGeneration`, `_disposed`, `_atlasMode`)
  and its view model `CircuitMapViewModel` (`_selectionGeneration`).
- The Season Hub already restores focus after a Back on Windows (`SeasonHubPage.OnNavigatedTo`, `#if WINDOWS`).
  Results copies that pattern.
- Device checks: Windows UI tests (`tests/F1App.UITests.Windows`, WinCore Appium session), Android emulator
  with adb and Ailoha, managed checks in `tests/ResultsSelectionChecks`.

## Constitution Check

- Principle IV (current work wins): story 1 is this principle applied to the page's own loads.
- Principle V (a fix ships with a check that failed first): story 1 and story 2 are covered by managed or UI
  checks where a seam allows; states that cannot be produced are recorded as unverified with the reason.
- Principle II and the blocked-item rule: story 3 records what it finds; it does not simulate a state.

## Project Structure

### Documentation (this feature)

- `specs/001-remaining-follow-ups/spec.md` (exists), `plan.md` (this file), `tasks.md` (next step)
- `docs/agent/findings.md`: evidence per platform. `docs/agent/tasks.md`: status.

### Source Code (repository root)

- `src/F1App.App/Features/TrackMap/TrackMapPage.cs`: invalidate `_loadGeneration` on mode change and in
  `Dispose`; guard the header rebuild.
- `src/F1App.App/Features/Results/ResultsPage.cs`: remember the replay link, restore focus on return (Windows).
- `tests/F1App.UITests.Windows/InteractionTests.cs`: one Track mode-switch flow; one Results open-and-return flow.

## Tasks

1. Track page: bump `_loadGeneration` in `Dispose` and in both mode-switch handlers; wrap the rebuild in
   `BuildContent` calls with a status-setting catch. Build Windows Debug.
2. Results page: store the activated replay button before `PushAsync`; in `OnNavigatedTo` (Windows) refocus it
   when the reader popped back to Results and it is still the same, visible and enabled.
3. Windows UI tests: add `TrackModeSwitchAndReturnKeepsThePageUsable` and
   `OpeningAReplayAndGoingBackReturnsToResults`; run the suite with an isolated `F1APP_DATA_DIR`.
4. Loading run (story 3): run `FactsLoadingUiChecks.py` only where its Python Appium client is installed;
   otherwise record the blocker. Capture both themes and Android 1.3x where Ailoha is available.
5. Verification: Windows and Android Debug builds, Telemetry and Visuals tests, `ResultsSelectionChecks`,
   `dotnet format --verify-no-changes` on the three non-MAUI projects. Update findings and tasks.

## Complexity Tracking

None: no new type, dependency or configuration is introduced.
