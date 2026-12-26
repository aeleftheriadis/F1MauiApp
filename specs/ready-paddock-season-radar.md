# Spec: Paddock season profile (radar alternative)

Status: implemented; Android and Windows populated/unavailable verification 2026-12-25
Owner: human
Created: 2026-12-19

## Decisions (2026-12-25)

- **Shape:** the spec permits an alternate compact comparison instead of a radar. Ship a compact
  **Season profile** panel on the Paddock dossier with three honest axes computed only from cached
  Grand Prix classification rows (`RaceResultRow`). No new provider request, no credential, no
  backfill, no schema migration.
- **No "overtaking" axis:** overtaking is not in the cached data and is not invented.
- **No zero substitution:** a missing denominator or grid value removes the axis. With fewer than
  three usable axes (or no cached classifications) the panel shows the cached coverage and an
  explicit unavailable reason instead of a partial profile.
- **Presentation:** text plus numeric values and accessible labels; colour is not the only signal.
  The existing Paddock roster, dossier and teammate duel are unchanged.

### Axis table

| Axis | Definition | Source | Coverage / availability |
| --- | --- | --- | --- |
| **Classified finishes** | Classified race entries ÷ cached race entries for this driver (Finished, Lapped or +N laps with a positive published position). Shown as `n of m (pct%)`. | Cached Jolpica Grand Prix classifications (`season_results` via `SqliteFactsCache.ReadSeasonResultsAsync`). | Available whenever the driver has at least one cached entry for the season. Rows across constructors count, so mid-season team changes are not split. |
| **Points-finish rate** | Classified finishes in P10 or better ÷ classified finishes (top-10 rule). Shown as `n of m (pct%)`. | Cached Jolpica Grand Prix classifications. | Available only when the driver has at least one classified finish; zero divided by zero is omitted, not shown as 0. |
| **Grid-to-finish delta** | Mean(`Position − Grid`) over classified races where both the grid slot and position are positive; positive means places lost, negative means places gained. Shown as `+0.0 places` / `-0.0 places` / `0.0 places`. | Cached Jolpica Grand Prix classifications. | Available only when at least one classified race has grid data; missing or pit-lane (`0`) grids omit the axis. |

Coverage is always counted from cached rows only, e.g. `Cached classifications: 3 races in 2024
through round 5 (partial season) · 3 VER entries`. No total season length is invented and no
network read is triggered to fill gaps. `DriverSeasonProfileBuilder` requires all three axes
(`MinimumAxes = 3`) before `IsAvailable` is true.

## Problem

The Paddock dossier has teammate head-to-head and career facts, but the plan lists a season radar
as missing. The plan also sets a hard rule: only ship it if the axes are honest, and never invent
an "overtaking" axis that is not in the data. Source: [`docs/plan.md` §3](../docs/plan.md).

## Goals

- Add a compact season comparison only from metrics already backed by cached data.
- Make each axis definition and its data source visible, and omit unavailable axes rather than
  filling them.
- Keep the existing Paddock roster/dossier and teammate duel unchanged.

## Non-Goals

- No invented axes, hand-curated ratings or estimated overtaking.
- No new provider or credential.
- No change to Paddock standings ordering or selected-race semantics.
- No schema migration, network fetch or backfill on selecting a driver or race.

## Before implementation

The Paddock dossier shows the driver, team, championship context and teammate head-to-head. A
season radar does not exist; the plan records that "overtaking" is not in the data and should not be
invented.

## Desired Behavior

For the selected driver and the selected race's season, the Paddock dossier shows a compact
**Season profile** panel with the three axes above when all three are supported by cached Grand
Prix classifications. Each axis shows its name, numeric value with denominator/unit, definition and
source in the visible text and in its accessibility label. The panel shows cached-classification
coverage (races and rounds in the season, driver entries) whether or not the profile is available.
Selecting a driver with no cached rows, or with fewer than three usable axes, shows the coverage and
an explicit unavailable reason; missing values are never displayed as zero. Changing the race or
driver while a profile read is pending cannot let the stale read overwrite the current dossier.

## Acceptance Criteria

- [x] The chosen axes are listed with definition, source and coverage in this spec before
  implementation (table above).
