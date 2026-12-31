# Spec: Circuit venue location map

Status: implemented 2026-12-25 — Mapsui.Maui 5.3.0 and OSM tile policy verified by research; Windows dark and Android light runtime captures; Ailoha acceptance open on both
Owner: human
Created: 2026-12-25

## Problem

`CircuitRecordPage` shows the venue's published coordinates as a read-only fact row. A user who wants to
see where a circuit actually is has to leave the app and search for it. The venue identity payload already
carries the exact published latitude and longitude, so the missing piece is an interactive map centred on
that coordinate.

Source: [`docs/plan.md` §E.5](../docs/plan.md) (circuit page identity read), `AGENTS.md` (open sources only,
no API key, no invented data).

## Goals

- Open an interactive map from the circuit/venue screen, centred on the exact coordinates Jolpica published
  for that venue.
- Use Mapsui for pan/zoom, a labelled pin and an OpenStreetMap-attributed tile layer.
- Make the entry affordance explicit and keep every state honest: no coordinates means no map.
- Match the app's existing tokens, surfaces, themes and accessibility patterns.
- Verify the Mapsui package and the OSM tile source (terms, attribution, no key) before writing the adapter.

## Non-Goals

- No turn-by-turn directions, navigation, routing, distance/ETA or "navigate" handoff.
- No invented coordinates, no geocoding from locality/country/name, no fallback provider; no map when
  coordinates are absent.
- No API key, account, paid tier or secret in the client.
- No circuit outline, GPS geometry, live car positions or replay integration on this map.
- No new Jolpica read/cache/schema and no bundled offline tile pack.
- No change to the Track screen's GPS map or replay.

## Before implementation

- `CircuitRecordPage` (`src/F1App.App/Features/Facts/CircuitRecordPage.cs`) is pushed from Race Detail's
  **Circuit** toolbar action. It shows a header, a **VENUE** card of fact rows from
  `CircuitRecordViewModel.Facts`, a **WINNERS HERE** card and a status bar.
- `CircuitRecordViewModel.Fill` adds a `coordinates` fact only when both
  `CircuitRecord.Latitude` and `CircuitRecord.Longitude` are non-null, formatted as `{lat:F4}, {lng:F4}`
  (this rounds e.g. `-1.01694` to `-1.0169`). There is no tap action and no map.
- `JolpicaCircuitRecordClient` (`src/F1App.Telemetry/Facts/JolpicaCircuitRecordClient.cs`) reads
  `Location.lat` / `Location.long` strings into `double?`; absent or unparsable values stay `null`.
  `CircuitRecord` is the venue identity only — it has no circuit geometry.
- No Mapsui package exists in `Directory.Packages.props` or `F1App.App.csproj`; there is no `circuit-map`
  route or map page. Comparable transient pages already exist (`WhatIfPage`, route `whatif`), as do
  `Themes.Current`/`Tokens`/`Surfaces`, `Themes.RebuildOnChange`, `A11y.WatchStatus` and the
  `Launcher.OpenAsync` credit-link pattern in `Surfaces.JolpicaCredit`/`F1DbCredit`.

## Desired Behavior

### Entry point on `CircuitRecordPage`

- When the loaded `CircuitRecord` has both coordinates:
  - show the published coordinates with invariant, shortest round-trip precision (e.g. `52.0786, -1.01694`;
    no `F4` rounding), and
  - show an explicit full-width **View on map** `Button` (`AutomationId = "circuit.open-map"`) inside the
    **VENUE** card (under a `LOCATION` caption or directly below the facts). Use the existing button style
    (`SurfaceRaised` background, `TextPrimary` text, `CornerRadius 6`, `MinimumHeightRequest =
    Tokens.MinTouchTarget`, `FontSize 13`) like the Standings `standings.what-if` action.
  - Accessible name/description: `Open map for {circuit name} at latitude {lat}, longitude {lng}`; hint:
    `Opens an interactive map centred on the published venue coordinates`. Visible text label, not
    icon-only.
