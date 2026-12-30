# Research: Track stale-guard runtime acceptance

## Decision: Reuse the isolated fixture, not a live-provider race

`DeviceHttpFixture` and the fixture app ID already provide a controllable network path on both targets.
A live race between requests cannot prove the ordering, and the 2026-12-20 late-photo probe exercised a
picker change, not the current Follow → Atlas page continuations. See
[ready-track-late-photo-cancellation.md](../ready-track-late-photo-cancellation.md).

Use a published recorded session and a distinct published atlas circuit. Place a barrier late enough in atlas
loading that the pending status belongs to that circuit; use checkpoint acknowledgements rather than delays.
The existing fixture can hold HTTP, but the shared client times out after 20 seconds and provider adapters may
return typed results instead of throwing. If either prevents a valid run, use temporary Debug-only instrumentation
in a disposable copy around the real Follow awaited operation and Atlas pending path; don't add a production API
or weaken a guard. Observe actual entry into the page catch for the fault case. Temporarily bypassing a guard as
an optional sensitivity check is only acceptable in the disposable test build, never in the evidence baseline.

**Alternatives considered**: A screenshot-only mode switch proves navigation, not a stale completion. The
existing managed stale-outline checks prove view-model behavior, not page status or redraw on Windows/Android.
Use both as cross-checks, not substitutes for this probe.
