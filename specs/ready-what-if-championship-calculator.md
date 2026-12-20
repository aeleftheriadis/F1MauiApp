# Spec: What-if championship calculator

Status: draft
Owner: human
Created: 2026-12-19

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

## Current Behavior

Standings and season results are available from cached Jolpica data. There is no simulation or
what-if control.

## Desired Behavior

From a selected season with cached standings and remaining rounds, offer a **What if?** view where
the user assigns a finishing order/positions to remaining races. Recompute points with the current
documented points rule, show the delta from the real standings, and provide a reset. Rounds without
results are the only inputs; a missing source/standings state offers an explicit unavailable reason.

## Acceptance Criteria

- [ ] A pure simulation function takes the official standings, remaining rounds and assigned
  positions and returns projected totals and deltas.
- [ ] Points scoring, ties and non-finishers/blank assignments are tested and documented; no
  hidden tie-break or invented classification is added.
- [ ] UI text and screen-reader labels say **Simulated** and make the difference from published
  standings obvious.
- [ ] Reset restores the official view; leaving/re-entering does not mutate cached data.
- [ ] A season without cached standings or remaining rounds has an explicit unavailable state.
- [ ] Unit tests cover scoring, ties, incomplete assignments, reset and missing data; Telemetry
  tests and Windows/Android builds pass.

## Edge Cases

- Season already complete (no remaining rounds), mid-season with sprints, zero points, ties and
  drivers who have not scored.
- Changing selected race/season while a simulation is open.
- Partial cached classifications versus official standings.

## Suggested Approach

Implement the scoring/projection in `F1App.Domain` as immutable records, reuse the existing selected
season/standings view model, and keep assignment state local to the page. Reuse the current-points
rule from the normalised-points spec if both are built; otherwise name and test the rule here.

## Testing Plan

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
```

## Documentation Updates

Update `docs/plan.md` §5 and the Weekend/Standings help text with the simulated-state explanation.

## Risks / Open Questions

- Confirm the interaction for assigning positions (list reorder, selects or numeric entry) before
  building the screen.
- The points rule and sprint treatment must match the official data policy; document the choice.
