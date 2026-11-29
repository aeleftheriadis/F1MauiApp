# Endpoint closure — 2026-11-29

Lane C of the endpoint inventory: close what plan §K.1 still marks unused, with evidence, and settle the §G heading.
**No application code changed.** Every number below comes from a request made from this workstation on 2026-11-29 and
recorded here, or from a file in this repository named beside it. Nothing is quoted from a blog or a doc page.

All requests were anonymous: no key, no token, no account, no cookie.

## Requests made

| # | Request | Answer |
| --- | --- | --- |
| 1 | `GET api.openf1.org/v1/championship_teams?session_key=11342` | **200**, 1 626 B, **11 rows** |
| 2 | `GET api.openf1.org/v1/session_result?session_key=11342` | **200**, 22 rows (points, status, dnf/dns/dsq) |
| 3 | `GET api.openf1.org/v1/drivers?session_key=11342` | **200**, 22 rows (number → team_name) |
| 4 | `GET api.jolpi.ca/ergast/f1/2026/constructorStandings.json?limit=100` | **200**, 2 505 B, 11 rows, `round: 22` |
| 5 | `GET api.openf1.org/v1/team_radio?session_key=11342` | **200**, 36 rows |

Session 11342 is the **2026 Hungarian Grand Prix race, meeting 1291, 2026-07-26** — read from the payloads themselves
(`meeting_key: 1291`, and the team-radio dates `2026-07-26T…`), not assumed.

---

## Q1 — is `championship_teams` worth a screen?

### What it returns (direct evidence, request 1)

11 rows, six keys, one snapshot pair per team: `meeting_key`, `session_key`, `team_name`, `position_start`,
`position_current`, `points_start`, `points_current`. **No wins, no nationality, no per-round history.**

| Team | position start → current | points start → current | Δ |
| --- | --- | --- | --- |
| Mercedes | 1 → 1 | 358.0 → 379.0 | +21 |
| Ferrari | 2 → 2 | 285.0 → 307.0 | +22 |
| McLaren | 3 → 3 | 197.0 → 222.0 | +25 |
| Red Bull Racing | 4 → 4 | 154.0 → 180.0 | +26 |
| Racing Bulls | 5 → 5 | 65.0 → 70.0 | +5 |
| Alpine | 6 → 6 | 52.0 → 52.0 | 0 |
| Haas F1 Team | 7 → 7 | 21.0 → 21.0 | 0 |
| Audi | **9 → 8** | 10.0 → 12.0 | +2 |
| Williams | **8 → 9** | 11.0 → 11.0 | 0 |
| Aston Martin | 10 → 10 | 1.0 → 1.0 | 0 |
| Cadillac | 11 → 11 | 0.0 → 0.0 | 0 |

### What the app already shows (files read, not inferred)

* **Standings** — `src/F1App.App/Features/Facts/StandingsViewModel.cs` + `StandingsPage.cs`: the constructors' table
  for any season from Jolpica `/{season}/constructorStandings.json`, drawn as position · name · nationality · points;
  wins live on the row and in the accessible text, not in a drawn column. Request 4 shows that payload: 2026 R22,
  Mercedes 666 pts / 12 wins … Cadillac 0.
* **Team sheet** — `src/F1App.App/Features/Facts/TeamCareerViewModel.cs`: nationality, "since", the lineage names,
  **grands prix won** summed over the chain, and **"title seasons"** read from the cached champions list. That is
  literally the line §K.1 gave as this endpoint's purpose ("a constructors' title line on the team card") — and it is
  already drawn, without `championship_teams`.
* **Paddock dossier** — `src/F1App.App/Features/Paddock/PaddockViewModel.cs`: the *drivers'* within-race swing from
  `championship_drivers`, keyed by the replayed session.
* **Results** — `session_result` points per driver, drawn in the OFFICIAL column (request 2 is that payload).

### The measurement that decides it

`points_current − points_start` equals the sum of that team's **two drivers' `session_result` points**, exactly, for
**11 of 11 teams** (driver → team bound from request 3, not from memory):

| Team | drivers | their session points | sum | Δ from request 1 |
| --- | --- | --- | --- | --- |
| McLaren | 1 Norris 25, 81 Piastri DNF 0 | 25 + 0 | 25 | +25 |
| Red Bull | 3 Verstappen 18, 6 Hadjar 8 | 18 + 8 | 26 | +26 |
| Mercedes | 12 Antonelli 15, 63 Russell 6 | 15 + 6 | 21 | +21 |
| Ferrari | 16 Leclerc 12, 44 Hamilton 10 | 12 + 10 | 22 | +22 |
| Racing Bulls | 30 Lawson 4, 41 Lindblad 1 | 4 + 1 | 5 | +5 |
| Audi | 27 Hülkenberg 2, 5 Bortoleto 0 | 2 + 0 | 2 | +2 |
| Alpine, Haas, Williams, Aston Martin, Cadillac | both cars unclassified or outside the points | 0 | 0 | 0 |

The 11 deltas also sum to **101**, the race's whole points pot (25+18+15+12+10+8+6+4+2+1), which is the internal check
that the field means "points scored in this session".

**So the within-race constructor swing is arithmetic over two rows the Results screen already draws for the same
session.** It is not a new fact; it is a sum a reader can do, or the app can do from data it already has.

### Verdict — no screen: redundant with Standings

Plainly: **`championship_teams` adds nothing a reader cannot already see, other than a within-session swing for
constructors — and that swing is the sum of two numbers already on the Results screen.** Close the row as
*"no screen: redundant with Standings"*.

Two qualifications, stated so the decision is honest rather than tidy:

