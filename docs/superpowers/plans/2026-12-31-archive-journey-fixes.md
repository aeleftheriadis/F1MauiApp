# Archive Journey 2 Fixes Implementation Plan

> **For agentic workers:** Use superpowers:executing-plans and the task checkboxes below. Do not commit unless explicitly requested.

**Goal:** Open Archive races by keyboard on Windows, keep race metadata readable at 1.3× on Android, and stop labelling the selected race season as the circuit's first year.

**Architecture:** Keep `CollectionView` and the existing race opener. Use native item activation on Windows and retain the other platforms' tap gesture. Measure row height from its content. Omit the unsupported first-race fact rather than sourcing or inferring a new one.

**Tech Stack:** .NET MAUI, WinUI, Android, xUnit WinCore and existing managed checks, Ailoha.

**Spec:** [Journey 2 findings](../../agent/findings.md#2026-12-31--navigation-journey-2-archive-to-silverstone) and [bug acceptance](../../../TODOs.md#blocked-decisions-and-external-acceptance).

## Global Constraints

- No new dependencies, provider reads, staging/commits, or route changes. Keep existing uncommitted documentation.
- Verify both Windows and Android with Ailoha; keep screen-reader speech and focus restoration separate.

## Review Focus

- Enter and Space target the focused race, not a stale template item; no duplicate push or loss of pointer/touch.
- Back retains the Archive filter and visible row; virtualized scrolling remains usable.
- Circuit venue facts, map link and winner results remain available without asserting an unsupported year.

### Task 1: Archive list

- [x] Add an Enter/Space xUnit regression for the 2024 British GP. Both cases passed on the fixed app and failed at the focus precondition on the baseline using a temporary WinCore attach fixture. Baseline native UIA confirmed both keys also failed on the focused native row. Use the existing Android 1.3× clipped capture as the visual red case.
- [x] Wire native activation to `OpenRaceAsync(ArchiveRaceRow)` on Windows without also running the row tap handler. Measure the virtualized rows to their content.
- [x] Verify keyboard, pointer, touch, Back and text at 1.0× and 1.3×; run a matched Android scroll smoke.

### Task 2: Trustworthy Circuit facts

- [x] Extend `tests/ResultsSelectionChecks/CircuitVenueChecks.cs` to catch the false first-race year; observed red with the pre-fix app DLL.
- [x] Omit the unsupported fact and retain `Season` for the date-scoped lookup.
- [x] Rerun the managed check and verify historical winners still appear on both platforms.

### Task 3: Verification and handoff

- [x] Build both Debug apps, run Telemetry/Visuals, managed and focused WinCore checks, and inspect both platforms' screenshots.
- [x] Update the agent ledger and `TODOs.md`; verify whitespace. [Outcomes and limitations](../../agent/findings.md#2026-12-31--archive-and-circuit-fixes-journey-2-recheck).
