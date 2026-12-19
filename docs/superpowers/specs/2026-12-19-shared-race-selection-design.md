# Shared race selection and race-scoped screens

Owner approval: 2026-12-19. The owner accepted the shared-selection design and added one invariant:
**every race-specific screen shows the same selected race**. A screen may say the selected race has
no published data; it must not retain the previous race.

## Intent

Make the app's race context explicit and stable while a user moves between screens. Race choice,
session choice and replay readiness are separate facts. A missing recording, an archive race without
telemetry, or a future race never changes the selected race.

## Design

- `RaceSelectionService` is a singleton and the single owner of the selected race. It exposes an
  immutable snapshot: race identity, published name/year/date, optional timetable and a revision.
  Selecting a race publishes the new identity immediately, clears the previous replay, and resolves
  its timetable without rolling back the selection on failure.
- The available races come from the already-bundled archive index (1950 onward), with the current
  weekend added if the index is stale. A shared **Change race** page selects a season and round.
  The page is reachable from a toolbar action attached to every actual page, including pushed
  details; it does not replace native navigation or Back.
- `OpenF1WeekendLoader` can return every meeting of a season. Selecting a 2023-or-later race resolves
  its timetable by verified meeting identity/race date, never by name alone. Other eras keep the
  selected race and show that race-specific data is unavailable.
- Each race-scoped view model observes selection changes, clears rows, artwork, status and pending
  loads by revision, and presents the selected event. `Results`, `Season` replay actions and the
  shared picker use the same coordinator boundary. `SessionRunner` adds a clear operation and
  pause/resume so changing races cannot leave the previous recording on screen.
- Track defaults to the selected race. The circuit atlas remains a separate, explicitly labelled
  browsing mode and cannot alter the selected race.

## Non-goals

- No new data provider, credential or historical telemetry source.
- No simulated race data or inferred standings.
- No redesign of Shell navigation, and no change to News, Settings or archive search semantics.

## Acceptance

- Select race A on Results, switch to Weekend/Pit Wall/Track/Paddock/Strategy/Compare: each shows A
  or explicitly says A has no data. Select B on Track; go back; every race-scoped screen shows B.
- Same venue in two seasons, a future race, an archive race without telemetry and a failed replay
  load never resurrect A's rows, artwork or markers.
- Pause during pacing holds the frame and stops the playing clock; resume continues the same
  recording without catch-up; race change while paused cancels cleanly.
- Existing Release Telemetry tests and Windows Debug build stay green; UI walkthrough remains a
  separate Ailoha gate on both platforms.
