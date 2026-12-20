# FetchResult: Nothing Published Implementation Plan

> **For agentic workers:** After approval, use `superpowers:executing-plans` for inline execution or `superpowers:subagent-driven-development` if the user requests delegation. Steps are tracked with checkboxes. Do not edit product code until approved; do not commit or push without a separate explicit request.

**Goal:** Tell a reader when data was not published without presenting that state as a failed HTTP request, and never describe a failed read as unpublished data.

**Architecture:** Add one explicit absence case to the existing `FetchResult<T>` union. Adapters and loaders decide whether required data is absent; the existing cache and fallback policies operate on that typed result. A single MAUI-free formatter handles ordinary status text; view models still own their state and source-specific notices.

**Tech Stack:** .NET 11, C# 15, MAUI, xUnit/VSTest, existing fake HTTP handlers and SQLite fixtures.

**Spec:** §T.1 in [`docs/plan.md`](../../plan.md), informed by F1 in the [architecture review](../../research/2026-11-30-architecture-review.md) and the [resumed session findings](../../agent/findings.md#2026-12-06--agy-handoff).

> **Status (2026-12-19): implemented 2026-12-06.** The remaining §T.1 acceptance item is the external iOS compile. Checkboxes are historical; see `docs/agent/tasks.md`.

## User review required

**Proposed: `NothingPublished(string Reason)` as the fourth case.** A named `HttpFailure` factory would make the fake `204` easier to write, but would leave absence on the error path. Empty success works for optional lists, not for a missing `TrackOutline` or `RaceConditions`. The fourth case covers both without fake data. This is a coordinated source change across the app, libraries and tools, not a schema or external provider change. Land all consumers together; do not ship the new case half-wired.

## Global constraints

- Keep provider ordering, shared request gates, cancellation, cache schema/TTL, and current credential policy. No dependencies or new data sources.
- Keep valid empty collections where optional data is part of the success contract. Convert an empty result only where the loader knows the data is required. Do not infer publication state from arbitrary HTTP codes or malformed content.
- No UI redesign, navigation/route changes, replay lifecycle redesign, or work on §T.2–§T.7. Preserve meaningful status text and existing accessibility bindings; fix a terminal announcement directly affected by this migration, not the whole TalkBack backlog.

## Review focus

1. An empty 2026 calendar with a cached copy must not erase the last published rounds; without a copy it must report absence.
2. A failed champions or pit-stop read with zero output must retain its HTTP or throttle outcome, not imply zero records were published.
3. Unrecognized FIA markup or a JSON `null` at a required-object endpoint is an unusable payload, not a legitimately empty collection.
4. Commons and Track must try their next candidate on absence, not on server failure or throttle. A timings-only fallback must never gain replay keys.
5. A populated selection followed by an unpublished one must not leave the old rows under the new selection or leave loading running. A real OpenF1 restriction, unexpected 404, or rate limit must not be announced as absence.

## Task 1 — Type and provider propagation

**Files:** `src/F1App.Domain/Ports.cs`; `src/F1App.Telemetry/Providers/FetchResultForwarding.cs` (new); existing producers and consumers under `src/F1App.Telemetry/{Providers,Circuits,Facts,Media,Regulations,Replay,Strategy,Timing,Weekend}` and `src/F1App.Telemetry/SqliteRaceCalendarStore.cs`; tests under `tests/F1App.Telemetry.Tests/`.

- [ ] Add regression cases first using `StubHttpHandler`: `JolpicaFactsClientTests` and `SeasonPitStopsTests` each distinguish all-empty from zero rows with a `503` or a `429` (`Retry-After` preserved); keep partial success when at least one season/round yields data. `FiaRegulationsReaderTests` keeps a failure and the `the regulations page changed shape` explanation. Add a required-object `null` fixture and a valid empty fixture for the affected adapters. Run the affected tests before changing production behavior; record which fail on the baseline. Add the typed absence assertions as soon as the union builds.
- [ ] Add `public readonly record struct NothingPublished(string Reason)` beside `HttpFailure` in `Ports.cs`; change the declaration to `public union FetchResult<T>(T, NothingPublished, HttpFailure, RateLimited);`. Document that absence can also come from a known coverage limit without a request. Add `UnionAssert.Nothing<T>(FetchResult<T>)` returning `NothingPublished`, and reject the new case explicitly in `Success`.
- [ ] Collapse identical cross-type arms with an internal `FetchResultForwarding.ForwardNonValue<TIn,TOut>(FetchResult<TIn> result)` returning `FetchResult<TOut>`. Forward the three non-value cases unchanged. Reject a success/default passed against contract; callers that previously handled invalid/default explicitly keep that diagnostic at the caller. Split checks such as `is not ImmutableArray<T> items || items.Length == 0`: only forward the non-value path; create contextual absence on known empty success. Use a direct return for same-type forwarding and leave policy branches explicit.
- [ ] Classify all 57 synthetic `204` sites, including the multiline `SeasonPitStopsService` case. Keep absence reasons specific; `RaceConditionsClient` retains `weather begins in 2023` only for pre-2023 and uses the actual missing session/weather reason for newer races. For FIA markup drift and the required-object `null` paths in `BlacktopClient`, `JolpicaDriverCareerClient`, `JolpicaStandingsClient` and `JolpicaTeamCareerClient`, use the existing unusable-upstream-body `HttpFailure(502, reason)` convention; never say the provider published nothing or cache the result. Do not expand this into changing the other in-process diagnostic codes.
- [ ] In `JolpicaFactsClient`, keep sorted partial success; if there are no winners, return the first observed HTTP error or rate limit unchanged, or `NothingPublished("no champions found in that range")` if all seasons were absent. Mixed-failure ordering remains unspecified under the existing parallel fetch. `ChampionsService` keeps the stale list and timestamp on absence, with no cache write or HTTP-outage log. In `SeasonPitStopsService`, when there are no stops and a round failed, return the first real failure in round order; use the 2011 coverage reason only for pre-2011, and a season-specific no-stops reason otherwise. Preserve existing partial board and progress behavior.
- [ ] Pin policy in `SqliteRaceCalendarStoreTests`, `WikimediaImageClientTests`, `TimetableComposerTests` and new `tests/F1App.Telemetry.Tests/JolpicaTeamCareerClientTests.cs`: stale-calendar + absence → value; cold calendar + absence → the original reason; Commons absence → plain retry, `503`/`429` → one request; OpenF1 absence without Blacktop key → original reason and zero Blacktop requests; existing keyed fallback → timetable with `TelemetryAvailable == false` and null session keys. Team lineage accepts a valid zero-total response, not a null payload or HTTP error. Update existing typed absence assertions in circuit, replay, timing, strategy and weather tests. A valid but empty required replay location or telemetry window returns a reason specific to that missing input; malformed or throttled requests do not.
- [ ] Audit `RaceVaultService`, `SeasonRecordsBackfill`, `TeammateDuelService` and success-only optional consumers explicitly; a compiling discard arm is not evidence that it treats absence correctly. Run the full telemetry suite after wiring the producers and these consumers.

## Task 2 — Shared status text, screen state and diagnostic tool

**Files:** `src/F1App.Telemetry/Providers/FetchStatus.cs` (new); `tests/F1App.Telemetry.Tests/FetchStatusTests.cs` (new); affected view models in `src/F1App.App/Features/{Facts,Paddock,PitWall,Races,Results,Season,Strategy,TrackMap,Weekend}` and `src/F1App.App/Services/SessionRunner.cs`; `tools/flags-weather-check.cs`; existing README architecture diagram.

- [ ] Specify `FetchStatus.Describe<T>(FetchResult<T> result, string subject) : string` in tests: `NothingPublished("no standings published for 2026")` yields that exact sentence, `RateLimited(60)` yields `rate limited; retry in 60s`, real 404 yields `<subject> not found`, and `HttpFailure(503, "Service Unavailable")` yields `<subject> unavailable: Service Unavailable`. The formatter is for terminal non-value outcomes; reject success/default. Do not print synthetic numeric codes in the status. Keep the existing `OpenF1Access` notice at call sites with known OpenF1 provenance; a Jolpica 401 must not be described as the OpenF1 live-session restriction. Keep narrow contextual notices at call sites.
- [ ] Wire ordinary terminal statuses through the formatter. In Results and Strategy, keep the known-future-session wording using the selected slot and the app’s registered `TimeProvider` (already injected into Results; inject it into Strategy), not an unconditional 404 check; a real unexpected 404 is not a future-session signal. Give Results neutral empty-view text so it cannot contradict the status. Distinguish an unavailable optional official-results read from a valid empty official list without removing usable timing rows. Use the actual weather absence reason in Race Detail.
- [ ] Handle `NothingPublished` explicitly in the App switches (including nested reads, discarded arms and `SessionRunner`). For selection-owned rows and summary, clear at selection change and keep the selected result authoritative; reuse the current cancellation/selection machinery and guard late completions in the touched paths. Treat a replay that was accepted but lacks required data as terminal; where Timing announces the terminal failure, ensure the reason is set before it is read. Keep optional context quiet, not a replacement for the primary status. Track tries the next outline driver only on absence; Paddock and Track may cache only a confirmed Commons miss as no photo. Verify Pit wall does not promise fallback replay rows unless the current replay actually has samples.
- [ ] Switch `tools/flags-weather-check.cs` to validate the typed pre-2023 reason, not a numeric sentinel. Update the union shown in `README.md` and `docs/architecture.md` where present. Keep the unrelated replay identity, cross-screen stale-state redesign, and secondary progress/announcement audit out of this migration; capture any independently reproduced defects for separate work.
- [ ] Prove the acceptance behavior after both tasks. Review remaining `204` and `NoContent` references (including multiline constructions); no C# absence path or assertion should still use a fake `204`. Check format, build all app heads available locally or in CI, compile live tools without running them, and record the results in `docs/agent/findings.md`. Only then mark §T.1 implemented in `docs/plan.md` and `docs/agent/tasks.md`, keeping any device checks not run open.

## Verification after approval

From the repo root, with the SDK pinned by `global.json`:

```bash
# Review matches rather than banning the real HTTP 204 status.
rg -nU 'new HttpFailure\(\s*204\b|\b204\b|HttpStatusCode\.NoContent' src tests tools -g '*.cs'
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release
dotnet test tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release
for project in src/F1App.Telemetry/F1App.Telemetry.csproj src/F1App.Visuals/F1App.Visuals.csproj tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj; do
  dotnet format "$project" --verify-no-changes || exit 1
done
for script in tools/*.cs; do dotnet build "$script" -v quiet || exit 1; done
# On hosts with the relevant workloads and platform SDKs:
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
# iOS on the existing macOS CI lane; Windows/Android are not evidence of iOS compatibility.
```

On an available phone/emulator, use test fixtures or published data to check a filled selection followed by an empty one, an unexpected OpenF1 failure, and a replay with no samples. Confirm no stale rows in the touched view, a terminal message (not permanent loading), and that TalkBack hears the same reason the view shows. Record unavailable device checks as pending. Do not claim a performance change: this plan does not alter frame processing or add a new hot path.