- [x] A pure, MAUI-free `DriverSeasonProfileBuilder` in `F1App.Domain` computes the three axes from
  cached `RaceResultRow` rows, handles missing/partial/zero races, missing grids, ties and team
  changes per driver-season, and omits unavailable axes.
- [x] A cached read seam (`DriverSeasonProfileService`) reads only `SqliteFactsCache` rows, never
  triggers network or backfill, and is wired into `PaddockViewModel`/`PaddockPage` with the existing
  selection/revision/load guards so stale reads cannot overwrite the current dossier.
- [x] Coverage (`races/season`, driver entries, partial marker) and an explicit unavailable note are
  shown when there are no cached classifications or fewer than three usable axes.
- [x] Text and numeric values with visible axis definitions and accessible labels; colour is not the
  only signal. No "overtaking" axis is added without a measured source.
- [x] Unit tests in `tests/F1App.Telemetry.Tests` cover axis calculations, missing data/coverage,
  partial season, grid unavailable, zero/ties, team changes and the no-network/no-backfill path;
  existing Paddock/standings/duel tests stay green; Telemetry tests and Windows/Android Release
  builds pass.
- [ ] Windows and Android Ailoha UI verification with screenshot evidence passes on both platforms
  (Android 2026-12-25: Ailoha unavailable-state capture; adb/Appium populated 2026 Kimi Antonelli profile `23 races ... through
  round 23`, `22 of 23 (95.7%)` classified finishes, `21 of 22 (95.5%)` points-finish rate, `-1.1 places`
  grid-to-finish (`unblock-04-paddock-profile.png/.xml`). Windows verified 2026-12-25 in the isolated lane:
  populated Max Verstappen 2026 profile `23 races ... through round 23 · 23 VER entries`, `19 of 23 (82.6%)`
  classified, `19 of 19 (100%)` points-finish, `-3.1 places` grid-to-finish (`f1-win-verify/paddock-04-max.png`).
  All-retirements/grid-missing and driver-switch/stale-read variants remain unexercised.)

## Edge Cases

- Mid-season driver/team changes: all cached rows for the driver code/id count, regardless of
  constructor; no constructor filter splits the profile.
- Rookie seasons, zero races, cancelled rounds, partial backfills and pre-1994 qualifying coverage:
  counted only from cached rows; gap rounds appear as `(partial season)`, never estimated.
- Missing or pit-lane (`0`) grid values: grid-to-finish axis omitted; fewer than three axes leaves
  the panel unavailable.
- Zero classified finishes: points-finish rate and grid-to-finish axis omitted; classified finishes
  still reports `0 of N` honestly.
- Ties (equal grid and position, including P10 boundary): zero gain and top-10 inclusive; no
  tie-break or ranking is invented.
- Shared test fixtures and selected-race/selection changes while loading: guarded by the existing
  selection revision, selected driver code and profile load generation.

## Suggested Approach

Implemented as:

- `DriverSeasonProfile`, `DriverSeasonProfileBuilder` and `SeasonProfileAxis` in
  `src/F1App.Domain/DriverSeasonProfile.cs`.
- `DriverSeasonProfileService` in `src/F1App.Telemetry/Facts/DriverSeasonProfileService.cs`,
  registered in `MauiProgram` and reading `SqliteFactsCache.ReadSeasonResultsAsync` only.
- `PaddockViewModel` profile properties/loading with the existing revision and selection guards, and
  a **Season profile** section in `PaddockPage` using text/value/definition rows and accessible
  descriptions. No chart library or new packages are added.

## Testing Plan

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
git diff --check
```

### Ailoha UI verification (Windows and Android, screenshot evidence required)

Follow [`docs/deploy/ui-review-walkthrough.md`](../docs/deploy/ui-review-walkthrough.md). Both
platforms are required; a build alone is not a UI pass. Record platform, scenario, screenshot path
and finding in the task report/findings, or document the blocked platform and leave the UI
acceptance box unchecked.

1. **Android emulator** (`pixel_7_-_api_36_0`, device `emulator-5562`): build/install a Debug build
   with the dev agent, then forward the agent port:
   ```bash
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -t:Install
adb -s emulator-5562 forward tcp:9233 tcp:9233
"$HOME/.ailoha/bin/ailoha.exe" --platform android --agent-port 9233 ui screenshot --output %TEMP%/f1-profile-android.png
   ```
2. **Windows desktop**: build and launch a Debug Windows executable, then use the agent port it logs
   (11233 when free, otherwise the log line says which):
   ```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe &
"$HOME/.ailoha/bin/ailoha.exe" --platform maui --agent-port 11233 ui screenshot --output %TEMP%/f1-profile-windows.png
   ```
3. On each platform and in both light and dark themes, open **Paddock** for a race whose season has
   cached Grand Prix classifications (e.g. after reading the Archive for that season), select a
   driver, and capture the dossier with the **Season profile** panel: title, coverage line, all
   three axis names, numeric values and visible definitions/source. Verify no value is invented and
   no "overtaking" axis appears. Confirm the existing roster, portrait dossier and teammate duel line
   are unchanged.
4. Exercise unavailable states: a season with no cached classifications, a driver with no cached
   entries, a driver with all retirements (no points-finish rate/grid axis), and grid data absent
   (fewer than three usable axes). Each must show the coverage and explicit unavailable reason with
   no zero-filled axes. Switch drivers/races while loading and confirm the old profile cannot
   replace the new selection.
5. Capture 1.3× Android text and narrow phone width for the populated and unavailable panels; check
   screen-reader/TalkBack or Narrator output uses the axis accessible labels and that colour is not
   the only distinction. Save screenshots under `%TEMP%` (not committed) and record the exact path,
   platform, scenario and finding in the task report.

### Android evidence (2026-12-25)

Debug APK built/installed with `-p:EmbedAssembliesIntoApk=true -t:Install` on `emulator-5554`; Ailoha agent
on `tcp:9233`. Paddock showed Abu Dhabi Grand Prix · 2026 · 22 drivers with Lando Norris selected
(`%TEMP%/f1-android-evidence/paddock-entry.png`). The dossier showed `Season profile · 2026`, coverage
`Cached classifications: none for 2026`, and the explicit reason `Season profile unavailable: no cached Grand
Prix classifications for 2026.`; the card's accessible description repeated the section title, coverage and
reason. No populated three-axis profile, grid-missing omission, all-retirements driver, driver switch or
stale-read race was exercised in this first run.

Unblock recheck later on 2026-12-25: after replacing the spoofed browser User-Agent with the honest app UA,
Jolpica returned 200 and Paddock cached 506 real `season_results` rows for 2026 (23 rounds). The Paddock dossier
for Kimi Antonelli showed populated axes: `23 races in 2026 through round 23 · 23 ANT entries`, classified
finishes `22 of 23 (95.7%)`, points-finish rate `21 of 22 (95.5%)`, and grid-to-finish `-1.1 places over 22
classified races` (`%TEMP%/f1-android-evidence/unblock-03-paddock.xml`, `unblock-04-paddock-profile.png/.xml`).
The unavailable-state and accessible-description evidence above remains valid for a cold cache. Windows isolated-lane
verification later on 2026-12-25 captured the 2026 Max Verstappen populated profile (`f1-win-verify/paddock-04-max.png`:
23 races through round 23, 19 of 23 classified 82.6%, 19 of 19 points-finish 100%, -3.1 places grid-to-finish) after
Paddock cached 506 real 2026 rows; the initial pre-cache unavailable state was also observed (`paddock-00.png`).

## Documentation Updates

Updated `docs/plan.md` §3 with the season profile decision and the honest-axes limit. The axis
table above is the source of truth for definitions, source and coverage.

## Risks / Open Questions

- **Resolved 2026-12-25:** at least three honest axes exist from cached Grand Prix classifications;
  a compact text panel is used instead of a radar, with grid coverage as the limit. A season with no
  cached rows or missing grid data shows the explicit unavailable note by design.
- The [populated Android recheck](../docs/agent/findings.md#2026-12-25--unblock-wave-honest-user-agent-populated-android-states-notifications-navigation) used adb/Appium, not Ailoha. The cold-cache reason was observed; all-retirements, missing-grid and stale-read cases remain open.