1. **One fact is genuinely not on any screen today:** the constructors' table *as it stood after the replayed round*
   (Mercedes P1 on 379 after Hungary). Standings shows the season's last classified round, and the team sheet has no
   replay context at all (`TeamCareerPage.Select(constructorId, displayName)` takes no session). Buying that number
   means threading the replay's session key into a page that has none, for a mid-season number the season table
   answers a tap away. *Researcher inference*: not worth the plumbing.
2. **The join is cheaper than the plan implies.** OpenF1 says "Racing Bulls", Jolpica says "RB F1 Team" (request 4), so
   a pair is needed — but `src/F1App.Domain/TeamLineage.cs` already holds `rb` / "RB F1 Team" in the Minardi→Toro
   Rosso→AlphaTauri→RB chain. Cost is one alias on a maintained table, not a new map. That argues it is cheap; it
   does not argue it is worth a screen.

---

## Q2 row — `team_radio`: blocked, re-measured 2026-11-29

36 rows (request 5), keys `date`, `driver_number`, `meeting_key`, `recording_url`, `session_key`. Every URL is on
`livetiming.formula1.com/static/2026/2026-07-26_Hungarian_Grand_Prix/2026-07-26_Race/TeamRadio/…` (e.g.
`BEA_87_20260726_145310.mp3`). The rows are free; the audio is Formula 1's own CDN on the host ADR-009 keeps off.

**Verdict: blocked — no screen.** Unchanged from 2026-11-28, and this is the second independent measurement of it.

---

## Closure table — every row plan §K.1 still marks unused

| Endpoint / family | §K.1 state | Verdict | Measured | Date |
| --- | --- | --- | --- | --- |
| `championship_teams` (beta) | unused, "verified: 11 rows" | **No screen — redundant with Standings.** Its only increment over what exists is a constructors' in-race swing, and that equals the sum of the team's two drivers' `session_result` points for 11/11 teams (deltas sum to the race's 101-point pot). The line it was meant to feed ("title seasons" on the team card) is already drawn from the cached champions. | 11 rows; Mercedes 358→379, Ferrari 285→307, McLaren 197→222, Red Bull 154→180, Racing Bulls 65→70, Audi 10→12 (9→8), rest 0; 11/11 deltas reconcile with 22 `session_result` rows | 2026-11-29 |
| `team_radio` | "verified and blocked" | **Blocked — no screen.** Free rows, F1-hosted audio on the livetiming host ADR-009 keeps off. | 36 rows, every `recording_url` on `livetiming.formula1.com/static/…` | 2026-11-29 |

Not in the table, deliberately: **`meetings.gmt_offset`** is a *field*, not an endpoint family, and nothing here
measured what a screen would do with circuit-local time — recording it as a field-level "unused" is enough and no
screen decision is claimed for it.

Everything else in §K.1 was already `used` before this pass, so it earns no row.

---

## §G — closure paragraph (for the plan)

**§G asked whether a proxy is needed in front of the keyed Blacktop source. It was answered the same day and the
heading is stale: the proxy was built, and it is a *personal* Cloudflare Worker, not a public service.** Evidence:
`tools/blacktop-proxy/wrangler.toml` (Worker `blacktop-proxy`, entry `src/index.js`, one KV binding),
`src/policy.js` (per-route lifetimes 5 min / 30 min / 1 h / 6 h, an identifier whitelist, a constant-time token
compare, a 7 000/month hard stop under Blacktop's 7 500) and `src/index.js` (aggregates `/v1/weekend`, `/v1/calendar`,
`/v1/race`, `/v1/standings` composed server-side with a `source` on every answer, `x-cache: HIT|MISS|STALE`, and the
last good answer served with a `warning` header when every provider refuses). On the client side `BlacktopClient`
takes an optional proxy base address and then sends `x-proxy-token` instead of `x-api-key`, mapping each provider path
onto the proxy's smaller surface and throwing for paths it does not expose; `TimetableComposer` falls back
OpenF1 → Blacktop and reports `TelemetryAvailable: false`. What was decided, in one sentence: **no key ships with the
app and no public endpoint is published; the key lives in one Worker that the owner runs, its cache TTLs are what keep
Blacktop's 250/day viable, and the token is what keeps the proxy personal.** What is genuinely still open is not the
hosting question §G posed but two others: **deployment** (`wrangler.toml` still carries
`REPLACE_WITH_YOUR_KV_NAMESPACE_ID`, `docs/deploy/blacktop-proxy.md` says "Status: not deployed", so no Cloudflare
account has ever seen it) and **wiring** (`MauiProgram.cs` registers neither `BlacktopClient` nor `TimetableComposer`,
and `SettingsViewModel` has no proxy address/token field — so the app currently talks to no gateway at all). The
licensing boundary from §G survives untouched and is the real limit: serving this Worker to other people is
redistribution of Blacktop's data, so a *distributed* build cannot point at the owner's Worker; it can only point at
one the user runs, or at nothing.

---

## Limits of this pass (unverified, or evidence of one kind only)

* **Only one session was sampled** (2026 Hungary). The 11/11 reconciliation is exact for that race; a second race was
  not measured, so "the delta always equals the drivers' points" is verified once, not proven general.
* **No `championship_teams` call was made against a non-race session.** The 404-for-qualifying behaviour recorded on
  2026-11-28 is not re-measured here.
* **`team_radio` audio was not fetched**, only its URL host read — which is the whole ground of the block.
* **§G's hosting table (Cloudflare/Deno/Render/Vercel/Azure allowances) is 2026-11-28 evidence and was not re-checked
  today.** Only the repo artefacts above were re-read.
* **Nothing here was exercised through the app.** No build, no test run, no screen opened: this pass read code and
  called providers.
