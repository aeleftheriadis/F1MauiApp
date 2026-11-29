# Compare's flat traces — 2026-11-29

Lane G: settle why the Compare screen draws nothing for the replayed window. **No application code changed** — the
cause is in `src/F1App.App`, which this lane may not touch, so the fix is written down below for the lane that owns it.
Every number here comes from an anonymous request made from this workstation on 2026-11-29, or from a file in this
repository named beside it.

The screen says *"this replay window carries no speed samples"*. That sentence is **false for this window**, and the
reason the plot is empty is narrower and fully measured.

## The window under test

| Fact | Source |
| --- | --- |
| Session 11424 = **2026 Qatar qualifying, Lusail, meeting 1301**, `date_start 2026-11-28T18:00:00Z`, `date_end 19:00:00Z`, `is_cancelled false` | `GET /v1/sessions?session_key=11424` |
| Replay window = slot start **+ 10 min**, 30 s long | `DefaultSessionResolver` (`latest.Start.AddMinutes(10)`) + `SessionRunner.ReplayWindow` |
| → window = **[2026-11-28T18:10:00Z, 18:10:30Z)** | 18:00 + 10 min, queried as `date>=…&date<…` in `OpenF1Client.GetLocationsAsync` / `GetCarDataAsync` |
| "20:10:00" on the emulator = 18:10 UTC at UTC+02:00 | the `Status` line prints `session.From.ToLocalTime()` |

## Requests made

All anonymous — no key, no token, no account. `curl` from this workstation; three earlier attempts in the UI-test pass
got no connection, this time every request answered.

| # | Request | Answer |
| --- | --- | --- |
| 1 | `GET /v1/sessions?session_key=11424` | 200, 1 row (table above) |
| 2 | `GET /v1/car_data?session_key=11424&driver_number=4` | **404** `{"detail":"No results found."}` — car 4 does not run in 2026 |
| 3 | `GET /v1/car_data?session_key=11424` | 200, **360 206 rows**, 58.0 MB, **22 drivers × 16 373 rows**, date range 15:36:36 → 19:04:23 UTC |
| 4 | `GET /v1/location?session_key=11424` | 200, **371 888 rows**, 45.0 MB, same date range |
| 5 | `GET /v1/drivers?session_key=11424` | 200, 22 rows (number → name) |
| 6 | `GET /v1/car_data?session_key=11342&date>=2026-07-26T14:20:00&date<…14:20:30` | 200, 2 376 rows, second session as a cross-check |

Row 3 is the measurement the previous pass was missing: the provider does publish car telemetry for this session.

## What is inside the 18:10:00–18:10:30 window

| Measure | Value |
| --- | --- |
| `car_data` rows in the window | **2 288** = 22 drivers × 104 |
| `location` rows in the window | **2 420** = 22 drivers × 110 |
| `speed` null in those rows | **0** |
| speed range over all cars | 0 … **312 kph** |
| `car_data` rows with a null `speed`, whole session (row 3) | **0 of 360 206** |
| `car_data` rows with a null `speed`, second session window (row 6) | **0 of 2 376** (only `drs` is null there) |

Per-driver speed minima and maxima inside the window (from row 3, filtered on `date`):

| # | driver | min–max kph | # | driver | min–max kph |
| --- | --- | --- | --- | --- | --- |
| **1** | **NOR** | **0–0** | 27 | HUL | 107–247 |
| **3** | **VER** | **0–0** | 30 | LAW | 122–251 |
| 5 | BOR | 113–240 | 41 | LIN | 75–230 |
| 6 | HAD | **0–0** | 43 | COL | 76–235 |
| 10 | GAS | 72–232 | 44 | HAM | 97–282 |
| 11 | PER | 129–290 | 51 | CAM | 125–288 |
| 12 | ANT | 0–59 | 55 | SAI | 132–309 |
| 14 | ALO | 143–306 | 63 | RUS | 0–18 |
| 16 | LEC | 96–286 | 77 | BOT | 120–292 |
| 18 | STR | 157–302 | 81 | PIA | 0–117 |
| 23 | ALB | 92–**312** | 87 | BEA | 94–207 |

**Nineteen of twenty-two cars move in this window.** For the three that do not (1, 3, 6) every row is
`speed 0, n_gear 0, rpm 0` for all 104 samples — parked cars, not missing data.

