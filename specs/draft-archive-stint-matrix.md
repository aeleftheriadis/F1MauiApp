# Spec: Archive stint matrix

Status: decided — Strategy only (2026-12-25)
Owner: human
Created: 2026-12-19

## Problem

The Archive prototype calls for a stint matrix with horizontal compound bars. The Strategy screen
already shows stint strips, so this is currently a product/design question as much as a data task.
Source: [`docs/plan.md` §2](../docs/plan.md).

## Goals

- Decide whether the Archive earns a duplicate stint view or whether Strategy remains the single
  home.
- If approved, render real compound/stint bars from existing OpenF1 stint data with coverage labels.

## Non-Goals

- No invented tyre compounds or estimated pit windows.
- No new provider, credential or historical telemetry source.
- No change to Strategy's existing stint-strip contract unless explicitly approved.

## Current Behavior

Strategy loads stints and draws compound bars. Archive has race list, records, detail and seed data,
but no stint matrix. The plan records the design question as open: "Whether the Archive needs it
when the Strategy screen has stint strips is a design question, not a data one."

## Desired Behavior

Do not implement until the owner confirms one option:

1. **Strategy only** — close the plan item and point Archive users to Strategy; or
2. **Archive matrix** — add a read-only stint matrix to the selected race's detail using the same
   OpenF1 stint data, labelled with its 2023+ coverage and unavailable states.

## Decision

2026-12-25: Strategy remains the single home for stint strips. Do not add a duplicate Archive stint matrix;
Archive links users to Strategy for stint/compound analysis. This closes the product decision with no code change.

## Acceptance Criteria

- [x] The owner decision is recorded in this spec or `docs/plan.md` before code is written.
- [x] If Strategy-only: documentation is updated and no duplicate screen is added.
- [x] Archive matrix (not chosen): real stint rows render as compound bars, with driver/lap/compound
  semantics exposed in text and accessibility labels.
- [x] Pre-2023, restricted, throttled, empty and failed loads show an explicit reason; no bars are
  fabricated.
- [x] Focused unit tests cover stint grouping/sorting and missing compounds; existing Strategy
  tests stay green.
- [x] Windows and Android builds and the affected UI path are verified.

## Edge Cases

- Multiple stints per driver, unknown compounds, pit-lap boundaries, zero-stop races.
- Shared or missing lap ranges and OpenF1 live-session restriction.
- A race with no OpenF1 session key.

## Suggested Approach

If the owner chooses the Archive matrix, reuse the Strategy stint source/model and renderer rather
than adding a parallel adapter. Otherwise close the item with a short decision note and a link from
Archive/Strategy documentation.

## Testing Plan

No validation is required for the design-closeout option beyond updating the plan and checking the
markdown diff. If the Archive matrix is approved, run the repository default Testing Plan plus
focused stint/telemetry tests, Visuals tests, both MAUI app compile gates and the four format checks
listed in `specs/TEMPLATE.md`.

## Documentation Updates

Update `docs/plan.md` §2 and `docs/agent/tasks.md` with the chosen option.

## Risks / Open Questions

- This item is blocked on a product decision: does duplicating Strategy justify a second stint view?
