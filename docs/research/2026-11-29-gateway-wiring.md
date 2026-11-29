# Wiring the screens to a gateway timetable: what is left, as a checklist

**Question.** Plan §G says the gateway decision is closed and only deployment and wiring remain; §H says the screens
must render a Blacktop timetable as timings only, with replay disabled and a line saying why. Before that could be
wired, `TimetableComposer` had a defect that made it unsafe to render: `BlacktopSession` dropped the provider's
`endTime`, so every Blacktop slot was built with `Start == End`, and `WeekendPhaseCalculator` reads `now >= End` as
finished. This lane fixed the defect inside `src/F1App.Telemetry` and this file records the rest of the work.

**Date.** 2026-11-29. **Method.** Read the composer, the Blacktop client and its pinned payloads, the domain phase
calculator and every caller in `src/F1App.App`; ran the Telemetry test project. No gateway deployment, no emulator, no
HTTP request — the provider payload shape below is the one already pinned in `BlacktopClientTests`, captured from a
real free-plan answer on 2026-11-28.

## 1. What this lane closed

| Defect | Where | Now |
| --- | --- | --- |
| `endTime` never read | `BlacktopSessionRow` had no `endTime` property and `BlacktopSession` had no end at all | `endTime` is deserialised into `BlacktopSession.EndsAt`, a `DateTimeOffset?`; absent or empty stays null |
| `Start == End` invented for every Blacktop slot | `TimetableComposer.LoadAsync` passed `session.StartsAt` twice | a session without a window is not turned into a slot: the round is refused with `HttpFailure(502, "Blacktop published no session window for <names> of <meeting>")` |
| A zero-length row indistinguishable from a real one | same | there is no zero-length slot to draw: the reason names the session instead |

The rule lives in one place, with the comment above it: a slot needs `StartsAt` and `EndsAt` and `EndsAt > StartsAt`.
`SessionSlot.End` is not nullable in `src/F1App.Domain/WeekendPhase.cs:16-22`, which is why the composer refuses
rather than represents a missing window; that is the boundary this lane could not move.

New tests, all four of which fail against the old behaviour (verified by patching `End == Start` back in and running
them):

* `BlacktopClientTests.GetFormulaOneEventsAsync_ReturnsRoundsWithTheirSessionSchedule` — `EndsAt` is `08:00Z`.
* `BlacktopClientTests.GetFormulaOneEventsAsync_ASessionWithoutAnEndTime_ReadsAsNoEndNotAsNoDuration` — absent and
  empty `endTime` both read null.
* `TimetableComposerTests.LoadAsync_BlacktopFallback_KeepsTheProvidersOwnWindowAndTheRunningSessionReadsAsRunning` —
  the composed FP3 slot is 14:30Z–15:30Z and `WeekendPhaseCalculator` says `InSession` at 14:45Z.
* `TimetableComposerTests.LoadAsync_BlacktopSessionsWithoutAWindow_ReportsThemInsteadOfClosingSlotsAtTheirStart` — a
  round whose Qualifying has no `endTime` and whose Race ends where it starts is refused, naming both.

`dotnet test tests/F1App.Telemetry.Tests` → 279 passed, 0 failed. `dotnet format --verify-no-changes` clean for
`src/F1App.Telemetry` and the test project.

## 2. The checklist for the page side

Nothing below is verified: it is the reading of the code as it stands, not a result.

- [ ] **Replace the loader at the four call sites.** `ResultsViewModel` (`src/F1App.App/Features/Results/ResultsViewModel.cs:35,44`),
  `StrategyViewModel` (`.../Strategy/StrategyViewModel.cs:27,31`), `WeekendViewModel`
  (`.../Weekend/WeekendViewModel.cs:43,47`) and `DefaultSessionResolver`
  (`src/F1App.App/Services/DefaultSessionResolver.cs:18,24`) all take `OpenF1WeekendLoader` and switch on
  `WeekendSchedule`. `TimetableComposer.LoadAsync` returns `FetchResult<WeekendTimetable>`, so each needs the extra
  unwrap and has to keep `Source` and `TelemetryAvailable` beside the schedule — `TelemetryAvailable` is the flag the
  replay affordance keys on, and it is only true on the OpenF1 path.
- [ ] **The replay-disabled line.** `ResultsPage.cs:46` owns the "Replay this session" button and
  `DefaultSessionResolver.cs:51` (`slot.HasTelemetry()`) already skips keyless slots when picking what to replay. The
  button must be hidden or disabled *with the reason on screen* when `TelemetryAvailable` is false: §H's sentence is
  "this timetable is timings only", not an empty screen. `SessionSlot.SessionKey` stays null on the Blacktop path, so
  the guard already exists; only the sentence is missing.
- [ ] **Render a refused round as its reason.** The composer now answers `502` with
  `Blacktop published no session window for <session names> of <meeting>`; every screen that handles `FetchResult`
  already prints `HttpFailure.Reason`, so this needs no new branch — but it must not be turned into "no timetable".
- [ ] **Move the gateway token out of `Preferences`.** `AppSettings.GatewayToken`
  (`src/F1App.App/Services/AppSettings.cs:53-54`) persists to `Preferences`, which is plain app storage;
  `docs/deploy/blacktop-proxy.md` says `SecureStorage`. The token is the only thing between a reader's 250 provider
  requests a day and anyone who copies it. Either use `SecureStorage` or record why the weaker store is acceptable.
  Nothing is exposed today only because the field is empty by default.
- [ ] **Decide the restart.** `MauiProgram.cs:183-185` reads the address and token once, when `BlacktopClient` is first
  resolved, so editing them in Settings needs an app restart. Settings says nothing about that: either say it, or
  resolve a client per call.
- [ ] **Worker parity, when anyone reads the aggregate.** `tools/blacktop-proxy/src/index.js:248` still has the same
  defect this lane just removed: `end: session.endTime ?? session.startTime`. The app does not read `/v1/weekend`
  today — `BlacktopClient.ProxyPath` maps onto `/f1/events`, the raw provider rows — so it is latent, not live. Any
  client that starts reading the aggregate inherits zero-length Blacktop sessions.
- [ ] **Watch the first real deployment for refusals.** The failure path exists for a payload shape nobody has
  measured: every captured Blacktop schedule row carries both times. If a future round publishes `startTime` without
  `endTime`, the hub will show the reason instead of the weekend. If that turns out to be common, the durable fix is
  `SessionSlot.End` as `DateTimeOffset?` in `src/F1App.Domain/WeekendPhase.cs` plus a `WeekendPhaseCalculator` that
  treats an open window as still to come — a Domain change, deliberately not made here.
- [ ] **Still unverified after this lane:** an Android build of the app head (no SDK on this machine), the composer
  against a deployed Worker, and the screen rendering of a Blacktop timetable.
