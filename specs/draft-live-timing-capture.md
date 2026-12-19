# Spec: Live timing capture and parser decision

Status: draft
Owner: human
Created: 2026-12-19

## Problem

Live timing is blocked by ADR-009. The transport works (`OfficialLiveTimingClient` negotiates,
connects and acknowledges the handshake), but the payload shape has never been observed in a live
session. The plan says the next step is a capture, then either promote `TimingDataParser` to a real
source or retire it as "shape never observed". Source: [`docs/plan.md` §6](../docs/plan.md),
[`docs/agent/tasks.md`](../docs/agent/tasks.md).

## Goals

- Capture a real live-session frame fixture using the existing probe/observer.
- Decide from observed data whether `TimingDataParser` should become a real telemetry source or be
  retired.
- Keep the opt-in, observe-only safety boundary until the decision is implemented.

## Non-Goals

- No live data on any screen by default; no change to the Settings opt-in default.
- No invented fixture or synthetic frame claiming to be live.
- No deployment, credential or provider-rule bypass.

## Current Behavior

`OfficialLiveTimingClient` can connect and write frames to `live-frames.jsonl`; `TimingDataParser`
is unit-tested against a community-documented fixture but never receives live data. The probe is
`tools/live-probe/probe.cs` and prints a verdict (data arrived / hub silent / file not valid JSONL).

## Desired Behavior

When a live session is available, run the existing probe/observer and commit only a non-secret,
reviewable fixture or a documented retirement note. If data arrives and the parser shape matches,
add the fixture to tests and implement the smallest safe promotion path (still opt-in and not
feeding the store until enabled). If the hub stays silent or the shape is unusable, document the
observed result and retire the parser path rather than adding speculative code.

## Acceptance Criteria

- [ ] A real capture is recorded with session metadata, UTC timestamps and the probe verdict; no
  credentials or private data are included.
- [ ] The capture is either committed as a deterministic test fixture with a parser test, or the
  retirement decision is recorded with the observed evidence.
- [ ] If promoted: parser tests pass against the real fixture and malformed/partial frames are
  covered; the Settings toggle still defaults off and no screen is fed without opt-in.
- [ ] If retired: references/docs state why and no dead code path implies live timing works.
- [ ] Existing Telemetry tests, format checks and Windows/Android builds pass.

## Edge Cases

- Hub silent, keepalive-only, malformed/non-JSONL output, partial frames and reconnect noise.
- Data arriving only during an active session; live-session API restrictions and licensing.
- Multiple frame types, ordering, duplicates and missing fields.

## Suggested Approach

Use the existing observer/probe first; do not build a new client. Keep the fixture tiny and
redacted if needed. Run the promotion/retirement decision in a small commit after the capture, not
in the same change as a UI feature.

## Testing Plan

Current gate command from `docs/agent/tasks.md`:

```bash
dotnet run tools/live-probe/probe.cs -- <file.jsonl> <seconds>
```

Once a fixture exists or code changes are made, also run:

```bash
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
```

## Documentation Updates

Update `docs/plan.md` §6, `docs/agent/tasks.md`, and Settings/live-timing documentation with the
observed capture date and decision.

## Risks / Open Questions

- Blocked until a real live session is available and anonymous access is permitted.
- Licensing/terms for live timing remain a separate decision; capture does not imply permission to
  ship live data.
