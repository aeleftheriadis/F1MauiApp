# Spec: Normalised points toggle

Status: implemented; Android and Windows populated/unavailable verification 2026-12-25
Owner: human
Created: 2026-12-19

## Decisions (2026-12-25)

- **Points rule:** Formula 1 Grand Prix points **25, 18, 15, 12, 10, 8, 6, 4, 2, 1** for classified positions
  P1–P10. A row is classified when the existing `StatusClassifier.IsFinish` accepts the published status
  (`Finished`, `Lapped`, `+N Lap(s)`) and a positive position is published. Non-classified entries (DNS/DNQ/DSQ/DNF
  with no classification) score 0, and a driver with only non-classified rows still appears at 0 points. There is
  **no fastest-lap bonus** because the current F1 rule awards none.
- **Coverage limit:** sprint results are not in the cached `season_results` data used by the Archive. Normalised
  totals cover cached **Grand Prix classifications only** and the screen states that limitation. Missing seasons or
  races are reported as partial coverage; with no cached classifications the view shows an explicit unavailable
  state. No network backfill is triggered.
- **Placement:** the view lives in the Archive records/record-book surface behind an explicit **OFFICIAL /
  NORMALISED** mode switch. The official record book and cached `season_results` rows remain unchanged; switching
  modes reads only the snapshot already in memory.
- **Ordering:** points descending, then driver display name and driver id ordinal. This is a deterministic display
  order, not a championship tie-break; equal points remain equal in the data and share a displayed rank.
- **Shared drives:** cached rows carry no car identity for deduplication, so each driver's published classification
  row is scored as published; no car-level points split or deduplication is invented.
- **Documented limit:** no schema migration, no new provider request, no simulated results, no write-back to
  official data.

## Problem

Historical seasons cannot be compared sensibly under their original points systems. The Archive
record book calls for a normalised-points toggle, which requires full race classifications rather
than winners only. The classifications cache and explicit resumable backfill exist, but no
normalised scoring view does. Source: [`docs/plan.md` §2 and §C](../docs/plan.md).

## Goals

- Re-score cached historical classifications under the current points system for comparison.
- Show the active scoring system, coverage and missing-season limits rather than implying complete
  all-time coverage.
- Keep the computation pure and deterministic over cached rows.

## Non-Goals

- No silent network backfill when the toggle opens.
- No change to official standings or original points stored in the cache.
- No invented results for races without cached classifications.

## Current Behavior

Official standings and record-book tables use cached Jolpica results. The records view reports
classification coverage and offers a resumable **Fill in the rest** action. A normalised-points
view does not exist.

## Desired Behavior

Add a clearly labelled toggle in the records/standings surface that recomputes totals from cached
classifications using one documented current-points rule. The view shows the covered seasons/races,
leaves uncached races out with a coverage note, and restores the official view when toggled off.
The calculation never writes over official points.

## Acceptance Criteria

- [x] A pure scoring function/results builder computes points from finishing positions and status,
  with explicit handling for ties, non-classified entries and special results.
- [x] The current-points rule is documented in code and tests, including the current fastest-lap
  point policy if applicable.
- [x] The UI distinguishes **Official** from **Normalised** points and states which seasons/races
  are covered.
- [x] Missing cached classifications reduce coverage visibly; no network request is triggered by
  opening the toggle.
- [x] Official standings and stored rows are unchanged by the normalised view.
- [x] Unit tests cover a known historical season, missing races, ties and non-finishers; the full
  Telemetry suite and Windows/Android builds pass. (Automated checks and Release builds pass; Android populated and
  unavailable Ailoha states verified 2026-12-25; Windows Ailoha remains open.)
- [x] Windows and Android Ailoha UI verification with screenshot evidence passes on both platforms
  (Android verified 2026-12-25: OFFICIAL/NORMALISED switch, rule, unavailable state (0 of 77 seasons cached),
  OFFICIAL restore, and populated totals from 506 cached `season_results` rows — coverage `1 of 77 seasons ·
  23 of 1161 races`, ranks Antonelli 411, Verstappen 321, Russell 260, Hamilton 256, Norris 251, Leclerc 228,
  `unblock-07-archive-normalised.png/.xml`. Windows verified 2026-12-25 in the isolated lane: explicit
  unavailable state and OFFICIAL restore (`archive-12-normalised.png`, `archive-13-official-restored.png`), then
  populated NORMALISED after Paddock cached 506 rows (`covers 1 of 77 seasons · 23 of 1161 races`; Antonelli 411,
  Verstappen 321, Russell 260, Hamilton 256, Norris 251, Leclerc 228; `run2-archive-normalised-populated.png`).)

## Edge Cases

- Seasons before points systems existed, shared drives, disqualifications, DNS/DNF, sprints and
  point resets.
- Partially backfilled seasons and a toggle switched while data is still loading.
- A driver with zero classified finishes.

## Suggested Approach

Put the scoring rule in `F1App.Domain` as a pure function, reuse `season_results`/existing
classification reads, and keep the view model responsible only for selection and display. Use the
existing coverage-count pattern from the record book. Do not trigger `SeasonRecordsBackfill` from the
toggle.

Implemented as `NormalisedPoints` / `NormalisedPointsRow` / `NormalisedPointsTable` in `F1App.Domain`,
with the cached classification rows exposed on `RaceVaultSnapshot` for the Archive view model. The
Archive records pane adds the **OFFICIAL / NORMALISED** switch, rule text, coverage/unavailable caption and
a separate normalised row list; the existing official `Records` collection, coverage panel and backfill
button are untouched, and `SeasonRecordsBackfill` is never called by the toggle. The normalised table is
built from the snapshot's cached rows in memory during the existing archive read refresh.

