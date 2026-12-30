# Feature Specification: Track stale-guard runtime acceptance

- **Feature Branch**: `006-track-stale-guard-runtime`
- **Created**: 2026-12-29
- **Status**: Runtime acceptance verified on Windows and Android (2026-12-30)
- **Input**: Unlock the Track stale-guard runtime check selected by the owner after PR #65.

## User Scenarios & Testing

### User Story 1 - Keep Circuit atlas current after a late Follow result (Priority: P1)

Someone can open Circuit atlas while Track is still loading geometry for the selected race. Once they switch,
only the atlas load should decide what Track shows.

**Why this priority**: An error or outline from the previous mode could leave the user looking at the wrong
circuit or thinking the current load failed.

**Independent Test**: On Windows and Android, hold Follow open, switch to Circuit atlas, confirm its load
is pending, then finish the old Follow load before releasing the atlas. Run distinct fault and success cases.

**Acceptance Scenarios**:

1. **Given** Follow is pending and Circuit atlas has started loading, **when** Follow faults, **then** the atlas
   stays busy with its own status; it shows no error, circuit or artwork from Follow.
2. **Given** the same overlap, **when** Follow finishes successfully, **then** it neither replaces atlas content
   nor triggers a redraw on behalf of the old load. Ordinary paint events are allowed.
3. **Given** either overlap, **when** the atlas load completes, **then** its own circuit and real recorded
   outline are shown and the pending state clears.

### Edge Cases

- A request that finishes before the mode switch, or never reaches the guarded completion, is an invalid run.
- A handled provider refusal is not proof that the page's exception path ran.
- A device or capture tool that cannot run leaves that platform unverified.

## Requirements

### Functional Requirements

- **FR-001**: Superseded Follow results MUST NOT change the current mode, shown circuit, outline, artwork,
  status or busy state, or request a redraw on behalf of the old load.
- **FR-002**: The current atlas result MUST still finish normally without needing a retry or a second mode switch.
- **FR-003**: The check MUST capture the event order and both the pending and settled atlas states independently
  on Windows and Android. A build or a normal mode-switch screenshot is not a substitute.
- **FR-004**: The check MUST use isolated app data and recorded provider geometry. Test controls cannot ship
  with the app or introduce a production data source.

### Key Entities

- **Follow load**: Pending work for the race selected when Follow started; superseded by entry to Circuit atlas.
- **Atlas load**: Pending circuit detail for the active atlas selection; owns the visible state until it settles.

## Success Criteria

### Measurable Outcomes

- **SC-001**: Two controlled overlaps per platform (late fault and late success) record Follow pending → atlas
  pending → Follow completion observed → atlas settled, with zero stale-state changes or Follow redraw requests.
- **SC-002**: Each platform has an inspected screenshot of its pending and settled atlas states and a trace that
  distinguishes which load owned the status and whether the old continuation actually ran.
- **SC-003**: Each platform also records a current Follow completion as a positive control for the probe. Any
  fault case that does not reach the page's exception handler is reported as unverified, not passed.

## Assumptions

- The existing Track page and view-model guards are already implemented; this is acceptance work, not a redesign.
- Use the existing isolated Debug fixture or a disposable probe if the fixture cannot reach the page seam.
- [Device results and limitations](../../docs/agent/findings.md#2026-12-30--track-stale-guard-runtime-acceptance).
- Late photos, replay replacement, native speech and iOS are outside this scope. No new dependencies, product
  behavior changes, provider quota operations, or full UI-suite reruns are planned.
