# Track Stale-Guard Runtime Acceptance Implementation Plan

> **For agentic workers:** Use `superpowers:subagent-driven-development` or `superpowers:executing-plans`
> when executing this plan. Track execution in [tasks.md](tasks.md).

**Branch**: `006-track-stale-guard-runtime` | **Date**: 2026-12-29 | **Base**: `b55ab75`

**Goal**: Obtain controlled evidence that a stale Follow completion cannot affect Circuit atlas.

**Architecture**: Drive the actual Track page on each target, with an explicit barrier for each pending load.
Reuse the isolated Debug fixture and instrument the real page boundary only where a provider barrier cannot
reach it. A correctness fix is out of scope unless the current behavior demonstrably fails.

**Tech Stack**: .NET 11 MAUI Debug, Ailoha, Android adb, existing Debug fixture infrastructure.

**Spec**: [spec.md](spec.md)

## Technical Context

- `TrackMapPage.LoadSelectedRaceAsync` checks page generation after timetable initialization, before explicit
  canvas invalidation and in the exception handler. `BuildFollowHeader` switches mode and advances it before
  dispatching `LoadAsync`. `CircuitMapViewModel` guards its own state with a separate selection generation.
- `DeviceHttpFixture` holds URL matches; `MauiProgram` sets a 20-second HTTP timeout. HTTP fixture replies can
  test provider outcomes, but a status mapped into `HttpFailure` does not test the page exception handler.
- `TrackAtlasMode` and `TrackFollowMode` are the in-app buttons. Keep unrelated replay timer/autonomous paints
  out of the redraw assertion. Windows isolation needs a distinct artifacts path and a fresh `F1APP_DATA_DIR`.
- New persistent data, external contracts, production hooks, real-time benchmarks and dependencies: none.
  See [operation states](data-model.md), [fixture decision](research.md) and [validation](quickstart.md).

## Constitution Check / Global Constraints

- **I–III:** No source, credential or request-budget changes. Use published geometry with provenance. Store
  revision, scenario, actual order and screenshot paths; do not infer acceptance from the older probe.
- **IV:** Distinguish page-owned status and redraw from view-model-owned state. A stale completion controls neither.
- **V:** Evidence first. If a failure needs a behavior fix, pin it with a deterministic red-to-green check; keep
  any instrumentation fixture-only. Test against a known current completion to prove the observation works.
- **VI:** No media or attribution changes; do not copy provider artwork into the harness.
- **Delivery:** Inspect Ailoha screenshots on both platforms. Leave unexercised cases open, including a fault
  observed only as a provider result. No version bump unless preparing a PR.

## Project Structure

- `src/F1App.App/Features/TrackMap/TrackMapPage.cs` and `CircuitMapViewModel.cs`: paths under test, not a change target
  unless the probe exposes a bug. If required for evidence, temporary instrumentation belongs in a disposable copy.
- `src/F1App.App/Services/DeviceHttpFixture.cs` and `tests/F1App.UITests.Windows/PositionChartFixtureChecks.py`:
  existing fixture and harness reference. Reuse their isolation practices rather than add a second product seam.
- `docs/agent/findings.md`, `docs/agent/tasks.md`, and `TODOs.md`: evidence, acceptance status and queue closeout.

## Review Focus

- Reject runs that release Follow before atlas has marked itself current and entered its pending detail state.
- Validate actual exception-handler entry separately from ordinary network refusals.
- Count explicit old Follow redraw requests, not unrelated paint events.
- Keep the atlas held until the old continuation or catch has actually run, then prove atlas still completes.
- Record fixture identity and isolated storage per run so evidence is reproducible and owner data stays untouched.

**Post-design gate**: Planning meets the constitution; pass/fail for the runtime checks remains open.
