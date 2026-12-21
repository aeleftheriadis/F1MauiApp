# Performance baseline — 2026-12-19

This is the committed reference for every benchmark and allocation guard in the repository.
Wall-clock numbers are **not a CI gate** (runner neighbours move them); the allocation guards in
`TimingDataParserAllocationTests` and `LapChartAllocationTests` are enforced by `dotnet test`.

## Host and command

- **Host:** Windows 11 10.0.26300.10253, Intel Core i5-10500 3.10 GHz (6 physical / 12 logical cores), 15.85 GB RAM
- **Runtime:** .NET SDK 11.0.101, .NET 11.0.1, X64 RyuJIT x86-64-v3
- **Measured on:** final worktree after the 2026-12-19 parser, lap-chart and track-label changes (not committed)
- **Command:**

```bash
cd benchmarks/F1App.Benchmarks
dotnet run -c Release --filter '*' --job short --exporters markdown json
```

Result: **15 benchmarks, 0 errors**, 174.25 s (re-measured after the 2026-12-19 review fixes). Raw BDN artifacts are intentionally untracked
(`BenchmarkDotNet.Artifacts/`); the tables below are the durable baseline.

## BenchmarkDotNet baseline

Short job: `IterationCount=3`, `LaunchCount=1`, `WarmupCount=3`. `-` means no managed allocation reported.

| Class | Method | Mean | StdDev | Allocated | Gen0 |
| --- | --- | ---: | ---: | ---: | ---: |
| `CompareRenderBenchmarks` | `TwoSpeedTraces` | 1.865 ms | 0.0136 ms | 1,000 B | — |
| `DiagnosticsBenchmarks` | `DigestFromLog` | 5,949.6 ns | 571.46 ns | 32,081 B | 5.1117 |
| `DiagnosticsBenchmarks` | `ScrubPath` | 215.5 ns | 0.42 ns | 312 B | 0.0496 |
| `DiagnosticsBenchmarks` | `BuildIssueUri` | 1,761.0 ns | 9.60 ns | 5,608 B | 0.8926 |
| `LapChartRenderBenchmarks` | `TwentyCarsSixtyLaps` | 2.236 ms | 0.0133 ms | **0 B** | — |
| `LapChartRenderBenchmarks` | `WithText` | 2.292 ms | 0.0090 ms | 4,000 B | — |
| `PayloadCacheBenchmarks` | `ReadMiss` | 173.1 µs | 2.90 µs | 3.25 KB | 0.4883 |
| `PayloadCacheBenchmarks` | `WriteThenReadHit` | 5,044.2 µs | 47.98 µs | 5.5 KB | — |
| `ReplayPauseGateBenchmarks` | `PauseThenResume` | 112.1 ns | 1.58 ns | 176 B | 0.0280 |
| `RingBufferBenchmarks` | `FillAndCopy` | 3.293 µs | 0.0028 µs | 0 B | — |
| `SnapshotStoreBenchmarks` | `Apply512Frames` | 11.639 µs | 0.0966 µs | 0 B | — |
| `SnapshotStoreBenchmarks` | `ReadIntoBuffer` | 9.149 µs | 0.0215 µs | 0 B | — |
| `TimingParseBenchmarks` | `ParseTwentyCars` | 14,293.4 ns | 5.86 ns | 2,512 B | 0.3967 |
| `TimingParseBenchmarks` | `ParseEmptyFrame` | 443.8 ns | 1.03 ns | 72 B | 0.0114 |
| `TrackRenderBenchmarks` | `TwentyCarsOnTheMap` | 403.2 µs | 0.46 µs | 3.13 KB | 0.4883 |

Notes:
- `WriteThenReadHit` is SQLite file I/O and varies between short runs; this baseline run measured 5,044.2 µs.
- The lap-chart geometry benchmark explicitly passes `drawText: false`; `WithText` is the text-inclusive case.
- `TrackRenderBenchmarks` and `CompareRenderBenchmarks` include `drawText: true` (default).

