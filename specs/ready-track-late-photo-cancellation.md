# Spec: Track late-photo cancellation

Status: ready
Owner: human
Created: 2026-12-19

## Problem

Track's standalone atlas clears the old illustration when a selection fails, and a controlled late
outline was verified. A late **photo** completion after the selection changes is still unverified
and could restore old art/credit/loading. Source: [`docs/plan.md` §T.8 Task 2](../docs/plan.md),
[`docs/agent/tasks.md`](../docs/agent/tasks.md).

## Goals

- Prove that a stale photo/outline/auxiliary completion from a previous selection cannot restore
  old Track art, credits or busy state.
- Fix the cancellation/generation boundary if the reproduction fails.
- Keep the standalone atlas and replay map independent and real-data only.

## Non-Goals

- No new image request pattern or provider.
- No marker projection onto a different atlas geometry.
- No change to the existing replay generation contract beyond the minimal stale-completion guard.

## Current Behavior

Track selection resets state on change and uses selection generations for outline/photo/auxiliary
work. Ailoha verified Yas Marina → Jeddah 404 on Windows and Android; a deliberately delayed real
Melbourne outline could not replace Jeddah on Windows. A delayed photo completion was not proven.

## Desired Behavior

Extend the existing cancellation/generation guard so every photo, credit and busy/status completion
is checked against the current selection generation. A late previous photo must not set the current
image, credit, loading flag or canvas invalidation. Add a controlled test or deterministic harness
that holds the photo completion, switches selection, then releases it.

## Acceptance Criteria

- [ ] A controlled late-photo scenario shows no stale image, credit, loading state or canvas
  invalidation after selection changes.
- [ ] Stale outline, photo and auxiliary completions are all guarded consistently; errors follow the
  same rule.
- [ ] The standalone atlas still works with no replay, and replay markers appear only with matching
  replay geometry/identity.
- [ ] Existing Track selection/atlas tests pass; Windows and Android builds succeed.
- [ ] Evidence (test name and/or Ailoha scenario/screenshot) is recorded in `docs/agent/findings.md`.

## Edge Cases

- A photo finishes after selection changes but before the new outline arrives.
- Selection changes twice while one request is in flight.
- Error/empty image response after an illustrated venue; credit must clear with the image.
- Replay context switching while atlas browsing is active.

## Suggested Approach

Reuse the existing selection generation and cancellation token pattern; do not add a parallel
state machine. Make the image-loading seam injectable in a test or add a deterministic test hook in
the app's existing test strategy. Keep the change small.

## Testing Plan

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet test tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
```

## Documentation Updates

Update `docs/plan.md` §T.8 Task 2 and `docs/agent/tasks.md` once the late-photo path is proven.

## Risks / Open Questions

- If the current architecture cannot inject a delayed photo without product changes, document the
  missing seam and keep the manual Ailoha evidence as partial rather than claiming automated proof.
