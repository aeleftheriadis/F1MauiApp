# Spec: Paddock season radar

Status: draft
Owner: human
Created: 2026-12-19

## Problem

The Paddock dossier has teammate head-to-head and career facts, but the plan lists a season radar
as missing. The plan also sets a hard rule: only ship it if the axes are honest, and never invent an
"overtaking" axis that is not in the data. Source: [`docs/plan.md` §3](../docs/plan.md).

## Goals

- Add a compact season comparison only from metrics already backed by cached data.
- Make each axis definition and its data source visible, and omit unavailable axes rather than
  filling them.
- Keep the existing Paddock roster/dossier and teammate duel unchanged.

## Non-Goals

- No invented axes, hand-curated ratings or estimated overtaking.
- No new provider or credential.
- No change to Paddock standings ordering or selected-race semantics.

## Current Behavior

The Paddock dossier shows the driver, team, championship context and teammate head-to-head. A
season radar does not exist; the plan records that "overtaking" is not in the data and should not be
invented.

## Desired Behavior

After the owner confirms a set of at least three honest axes from existing cached/domain data (for
example metrics supported by race classifications, qualifying or championship records), render a
small radar/alternate comparison per driver-season. Every axis has a short definition and source
note; missing data removes the axis/point or shows an unavailable state, never a zero. If fewer than
three honest axes exist, defer the screen and record why.

## Acceptance Criteria

- [ ] The chosen axes are listed with definition, source and coverage in this spec/plan before
  implementation.
- [ ] No axis is shown unless its underlying data is available and tested; "overtaking" is not
  added without a measured source.
- [ ] A driver with partial-season data shows an explicit coverage/unavailable note instead of
  invented values.
- [ ] The chart has text/legend equivalents and does not rely on colour alone.
- [ ] Domain/telemetry tests cover normalisation, missing data and ties; existing Paddock tests and
  Windows/Android builds pass.

## Edge Cases

- Mid-season driver/team changes, rookie seasons, zero races, pre-1994 qualifying coverage and
  cancelled rounds.
- Shared test fixtures and selected-race changes while loading.
- Comparing drivers with different race counts.

## Suggested Approach

Start with a short axis table in this spec and reject any axis without a tested data path. Reuse
existing Paddock/standings view models and the SkiaSharp or MAUI drawing primitives already used by
Paddock; do not add a chart library.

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

Update `docs/plan.md` §3 and the Paddock documentation with the final axis definitions.

## Risks / Open Questions

- Blocked on axis selection and product approval; do not start coding until at least three honest
  axes are agreed.
- The data may not support a radar that is fair across eras/race counts; an alternate compact
  comparison is acceptable instead of a radar.