## Pairing, replayed exactly as `OpenF1ReplayLoader.Pair` does it

For every `location` row, take the same driver's `car_data` rows, pick the nearest by date inside
`JoinTolerance` (500 ms), and keep the sample:

| Result | Value |
| --- | --- |
| location rows paired with a car row | **2 420 of 2 420** (100 %) |
| location rows dropped (`car is null`) | **0** |
| samples the loader would build | **2 420**, 22 drivers |
| pairs whose `speed` came from a null `?? 0` | **0** |

So `Nearest()` is not the fault here either: car-data arrives at 104/30 s = 3.5 Hz (≈289 ms spacing), which is inside
the 500 ms tolerance for every row.

## The verdict: the three candidates

| Candidate | Supported? | Evidence |
| --- | --- | --- |
| The provider has no `speed` for that window | **No** | 2 288 rows, 0 null speeds, 0–312 kph (rows 3, 5) |
| `Nearest()` picks a row without a `speed` | **No** | 2 420/2 420 paired; 0 pairs drew on a null speed |
| The 30 s window is a corner where cars are stationary | **Yes — for the two cars the screen picked** | cars 1 and 3 are 0 kph / gear 0 / rpm 0 for all 104 samples |

`ComparePage.SyncDrivers` selects **index 0 and index 1** of a driver list sorted by car number
(`CompareViewModel.RefreshDriverList` does `.OrderBy(number)`), i.e. **car 1 (Norris) and car 3 (Verstappen)**. Both
sat in the garage for that half minute. `CompareViewModel.SpeedSpan` is therefore 0 for each, both traces are set to
`null`, and the page prints the "no speed samples" line — a sentence about the *window* when the condition is about
*those two cars*.

**So it is not the loader.** `OpenF1ReplayLoader` published 2 420 samples with real speeds for this window, and the
same data is what `Pit wall` reads ("FASTEST 286 kph" is the running maximum of a 2× replay still in progress; the
window's own maximum is 312 kph, car 23).

## The fix belongs to the App lane (not applied here)

`src/F1App.App/Features/Compare/CompareViewModel.cs` — `Build()` conflates three different states into one sentence:

1. no pick yet (`LeftIndex`/`RightIndex` are `-1` until `SyncDrivers` runs) → also reads "carries no speed samples";
2. one pick flat, one moving → `EmptyReason = "no replay loaded"`, which is false while a replay is loaded;
3. the real condition here → **both picked cars reported 0 kph for the whole window**, which is a legitimate
   reading (cars in the garage, a red flag, a slow lap) and should be said as such, naming the two cars.

Two changes, in order of what the screenshot needs:

* `ComparePage.SyncDrivers` should not default to the two lowest car numbers. Default to two cars that have a
  non-zero speed span (e.g. the first two drivers whose loaded samples are not all 0 kph, falling back to 0/0 when no
  car moves) — the picker stays free, so this changes only what is shown before the user touches anything.
* `CompareViewModel.Build` should key its messages on the count of samples and on each trace's span, not on
  `trace is null` alone: "no speed samples in this replay window" only when `session.Samples` is empty or every
  speed is 0; "cars 1 and 3 reported 0 kph for the whole window" when their samples are present and flat; "no replay
  loaded" only when `_runner.Loaded` is null.

Latent, not the cause, worth a line where it lands: `OpenF1ReplayLoader` maps `SpeedKph: car.Speed ?? 0`, so a null
`speed` would be drawn as a parked car. It never fired for this session (0 nulls in 360 206 rows) or for the check
window (0 in 2 376), but it is the one place in the loader where absent data becomes a number. Making `ReplaySample`
carry a nullable speed would ripple through `TelemetryFrame`, `TimingRow`, `PitWallPage` and `CompareRenderer`; not
worth it until a null is measured.

## Still unverified

* The emulator's own text was not re-read in this pass — no emulator was run (lane rules), so the mapping from
  "the screen says X" to `EmptyReason` rests on `ComparePage.OnPaintSurface` passing `_viewModel.EmptyReason` to the
  renderer.
* Only session 11424 was dissected. Whether *other* sessions default to two stationary cars is not measured; the
  cause found here is a pick order plus a fixed `+10 min` window, so it can recur on any session.
* The `Pit wall` 286 kph figure was not re-measured against a live screen; it is explained as a running maximum and
  not investigated further.
