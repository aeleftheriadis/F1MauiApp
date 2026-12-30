# Tasks: Track stale-guard runtime acceptance

**Inputs**: [spec](spec.md), [plan](plan.md), [fixture decision](research.md), [states](data-model.md),
[validation runbook](quickstart.md).

## Phase 1: Setup

- [x] T001 Confirm Windows Ailoha and Android device availability; record revision and isolated fixture identities per `specs/006-track-stale-guard-runtime/quickstart.md`.

## Phase 2: Foundational probe

- [x] T002 Wire the Follow and atlas barriers and checkpoint trace using `src/F1App.App/Services/DeviceHttpFixture.cs` and, only if needed, a disposable fixture copy of `src/F1App.App/Features/TrackMap/TrackMapPage.cs`. Cover the [Follow load](data-model.md), [Atlas detail load](data-model.md), [UI snapshot](data-model.md) and [Redraw observation](data-model.md) fields of the evidence record.

## Phase 3: User story 1 — Atlas stays current (P1)

**Independent test**: For each platform, observe the current-load positive control and run the fault and success
cases with atlas still held when the stale continuation runs. Inspect one pending and one settled Ailoha
capture per case and platform.

- [x] T003 [P] [US1] Run Windows positive control and fault/success overlaps per `specs/006-track-stale-guard-runtime/quickstart.md`; retain Windows trace and captures.
- [x] T004 [P] [US1] Run Android positive control and fault/success overlaps per `specs/006-track-stale-guard-runtime/quickstart.md`; retain Android trace and captures.

## Final phase: Acceptance and handoff

- [x] T005 Compare traces against FR-001–FR-004 and SC-001–SC-003; record passes, failures or exact blockers in `docs/agent/findings.md` and update `docs/agent/tasks.md` and `TODOs.md`. If behavior fails, record a reproducible defect before proposing any fix.

**Closeout (2026-12-30):** Both isolated Debug builds succeeded. Both platforms passed the positive control
and the two ordered overlaps; all ten Ailoha captures were inspected. See
[device evidence](../../docs/agent/findings.md#2026-12-30--track-stale-guard-runtime-acceptance).

## Dependencies and parallel work

T001 → T002 → T003 and T004 in separate fixture instances → T005. Run one platform first for a probe smoke
check if resources are shared. One platform alone does not close the story.

## Implementation strategy

Deliver the ordered two-platform acceptance evidence for US1. Do not expand to other Track races or change
product behavior as part of this verification task.