- Tapping pushes a transient `CircuitLocationMapPage` (`Shell.Current.Navigation.PushAsync`) with an
  immutable snapshot of the loaded venue: circuit id, name, locality, country, raw `Latitude`, `Longitude`.
  No provider request is made on tap. Back returns to the same `CircuitRecordPage` state.
- When either coordinate is `null`, show no **View on map** button, no tappable location and no map entry
  (no toolbar item). Keep the existing facts and add a plain caption `coordinates not published` if useful;
  never derive a location from locality, country or circuit name.
- While the venue is not loaded, or for a previous venue whose load was replaced, the entry is not shown.

### Map page (`CircuitLocationMapPage`, route `circuit-map`)

- Transient pushed page registered in `MauiProgram`/`AppShell` route factory, selected through a
  `Select(...)` method like `WhatIfPage`/`CircuitRecordPage`. Page title `Venue map`.
- Layout, top to bottom:
  1. **Header**: circuit name (`FontTitle`, bold, Level 1 heading), `locality · country` caption, and a
     `Surfaces.PageIntro` sentence such as `Published venue coordinates on OpenStreetMap tiles. This is the
     venue's location, not the circuit layout.`
  2. **Map viewport** (`GridLength.Star`, framed with `Border`/`SurfaceMuted`): Mapsui map control centred
     exactly on the published coordinate and showing a labelled pin at that coordinate (pin label = circuit
     name; no other markers, no route line, no invented outline). Pan and pinch/scroll/wheel zoom; no
     rotation or pitch.
  3. **Map controls row**: visible **Zoom in**, **Zoom out**, **Centre on pin** buttons
     (`circuit-map.zoom-in`, `circuit-map.zoom-out`, `circuit-map.recenter`), each at least
     `Tokens.MinTouchTarget` tall/wide, separated by `Tokens.TouchSpacing`, in the house button style.
     These are the non-gesture alternative to pan/zoom (no gesture-only action).
  4. **Coordinate panel**: `Surfaces.Mono` labels with explicit names and exact invariant round-trip
     values, e.g. `LAT 52.0786` and `LON -1.01694` (`AutomationId = "circuit-map.coordinates"`,
     wrapping at narrow widths). Accessible text: `Published coordinates for {circuit name}: latitude
     {lat}, longitude {lng}`.
  5. **Source and attribution row** (always visible, including loading/offline/error):
     `© OpenStreetMap contributors` as a link button (`circuit-map.osm-attribution`, opens
     `https://www.openstreetmap.org/copyright` via `Launcher.OpenAsync` with the existing catch pattern
     and `SemanticProperties.SetHint("Opens in your browser")`), plus the existing Jolpica data credit
     (`Surfaces.JolpicaCredit()` or equivalent) because the coordinates come from Jolpica. Attribution
     must not be hidden behind an info tap or only drawn inside tiles.
  6. **Status row**: `Surfaces.StatusBar` bound to `Status`/`IsBusy`, with `A11y.WatchStatus` so loading and
     failure are announced.
- Opening is immediate: header, pin data, coordinate panel and attribution do not wait on tiles. The
  initial centre is applied instantly (no fly-to animation).

### Loading, error and offline states

- **Loading**: map canvas shows the palette background while tiles arrive; status says `loading map tiles…`
  (spinner via `IsBusy`); coordinates, attribution and controls stay readable.
- **Tile error / offline**: status states plainly e.g. `map tiles unavailable — showing published
  coordinates only` (optionally the reason), no fabricated tiles or fallback source. The map canvas keeps
  whatever palette background/pin Mapsui can draw; the coordinate panel, attribution and controls remain
  usable. Re-opening the page retries tiles. No crash, no stale tiles from another venue, no invented data.
- **Missing/invalid coordinates** (page reached directly or corrupted input): explicit state
  `map unavailable: coordinates not published`; no map control and no pin. Out-of-range, NaN or infinite
  values are rejected. Valid `0` values are coordinates, not "absent".
- Tile requests do not block the UI thread and leaving the page cancels/ignores late tile results and
  status callbacks.

