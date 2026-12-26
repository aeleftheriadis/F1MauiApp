# Feature Specification: Loading acceptance completion and Track page race

**Feature Branch**: `002-loading-acceptance-completion`

**Created**: 2026-12-26

**Status**: Draft

**Input**: User description: "Complete the app-wide loading acceptance on Android in both themes and at 1.3x
text, and cover the Track page-level mode-switch race"

**Scope**: the leftovers of spec 001 that could not be run from a Windows-only shell: the Android part of story 3
(the loading walkthrough), the both-themes and Android 1.3x text checks, and the page-level out-of-order completion
scenario on Track. Everything blocked in `TODOs.md` stays blocked.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Loading states hold on Android (Priority: P1)

A reader on Android sees the loading placeholder end in a real provider refusal, keeps cached champions after a
refused refresh, and sees one progress indicator, exactly as on Windows.

**Why this priority**: it is the same walkthrough already passed on Windows and only needs the Android fixture
build, the forwarded agent port and a fresh launch.

**Independent Test**: run `tests/F1App.UITests.Windows/FactsLoadingUiChecks.py --serial <emulator> --port <forwarded>`
against a fixture build of the app; both checks pass and the five captures are taken.

**Acceptance Scenarios**:

1. **Given** a fresh fixture app, **When** Facts cold-opens with the request held, **Then** the skeleton is shown
   and replaced by the real refusal with Refresh reachable.
2. **Given** cached champions, **When** the refresh is held and then refused, **Then** the rows and original
   timestamp stay, the status names the kept data, and the compact indicator stops.

---

### User Story 2 - The loading states hold in both themes and at 1.3x Android text (Priority: P2)

The same walkthrough passes with the dark and light presentation and with Android font scale 1.3; the status
lines are not clipped.

**Why this priority**: the design asks for these states, and prior runs covered them only on an older pilot.

**Independent Test**: repeat story 1 with system dark mode on and off, and with `font_scale` set to 1.3 on the
emulator, checking the captures and the visible text in the UI tree.

**Acceptance Scenarios**:

1. **Given** system dark mode on, **When** the walkthrough runs, **Then** both checks pass and the captures are dark.
2. **Given** system dark mode off, **When** it runs, **Then** both checks pass and the captures are light.
3. **Given** Android font scale 1.3, **When** the refusal and cached states are shown, **Then** the status text
   is present in the tree and not clipped in the capture.

---

### User Story 3 - A Track load that finishes out of order cannot land (Priority: P3)

A reader switches Follow -> Atlas -> Follow while the first outline request is still in flight; the first answer
must not change status, busy state or the outline. The same page disposed before the answer must not redraw.

**Why this priority**: the view model is covered by managed checks and the guards are in place; only a page-level
check is missing, and it needs a test seam the UI harness cannot produce.

**Independent Test**: a check that drives the Track page's load completions out of order (or, if the page cannot
be driven outside the app, a recorded source-level verification with the reason).

**Acceptance Scenarios**:

1. **Given** a held first outline request, **When** the user switches mode twice and the first request completes,
   **Then** the page ignores it.
2. **Given** the page is disposed with a request in flight, **When** it completes or fails, **Then** nothing is
   redrawn and no exception escapes.

### Edge Cases

- The emulator's agent port may differ per launch; read it from logcat (`Ailoha.Agent HTTP server started on port N`).
- The Android fixture package (`org.f1telemetry.factsuitest`) is separate from the main app; installing it does not
  touch the main app's data.
- A live session restricting OpenF1 would change the refusal text and is recorded as that state, not a failure.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Android fixture walkthrough MUST pass both `FactsLoadingUiChecks.py` checks on an isolated
  emulator with the current branch build.
- **FR-002**: The walkthrough MUST be recorded for dark and light system themes and for Android font scale 1.3,
  keeping captures and the visible status text for each.
- **FR-003**: Any clipping or missing text found MUST be fixed with a check that failed first, or recorded as a
  defect outside this feature with the reason.
- **FR-004**: The Track page's out-of-order completion and disposal-before-release scenarios MUST be covered by a
  deterministic check where a seam exists; where none exists the record MUST say so and what was verified instead.
- **FR-005**: Results per platform and state MUST be written to `docs/agent/findings.md` and `docs/agent/tasks.md`.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Both `FactsLoadingUiChecks.py` checks pass on the Android emulator.
- **SC-002**: Captures exist for dark, light and 1.3x text, with the status text present in each UI tree.
- **SC-003**: Track page-level race covered by a check, or its absence recorded with the reason.
- **SC-004**: No regression in the existing suites (Telemetry 531, Visuals 27, managed checks 39, Windows UI 9/9,
  Android UI 7/7).

## Assumptions

- The Android emulator `emulator-5576` stays available and the fixture build can be installed beside the main app.
- System dark mode and font scale can be changed on the emulator and restored afterwards.
- No live session restricts OpenF1 during the run.
