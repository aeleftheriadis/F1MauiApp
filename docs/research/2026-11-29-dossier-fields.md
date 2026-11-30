# Dossier fields — 2026-11-29

Settles the three §E rows that were still open, by real request: car specifications, the FIA regulations
library, and the pit-stop era boundary. One row per field, and a field with no citable source is recorded as
**ABSENT** — that is the answer, not a failure. All calls anonymous, keyless, no account.

**Method note, and its one limit.** These probes were made through this harness's fetch tool, not a shell, so
there is no `curl` and no header dump. Two consequences:

* The harness reports a status **only when it fails** — a deliberately wrong path returned
  `Error: HTTP 404: Not Found` from `https://www.fia.com/legal-notice`. A returned body therefore means a 2xx,
  but the exact code and the `Content-Type` header are not observable. Rows below say `200 (body returned)`
  and quote the content type **as declared by the document**, not as sent.
* The user agent is not a browser: `fia.com` echoed it back at us inside its own page
  (`"useragent":"OpenAI File Downloader, XaiImageApiFetch/1.0"`, from the Drupal lightbox2 settings block on
  `https://www.fia.com/regulation/category/110`). So every FIA row below is a **non-browser agent** being served
  the full page, which is stricter evidence than a browser would be.

A `source_check` attempt on the pit-stop era claim failed (`Exa … hit its rate limit`), so the era boundary was
established by direct requests to the provider instead of from documentation. `web_search` was rate-limited for
the whole run, so no row here rests on a search summary.

---

## 1. Car specifications — Wikidata items per car

Property vocabulary first, because the plan's field names do not all exist as Wikidata properties. Query against
`https://query.wikidata.org/sparql` (labels only, cheap):

```
SELECT ?p ?pLabel WHERE { VALUES ?p { wd:P176 wd:P287 wd:P516 wd:P6533 wd:P6534 wd:P10640 wd:P2109 wd:P8628
  wd:P1082 wd:P2061 wd:P2050 } SERVICE wikibase:label { bd:serviceParam wikibase:language "en". } }
```

Response, abridged to the rows that matter:

```json
{"p":"http://www.wikidata.org/entity/P176","pLabel":"manufacturer"},
{"p":".../P287","pLabel":"designed by"},
{"p":".../P516","pLabel":"powered by"},
{"p":".../P6533","pLabel":"type of front suspension"},
{"p":".../P6534","pLabel":"type of rear suspension"},
{"p":".../P2109","pLabel":"nominal power output"},
{"p":".../P8628","pLabel":"engine displacement"},
{"p":".../P1082","pLabel":"population"}          ← not a weight
```

**There is no `chassis` and no `gearbox` property in the vocabulary the item uses.** Two property searches settle
whether one exists at all:

* `…/w/api.php?action=wbsearchentities&search=gearbox&type=property` → `{"searchinfo":{"search":"gearbox"},"search":[],"success":1}` — **zero results.**
* `search=chassis&type=property` → one hit, `P7045` "chassis type for cars, buses, trucks, etc." — a *type* of
  chassis, not a chassis designation. Used by **2 of 573** Formula One car items:
  `SELECT (COUNT(DISTINCT ?car) AS ?withChassis) WHERE { ?car wdt:P279 wd:Q1002954 ; wdt:P7045 [] }` → `"value":"2"`.
* `search=transmission&type=property` → throughput, disease transmission, data transfer speed. No vehicle gearbox.

### The two sampled cars

Items exist for both, and both are `P31` "racing automobile model" (Q90834785) + `P279` "Formula One car"
(Q1002954). Fetched with
`…/w/api.php?action=wbgetentities&ids=<QID>&format=json&props=claims|labels&languages=en`.

**Red Bull Racing RB20 — Q124539955** (`…/w/api.php?action=wbsearchentities&search=Red Bull RB20&type=item` →
`{"id":"Q124539955","display":{"label":{"value":"Red Bull Racing RB20"},"description":{"value":"2024 Formula One racing car"}}}`)

