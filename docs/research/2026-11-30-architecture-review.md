# Architecture review — 2026-11-30

Vocabulary: *module, interface, implementation, depth, seam, adapter, leverage, locality* (codebase-design).
A **module** is anything with an interface and an implementation; its **interface** is everything a caller must
know — signature, invariants, error modes, required configuration — not just the type surface.

Read for this review: `docs/architecture.md`, `docs/adr.md` (001–029, with 010, 017, 019, 029 read in full),
`src/F1App.Domain/Ports.cs` and every Domain file; in Telemetry: `RequestGate`, `TelemetrySnapshotStore`,
`SqliteRaceCalendarStore`, `Providers/*`, `Facts/*`, `Media/*`, `Weekend/*`, `Replay/*`, `Regulations/*`,
`News/NewsService`, `Circuits/CalendarReconciler`; in the App: `Theme/Themes`, `Theme/WidthSwitch`,
`Services/SessionRunner`, 17 view models with a `FetchResult` switch; the test project's stubs.

No source, test or existing doc was modified. Nothing here is a runtime measurement — every claim is a code or
contract fact with a file and line.

---

## Verdict

**The architecture is broadly sound, and it is sound in the way that is hardest to fake: the depth is where the
risk is.** Three modules are genuinely deep and should not be touched; one seam the codebase already invented is
used in three places and is missing from the type that needs it; and one piece of behaviour (what a person is told
when a provider says nothing) is re-written 32 + 17 times with three different spellings of the same fact.

Two findings are worth acting on now (F1, F2). Three are worth a note. The rest of this document is either "this is
fine, here is why" or documentation that has drifted from the code.

---

## Sound — and specifically worth not touching

**`TelemetrySnapshotStore`** (`src/F1App.Telemetry/TelemetrySnapshotStore.cs`) is the reference shape for this
codebase: four members (`TryApply`, `ReadInto`, `Reset`, two counters), and every fact a caller needs is in the
interface — the writer/reader concurrency contract, that a stale sequence is *rejected rather than dropped silently*
(the bool return), that `ReadInto` writes into a span so the render loop allocates nothing, and why a queue was
rejected. Deleting it would put the same lock and the same stale-sequence rule in every consumer. Depth: high;
leverage: one implementation, N readers.

**`TimetableComposer`** (`src/F1App.Telemetry/Weekend/TimetableComposer.cs:60`) hides three providers, an ordering
rule, a payload-shape trap and a provenance rule behind `LoadAsync(year)`. The interface carries the invariant that
matters, in the type: `WeekendTimetable.Source` and `TelemetryAvailable`, with the remark at `:27` stating that a
screen showing Blacktop must not offer replay. `PickMeeting` (`:146`) is pure and tested without a network. One
adapter, one seam, and the depth is in exactly the right place.

**`Themes.RebuildOnChange`** (`src/F1App.App/Theme/Themes.cs:88`) and **`WidthSwitch`**
(`src/F1App.App/Theme/WidthSwitch.cs`) already are the module this review was asked to look for. The hypothesis
"page-level rebuild-on-theme-change code is duplicated" is **false**: 22 pages call the one helper, and 5 call
`WidthSwitch` once each. The helper hides the Loaded/Unloaded subscription lifetime (and the leak if you get it
wrong) plus the "compare against what was built, not the first width seen" trap. Nothing to do.

**`RequestGate`** (`src/F1App.Telemetry/RequestGate.cs`) is deep and small: `WaitAsync` and `Penalize`, with the
token-bucket-vs-pure-spacing reasoning and the "one gate per provider, because budgets are per credential" rule in
the doc. The per-provider invariant holds in DI (`src/F1App.App/MauiProgram.cs:73–94`, `:266`): five gates, five
providers, one instance each. Two small leaks in that invariant are noted in F8.

**`OpenF1Client` is a thin adapter and that is correct.** 17 one-line `Get…Async` methods over one private
`GetArrayAsync` (`:208`) is shallow *at the interface* by construction — OpenF1 publishes 17 endpoints and hiding
them would mean inventing a coarser vocabulary than the provider has. The depth lives one layer up, in
`OpenF1SessionTimingLoader` (`src/F1App.Telemetry/Timing/OpenF1SessionTimingLoader.cs:42`), which folds six
endpoints into one `SessionTiming` with "a missing value stays missing" as a stated rule. Do not deepen
`OpenF1Client`; deepen nothing here.

