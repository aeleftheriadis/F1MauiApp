# Spec: Archive worm chart

Status: draft
Owner: human
Created: 2026-12-19

## Problem

The Archive prototype calls for a positions-per-lap chart ("worm chart"), but the app only keeps the
latest position sample for Results and does not draw a full race trace. The OpenF1 `/position`
endpoint is already used for the last sample, so the missing piece is the whole-series read and a
trustworthy visualisation.

Source: [`docs/plan.md` §2](../docs/plan.md), [`docs/agent/tasks.md`](../docs/agent/tasks.md).

## Goals

- Show a race's position changes across laps for seasons where OpenF1 position data exists.
- Make the coverage limit visible; OpenF1 does not provide this for pre-2023 races.
- Preserve the existing provider pacing, cancellation and failure contracts.

## Non-Goals

- No telemetry or lap-time invention; a missing lap or sample is a gap, not zero.
- No bulk backfill of historical telemetry.
- No change to the existing Archive seed, search, records or Race Detail source precedence.

## Current Behavior

The Archive has race rows, winners, records and on-demand Jolpica/F1DB detail. OpenF1 `/position`
samples are fetched for Results but only the latest sample is retained. There is no worm chart or
full-series cache.

## Desired Behavior

For a selected race that has an OpenF1 race session, offer a **Position changes** view from the
race detail/Archive flow. Load the race session's complete position series through the existing
provider gate, group by driver, and render one line per driver across lap/time samples. Label the
season range and missing/partial coverage. Pre-2023 races and failed or restricted loads show a
plain unavailable reason with no chart.

## Acceptance Criteria

- [ ] A race with OpenF1 position samples renders one labelled line per driver, using the full
  returned series rather than only the final sample.
- [ ] The UI states the OpenF1 coverage era and shows an explicit unavailable state for pre-2023,
  restricted (`401`), throttled (`429`), empty and failed responses.
- [ ] Requests use the existing OpenF1 client/gate, cancel cleanly when the race changes, and do
  not bypass the provider's rate limit.
- [ ] Driver lines are distinguishable without colour alone, and the chart has an accessible
  summary/legend.
- [ ] Unit tests cover parsing, ordering, gaps, partial samples and missing drivers; existing
  Archive/race-detail tests stay green.
- [ ] Windows and Android builds succeed and the changed screen is checked through the existing
  UI verification path.

## Edge Cases

- Lapped cars, retirements, pit-stop laps, missing laps and out-of-order samples.
- A race with a session key but no usable position samples.
- Live-session OpenF1 restriction and rate limiting.
- Switching races while the series is still loading.
- Duplicate driver/sample timestamps and shared test fixtures.

## Suggested Approach

Reuse the existing OpenF1 HTTP client and `RequestGate`, define a pure grouping/normalisation
function in the domain/telemetry layer, and add a SkiaSharp renderer beside the existing track and
lap-chart surfaces. Cache only the read result if an existing cache pattern fits; do not add a new
database schema unless the read cannot be bounded.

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
```

## Documentation Updates

Update `docs/plan.md` §2 and `docs/agent/tasks.md` only after the behaviour and coverage are
verified. Mention the OpenF1 2023 coverage boundary in the screen copy and any README screen list.

## Risks / Open Questions

- The full position series may be large; confirm request count and memory before choosing a cache
  or pagination strategy.
- Confirm whether the chart belongs on Race Detail or as a shared Archive/Facts surface before
  building navigation.