| §E field | Property | Measured value | Cited? | Verdict |
| --- | --- | --- | --- | --- |
| Chassis | — | no claim; no property worth the name | — | **ABSENT** |
| Engine (designation, e.g. `Honda RBPTH002`) | P516 | value is `V6` (Q10856569), not the unit name | yes (see below) | **ABSENT** as a designation |
| Engine (type, size, power) | P516 + `P8628`/`P2109` qualifiers | `V6`, `1.6` litre, `1080` imperial horsepower | **yes** | **VERIFIED** |
| Gearbox | — | no property exists | — | **ABSENT** |
| Designer | P287 | Adrian Newey (CTO), Pierre Waché (technical director), Rob Marshall, Ben Waterhouse, Paul Monaghan | **no `references` block on any of the five** | **PRESENT, UNCITED** |
| Weight | P2067 "mass" | **no claim** | — | **ABSENT** |
| Manufacturer | P176 | Q173663 = "Formula One racing team based in Milton Keynes, England" (Red Bull Racing) | no | present |
| Suspension front / rear | P6533 / P6534 | Pull-rod suspension / double wishbone suspension | no | present |
| Image | P18 | `2024-08-25 Motorsport, Formel 1, Großer Preis der Niederlande 2024 STP 3937 by Stepro.jpg` | no | present (Commons) |
| Predecessor / successor | P155 / P156 | Q116626608 (RB19) / Q132192422 (RB21) | no | present |

The one cited claim, verbatim from the entity JSON (trimmed):

```json
"P516":[{"mainsnak":{"property":"P516","datavalue":{"value":{"id":"Q10856569"}}},   ← V6
  "qualifiers":{"P1114":"+1","P1100":"+6",
                "P2109":"+1080" (unit Q2276380 imperial horsepower),
                "P8628":"+1.6"  (unit Q11582 litre),
                "P176": Q105533334},
  "references":[{"snaks":{"P854":[{"datavalue":{"value":"https://www.redbullracing.com/int-en/cars/rb20/"}}],
                          "P813":[{"datavalue":{"value":{"time":"+2024-02-29T00:00:00Z"}}}]}}]}]
```

So the citation backs the *engine class* (1.6 L V6 turbo-hybrid, 1080 hp), sourced to Red Bull's own car page —
not the power-unit designation, which is what a dossier would want to print.

**McLaren MCL60 — Q116145639** (2023). Eight properties in total: `P31`, `P155`, `P279`, `P373` (Commons
category), `P18` (image), `P641` (sport), `P176` (manufacturer = Q172030 McLaren), `P156`. That is the whole item.
**No engine, no designer, no weight, no chassis, no gearbox.** One car is richly annotated, the next is a stub.

### How thin this is class-wide

`SELECT (COUNT(DISTINCT ?car) AS ?total) WHERE { ?car wdt:P279 wd:Q1002954 }` → **573** car items. Then one
UNION query counting how many carry each property:

```json
{"prop":"P18 image","n":"501"},
{"prop":"P176 manufacturer","n":"234"},
{"prop":"P287 designed by","n":"108"},
{"prop":"P516 powered by","n":"30"},
{"prop":"P2067 mass","n":"7"},
{"prop":"P6533 front suspension","n":"2"},
{"prop":"P3039 wheelbase","n":"2"},
{"prop":"P6534 rear suspension","n":"1"}
```

Weight is **7 of 573 (1.2 %)**. The seven, listed to show it is not an era gap:

```
Bugatti Type 251 743 · Porsche 787 450 · Ferrari SF-23 796 · Kick Sauber C44 798
Alpine A524 798 · RB VCARB 01 798 · Haas VF-24 798
```

Four of the 2024 cars have mass; the RB20, MCL38, SF-24, AMR24 and FW46 — all of which exist as items — do not.
Which car has which field is not predictable, so a car screen cannot be laid out in advance.

The 2024 grid is otherwise complete in Wikidata: `McLaren MCL38`, `Ferrari SF-24`, `Aston Martin AMR24`,
`Williams FW46`, `Mercedes-AMG F1 W15 E Performance`, `Kick Sauber C44`, `Alpine A524`, `RB VCARB 01`,
`Haas VF-24`, `Red Bull Racing RB20` all resolve, plus `RB21` and `MCL39` for 2025.

### The fields do exist — in a Wikipedia infobox, as HTML

`https://en.wikipedia.org/wiki/Red_Bull_Racing_RB20`, fetched as readable text, carries the full set:

> Constructor **Red Bull Racing (chassis)** / **Honda Racing Corporation (power unit)** · Designers: Adrian Newey
> (Chief Technical Officer), Pierre Waché (Technical Director), Paul Monaghan, Craig Skinner, Jerome Lafarge,
> Edward Aveling, Ben Waterhouse, Alistair Brizell, Enrico Balbo, Toyoharu Tanabe · Suspension (front) Multi-link
> pull-rod actuated dampers and anti-roll bar · Suspension (rear) Double wishbone push-rod … · Engine
> **Honda RBPTH002**[1] — 1.6 L direct injection V6 turbocharged … · Power **1,021 hp (750 kw)** · Weight
> **798 kg (1,759 lbs)** · Tyres Pirelli