**`NewsSnapshot` / `RaceVaultSnapshot` / `ChampionsSnapshot` already state partial failure in the type** —
`NewsSnapshot.Failures` (`src/F1App.Telemetry/News/NewsService.cs:10`), `RaceVaultSnapshot.Problem`
(`Facts/RaceVaultService.cs:8`), `ChampionsSnapshot.Problem` (`Facts/ChampionsService.cs:7`). This is the pattern
F1 says `FetchResult` is missing. It is worth naming because it proves the house style is already right; the union
is the one module that did not get the memo.

**Tests through a `HttpMessageHandler` stub are an adapter, not a smell.** `tests/.../StubHttpHandler.cs:5` says so
itself and it is right: mocking the transport keeps URL building, status mapping and deserialisation under test,
which is the part that breaks. Likewise, cache tests that construct a real `SqliteFactsCache` over a temp file
(`SqliteFactsCacheTests.cs:15`, `PayloadCacheTests.cs:17`, `CachedReadsTests.cs:23`, `RaceVaultTests.cs:267`) are
testing a persistence adapter through the adapter — the correct seam, and fast. Neither needs an interface. What
*is* unreachable from any test is discussed in F4 and under "Testability".

---

## F1 — `FetchResult<T>` has no case for "the provider published nothing", so 56 sites fake an HTTP status

**P1. Highest leverage per unit of change in this review.**

*Module and seam:* `FetchResult<T>` at `src/F1App.Domain/Ports.cs:19`, the union every provider call and every
screen speaks:

```csharp
/// <summary>The request reached the host and was rejected (or the transport failed).</summary>
public readonly record struct HttpFailure(int StatusCode, string Reason);        // :6
public readonly record struct RateLimited(int RetryAfterSeconds);                // :9
public union FetchResult<T>(T, HttpFailure, RateLimited);                        // :19
```

*What the interface does not say:* the documented contract of `HttpFailure` — *reached the host and was rejected* —
is contradicted 56 times, because the union has no way to express *"we asked correctly and there is nothing"*. So
callers fabricate a status code. Four different fictions are in use:

| Fiction | Sites | Example |
| --- | --- | --- |
| `HttpFailure(204, sentence)` = "nothing published" | **56 across 27 files** | `Providers/JolpicaClient.cs:71`, `Facts/RaceConditionsClient.cs:52`, `Weekend/TimetableComposer.cs:95`, `Media/WikimediaImageClient.cs:145` |
| `HttpFailure(0, …)` = "the transport died" | 5 | `Providers/BlacktopClient.cs:186,229`, `Replay/OpenF1ReplayLoader.cs:212`, `SqliteRaceCalendarStore.cs:74` |
| `HttpFailure(502, …)` = "the body did not parse" | 3 | `Providers/OpenF1Client.cs:270`, `Facts/JolpicaRaceDetailClient.cs:246`, `TimetableComposer.cs:116` |
| `HttpFailure(403, …)` = "no key configured" | 1 | `Providers/BlacktopClient.cs:250` |

And the same fact has **three** spellings: an empty success (`OpenF1Client.cs:256` returns
`ImmutableArray<TDto>.Empty` for an empty body), a fabricated 204 (everywhere else), and a fabricated 204 whose
`Reason` is a user-facing sentence (`Facts/SeasonPitStopsService.cs:190`, `WikimediaImageClient.cs:109`). A caller
therefore must know, per provider, which of the three it will get.

The idiom that produces most of them is the identical six-line block at **32 sites** (`HttpFailure failure =>
failure, RateLimited limited => limited, _ => new HttpFailure(204, …)`) — grep `HttpFailure failure => failure,`.