### UI/UX design (existing tokens, verified with ui-ux-pro-max)

Applied from the `ui-ux-pro-max` searches for accessible map gestures, touch targets, map-pin semantics and
dark-mode contrast, fitted to the app's HUD/FUI palette already encoded in `Theme/Tokens.cs`,
`Theme/Palette.cs`, `Theme/Surfaces.cs` and `Theme/Themes.cs` (no new palette, font or raw hex):

- **Visual hierarchy**: display family for the venue name and headings, `Surfaces.Mono` for coordinates,
  captions and map controls, 4/8 spacing rhythm (`Space1`–`Space6`), `Surfaces.Card` for the header/info
  blocks and `Border` framing the map.
- **Color**: page `Background`; panels/controls `Surface`/`SurfaceRaised`; text `TextPrimary` (>= 4.5:1) and
  `TextSecondary` (captions, >= 4.5:1); dividers `Border`. Pin fill `Live` (#E10600 red role already used
  for markers/start-finish) with a `TextPrimary` ring and label chip so it reads on raster tiles in both
  themes. Existing `Button` visual states (focus border `LiveText`, pressed `Live` with white text,
  disabled opacity) come from `Themes.ApplyControlStyles`.
- **Map tiles vs theme**: OSM standard raster tiles are light. In both themes the page chrome, controls,
  pin ring/label and coordinate panel follow the palette. If research finds a keyless dark tile style with
  acceptable OSM-compatible terms, switch tiles by theme; otherwise keep standard OSM tiles in both themes
  and verify pin/label contrast on them. Never add a keyed provider to get a dark map.
- **Interaction**: buttons give pressed feedback via the house visual states, never shift layout; map
  gestures are paired with visible buttons; back navigation stays native.
- **Text**: all labels wrap; 1.3× Android text and narrow phone widths must not clip coordinates or
  controls. Essential information (venue, coordinates, attribution) is text outside the map image, never
  only on the canvas.
- **Theme switch**: the page rebuilds on palette change like every other screen. Placeholder: confirm
  whether the Mapsui control can be reused across the rebuild; if not, detach/recreate it without
  re-parenting (see `Surfaces.Detach` and the rebuild notes in `Themes.cs`), and verify the pin stays
  centred and no native view leaks.

### Accessibility, touch and screen reader

- Entry button: native `Button`, descriptive accessible name/hint above, target >= `Tokens.MinTouchTarget`
  (44 pt iOS, 48 dp elsewhere), >= `Tokens.TouchSpacing` (8) between touchables.
- Map page: Level 1 heading; map container description `Interactive map centred on {circuit name} at
  latitude {lat}, longitude {lng}` with a hint naming drag/pinch/wheel zoom and the **Zoom in**, **Zoom
  out**, **Centre on pin** buttons. The map container carries that semantic description; the visible
  coordinate panel and explicit buttons remain the primary accessible path.
- Controls have visible text labels (not glyph-only) and accessible names; attribution link announces that
  it opens in the browser. Windows keyboard focus/activation works through the existing Button styles.
- Status changes (loading, ready, tile unavailable, invalid coordinates) are announced via
  `A11y.WatchStatus`; coordinate text is read as latitude/longitude, never bare numbers.
- Reduced motion: no fly-to or looping animation; centre/zoom instantly (or follow the OS reduced-motion
  setting if Mapsui animates).
- No location permission prompt on any platform: the map centres only on published coordinates and never
  reads device GPS or shows a blue-dot/current-location marker.

### Platform behavior

- **Android**: touch drag pan and pinch zoom plus the visible buttons; system Back returns to
  `CircuitRecordPage`; 48 dp targets; `INTERNET` is already declared in the manifest, so no new permission is
  required. Mapsui 5.3.0 rendered Silverstone at `52.0786, -1.01694` (`%TEMP%/f1-map-verify-android/map.png`).
