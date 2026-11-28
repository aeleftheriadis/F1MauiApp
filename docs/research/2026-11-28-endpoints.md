# Endpoint audit — 2026-11-28

One real request per endpoint that plan §K listed as unused or unverified, recorded before any screen is designed
from it. Every call below was anonymous: no key, no token, no account. Timing is measured from this machine.

Two corrections to earlier notes are recorded at the end. Both matter more than the table.

## OpenF1 (`https://api.openf1.org/v1`)

| Endpoint | Answer | Payload measured | Verdict |
| --- | --- | --- | --- |
| `championship_teams?session_key=11342` | **200**, 1 626 B | 11 rows; keys `team_name`, `position_start`, `position_current`, `points_start`, `points_current`, `meeting_key`, `session_key`. Row 0: Mercedes, 1→1, 358.0→379.0 | **usable.** Feeds a constructors' line on the team card; the name map for "Racing Bulls" is still needed |
| `championship_teams?session_key=11436` (Yas Marina, 2026-12-06) | **404**, `{"detail":"No results found."}` | — | **404 means "this session has no such data", not "endpoint gone"** — the season finale had not been computed at the time of the call. Treat 404 as an empty result, never as a failure |
| `team_radio?session_key=11342` | **200**, 8 935 B | 36 rows; keys `date`, `driver_number`, `meeting_key`, `recording_url`, `session_key`. URL: `https://livetiming.formula1.com/static/2026/2026-07-26_Hungarian_Grand_Prix/2026-07-26_Race/TeamRadio/BEA_87_2…` | **blocked, as ADR-009 said.** The rows are free, the audio is F1's own CDN on the host the project keeps off. No screen |
| `meetings?year=2026` | **200**, 20 557 B | 27 meetings: **23 races, 2 pre-season tests, 2 cancelled** | see the correction below |

### The 2026 calendar, measured properly

| | Count | Notes |
| --- | --- | --- |
| Meetings in OpenF1 | 27 | `meeting_key` 1304 and one other are "Pre-Season Testing" (2026-02-11) |
| Flagged `is_cancelled: true` | **2** | Bahrain Grand Prix, meeting 1282, starts 2026-04-10 · Saudi Arabian Grand Prix, meeting 1283, starts 2026-04-17 |
| Race sessions published | **25** | 23 races + the two cancelled meetings, which still list Practice 1/2/3, Qualifying and Race |
| Real races | **23** | matches Jolpica exactly |

`gmt_offset` is present on every meeting (`"03:00:00"` on the first row) — unused by the app today.

## Jolpica (`https://api.jolpi.ca/ergast/f1`), paced 10 s apart

| Endpoint | Answer | Payload measured | Verdict |
| --- | --- | --- | --- |
| `/seasons.json` | **200** | `SeasonTable.Seasons` | usable: a seasons index is one request, cacheable for a day |
| `/status.json` | **200** | `StatusTable`, **136 distinct statuses** | usable: a retirements-by-cause fact table from one cheap read |
| `/drivers/verstappen.json` | **200** | `DriverTable` | usable: identity fields only (name, code, number, date of birth, nationality) |
| `/constructors/red_bull.json` | **200** | `ConstructorTable` | usable, same shape |
| `/circuits/silverstone.json` | **200** | `CircuitTable` | usable: identity plus location, no geometry — the outline still comes from OpenF1 |
| `/2024/5/sprint.json` | **200**, 12 034 B | `total=20`, `SprintResults[20]` with points, grid, status | **usable.** A sprint classification is buildable today |
| `/2024/2/sprint.json` (no sprint that weekend) | **200**, `total=0` | `RaceTable.Races: []` | **empty is 200, not 404** — the screen states "no sprint this weekend" rather than failing |
| `/2024/1/laps.json?limit=2` | **200** | `total=1129` lap rows for one race; `limit` honoured | usable but **heavy: 12 paged reads per race at 100 rows**. Cache the assembled race for 24 h, never re-page on scroll |

Latency observed: 0.28–0.42 s per request. No key, no auth header, no cookie.

## Blacktop

Not re-probed: the twelve free paths and the four `402 hobby` paths (`lap-times`, `lap-chart`, `telemetry/drivers/{code}`,
`live/sessions/{id}/timing`) were measured when the gateway was built (§I) and nothing in this audit changes them.

## Corrections

### 1. My own error: OpenF1 has no `limit` parameter

The §K draft marked `championship_teams`, `team_radio` and `meetings?year=2026` as answering 404. They answer 404 **only
when `&limit=` is appended** — an argument the API does not document and silently rejects with "No results found.".
Every OpenF1 row in §K that I described as failing was my probing mistake, not a provider limit. Re-run without `limit`
and all three answer 200. The rule that follows: **a 404 from OpenF1 is a query error or an empty session, and must be
read as such before it is written down as an endpoint being unavailable.**

### 2. The plan's causal claim about the 2026 calendar was wrong

§"Measured disagreement" in `AGENTS.md` and `docs/plan.md` says OpenF1 lists 25 race sessions against Jolpica's 23 and
concludes *"Jolpica is the incomplete source here, so OpenF1 owns the circuit list"*.

Measurement on 2026-11-28 says otherwise: the two rounds Jolpica lacks are **Bahrain and Saudi Arabia 2026, both
cancelled**, whose race days are 2026-04-12 and 2026-04-19 — the exact dates the plan attributed to a Jolpica gap.
OpenF1 keeps cancelled rounds with `is_cancelled: true` and their sessions still published; Jolpica drops them.

The decision stands (OpenF1 owns the circuit list, and `is_cancelled` is the flag to key on) but its justification
changes: Jolpica is not incomplete, it is **right to omit races that will not happen** — and OpenF1's 25 is **inflated
by two races that will not run**.

**Fixed the same day, in code:** `OpenF1Meeting` gained `IsCancelled`, and `OpenF1WeekendLoader` now drops cancelled
meetings before choosing the current-or-next round. Without it, a clock inside 10–12 April 2026 chose a Bahrain Grand
Prix that had been cancelled. Two tests cover it (`OpenF1WeekendLoaderTests`), including failing open when the meetings
request itself fails.

## Pit-stop coverage, sampled one round per era — 2026-11-28

One request per season at `/2026/{season}/1/pitstops.json`, asking whether the archive holds stops at all and whether
each carries a duration.

| Season sampled | Stops in round 1 | With a duration | `m:ss.mmm` durations |
| --- | --- | --- | --- |
| 1950, 1960, 1970, 1980, 1990, 2000 | **0** | 0 | 0 |
| 2005, 2008, 2009, 2010 | **0** | 0 | 0 |
| **2011** | 45 | **45** | 0 |
| 2012 | 41 | 41 | 0 |

Two conclusions the screen now states instead of implying:

* **Pit stops begin in 2011.** Nothing before that answers with rows — so 1950–2010 is an era with no pit-stop data,
  not a race whose stops went missing.
* **Stops and durations arrive together.** Every stop since 2011 carries a time, so "stops but no times" is a shape the
  archive has not produced; the code keeps a one-line guard for it anyway.
* The `m:ss.mmm` form appears in **later** seasons (a 2024 stop reads `1:14.773`), not in 2011–12, which is why the
  parser has to accept both shapes rather than assuming seconds.
