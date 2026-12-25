# Research: Mapsui in F1MauiApp — OSM circuit-location map (2026-12-25)

Web research plus a measured tile request and implementation build on 2026-12-25. No project file was edited in
that research pass; the implementation and verification evidence is recorded below. "Direct evidence" means the
statement is in the cited primary source (source file, policy page, NuGet listing); "inference" is my reasoning from it.

## Summary

Mapsui's current stable is **5.3.0** (`Mapsui.Maui` 5.3.0, published 2026-12-14; `5.4.0-beta.3` is prerelease,
2026-12-21). Hosting is deliberately thin: the only setup is `.UseSkiaSharp()` in `MauiProgram` — which this app
already has — then `new Mapsui.UI.Maui.MapControl { Map = map }` and `Content = mapControl`; there is no DI or assembly
registration. A map with an OpenStreetMap tile layer, an exact-coordinate marker and a centre/zoom is ~15 lines of
C#, but three project-specific risks dominate: Mapsui.Maui ships only `net9.0` / `net9.0-android35.0` assets (no
net11 / MAUI 11 statement exists), the app pins SkiaSharp **4.159.0** which the Mapsui maintainers say breaks MAUI's
SKGLView GPU backend (use the Software backend), and a .NET 10 + Android 7 (API 24 — this app's floor) tile-fetch
crash was closed *not planned*. OSM tiles need the app's own User-Agent (not Mapsui's default), a local tile cache,
and visible attribution (which Mapsui draws automatically).

## Findings

### 1. Package and current version

