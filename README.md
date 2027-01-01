# F1 companion

A desktop-and-phone Formula 1 companion that replays recorded sessions, shows the archive from 1950 onwards, and
computes its record book — built entirely on **public, keyless data**, and honest about what that data does and does
not contain.

**Status: alpha.** `0.4.10-alpha.N`, distributed as a GitHub prerelease (Android APK, Windows folder, optional iOS
simulator build). There is no store listing and no stable release yet.

## Install the private alpha

The public APK from **Releases** cannot use the private Jolpica cache. For the private build, you need an `age`
identity that matches the build's recipient and a Jolpica enrollment key assigned to your device.

1. Sign in to GitHub and open the successful [Encrypted private alpha run](https://github.com/aeleftheriadis/F1MauiApp/actions/workflows/private-alpha.yml)
   shared with you. Under **Artifacts**, download `private-alpha-android` or `private-alpha-windows`. On a phone,
   open the run in your browser if GitHub Mobile doesn't show **Artifacts**. Downloads expire after seven days.
2. On the computer that holds your private `age` identity, extract the downloaded artifact ZIP. In the extracted
   folder, run the command for your platform, replacing the example identity path with yours:

   ```text
   age -d -i "C:/path/to/private-alpha.agekey" -o F1App-private.apk F1App-private.apk.age
   age -d -i "C:/path/to/private-alpha.agekey" -o F1App-private-win-x64.zip F1App-private-win-x64.zip.age
   ```

   **Windows workstation with a local checkout:** install [age](https://github.com/FiloSottile/age/releases)
   or use the copies in the checkout's ignored `.private-alpha/` folder if configured. From the extracted download
   folder, set `$local` to the checkout's `.private-alpha` path:

   ```powershell
   $local = 'C:\projects\F1MauiApp\.private-alpha'
   & "$local\age.exe" -d -i "$local\private-alpha.agekey" -o F1App-private.apk F1App-private.apk.age
   ```

   Keep this folder restricted to your Windows account. [`.gitignore`](.gitignore) excludes it from normal Git
   staging, not from backups, sync tools, or `git add -f`. Don't share or archive the folder.

3. **Android:** Copy the decrypted APK to your phone and open it from Files. If Android asks, allow installs from
   that app for this install, then turn the permission off again. Builds now use package `org.f1telemetry.companion`
   and the stable repository signing key. If you have an older `com.companyname.f1mauiapp` build or a build signed by
   an earlier CI runner, uninstall that old app once before installing this APK (its app data and enrollment key are
   removed; re-enter the device key below). Future private and public alpha builds update in place.
   **Windows:** Extract the decrypted ZIP to a folder and launch `F1App.App.exe` from that folder.
4. Open **More → Settings** on Android or **Media → Settings** on Windows. Under **Jolpica private alpha**, enter
   your device's enrollment key and select **Save key**. If the run includes `private-alpha-enrollment`, decrypt
   `jolpica-enrollment.txt.age` separately with the same identity and use its key only on the assigned device.
   Keep the private `age` identity and plaintext enrollment keys out of commits, screenshots and logs. The
   operator supplies the enrollment key to CI only as the protected `JOLPICA_ALPHA_KEY` environment secret.
5. Open **Facts → More options → Standings** for the current season. Look for **Jolpica snapshot** to confirm you
   are reading from the cache. Screens not served by the cache can still call Jolpica directly.

For build setup and enrollment administration, see the [private-alpha runbook](docs/deploy/jolpica-cache.md#4-build-and-download-the-encrypted-private-alpha).

---

## Part 1 — In plain English

### What it is

Think of it as a paper race programme that also has the timing screens: it knows the weekend's timetable, the result of
every world championship race since 1950, who has won where, and what a replayed session looked like lap by lap — speed,
position, gaps, tyre stints, pit stops.

Two things make it different from most F1 apps:

1. **It never invents a number.** If a fact is not in the published data, the screen says so instead of filling the gap.
   A lap that has no timing is a gap in the chart, not an estimate.
2. **It tells you when its data starts.** Poles exist from 1994, pit-stop times from 2011, live-style telemetry and
   weather from 2023. Where coverage starts late, the screen says the year — never "all time".

### What you can do

| Screen | What it gives you |
|---|---|
| **Weekend** | The current (or next) race weekend: every session with its real times, and where the weekend is right now |
| **Timing** | A replay of a recorded session as a timing tower, with conditions and race-control messages |
| **Pit wall** | The dense timing screen: gaps, intervals, tyres, sectors, live speed and gear, with the session's race-control strip |
| **Paddock** | The session's driver roster, and a dossier per driver with a freely licensed photo and cached season profile |
| **Track** | The circuit drawn from a car's real GPS loop, with the winner history of that venue |
| **Results** | The session's classification, with grid changes, overtake counts and tyre data |
| **Strategy** | Tyre stints as strips, so you can see who ran what and when |
| **Compare** | Two drivers' speed traces over the same window |
| **Archive** | Every race since 1950 with its winner, plus the record book: wins, poles, podiums, fastest laps, normalised points and Race Detail position changes |
| **Standings** | Drivers' and constructors' tables for any season, retirements by cause, and a Simulated What-if calculator |
| **Facts** | The champions wall, and behind it the driver, team and circuit pages |
| **News** | Headlines as links — the app never republishes an article |
| **Settings** | Live-timing hub opt-in (off by default) and Android session reminders opt-in |
| **Report a problem** | A bug report or enhancement request, prefilled into a GitHub issue |

The bundled Archive race list and wins work offline. Full race detail (classification, qualifying, pit stops,
lap chart, venue and weather) depends on the existing data sources. The app verifies the date with Jolpica before
opening detail for a bundled race.

### What it deliberately does not do

| Not there | Why |
|---|---|
| Live timing, onboard video, team radio | Behind paid tiers, or hosted on Formula 1's own servers under terms that do not permit third-party clients. The app is open source and cannot keep a secret, so a keyed feature is not implemented |
| Simulated or "demo" data | Anything not published is absent. There is no mock that could be mistaken for a real lap |
| Crash telemetry that is always on | A crash is written to a log on your own device. **Report a problem** opens a prefilled GitHub issue you submit yourself. If the build was compiled with a crash-reporting DSN, the exception is also sent to that project — with your account name already replaced by `%USERPROFILE%` — and a **Settings** toggle turns that off. A build with no DSN sends nothing at all |
| Betting odds, other racing series | Out of scope on purpose |
| Car specifications (engine, chassis, weight) | No public source carries them; several were checked and none survived |

---

## Part 2 — For developers

### Stack

.NET 11 · .NET MAUI (Android, iOS, Windows) · C# 14 · all UI in code, no XAML · SkiaSharp for the drawn surfaces ·
SQLite for caches · xUnit.

### Layout

```
src/F1App.Domain/      net11.0   records and pure rules — no IO, no framework
src/F1App.Telemetry/   net11.0   providers, clients, caches, rate limiting
src/F1App.Visuals/     net11.0   SkiaSharp drawing, no MAUI — testable offscreen
src/F1App.App/         MAUI      pages, view models, canvas wiring, DI, theming
tests/F1App.Telemetry.Tests      xUnit over Domain + Telemetry
tests/F1App.Visuals.Tests        xUnit over the drawings: golden PNGs, no device
tests/F1App.UITests.Windows      Appium smoke flows — opt-in, not in CI
benchmarks/F1App.Benchmarks      BenchmarkDotNet over Telemetry + Visuals
tools/*.cs                       live checks: file-based C# apps that read the real providers
docs/                            the reasoning, measured
```

Dependencies point inward: `App → Telemetry → Domain`, and Domain references nothing. Every network call, database read
and parse lives in Telemetry, so the data path is testable without a device.

### Refresh the offline Archive index

The bundled winner index is adapted from [F1DB](https://github.com/f1db/f1db) under
[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). To refresh it, review a stable F1DB release and update
[`tools/archive-seed/f1db-release.json`](tools/archive-seed/f1db-release.json) with its version, asset SHA-256 and
verified coverage. Run **Generate offline Archive seed** on that branch, review the candidate artifact, and replace
`src/F1App.Telemetry/Facts/Data/f1db-archive.json.gz` in the same change. The job never writes to the repository.
Local builds package the reviewed seed and its detail bundle and do not reach out to F1DB. The detail asset (`f1db-archive-detail.json.gz`) carries F1DB classification, qualifying and pit-stop rows for the same pinned races; review and replace both assets together. This refresh is separate from the Jolpica Worker.

### Architecture at a glance

```mermaid
flowchart LR
    P["Providers<br/>OpenF1 · Jolpica · F1 media<br/>Commons · RSS"] --> G["One RequestGate<br/>per provider"]
    G --> C["Provider clients"]
    C --> R["FetchResult&lt;T&gt;<br/>value | HttpFailure | RateLimited"]
    R --> S["State<br/>snapshot store · SQLite caches"]
    S --> VM["View models"]
    VM --> UI["Pages · SkiaSharp surfaces"]
    D[("Domain<br/>pure records + rules")] -.-> VM
```

The full diagram — every client, cache, table and schema — is in [`docs/architecture.md`](docs/architecture.md#diagram).

### Quick start

```bash
# the data layer, the drawings and their tests need nothing but the SDK — no emulator, no device
dotnet test tests/F1App.Telemetry.Tests
dotnet test tests/F1App.Visuals.Tests

# the app: pick a target
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android
```

MAUI needs its workload (`dotnet workload install maui-android` / `maui-windows` / `maui-ios`) and, for Android, a JDK 17
and the Android SDK. Central package management is on: versions live in `Directory.Packages.props`, and no csproj carries
a `Version` attribute.

### Tests, and what each layer proves

| Suite | Runs where | Proves |
| --- | --- | --- |
| `tests/F1App.Telemetry.Tests` | 1 s, any machine | parsing, mapping, caches, failure unions — what the screens *say* |
| `tests/F1App.Visuals.Tests` | ~130 ms, any machine | all three drawn surfaces — lap chart, track map, compare plot: offscreen `SKSurface`, committed golden PNGs, **geometry only** so a font difference on another OS is not a false failure |
| `benchmarks/F1App.Benchmarks` | CI job, artifacts only | latency and allocation of the hot paths. Never a gate: runner neighbours move a mean more than any regression |
| `tests/F1App.UITests.Windows` | opt-in, needs Appium 4 + WinCore and a live desktop | that a tap reaches a page and the accessibility tree exposes it. Three flows, verified locally |
| `tests/F1App.UITests.Android` | opt-in, needs Appium 4 + uiautomator2 and an emulator | the phone flows, including the report form. Three flows, verified locally |

`docs/research/2026-11-28-testing.md` explains why that split, what it costs, and what was rejected.

### Checks you can run against the real providers

`tools/*.cs` are file-based C# apps, one per question, each of which prints the numbers it measured and fails loudly on a
mismatch:

```bash
dotnet run tools/lapchart-check.cs      # a full race's lap chart: 12 pages, 1 129 rows
dotnet run tools/standings-check.cs     # 2024 title: Verstappen 437, McLaren 666
dotnet run tools/lineage-check.cs       # the team-name table against the provider's own seasons
dotnet run tools/flags-weather-check.cs # which flags resolve, and one race's weather
```

They are not part of the test suite: they need the network. CI compiles them so they cannot rot.

### CI and releases

| Workflow | Trigger | What it does |
|---|---|---|
| `ci.yml` | every **pull request** into `master` | build, the full test suite, `dotnet format --verify-no-changes`, and compile every live check. Publishes nothing |
| `release-alpha.yml` | every **push to `master`**, a `v*` tag, or manually | the same tests, then Android APK (signed with the repository keystore), Windows zip (no MSIX), optional iOS simulator build — published as a **prerelease**. A red test publishes nothing |

Every PR to `master` bumps the base version. Workflows derive the published version from it and never hand-edit
the suffix: `0.4.10-alpha.<run number>`. Details and the known gaps in
[`docs/deploy/ci.md`](docs/deploy/ci.md).

### The rules that shape the code

| Rule | Where it comes from |
|---|---|
| Only public, keyless, anonymous sources | [ADR-001](docs/adr.md) |
| Nothing on screen is generated | [ADR-002](docs/adr.md) |
| A long read is a deliberate, cached action | [ADR-020](docs/adr.md) |
| An unreadable fact is absent, never zero | [ADR-021](docs/adr.md) |
| Team lineages are maintained data | [ADR-022](docs/adr.md) |
| Flags come from a probed table | [ADR-023](docs/adr.md) |
| Weather states its era before asking | [ADR-024](docs/adr.md) |
| Alpha releases are prereleases with derived versions | [ADR-025](docs/adr.md) |
| The trace stays local, and a report is a button the user presses | [ADR-027](docs/adr.md) |
| Sentry, opt-in per build by DSN, path-scrubbed, with a visible toggle | [ADR-028](docs/adr.md) |
| Drawing lives in a `net11.0` library, so every surface is testable offscreen | [ADR-029](docs/adr.md) |

All 29 decisions, each with its evidence and its cost, are in [`docs/adr.md`](docs/adr.md).

---

## Data sources

| Source | Used for | Auth | Published limit | Coverage |
|---|---|---|---|---|
| [OpenF1](https://openf1.org) | sessions, GPS location, car telemetry, laps, intervals, positions, stints, pit stops, weather, race control | none — **a key is required only while a session is live** | 3 req/s, 30 req/min | 2023 onwards |
| [Jolpica](https://api.jolpi.ca) (Ergast successor) | calendar, results, qualifying, pit stops, lap times, standings, status, champions | none | 500/hour, burst 4/s | 1950 onwards (qualifying 1994+, pit-stop times 2011+) |
| [OpenStreetMap tiles](https://tile.openstreetmap.org) | venue map basemap only; exact coordinates come from Jolpica | none | best-effort Tile Usage Policy: identifying User-Agent, visible attribution, ≥7-day cache, no bulk/offline use | worldwide; measured 200 PNG (6,788 bytes) on 2026-12-25 |
| Formula 1 media | driver portraits, cars, logos, circuit cards, country flags | none | hotlinked, credited, never stored | current assets only |
| Wikimedia Commons | CC-licensed photos, with author and licence on screen | none | per the licence | wherever a licensed image exists |
| 9 news feeds | headlines as links only, never article bodies | none | per publisher | current |

Rate limits are enforced locally, one `RequestGate` per provider, because a free-tier budget belongs to an IP, not an
app.

## What the numbers mean

Every count on screen carries the span it actually covers. The ones that surprise people:

| Fact | Starts |
|---|---|
| Poles | **1994** (Jolpica publishes no qualifying before that) |
| Pit-stop times | **2011** (before it, the archive has no pit stops at all) |
| Weather, telemetry replays, race control | **2023** (OpenF1) |
| Podiums and fastest laps | the first **synced** season — grows as seasons are opened |

## Documentation

| File | What it answers |
|---|---|
| [`docs/architecture.md`](docs/architecture.md) | layers, data flow, the full diagram, state, theming, build |
| [`docs/adr.md`](docs/adr.md) | 25 numbered decisions, each with evidence and consequences |
| [`docs/plan.md`](docs/plan.md) | what is built, what is priced but not built, and the measurements behind both |
| [`docs/research/`](docs/research/) | one file per measured provider question — endpoint audits, identity sources |
| [`docs/deploy/services.md`](docs/deploy/services.md) | every service, what each needs, how to provision Sentry, and the verification steps |
| [`docs/deploy/secrets.md`](docs/deploy/secrets.md) | every credential the project can involve: one optional GitHub secret, the Cloudflare Worker's two, and why there are no API keys |
| [`docs/deploy/ui-tests.md`](docs/deploy/ui-tests.md) | the Appium prerequisites, the three flows, and why the lane is opt-in |
| [`docs/research/2026-11-28-testing.md`](docs/research/2026-11-28-testing.md) | the testing strategy: UI and performance options, costs, and what was chosen |
| [`docs/agents/`](docs/agents/) | where issues live, the triage vocabulary, how agents should read the domain docs |
| [`AGENTS.md`](AGENTS.md) | the project's rules, for humans and agents alike |

## Credits and licences

Formula 1 data via **OpenF1** and **Jolpica-F1**. Portraits, track icons, circuit cards, team assets and country flags are
Formula 1's own artwork, hotlinked and credited on screen — never copied, cropped or redistributed. Wikimedia Commons
photographs keep their author and licence visible wherever they appear. This is an unofficial, personal project with no
affiliation to Formula 1, the FIA or any team.