- **Windows**: mouse drag pan, wheel zoom, Tab focus and Enter/Space on the buttons; `Mapsui.Maui` 5.3.0
  restored and rendered the OSM map at `24.4672, 54.6031` on the unpackaged
  `net11.0-windows10.0.19041.0` exe in the isolated `F1APP_DATA_DIR` lane (`%TEMP%/f1-map-verify/map9.png`).
- **iOS**: 44 pt targets; edge-swipe Back versus horizontal map pan conflict to be checked; Mapsui
  iOS/MAUI compatibility and compile/UI verification require macOS/Xcode and are blocked on this host
  (see the `[blocked] iOS compile and UI automation` TODO). Report blocked, never passed.
- Shared: one implementation, no platform-specific tile source, no API key, no location permission.

## Research findings (confirmed 2026-12-25)

Full evidence is in [`docs/research/2026-12-25-mapsui-circuit-location.md`](../docs/research/2026-12-25-mapsui-circuit-location.md):

- `Mapsui.Maui` **5.3.0** is the current stable (MIT), targeting `net9.0`/`net9.0-android` and consuming the app's
  `net11.0` targets through NuGet compatibility. `Directory.Packages.props` pins it; restore/build passed on
  Windows and Android. The page uses `MapControl(RenderBackend.Software)` because Mapsui warns the default GPU
  SKGLView backend breaks with the app's pinned SkiaSharp 4.159.0.
- Tile source: `https://tile.openstreetmap.org/{z}/{x}/{y}.png`, no key/auth; the measured request with the app
  User-Agent returned `200`, `image/png`, 6,788 bytes and cache headers. OSM policy requires a visible attribution,
  an identifying User-Agent, at least 7-day caching and no offline pre-seeding; standard OSM tiles stay light in both
  app palettes (no keyless dark basemap was verified).
- Mapsui setup is only `UseSkiaSharp()` (already in `MauiProgram`) plus `MapControl`; no DI/assembly registration is
  needed. `OpenStreetMap.DefaultCache` is set to a 7-day BruTile `FileCache` under `FileSystem.CacheDirectory`;
  `OpenStreetMap.CreateTileLayer(UserAgent)` supplies the tile layer and automatic attribution. The exact pin is a
  `PointFeature` with `SymbolStyle` ellipse + `LabelStyle` label at `SphericalMercator.FromLonLat(lon, lat)`;
  `Navigator.CenterOnAndZoomTo` centers instantly at zoom level 14.
- `TileLayer.DataChanged` reports `Error` for tile failures and `Busy == false` when settled, driving the page's
  loading/ready/unavailable status. No location permission or device GPS is used.

## Implementation notes

- `VenueCoordinates` validates finite WGS84 latitude/longitude and formats invariant shortest round-trip values;
  `CircuitRecordViewModel.Coordinates` exposes it only from the loaded Jolpica record.
- `CircuitRecordPage` shows the exact coordinate fact and the explicit `circuit.open-map` **View on map** button
  only when coordinates exist; tapping pushes transient `CircuitLocationMapPage` with the loaded venue snapshot.
- `CircuitLocationMapPage` uses Mapsui `MapControl(RenderBackend.Software)`, OSM tiles, a labelled red/white pin,
  Zoom in / Zoom out / Centre on pin, exact LAT/LON panel, visible OSM copyright link and `Surfaces.JolpicaCredit`,
  and an accessible status bar. `CircuitLocationMapViewModel` owns loading/ready/failure/missing states.
- Route `circuit-map` is registered in `AppShell` and both page/view model are registered transient in
  `MauiProgram`.

## Acceptance Criteria

- [x] `CircuitRecordPage` shows exact published coordinates (no `F4` rounding) and an explicit, accessible
      **View on map** action only when both coordinates are present; absent coordinates show no map
      affordance and no invented location.
- [x] Tapping **View on map** opens a transient map page centred exactly on the published latitude/longitude
      with a labelled pin at that coordinate; no additional provider request is made for the location.