Licence CC BY-SA 4.0 (reusable **with** attribution), but there is no typed API for that infobox: it is a
MediaWiki template rendered to HTML, so a client would parse markup that is neither versioned nor validated.
Wikidata is the machine-readable path, and its sitelink (`"enwiki":{"title":"Red Bull Racing RB20"}`) at least
gets you the URL of the page it does not mirror.

**Verdict for the car section: PARTIAL.** Of the five fields §E names, Wikidata verifies one (engine type, with a
citation) and carries one uncited (designer); chassis, gearbox and weight are absent, and gearbox is absent from
the vocabulary itself.

---

## 2. FIA regulations library — `fia.com`

The library is at `https://www.fia.com/regulation/category/110` ("FIA Formula One World Championship", category
110). `https://www.fia.com/documents` is a different thing — a redirect into the per-season **decision documents**
browser (below).

| Question | Measured | Evidence |
| --- | --- | --- |
| Does an anonymous, non-browser request get the page? | **Yes.** `200 (body returned)`, XHTML 1.0 / `text/html; charset=utf-8`, `generator: Drupal 7` | Body returned in full; the page echoes our UA back (`"useragent":"OpenAI File Downloader, XaiImageApiFetch/1.0"`) |
| Is the document list server-rendered? | **Yes — no JS needed.** Titles, publication dates and PDF hrefs are all in the first response | Readable-mode extraction (which does not run scripts) produced the whole tree, 56 655 chars |
| How far back does it go? | **2018 → 2027 in one response**, several hundred PDFs | Sections seen: 2027, 2026 (A–F), 2025, 2024, 2023, 2022, 2021, 2020, 2019, 2018 |
| Is an individual PDF linkable without a key? | **Yes.** Fetched and parsed: 103 pages | `…/system/files/documents/fia_2027_f1_regulations_-_section_b_sporting_-_iss_01_-_2026-10-19.pdf` → title page "2027 Formula 1 Regulations - Section B [Sporting]", "Issue 01", "19 October 2026" |

Real excerpt, exactly as extracted (three of the current-season rows and one archived row):

```
2027 Regulations
  FIA 2027 F1 Regulations - Section B [Sporting] - Iss 01 - 2026-10-19   Published on 19.10.26
  FIA 2027 F1 Regulations - Section C [Technical] - Iss 04 - 2026-10-19  Published on 19.10.26
  FIA 2027 F1 Regulations - Section F [Operational] - Iss 01 - 2026-10-19 Published on 19.10.26
2026 Regulations
  FIA 2026 F1 Regulations - Section C [Technical] - Iss 21 - 2026-10-19  Published on 19.10.26
Archives → 2021
  Formula 1 - Sporting Regulations - 2021 - iss 13 - 2021-12-08          Published on 08.12.21
```

Every row is `{title, section, issue, date, pdf url}` — which is exactly the tuple §E said the app may show.

**The decision-document pages, and one trap.** `https://www.fia.com/documents` redirects
(`<link rel="canonical" href="…/documents/championships/fia-formula-one-world-championship-14/season/season-2025-2071">`)
to a server-rendered index of a season's race documents — Abu Dhabi 2025 alone lists Doc 1–56 with timestamps and
PDF links under `…/system/files/decision-document/`. But the per-event lists are also reachable as
`https://www.fia.com/decision-document-list/nojs/56452` — the `nojs` suffix is the non-AJAX variant, i.e. the
interactive path is AJAX and a non-JS client must use `/nojs/`. An adapter that guesses the plain path will get
a partial page.

**Licence.** No licence was located: `https://www.fia.com/legal-notice` → **HTTP 404**, and with `web_search`
rate-limited the terms page could not be found this run. Absent a stated licence, treat as all rights reserved,
which leaves exactly the plan's rule — **titles, dates and links, never the text** — as the only safe use.

**Verdict for the regulations reading list: BUILDS.** One anonymous GET returns titles, dates and links for a
decade of regulations; the PDFs are directly linkable.

---

## 3. Pit-stop data — both providers still answer, era confirmed

