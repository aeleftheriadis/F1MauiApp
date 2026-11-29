# Podiums and fastest laps — what one pass costs — 2026-11-29

Measured with anonymous requests to `https://api.jolpi.ca/ergast/f1` from this machine. No key, no token. The point
of the measurement was to price a record-book pass for podiums and race fastest laps, and to check whether the
payload actually carries the two fields the record book needs.

## `/2024/results.json` — the shape

One page is 100 rows regardless of `limit`; the reported total is the season's row count and the pages are walked
by `offset`.

| Page | `offset` | Races on page | Rows | Seconds |
| --- | --- | --- | --- | --- |
| 1 | 0 | 6 | 100 | 0.9 |
| 2 | 100 | 6 | 100 | 1.1 |
| 3 | 200 | 6 | 100 | 0.8 |
| 4 | 300 | 6 | 100 | 0.9 |
| 5 | 400 | 4 | 79 | 1.8 |

`MRData.total = 479`, `limit = 100` (a larger limit was ignored on 2026-11-28 and was not re-tested here).
Five requests, 479 rows.

The two record-book fields are present on the result rows, not in a separate endpoint:

```json
"position": "1",
"FastestLap": {
  "rank": "1",
  "lap": "39",
  "Time": { "time": "1:32.608" },
  "AverageSpeed": { "units": "kph", "speed": "210.383" }
}
```

Across all 479 rows of 2024, **462 carry a `FastestLap` block** and 17 do not — the non-classified entries
(retirements without a classified lap). Podiums are `position` 1–3; a fastest lap is `FastestLap.rank == 1`.
Both are read from the same page, so one pass pays for both.

## The whole sport — 1950 to 2026

One first page per season, `total` recorded, pages computed as `ceil(total / 100)`:

| | Measured |
| --- | --- |
| Seasons | 77 (1950–2026) |
| Result rows | 26 335 |
| Pages | 303 |
| At the app's gate (8/min) | **about 38 minutes** |
| At Jolpica's published 500/hour | **about 0.6 hours** |

Every season answers 200 with rows; there is no "qualifying before 1994" style coverage cliff for results. The
oldest season, 1950, still publishes 160 rows over two pages.

## Verdict: the feature was already shipped; the gap is coverage

Podiums and fastest laps were built on 2026-11-28 (plan §J), and not through the winners-only vault reader. The app
already has the full pass and the two columns:

- `src/F1App.Telemetry/Facts/JolpicaSeasonResultsClient.cs:42` — `GetSeasonResultsAsync` reads
  `/{season}/results.json` page by page.
- `src/F1App.Domain/Facts.cs:89-90` — `RaceResultRow` already carries `FastestLapRank` and `FastestLapSeconds`.
- `src/F1App.Telemetry/Facts/SqliteFactsCache.cs:824` — `season_results` holds both columns; the v7 migration adds
  them at `:906-908`, and the write at `:606` stores them.
- `src/F1App.Telemetry/Facts/RaceVaultService.cs:260-261` — `ComputeRecords` already counts `position` 1–3 as
  podiums and `rank == 1` as fastest laps.
- `src/F1App.App/Features/Archive/ArchiveViewModel.cs:229,240` — the Archive already renders "MOST PODIUMS" and
  "MOST FASTEST LAPS".
- `tests/F1App.Telemetry.Tests/PodiumRecordsTests.cs` — the counting is covered by tests.

A dedicated `/results.json` client plus a `season_podiums` table would therefore have been a second copy of an
existing path: the same 303 requests, the same payload, two sources of truth for one number.

What was actually missing is **coverage**: classifications are cached only for seasons some screen opened
(`SeasonStatusService.cs:68`, `TeammateDuelService.cs:188`), so after a first archive sync the two record tables are
absent until a reader visits each season. The delivered fix is the explicit, resumable
`SeasonRecordsBackfill` (reusing `JolpicaSeasonResultsClient` and `season_results`, presence of rows is the resume
marker) and a coverage line on `VaultRecords` (`ClassifiedSeasons`, `ClassificationCoverage`), so a table counted over
part of the vault says "24 of 77 seasons" instead of implying the whole sport.

## What was not measured

- The per-page timing for any season other than 2024.
- `limit` values above 100 (recorded as ignored on 2026-11-28, not re-tested today).
- Whether every historical season carries `FastestLap` on every classified row; only 2024's 462/479 was counted.