## MAUI Pit Wall replay tick — 2026-12-20

Measured `PitWallViewModel.Tick()` on the actual 66 ms MAUI dispatcher timer in the Windows Release **Timing**
section, without a debugger. The timed interval includes generation checks, the recorded-frame store read/copy,
telemetry formatting, and synchronous row/Focus property updates and notifications. It excludes other timer work
(badge, pause control, scheduling), later UI layout/rendering, and renderer/GPU work. It is not a frame-time budget.

Windows 11 Pro build 26300, Core i5-10500, .NET SDK 11.0.101, source `49f8f90`. The real Yas Marina Race opening
window (`session_key=11436`) held 2,464 samples, 22 cars and 22 classification rows. `Ready` means the recording
was playing; `Ended` means subsequent ticks read the last frame. Discarded the first 20 successful ticks per phase.

| Replay phase | Ticks sampled | Median | p95 | Max | Median managed B/tick | p95 managed B/tick |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Playing (`Ready`) | 128 | 37.55 µs | 414.6 µs | 610.3 µs | 2,824 | 4,000 |
| Ended, last recorded frame | 128 | 18.20 µs | 47.3 µs | 63.6 µs | 2,936 | 2,936 |

Reproduce from Git Bash on Windows in a **disposable** checkout. The probe patch is not applied to the app source
in the repository. Close other test builds, leave Pit Wall on Timing, and let the Yas Marina replay finish without
pausing or navigating away. If it does not start automatically, select that race and replay its Race session first.

```bash
patch="$PWD/benchmarks/F1App.Benchmarks/pitwall-tick-probe.patch"
probe=$(mktemp -d)
git archive 49f8f90 | tar -xf - -C "$probe"
cd "$probe"
git apply --check "$patch" && git apply "$patch"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
unset F1APP_PITWALL_NOTICK F1APP_SMOKE F1APP_STRESS F1APP_PHONE
export F1_TICK_PROBE_DIR=$(cygpath -aw "$PWD")
./src/F1App.App/bin/Release/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe
```

The `pitwall-tick-{Ready,Ended}-11436.csv` files contain 128 successful reads each. Convert each row with
`time_us = 1e6 * ticks / frequency` and use nearest-rank p95. `bytes` is the current UI thread's managed allocation
delta, not process-wide or native allocations. Capture results once per fresh process; keep the recording, row count,
and view the same for comparisons. The allocation/clock probe has small overhead and no empty-loop subtraction.
No optimization or CI threshold follows from this one Windows measurement; Android and Focus paint were not timed.

## Allocation guard baseline (enforced by tests)

These tests measure managed allocation with `GC.GetAllocatedBytesForCurrentThread()` after warm-up.
They run in the normal Release test suites and fail if a future change exceeds the budget.

| Guard | Measured baseline | Budget | File |
| --- | ---: | ---: | --- |
| 20-car timing frame parse | 2,512 B/frame | ≤ 3,072 B | `tests/F1App.Telemetry.Tests/TimingDataParserAllocationTests.cs` |
| Empty timing frame parse | 72 B/frame | ≤ 512 B | `tests/F1App.Telemetry.Tests/TimingDataParserAllocationTests.cs` |
| Repeated 20-car lap-chart geometry draw | 0 B/draw | ≤ 512 B | `tests/F1App.Visuals.Tests/LapChartAllocationTests.cs` |

The lap-chart test also asserts that cached paths are invalidated when the chart or canvas size changes.

## Comparison and update rules

1. Rerun the command above on the same hardware class; inspect the generated `*-report-github.md` files.
2. Treat a throwing benchmark, a failed allocation guard, or a **≥2× regression on a hot path** as blocking.
3. Do not gate CI on wall-clock means; CI runs the same short job and uploads artifacts (`.github/workflows/ci.yml`).
4. When an intentional change moves a number, rerun all 15 benchmarks and update this file (date, host, table, guards)
   in the same change. Record the reason and the before/after delta in `docs/agent/findings.md`.