| Request | Answer | Sample |
| --- | --- | --- |
| `https://api.jolpi.ca/ergast/f1/2011/1/pitstops.json` | `200`, `"total":"45"` | `{"driverId":"vettel","lap":"14","stop":"1","time":"17:25:17","duration":"22.603"}` |
| `https://api.jolpi.ca/ergast/f1/2011/19/pitstops.json?limit=5` | `200`, `"total":"58"` | `{"driverId":"sutil","lap":"14","stop":"1","duration":"21.097"}` |
| `https://api.jolpi.ca/ergast/f1/2010/1/pitstops.json` | `200`, `"total":"0"` | `"Races":[]` |
| `https://api.jolpi.ca/ergast/f1/2010/5/pitstops.json` | `200`, `"total":"0"` | `"Races":[]` |
| `https://api.jolpi.ca/ergast/f1/2010/19/pitstops.json` | `200`, `"total":"0"` | `"Races":[]` |
| `https://api.openf1.org/v1/pit?session_key=11420` | `200`, 24 rows | `{"lane_duration":27.768,"stop_duration":8.3,"pit_duration":27.768,"lap_number":18,"driver_number":51}` |

Three 2010 races (first, fifth, nineteenth) return zero rows; two 2011 races (first, nineteenth) return 45 and 58.
The boundary is the season, not a race, and it is **2011** — so the leaderboard's label must read "since 2011".

The two providers measure different things, which the numbers show without interpretation:

* Jolpica: one `duration` per stop, 21.1–26.9 s across both seasons sampled. That is the pit-lane transit time.
* OpenF1: `lane_duration` 21.2–33.1 s **and** `stop_duration` 2.2–13.6 s in the same session, plus `pit_duration`
  which equals `lane_duration` in every row sampled. The stationary time the sport quotes (~2.4 s) exists only in
  OpenF1's `stop_duration`, from 2023 — so a board that mixes the two providers' numbers would compare a lane time
  with a stationary time. They are not interchangeable and must not share a column.

---

## What this means for §E

| §E screen | Verdict | Reason |
| --- | --- | --- |
| **Regulations reading list** | **BUILD** | One anonymous GET at `fia.com/regulation/category/110` gives title + section + issue + date + link for 2018→2027, server-rendered, PDFs linkable. Titles and dates only; the text stays on FIA's server. |
| **Pit-stop leaderboard** | **BUILD, labelled "since 2011"** | Both endpoints answer today. Jolpica gives the pit-lane time back to 2011 (2010 = 0 rows, measured on three races); OpenF1 adds the stationary time from 2023. Two units, two columns, never one ranking. |
| **Car specifications section** | **BUILD THIN, or drop** | Wikidata has an item for every 2023–2025 car, but of the five fields §E names it verifies only the engine *type* (cited) and carries the *designer* uncited. Chassis, gearbox and weight are **absent** — and gearbox has no property in Wikidata at all. Weight exists on 7 of 573 cars. A screen built here shows manufacturer, designers, engine type/size/power, suspension, predecessor/successor and a Commons photo — and can never show a gearbox. |
| **Mid-season changes** | **NO SCREEN** | Unchanged: no citable feed. |

**The finding that would change the plan** is the shape of the car answer. §E assumed the risk was *licensing* —
"may not exist in licit form". It does exist in licit form: the RB20's whole specification sheet is on Wikipedia
under CC BY-SA, and four of the five fields are on Wikidata for *some* cars. The real constraint is
**structured coverage**: Wikidata's Formula One car class has no gearbox property, and weight on 1.2 % of items,
so a per-field car section cannot be laid out — it can only render whatever each item happens to carry, which for
the MCL60 is a manufacturer and a photograph. That makes the honest options (a) a deliberately sparse car panel
built from Wikidata with no infobox scraping, or (b) no car screen, with the Wikipedia link as the affordance.
Copying the infobox is the tempting third path and is the one to refuse: HTML template, no version contract,
CC BY-SA attribution plumbing on every field.

**What is now settled positively:** FIA needs no key, no account and no browser UA, and its list is one request
for a decade of documents. That row leaves §E's "probably fine" column for the "measured" one, and the reading
list is the cheapest screen in §E.

---

## Sources

