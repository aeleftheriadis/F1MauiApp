# Implementation Plan: Loading acceptance completion and Track page race

**Branch**: `002-loading-acceptance-completion` | **Spec**: [spec.md](spec.md) | **Date**: 2026-12-26

## Summary

Run the loading walkthrough on Android against the fixture build, repeat it in dark, light and 1.3x text, and
cover or justify the page-level Track mode-switch race.

## Technical Context

- Android fixture build: `-p:FactsLoadingUiTest=true -p:EmbedAssembliesIntoApk=true`, package
  `org.f1telemetry.factsuitest`, isolated from the main app.
- The walkthrough script reads the agent port; on Android the port is in logcat and is forwarded with
  `adb forward tcp:<port> tcp:<port>`.
- Theme: system dark mode via `adb shell cmd uimode night yes|no` if the app follows the system; otherwise the app's
  Settings theme control. Font scale: `adb shell settings put system font_scale 1.3`, restored afterwards.
- Track page: `TrackMapPage` guards `_loadGeneration`; no page-level test seam exists outside the MAUI app runtime
  unless the check can construct the page. The managed checks cover the view model.

## Constitution Check

- Principle II: only real states; a live-session refusal text is recorded as that state.
- Principle V: checks first where a seam exists; where not, the reason is recorded.

## Project Structure

### Documentation

- `specs/002-loading-acceptance-completion/spec.md`, `plan.md`, `tasks.md`
- `docs/agent/findings.md`, `docs/agent/tasks.md`

### Source Code

- No production change expected unless the theme/large-text run finds clipping.

## Tasks

1. Build the Android fixture APK from this branch and install on `emulator-5576`.
2. Launch it, read the agent port from logcat, forward it, run `FactsLoadingUiChecks.py --serial ... --port ...`
   in the default (light) theme; record result and captures.
3. Repeat with system dark mode on.
4. Repeat with font scale 1.3 (and dark off), check the status text in the UI tree and inspect captures for clipping.
5. Restore font scale and theme on the emulator.
6. Track page race: attempt a deterministic page-level check; if the page cannot be constructed in the harness,
   record the reason and what is covered (view-model managed checks plus the Windows UI mode-switch flow).
7. Update findings and tasks; run the suites only if production code changed.

## Complexity Tracking

None.
