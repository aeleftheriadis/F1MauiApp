# Implementation Plan: UI and UX review with research

**Branch**: `005-ui-ux-review` | **Spec**: [spec.md](spec.md) | **Date**: 2026-12-27

## Summary

Walk the nine screens and pushed detail pages on Windows desktop and Android, record what a person sees with
screenshots and measurements, research established UI/UX patterns for data-heavy companion apps with cited
sources, and produce a prioritised recommendation list. No product code changes.

## Technical Context

- **Platforms**: Windows Debug exe (`net11.0-windows10.0.19041.0/win-x64/F1App.App.exe`) and Android emulator
  (`emulator-5554`, package `org.f1telemetry.companion`), both Debug builds with the Ailoha agent.
- **Capture**: existing `docs/deploy/ui-review-walkthrough.md`; Ailoha (`~/.ailoha/bin/ailoha.exe`) for
  screenshots/tree/hittest; adb `screencap` and `uiautomator dump` as fallback; Windows screenshot via Ailoha.
- **Evidence**: screenshots under `%TEMP%\f1-review-2026-12-27\` with per-screen notes; durable summary in
  `docs/research/2026-12-27-ui-ux-review.md` and `docs/agent/findings.md`.
- **Research**: primary sources only (WCAG 2.2, Material Design 3, Fluent 2, Apple HIG, NN/g, Baymard) with
  URLs checked before citing.
- **Heuristics**: frictionless insight-to-action, quality craft, trustworthy building (as the existing walkthrough
  names), plus contrast, target size, typography, hierarchy, loading/empty/error states, density and copy.
- **Constraints**: no simulated data, no code fixes, accessibility items already open (native speech, Gate B)
  listed and linked, not blocking.

## Constitution Check

- Principle II: review only real states and real provider reasons; no invented screenshots or data.
- Principle III: every recommendation cites a measured observation or a cited source.
- Principle V: no behaviour change, so no new tests are required; the existing suites and builds must stay green.

## Project Structure

- `specs/005-ui-ux-review/{spec.md,plan.md,tasks.md}`
- `docs/research/2026-12-27-ui-ux-review.md` (per-screen findings + research + prioritised list)
- `docs/agent/findings.md`, `docs/agent/tasks.md`, `TODOs.md` (ledger updates)
- `README.md`/`docs/deploy/ci.md` + version locations (patch bump for the docs PR)

## Tasks

1. Capture all nine screens and pushed detail pages on Android and Windows (current data, theme/state where
   reachable); record measurements (target sizes, contrast, density, overflow, hierarchy).
2. Research cited patterns and platform conventions; write `docs/research/2026-12-27-ui-ux-review.md`.
3. Write prioritised recommendations with evidence, screen/file references and effort/impact.
4. Update findings/tasks/TODOs; verify docs and builds; bump version; open PR.

## Complexity Tracking

Documentation/research only; no product code changes.