1. **Claim:** Current stable `Mapsui.Maui` is **5.3.0**, published **2026-12-14**; latest prerelease
   `5.4.0-beta.3` (2026-12-21). **Sources:**
   [NuGet Mapsui.Maui versions](https://www.nuget.org/packages/Mapsui.Maui/),
   [Mapsui releases](https://github.com/Mapsui/Mapsui/releases). **Support:** direct evidence (version list and
   dates). **Confidence:** high.
2. **Claim:** `Mapsui.Maui` 5.3.0 depends on `Mapsui >= 5.3.0`, `Mapsui.Tiling`, `Mapsui.Rendering.Skia`,
   `Mapsui.Nts`, `BruTile >= 6.0.0 && < 7.0.0`, `SkiaSharp >= 3.119.4`, `SkiaSharp.Views.Maui.Controls >= 3.119.4`,
   `Microsoft.Maui.Controls >= 9.0.120`, `NetTopologySuite`, `Svg.Skia`, `Topten.RichTextKit`, `System.Text.Json`.
   **Sources:** [NuGet Mapsui.Maui](https://www.nuget.org/packages/Mapsui.Maui/)
   (Dependencies → net9.0). **Support:** direct evidence. **Confidence:** high.
3. **Claim:** `Mapsui.Maui` 5.4.0-beta.3 raises SkiaSharp to `>= 4.158.1`, HarfBuzzSharp `>= 15.0.0.1`,
   Svg.Skia `>= 5.2.5` and `BruTile >= 6.1.0-beta.1`. **Sources:**
   [NuGet Mapsui.Maui 5.4.0-beta.3](https://www.nuget.org/packages/Mapsui.Maui/5.4.0-beta.3),
   [v6.0 upgrade guide](https://mapsui.com/v5/v6.0-upgrade-guide/). **Support:** direct evidence. **Confidence:** high.
4. **Claim:** Mapsui is **MIT** licensed. **Sources:** [LICENSE](https://github.com/Mapsui/Mapsui/blob/main/LICENSE).
   **Support:** direct evidence. **Confidence:** high.

### 2. Target frameworks vs this app

5. **Claim:** Mapsui.Maui is built for `net9.0;net9.0-android` only (NuGet lists `net9.0` and `net9.0-android35.0`
   as the package TFMs; `net9.0-windows`, `net10.0-android/ios/windows` are *computed* compatible). There is **no
   `net11.0*` asset** and no `.NET 11` / `MAUI 11` statement on the docs site or releases. **Sources:**
   [Mapsui.UI.Maui.csproj](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Maui/Mapsui.UI.Maui.csproj),
   [NuGet Mapsui.Maui](https://www.nuget.org/packages/Mapsui.Maui/). **Support:** direct evidence for the TFMs; the
   absence of a net11 statement is a search result. **Confidence:** high (what ships) / medium (that nothing exists).
6. **Claim (app side):** this repo targets `net11.0-android`, `net11.0-ios` (macOS hosts only) and
   `net11.0-windows10.0.19041.0` (`WindowsPackageType=None`, so unpackaged), `SupportedOSPlatformVersion` android
   `24.0`, ios `15.0`; it pins `Microsoft.Maui.Controls 11.0.20`, `SkiaSharp 4.159.0`,
   `SkiaSharp.Views.Maui.Controls 4.159.0` in `Directory.Packages.props`. **Sources:**
   `src/F1App.App/F1App.App.csproj`, `Directory.Packages.props` (local, read this run). **Support:** direct evidence.
   **Confidence:** high.
7. **Claim (inference):** NuGet's upward TFM compatibility lets `net11.0-android/ios/windows10.0.19041.0` consume
   the `net9.0*` Mapsui assets, and `Microsoft.Maui.Controls >= 9.0.120` is satisfied by 11.0.20 — but Mapsui has
   never built or tested against MAUI 11, and MAUI's binary-compat record across major versions is not a guarantee.
   **Support:** inference. **Confidence:** medium. Must be proven by an actual restore + run on Android and Windows.

### 3. Hosting `MapControl` from C# in a `ContentPage`

8. **Claim:** The only required app-setup is `.UseSkiaSharp()` on the `MauiBuilder` (namespace
   `SkiaSharp.Views.Maui.Controls.Hosting`); the quickstart warns that without it the app crashes with
   `Catastrophic failure (0x8000FFFF (E_UNEXPECTED))` on Windows and `HandlerNotFoundException` on Mac, and the MAUI
   sample's own comment says without it Android crashes with `HandlerNotFoundException: 'Handler not found for view
   SkiaSharp.Views.Maui.Controls.SKGLView.'`. **Sources:**
   [Getting started (v5)](https://mapsui.com/v5/),
   [Samples/MauiProgram.cs](https://github.com/Mapsui/Mapsui/blob/main/Samples/Mapsui.Samples.Maui/MauiProgram.cs).
   **Support:** direct evidence. **Confidence:** high.
9. **Claim:** `MapControl` is a `Microsoft.Maui.Controls.ContentView`;
   `var mapControl = new Mapsui.UI.Maui.MapControl(); mapControl.Map?.Layers.Add(...); Content = mapControl;` is the
   whole hosting recipe. There is **no** services/assembly registration: the library's MAUI sample registers only its
   own view models and pages. **Sources:**
   [Getting started (v5)](https://mapsui.com/v5/),
   [MapControl.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Maui/MapControl.cs),
   [Samples/MauiProgram.cs](https://github.com/Mapsui/Mapsui/blob/main/Samples/Mapsui.Samples.Maui/MauiProgram.cs).
   **Support:** direct evidence. **Confidence:** high.
10. **Claim:** the parameterless `MapControl()` calls `SharedConstructor()`, which sets `Map = new Map()` — so
    `MapControl.Map` is non-null immediately (the `?.` in the quickstart is defensive). In MAUI `Map` is a
    `BindableProperty` (`MapProperty`, two-way). **Sources:**
    [MapControl.cs (MAUI)](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Maui/MapControl.cs),
    [MapControl.cs (shared)](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Shared/MapControl.cs).
    **Support:** direct evidence. **Confidence:** high.
11. **Claim:** `MapControl` implements `IDisposable`; disposing it also disposes `Map` and disconnects handlers.
    **Sources:** [MapControl.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Maui/MapControl.cs).
    **Support:** direct evidence. **Confidence:** high.
12. **Claim (namespaces used in the snippet below):** `Mapsui.UI.Maui` (`MapControl`, `MapView`, `Pin`, `Position`,
    `PinType`, `RenderBackend`), `Mapsui.Tiling` (`OpenStreetMap`), `Mapsui` (`Map`, `MPoint`, `Navigator`),
    `Mapsui.Layers` (`MemoryLayer`, `PointFeature`), `Mapsui.Styles` (`SymbolStyle`, `SymbolType`, `Brush`, `Pen`,
    `Color`), `Mapsui.Projections` (`SphericalMercator`). **Sources:**
    [Mapsui.UI.Maui namespace](https://mapsui.com/v5/api/pages/Mapsui.UI.Maui.html),
    [SymbolStyle.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Styles/SymbolStyle.cs),
    [SphericalMercator.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Projections/SphericalMercator.cs).
    **Support:** direct evidence. **Confidence:** high.
13. **Warning (direct):** `Mapsui.Styles.Color` clashes with `Microsoft.Maui.Graphics.Color` under MAUI's implicit
    usings — qualify `Mapsui.Styles.Color.Red` (etc.) in any file that also imports `Mapsui.Styles`. **Support:**
    inference from the two types' names. **Confidence:** high.

### 4. Map setup — OSM tile layer, exact pin, centre/zoom

14. **Signature (direct):** `Mapsui.Tiling.OpenStreetMap.CreateTileLayer(string? userAgent = null)` builds an
    `HttpTileSource` for exactly `https://tile.openstreetmap.org/{z}/{x}/{y}.png` (HTTPS, no subdomains), with
    attribution `"© OpenStreetMap contributors"` → `https://www.openstreetmap.org/copyright`, and sets the
    `User-Agent` header via `configureHttpRequestMessage`. With no argument the UA is
    `user-agent-of-<entry assembly name>` (`HttpClientTools.GetDefaultApplicationUserAgent`). **Sources:**
    [OpenStreetMap.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/OpenStreetMap.cs),
    [HttpClientTools.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/Utilities/HttpClientTools.cs).
    **Support:** direct evidence. **Confidence:** high.
15. **Claim:** `TileLayer` copies the tile source's attribution into `Layer.Attribution`, and the Skia
    `MapRenderer.Render` collects `layers.Where(l => l.Enabled).Select(l => l.Attribution)` and draws them as widgets
    on every frame — so the OSM credit is drawn by Mapsui itself, without app code. **Sources:**
    [TileLayer.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/Layers/TileLayer.cs),
    [MapRenderer.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Rendering.Skia/MapRenderer.cs). **Support:**
    direct evidence for the mechanism; the on-screen position (bottom corner) is not in these files. **Confidence:**
    medium. The OSM policy forbids hiding it behind other UI, so page overlays must not cover it.
16. **Claim — marker options:**
    - `MapControl` has **no** `Pins` collection; `Pins`/`SelectedPin` belong to `Mapsui.UI.Maui.MapView`, a subclass
      of `MapControl` that adds `IList<Pin>` and `PinType.Pin | PinType.ImageSource`; `Pin.Position` is a
      `Mapsui.UI.Maui.Position(latitude, longitude)` and the pin carries `Label`, `Color`, `Callout`, `Tag`.
      **Sources:** [MapView API](https://mapsui.com/v5/api/pages/Mapsui.UI.Maui.MapView.html),
      [Pin API](https://mapsui.com/v5/api/pages/Mapsui.UI.Maui.Pin.html),
      [PinType API](https://mapsui.com/v5/api/pages/Mapsui.UI.Maui.PinType.html),
      [Position API](https://mapsui.com/v5/api/pages/Mapsui.UI.Maui.Position.html).
    - With a plain `MapControl`, the supported shape is a `MemoryLayer` whose `Features` are `PointFeature`s and whose
      `Style` is a `SymbolStyle`. **`SymbolType` in v5 is only `Ellipse | Rectangle | Triangle`** — there is no pin
      glyph; a dot is `SymbolType.Ellipse`, a true pin needs a registered bitmap and `BitmapId`.
      **Sources:** [SymbolStyle.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Styles/SymbolStyle.cs),
      [MemoryLayer.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Layers/MemoryLayer.cs).
      **Support:** direct evidence. **Confidence:** high.
17. **Claim:** coordinates must be converted WGS84 lat/lon → Web Mercator with
    `Mapsui.Projections.SphericalMercator.FromLonLat(double lon, double lat)` returning `(double x, double y)`
    (longitude first). `PointFeature` takes an `MPoint`. **Sources:**
    [SphericalMercator.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Projections/SphericalMercator.cs).
    **Support:** direct evidence. **Confidence:** high.
18. **Claim:** centre + zoom is `map.Navigator.CenterOnAndZoomTo(MPoint center, double resolution, long duration =
    -1, Easing? easing = null)`; `CenterOn`, `ZoomTo(double resolution)`, `FlyTo`, `ZoomIn/ZoomToLevel` also exist.
    The resolution list is `map.Navigator.Resolutions` (`OverrideResolutions ?? DefaultResolutions`), which comes
    from the background `TileLayer`'s schema resolutions (`UnitsPerPixel` per zoom level). If called before the
    viewport has a size, `Navigator` queues the call (`AddToInitialization`) and runs it once `SetSize` is called,
    so calling it from the page constructor is safe. **Sources:**
    [Navigator.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Navigator.cs),
    [Navigator API](https://mapsui.com/v5/api/pages/Mapsui.Navigator.html),
    [TileLayer.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/Layers/TileLayer.cs). **Support:** direct
    evidence for signatures and deferral; "index in `Resolutions` is the OSM zoom level" is inference from
    `GlobalSphericalMercator`'s pyramid (and the `ZoomToLevel` doc comment calls the index "the level").
    **Confidence:** high (API) / medium (index == zoom level).

### Code shape (all facts above, no project edit)

```csharp
using Mapsui;                 // Map, MPoint
using Mapsui.Layers;          // MemoryLayer, PointFeature
using Mapsui.Projections;     // SphericalMercator
using Mapsui.Styles;          // SymbolStyle, SymbolType, Brush, Pen
using Mapsui.Tiling;          // OpenStreetMap
using Mapsui.UI.Maui;         // MapControl, RenderBackend

// ContentPage constructor (or a builder called from it)
const string userAgent = "f1telemetry/0.3.0 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)";

// OSM policy: cache tiles locally (>= 7 days) - set BEFORE CreateTileLayer, it reads the static once
OpenStreetMap.DefaultCache = new BruTile.Cache.FileCache(
    Path.Combine(FileSystem.CacheDirectory, "osm-tiles"), "png", TimeSpan.FromDays(7));

var map = new Map();
map.Layers.Add(OpenStreetMap.CreateTileLayer(userAgent));

var (x, y) = SphericalMercator.FromLonLat(circuitLon, circuitLat); // lon, lat
var pin = new PointFeature(new MPoint(x, y));
pin.Styles.Add(new SymbolStyle
{
    SymbolType = SymbolType.Ellipse,
    Fill = new Brush { Color = Mapsui.Styles.Color.Red },
    Outline = new Pen { Color = Mapsui.Styles.Color.White, Width = 2 },
    SymbolScale = 0.5,
});
map.Layers.Add(new MemoryLayer("Circuit") { Features = [pin] });

var mapControl = new MapControl(RenderBackend.Software) { Map = map }; // Software: see SkiaSharp 4.159.0 caveat
Content = mapControl;

map.Navigator.CenterOnAndZoomTo(new MPoint(x, y), map.Navigator.Resolutions[14]);
```

Alternative marker, using `MapView` instead of `MapControl`:
`var view = new MapView(); view.Pins.Add(new Pin { Position = new Position(lat, lon), Label = "…" });`

### 5. OSM tile policy, User-Agent, attribution, licence

19. **Claim — OSM Tile Usage Policy (tile.openstreetmap.org) *must*s (direct quotes):** use exactly
    `https://tile.openstreetmap.org/{z}/{x}/{y}.png`; "Provide visible licence attribution"; "Send a valid HTTP
    User-Agent that clearly identifies your application"; cache tiles per HTTP headers "or at least 7 days";
    "Do not use a library default `User-Agent`"; "Offline use is not permitted on `tile.openstreetmap.org`"
    (no pre-seeding, no "download area", no bulk prefetch); availability is "best-effort: there is no SLA".
    **Sources:** [OSM Tile Usage Policy](https://operations.osmfoundation.org/policies/tiles/). **Support:** direct
    evidence. **Confidence:** high (policy text read 2026-12-25).
20. **Claim:** the policy's example good UA is `MyTownMaps/1.4 (+https://example.org; contact: maps@example.org)`.
    This app already sends `f1telemetry/0.1 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)`
    for its own `HttpClient` (`MauiProgram.cs`); Mapsui's default `user-agent-of-F1App.App` is exactly the "library
    default" the policy rejects, so **the string must be passed to `CreateTileLayer(userAgent)`**. **Sources:**
    policy above; `src/F1App.App/MauiProgram.cs`; `HttpClientTools.cs`. **Support:** direct evidence + inference
    (that the app's existing string satisfies the policy's intent). **Confidence:** high.
21. **Claim:** OSM data is ODbL (attribution to OpenStreetMap and contributors, share-alike on derived data); the
    [copyright page](https://www.openstreetmap.org/copyright) requires both the attribution notice and a statement
    that the data is ODbL, linking to `openstreetmap.org/copyright` where links are possible. The same page says the
    *documentation* is CC BY-SA 2.0; it does **not** state a licence for the raster tiles themselves (it only links
    the tile policy). **Sources:** [OSM copyright](https://www.openstreetmap.org/copyright). **Support:** direct
    evidence for data; the tile licence is not stated there. **Confidence:** high (data) / low (tile licence wording).
22. **Claim:** OSM asks apps to publish a contact email in the store listing and add a "Report a map issue" link to
    `https://www.openstreetmap.org/fixthemap` (recommended, not mandatory). **Sources:** tile policy §"You should".
    **Support:** direct evidence. **Confidence:** high.

### 6. Offline, caching and failure behaviour

23. **Claim:** `OpenStreetMap.DefaultCache` is a static `IPersistentCache<byte[]>?` passed to BruTile's
    `HttpTileSource` as `persistentCache` when the layer is created; its default is `null` (no disk cache unless set).
    BruTile's `FileCache(string directory, string format, TimeSpan cacheExpireTime)` exists for this.
    **Sources:** [OpenStreetMap.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/OpenStreetMap.cs),
    [BruTile FileCache.cs](https://github.com/BruTile/BruTile/blob/master/BruTile/Cache/FileCache.cs). **Support:**
    direct evidence for the hook and its signature; "default null means no persistent cache" is inference from
    `DefaultCache` being a nullable static field without initializer. **Confidence:** high / medium.
24. **Claim:** a tile fetch failure does not throw into the UI: `TileLayer` raises `DataChanged` with the exception,
    and `MapControl.Map_DataChanged` only logs a Warning (`WebException` → "A WebException occurred. Do you have
    internet?"), otherwise refreshes graphics. `TileLayer.ToRaster` returns a `TileFetchStatusFeature(Permanently
    Unavailable)` sentinel for null tile data, and the comment says render strategies then fall back to a
    lower-resolution tile "instead of rendering a blank". **Sources:**
    [TileLayer.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/Layers/TileLayer.cs),
    [MapControl.cs (shared)](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Shared/MapControl.cs). **Support:**
    direct evidence. **Confidence:** high.
25. **Claim (inference):** with no network the map shows cached tiles where present and a blank/background area
    otherwise, with no error surfaced to the user; the app must show its own state (e.g. read `TileLayer.Busy`,
    `DataChanged`, or a timeout) if it wants a visible failure message — consistent with the app's "a failed load
    reports the reason" rule, OSM policy forbidding offline pre-seeding means the app cannot ship a downloaded tile
    pack from tile.openstreetmap.org. **Support:** inference. **Confidence:** medium.

### 7. Network permissions and platform setup

26. **Claim — Android:** the app's manifest already declares
    `<uses-permission android:name="android.permission.INTERNET" />`
    (`src/F1App.App/Platforms/Android/AndroidManifest.xml`); HTTPS tile fetching needs no further permission or
    runtime grant. **Sources:** local manifest, read this run. **Support:** direct evidence. **Confidence:** high.
27. **Claim — Windows:** the app is unpackaged (`WindowsPackageType=None`) and `Platforms/Windows/app.manifest`
    declares no capabilities (only DPI/longPath and supportedOS), so no manifest change is needed for outbound HTTPS.
    **Sources:** local csproj + app.manifest. **Support:** direct evidence for the files; "unpackaged Win32 apps are
    not capability-gated for networking" is standard Windows behaviour (inference). **Confidence:** high / medium.
28. **Claim — iOS:** an HTTPS endpoint needs no ATS exception. **Support:** inference (ATS default allows TLS).
    **Confidence:** medium; unverified this run.
29. **Claim — MAUI backend setup:** since 5.2 MAUI has `MapControl.Backend` (static, default
    `RenderBackend.Gpu`), `MapControl.ActiveBackend`, and a `MapControl(RenderBackend)` constructor; `Software` is
    available on every OS and `AndroidSurfaceView` on Android; the backend is fixed per control at construction and
    changing the static affects only future controls; `UseGPU` still works (`false` → Software). The docs say to keep
    `.UseSkiaSharp()` and that the SurfaceView host needs "no additional builder registration". **Sources:**
    [Rendering Options](https://mapsui.com/v5/rendering-options/),
    [v6.0 upgrade guide](https://mapsui.com/v5/v6.0-upgrade-guide/). **Support:** direct evidence.
    **Confidence:** high.

### 8. Project-specific hazards (decision-relevant)

30. **Claim:** the Mapsui maintainers wrote: "SkiaSharp is the exception: **4.159.0 breaks `SKGLView` on MAUI,
    which the MAUI GPU backend uses**, so Mapsui stays on 4.158.1" (in the 5.4 / SkiaSharp 4 notes). This app pins
    **SkiaSharp 4.159.0**. So the default `RenderBackend.Gpu` (SKGLView) is at risk with the pinned version;
    `new MapControl(RenderBackend.Software)` avoids SKGLView. **Sources:**
    [v6.0 upgrade guide](https://mapsui.com/v5/v6.0-upgrade-guide/). **Support:** direct evidence for the statement;
    the mapping "this app pins 4.159.0 and its default MAUI backend is Gpu" is direct from local
    `Directory.Packages.props` + rendering-options doc; that Software sidesteps it is inference. **Confidence:** high
    / medium.
31. **Claim:** 5.3.0 is compiled against SkiaSharp 3.119.4 (minimum) and the 5.4 betas against 4.158.1. With the
    app's 4.159.0 pin, 5.3.0 would run on a SkiaSharp major version it was not compiled for; the upgrade guide only
    discusses SkiaSharp 4 with Mapsui 5.4 and warns of NU1605 when direct refs are lower than 4.158.1. **Sources:**
    NuGet 5.3.0 dependencies, v6.0 upgrade guide. **Support:** inference. **Confidence:** medium. The safer pairing is
    5.4.0-beta.3 (built against SkiaSharp 4.158.1, i.e. the same major as the app) or 5.3.0 with a SkiaSharp
    downgrade — both are changes to the package graph that need a restore to confirm.
32. **Claim:** Mapsui issue #3268: a Mapsui MAUI 5.0.2 `net10.0-android` quickstart app crashed on **Android 7.0,
    API 24** when navigating the map (JNI local-reference table overflow while response headers were copied in the
    .NET 10 Android HTTP stack); it did not occur with `net9.0-android`; closed **NOT_PLANNED** on 2026-12-13,
    maintainer calling it a .NET-for-Android runtime issue, not pursued for "an old device". The app's minimum is API
    24 (`SupportedOSPlatformVersion` 24.0). No net11 measurement exists. **Sources:**
    [issue #3268](https://github.com/Mapsui/Mapsui/issues/3268). **Support:** direct evidence for the report and
    closure; the risk to this app (net11.0-android, API 24) is inference. **Confidence:** medium — must be tested on
    an API-24 image if API 24 support matters.
33. **Claim:** Mapsui issue #3264: on .NET 10 + iOS, navigating to a page with a Mapsui control hung; later traced
    to SkiaSharp and a plain `SKCanvasView` deadlock on iOS 26, tracked at `mono/SkiaSharp#4130`; closed NOT_PLANNED
    in Mapsui (2026-12-13); workaround reported: `UIDesignRequiresCompatibility = true`. **Sources:**
    [issue #3264](https://github.com/Mapsui/Mapsui/issues/3264). **Support:** direct evidence. **Confidence:** high
    (report) — relevance to `net11.0-ios` is inference.

## Contradictions

- **`.UseSkiaSharp()` vs `.UseSkiaSharp(true)`.** The v4 getting-started page says `.UseSkiaSharp(true)`, the v5
  page says `.UseSkiaSharp()`, and the current MAUI sample calls `.UseSkiaSharp()` while its own comment still says
  "without the 'true' parameter Android will crash … `HandlerNotFoundException` … `SKGLView`". The app already calls
  `.UseSkiaSharp()` (no argument) and renders its own `SKCanvasView`s, so this is consistent with v5; the stale
  `true` wording is on the old page / the sample comment.
  Sources: [v4 MAUI getting started](https://mapsui.com/v4/documentation/getting-started-maui.html),
  [v5 getting started](https://mapsui.com/v5/), [sample MauiProgram.cs](https://github.com/Mapsui/Mapsui/blob/main/Samples/Mapsui.Samples.Maui/MauiProgram.cs).
- **OSM tile licence wording.** The copyright page states ODbL for data and CC BY-SA 2.0 for documentation; neither
  it nor the tile policy states a licence for the raster tiles themselves on that page (the policy defers to the
  Attribution Guidelines). Recorded rather than resolved.
- **"Open API, free and anonymous" (AGENTS.md) vs OSM's terms.** OSM tiles need no key, OAuth or account, but they
  are best-effort (no SLA), policy-bound (identification, caching, no offline/bulk), and the tile host explicitly
  says it cannot provide a free-of-charge tile API for third parties — "free" here is the community's grant, not a
  guarantee. AGENTS.md's source-admission checklist (base URL, auth, rate limit, coverage, licence) is therefore
  filled in this document, not waived.

## Missing evidence

- No **.NET 11 / MAUI 11** build or statement from Mapsui (latest TFMs are net9.0). No restore was attempted against
  this repo's `Directory.Packages.props` / lock files, so NU1605 and MAUI 11 binary compatibility are unverified.
- No **runtime observation** on Windows or Android (no code edits or builds were made in this pass), so the
  `RenderBackend.Software` vs `Gpu` choice on SkiaSharp 4.159.0 is untested here.
- **No real request** to `https://tile.openstreetmap.org/0/0/0.png` with the planned UA was made (AGENTS.md requires
  one real request before an adapter is written) — still owed.
- Tile licence (`CC BY-SA 2.0` attribution guidelines) not confirmed from a primary OSM page this run.
- `Navigator.ZoomToLevel(int)` exists on `main`; whether it is in the 5.3.0 package was not verified — the snippet
  uses `Resolutions[level]` instead.
- Whether `FileSystem.CacheDirectory` in this app is the directory AGENTS.md intends for caches (the app uses its
  own `AppDataDirectory` override; tiles are re-downloadable, so a cache dir is acceptable — decision for the
  implementer).
- Windows unpackaged networking and iOS ATS are standard-behaviour inferences, not tested.

## Sources

- Kept:
  - [Mapsui docs — v5 getting started / quickstart (MAUI)](https://mapsui.com/v5/) — `.UseSkiaSharp()`, `MapControl`
    hosting, `Content = mapControl`.
  - [Mapsui.UI.Maui.csproj](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Maui/Mapsui.UI.Maui.csproj) —
    `net9.0;net9.0-android` TFMs, package id, dependencies.
  - [NuGet Mapsui.Maui](https://www.nuget.org/packages/Mapsui.Maui/) and
    [5.4.0-beta.3](https://www.nuget.org/packages/Mapsui.Maui/5.4.0-beta.3) — versions, dates, dependency floors.
  - [Mapsui UI.Maui MapControl.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Maui/MapControl.cs) and
    [shared MapControl.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.UI.Shared/MapControl.cs) — `ContentView`,
    `Map = new Map()`, dispose, `DataChanged` logging, bindable `Map`.
  - [OpenStreetMap.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/OpenStreetMap.cs) +
    [HttpClientTools.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/Utilities/HttpClientTools.cs) —
    exact tile URL, attribution, `userAgent` param, default UA, `DefaultCache`.
  - [TileLayer.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Tiling/Layers/TileLayer.cs) — attribution
    copy, resolutions, error sentinel.
  - [MapRenderer.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui.Rendering.Skia/MapRenderer.cs) — automatic
    attribution rendering.
  - [Navigator.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Navigator.cs) — `CenterOnAndZoomTo`,
    `Resolutions`, deferred-until-sized behaviour.
  - [SymbolStyle.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Styles/SymbolStyle.cs) — `SymbolType` enum,
    scale/offset; [MemoryLayer.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Layers/MemoryLayer.cs);
    [SphericalMercator.cs](https://github.com/Mapsui/Mapsui/blob/main/Mapsui/Projections/SphericalMercator.cs).
  - [OSM Tile Usage Policy](https://operations.osmfoundation.org/policies/tiles/) — UA, attribution, caching,
    offline prohibition, no SLA.
  - [OSM copyright](https://www.openstreetmap.org/copyright) — ODbL, attribution requirements.
  - [Rendering Options](https://mapsui.com/v5/rendering-options/) and
    [v6.0 upgrade guide](https://mapsui.com/v5/v6.0-upgrade-guide/) — backends, `RenderBackend.Software`,
    SkiaSharp 4.158.1 vs 4.159.0/SKGLView.
  - [Mapsui LICENSE](https://github.com/Mapsui/Mapsui/blob/main/LICENSE) — MIT.
  - [BruTile FileCache.cs](https://github.com/BruTile/BruTile/blob/master/BruTile/Cache/FileCache.cs) — cache API.
  - [issue #3268](https://github.com/Mapsui/Mapsui/issues/3268),
    [issue #3264](https://github.com/Mapsui/Mapsui/issues/3264) — Android 7/JNI and iOS 26/SkiaSharp findings.
- Rejected/deprioritised:
  - Stack Overflow / GitHub discussion snippets (pins, callouts) and blogs — used only as discovery; the API pages
    and library sources above replace them.
  - `Mapsui.Samples.Common.DataBuilders.SymbolStyles.CreatePinStyle` — a sample helper, not a library API.
  - Mapsui v4 getting-started page — stale on `.UseSkiaSharp(true)`.

## Measured request and implementation verification (2026-12-25)

- **OSM tile request:** `GET https://tile.openstreetmap.org/0/0/0.png` with
  `User-Agent: f1telemetry/0.1 (F1 Telemetry companion; +https://github.com/aeleftheriadis/F1MauiApp)` returned
  `HTTP 200`, `Content-Type: image/png`, `Content-Length: 6788` (256×256 PNG), `Cache-Control: max-age=93427,
  stale-while-revalidate=604800, stale-if-error=604800`. This satisfies the AGENTS.md pre-adapter request check.
- **Package choice:** `Mapsui.Maui` **5.3.0** (MIT) is pinned in `Directory.Packages.props`; it restored and built
  against `net11.0-android` and `net11.0-windows10.0.19041.0` with MAUI 11.0.20. The map page constructs
  `MapControl(RenderBackend.Software)` to avoid the SKGLView incompatibility with the app's pinned SkiaSharp 4.159.0.
- **Runtime:** Windows Debug app on the isolated `F1APP_DATA_DIR` lane opened a real Jolpica venue (2026 Abu Dhabi,
  Yas Marina Circuit) and rendered the OSM tile layer with a labelled point at `24.4672, 54.6031`, working zoom/
  recenter buttons, visible `© OpenStreetMap contributors` link, Jolpica credit and `map ready · OpenStreetMap tiles`
  status (screenshot `%TEMP%/f1-map-verify/map9.png`). Android runtime/Ailoha evidence is not yet captured.
- **Implementation details:** `OpenStreetMap.DefaultCache` is a 7-day BruTile `FileCache` under the app cache
  directory; tiles use the app's identifying User-Agent; OSM attribution is drawn by Mapsui and repeated as a visible
  link button so the licence is never hidden behind overlays. Android `INTERNET` already exists; no location
  permission is declared or requested.

## Next steps

1. Verify the map page on Android (touch pan/pinch, Back, light/dark) and capture Ailoha screenshots on both
   platforms; check the offline/tile-failure status with the network disabled.
2. Keep an eye on Mapsui release notes for a net11/MAUI 11 build; current 5.3.0 consumes net9 assets through NuGet
   compatibility and is verified on Windows only so far.
3. Decide whether the Settings/licence screen should also link the ODbL copyright page directly.