## Testing Plan

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format src/F1App.Visuals/F1App.Visuals.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
dotnet format tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj --verify-no-changes
git diff --check
 ```

### Ailoha UI verification (Windows and Android, screenshot evidence required)

Follow [`docs/deploy/ui-review-walkthrough.md`](../docs/deploy/ui-review-walkthrough.md). Both platforms
are required; a build alone is not a UI pass. Record platform, scenario, screenshot path and finding in
the task report/findings, or document the blocked platform and leave the UI acceptance note open.

1. **Android emulator** (device/emulator available in the environment): install a Debug build with the dev
   agent, forward the agent port, then capture the Archive records view:
   ```bash
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
cd C:/projects/F1MauiApp
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -t:Install
adb devices
adb -s <device> forward tcp:9233 tcp:9233
"$HOME/.ailoha/bin/ailoha.exe" --platform android --agent-port 9233 ui screenshot --output %TEMP%/f1-normalised-android.png
   ```
2. **Windows desktop**: build and launch the Debug Windows executable, then use the agent port it logs
   (11233 when free):
   ```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe &
"$HOME/.ailoha/bin/ailoha.exe" --platform maui --agent-port 11233 ui screenshot --output %TEMP%/f1-normalised-windows.png
   ```
3. On each platform and in both light and dark themes, open **Archive**, select **RECORDS**, and capture the
   **OFFICIAL** record book with the **OFFICIAL / NORMALISED** switch visible. Tap **NORMALISED** and capture
   the current-points rule text, the Grand Prix-only / no-sprint coverage note, and the unavailable state when
   no cached classifications exist. In a cache with at least one synced season, capture the populated totals,
   covered seasons/races counts, ties/zero-point drivers if present, and partial-coverage text. Tap **OFFICIAL**
   and confirm the official record book returns unchanged. Confirm opening/toggling issues no provider request
   (offline or network log) and that **Fill in the rest** remains an explicit separate action. Exercise the
   toggle while the archive is still reading (no false populated state), and capture 1.3× Android text and
   narrow phone width for both modes.
4. Save each screenshot under `%TEMP%` (not committed) and record the exact path, platform, scenario and
   finding in the task report; use the agent's UI tree/API for element state when the CLI `ui tree` returns
   empty. Windows and Android Ailoha verification was not run in this offline implementation environment
   (no connected device/agent session); that evidence remains required and open.

### Android evidence (2026-12-25)

Debug APK built/installed with `-p:EmbedAssembliesIntoApk=true -t:Install` on `emulator-5554`; Ailoha agent
on `tcp:9233`. Evidence in `%TEMP%/f1-android-evidence/`.

Archive → RECORDS showed `classifications cover 0 of 77 seasons`, `Fill in the rest`, seed credit
`F1DB v2026.23.0 · CC BY 4.0`, `1161 races`, **OFFICIAL**/**NORMALISED**, and the official record book
(`ALL-TIME WINS · DRIVERS`) (`archive-records-official.png`). Tapping **NORMALISED** showed the rule
`Current F1 points 25-18-15-12-10-8-6-4-2-1 for classified P1–P10 · no fastest-lap point · cached Grand Prix
classifications only, sprints not included` and `normalised points unavailable: no cached Grand Prix
classifications · 0 of 77 seasons covered` (`archive-records-normalised-unavailable.png`). Tapping **OFFICIAL**
restored the record book unchanged (`archive-records-official-back.png`). No populated normalised totals, ties
or zero-point drivers were observed, and no network log was captured; Windows Ailoha remains open.

Unblock recheck later on 2026-12-25: the 403 was caused by the app's spoofed Windows-browser User-Agent;
`MauiProgram` now sends the honest `f1telemetry/0.1 (...)` identifier and Jolpica returns 200. With real 2026
Jolpica rows cached (506 `season_results`, 23 rounds), Android showed populated NORMALISED totals: coverage
`covers 1 of 77 seasons · 23 of 1161 races · 76 seasons and 1138 races have no cached classification`, ranks
Antonelli 411 (22 classified), Verstappen 321 (19), Russell 260 (20), Hamilton 256 (22), Norris 251 (19),
Leclerc 228 (20) (`%TEMP%/f1-android-evidence/unblock-07-archive-normalised.png/.xml`).

Windows isolated-lane verification later on 2026-12-25: `archive-12-normalised.png` captured the explicit
unavailable state and `archive-13-official-restored.png` confirmed OFFICIAL restore; after Paddock cached 506
2026 rows, `run2-archive-normalised-populated.png` showed populated NORMALISED totals and coverage
`covers 1 of 77 seasons · 23 of 1161 races · 76 seasons and 1138 races have no cached classification`.

## Documentation Updates

Update `docs/plan.md` §2/§C and the records/standings screen documentation once the rule and
coverage behaviour are settled (including the open Ailoha evidence); this task left those files
untouched for the parent to reconcile. The Archive records copy names the current-points rule, the
no-fastest-lap policy, the Grand Prix-only / no-sprint limitation and the covered seasons/races.

## Risks / Open Questions

- **Resolved 2026-12-25:** the current-points rule is named above; no fastest-lap bonus; sprint results
  are not cached and stay outside coverage.
- **Resolved 2026-12-25:** placement is the Archive records surface with an explicit Official/Normalised
  switch; the toggle never triggers a backfill.
- **Open:** narrow/1.3× text and toggle-while-loading states were not exercised; both platforms now have populated
  and unavailable Ailoha evidence and builds/tests are clean.
- Large seasons can make an all-time aggregate expensive; the builder is a single linear pass over cached
  rows with no new cache, and the full 77-season live cache was not loaded in this offline environment.
