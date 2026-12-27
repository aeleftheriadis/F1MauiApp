# Feature Specification: UI and UX review, with research into better UI/UX

**Feature Branch**: `005-ui-ux-review`

**Created**: 2026-12-26

**Status**: Active

**Input**: User request: "check ui and start research about better ui and ux"

## Problem

The app has grown screen by screen under one developer and several agents. Visual consistency, hierarchy,
readability and interaction choices have been fixed only where a bug was caught. Nobody has reviewed the whole
app against current mobile and desktop UI/UX practice and written down what is weak and why.

## Goals (to refine when the feature is picked up)

- Walk every screen on Windows desktop and Android (phone and wide layout) and record what a person sees:
  hierarchy, primary action, loading/empty/error states, density, touch targets, contrast, typography and copy.
- Research better UI/UX for this kind of data-heavy companion app: established patterns for tables in motion,
  telemetry views, timeline/strategy strips and long lists on phones, and platform-native conventions for
  Android and Windows.
- Produce a prioritised list of concrete changes with evidence (screenshots, measurements, references), not a
  redesign in code.

## Non-Goals

- No implementation in the first pass. Changes come later as separate specs.
- No new data sources and no simulated content; a review of what exists.
- No redesign of the brand identity unless the research finds it blocks readability.

## Resolved questions (2026-12-27)

- **Screen scope:** all nine screens (Weekend, Timing, Track, Results, Strategy, Compare, Facts, News, Settings)
  plus pushed detail pages, on Windows desktop and Android.
- **Method:** the existing Ailoha walkthrough (`docs/deploy/ui-review-walkthrough.md`), the app's own screenshots
  and Debug fixtures for loading/error states, plus a heuristic checklist and a cited research note.
- **Deliverable:** research and findings only; no product code changed in this pass.
- **Accessibility:** record what can be checked statically/on-device (targets, contrast, labels) and link the
  already-open items (native speech, Gate B); do not block on them.

## Acceptance (draft)

- A findings document in `docs/` with a per-screen table and screenshots on both platforms.
- A research note under `docs/research/` with cited sources on data-heavy mobile/desktop UI/UX patterns.
- A prioritised recommendation list in `docs/plan.md` or `docs/agent/tasks.md`; no code changed in this pass.

## Assumptions

- The existing screenshots in `docs/agent/findings.md` and the UI runbook are a starting point, not a substitute
  for a current walk.
