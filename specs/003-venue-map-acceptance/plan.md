# Implementation Plan: Venue map acceptance closeout

**Branch**: `003-venue-map-acceptance` | **Spec**: [spec.md](spec.md) | **Date**: 2026-12-26

## Summary

Drive the Android Debug app to a venue map (Archive → race → Circuit → View on map), then exercise the live theme
switch, the tile failure state and the map controls; fix anything that proves broken.

## Technical Context

- Route to the map: Archive race row → Race Detail toolbar `Circuit` → `circuit.open-map` on `CircuitRecordPage`
  → `CircuitLocationMapPage` (AutomationIds: `circuit-map.zoom-in`, `circuit-map.zoom-out`,
  `circuit-map.recenter`, `circuit-map.latitude`, `circuit-map.longitude`, `circuit-map.osm-attribution`).
- `Themes.RebuildOnChange(this, BuildContent)` rebuilds the page content on a theme change; `BuildContent` detaches
  and re-parents the same `MapControl`, so the map and its navigator should survive.
- Theme change on Android: `adb shell cmd uimode night yes|no` (the app follows the system by default).
- Offline: clear the app's `osm-tiles` cache, `adb shell cmd connectivity airplane-mode enable`, reopen the map;
  restore afterwards.
- Agent port: read from the app's logcat line. Drive with the `ailoha` CLI and its HTTP tree, as
  `FactsLoadingUiChecks.py` does.

## Constitution Check

- Principle II: the offline failure is reported as it is; no tiles are invented.
- Principle V: a defect found on the way gets a failing check first.

## Project Structure

- `specs/003-venue-map-acceptance/{spec,plan,tasks}.md`
- `docs/agent/findings.md`, `docs/agent/tasks.md`, `specs/ready-circuit-location-map.md` (boxes ticked only where
  observed)

## Tasks

1. Rebuild the Android Debug APK from the branch and install it on `emulator-5576`.
2. Drive to the map on a 2026 race with published coordinates; capture the ready state.
3. Zoom in, zoom out, recentre, pan; capture after each.
4. Toggle dark mode on and back off while the map is open; capture both and check the viewport/status.
5. Clear the tile cache, turn airplane mode on, reopen the map; capture the failure state and check the
   coordinates/attribution. Restore the network.
6. Fix any defect with a failing check first; update the records.

## Complexity Tracking

None expected.
