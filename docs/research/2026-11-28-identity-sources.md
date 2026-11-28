# Identity sources — 2026-11-28

What a driver, team or circuit page can say, verified with one real request per row. Plan K's step 5 (identity pages)
is gated on this file, so every verdict below is measured, not assumed. All calls anonymous; Jolpica paced at 10 s.

## Jolpica, the identity endpoints

| Endpoint | Answer | Fields measured |
| --- | --- | --- |
| `/drivers/max_verstappen.json` | **200**, 408 B | `driverId`, `code`, `permanentNumber`, `givenName`, `familyName`, `dateOfBirth`, `nationality`, `url` (a Wikipedia link) |
| `/drivers/{id}/seasons.json` | **200**, 12 seasons for Verstappen | `season`, `url` per row; 2015–2026 |
| `/drivers/{id}/results/1.json?limit=1` | **200** | `MRData.total` = **75** wins. One row answers the count — no paging |
| `/constructors/mclaren.json` | **200**, 319 B | `constructorId`, `name`, `nationality`, `url` |
| `/constructors/mclaren/seasons.json` | **200**, 57 rows | `season`, `url` |
| `/constructors/mclaren/results/1.json?limit=100` | **200** | `MRData.total` = **202** wins; rows capped at 100, the total is what counts |
| `/circuits/silverstone.json` | **200**, 405 B | `circuitName`, `url`, `Location{lat,long,locality,country}` — no geometry |
| `/drivers/{id}/results.json?limit=100` | **200**, 101 KB, `total=254` | every career race; **3 pages** for a modern driver |

### The two dead ends, measured

* `/drivers/{id}/driverStandings/1.json` → **400**.
* `/drivers/{id}/driverStandings.json` → **400**, `Missing one of the required parameters ['season_year']`.
  So a driver's title count is **one request per season** if asked of the API directly.

That is why titles are not read by the client: the career sheet fills them from the **cached champions list** the Facts
screen already writes, and says "not read" when that cache is empty rather than printing zero titles.

## Field by field

| Field | Source | Verdict |
| --- | --- | --- |
| Name, code, permanent number, nationality, date of birth | `/drivers/{id}` | **verified**, one request |
| Career wins | `/drivers/{id}/results/1.json` total | **verified**, one request |
| Seasons entered | `/drivers/{id}/seasons.json` | **verified**, one request |
| Titles | champions cache (app-side) | **available**, zero requests, absent when the cache is cold |
| Poles, podiums, fastest laps | per-season `qualifying` + `results` | **computable, not free**: one to two reads per season |
| Career results table, per-season line | `/drivers/{id}/results.json` | **verified**, ~3 pages for a modern driver — a deliberate read |
| Team identity, team wins, team seasons | the same three shapes on `constructors` | **verified** |
| Team titles | champions cache, **matching on name** | **available with a trap**: Jolpica has no lineage (Toro Rosso → AlphaTauri → RB; Jordan → Force India → Racing Point → Aston Martin), so a name match silently splits titles across three names. Needs a curated alias table before the team page ships |
| Circuit identity, country, coordinates | `/circuits/{id}` | **verified**, one request |
| Circuit geometry | OpenF1 `location` (2023+) | already in the app for the Track screen |
| Circuit photo | Wikimedia Commons | already in the app, CC-licensed with credit |
| Chassis, engine, gearbox, designer, weight | neither API | **absent.** Would need a licit source per field; none found, so no car screen |
| Mid-season upgrades, spec changes | neither API | **absent**, and press material is copyrighted: no timeline is built |
| FIA regulations | fia.com | **titles, dates and links only** — reproducing rule text is out |
| Team logos | none of the above | **absent.** OpenF1 carries `team_colour` (a hex string), not artwork; F1's own marks are all rights reserved |

## What this unblocks

| Page | Requests on open | State |
| --- | --- | --- |
| **Driver** | 3, unpaged | **built 2026-11-28.** Identity, wins, seasons; titles from the cache |
| **Team** | 3, unpaged | ready to build **once the name-lineage table exists**, otherwise its title count is wrong |
| **Circuit** | 1 + the existing winners client + one Commons lookup + the existing OpenF1 outline | ready; nothing new is needed |

Verified through the shipped client (`tools/career-check.cs`): `Max Verstappen (VER) #3 Dutch born 1997-09-30`,
`wins=75`, `seasons=12 2015–2026`.
