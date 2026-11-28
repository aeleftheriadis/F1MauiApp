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
| **Team** | 1 + one per lineage name (≤ 6), unpaged | **built 2026-11-28.** Identity, wins summed over the lineage, titles from the cache, and the names listed so the total can be checked |
| **Circuit** | 1 + the existing winners client + one Commons lookup + the existing OpenF1 outline | ready; nothing new is needed |

Verified through the shipped client (`tools/career-check.cs`): `Max Verstappen (VER) #3 Dutch born 1997-09-30`,
`wins=75`, `seasons=12 2015–2026`.

## The lineage table, and three quirks the provider forced

`TeamLineages` (`src/F1App.Domain/TeamLineage.cs`) is the join Jolpica does not have: eight chains cover the id-per-name
split, and `tools/lineage-check.cs` validates it against the provider on every run.

| Quirk | Measured | Consequence |
| --- | --- | --- |
| The 2006 team exists twice | `mf1` and `spyker_mf1`, **both** listing season 2006 | only `mf1` is in the chain, or that season counts twice |
| An id can span separate eras | `honda` 1964–68 **and** 2006–08; `mercedes` 1954–55 and 2010–; `alfa` 1950–51 and 2019–23; `aston_martin` 1959–60 and 2021–; `renault` 1977–85 and 2002–20 | a sum follows the **marque**, which is F1's own convention, and `Established` is the start of the *unbroken* chain (Jordan 1991, Benetton 1986, Sauber 1993) |
| Ids overlap in time | `renault` reaches 2020 while `lotus_f1` covers 2012–15 | a check that compares names in order reports false gaps; it has to merge spans first |

Verified: the chain for Aston Martin reads Jordan → MF1 → Spyker → Force India → Racing Point → Aston Martin and sums
to **5 wins** — Jordan's 4 plus Racing Point's 1, which is the published record.
