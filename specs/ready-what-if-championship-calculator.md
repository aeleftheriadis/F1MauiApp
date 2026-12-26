# Spec: What-if championship calculator

Status: implemented; Android populated and Windows complete-season verification 2026-12-25 (clock caveat)
Owner: human
Created: 2026-12-19

## Decisions (2026-12-25)

- **Entry interaction:** an on-demand **What if? (simulated)** button on Standings pushes a transient
  `WhatIfPage` (`whatif` route). It shows one remaining Grand Prix round at a time through a round picker and one
  row per driver from the official standings already loaded, with a numeric finishing-position entry (blank =
  unassigned). Blank entries score 0 and mark the round partial; no official order is inferred or filled in.
  **Reset simulation** clears all local assignments and restores the official totals. Leaving and re-entering
  creates fresh local state and never mutates cached or official data.
- **Remaining rounds:** read from the cached calendar only
  (`SqliteRaceCalendarStore.ReadCachedSeasonAsync`, no provider request) where `RaceStart > now`, as Grand Prix
  race rounds only. A missing cached calendar, a season with no future race, or missing official standings shows
  an explicit **Simulated unavailable** reason.
- **Scoring:** the same current-points rule as the normalised-points spec: 25, 18, 15, 12, 10, 8, 6, 4, 2, 1 for
  classified P1–P10; classified non-finishers outside the top 10, blank/unassigned entries and DNS/DNQ/DSQ/other
  non-classified statuses score 0; **no fastest-lap point**. Cached sprint classifications do not exist, so
  sprints are excluded and the limitation is stated in the visible rule text and screen-reader text.
- **Ordering and ties:** the pure builder returns rows by projected points descending, then official position,
  driver display name and driver id ordinal; that is a documented stable display order, not a championship
  tie-break. Equal projected totals remain equal and share one projected position. The UI keeps official standings
  order for the input rows and shows the simulated position, projected points and delta.
- **Simulated labels:** the page heading, notice, rule text, row summaries, row and entry accessible text, round
  caption and status line all say **Simulated** / **not published standings**. No write-back to standings or cache,
  no new package, and no provider call occurs while opening, editing or resetting the simulation.

## Problem

Weekend tools list a what-if championship calculator: assign finishing positions to remaining rounds
and recompute standings. It is pure arithmetic on cached results and needs no new source, but it does
not exist. Source: [`docs/plan.md` §5](../docs/plan.md).

## Goals

- Let a user simulate finishing positions for remaining rounds and see the resulting standings.
- Clearly label the result as a simulation, never as published standings, in UI and screen-reader
  text.
- Keep the calculation deterministic and local over cached results.

## Non-Goals

- No new provider request, prediction model or invented probabilities.
- No write-back to official standings or cached race results.
- No claim that a simulation is likely or official.

## Before implementation

Standings and season results are available from cached Jolpica data. There is no simulation or
what-if control.

## Desired Behavior

From a selected season with cached standings and remaining rounds, offer a **What if?** view where
the user assigns a finishing order/positions to remaining races. Recompute points with the current
documented points rule, show the delta from the real standings, and provide a reset. Rounds without
results are the only inputs; a missing source/standings state offers an explicit unavailable reason.

## Acceptance Criteria

- [x] A pure simulation function takes the official standings, remaining rounds and assigned
  positions and returns projected totals and deltas (`WhatIfChampionship.Build` in `F1App.Domain`).
- [x] Points scoring, ties and non-finishers/blank assignments are tested and documented; no
  hidden tie-break or invented classification is added.
- [x] UI text and screen-reader labels say **Simulated** and make the difference from published
  standings obvious.
- [x] Reset restores the official view; leaving/re-entering does not mutate cached data.
- [x] A season without cached standings or remaining rounds has an explicit unavailable state.
- [x] Unit tests cover scoring, ties, incomplete assignments, reset and missing data; Telemetry
  tests and Windows/Android Release builds pass.