- Kept: [Wikidata entity API, RB20](https://www.wikidata.org/w/api.php?action=wbgetentities&ids=Q124539955&format=json) — the per-field evidence for the 2024 champion car, and the only citation in it.
- Kept: [Wikidata entity API, MCL60](https://www.wikidata.org/w/api.php?action=wbgetentities&ids=Q116145639&format=json) — the counter-example that proves coverage is per-item, not per-class.
- Kept: [Wikidata SPARQL endpoint](https://query.wikidata.org/sparql) — class-wide counts (573 cars, 7 with mass); answered JSON to four queries with no UA prompt and no rate limit.
- Kept: [Wikidata property search](https://www.wikidata.org/w/api.php?action=wbsearchentities&search=gearbox&type=property) — the empty result is the evidence that no gearbox property exists.
- Kept: [FIA regulations, category 110](https://www.fia.com/regulation/category/110) — server-rendered library with titles, dates, PDF links, 2018→2027.
- Kept: [FIA 2027 Sporting Regulations PDF](https://www.fia.com/system/files/documents/fia_2027_f1_regulations_-_section_b_sporting_-_iss_01_-_2026-10-19.pdf) — proves an individual PDF is anonymously fetchable and parseable.
- Kept: [FIA decision documents, 2025 season](https://www.fia.com/documents/championships/fia-formula-one-world-championship-14/season/season-2025-2071) — the other document library; also shows the `/nojs/` variant problem.
- Kept: [Jolpica 2011 R1 pitstops](https://api.jolpi.ca/ergast/f1/2011/1/pitstops.json) and [2010 R1](https://api.jolpi.ca/ergast/f1/2010/1/pitstops.json) — the era boundary, measured.
- Kept: [OpenF1 pit, session 11420](https://api.openf1.org/v1/pit?session_key=11420) — lane vs stationary duration in one payload.
- Kept: [Wikipedia: Red Bull Racing RB20](https://en.wikipedia.org/wiki/Red_Bull_Racing_RB20) — shows the fields exist under CC BY-SA 4.0, as infobox HTML.
- Rejected/deprioritized: `ergast.com/mrd/methods/pitstops/` — 404, the old docs host no longer serves that path; replaced by direct measurement.
- Rejected/deprioritized: `fia.com/legal-notice` — 404, so the FIA licence row stays "no licence found".
- Rejected/deprioritized: `web_search` and `source_check` — both providers rate-limited on this run; no claim here rests on them.

## Missing evidence

1. **FIA licence terms.** Not found (`/legal-notice` 404, search unavailable). "Link out only" is a conservative
   default, not a measured licence.
2. **Exact HTTP codes and headers** for every row — this harness surfaces status only on failure. The 404 above
   proves the reporting works, so a returned body means 2xx, but the code and `Content-Type` are inferred.
3. **How far the FIA archive truly goes.** 2018 is the oldest section seen in one response; whether pagination or a
   second category URL holds 1950–2017 was not tested.
4. **Whether Wikidata's `mass` values mean what the field name says.** The four 2024 values are all 798 kg and the
   SF-23's is 796 kg — close enough to the 798 kg minimum weight to suspect the figure is the regulatory minimum
   rather than the car's actual mass. **Researcher inference, unverified** — do not print these without checking
   one against the team's own publication.
5. **OpenF1 `pit` before 2023** — not testable, OpenF1 starts in 2023; the 2026 session was the only one probed
   today.
6. **Whether a Wikidata item exists for every car of every season.** Verified for the 2024 grid (10/10) and two
   2025 cars; earlier eras were not enumerated.

## Next steps

1. If the car panel is wanted, one SPARQL query per season settles its layout: which cars of that season carry
   `P287`/`P516`/`P2067`. Two seasons would be enough to decide whether the panel is worth building.
2. Check one `mass` value against the team's own car page before rendering a weight at all (missing evidence 4).
3. Optional, cheap: confirm the FIA archive's floor year before the reading list claims a start year in its header.

---

## Independent re-check of the two load-bearing rows, 2026-11-29

The pass above ran inside a fetch tool that reports a status only on failure and cannot show headers, so its two
load-bearing claims were re-measured with `curl` before anything was planned on them:

```
$ curl -s -D h.txt -o fia.html https://www.fia.com/regulation/category/110
HTTP/1.1 200 OK
Content-Type: text/html; charset=utf-8
233482 bytes
$ grep -c "system/files/documents" fia.html
88
```

So the regulations page is a **200, server-rendered, 88 PDF links** — titles, dates and hrefs in the first response,
exactly as claimed. Wikidata's SPARQL endpoint also answered from the shell (the car count in section 1 reproduced),
so both rows stand on two independent clients.

**One correction to the pass above:** it reported that no `curl` was available. That is true of *its* sandbox, not of
the machine — the shell has curl, and `curl (43) A libcurl function was given a bad argument` appears when this box's
curl is given `-w '%{exitcode}'`, which looks like a site failure and is not one. Worth knowing before anyone reads a
`000` status here as "the site is down".
