# Feature Specification: Remaining local follow-ups

**Feature Branch**: `001-remaining-follow-ups`

**Created**: 2026-12-26

**Status**: Draft

**Input**: User description: "Close the remaining locally actionable follow-ups: Track Follow and Atlas switch
race, Results keyboard focus on return, app-wide loading acceptance, and the device captures that are still
possible"

**Scope**: this is the last locally actionable engineering work after PRs #59 and #60. Everything in
`TODOs.md` that is blocked on an owner decision, a live session, a physical phone, a human speech check or
macOS stays there as blocked and is not part of this feature.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Track survives a quick mode switch (Priority: P1)

A reader on the Track screen presses "Circuit atlas" while the selected race's outline is still loading,
then presses "Follow selected race", or leaves the page, before either request has answered. The late answers
must not change what is on screen.

**Why this priority**: it is the only open item with a possible crash path (a canvas rebuilt after the page
is disposed), and it is fully testable on this machine.

**Independent Test**: a managed check in `tests/ResultsSelectionChecks` holds the outline request, switches
generation twice, releases the completions out of order, and then repeats with disposal before release.

**Acceptance Scenarios**:

1. **Given** a Follow outline request is held, **When** the reader switches to Atlas and back to Follow,
   **Then** the first request's completion changes no status, busy flag or outline.
2. **Given** a request is outstanding, **When** the page is disposed and the request then completes or
   fails, **Then** no canvas is redrawn and no exception escapes.
3. **Given** the switch above, **When** the newest request completes, **Then** its outline, facts and status
   are shown exactly as they would be without the switch.

---

### User Story 2 - Results returns keyboard focus to the link that opened it (Priority: P2)

A keyboard user on Windows opens Timing or the map from a session row on Results and presses Back. Focus
returns to the link they activated, and the list does not scroll.

**Why this priority**: Season Hub already does this (`SeasonHubPage.cs`); Results is the remaining replay
entry that relies on a documented keyboard fallback.

**Independent Test**: the Windows UI test project opens each replay child from a published session, presses
Back once and compares the focused element and the viewport with the state before; an unrelated navigation
is the negative control.

**Acceptance Scenarios**:

1. **Given** the Timing link of a session row is focused and activated, **When** the reader goes Back,
   **Then** the same link is focused and the row is at the same position.
2. **Given** the map link of a session row, **When** the reader goes Back, **Then** the same link is focused.
3. **Given** the reader navigates elsewhere without opening a replay, **When** Results appears again,
   **Then** no stored link steals focus.

---

### User Story 3 - Loading states are checked across the whole app on both platforms (Priority: P3)

A reader with no network, a refused provider or a stale cache sees a loading state that ends, a reason that is
true, and any earlier result kept and named. This is checked on every data screen in both themes and at large
text size.

**Why this priority**: the loading design is implemented; only its acceptance run is open. No production
change is expected unless the run finds a defect.

**Independent Test**: the existing `FactsLoadingUiChecks` walkthrough is reused on Windows and Android for a
cold load, a refused load, a cached refresh, both themes and Android 1.3x text, each recorded separately.

**Acceptance Scenarios**:

1. **Given** an empty cache and a working provider, **When** a data screen opens, **Then** the busy indicator
   ends and real data or a reason is shown within the provider's normal response time.
2. **Given** a populated cache and a refused refresh, **When** the screen refreshes, **Then** the earlier
   result stays visible and the status names it separately from the refusal.
3. **Given** the dark theme or 1.3x text, **When** a loading state is shown, **Then** the status text is not
   clipped.

---

### Edge Cases

- A request completes between the atlas picker being reset and the new header being built.
- The replay is replaced by another session while the Track page is in Atlas mode.
- Results is opened with no replayable session: there is no link to focus, and focus must stay where the
  platform puts it.
- The loading run is done while a live session restricts OpenF1: the restricted status is a valid outcome, not
  a failure of this feature.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The Track page MUST treat every outstanding load as invalid when the mode changes or the page
  is disposed; a completion from an invalid load MUST NOT update status, busy state, outline or canvas.
- **FR-002**: The Track page MUST NOT throw out of a rebuild triggered by a completion that arrives after
  disposal.
- **FR-003**: A managed check MUST exist for each scenario of User Story 1 and MUST fail if its guard is
  removed.
- **FR-004**: Results MUST return keyboard focus to the control that opened a replay child, on platforms that
  expose focus, and MUST NOT move focus when no such control was activated.
- **FR-005**: A Windows UI test MUST cover both replay links and the negative control.
- **FR-006**: The loading acceptance run MUST reuse the existing walkthrough scripts; a defect found there
  MUST be fixed with a check that failed first.
- **FR-007**: Results of this feature MUST be recorded per platform in `docs/agent/findings.md` and
  `docs/agent/tasks.md`, with each unverified state named with its blocker.

### Key Entities

- **Load generation**: the counter a page increments to mark which load is current.
- **Replay origin**: the Results control that opened a replay child, remembered until the reader returns.
- **Loading state**: busy indicator, status sentence and any earlier result kept on screen.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: `tests/ResultsSelectionChecks` gains at least two Track checks (switch race, disposal) that pass,
  and fail when the corresponding guard is removed.
- **SC-002**: The Windows UI test project passes with the new Results focus tests included, and the existing
  Android UI suite still passes.
- **SC-003**: The loading run records one result per platform for cold, refused and cached refresh states, in
  both themes, and for Android 1.3x text.
- **SC-004**: No uncaught exception is logged from the Track page during the switch and disposal scenarios.
- **SC-005**: Telemetry, Visuals and managed-check suites stay at or above their current pass counts
  (531, 27 and 39).

## Assumptions

- The Windows host can run the Windows UI tests and Ailoha on an isolated profile, as on 2026-12-25.
- The Android emulator is available for the Android part of the loading run.
- No live session restricts OpenF1 during the run; if one does, that state is recorded as the restricted
  outcome, not as a pass.
- Blocked items in `TODOs.md` (owner decisions, live capture, physical phone, native speech, iOS) are out of
  scope and remain recorded as blocked.