- [ ] The map supports pan/zoom gestures and visible **Zoom in**, **Zoom out** and **Centre on pin** buttons
      meeting platform touch targets, and shows the exact latitude/longitude text and venue label.
      (Controls and exact text verified on Windows + Android. 2026-12-26 Android live run: pan swipe moved the map,
      Zoom in zoomed, Zoom out restored, Centre on pin recentred; pinch-zoom not exercised.)
- [ ] `© OpenStreetMap contributors` attribution (with working copyright link) and the Jolpica data credit
      are visible on the map page in every state; no API key or secret is introduced. (Ready-state attribution
      captured; 2026-12-26 Android: attribution visible in ready, dark and offline states. Windows also kept
      attribution visible with the tile host unreachable. Copyright-link activation remains unverified.)
- [ ] Loading, tile error, offline and missing/invalid coordinate states are explicit and truthful;
      coordinates, attribution and controls remain readable offline; no invented tiles, coordinates or
      circuit geometry. (View-model states, missing-coordinate page state and 2026-12-26 Android offline capture:
      empty map, pin/label, exact LAT/LON, attribution, controls and `map tiles unavailable — showing published
      coordinates only (Connection failure)` all shown, and ready status returned after the network came back.
      [Windows tile-host failure](../docs/agent/findings.md#2026-12-31--windows-venue-map-tiles-unreachable) also
      kept the pin, coordinates and credits with no tiles; online relaunch restored the basemap.)
- [ ] Accessibility: Level 1 heading, descriptive entry/map/control labels and hints, live status
      announcements, Windows keyboard focus, reduced-motion-safe behaviour, and no location permission.
      (UIA tree/description and labels verified; keyboard focus and screen-reader pass open.)
- [ ] Light and dark palettes use existing tokens/surfaces, rebuild on theme change without leaking or
      re-parenting the map control, and keep pin/label/control contrast readable. The live visual check passed
      on Android and [Windows](../docs/agent/findings.md#2026-12-31--windows-venue-map-live-theme-switch): the
      zoomed view, controls, pin and status survived both palette changes. No memory-leak check was run.
- [x] Research doc records the verified Mapsui package and tile source (base URL, no key, usage/limit,
      coverage, attribution/licence, User-Agent) before the package/source is added; per-host lockfiles and
      central package management stay clean.
- [x] Unit/VM tests cover coordinate validation/formatting, entry availability with/without coordinates and
      map view-model states; Windows and Android Release builds and format checks pass.
- [ ] Windows and Android Ailoha verification with screenshot evidence passes for both themes, map
      interaction, loading/offline/error and accessibility states; iOS is reported blocked if no macOS host.
      ([Windows dark and Android light runtime screenshots](../docs/agent/findings.md#2026-12-25--unblock-wave-4-circuit-venue-location-map-mapsui--osm)
      show ready maps. The 2026-12-26 Android run via Ailoha + adb screencap covered pan/buttons, live theme switch,
      offline failure and recovery. The [2026-12-31 Windows Ailoha run](../docs/agent/findings.md#2026-12-31--windows-venue-map-live-theme-switch)
      covered both live theme directions, Zoom in and Centre on pin. A separate Windows Ailoha run covered
      unreachable tiles. Remaining gestures, copyright-link activation, keyboard focus, screen reader and
      large text are unverified; iOS is blocked.)
- [x] `docs/plan.md`, the new research file and the source tables (`AGENTS.md`, `README.md`) are updated for
      the confirmed tile source; `TODOs.md` is closed out when implemented.

## Edge Cases

- One coordinate `null`, both `null`, empty/whitespace/unparsable Jolpica values, out-of-range or non-finite
  numbers; zero latitude/longitude is valid, not absent.
- Coordinates with 4, 5 or 6 decimal places; device locale uses a comma decimal separator (always show
  invariant decimal point matching the published payload).
- Offline/airplane mode when opening the page; tiles load partially then fail; tile HTTP error/429/timeout;
  slow tiles while the user navigates Back; page reopened after a failure.
- Theme switched while the map is open; window resize/rotation; rapid double tap on **View on map** (one
  pushed page only).
- Circuit load replaced or unavailable (no stale/previous venue map action).
- Screen reader reads map description vs native map view; 1.3× Android text and narrow phone width.

## Suggested Approach

- Add a small pure `VenueLocation`/`VenueCoordinates` helper (in `F1App.Domain` or the existing
  `F1App.Telemetry.Facts` area): validates finite/in-range latitude and longitude, preserves the raw
  doubles, and formats them with invariant shortest round-trip precision for display. Reuse it on
  `CircuitRecordPage`, the map page and tests so both screens show the same exact value.
- Expose the loaded venue location (and an `HasLocation` state) from `CircuitRecordViewModel`; add a
  transient `CircuitLocationMapViewModel` (or equivalent) for the map page's label, exact coordinate text,
  status, loading/ready/tile-unavailable state and validation. Keep the page free of provider calls.
- Push `CircuitLocationMapPage` from `CircuitRecordPage` like `WhatIfPage`: register the page and route
  `circuit-map` in `MauiProgram`/`AppShell`, pass the immutable venue snapshot, rebuild on theme change.
- Reference `docs/research/2026-12-25-mapsui-circuit-location.md` for the verified Mapsui control/tile
  implementation details.
- Rejected alternatives: opening an external maps app (not in-app interactive map, no exact coordinate
  display); reusing the Track screen's GPS outline map (replay-only car geometry, wrong concept, no OSM
  tiles or venue coordinates); a static map image (not interactive, likely keyed); geocoding
  locality/country/name (would invent or approximate a coordinate).

## Testing Plan

Run the repository PR gate from `.github/workflows/ci.yml` and `.github/workflows/blacktop-tests.yml`:

```bash
# .NET core: build, tests, and format check
dotnet restore src/F1App.Domain/F1App.Domain.csproj
dotnet restore src/F1App.Telemetry/F1App.Telemetry.csproj
dotnet restore src/F1App.Visuals/F1App.Visuals.csproj
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet restore tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj
dotnet build src/F1App.Domain/F1App.Domain.csproj -c Release --no-restore
dotnet build src/F1App.Telemetry/F1App.Telemetry.csproj -c Release --no-restore
dotnet build src/F1App.Visuals/F1App.Visuals.csproj -c Release --no-restore
dotnet build tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --no-restore
dotnet build tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release --no-restore
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --no-build --logger "console;verbosity=normal"
dotnet test tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format src/F1App.Visuals/F1App.Visuals.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
dotnet format tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj --verify-no-changes

# Worker suites
npm --prefix tools/jolpica-cache test
npm --prefix tools/blacktop-proxy test
node --test tools/cloudflare/deploy-worker.test.mjs

# Compile every live check; do not run network probes
for script in tools/*.cs; do dotnet build "$script" -v quiet; done

# MAUI app compile gates (workloads must be installed)
dotnet workload restore src/F1App.App/F1App.App.csproj
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
```

Spec-specific unit and view-model checks:

- `tests/F1App.Telemetry.Tests/CircuitRecordTests.cs` / new tests: exact coordinate parsing and formatting
  (invariant, no rounding, `0`/`null`/out-of-range), `CircuitRecord` without coordinates stays
  coordinate-less (no invented values).
- `tests/ResultsSelectionChecks/Program.cs` (VM checks): `CircuitRecordViewModel` exposes the map action
  only with both coordinates and passes the raw values; `CircuitLocationMapViewModel` covers missing
  coordinates, loading/ready/tile-failure statuses, and coordinate text. Run with the Windows Debug app
  output, e.g.:
  ```bash
  dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
  dotnet run --project tests/ResultsSelectionChecks/ResultsSelectionChecks.csproj -p:ResultsAppBuild=src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64
  ```
  (the runner needs the app output on `PATH`/`ResultsAppBuild`; add new checks to its check list).
- `tests/F1App.UITests.Windows` / `tests/F1App.UITests.Android`: add deterministic checks for the
  `circuit.open-map` entry and `circuit-map.*` controls where the lane can supply a real loaded circuit;
  record provider-dependency or blocked setup honestly. Do not invent provider data for the test.

### Ailoha UI verification (Windows and Android, screenshot evidence required)

Follow [`docs/deploy/ui-review-walkthrough.md`](../docs/deploy/ui-review-walkthrough.md). Both platforms
are required; a build or one platform is not a UI pass. Record platform, scenario, screenshot path and
finding in the task report/findings, or document the blocked platform and leave that acceptance note open.

**Android emulator** (device/emulator available in the environment): install a Debug build with the dev
agent, forward the agent port, then capture the circuit page and map:

```bash
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
cd C:/projects/F1MauiApp
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -t:Install
adb devices
adb -s emulator-5554 forward tcp:9233 tcp:9233
"$HOME/.ailoha/bin/ailoha.exe" --platform android --agent-port 9233 ui screenshot --output %TEMP%/f1-circuit-map-android.png
```

**Windows desktop**: build and launch the Debug Windows executable, then use the agent port it logs
(11233 when free):

```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe &
"$HOME/.ailoha/bin/ailoha.exe" --platform maui --agent-port 11233 ui screenshot --output %TEMP%/f1-circuit-map-windows.png
```

**Both platforms**: on each platform and in both light and dark themes, open a race with a published
circuit (a real Jolpica/cached payload; record the venue), open **Circuit**, capture the exact coordinates
and visible **View on map** (`circuit.open-map`) affordance, tap it and capture the map centred on the pin
with its label, coordinate panel, **Zoom in** / **Zoom out** / **Centre on pin** controls and
`© OpenStreetMap contributors` link. Pan, pinch/wheel zoom and use the buttons; confirm the pin stays at
the published coordinate and **Centre on pin** restores it. Confirm the coordinate text matches the
published payload without rounding. Tap the attribution link and confirm it opens the OSM copyright page
(or record the blocked browser). Exercise offline/tile-failure state (airplane mode / blocked tile host)
and confirm the explicit status while coordinates and attribution stay readable; capture a circuit page
with absent coordinates (VM/unit coverage and a suitable real record, never invented UI data) and confirm
no map affordance. Inspect the UI tree/screen-reader text for the entry, map description, controls and
status; capture 1.3× Android text and narrow phone width, and Windows keyboard focus/tab order.

Save each screenshot under `%TEMP%` (not committed) and record the exact path, platform, scenario and
finding in the task report; use the agent's UI tree/API for element state when the CLI `ui tree` returns
empty. iOS remains blocked on a non-macOS host unless a macOS run is supplied.

Do not run deploy, publish, release, live-provider probes, or opt-in Appium suites as part of default
validation; add spec-specific manual checks only when required.

## Documentation Updates

- New `docs/research/2026-12-25-mapsui-circuit-location.md` records the verified Mapsui package, tile source
  request, attribution/licence/User-Agent and implementation evidence.
- `docs/plan.md` circuit/venue identity notes record the map entry.
- `AGENTS.md` current-sources table and `README.md` data-sources table include the OSM tile source and its
  attribution/licence/usage terms.
- `TODOs.md` closeout entry when implemented; historical records remain unchanged.

## Risks / Open Questions

- Mapsui 5.3.0 ships `net9.0` assets; it rendered on Windows and Android with `net11.0`, but
  iOS and older API-24 device behavior remain unverified. The page uses the Software
  backend to avoid the known SKGLView issue with SkiaSharp 4.159.0.
- OSM standard tiles were verified with one real request and the app User-Agent; the tile service is
  best-effort (no SLA), and offline/error state was covered by the view-model tests but still needs a device
  airplane-mode capture. No keyless dark basemap was verified; standard OSM tiles stay light in both themes.
- Mapsui native-control accessibility and the light/dark theme rebuild path still need device/Ailoha
  inspection; the explicit coordinate panel, buttons and attribution remain outside the map canvas.
- `F1App.UITests` Windows/Android map checks depend on a real loaded circuit provider payload; blocked setup
  or absent provider data must be reported, not faked.
- Existing Windows Ailoha lane isolation and the blocked iOS lane remain as recorded in `TODOs.md`.
