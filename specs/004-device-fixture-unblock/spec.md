# Feature Specification: Device fixture unblock

**Feature Branch**: `004-device-fixture-unblock`

**Created**: 2026-12-26

**Status**: Draft

**Input**: User description: "Unblock device-only acceptance with a Debug OpenF1 HTTP fixture: Position changes edge
states (401, 429, empty, failed, mid-load switch) and the Track stale-guard race, plus reconcile stale plan checkboxes"

**Scope**: the device-only acceptance left in `docs/agent/tasks.md` and `specs/ready-archive-worm-chart.md` that
could not be produced without a provider refusal; plus stale unchecked boxes in older `docs/superpowers/plans`
that are already implemented. Truly external items (live session, physical phone, macOS, owner decisions) stay
recorded blocked.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A Debug fixture build can produce provider refusals on a device (Priority: P1)

A test build of the app intercepts OpenF1 requests named in a rules file. A harness holds the request and supplies
the reply (status, body, optional Retry-After, or a network error), exactly like the Facts loading fixture does for
Jolpica. The normal app is untouched: the handler exists only under a Debug build switch and uses its own package id.

**Why this priority**: every device-only edge state for Position changes was unverified because OpenF1 only answers
401 during a live session and cannot be made to answer 429/empty/500 on demand.

**Independent Test**: build with the fixture switch, install on the emulator, write a rule for the positions URL,
tap Build position changes and supply 401; the UI shows the live-session restriction text.

**Acceptance Scenarios**:

1. **Given** a fixture build and a rule for `/v1/position`, **When** the harness replies 401, **Then** the position
   status reads `OpenF1 restricts anonymous access while a session is live`.
2. **Given** the same rule, **When** the harness replies 429 with Retry-After 60, **Then** the status reads
   `position changes unavailable: rate limited; retry in 60s`.
3. **Given** the same rule, **When** the harness replies 200 with `[]`, **Then** the status reads
   `position changes unavailable: no position samples`.
4. **Given** the same rule, **When** the harness replies 500 to every attempt, **Then** the status reads
   `position changes unavailable: Internal Server Error`.
5. Requests that match no rule pass through to the real provider unchanged.

---

### User Story 2 - Pre-2023 and mid-load switch behave on a device (Priority: P2)

Opening a pre-2023 race and building the chart explains the coverage era without any request. Switching to another
race while a position request is held cancels the first request, and a late reply to it does not disturb the second
race's chart.

**Why this priority**: these are the remaining Position changes edge cases named in the ledger.

**Independent Test**: on the emulator, open a 2022 race and build; then hold the first race's positions request,
go back, open a 2026 race, build it to completion, then release the old request with 401 and check the second
chart is unchanged.

---

### User Story 3 - Stale plan checkboxes are reconciled (Priority: P3)

The older plans in `docs/superpowers/plans` whose work is already implemented and verified (`worker-ci-deploy`,
`jolpica-alpha-cache`, the parts of `loading-feedback` now done) have their checkboxes ticked with a one-line
evidence note, or left open with the exact remaining blocker.

**Why this priority**: they are the "other plans in other folders" still reading as open work.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The fixture handler MUST exist only in a Debug build with the fixture switch and a distinct package id
  (`org.f1telemetry.devicefixture`); the normal app MUST NOT include it.
- **FR-002**: Requests matching no rule MUST pass through to the real network with the app's User-Agent.
- **FR-003**: The harness MUST be able to hold a matched request and reply with a status/body/Retry-After or a
  network error.
- **FR-004**: The four Position changes failure states, pre-2023 coverage and the mid-load switch MUST be exercised
  on the emulator and recorded with the observed status text.
- **FR-005**: Stale plan boxes MUST be ticked only where the evidence (test command output or existing finding)
  exists; others get a note of the blocker.
- **FR-006**: Any defect found during the run MUST be fixed with a check that failed first, or recorded.

## Success Criteria *(mandatory)*

- **SC-001**: The Debug fixture build compiles for Android with 0 warnings/0 errors; the normal builds are
  unaffected (no `DEVICE_UI_FIXTURE` define).
- **SC-002**: Emulator run records the four status texts, the pre-2023 text and the mid-load switch outcome.
- **SC-003**: Normal Android and Windows Debug builds still pass, plus the existing suites.
- **SC-004**: Plan checkbox reconciliation is recorded in `docs/agent/findings.md`.

## Assumptions

- The emulator (`pixel_7_-_api_36_0`) boots headless and OpenF1 answers sessions anonymously off-season.
- The harness drives the UI through Ailoha (as the Facts script does) and reads the fixture directory via
  `adb shell run-as`.
