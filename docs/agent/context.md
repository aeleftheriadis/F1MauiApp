# F1 Maui App — agent context

Entry point. Offline-first F1 companion, pure C# MAUI UI, open APIs only (OpenF1, Jolpica, Wikimedia Commons, RSS).
Data-source rules and per-source limits live in `AGENTS.md` (project root); architecture in `docs/architecture.md`,
decisions in `docs/adr.md`, the value-ordered work list in `docs/plan.md` (that file is the execution ledger:
items are marked done as they land).

- Recovered the unfinished `agy` session on 2026-12-06. The [§T.1 plan](../superpowers/plans/2026-12-06-fetch-result-nothing-published.md)
  is implemented; the only open acceptance item is the iOS compile. See [tasks](tasks.md) and [handoff evidence](findings.md#2026-12-06--agy-handoff).
- [Navigation review](../research/2026-12-06-navigation-ux-review.md) and [approved §T.8 plan](../superpowers/plans/2026-12-06-weekend-season-navigation.md).
  [Baseline reconciliation](findings.md#2026-12-12--t8-baseline-reconciliation) identifies the replay state work still needed
  before the Weekend/Season handoff. Real replay markers passed via standalone Results on both targets; native return
  from a contextual visit is still open. No repo adoption of Spec Kit.
- [Jolpica alpha cache](../superpowers/plans/2026-12-06-jolpica-alpha-cache.md): approved Worker and opt-in app path
  are in this worktree. [Parallel verification](findings.md#2026-12-06--parallel-jolpica-follow-up) added a local outage
  rehearsal. The [Durable Object gate](findings.md#2026-12-06--refresh-gate-implemented-locally) is now locally verified;
  [Hourly cron is registered](findings.md#2026-12-13--hourly-jolpica-cron-enabled), but the first scheduled fill and
  hosted recovery remain unverified. The alpha origin remains unset. The owner requires
  [proof of app identity for both Workers](findings.md#2026-12-13--app-identity-is-required), not a client API key.
  [Private HTTPS enrollment rehearsal](findings.md#2026-12-13--private-alpha-https-enrollment-rehearsal): Windows and
  Android Standings loaded with an accepted key; fallback was attempted but direct Jolpica returned 403. Staging is
  disabled. The canonical Worker now serves the protected version at 100%; live anonymous and wrong-key requests
  returned 401. The owner's key passed the gate and reached a cache miss. Verify the first scheduled fill and
  authorized 200 before removing the rehearsal Worker. See the [operator runbook](../deploy/jolpica-cache.md#private-alpha-access).

- [Worker CI PR #23](https://github.com/aeleftheriadis/F1MauiApp/pull/23) merged to `master`; its first hosted
  deployment requires separate approval. The [encrypted private-alpha plan](../superpowers/plans/2026-12-13-encrypted-private-alpha-ci.md)
  is on `feature/jolpica-worker-observability`. Its GitHub Actions build is gated on a fresh production calendar:
  the 17:33 UTC probe on 2026-12-13 accepted the key, but calendar and standings both returned 404 cache miss.
  See the [CI enrollment runbook](../deploy/jolpica-cache.md#4-build-and-download-the-encrypted-private-alpha).
- 2026-12-12: [full Windows/Android Ailoha review](../research/2026-12-12-windows-android-ailoha-review.md) found
  a duplicate-route crash on Android text-size change, stale Timing rows and mixed palettes. The
  [regression recheck](findings.md#2026-12-12--ailoha-regression-recheck) verified the fixes and real moving
  replay markers on Windows and Android Debug. The [Android timing-table follow-up](findings.md#2026-12-12--android-timing-table-text)
  verified the scaled-text fix at 1.0× and 1.3×. The [Track caption follow-up](findings.md#2026-12-12--track-replay-and-atlas-caption)
  verified replay and atlas labels on both platforms. The [shutdown probe](findings.md#2026-12-12--replay-shutdown)
  covers disposal with an in-flight replay and a queued switch. [Results selection acceptance](findings.md#2026-12-12--results-selection-acceptance)
  verified cold and changed selections. [Results Reload recovery](findings.md#2026-12-12--results-reload-recovery)
  then verified recovery from a cached empty timetable on both platforms. [Native TalkBack](findings.md#2026-12-12--native-talkback-acceptance)
  verified one spoken reason per new Timing failure and none on unchanged reopen. Android Release passed after
  an SDK-managed Crossgen2 restore; the iOS compile remains open. The
  [dependency refresh baseline](../research/2026-12-12-dependency-refresh.md) tracks the applied Jolpica bump and
  pending Blacktop/NuGet batches.
- Build gate: `dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0` → 0 warnings/0 errors.
- Smoke: run the built exe, then read the app log walk (`walk -> ... complete`).
- `docs/design/pitwall-prototype-4.html` — visual reference (5 tabs: Season, Pit wall, Paddock, Archive, Media).

## Ailoha (dev-only UI agent)

`ailoha` inspects the running app from a terminal: screenshots, taps, logs, network, device info.

- CLI at `~/.ailoha/bin/ailoha` (0.2.4); skills in `.claude/skills/ailoha-*`.
- App side: `Ailoha.Agent.Maui` 0.2.4 (version in `Directory.Packages.props`), referenced **only when
  `Configuration == Debug`** and registered with `builder.AddMauiDevFlowAgent(...)` inside `#if DEBUG` in
  `MauiProgram.cs`, placed **after** `UseMauiApp`. Verified 2026-11-28: Debug output carries
  `Ailoha.Agent.Core.dll` / `Ailoha.Agent.Maui.dll` / `Ailoha.Logging.dll` and the agent answers on 11233;
  Release output carries none of them and the running release process opens no agent port.
- Controls carry `AutomationId`s (`PitWallSection0..3`, `SeasonYearPicker`) because text is localisable and ids
  are not — and because this agent reports an id-bearing control's `text` as its id, so text queries no longer
  match it.
- Known CLI defect: `ui tree` / `ui query` return `[]` for this app; the agent's HTTP API works
  (`curl "http://127.0.0.1:11233/api/v1/ui/tree?depth=16"`).

## Android toolchain (this machine)

- Real SDK: `C:\Program Files (x86)\Android\android-sdk` — build-tools 36/37, platforms android-36/37.0/37.1,
  emulator, and the android-36 `google_apis_playstore/x86_64` system image the AVD `pixel_7_-_api_36_0` needs.
- `ANDROID_HOME` and `ANDROID_SDK_ROOT` are set at **User** scope to that path (fixed 2026-11-28). Before that they
  inherited `%LOCALAPPDATA%\Android\Sdk`, which holds only `platform-tools` — the cause of `XA5205: cannot find
  aapt2` and of the emulator failing with `Cannot find AVD system path`.
- Install by hand: build with `-p:EmbedAssembliesIntoApk=true`. A Debug APK otherwise uses fast deployment and
  aborts at runtime with `Failed to load System.Private.CoreLib.dll`.
- **JDK 25 LTS** (Microsoft Build of OpenJDK 25.0.5.1) installed 2026-11-28 at
  `C:\Users\eleft\jdk\jdk-25.0.5.1+2` (zip build; the MSI needs an admin prompt). `JAVA_HOME` (User) points at it
  and `%JAVA_HOME%\bin` is prepended to the User PATH.
- The Android build does **not** read `JAVA_HOME`: it picks `C:\Program Files\Android\openjdk\jdk-21.0.8`, a JDK
  bundled with Android Studio. Forcing ours works — `-p:JavaSdkDirectory=<jdk-25 path>` builds with 0 errors — so
  the toolchain accepts either.
- Plain `java` on a command line is **still 1.8**: Oracle's `java8path` / `javapath` shims live in the *Machine*
  PATH, and Windows composes Machine before User, so a User-scope entry can never win. Changing that needs an
  admin edit of the machine PATH and could affect software that expects `java` to be 8 — not done.
- The empty `%LOCALAPPDATA%\Android\Sdk` was deleted on request 2026-11-28; nothing pointed at it any more.

## Where the work stands, 2026-11-29 (evening)

* **Data coverage** — every usable endpoint of the three providers is either used or closed with a reason
  (`docs/research/2026-11-29-endpoint-closure.md`). `championship_teams` earns no screen; `team_radio` stays blocked.
* **Record book** — podiums and fastest laps ship, computed from classifications; coverage is now stated and fillable
  (§J).
* **Phone pass** — six screens reviewed in `docs/deploy/ui-tests.md` with fixes; eight more captured and awaiting review.
* **Android lane** — `tests/F1App.UITests.Android` passes; the Fast Deployment traps it exposed are in
  `docs/deploy/ui-tests.md`.
* **Deployment checkpoint (2026-12-06):** the owner reports setting up the personal Worker and Sentry DSN. Hosted
  gateway and crash-ingestion checks remain open; see [services](../deploy/services.md) and [tasks](tasks.md).

