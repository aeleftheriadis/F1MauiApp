# Spec: Replay tick benchmark

Status: ready
Owner: human
Created: 2026-12-19

## Problem

The benchmark project covers timing parsing, snapshot storage, renderers and pause state, but the
actual MAUI replay tick/frame cost remains unmeasured. The navigation plan lists this as a
follow-up. Source: [`docs/plan.md` §T.8 Task 2](../docs/plan.md),
[`docs/agent/tasks.md`](../docs/agent/tasks.md).

## Goals

- Measure the real replay tick/frame path used by the app, not only offline renderers.
- Record a reproducible baseline with allocations and any UI-thread cost.
- Add a guard only where the measurement is deterministic; do not turn wall-clock CI into a gate.

## Non-Goals

- No speculative optimisation without a measured regression.
- No hard timing assertion in ordinary CI.
- No new benchmarking framework if existing BenchmarkDotNet/dotnet tooling is sufficient.

## Current Behavior

`benchmarks/F1App.Benchmarks` contains renderer, parser, snapshot, cache and pause-gate
benchmarks; `BASELINE.md` records those numbers. There is no measurement of the MAUI replay tick or
frame update on the running app.

## Desired Behavior

Add a reproducible measurement for the replay tick path. If the hot work can be isolated behind a
pure harness, add a BenchmarkDotNet benchmark and record it in `BASELINE.md`; if it is inherently
MAUI-threaded, capture a controlled trace/frame timing measurement with the exact command and
environment, and record the limitation. Any regression guard must be deterministic and not fail on
normal CI noise.

## Acceptance Criteria

- [ ] The measured path is named (state read, store copy, renderer or full page tick) and the
  command/environment is recorded.
- [ ] Baseline numbers include time and allocations where applicable and are added to
  `benchmarks/F1App.Benchmarks/BASELINE.md` or `docs/agent/findings.md`.
- [ ] The measurement uses real recorded data or an existing deterministic fixture; no invented
  telemetry.
- [ ] Existing benchmarks still compile and run; no hard wall-clock CI gate is introduced.
- [ ] Any optimisation is justified by the measurement and keeps existing tests/goldens green.

## Edge Cases

- Debug vs Release timing, attached debugger, emulator/desktop differences and background load.
- First-tick JIT/cold-start effects versus steady-state.
- Measurement overhead changing the tick cost.

## Suggested Approach

Inspect the existing `ReplayPauseGate`/`SnapshotStore` benchmarks and the app tick loop first.
Prefer a headless pure benchmark if the tick can be called without a window; otherwise use the
project's profiling tools (`dotnet-trace`/frame timing) and document the manual procedure.

## Testing Plan

```bash
dotnet restore benchmarks/F1App.Benchmarks/F1App.Benchmarks.csproj
dotnet build benchmarks/F1App.Benchmarks/F1App.Benchmarks.csproj -c Release --no-restore
cd benchmarks/F1App.Benchmarks && dotnet run -c Release --no-restore --filter '*' --job short --exporters markdown json
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
```

Use the exact benchmark filter for the new/changed benchmark once added; record unavailable
manual-platform checks explicitly.

## Documentation Updates

Update `benchmarks/F1App.Benchmarks/BASELINE.md`, `docs/agent/findings.md` and `docs/agent/tasks.md`
with the measurement and any follow-up.

## Risks / Open Questions

- The MAUI tick may not be benchmarkable headlessly; if so, the deliverable is a documented
  profiling baseline, not a fake microbenchmark.
