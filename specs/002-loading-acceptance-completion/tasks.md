# Tasks: Loading acceptance completion and Track page race

**Input**: `specs/002-loading-acceptance-completion/spec.md` and `plan.md`

## Story 1 — Android loading walkthrough (P1)

- [x] T001 Build the Android fixture APK (`-p:FactsLoadingUiTest=true -p:EmbedAssembliesIntoApk=true`) and install
  it on `emulator-5576`.
- [x] T002 Launch the fixture app, read the agent port from logcat, forward it and run
  `FactsLoadingUiChecks.py --serial emulator-5576 --port <port>`; record PASS lines and captures.

## Story 2 — Themes and 1.3x text (P2)

- [x] T003 Repeat T002 with system dark mode on.
- [x] T004 Repeat T002 with `font_scale` 1.3; check the status text is present and not clipped.
- [x] T005 Restore emulator font scale and dark mode.

## Story 3 — Track page-level race (P3)

- [x] T006 Attempt a deterministic page-level check for out-of-order completion and disposal; record the result or
  why no seam exists and what covers it instead.

## Closeout

- [x] T007 Update `docs/agent/findings.md` and `docs/agent/tasks.md`; commit, bump version, PR.
