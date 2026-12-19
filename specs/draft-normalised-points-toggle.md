# Spec: Normalised points toggle

Status: draft
Owner: human
Created: 2026-12-19

## Problem

Historical seasons cannot be compared sensibly under their original points systems. The Archive
record book calls for a normalised-points toggle, which requires full race classifications rather
than winners only. The classifications cache and explicit resumable backfill exist, but no
normalised scoring view does. Source: [`docs/plan.md` §2 and §C](../docs/plan.md).

## Goals

- Re-score cached historical classifications under the current points system for comparison.
- Show the active scoring system, coverage and missing-season limits rather than implying complete
  all-time coverage.
- Keep the computation pure and deterministic over cached rows.

## Non-Goals

- No silent network backfill when the toggle opens.
- No change to official standings or original points stored in the cache.
- No invented results for races without cached classifications.

## Current Behavior

Official standings and record-book tables use cached Jolpica results. The records view reports
classification coverage and offers a resumable **Fill in the rest** action. A normalised-points
view does not exist.

## Desired Behavior

Add a clearly labelled toggle in the records/standings surface that recomputes totals from cached
classifications using one documented current-points rule. The view shows the covered seasons/races,
leaves uncached races out with a coverage note, and restores the official view when toggled off.
The calculation never writes over official points.

## Acceptance Criteria

- [ ] A pure scoring function/results builder computes points from finishing positions and status,
  with explicit handling for ties, non-classified entries and special results.
- [ ] The current-points rule is documented in code and tests, including the current fastest-lap
  point policy if applicable.
- [ ] The UI distinguishes **Official** from **Normalised** points and states which seasons/races
  are covered.
- [ ] Missing cached classifications reduce coverage visibly; no network request is triggered by
  opening the toggle.
- [ ] Official standings and stored rows are unchanged by the normalised view.
- [ ] Unit tests cover a known historical season, missing races, ties and non-finishers; the full
  Telemetry suite and Windows/Android builds pass.

## Edge Cases

- Seasons before points systems existed, shared drives, disqualifications, DNS/DNF, sprints and
  point resets.
- Partially backfilled seasons and a toggle switched while data is still loading.
- A driver with zero classified finishes.

## Suggested Approach

Put the scoring rule in `F1App.Domain` as a pure function, reuse `season_results`/existing
classification reads, and keep the view model responsible only for selection and display. Use the
existing coverage-count pattern from the record book. Do not trigger `SeasonRecordsBackfill` from the
toggle.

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

Update `docs/plan.md` §2/§C and the records/standings screen documentation once the rule and
coverage behaviour are settled.

## Risks / Open Questions

- Confirm the exact current-points rule and whether sprint points/fastest-lap points belong in the
  normalised comparison. The spec must name the rule before implementation.
- Large seasons can make an all-time aggregate expensive; measure before adding a cache.