*Why this is the top finding:* only **5 of 56** consumers actually read the 204. Four are in the App
(`Features/Season/SeasonHubViewModel.cs:136`, `Features/TrackMap/CircuitMapViewModel.cs:223`,
`Features/Facts/PitStopLeadersViewModel.cs:103`, `Features/Facts/RegulationsViewModel.cs:73`) and one is inside
Telemetry (`Media/WikimediaImageClient.cs:86` — `recent is HttpFailure { StatusCode: not 204 }`, i.e. the sentinel is
load-bearing control flow in the module's own happy path). The other 51 render the fiction to a person:

```
src/F1App.App/Features/Facts/StandingsViewModel.cs:104
    Status = $"standings unavailable ({failure.StatusCode}): {failure.Reason}";
```

→ *"standings unavailable (204): no standings published for 2026"* — a status code for a request that was never
made, in the status bar **and** spoken by the screen reader (`A11y.WatchStatus`, `StandingsPage.cs:70`).

The codebase has already paid for two compensation modules rather than fix the vocabulary:
`Providers/OpenF1Access.cs` (its entire job is to add the missing "401 means paywall, not outage" meaning back,
`:24–38`, used at `CircuitMapViewModel.cs:156`, `SeasonHubViewModel.cs:132`, `ResultsViewModel.cs:129`) and
`App/Theme/A11y`/view-model strings. `SeasonHubViewModel.cs:132` even applies `OpenF1Access.IsSessionRestriction`
to a *Jolpica* calendar failure — harmless today, and a symptom of callers re-deriving meaning.

*Smallest deepening that pays for itself:* add the fourth case to the union and let the compiler find the callers.

```csharp
/// <summary>The provider answered correctly and published nothing; nothing was wrong.</summary>
public readonly record struct NotPublished(string Reason);
public union FetchResult<T>(T, NotPublished, HttpFailure, RateLimited);
```

- 56 mechanical rewrites (`new HttpFailure(204, x)` → `new NotPublished(x)`); the 32 propagate-arm blocks collapse
  to `NotPublished => notPublished` (or one shared helper).
- 17 App switches gain one arm each — **and the compiler demands it**, which is the point the type already claims
  at `Ports.cs:14–17` ("every switch over it is exhaustive and no caller can accidentally ignore a failure").
- The four `StatusCode == 204` special cases and `WikimediaImageClient.cs:86` **delete**; `OpenF1Access` keeps only
  the 401 job it was written for.
- `UnionAssert` (`tests/.../UnionAssert.cs`) needs a fourth arm and a `Nothing<T>` helper.

If that is judged too wide a first step, the 80 % version is: keep three cases, add
`HttpFailure.NotPublished(reason)` with `StatusCode == 204` documented as *the* sentinel in `Ports.cs`, and route
all 56 sites through it — then fix the leak in **one** place (F4). Risk of doing nothing: every new provider call
re-invents one of the three spellings, and the "unavailable (204)" leak stays user-visible and untestable (F4).

---

## F2 — the paced, cached GET is one module with 19 copies, and one copy is already generic

**P1.** Two separate duplications, same fix.

*(a) The 429/`Retry-After`/`gate.Penalize` block is byte-identical 16 times* across 15 files
(`Providers/OpenF1Client.cs:247`, `Providers/JolpicaClient.cs:48`,
`Facts/Jolpica{Facts,LapTimes,Standings,SeasonResults,SeasonPoles,SeasonPitStops,RaceVault,RaceDetail,CircuitWinners,
CircuitRecord,DriverCareer,TeamCareer}Client(s).cs`, `Media/WikimediaImageClient.cs:162`,
`Regulations/FiaRegulationsClient.cs:66`):

```csharp
if (response.StatusCode == HttpStatusCode.TooManyRequests)
{
    var backoff = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(1);
    _gate.Penalize(backoff);
    return new RateLimited((int)backoff.TotalSeconds);
}
```

A policy change — honour an HTTP-date `Retry-After`, penalise 503 as well, cap an absurd backoff — is a 16-file
change today. Seven tests re-assert the same mapping through different clients
(`FiaRegulationsReaderTests.cs:105`, `JolpicaClientTests.cs:76`, `JolpicaFactsClientTests.cs:85`,
`OpenF1SessionTimingLoaderTests.cs:151`, `SeasonPitStopsTests.cs:49`, `RaceVaultTests.cs:182`), which is the
duplication showing up in the test suite.

*(b) The generic version of the whole pipeline already exists, as a private method*:
`Facts/JolpicaRaceDetailClient.cs:198` `FetchAsync<T>(season, round, endpoint, JsonTypeInfo<T>, ct)` — cache read →
miss → gate → GET → 429 → non-success → parse → 502 → write cache. `Providers/OpenF1Client.cs:208`
`GetArrayAsync<TDto>` is the same method for `List<T>` plus an optional resilience pipeline. The three
read-through services (`Facts/LapChartService.cs:52`, `Facts/SeasonPitStopsService.cs:96`,
`Facts/DriverResultsService.cs:46`, `Facts/SeasonStatusService.cs:43`) are the same skeleton with a different first
and last step, and each carries its own verbatim copy of `TryRead` (`LapChartService.cs:117`,
`SeasonPitStopsService.cs:217`, `DriverResultsService.cs:104`).

*Smallest deepening:* promote `JolpicaRaceDetailClient.FetchAsync` to one internal module — call it
`PacedGet`/`ProviderRead` — with the parameters the call sites already pass positionally: base address, relative
URL, `JsonTypeInfo`, cache lifetime, optional resilience. One implementation of the 429 policy, one implementation
of "body that does not parse → 502", one place the gate is waited on. The 18 client classes keep their URLs and
their mapping to domain records, which is the part tests actually pin. This is not a new abstraction: it is a
private method that exists, moved to where the other 17 callers can see it.

*Risk of doing nothing:* moderate and slowly compounding. The 16 copies have not drifted yet; they will. The
`GetPageAsync`/`FetchAsync`/`GetArrayAsync` trio already differ in three behaviours nobody chose (empty body →
empty array vs 502; resilience on OpenF1 only; cache lifetime chosen by URL prefix — see F3), which is exactly how
a "same module" becomes three modules with three contracts.

*Order of work if taken:* `PacedGet` first (mechanical, compiler-checked), the read-through services left as they
are until F3.

---

## F3 — `SqliteFactsCache`'s three body caches are a second copy of `SqlitePayloadCache`, and the freshness policy is smuggled through a string

**P2.** *Modules:* `SqliteFactsCache` (`src/F1App.Telemetry/Facts/SqliteFactsCache.cs`, 21 public methods, 8 table
families, schema + migration in the same class) and `SqlitePayloadCache`
(`src/F1App.Telemetry/Providers/SqlitePayloadCache.cs`, 3 methods). Both open the **same** database file
(`MauiProgram.cs:119`, `:167`).

Which of the 8 families are genuinely different, and which are the same module with N copies:

| Family | Verdict |
| --- | --- |
| `champions`, `season_poles`(+`_sync`), `circuit_winners`, `race_vault`, `season_results` | Genuinely different: each has its own columns, key and query shape (`ReadPolesAsync`/`ReadPoleSeasonsAsync` even resume a per-season sync). Leave them. |
| `lap_charts`, `pit_stop_boards`, `driver_results` | **The same module as `SqlitePayloadCache`**: key → JSON body → `fetched_at` → TTL. `ReadLapChartAsync:653` / `WriteLapChartAsync:679`, `ReadPitStopBoardAsync:712` / `WritePitStopBoardAsync:736`, `ReadDriverResultsAsync:767` / `WriteDriverResultsAsync:793` are 6 methods and 3 tables re-implementing `PayloadCache.ReadAsync:73` / `WriteAsync:100`. |

*Smallest deepening:* delete those 6 methods and 3 tables; the three services pass a composed key
(`"lapchart:{season}:{round}"`, `"pitboard:{season}"`, `"career:{driverId}"`) and their own TTL to the cache they
already have access to. Net: −6 public methods, −3 tables, −3 migration hazards, one cache module instead of two
with identical semantics (and, in fact, identical `TryRead` copies in the services, which can then share one).

*Second, smaller defect in the same seam:* `SqlitePayloadCache.LifetimeFor` (`:55`) decides freshness from the URL
prefix (`sessions`, `meetings` → 6 h, everything else → 7 days) while the class remark at `:20` says "Callers pass
the age they tolerate; nothing here decides freshness." The contradiction is live:
`Facts/JolpicaRaceDetailClient.cs:214` calls

```csharp
.ReadAsync(url, _timeProvider.GetUtcNow(), SqlitePayloadCache.LifetimeFor("races/past"), …)
```

— a fake URL passed only to select the 7-day branch. Smallest fix: pass `TimeSpan.FromDays(7)` and delete
`LifetimeFor`, or keep it and let `OpenF1Client` ask for its own lifetimes explicitly. Either way the doc and the
code must agree.

*Risk of doing nothing:* the next cache-shaped feature copies whichever of the two modules its author read first;
that is how this became two.

---

## F4 — the wording for "what a person is told" lives in the one assembly with no unit tests

**P2.** The *rendering* is already one module (`Theme/Surfaces.StatusBar:99`), and the *wording* is not: **17**
`case HttpFailure` blocks in `src/F1App.App/Features/**` and **14** copies of
`$"rate limited, retry in {limited.RetryAfterSeconds}s"` (PitWall:237, RaceDetail:150/164/202, SeasonHub:142,
CircuitRecord:96, DriverCareer:104/157, TeamCareer:84, Standings:108/140, Regulations:79, PitStopLeaders:109),
plus 12 copies of `"{noun} unavailable ({status}): {reason}"` where only the noun differs.

Same finding as F1, seen from the other end: the behaviour that most needs a test — *what is said when the provider
has nothing* — can only be exercised by launching the app (there is no unit-test project over `F1App.App`; the two
`tests/F1App.UITests.*` projects are Appium smoke flows per ADR-029).

*Smallest deepening:* one pure function in `F1App.Domain` (or `Telemetry`), e.g.
`FetchText.Describe(FetchResult<T>, string noun)` returning the status sentence — then 17 switches become one
`Status = FetchText.Describe(loaded, "standings")`. It is testable, it is the single place the 204 leak (F1) would
have to be fixed, and it deletes ~40 lines of drift. Do it *with* F1, not before it.

---

## F5 — provider coverage boundaries are expressed as exceptions on two `FetchResult` methods

**P2.** `OpenF1Client.GetSeasonSessionsAsync` (`:60–67`) and `GetMeetingsAsync` (`:122–129`) throw
`ArgumentOutOfRangeException` for a year before 2023. In this app that is not a programming error: the calendar goes
back to 1950 and the year picker offers every season, so "2023 is where this provider starts" is *coverage*, which
the union exists to express. ADR-024 records the cost: one such throw once took down a whole race read.

The tell is that callers work around it by re-checking the same constant: `Circuits/OpenF1CircuitCatalogue.cs:53`,
`Weekend/OpenF1WeekendLoader.cs:37`, and `Facts/RaceConditionsClient.cs:50` (which answers the era itself "before
the provider is asked"). 17 `ThrowIfLessThan(…, 1950)` guards exist alongside; *those* are argument validation and
are fine — the difference is that 1950 is an argument range and 2023 is a publication window.

*Smallest fix:* with F1's `NotPublished` in place, both methods return `new NotPublished($"OpenF1 publishes from 2023")`
and the three pre-checks delete. Without F1, at minimum make the doc say the throw is a coverage guard.
*Risk:* the era facts also live as loose constants — `RaceVaultService.FirstPoleSeason = 1994` (`:38`),
`RaceConditionsClient.FirstWeatherSeason = 2023` (`:29`), the 2011 pit-stop sentence at
`SeasonPitStopsService.cs:128`, `WeekendPhaseCalculator.PublicationDelay` (`:9`) — four windows, no home. A tiny
`ProviderCoverage` static next to `ProviderLimits` would give them one.
*Overlap:* `docs/plan.md:509` already tracks the related "screens still call `OpenF1WeekendLoader` directly" branch;
do not fold this into that one.

---

## F6 — `MeetingKey` has three meanings and no consumer

**P2, note only.** `RaceWeekend.MeetingKey` (`src/F1App.Domain/Calendar.cs:41`) is documented as a meeting key. In
practice it is: an OpenF1 key; a **synthesized** `(season * 1000) + round` for Jolpica
(`Providers/JolpicaClient.cs:109`), which is then persisted to SQLite (`SqliteRaceCalendarStore.cs:159`) and
restored; and `0` for Blacktop (`Weekend/TimetableComposer.cs:128`). Verified: **nothing reads it for behaviour** —
`CalendarReconciler.Reconcile` (`Circuits/CalendarReconciler.cs:28`) copies it into `CalendarMatch.MeetingKey` and
the only consumer counts `!MatchedToJolpica` (`CircuitMapViewModel.cs:255–256`).

The codebase already solved this exact problem one field over: `SessionSlot.SessionKey` is `int?` with
`HasTelemetry()` (`src/F1App.Domain/WeekendPhase.cs:17–30`) and a doc that says null means "no telemetry for this
session". Applying that shape to `MeetingKey` would cost a nullable field and a persisted-column change for a field
nobody reads, so the cheap honest option is to keep it and note the trap: the first consumer that passes it to
`sessions?meeting_key=` will ask OpenF1 for meeting 2026027.

---

## F7 — the domain/infrastructure line holds; the *documentation* of it does not

**P2.** The line is real: `F1App.Domain` has **no** IO, no URL, no status code, no JSON — the only provider
mentions in the whole assembly are doc comments explaining *why* a field exists (`Facts.cs:47`, `DriverCareer.cs:24`,
`LapChart.cs:9`) plus one provider-flavoured constant, `WeekendPhaseCalculator.PublicationDelay` (`:9`), which is
named "how long OpenF1 keeps a session's data out of the anonymous tier" inside the pure assembly — and
`Evaluate` already takes a `resultsDelay` override, so the OpenF1 loader can supply it and the constant can stop
being a domain default.

Conversely, four pure rules live in Telemetry: `LapChartBuilder` (`Facts/LapChartBuilder.cs:11`, self-described
"Pure: no clock, no network, no formatting"), `StatusSummary` (`Facts/StatusSummary.cs:11`),
`RaceVaultService.ComputeRecords` (`:214`, pure aggregation over domain rows), `SeasonPitStopsService.Build` (`:199`,
ranking). They are pure and tested where they are; moving them buys nothing but churn. **Leave them, and fix the
docs** — `docs/architecture.md:46` lists `LapChartBuilder` and `StatusSummary` inside the `F1App.Domain` subgraph,
which is not where they are.

Doc drift found while checking this (each is a one-line edit; listed together because they are the same class of
defect — a claim in a doc that the code contradicts):

| Location | Says | Code |
| --- | --- | --- |
| `docs/architecture.md:46` | `LapChartBuilder`, `StatusSummary` are in `F1App.Domain` | `src/F1App.Telemetry/Facts/` |
| `docs/architecture.md:199` | Jolpica "self-limited to 120/min + burst 4" | `ProviderLimits.JolpicaPerMinute = 8` (480/h), which `AGENTS.md` and ADR-022 both state |
| `docs/architecture.md:201` vs `:148` | "9 RSS/Atom feeds" vs "thirteen public RSS/Atom feeds" | `NewsSources.All` = 13 |
| `docs/architecture.md:215` vs `:82` | "92 passed" vs "249 tests" | neither is current; quote the CI job instead of a number |
| `src/F1App.Telemetry/Facts/ChampionsService.cs:21–23` | "Persisting this to SQLite is the next step; until then, 'offline' means the process is still running" | it persists to SQLite at `:98` |

---

## F8 — two clocks, and a budget file the gates do not fully use

**P2, note only.** `IClock` (`src/F1App.Domain/Ports.cs:45`, one adapter `App/Services/SystemClock.cs`) has **3**
users (`SessionRunner.cs:49`, `TimingTowerViewModel.cs:22`, `PitWallViewModel.cs:104`); `TimeProvider` has ~30
(`Telemetry/**` and the rest of the App). Both are registered (`MauiProgram.cs:103`, `:104`). Deleting `IClock` is 3
constructor edits and one registration; until then, the rule for new code is `TimeProvider`.

`Providers/ProviderLimits.cs` exists so a budget "cannot end up written twice and drift" (`:6–11`) —
`NewsPerMinute:49`, `NewsBurst:74`, `CommonsPerMinute:46`, `CommonsBurst:71` are declared and never used, because
`MauiProgram.cs:89` and `:266` pass the same numbers as literals (20/10, 30/2). `BlacktopPerMonth:43` says "the
caller must" enforce it and no caller does — defensible only because the app ships no Blacktop key at all
(`AGENTS.md`, `BlacktopClient.HasKey:112`), so say that in the remark. Two-line fix; keeps `ProviderLimits` truthful.

---

## Testability through the interface (item 4 of the brief)

**Reachable through a real seam, and tested that way:** every provider client (via `StubHttpHandler` — a legitimate
transport adapter, not a smell), `RequestGate` (via `TimeProvider`), `SqliteRaceCalendarStore`
(`SqliteRaceCalendarStoreTests.cs:41` covers the cache-then-provider path *and* the stale fallback),
`TimetableComposer`, `LapChartBuilder`, `SeasonPitStopsService` ranking, `RaceVaultService.ComputeRecords`,
`TelemetrySnapshotStore`, `CalendarReconciler`. This is a good ratio.

**Only reachable by reaching inside:** `SqliteFactsCache`/`SqlitePayloadCache` tests construct the adapter over a
temp file — correct for a persistence adapter (the interface *is* the file), not a smell, but it means the cache's
freshness rule is asserted against real SQLite in 6 test files.

**Not reachable at all, and this is the real gap:** everything in `F1App.App` except the Appium flows — i.e. the
status sentences (F4), the theme/width rebuild paths, and `SessionRunner`'s replay failure rendering.

**Where a real seam would buy more than a stub:**

1. **`ILiveTelemetrySource` has no error mode, and one adapter.** `StreamAsync(ct)` cannot express "the load
   failed" — `ReplayTelemetrySource` cannot even be constructed without samples (it throws, `ReplayTelemetrySource.cs:31`),
   so the failure lives on `OpenF1ReplayLoader.LoadAsync`'s `FetchResult<ReplaySession>` and `SessionRunner` consumes
   *that* concrete loader directly (`Services/SessionRunner.cs:199–247`). So the claim in `docs/architecture.md`
   that "the only ingest seam is `ILiveTelemetrySource`" is one module off, and the seam that is named is a
   hypothetical one (one adapter; ADR-009's live client deliberately does not implement it). This is fine *today* —
   do not add an error case to a seam nobody varies — but the doc should credit `OpenF1ReplayLoader` with the
   failure half.
2. **`IRaceCalendarStore` silently substitutes stale data for a failure.** `GetSeasonAsync` returns the stale cache
   when the provider fails (`SqliteRaceCalendarStore.cs:69–72`, tested at
   `SqliteRaceCalendarStoreTests.cs:57`) — a defensible ADR-level trade, but the interface
   (`Ports.cs:31–41`) never says it, and the value carries no timestamp, so a screen cannot tell a fresh calendar
   from yesterday's. `ChampionsSnapshot.FetchedAt` and `RaceVaultSnapshot` show the house pattern; the smallest fix
   is to state the behaviour in the interface doc, the better one is to carry the fetch age.
3. **The status wording (F4)** — moving it out of `F1App.App` is the single highest-value testability change here,
   because it is the only behaviour in this codebase that is both user-facing *and* untestable.

---

## Ranked by leverage per unit of change

| # | Finding | Change size | Why it ranks here | Verdict |
| --- | --- | --- | --- | --- |
| 1 | **F1** `FetchResult` has no "nothing published" case | 1 domain type + ~56 mechanical sites + 17 compiler-forced switch arms | Repairs the vocabulary every other seam speaks; deletes 2 special cases and a compensation module; removes a user-visible + screen-reader-visible lie | **Act** |
| 2 | **F2** one paced cached GET instead of 19 | 1 internal module, 18 files touched one at a time | 16 copies of one policy, 7 duplicated tests; the generic version already exists as a private method | **Act** |
| 3 | **F4** one status-wording function | ~1 file, ~40 lines deleted | Fixes the 204 leak everywhere at once *if done with F1*; makes the untestable testable | **Act with F1** |
| 4 | **F3** delete 3 body-cache families | −6 methods, −3 tables | Two cache modules over one file with identical semantics; one live lie (`LifetimeFor("races/past")`) | Do when F2 touches those clients |
| 5 | **F5** coverage as a throw | 2 methods + 3 pre-checks | Small, but needs F1's vocabulary first | After F1 |
| 6 | **F7** doc drift | 6 one-line edits | Cheap, prevents a wrong mental model of the layers | Do anytime |
| 7 | **F8** two clocks / unused budget constants | 4 edits | Consistency only | Note only |
| 8 | **F6** `MeetingKey`'s three meanings | none | Dead field; the note is the deliverable | Note only |

**Not worth doing:** deepening `OpenF1Client`; an interface in front of `SqliteFactsCache` (the "no cache" branch is
test-only and is the price of not having one — 25 `_cache is not null` checks are ugly but not wrong); merging the
five typed table families in `SqliteFactsCache`; touching `Themes`/`WidthSwitch`/`TimetableComposer`/`NewsService`.
