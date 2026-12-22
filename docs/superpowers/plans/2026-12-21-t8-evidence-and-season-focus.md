# T.8 Evidence and Season Focus Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Reconcile the Track and replay-tick evidence tickets and fix Windows keyboard focus after Back from Season Race Detail.

**Architecture:** Keep focus restoration in `SeasonHubPage` and leave the existing push/pop and scroll behavior intact. Track and benchmarking are evidence-only unless their checks expose a defect.

**Tech Stack:** .NET MAUI, Ailoha, Appium/xUnit, BenchmarkDotNet and the existing dispatcher probe.

**Specs:** [Track late photo](../../../specs/ready-track-late-photo-cancellation.md), [Replay tick](../../../specs/ready-replay-tick-benchmark.md), [Navigation residual](../../../specs/ready-navigation-residual-evidence.md).

## Global Constraints

- Use real race data in the app. No provider, navigation architecture, or CI wall-clock gate changes.
- Build Windows and Android; record separate Ailoha interaction and screenshot evidence for the UI change. Report an unmet provider/device prerequisite, not a pass.
- Commit reviewed changes locally as requested; do not push or open a PR on this request.

## Review Focus

- Back from the exact detail page must restore focus to the same race action without moving the viewport.
- A recycled, detached or rebound button must not receive focus; unrelated navigation must not steal it.
- A provider refusal is a blocked UI check, not a regression result; keyboard focus is not screen-reader speech.
- Track's old photo must not restore art, credit, busy state, or canvas invalidation; owner-visible observations and untested auxiliary paths stay separate.
- The benchmark measures synchronous Windows dispatcher work, not frame paint, Android time, or a target budget.

---

### Task 1: Track late photo — evidence only

- [x] Open the existing Windows and Android gated probe logs and verify generation 2→3, no photo/credit/notifications, and busy/status owned by Monte Carlo.
- [x] Inspect the current `CircuitMapViewModel` guards and diff from the measured revision. Record the proof and any untested edge cases in `specs/ready-track-late-photo-cancellation.md`, `TODOs.md`, and `docs/agent/tasks.md`. Do not add instrumentation to production code.

### Task 2: Replay tick — evidence only

- [x] Recompute median, nearest-rank p95, and max from both 128-row Yas Marina CSVs; confirm 37.55/414.60/610.30 µs playing and 18.20/47.30/63.60 µs ended, plus managed allocation medians of 2,824 and 2,936 bytes.
- [x] Check that `benchmarks/F1App.Benchmarks/pitwall-tick-probe.patch` applies to a disposable copy of `49f8f90`; verify the documented BenchmarkDotNet suite result and build the current benchmark project. Record the result in `docs/agent/findings.md`, `TODOs.md`, and the benchmark spec. Do not claim a fresh app measurement from recomputing the CSVs.

### Task 3: Windows Season Back keyboard focus

- [x] **Red:** In the Debug app, Ailoha `ui navigate //season`, `ui focus season.details.R02`, and `ui prop get season.details.R02 IsFocused`. Open the Chinese GP details and use Back. Wait for Season and assert the unchanged viewport and `IsFocused=True` on the same action; the unmodified app is expected to fail the focus assertion. Save the result and screenshot under `D:/F1GatePrTest/season-focus/`.
- [x] **Green:** In `src/F1App.App/Features/Season/SeasonHubPage.cs`, remember the initiating button and its race only for a successful, eligible detail navigation. At the completed return from that exact page, consume the pending target once and request Windows keyboard focus only if the button is still attached and bound to that race. No scroll jump, semantic-focus request, global navigation hook, or catalog reload.
- [x] Repeat the Ailoha assertion and verify ordinary tab navigation and Archive detail do not focus a stale Season action. Build and exercise the route on Android; if Season HTTP 403 persists, capture that state rather than treating another route as a pass. Update findings, tasks, the walkthrough, and §T.8 without closing unrelated gates.
- [x] Run the focused check and the full available suites and make the scoped local Conventional Commit. [Results and external limits](../../agent/findings.md#2026-12-22--windows-season-detail-back-keyboard-focus).
- [x] Final independent standards and spec reviews against the starting commit. Review completion does not close
  the unverified acceptance criteria in the linked specs.