- [ ] Windows and Android Ailoha UI verification with screenshot evidence passes on both platforms
  (Android 2026-12-25: Ailoha unavailable-state capture, then adb/Appium with real 2026 Jolpica data populated R23
  Abu Dhabi picker, Antonelli P1 `442 → 467 (+25)`, Verstappen P2 `341 → 359 (+18)`, partial `2 of 25`, Reset
  restoring 0 deltas, R22/R23 remaining rounds and per-round assignment persistence. Provenance caveat: official
  standings were loaded at the real clock, then the emulator clock was moved to 2026-12-05/2026-11-28 so cached
  remaining rounds existed; fresh network failed TLS not-yet-valid. Windows verified 2026-12-25 in the isolated
  lane: populated Standings (25 drivers/11 teams), then What-if showed the explicit complete-season reason
  `Simulated unavailable: no remaining rounds in 2026: the cached calendar has no future race`
  (`f1-win-verify/run2-whatif.png`). Windows populated round-picker state was not exercised because the real
  clock is after the final 2026 round.)

## Edge Cases

- Season already complete (no remaining rounds), mid-season with sprints, zero points, ties and
  drivers who have not scored.
- Changing selected race/season while a simulation is open.
- Partial cached classifications versus official standings.

## Suggested Approach

Implemented as:

- `WhatIfChampionship`, `WhatIfRound`, `WhatIfAssignment`, `WhatIfRoundCoverage`,
  `WhatIfProjectedRow` and `WhatIfProjection` in `src/F1App.Domain/WhatIfChampionship.cs`: pure
  scoring/projection over immutable inputs, reusing `NormalisedPoints.Score` and the current-points
  table; `RemainingRounds` filters a cached calendar by `RaceStart > now`.
- `SqliteRaceCalendarStore.ReadCachedSeasonAsync`: local cached-only calendar read, never asking the
  provider.
- `WhatIfViewModel` / `WhatIfPage` in `src/F1App.App/Features/Facts`, pushed from the Standings
  screen's **What if? (simulated)** action (`standings.what-if`, route `whatif`). Official standings
  are handed over from `StandingsViewModel.OfficialDrivers` (already loaded); no request is made by
  the simulation. Assignment state is local to the transient view model; **Reset simulation**
  (`whatif.reset`) restores official totals. Entry rows keep official standings order and show
  simulated position, projected points and delta; per-round partial/complete assignment caption is
  shown above the rows.
- `tests/F1App.Telemetry.Tests/WhatIfChampionshipTests.cs` and a cached-read test in
  `SqliteRaceCalendarStoreTests.cs` cover scoring, ties, blank/partial assignments,
  non-finishers/DNS/DNQ/DSQ, reset/no mutation, deterministic order, missing standings/rounds and
  sprint-exclusion documentation.

## Testing Plan

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet test tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format src/F1App.Visuals/F1App.Visuals.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
dotnet format tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj --verify-no-changes
git diff --check
```

### Ailoha UI verification (Windows and Android, screenshot evidence required)

Follow [`docs/deploy/ui-review-walkthrough.md`](../docs/deploy/ui-review-walkthrough.md). Both platforms
are required; a build alone is not a UI pass. Record platform, scenario, screenshot path and finding in
the task report/findings, or document the blocked platform and leave the UI acceptance note open.

1. **Android emulator** (device/emulator available in the environment): install a Debug build with the dev
   agent, forward the agent port, then capture the Standings and What-if surfaces:
   ```bash
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
cd C:/projects/F1MauiApp
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -t:Install
adb devices
adb -s <device> forward tcp:9233 tcp:9233
"$HOME/.ailoha/bin/ailoha.exe" --platform android --agent-port 9233 ui screenshot --output %TEMP%/f1-whatif-android.png
   ```
2. **Windows desktop**: build and launch the Debug Windows executable, then use the agent port it logs
   (11233 when free):
   ```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe &
"$HOME/.ailoha/bin/ailoha.exe" --platform maui --agent-port 11233 ui screenshot --output %TEMP%/f1-whatif-windows.png
   ```
3. On each platform and in both light and dark themes, open **Facts → Standings**, wait for the season's official
   tables, then tap **What if? (simulated)** (`standings.what-if`). Capture the simulated heading, notice, rule text
   and round picker. Select a remaining round, enter a numeric position for a driver and capture the projected
   points, delta and simulated position; capture blank rows marked **partial assignment** (blank drivers score 0),
   a complete assignment, and an invalid-entry message. Switch rounds with the picker and confirm each round keeps
   its own local assignments. Tap **Reset simulation** (`whatif.reset`) and confirm entries clear, deltas return to
   0 and projected totals match official points. Go back and re-open to confirm local state starts fresh and the
   official Standings tables are unchanged. With a cold app-data cache (no cached calendar) or a complete season,
   capture the explicit **Simulated unavailable** reason; with Standings not loaded, capture the unavailable
   reason too. Confirm the screen-reader descriptions include **Simulated** / **not published standings**, verify
   no provider request fires while opening/editing/resetting (offline or network log), and capture narrow phone
   width and 1.3× Android text.
4. Save each screenshot under `%TEMP%` (not committed) and record the exact path, platform, scenario and
   finding in the task report; use the agent's UI tree/API for element state when the CLI `ui tree` returns
   empty. See the 2026-12-25 observations below for the states covered on each platform.

### Android evidence (2026-12-25)

Debug APK built/installed with `-p:EmbedAssembliesIntoApk=true -t:Install` on `emulator-5554`; Ailoha agent
on `tcp:9233`. Facts → toolbar menu → Standings showed `loading 2026` with empty drivers/constructors tables
and the **What if? (simulated)** action (`%TEMP%/f1-android-evidence/standings-loading.png`,
`standings-settled.png`). Tapping it opened **Simulated what-if** with `SIMULATED WHAT-IF`,
`Simulated championship — not published standings`, the current-points/no-fastest-lap/blank=0/sprint-exclusion
rule text, `2026 season · simulated`, and `Simulated unavailable: official standings unavailable for 2026:
load Standings first` (`whatif-unavailable.png`). No round picker, numeric entry, projected totals/deltas,
partial/complete assignment, invalid-entry message or reset was observed in this first run.

Unblock recheck later on 2026-12-25: after the honest HTTP User-Agent fix, Standings loaded 25 drivers / 11 teams
and Season cached 23 real 2026 `races` rows. With the emulator clock moved to 2026-12-05 09:00 UTC (process alive,
cached data only), What-if showed R23 Abu Dhabi; Antonelli assigned P1 moved `442 → 467 (+25)`, Verstappen P2
`341 → 359 (+18)`, caption `2 of 25` partial; **Reset simulation** restored 0 deltas and `Simulated reset —
projected totals match official standings; not published standings`. At 2026-11-28 09:00 UTC the picker offered
R22 Qatar and R23 Abu Dhabi; R23 entry `1` persisted across round switches while R22 showed `no drivers assigned`
(`unblock-12`–`unblock-20`). Caveat: official standings were fetched at the real clock (final round 23) before the
clock shift; fresh network calls after the shift failed TLS certificate-not-yet-valid, so only cached data was used.

Windows isolated-lane verification later on 2026-12-25: Standings loaded populated 25 drivers/11 teams
(`f1-win-verify/standings-00.png`); What-if showed the explicit complete-season unavailable reason
`Simulated unavailable: no remaining rounds in 2026: the cached calendar has no future race` with the simulated
labels and rule text (`f1-win-verify/run2-whatif.png`, `run2-whatif-tree.json`). Windows populated round-picker
simulation was not exercised because the real clock is after the final 2026 round.

## Documentation Updates

The Standings screen carries the **What if? (simulated)** action and the What-if page carries the
simulated notice, current-points rule and sprint limitation. `docs/plan.md` §5 and the parent's
Weekend/Standings help text reconciliation remain for the parent sweep; this task left those shared
docs untouched.

## Risks / Open Questions

- **Resolved 2026-12-25:** entry interaction is numeric position entry per official standings row,
  one cached remaining Grand Prix round at a time, with a round picker and explicit **Reset simulation**.
- **Resolved 2026-12-25:** scoring reuses the normalised-points current-points rule with no
  fastest-lap point; sprint classifications are not cached and are excluded, stated in UI/legend.
- **Resolved 2026-12-25:** equal projected totals share a position and stay equal in the data; display
  order is documented as stable, not a tie-break.
- Both platforms have Ailoha evidence for unavailable states. The [populated Android recheck](../docs/agent/findings.md#2026-12-25--unblock-wave-honest-user-agent-populated-android-states-notifications-navigation) used adb/Appium with the clock-shift caveat;
  Windows covers the legitimate complete-season unavailable state. A Windows remaining-round populated state needs a
  future cached calendar or a clock shift.
- The simulation projects only from cached calendar rounds and already-loaded official standings; a
  season whose calendar has never been cached or is complete shows the explicit unavailable reason
  instead of issuing a provider request.
