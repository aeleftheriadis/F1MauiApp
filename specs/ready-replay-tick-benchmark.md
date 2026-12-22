# Spec: Replay tick benchmark

Status: done (Windows dispatcher evidence)
Owner: human
Created: 2026-12-19

## Measured path

The 2026-12-20 Windows Release Timing probe at `49f8f90` timed synchronous
`PitWallViewModel.Tick()` work on the 66 ms MAUI dispatcher timer: generation checks, frame
store read/copy, formatting, and row/Focus property updates and notifications. It measured
managed allocations on the UI thread, not native allocations, later layout or frame paint.
The real Yas Marina Race opening window (`11436`) contained 2,464 samples and 22 cars. The probe
discarded the first 20 successful ticks in each phase before capturing 128 per phase.

| Phase | Median | Nearest-rank p95 | Max | Median managed B/tick |
| --- | ---: | ---: | ---: | ---: |
| Playing (`Ready`) | 37.55 µs | 414.60 µs | 610.30 µs | 2,824 |
| Ended | 18.20 µs | 47.30 µs | 63.60 µs | 2,936 |

## Acceptance evidence

- [x] The [baseline](../benchmarks/F1App.Benchmarks/BASELINE.md#maui-pit-wall-replay-tick--2026-12-20)
  records the path, environment, commands, timing, allocations, and probe overhead.
- [x] The T.8 plan owner's recomputation of both saved CSVs matches the baseline. This was not a new app run.
- [x] The probe passed check, apply and reverse-check on a disposable archive of `49f8f90`.
- [x] The current benchmark project built in Release. The retained 2026-12-20 BenchmarkDotNet log confirms
  15/15 executed, all 15 processes exited zero (163.21 s); the suite was not rerun during closeout.

See the [T.8 closeout](../docs/agent/findings.md#2026-12-22--replay-tick-evidence-closeout) for the retained
logs and locked build command. Follow the baseline's reproduction commands only in a disposable copy.
The probe was not applied to production source. No optimisation, Android timing, frame-time claim, or wall-clock
CI gate follows from this one Windows measurement.
