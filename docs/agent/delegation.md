# Delegation briefs — ready to hand to subagents

Written 2026-11-28 while `pi-subagents@0.90.0` was installed but not yet exposed in the session (tools absent because
the session predates the install). The fix is in place (`~/.pi/agent/extensions/subagent/config.json` →
`toolActivation: dynamic`); after a Pi restart and session resume, `subagents_enable({})` exposes `subagent`.

Each brief below is self-contained: a child starts cold, so every one repeats the repo, the branch, the boundary, the
acceptance criteria and the evidence required. **One writer per worktree** — the parallel lanes must use separate
worktrees or disjoint files.

---

## Lane A — records pass: podiums and fastest laps (long-running, network-paced)

```
Repo C:\projects\F1MauiApp, branch feature/blacktop-proxy (or a new branch from master), cwd C:\projects\F1MauiApp.

Goal: complete the record book with podiums and fastest laps, one paced pass over Jolpica, stored so a second run
costs nothing.

Facts already established — do not re-derive, do verify anything you rely on:
- Jolpica paginates results at 100 rows (?limit=1000 is ignored) and answers anonymously at 500/hour, 4/s burst;
  the app gated it at 8/min. Pacing is in src/F1App.Telemetry/Providers/ProviderLimits.cs.
- src/F1App.Telemetry/Facts/JolpicaSeasonResultsClient.cs already pages /{season}/results.json into
  RaceResultRow, and SqliteFactsCache already has a season_results table (season, round, driver_id, position,
  grid, status...). It currently holds 2026 only (462 rows).
- plan.md §J prices the whole pass at ~385 requests / ~48 minutes, once; podiums and fastest laps ride the same
  payload (results rows carry position and FastestLap).

Scope: extend the results pass to every season 1950→current, resume per season like RaceVaultService does for the
vault (write per season, stamp fetched_at, skip what is present); add fastest-lap capture (column or new table,
your call — justify it); extend VaultRecords + ComputeRecords with podium and fastest-lap tables; surface both on the
Archive record book beside "MOST POLES · DRIVERS · SINCE 1994".

Constraints: no invented data — a season the provider answers empty for is recorded as read, not as zero podiums.
Keep ADR-013/ADR-018 conventions. Tests for: paging, per-season resume, table ranking, and the era label if coverage
turns out partial (measure it — do not assume 1950 is complete for fastest laps).
Validation: dotnet test (193 must stay green, plus your new tests), dotnet format --verify-no-changes on Domain,
Telemetry, Tests, Windows app build 0 errors 0 warnings. Run the real pass at least for two seasons and paste the
counts. Stop and ask if the provider disagrees with a documented shape.
Output: a short report with the measured coverage by era, request count actually spent, and the files changed.
```

## Lane B — point the app at the gateway

```
Repo C:\projects\F1MauiApp, branch feature/blacktop-proxy, cwd C:\projects\F1MauiApp.
Another agent owns the records/facts files (src/F1App.Telemetry/Facts/**). Do not touch them.

Goal: the app talks to the Worker gateway instead of the providers directly, while still working with no backend.

Context: tools/blacktop-proxy is a Cloudflare Worker exposing /v1/weekend, /v1/calendar, /v1/race,
/v1/standings (see docs/plan.md §I and tools/blacktop-proxy/README.md). It holds the Blacktop key and caches; the app
must never hold a provider key. TimetableComposer already falls back OpenF1 → Blacktop when the app has no gateway.
AGENTS.md forbids shipping a credential in the client: the gateway token is user-supplied and belongs in
SecureStorage, entered in Settings — never in the repo, never a default value.

Scope: settings field for gateway base URL + token (SecureStorage), a gateway client, and wiring Weekend/Results/
Pit wall/Strategy to prefer the gateway when configured, falling back to today's direct path when not. A session with
telemetry:false must render timings only, with replay disabled and a sentence saying why.
Constraints: no secret in code, logs, or test fixtures; no new package unless unavoidable and justified.
Validation: 193 tests green, app builds 0/0, format clean; a smoke run (F1APP_SMOKE=1) with and without a gateway
configured, pasting the log lines that show which path ran.
```

## Lane C — research pass for Plan E (read-only, no repo writes)

```
Read-only research. Repo C:\projects\F1MauiApp, but write exactly one file:
docs/research/2026-11-28-dossiers.md.

Goal: for every field Plan E wants (plan.md §E), determine whether a citable open source exists, with one real sample
request per row, and mark it verified or unverified.

Fields: driver career stats; team history incl. constructor name lineage (Toro Rosso → AlphaTauri → RB);
fastest pit stops; car specifications (chassis, engine, gearbox, designer); mid-season upgrades; FIA regulations
text/links; images and their licences.

Rules that are not negotiable in this repo: no API key, no account, no card for anything the app would depend on;
a field with no citable source gets "no screen", not a placeholder (plan.md §E, decision 2026-11-28). Cite the source
that owns each fact, not a blog quoting it. Measure the licence (CC BY-SA, all rights reserved, link-only) for
every image candidate.
Output: one table row per field: source URL, auth required, rate limit, licence, sample request + response shape,
verified/unverified, recommended verdict (use / link-out / drop screen). No recommendations without evidence.
```

## Lane D — review, after A and B land

```
Reviewer, fresh context. Repo C:\projects\F1MauiApp.
Review the diffs of branches feature/blacktop-proxy against master for: a credential reaching the client or a log;
data presented with a completeness it does not have (era labels, "all time", empty vs absent); cache or gate
arithmetic that exceeds a provider's published free tier; and tests that assert a shape rather than a behaviour.
Report findings ranked by severity with file:line. Do not edit.
```

---

## Rules the parent keeps

Delegation does not move authority: the parent decides what merges, what is published, and what the user is told.
Reviewers' findings are evidence, not instruction. Any lane that reports "done" needs the parent's own gate run
before it counts.

## Lanes as of 2026-11-28 (after steps 1-5b landed)

The earlier fanout is stale: A, B and C were either done inline or superseded. What is open now, each
self-contained enough for a cold child agent:

| Lane | Work | Boundary | Acceptance |
| --- | --- | --- | --- |
| **E** | Circuit identity page (plan K step 5c) | `src/F1App.App/Features/Circuits/**` (new), route `circuit` in `AppShell.cs`, one DI line in `MauiProgram.cs`. Must reuse `JolpicaCircuitWinners`, `WikimediaImageClient` and the OpenF1 outline path — no new client | one identity read + one Commons lookup per open; licence credit on screen; `dotnet build` 0/0 and 226+ tests green |
| **F** | Career results table for the driver sheet | `JolpicaDriverCareerClient` + its page only | ~3 paged reads behind a button with progress, cached like the lap chart; do not touch `TeamLineage` |
| **G** | Pre-2011 pit-stop coverage note audit | read-only | a table of which seasons publish stops and durations, measured one request per decade |
| **H** | Reviewer on today's five commits | read-only, no edits | ranked findings against `docs/plan.md` §K, each with a file and line |

Rules for every lane: open APIs only (no key, no OAuth), one `RequestGate` per provider, no invented data, era labels
where coverage is partial, and a real request before any adapter is written.
