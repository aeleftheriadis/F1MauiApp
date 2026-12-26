# Spec: Document the OpenF1/Jolpica round-number seam

Status: done (comment and regression coverage verified 2026-12-25)
Owner: human
Created: 2026-12-19

## Problem

OpenF1 and Jolpica can number a season's rounds differently: OpenF1 called Qatar round 23 while
Jolpica called it 22 (measured 2026-11-30). The app currently crosses only through date-verified
calendar matching, but a future caller could pass a timetable slot's round directly to a Jolpica
client. The plan records this as a latent trap deserving a comment/guard at the seam. Source:
[`docs/plan.md` §T.7](../docs/plan.md).

## Goals

- Make the provider-specific round identity explicit at the boundary.
- Prevent a future caller from mixing an OpenF1 meeting round with a Jolpica season round without a
  verified calendar date/identity.
- Add a regression test/documentation note without changing current behavior.

## Non-Goals

- No cross-provider round mapping or guessed round conversion.
- No schema or navigation change.
- No change to the existing date-based `CalendarMatch`/`ArchiveRaceDetailResolver` contract.

## Current Behavior

Archive races carry Jolpica rounds; Track/Timetable/OpenF1 meetings carry OpenF1 round/meeting
numbers. `CalendarMatch` and `ArchiveRaceDetailResolver` resolve by date where a cross-provider
detail lookup is needed. The [seam review](../docs/agent/findings.md#2026-12-25--ledger-and-future-round-guard-reconciliation) confirmed the existing comments and date-match regression coverage.

## Desired Behavior

Document the numbering difference beside the relevant provider/calendar boundary and add a test or
narrow type/guard that makes an accidental raw-round crossing visible. Existing date-verified paths
stay unchanged.

## Acceptance Criteria

- [x] A concise comment or XML doc at the provider/calendar seam explains that OpenF1 and Jolpica
  rounds are independent and must be joined by verified date/identity. `CalendarReconciler.cs` documents
  this on `CalendarMatch` and `CalendarReconciler`, keeping `MeetingKey` distinct from Jolpica's `Round`.
- [x] A regression test or explicit guard covers the dangerous path (for example, a calendar match
  with mismatched rounds still resolves by date or does not resolve on unverified input).
  `CalendarReconcilerTests.Reconcile_MatchesOnDateNotOnNameOrMeetingKey` pins a wrong-date candidate
  whose round equals the meeting key and an unmatched meeting; `ArchiveRaceDetailResolverTests` covers
  unique, ambiguous, missing and refused date resolution.
- [x] No behavior changes for existing verified race detail selection, Archive navigation or
  timetable loading; the existing date join and Archive/Timetable paths are unchanged.
- [x] Telemetry tests, format checks and Windows/Android builds pass: 2026-12-25 Telemetry 525/525,
  `dotnet format --verify-no-changes` clean for Telemetry and Telemetry.Tests, and Windows/Android
  Release and Debug builds 0 errors / 0 warnings.

## Edge Cases

- Cancelled rounds cause gaps in one provider's numbering.
- Same venue/circuit in different seasons or repeated venue names.
- A provider calendar missing a round or returning a different round count.
- A future caller passing an OpenF1 round into a Jolpica request; the guard/comment should stop it.

## Suggested Approach

Keep this small: prefer a named helper or comment at `CalendarMatch`/`ArchiveRaceDetailResolver`
plus a focused test over a new abstraction. Do not introduce a general provider identity framework.

## Testing Plan

```bash
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
```

## Documentation Updates

Update `docs/plan.md` §T.7 once the seam note/guard lands.

## Risks / Open Questions

- If existing code already has an adequate guard, the change may be comment/test-only; verify before
  adding new types.
