# Feature Specification: Venue map acceptance closeout

**Feature Branch**: `003-venue-map-acceptance`

**Created**: 2026-12-26

**Status**: Draft

**Input**: User description: "Close the venue map acceptance left open: live theme switch while the map is open,
offline tile failure, gesture and button interaction, attribution link and both-platform captures"

**Scope**: the open acceptance boxes of `specs/ready-circuit-location-map.md`. Fix only what the run proves
broken; blocked items in `TODOs.md` stay blocked.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Live theme switch keeps the open map usable (Priority: P1)

A reader has the venue map open, zoomed in. The device switches between dark and light presentation (system dark
mode change or theme switch). The map stays where it was, the controls work, and the pin and controls remain
readable.

**Why this priority**: the page rebuilds its content on theme change; whether the same map and viewport survive
that rebuild has never been observed.

**Independent Test**: on the Android emulator, open a venue map, zoom in, toggle system dark mode both ways while
the map page is open, and compare captures and the UI tree.

**Acceptance Scenarios**:

1. **Given** an open venue map, **When** dark mode turns on, **Then** the map stays open with the same place and
   zoom, the status still reads ready and no exception is logged.
2. **Given** the dark map, **When** dark mode turns off, **Then** the map is light again and still usable.

### User Story 2 - Offline tile failure is honest and keeps usable information (Priority: P2)

A reader opens the map with no network and no cached tiles. The page says tiles are unavailable, keeps the exact
published coordinates and attribution readable, and does not invent tiles.

**Why this priority**: it is the loading-feedback rule applied to maps and was never captured on a device.

**Independent Test**: clear the tile cache, switch the emulator to airplane mode, open the map, capture the
failure state and check the visible coordinates and attribution.

### User Story 3 - Buttons and gestures work on the live map (Priority: P3)

Zoom in, zoom out, centre on pin and a pan gesture all change the map; the exact latitude/longitude text and
attribution stay visible.

**Why this priority**: only a ready-state screenshot exists today.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: A live theme change on an open map MUST keep the map instance, its viewport and working controls.
- **FR-002**: With tiles unavailable the page MUST state the failure, keep exact coordinates and attribution
  visible, and show no invented tiles.
- **FR-003**: The zoom buttons, recentre and a pan gesture MUST work on the live map.
- **FR-004**: Any defect found MUST be fixed with a check that failed first, or recorded with its reason.
- **FR-005**: Evidence MUST be recorded in `docs/agent/findings.md` and the map spec boxes updated from what was
  observed.

## Success Criteria *(mandatory)*

- **SC-001**: Android captures for the ready map, the live dark and light switch on the open map, the offline
  failure state and the zoom/recentre/pan actions.
- **SC-002**: No exception in the app log during the run.
- **SC-003**: The map spec's open acceptance boxes are ticked only where the run observed them.

## Assumptions

- The emulator `emulator-5576` and its network work; airplane mode can be toggled and restored.
- Jolpica answers the circuit coordinates for a seeded 2026 race (as on 2026-12-25).
