# Findings

Evidence, measurements and dead ends. Newest last.

## 2026-11-21
- `SessionRunner` hardcoded Bahrain-2024 fallback removed (plan D): build 0w/0e; replay now reports
  "no finished session available to replay" when nothing resolves. Full smoke run still pending (previous
  run was aborted mid-command by the user).
- Prototype v4 copied to `docs/design/pitwall-prototype-4.html` as visual reference; 5 main tabs.
- **2026-11-21 Archive vault, measured:** `api.jolpi.ca/ergast/f1/{season}/results/1.json` answers one
  season's races+winners in a single request (verified 1950, 2023, 2026; ~22 KB per season). First live sync
  wrote 989 races (1950-2020) before the smoke-walk timeout killed the process; the second run resumed at
  2021 only and finished at 1,147 races / 76 seasons - the per-season resume path works against the real
  API, not just in tests. All-time wins from the table match the published record (Hamilton 106,
  Schumacher 91, Ferrari 246). The Indy 500 1950-60 was initially kept as-is; the user asked for it removed, so it is now
  filtered at parse time and a v3 migration purges it from synced devices (verified on the device DB: 11
  removed, 8 US GPs at the same circuit kept, 0 duplicates, 1 158 races / 77 seasons).
- 2026-11-21 plan item 1 (historical session picker): tapping a Season round card switches the replay to
  that round's race via the same `SwitchToAsync` path as Results; walk clean.
- 2026-11-21 SessionRunner fallback (plan D) fully verified this time: build 0w/0e, 100/100 tests,
  format clean, iOS 0 errors, 13-destination walk clean (the process stays alive by design after the walk;
  earlier "run=0" was the exception path, not the intended exit).
- 2026-11-21 native navigation (plan A step 1): `Routing.RegisterRoute(route, type)` constructs pages with
  `Activator`, which needs a parameterless constructor - every page takes its view model from DI, so the route
  factory must resolve from the container. Pushing uses the plain route name: `GoToAsync("more/weekend")`
  throws "Relative routing to shell elements is currently not supported". Verified with `F1APP_PHONE=1`:
  desktop walk 13/13, phone walk 23/23, both 0 PAGE/CRASH.
- 2026-11-22 layout defect found by the walk: Season and Results kept their `Picker` in a field and added it
  to content rebuilt on `Themes.Changed`, so MAUI warned "Picker is already a child of VerticalStackLayout".
  Fixed by detaching from the old parent first (`(_picker.Parent as Layout)?.Remove(_picker)`). The phone walk
  now reports 0 such warnings - the desktop walk never rebuilds, which is why this stayed hidden.
- 2026-11-22 dead feed, measured: `https://www.reddit.com/r/formula1/.rss` -> 404; `/r/formula1.rss` -> 429;
  `old.reddit.com/r/formula1/.rss` -> 302. Removed from `NewsFeedReader.All` (10 -> 9 feeds) and from the source
  table in `AGENTS.md`. Smoke run afterwards: 0 "feed could not be read" warnings on either shell.
- 2026-11-22 **the Paddock page showed the literal text "paddock"**: the constructor assigned
  `Content = new Label { Text = "paddock" }` and only a theme change rebuilt it into the real dossier. The smoke
  walk cannot catch this - it detects exceptions, not what a page displays - so this survived several walks.
  Its portrait `Image` and no-photo `Label` had the same re-parenting defect as the pickers (fixed by detaching).
  Lesson for the walk: construction with no exception is not "the screen works"; that is what a device check is for.
- 2026-11-22 Jolpica paging, measured: `limit` is clamped to 100 (`limit=500`, `limit=1000` both answered 100),
  so a 24-race season is 5 requests (479 rows for 2024). `/{season}/results/1.json` answers all races with only
  the P1 result (the archive's cheap shape), which cannot support teammate duels.
- 2026-11-22 two defects the duel tests caught before shipping: integer division turned every fractional average
  position delta into 0 (`-1/2 == 0`), and the duel lookup keyed on a driver id that no OpenF1 three-letter code
  matches (`max_verstappen` does not start with `VER`) - the record now carries the code both sources agree on.
- 2026-11-22 live duel sanity check (2026, 20 rounds): VER 16-4 HAD (+1.7 places, 15-5 grid), NOR 12-8 PIA,
  HAM/LEC 10-10 with deltas of exactly opposite sign - symmetric in both directions, as it must be.
- 2026-11-22 "on this day" needs no new source: the vault already holds every race date since 1950, so the
  lookup is a filter over cached rows. Deliberately excludes the current season (a race run earlier today is
  not an anniversary) and returns empty rather than inventing one.
- 2026-11-22 flyout icons: three defects, all visible only on screen. (1) `ic_results.svg` is a trophy and was
  used by the Championship group, Results and Archive at once - the flyout showed the same cup twice. Fixed by
  giving the trophy its own file (`ic_championship.svg`), drawing `ic_results` as a result sheet and `ic_archive`
  as a box. (2) `ic_paddock.png` was referenced but no SVG existed, so the Paddock slot was empty. (3) Nested
  `Tab` elements carried no icon at all - the flyout draws the group, the tab strip draws the tab, and an unset
  icon is a blank slot, not a fallback; the icons are now set on both. Stroke weight raised 1.6 -> 2 because a
  24 px icon drawn at 16 px loses a 1.6 px stroke.
- 2026-11-22 OpenF1 endpoint probes (meeting 1300, race session 11420, keyless): `weather` 148 rows,
  `race_control` 110, `session_result` 22 (carries **points**), `overtakes` 361, `championship_drivers` 25,
  `championship_teams` 11, `team_radio` 21. Two surprises worth remembering: `starting_grid` is keyed by the
  **qualifying** session (11416 answered 20 rows, race key 11420 answered `{"detail":"No results found."}` - an
  empty list, not an error, so a caller that assumes "no grid" would be silently wrong), and asking for a
  session key that has not happened yet returns the same empty-detail object as a successful empty query.
  Full inventory and priorities: `docs/plan.md` -> "OpenF1 endpoint inventory".
- 2026-11-22 **correction, my own error**: I first reported that OpenF1's `championship_drivers` disagreed with
  Jolpica (11 of 22 drivers differing). That was a wrong comparison, not a data conflict. `points_start` is the
  championship before the race and `points_current` includes it, while Jolpica's snapshot has not yet counted
  that race. Comparing `position_start`/`points_start` with Jolpica: **0 mismatches across 22 drivers**, and 10 of
  11 constructors matched ("Racing Bulls" needs a name map). The OpenF1 delta is therefore usable as a real
  in-race swing. Lesson: when two sources "disagree", check whether the fields describe the same instant before
  concluding the sources conflict.
- 2026-11-22 `weather` implemented: one request per session, latest sample only. The formatter (`TrackConditions
  .Describe`) is unit-tested for full, partial and empty field sets so an unpublishable field is left out rather
  than shown as 0; the JSON parse is tested against the provider's documented payload shape.
- 2026-11-22 `session_result` implemented on Results as an **added** OFFICIAL column (points, DNF/DNS/DSQ),
  joined by driver number, rather than replacing the derived table - replacing it would drop sectors, tyre age
  and pit counts that the lap data supplies. An empty array (published-nothing) is a normal answer, tested.
- 2026-11-22 `race_control` implemented on the Pit wall: the four newest messages, verbatim, trimmed at 48 chars.
  Known limitation recorded rather than hidden: with no category filter a busy session can fill all four slots
  with car events, so a yellow flag can scroll out of the strip; sorting flags/safety cars first is the fix.
- 2026-11-22 `starting_grid` implemented: Results resolves the qualifying slot from the same `WeekendSchedule`
  before asking, because the race key answers an empty list (measured). Delta appears only when grid and finish
  are both known, so an unclassified car shows no invented "-0".
- 2026-11-22 responsive layout (ADR-017): `Responsive.Panes` applied to Paddock, Track, Season, Archive. Two
  defects caught by the walk while building it - adding a pane whose parent was the RefreshView ("Grid is already
  a child of RefreshView"), and adding the list grid rather than the RefreshView that owns it. Both verified
  fixed: wide 13/13, phone 23/23, stress (36 theme-switched navigations) 0 exceptions.
- 2026-11-22 `overtakes` implemented on Results ("4 made, 2 lost" appended to OFFICIAL). Deliberately not called
  "on-track passes": the provider's own docs say the list mixes pit-stop/penalty position changes and may be
  incomplete, so the wording follows the data rather than the ideal.
- 2026-11-22 championship swing implemented in the Paddock dossier ("title P3 · 410 pts · +18 this race ·
  2 places gained"). Built on the beta endpoint that had been verified to reconcile with Jolpica. My own test
  expectation was wrong first (I asserted a 5th-to-3rd move as three places); the code was right and the test was
  corrected - the second time this session that an assertion, not the implementation, was the defect.
- 2026-11-22 width-driven arrangement: `WidthSwitch` fires only when the width crosses 900 pt, so a resize storm
  does not rebuild content repeatedly (a rebuild is a full page construction). The stress harness now resizes the
  window 700 -> 1500 pt and walks Season and Paddock after each: 0 exceptions, 0 COMException.
- 2026-11-22 race detail (ADR-018): three Jolpica requests per race on demand, cached as raw payloads. Live probe
  2026 round 20: results 22, qualifying 22, pit stops 30. Qualifying exists from 1994 and pit stops from 2012, so
  an empty section is "not published" - tested with a 1970 race whose optional endpoints 404.
- 2026-11-22 **screenshots**: `F1APP_SHOTS=1` captures a PNG of each screen during the walk. Desktop defects it
  found, all fixed and re-verified by a second screenshot: (1) `WidthSwitch` took the first observed width as its
  baseline, so the wide layout was never applied and the Season hero sat under the list on a 1400 pt window;
  (2) a forced `HeightRequest` on the theme Picker clipped "Dark" to half its height on WinUI; (3) dates used
  `CurrentCulture` in some places and invariant in others, giving "Kup 08 Map" beside "Sun 29 Nov"; (4) the hero
  card stretched down an empty column; (5) Paddock opened with `—` as the dossier while the duel lines already
  described a driver; (6) the provider headshot (93 px) was `AspectFill`-cropped to a chin; (7) race control
  showed four identical `CLEAR IN TRACK SECTOR` lines - `CLEAR` is itself a flag value, so "has a flag" ranked it
  first; (8) the archive decade picker collapsed to its text width.
- Lesson: "constructs and walks" hid all eight. A screenshot is cheap and found what no assertion did.
- 2026-11-22 **crash on the pit-wall NEWS tab** (`0xc000027b` in `CoreMessagingXP.dll`, identical fault offset
  in three user crashes and one reproduction). Root cause: **filling a CollectionView that is not on screen**.
  `RebuildNews()` populated both the News and the Media lists on every refresh; pressing NEWS refreshes the feeds,
  the hidden Media view received its two items, and XAML died inside its input machinery. Bisected in the harness:
  - real mouse click at the tab's screen position (`F1APP_CLICK=1`) reproduces in ~5 s; calling `ShowSection`
    directly does **not** - the crash only exists on the pointer path
  - `ShowSection` split: visibility only, colours only, both = fine; adding `EnsureSectionLoaded` = crash
  - refresh with news only (40 items) = fine; refresh with media only (2 items) = crash
  Fix: `RebuildNews()` fills only the list belonging to the visible section; switching tabs already refills the
  one it reveals. Verified by real clicks on NEWS → TIMING → MEDIA → NEWS: walk completes, 0 Application Error
  events, twice in a row, and a screenshot of the populated NEWS tab.
- Lesson: a synthetic handler call is not a click. Two days of "the walk visits every screen" hid an input-path
  crash that a real pointer event produced immediately.
- Found while bisecting, not fixed: `Themes.Changed` (a static event) and `NewsViewModel.PropertyChanged`
  (a singleton view model) are subscribed by every page constructor and never unsubscribed, so closed pages stay
  reachable and rebuild their content. Recorded as an open item in tasks.md.
- 2026-11-22 **Jolpica rate limit, verified**: the published figures are burst **4 requests/second** and
  sustained **500 requests/hour** (unauthenticated), from `jolpica/jolpica-f1/docs/rate_limits.md`. The app had
  been pacing Jolpica at **120/min (~7 200/hour) in one bucket plus a second 120/min bucket for the champions
  wall**, i.e. roughly fifteen times the published budget - and two buckets defeat the point of a gate, since
  the limit is counted per IP. Now one gate: `ProviderLimits.JolpicaPerMinute = 8` (480/hour) with burst 4,
  injected into every Jolpica client. `ProviderLimitsTests` asserts the arithmetic so the figure cannot drift
  back. Consequence, stated plainly: a first full vault sync (77 seasons) now takes about ten minutes instead
  of one, which is why the Archive reports "syncing archive: N/77 seasons" and the sync resumes where it stops.
- 2026-11-22 **F1 media CDN, measured** (all keyless): driver cutouts at
  `.../common/f1/2026/<team>/<drvid>/2026<team><drvid>right.webp` — 24/24 answered 200 at `w_720` (124 KB);
  team cars `2026<team>carright.webp` — 11/11 200, 20–41 KB, and `w_2000` also 200; team logos
  `2026<team>logowhite.webp` 746 B; circuit cards `fom-website/static-assets/2026/races/card/<slug>.webp` —
  22 of 23 200, **`united-arab-emirates` is 404** (the official calendar page publishes no card for that
  round either). Paths are constructed, not published as a contract: OpenF1's `headshot_url` is a different,
  older scheme (`content/dam/fom-website/drivers/...transform/1col/image.png`, the 93 px crop), so the good
  cutouts exist only in a table of verified ids, with fallbacks.
- 2026-11-28 **Ailoha set up** (CLI 0.2.4, package `Ailoha.Agent.Maui` 0.2.4 via CPM, registered `#if DEBUG`
  after `UseMauiApp`). Working end to end: `agent list`, `diagnose`, `device app`, `ui screenshot`,
  `ui tap <AutomationId>`, `logs`. Proven rather than assumed — `ui tap PitWallSection2` switched the pit wall to
  NEWS and the screenshot showed it.
  **Broken in the CLI, not the app:** `ui tree` and `ui query` both return `[]`, while the agent's own HTTP API
  answers with the full tree (`curl "http://127.0.0.1:11233/api/v1/ui/tree?depth=16"` → Window → AppShell →
  FlyoutItems → PitWallPage → Grids/Labels/Buttons). Passing `--agent-port` explicitly changes nothing, so the
  CLI is the failing layer. Workaround: read the tree over HTTP, address elements by AutomationId.
  **Side effect worth knowing:** this agent serialises a control's `AutomationId` into the tree's `text` field,
  so adding ids to the pit-wall section buttons made `ui query --text "TIMING"` stop matching them. Ids are the
  better handle; text queries simply will not match an element that has one.
- 2026-11-28 **Ailoha, debug-only verified both ways.** Debug: the three Ailoha assemblies are in the output,
  `agent wait` returns the agent on port 11233, `device app` names the app, `ui tap PitWallSection0` and a
  screenshot confirm it drives the app. Release: no Ailoha assembly in the output, the running process opens no
  port, and its stdout never mentions Ailoha. The package reference is conditioned on `Configuration == Debug`
  as well as the registration, so a release build cannot ship the agent even by accident.
  Note for whoever tests this next: `agent list` keeps stale entries after an app exits (it reported 2 agents
  with none running), so it is not evidence either way — the output folder and the process's own listening
  socket are.
- 2026-11-28 **the meeting name was missing from the app, not just from `SessionRequest`.** `WeekendSchedule`
  already had a `MeetingName` field, but the weekend loader filled it with `"LOSAIL 2026"` — a circuit and a year,
  not a race. OpenF1's *sessions* payload carries `meeting_key` but no name; the *meetings* payload carries
  `meeting_name` ("Qatar Grand Prix") and was already cached, so the loader now joins it by key. Consequence:
  the pit wall can show its circuit card, and the catalogue can be keyed on real race names. Names still differ
  per publisher — Jolpica says "Brazilian Grand Prix", OpenF1 says "São Paulo Grand Prix" — so the media catalogue
  accepts both and a test pins that they resolve to the same verified card.
- 2026-11-28 **"phone shell in a desktop window" was not a phone pass.** `F1APP_PHONE=1` switched the shell but
  left the window at ~1400 pt, so the screenshots showed the phone *arrangement* at desktop width and answered
  nothing; the harness even skipped its resize loop in phone mode. With the window at 390x844: Paddock's portrait
  ate a third of the screen, and the Results classification clipped four columns (S1/S2/S3 above all, plus GAP,
  TYRE, PIT and OFFICIAL off-screen) with no way to reach them. Both fixed and re-shot. The WinUI tab bar shows
  two of five tabs plus an overflow at that width — noted, not patched, because Android draws its own bar and is
  the shipping target.
- 2026-11-28 **Ailoha on Android, checked for real** (emulator `pixel_7_-_api_36_0`, API 36 x86_64). Four things
  had to be fixed to get there, and the last two are defects in this project rather than the environment:
  1. `ANDROID_HOME` points at `%LOCALAPPDATA%\Android\Sdk`, which holds **only platform-tools**. The real SDK
     lives at `C:\Program Files (x86)\Android\android-sdk` (build-tools 36/37, platforms 36/37, emulator,
     android-36 system image). Every tool inherits the wrong root, so pass `-p:AndroidSdkDirectory=...` and set
     `ANDROID_SDK_ROOT` for the emulator. This is why the earlier Android build failed with `XA5205 aapt2`.
  2. **My own bug:** the `F1APP_CLICK` real-pointer harness used `Microsoft.UI.Xaml` and `WinRT.Interop`
     unguarded, so the Android TFM did not compile at all (5 errors, all in `AppShell.cs`). Now `#if WINDOWS`.
  3. **Debug APKs use fast deployment**: `adb install` of a Debug APK ships a runtime with no
     `System.Private.CoreLib.dll`, and the app aborts at `host.cc:452` during runtime init with
     `CLR error: Failed to load System.Private.CoreLib.dll`. Build with `-p:EmbedAssembliesIntoApk=true` when
     installing by hand.
  4. **Android chrome was .NET purple** (`#512BD4` from the template's `colors.xml`), which Windows never showed
     because the Shell paints its own bar there. Now the app palette; verified by screenshot.
  Result: `[Ailoha.Agent] HTTP server started on port 9233` in logcat, `adb forward tcp:9233 tcp:9233`, and then
  `ailoha android device app` / `ui screenshot` work against the emulator. The Android tab bar draws **all five
  destinations with icons**, unlike WinUI at 390 pt which collapses to two plus an overflow.

- 2026-11-28 **official live-timing hub, probed between sessions.** `OfficialLiveTimingClient.ObserveAsync` ran for
  20 s at ~09:50 UTC (Qatar weekend, between Practice 2 and Practice 3): negotiate answered, the WebSocket
  connected, the subscribe was accepted, and exactly **one** frame arrived — `{"type":6}`, SignalR's keepalive.
  Nothing else, which is what the type's remarks already claimed but had never been measured with a capture file.
  An 8 s probe caught zero frames (the keepalive is every 15–30 s), so a short probe outside a session proves only
  that the connection works. `tools/live-probe/probe.cs` reproduces this without the UI.

- 2026-11-28 **Archive scroll measured, and the first measurement was worthless.** On the emulator with
  `-gpu swiftshader_indirect` (software) a 20-swipe scroll measured **72.5% janky, p50 65 ms** for the 740-row
  Archive — and **72.88%, p50 81 ms** for the 23-row Season screen. Identical, which means the instrument was the
  bottleneck and the comparison proved nothing. Re-run with `-gpu host` (Intel UHD 630):

  | screen | frames | janky | p50 | p90 |
  | --- | --- | --- | --- | --- |
  | Season, 23 rows | 336 | 9.52% | 31 ms | 46 ms |
  | Archive, 740+ rows | 299 | 24.08% | 34 ms | 57 ms |

  So the long list does cost about 2.5x the jank of a short one, on this hardware. Two honest limits: it is still
  an emulator with an integrated GPU, so a flagship phone will be better and a cheap one worse; and the baseline
  itself (9.5% on 23 rows) is not excellent, so the row template may be worth a look before blaming row count.
  Incremental loading is therefore **not** proven necessary — the numbers say "measurable", not "unusable".
- Lesson worth keeping: an A/B where both sides are equally bad is not evidence. Measure a control before
  concluding a screen is slow.

- 2026-11-28 **Archive row template: fixed height tested, floor not explained.** Each Archive row is seven labels
  inside six nested containers, and its height was a `MinimumHeightRequest`, so every row was measured. Setting a
  fixed 64 pt height (same 20-swipe run, hardware GPU) moved janky from 24.08% to **23.23%** and p90 from 57 ms to
  **48 ms**, p50 34 -> 32 ms. So the change is worth keeping for the tail and does **not** explain the ~9.5%
  baseline a 23-row screen also shows. The remaining suspect is element count per row; testing that means
  redesigning the row, which is a layout change rather than a knob, so it is left as a decision.

- 2026-11-28 **the capture tool now answers the parser question, and proved it can say yes.** `probe.cs` reads
  the capture and reports what `TimingDataParser` makes of it, with three distinct verdicts: real TimingData
  arrived, the hub was silent, or the file is not one JSON object per line. All three were exercised:
  a keepalive-only capture from the hub -> "sent no TimingData"; the unit-test fixture written pretty-printed ->
  "not one JSON object per line" (11 lines, none valid); the same fixture compacted to one line -> "real
  TimingData arrived, 3 standings across 3 drivers", matching what the unit test asserts.
  The middle case is the one worth keeping: without it, a pretty-printed capture would have read exactly like a
  silent hub at 14:30, and the wrong conclusion would have been recorded as fact.

- 2026-11-28 **Commons search cannot identify a circuit, only rank files that mention its name.**
  Plan 4's aerial photograph was already built (Track screen, cached per circuit) but never measured; measuring it
  changed the answer. All numbers below are real requests, one per circuit of the 2026 calendar from
  `api.openf1.org/v1/meetings`.
  - **The shipped query took the first result, and the first result is often a drawing.** "Montréal circuit
    aerial" returns `F1 1978 circuit ile notre dame.png` first and
    `Circuit Gilles-Villeneuve, May 29, 2018 SkySat.jpg` second. Jeddah and Miami Gardens return nothing at all.
  - **Filtering to aerial-titled files** (`SkySat`, `satellite`, `Sentinel`, `Landsat`, `aerial`, …) gives
    **19 of 26** circuits a photograph, of which **2 are the wrong place**: `Caesars Palace Grand Prix circuit
    aerial photo 1981.jpg` (a circuit abandoned in 1984) for Las Vegas, and a file titled only `Aerial view` for
    São Paulo.
  - **Requiring the venue's name in the title** — the rule now in `WikimediaImageClient.FindAerialAsync` — gives
    **12 of 26**, with **1 still wrong**: `Speed Vegas Motorsports Park aerial photo 20220611.jpg` for Las Vegas,
    a different venue in the same city. Name matching establishes a city, not a circuit.
  - **The guard's cost is measurable and arbitrary**: correct aerials are lost where Commons titles the file with
    the circuit's official name rather than the city — Montréal (`Circuit Gilles-Villeneuve`), Monte Carlo
    (`Circuit de Monaco`), Spielberg (`Red Bull Ring`), Austin (`Circuit of the Americas`), Mexico City
    (`Autódromo Hermanos Rodríguez`).
  - **Commons rate limit, measured:** `429` after nine requests at 1.2 s spacing. The app's own gate
    (30/min, burst 2 ⇒ at least 2 s apart) is why it is not throttled; 2.6 s spacing answered 26 requests clean.
  - **Decision 2026-11-28 (user): keep the guarded version.** The caption prints the file title, author and
    licence, so a wrong venue is visible rather than hidden. The cache key moved to `circuit-aerial:` so a layout
    diagram stored by an earlier build is not served again.
  - **Not solved, and not cheap to solve:** circuit identity from an open source. A curated slug→Commons-category
    map would fix it and would be data to maintain; the OpenF1 payload's own `circuit_image` already gives every
    circuit artwork, so the photograph is decoration, not information.

- 2026-11-28 **the tab icons failed contrast on the light theme, and one mid-grey fixes both themes.**
  The thirteen `Resources/Images/*.svg` files carried a baked `stroke="#94A3B8"`. Measured contrast:
  **7.07:1 on `#15151E`** (dark canvas) and **2.37:1 on `#F4F6F9`** (light canvas) — the light figure is under the
  3:1 WCAG 1.4.11 asks of a graphical object, which is why the icons read as faint on white.
  Because the two failing and passing ranges overlap in a narrow band (roughly relative luminance 0.12–0.27),
  one colour clears both: `#6B7280` gives **3.75:1 and 4.47:1**. Chosen over a per-theme pair, which would mean
  thirteen more assets plus a swap on `Themes.Changed`. `#7C8595` also passes both (4.88 and 3.44) but has the
  lower worst case, so it was rejected. Verified by arithmetic against the palette file, not by eye.

- 2026-11-28 **no image from Commons has ever rendered in this app, and the screenshot proved it four minutes after
  I said the icon fix was verified.**
  The Track screen showed the correct caption with an empty grey frame: the file had resolved, the picture had not.
  Cause, measured: Wikimedia now serves thumbnails from `thumb.wikimedia.org`, which answers **403 to a request with
  no User-Agent** and 200 with any agent (app UA and a browser UA both returned 464 821 bytes). The control was
  given a bare URL through `Image.Source`, so *it* made the request - agentless - and the frame stayed blank. The
  same held for the Commons fallback portraits on Paddock, which nobody had noticed because Commons is only the
  third choice there.
  **Fix:** render from the bytes the resolver already downloads with the app's own `HttpClient`
  (`ImageSource.FromStream` over `ImageMemoryCache`), never from a URL. `F1Images` now does this for every image,
  the Track screen takes `F1Images.RemoteAsync` instead of binding `PhotoUrl`, and `F1ImageResolver.TryGetBytes`
  hands the bytes over. ADR-019 still holds: a `UriImageSource` would have written them to disk, a stream does not.
  **Verified by screenshot, not by reasoning:** the Track screen now draws the Albert Park aerial, and Paddock's
  cutout and car still draw.
  **Side measurement:** `iiurlwidth=640` now returns a `960px-` thumbnail with `utm_*` parameters - Commons ignores
  the requested width - so one circuit photo is ~465 KB. Acceptable at 12 cached pictures; it would not be at 1 147.

- 2026-11-28 **Jolpica was down for the whole afternoon, and that decided what could be measured.**
  `api.jolpi.ca` answered **502 with a Cloudflare error body to every path** — `f1/2024.json`, `circuits/monza.json`,
  `results/1.json`, `pitstops`, `drivers`, `constructors` — with the app's User-Agent, with a browser UA, and with no
  User-Agent at all (so it is the origin, not agent blocking). OpenF1 stayed up throughout. Consequence: the Plan C
  records pass (poles, podiums, fastest laps) could not be verified and was not written; Plan E's per-field verdicts
  therefore rest on the app's existing verified usage plus Ergast's documented shape, and are marked unverified
  where they do. Re-probe before starting either.

- 2026-11-28 **OpenF1 has started charging for anonymous access *while a session is live* — measured, and it breaks
  this app's premise.** At ~15:50 UTC, during the Qatar weekend, every `/v1` request answered **401** with:

  > "Live F1 session in progress. Global API access (including past sessions) is restricted to authenticated users
  > until the session ends. Get an API key here: https://buy.stripe.com/…"

  The same endpoints answered 200 anonymously at 12:20 and 13:27 UTC the same day, so this is a policy that engages
  for the duration of a session, not an outage. Consequences, in order of severity:
  - `API key`, `account` and `credit card` are now on the provider's own path for the most interesting hours of a
    race weekend, which contradicts `AGENTS.md`'s "Auth: none" row for OpenF1. The row is corrected there, dated.
  - The app degrades to "season unavailable: OpenF1 returned 401" on Track, Timing and Pit wall during exactly the
    hours it exists for. That is a product decision to make, not a bug to fix: either say so in the UI, or accept
    that a paid credential is now mandatory for live sessions — which the project's first rule forbids in the client.
  - The SQLite payload cache did not serve the earlier response, so the archive was empty rather than stale; worth
    checking whether a 2026 meetings payload was ever cached and under which key.
  - Unrelated to the NuGet upgrade in progress: the same 401 comes back from a bare `urllib` request with no app code
    involved.

- 2026-11-28 **SkiaSharp 4 obsoletes `SKPath.MoveTo/LineTo/Close` (`CS0618`, an error in this repo), and the
  replacement is geometrically identical.** `SKPathBuilder` + `Detach()` (owned path) or `Snapshot()` (drawn at
  once) replaced the three call sites in TrackMapPage, ComparePage and PitWallPage. Verified by a standalone
  `dotnet run` script rather than by eye: legacy `SKPath` and builder produce the same bounds (`0,0,160,120`), the
  same point count (4), and the built path rasterises (1 288 painted pixels, 1 080-byte PNG).
  Note for later: the 4.158.0 package ships **net9.0/net10.0 assets only** and depends on `Microsoft.Maui.Controls
  >= 10.0.110`, so it is consumed from net11 by asset compatibility, not by a net11 build.

- 2026-11-28 **Blacktop (`api.ocblacktop.com/v1`) measured with a real free-plan key: it replaces a timetable and
  a classification, not a live tower.** Auth is the header `x-api-key`, base `https://api.ocblacktop.com/v1`.
  Budget is in the response headers on every call: `x-ratelimit-limit: 60` per minute, `x-ratelimit-remaining`,
  `x-ratelimit-limit-month: 7500`, `x-ratelimit-reset-month` — the monthly figure is the one a background sync
  must respect, and no gate can enforce it.
  - **200 on the free plan:** `/formula1/events` (1 210 rounds in total, each *with a full session schedule*:
    session id, name, type, start and end, status), `/formula1/drivers`, `/formula1/teams`, `/formula1/seasons`,
    `/standings/drivers`, `/standings/teams`, and `/events/{eventId}/sessions/{sessionId}/results` (22 rows for a
    completed race, with position, lapTime, laps, status, driver and team objects).
  - **402 "This endpoint requires a paid plan", `requiredTier: hobby`:** `lap-times`, `lap-chart`,
    `telemetry/drivers/{code}`, and `live/sessions/{sessionId}/timing`. So the free plan cannot fill the Timing
    tower, the Track map or the Pit wall telemetry — the same gap OpenF1's 401 leaves, minus the timetable.
  - **Two shape traps, both measured:** `?year=2026` filters (27 rounds) while `?season=2026` is silently ignored
    (still 1 210 rows) — a caller that trusts the wrong parameter pages the entire history; and
    `/standings/drivers` returns a **bare array** where every other endpoint returns `{data, meta}`.
  - **Their website answers 429 to anything less than a browser User-Agent** (an Astro page, not an API error), so
    a documentation probe with a minimal agent looks like an outage.
  - **Licensing and the project's first rule:** this source needs a key, account and a Stripe-linked plan beyond the
    free tier, which `AGENTS.md` excludes as a candidate and forbids embedding in the client. `BlacktopClient` is
    therefore keyed at construction, refuses to call without one (`403`, no request), and is wired to nothing in the
    app yet.

- 2026-11-28 **MAUI Controls was ten servicing releases behind, because the version was inherited from the workload.**
  `Directory.Packages.props` used `$(MauiVersion)`, which the installed workload set answers with **11.0.0**; NuGet
  had **11.0.10** (measured). MAUI ships servicing fixes as NuGet independently of the workload, so the workload is
  unchanged at `maui-windows 11.0.0/11.0.100` and only the libraries move. Pinned to `11.0.10` in the props file, so
  the version is reviewable in a diff instead of following whatever SDK happens to be installed.
  Release notes checked (11.0.10, 370 commits): the items that touch this app are CollectionView fixes - including
  `[NET 11][Windows] CollectionView crashes when multiple CollectionViews share the same ObservableCollection`, which
  is the shape of the NEWS-tab crash fixed here on 2026-11-22 - plus `MauiWinUIApplication` properties marked
  obsolete and `Microsoft.Maui.Graphics` obsolete projects removed. **Nothing we use is among the obsoletions**: the
  build reports 0 warnings, and this repo treats obsolete API as an error.
  Verified after the bump: 189/189 tests, Windows app build 0 errors 0 warnings, smoke walk 0 PAGE/CRASH, and the
  Archive screenshot draws its 1 100-row CollectionView plus the all-time wins table.

## 2026-11-28 — endpoint audit: two corrections, one defect

**Correction 1 (mine).** I wrote in the first draft of plan §K that `championship_teams`, `team_radio` and
`meetings?year=2026` answer 404. They answer 404 **only with `&limit=` appended** — OpenF1 does not document a `limit`
parameter and rejects it with `{"detail":"No results found."}`. All three answer 200 without it. Lesson that generalises:
a 404 from OpenF1 means a bad query or a session with no data, so it must be re-probed without invented parameters
before it is recorded as an endpoint being unavailable. Also: `curl` on this box fails every call with error 43
(`CURLE_BAD_FUNCTION_ARGUMENT`) — use Python for probes, not curl.

**Correction 2 (the plan's, now fixed in `AGENTS.md` and `plan.md` §K/§K.6).** The 2026 calendar disagreement was
attributed to Jolpica being incomplete. It is not: the two rounds it lacks are **cancelled** (Bahrain, race day
2026-04-12; Saudi Arabia, 2026-04-19), which OpenF1 keeps with `is_cancelled: true` and all five sessions published —
hence 25 race sessions for 23 races. OpenF1 owning the circuit list still holds; the reason does not.

**Defect found and fixed.** `is_cancelled` existed in the payload and nowhere in `src`, so `OpenF1WeekendLoader` picked
the current-or-next round from sessions alone. A clock inside 10–12 April 2026 selected a cancelled Bahrain Grand Prix
as "this weekend". Fixed: `OpenF1Meeting.IsCancelled`, filter before selection, fail open when the meetings request
fails, `OpenF1WeekendLoaderTests` covers both paths. 195 tests green, Windows build 0 errors / 0 warnings.

**Measured facts worth keeping** (full table in `docs/research/2026-11-28-endpoints.md`): Jolpica `laps` is 1 129 rows
per race and honours `limit`, so a full race is 12 paged reads — cache the assembled result for 24 h; `status` holds
136 distinct codes; `sprint` answers 200 with `total=0` on a weekend without one, so "no sprint" is a state, not an
error; `team_radio` rows are free but every URL is on `livetiming.formula1.com`, so it stays closed.

## 2026-11-28 — lap chart built, and what the real payload proved

`laps` pages by **timing row, not by lap**: `limit=1000` still returns 100 rows, which is five laps of a twenty-car
race, so a 57-lap race is 12 requests and about 95 s at the 8/min gate. That cost is why the chart is a button with
"page n of 12" progress instead of an on-appear load.

Run through the shipped client and builder (`tools/lapchart-check.cs`, 2024 round 1): 12 pages, **1 129 rows**,
57 laps, 20 series, 20 fastest laps, session best **VER 1:32.608** — which is Verstappen's real fastest lap that
evening, so the parse and the paging agree with a fact outside the code. **11 missing positions** across all series:
the arithmetic (57 × 20 = 1 140 − 1 129) says those are the retirements, so the gaps in the lines are the race, not a
parsing hole.

Known gap, deliberately left: the chart is held in a transient view model, so revisiting a race re-reads all twelve
pages. It belongs in `SqliteFactsCache` next.

## 2026-11-28 — standings and status history, measured

`/{season}/driverStandings.json` and `/{season}/constructorStandings.json` answer the **same payload shape as the
champions endpoint**, so `JolpicaChampionPayload` serves both reads: `/driverStandings/1.json` is just that read with a
filter. No second DTO was needed once the existing one gained `round`, `ConstructorStandings` and `nationality`.

`/status.json` is the **whole archive**, not a season: 136 statuses, 26 335 results, 15 524 classified finishes and
10 811 retirements, "Engine" the single biggest cause at 2 011. Two pages at the hundred-row cap. A per-season split
therefore needs that season's results — which `JolpicaSeasonResultsClient` already carries per row.

Real-data run (`tools/standings-check.cs`): 2024 → Verstappen 437 pts / 9 wins, Norris 374, Leclerc 356; McLaren 666,
Ferrari 652 — every one of them matches the published championship, so the parsers read the right fields.

`dotnet format` reports 1 592 findings in the App project, none of them in the files touched here: that project has
never been format-verified (its notes say it cannot be on a machine without the Android SDK). Files written by the
`write` tool land as CRLF and are normalised to LF by hand; `.gitattributes` says `eol=lf`, so git sees only the real
change.

## 2026-11-28 — the follow-ups, and a status vocabulary trap

Both follow-ups are closed and measured end to end:

* **Lap chart cache** — `lap_charts` table (schema v5) via `LapChartService`, 24 h TTL, caching the *read* (rows and
  codes) so a builder change still reaches cached races. 2024 Bahrain: cold **67.7 s / 12 pages**, warm **0.01 s**,
  chart identical. The comparison needed element-wise checks: `LapSeries` holds an `ImmutableArray`, whose `Equals`
  compares array identity, so record equality can never match across reads.
* **Per-season non-finishes** — `StatusSummary` over the season results the teammate-duel screen already caches, so no
  new endpoint and no new table: 2024 cold **22.3 s (5 pages)**, warm **0.02 s**. 2024 reads 479 results, 425
  classified, 54 not (49 Retired, 3 Did not start, 2 Disqualified).

**The trap, caught by real data and not by the tests:** the two Jolpica endpoints spell a lapped finisher differently.
`/status.json` says `+1 Lap`; result rows say **`Lapped`**. The first classifier only understood the former, so 138
lapped cars in 2024 were counted as retirements — a wrong fact on screen with green tests. `StatusClassifier` now
accepts `Finished`, `Lapped` and `+N Lap(s)`, and the test pins all three.

**Also corrected:** the earlier note in this file describing `/status.json` as the source for "retirements by cause"
is superseded — that read was removed from the app, because a season picker showing all-time totals is a false
statement about the chosen season.

## 2026-11-28 — pit stops: two payload facts that change what the screen may say

Measured on `/{season}/{round}/pitstops.json`, the endpoint the race-detail screen already consumed:

* **`duration` is the whole pit-lane stop, not the stationary time.** 2024 Bahrain's quickest is **24.069 s**; F1's own
  graphics show ~2.4 s of stationary time and that number is not in this payload. The screen now says "quickest
  pit-lane stop" and the domain doc says the same.
* **A long stop is written `m:ss.mmm`.** One 2024 stop is `1:14.773` (74.773 s), and `double.TryParse` returns false on
  it, so that stop was being shown as "not published". `TimingText.ParseSeconds` now accepts plain seconds *and*
  `m:ss.mmm`, and the lap-time path uses the same parser instead of keeping a copy.
* **Coverage starts in 2011, and before that there are no stops at all**: 1998, 2009 and 2010 answer with zero rows;
  2011 answers 45 rows, every one with a duration. So an old race's note says "no pit stops published", not "no times".
* **Pit-stop rows name drivers by id** (`max_verstappen`), because that is all the pitstops payload carries. The client
  now maps the id through the same race's classification, which it fetches anyway, so the board reads "Max Verstappen".

A board of 30 stops with 30 measured values and no ids was confirmed for 2024 Bahrain through `tools/pitboard-check.cs`.

## 2026-11-28 — identity pages: the API's two refusals, and what they cost

`/drivers/{id}/driverStandings/1.json` and `/drivers/{id}/driverStandings.json` both answer **400** (the second says
`Missing one of the required parameters ['season_year']`). So a driver's title count is one request per season if asked
of the API. The career sheet therefore reads titles from the **cached champions** the Facts screen writes, and prints
"not read" when that cache is cold instead of "none" — a distinction the tests keep.

Cheap facts confirmed: career wins are `MRData.total` of `results/1.json`, **one row, no paging** (Verstappen 75, McLaren
202 from a single call). Identity endpoints return name, code, number, birth date, nationality and a Wikipedia URL —
and for circuits, coordinates but **no geometry** (that stays OpenF1, 2023+).

Absent everywhere: chassis, engine, gearbox, weight, logos, mid-season upgrades, and any FIA rule text beyond titles and
links. The research file records each with the reason, so no car screen gets built on hope.

## 2026-11-28 — the lineage table: three provider quirks, each caught by a check

Building the team page meant building the join Jolpica lacks, and verifying it against the API rather than trusting the
history I know:

1. **The 2006 team is listed twice** — `mf1` and `spyker_mf1` both hold season 2006. Including both would count that
   season twice in any sum. Only `mf1` is in the chain, and a test pins it.
2. **An id can span unrelated eras of one marque** — `honda` 1964–68 *and* 2006–08, `mercedes` 1954–55 and 2010–,
   `alfa` 1950–51 and 2019–23, `aston_martin` 1959–60 and 2021–, `renault` 1977–85 and 2002–20. So a lineage total
   follows the **marque**, and `Established` is the start of the *unbroken* chain, not the earliest id season.
3. **Ids overlap in time** — `renault` reaches 2020 while `lotus_f1` covers 2012–15 — so a naive ordered comparison
   reports gaps of ten seasons that do not exist. The check merges spans first, then tests that the union is continuous
   from the declared start.

Result: Aston Martin's chain reads Jordan → MF1 → Spyker → Force India → Racing Point → Aston Martin and sums to **5
wins**, Jordan's 4 plus Racing Point's 1. That is the published record, which is the only reason to trust the table.

## 2026-11-28 — the circuit page, and why it resolves by date

The app never holds a Jolpica circuit id: OpenF1 names circuits after the town ("Sakhir", "Yas Marina") and Jolpica
after the venue ("bahrain", "yas_marina_circuit"). `JolpicaCircuitWinners` had already solved that by looking the race
up in the season calendar and matching the **race date**, so the circuit page reuses the same seam instead of inventing
an alias table — one calendar read, one identity read, and the winners come from a cache the Track screen already fills.

Verified through the shipped client on the 2024 British Grand Prix: `Silverstone Circuit (silverstone)`,
`Silverstone, UK 52.0786,-1.0169`, **61 races · 34 winning drivers**, Hamilton 9 (last 2024), Prost 5, Schumacher 3 —
all published figures.

Jolpica still publishes no geometry for a circuit, so the page states the venue and does not draw a shape; the outline
on the Track screen is a car's GPS loop and stays there.

## 2026-11-28 — the career table: 254 rows, and the season that is not in the season payload

`/drivers/{id}/results.json` returns races that each carry `season` and `round`, unlike the season-wide
`/{season}/results.json` whose race rows do not (the season is the request). Sharing one DTO for both meant adding
`season` to the race row, which is harmless for the season reader and necessary for the career one.

Cost measured: a modern career is **254 rows / 3 pages**, cold **2.3 s** — the burst allowance covers three requests, so
this read is much cheaper than the lap chart's twelve — and warm **0.01 s** from a `driver_results` cache (schema 6).
Rows come newest-first on screen; the debut row reads `2015 R1 Australian Grand Prix R Toro Rosso`, which is right.

## 2026-11-28 — virtualization, and the pit-stop era

The driver sheet listed a career in a `VerticalStackLayout`, which materialises every row: 254 rows for Verstappen, ~500
for a long career. It is now a `CollectionView` with the facts card as its **header** — the pattern the archive uses —
because a virtualised list nested inside a `ScrollView` scrolls inside a scroller. `MeasureFirstItem` is set so uniform
rows are measured once.

Pit-stop coverage, sampled one round per era: **no stops at all before 2011**, 45 in 2011 and 41 in 2012, every stop
with a duration, and `m:ss.mmm` durations only in later seasons. So the empty case is a property of the era, and the
screen says so; the "stops but no times" branch has never been observed and is kept only as a guard.

## 2026-11-28 — reviewer pass over the day's 13 commits

Run inline (the subagent tool is still absent from this session), in the shape lane H describes: read the diff, rank
findings, fix nothing that is only taste.

**Fixed, real:**

* `DriverCareerPage` rebuilt its content without detaching the views it reuses — and after virtualisation it reuses the
  `CollectionView` itself, so every rebuild re-parented a list the old tree still held. `Surfaces.Detach` now covers both
  the list and the button.
* `SqliteFactsCache.MigrateAsync` replayed its v3 purge on any version bump, because steps were guarded by "out of
  date" rather than by the version they belong to. An additive bump (v5 → v6, the `driver_results` table) would have
  deleted rows again — harmless because that delete is idempotent, but the next destructive step would not be.

**Fixed, test quality:** an assertion in `CachedReadsTests` that could never fail (`Assert.Null(x.IsDefault ? ... : null)`)
now asserts the array is empty and the totals are zero; a test named for two quirks asserted one, so it is renamed for
the one it checks.

**Checked and clean:** no `async void`, no `.Result`/`.Wait()`/`Thread.Sleep` in the added lines; no page nests a
`CollectionView` inside a `ScrollView`; every UI event handler awaits inside try/catch and logs through `Diagnostics`.

## 2026-11-28 — podiums and fastest laps: free, but bounded by the rows that carry the block

No new endpoint was needed. The `FastestLap` block already rides the classification rows the archive syncs, so:
`RaceResultRow` gained `FastestLapRank`/`FastestLapSeconds`, `season_results` gained two columns (schema 7), and one
`ComputeRecords` call counts podiums and fastest laps alongside wins and poles.

Two measured details matter:

* **17 of 479 rows in 2024 carry no `FastestLap` block** — the non-classified entries — so a fastest-lap total is
  bounded by the rows that publish it, not by the race count. Counting `rank == 1` is right; assuming one fastest lap
  per race would not be.
* **Coverage follows synced seasons, not the calendar.** The tables say "since {first synced season}" and grow as seasons
  are opened; a full 1950→ pass is priced at ~385 requests (~48 min) and remains a decision, not an assumption.

Verified on 2024: Verstappen 14 podiums (Leclerc 13, Norris 13, Sainz 9, Piastri 8), Norris 6 fastest laps — published
figures. `tools/records-check.cs` re-runs it.

Also fixed while doing this: the v7 migration first failed on every **new** database with *"duplicate column
fastest_lap_rank"*, because `CREATE TABLE` already had the columns and the `ALTER` ran anyway. The column add now reads
`PRAGMA table_info` first.

## 2026-11-28 — flags: deterministic paths, three real holes; weather: an era, not a gap

Flag URLs on F1's media host are `Flags 16x9/{slug}-flag.png`, so a slug table beats 1 100 requests. Probed every one of
the archive's 34 countries: **31 resolve**, and the three that do not — **Korea, Argentina, Morocco** — get no flag
rather than a placeholder. Three slugs differ from the country text because Jolpica abbreviates (UK → `great-britain`,
USA → `united-states`, UAE → `united-arab-emirates`); OpenF1's long forms map to the same images.

Weather comes from OpenF1's per-session samples, resolved by race date. Coverage begins in **2023**, so an older race
states the era. The trap: `OpenF1Client.GetSeasonSessionsAsync` **throws** `ArgumentOutOfRangeException` for a year before
2023 — it does not return an empty answer — so asking it for a 1974 race would have failed the entire race page. The
client now returns a 204 for that era without making a request, and a test asserts the handler saw none.

## `USE_BIOMETRIC` in the APK comes from MAUI, and is left alone, 2026-11-29 #android

Measured on the shipped APK (`aapt2 dump permissions`): besides our own `android.permission.INTERNET` the manifest carries
`android.permission.USE_BIOMETRIC`, which **nothing in this app calls**. Traced with `dotnet list package
--include-transitive -f net11.0-android` → `Xamarin.AndroidX.Biometric` **1.1.0.33**, a transitive MAUI dependency, and its
own merged manifest (`obj/Debug/net11.0-android/lp/182/jl/AndroidManifest.xml`) declares the permission for us.

**Dead end: removing it with `<uses-permission … tools:node="remove" />`.** It works — the permission disappears from the
APK — but it is a manifest-merger override aimed at a library's manifest. It depends on the library keeping the same
declaration shape, it produces no error when it stops matching, and it sits in our manifest looking like a decision about
biometrics. Declined (user, 2026-11-29) and reverted.

**Consequence:** the store listing shows a biometrics permission this app cannot use. The real fix is MAUI dropping the
dependency; `androidx.biometric` also brings `USE_FINGERPRINT` through `androidx.core`. Re-check after any MAUI bump.

## Fast Deployment's second failure mode: `/data/local/tmp` is not executable, 2026-11-29 #android #emulator

After a normal `-t:Install`, the app started and drew **nothing** — an empty `action_bar_root`, no text in the
accessibility tree — then died with `ANR in com.companyname.f1mauiapp … Reason: ProcessRecord{…} failed to complete
startup`. No managed exception, no tombstone, `logcat -b crash` empty.

The cause, from an SELinux audit line in the app's own log stream:

```
avc: denied { execute } for path="/data/local/tmp/fastdeploy2/com.companyname.f1mauiapp/0/x86_64/System.Net.Requests.dll"
scontext=u:r:untrusted_app:s0 tcontext=u:object_r:shell_data_file:s0
```

Fast Deployment had put the assemblies under `/data/local/tmp/fastdeploy2/...`, which is `shell_data_file` — an app may
not execute from there. Every assembly load failed, the UI thread never completed its first layout, and the watchdog
killed it.

`-p:EmbedAssembliesIntoApk=true` **did not work on an incremental build**: the resulting 153 MB APK contained no
`libassembly-store.so` at all (checked with a zip listing, not with optimism). A Release build produced a 45 MB APK with
`lib/x86_64/libassembly-store.so`, installed and ran. **When an Android build here misbehaves, list the APK's
`lib/*/libassembly-store.so` before investigating the app.**

This also re-frames the earlier `shellitem_coordinator not found` exception: it was a half-loaded assembly graph, not a
.NET 11 Shell defect. Nothing in this app needed fixing for it.

## A Release Android build rewrites `packages.lock.json`, 2026-11-29 #nuget #build

`src/F1App.App/F1App.App.csproj` references `Ailoha.Agent.Maui` with `Condition="'$(Configuration)' == 'Debug'"`, and
central package management keeps **one** lock file per project. So a `-c Release` restore records the Release graph and
silently deletes ~110 lines (the Android-targeted Debug-only package and its transitive closure) from the locked graph;
the next Debug restore puts them back.

Observed exactly that: a Release build to get an installable APK dropped them, and the change was briefly committed
before being reverted. **A lock-file diff that only removes `Ailoha.*` lines is this trap, not a real dependency change.**

Consequence to check before trusting CI: if `release-alpha.yml` builds `-c Release` and the workflow runs with
`Reinstate`/`LockedMode`, the mismatch surfaces as NU1004 rather than as churn. Either way, this is worth a look the first
time the release workflow actually runs — which it still has not.

## Two claims I got wrong by reading the layer below the one that mattered, 2026-11-29 #lesson #plan

Both were written into the plan as facts and both cost a lane of work to disprove. Recorded because the pattern is
mine, not the plan's:

1. **"The lap chart is uncached and re-reads twelve pages."** False. I read `JolpicaLapTimesClient`'s constructor — no
   cache — and never looked at `LapChartService`, which reads and writes `SqliteFactsCache` with a 24 h TTL and was
   already asserted by `CachedReadsTests`. *Read the consumer, not the collaborator.*
2. **"Podiums and fastest laps are not in what the app downloads."** False twice over: the vault does use
   `/{season}/results/1.json`, but `JolpicaSeasonResultsClient` separately reads the full `/{season}/results.json`,
   `RaceResultRow` already carries `FastestLapRank`/`FastestLapSeconds`, schema 7 already has the columns,
   `RaceVaultService.ComputeRecords` already counts podiums and fastest laps, the Archive already renders "MOST PODIUMS"
   and "MOST FASTEST LAPS", and `PodiumRecordsTests` covers it. The real gap is **coverage** — those rows exist only for
   seasons someone opened.
3. And a third, about a payload shape rather than code: §S.2 said native crashes carry a `contexts.android` block. No
   shipped Sentry SDK writes one; the install path lives only in `debug_meta.images[].code_file`, and the before-send
   hook never sees native events at all.

The rule that would have caught all three: **a claim about cost or payload shape is a claim about the code path that
executes, so trace it from the entry point** — the screen, the sync, the event that fires — instead of from the class
that looks like it should be involved.

## `release-alpha.yml` would have failed its first run in two jobs, 2026-11-29 #ci #measured

Never executed, so nobody found it. `-p:PublishDir=out/android/` is **project-relative**; measured here by publishing to
`out/probe/` on the windows target, which wrote to `src/F1App.App/out/probe/`. Every upload step in the workflow read
`out/...` from the workspace root, with `if-no-files-found: error` set — so the android job would have failed, and the
windows job would have failed in `Compress-Archive` before it got that far. The ios job had the same shape.

Fixed by publishing to `${github.workspace}/out/...`. Publish output also got a `.gitignore` entry, which it lacked.

**Second trap in the same file, not yet fixed:** `packages.lock.json` for the app project is **RID-sensitive** — a
restore with a different RuntimeIdentifier rewrites the file's per-RID sections (`iossimulator-x64` ↔ `ios-arm64`), just as
the Debug-only package did for configurations. Any publish therefore leaves a lock diff that looks like a dependency
change and is not one.

## Flattening a field also removed its fill, 2026-11-29 #android #ui #regression

`FlatFields.Install()` sets `handler.PlatformView.Background = null` for every Entry, Editor and **Picker** on Android.
That removes the Material underline — and it removes the fill with it, because `BackgroundColor` is painted by the same
drawable. Five pickers (Results, Strategy, Compare ×2, Settings) became invisible as controls: no edge, no chevron,
just body text where a control should be. The archive and the report form were fine only because they had already been
wrapped in `Surfaces.Field`.

Rule: **on Android, a flattened input must be given a surface.** `Surfaces.Field` is that surface, and it is now used by
every picker as well. A future `Entry` or `Picker` without it will look like a sentence.

## Compare was flat because its defaults were parked cars, 2026-11-29 #data #ui

The chart drew a grid and no traces. Three candidates were plausible — provider has no speeds, the loader pairs positions
with speedless rows, the renderer mis-maps — and the measurement killed all three for the general case:

* `/v1/car_data?session_key=11424` → **360 206 rows, 22 drivers × 16 373, 0 null speeds**;
* inside the replay's 30 s window: **2 288 car rows, 2 420 location rows, 0–312 kph**, and replaying the pairing rule
  exactly, **2 420 of 2 420** location rows pair within tolerance, none falling back to `?? 0`;
* cars **1 (NOR)** and **3 (VER)**: `speed 0 / gear 0 / rpm 0` for all 104 samples of that window.

The Compare pickers defaulted to the first two entries of a list sorted by car number. Those two cars. So the screen drew
two flat lines along the floor and said "this replay window carries no speed samples", which was false for 19 of 22 cars.

**Lesson:** a default chosen by ordering is an assumption about the data. When a screen's first view is empty, check what it
selected before checking what it drew.

## The Settings switch is not exposed as a checkable control, 2026-11-29 #android #accessibility #unverified

Looking for the switch's real tap area on the Settings screen (`uiautomator dump`, Android 16, 420 dpi):
`class="android.widget.Switch"` nodes → **0**; nodes with `checkable="true"` → **0**. The screen itself is up
(`APPEARANCE` and `LIVE FEED` are in the tree).

Two readings, and this dump does not distinguish them: MAUI's `Switch` on Android may map to a view that carries its state
in a drawable rather than in the accessibility node, or my filter missed it because attribute order in the XML differs.
**Not decided.** What would decide it: a TalkBack pass (does the switch announce its state and respond to a swipe), or a
`uiautomator dump` printed in full and read by eye.

Why it matters beyond cosmetics: the review's finding was that the switch is drawn ~29×14 dp against a 48 dp request. If it
is also unexposed to accessibility services, the defect is not "too small" but "unreachable without sight".

## 2026-12-06 — agy handoff

- Recovered `Pi Agent Harness Extras Usage` (`95b7eee5-1de4-41b4-80b5-7086b5f8e1ce`) from Antigravity's local
  transcript. The last user decision was `/plan`: draft and request approval, not implementation. The plan was not
  saved before the two review subagents stopped with quota errors. `master` was clean on recovery at `faa6c81`.
- Recovered baseline from Dec 5: telemetry 290 passed, visuals 13 passed, Windows app built with zero warnings and
  errors. These are historical logs, not fresh Pi runs. The local `agy` skills manifest is under ignored `.agents/`.
- **Correction (three independent Pi reviews, 2026-12-06):** the first count of 56 synthetic constructions missed
  the multiline branch in `SeasonPitStopsService.cs:177–179`: `rg -nU 'new HttpFailure\(\s*204\b' src` finds **57
  sites across 27 files** at `faa6c81`. These are sentinel sites, not genuine absences or one-to-one UI leaks. There
  are seven direct production sentinel checks, not five; the earlier review missed weather and team career.
- `FiaRegulationsClient` uses the sentinel for unrecognized markup. `JolpicaFactsClient` and `SeasonPitStopsService`
  can use it after failed reads, including throttling. The UI review also found broad 404 handling in Results and
  Strategy and previous-selection state that needs to be checked when adding the new case. The
  [implementation draft](../superpowers/plans/2026-12-06-fetch-result-nothing-published.md) covers these cases and leaves
  broader replay lifecycle and TalkBack work separate. No builds, tests or device checks were run in that planning pass.
- Execution checkpoint: 290 telemetry tests passed before edits. Four focused assertions failed as expected on fake
  204s; after preserving HTTP/throttle outcomes for champions and season stops, the focused suite passed (5) and
  the telemetry suite passed (293). The union is not yet migrated across producers/consumers; do not ship this slice.
- All four navigation/Spec Kit lanes completed. The [navigation review](../research/2026-12-06-navigation-ux-review.md)
  maps 22 pages and five fan journeys. Season row taps request replay without navigating; Track can retain outdated
  marker eligibility. Dead-looking Android tabs and hidden Windows children are historical findings to reproduce, not
  current device verification. **Correction:** §T.3's proposed `Pit wall → Live` would mislabel replay, so it was
  superseded. No app navigation changed. Spec Kit supports Pi and `agy`, but its project-local scaffold duplicates
  the existing workflow; borrow acceptance scenarios only. The user subsequently authorized an isolated Spec Kit
  pilot for the first journey; the recommendation above concerns adopting it in the app repo.
- Four follow-on reviewers produced the [device checklist](../research/2026-12-06-navigation-device-checklist.md).
  **Correction:** the route audit described career rows as actionable when they have IDs. At `faa6c81` none of the
  driver rows do: `JolpicaStandingsClient` omits `SubjectId`, unlike the constructor mapping. Verified in pinned
  source against the empty default and page tap guard. This blocks Driver Career via Standings regardless of device
  or provider; keyboard and Back still need the native walkthrough. No app fix or device pass in this prep batch.
- [Journey 1 baseline and pilot](../research/2026-12-06-replay-navigation-baseline.md): both native builds reproduced
  premature replay success, missing Weekend handoff, and stale map art after a Track failure. Android Season tab
  switching worked from pushed Weekend in this run. Isolated Spec Kit CLI init succeeded; a standalone checklist was
  blocked without a plan. The independent reviewer completed on retry; recommends truthful state first and contextual
  pushes with independent page state, not replacing Shell. Positive replay and nested native return remain unproven.
- Weekend and Season design builder check identified three ambiguities. The design now scopes explicit replay to the
  user actions, not startup; gives an ended recording a final-frame state until its generation is replaced; and allows
  the Weekend clock to be pinned only in a native acceptance build, with real provider data. User approved the design.
  The [implementation plan](../superpowers/plans/2026-12-06-weekend-season-navigation.md) separates four tasks and
  flags §T.1 overlap in the runner, status mapping and four view models; default integration order is §T.1 first.
  Windows/Android positive data and native return remain gates, not results from the planning pass.
- End-of-planning worktree check saw an unrelated `src/F1App.App/F1App.App.csproj` change (UTF-8 BOM and
  `UserSecretsId`) appear during the turn. No planning tool wrote that file; provenance was not established and the
  change was left intact. The navigation plan neither needs nor adds credentials.

## 2026-12-06 — T.1 execution

- User approved Weekend/Season plan execution. Follow its dependency order: finish §T.1 before starting replay
  generation and navigation. The existing standing preference and §T.1 ledger keep work in the current checkout.
- Calendar/cache, timetable and Commons: six expected regression failures before changes, then 299 telemetry tests
  passed. The old calendar refresh returned a successful empty list even when the last published rounds were still
  cached. A cold read now returns typed absence; missing or unusable calendar rows are failures, not publication state.
  The timetable preserves the OpenF1 absence reason with no gateway; Commons retries the plain search only on absence.
- Replay input loader: four expected failures before changes, then 303 telemetry tests passed. Empty outline, replay GPS
  and car data are distinguishable; HTTP 503 and retry-after still propagate. This is not a replay lifecycle fix or proof
  of real marker movement. Weather: three expected failures before changes; old-era, missing modern session, empty modern
  weather and genuine 404 retain distinct outcomes.
- Latest verification: 312 telemetry tests passed, Windows Release compiled (zero errors/warnings), and the weather
  diagnostic compiled without running provider probes. Telemetry library and telemetry-test format checks passed.
  LSP left stale `FetchStatus` reference findings; the subsequent compiler run passed. No new native session or iOS
  build was verified in this slice.
- The previous checkpoint had 34 synthetic `new HttpFailure(204, …)` sites. After the Facts, Blacktop, circuit,
  Strategy, Timing and race-detail pass, a multiline scan of `src`, `tests` and `tools` found no C# constructors
  using 204; one stale Vault XML comment remains. The race-detail and lap-chart regression cases failed as expected
  before wiring; afterwards 328 telemetry tests passed and Windows Release built with zero warnings and errors.
  The remaining consumer/cache and non-Windows verification gates are open. The externally appearing
  `F1App.App.csproj` and `tools/blacktop-proxy` edits were not touched.

- Follow-up: `JolpicaPublicationTests` reproduced null Vault bodies appearing as empty seasons and empty
  classifications appearing as zero non-finishes (2 failed, then 330 telemetry tests passed). Vault rejects an absent
  race list but keeps a published empty season non-fatal. The standings summary uses typed absence; backfill and duels
  still consume valid empty season lists without writing them. The 13 visual tests, four format checks, both local
  Release heads (Windows and Android, 0 warnings/errors), and all 10 top-level C# tools compiled or passed. A multiline
  C# scan found no 204 references. iOS and native selection/TalkBack checks were not run.
- Final local §T.1 pass: the backfill regression failed first (an unpublished season incorrectly returned null/success),
  then passed while older seasons still landed and the unpublished one stayed resumable. Standings clears all three
  lists on selection and guards late table/retirement responses. 331 telemetry, 13 visual and 6 Android Appium tests;
  Windows and Android Release compiled with 0 warnings/errors, all four format checks and 10 tool builds passed.
  Android Appium smoke is not the targeted empty-publication/replay fixture walk and did not verify TalkBack.

## 2026-12-06 — Worker and Sentry checkpoint

- The owner reports setting up the personal Worker and Sentry DSN. No credentials were examined, no hosted route
  was called, and no crash delivery was verified. The older “not deployed” and “DSN not provisioned” notes described
  the previous state, not the current report.
- The owner agreed to put Jolpica first and OpenF1 later in the roadmap. The local Jolpica follow-up is below.
  `tools/blacktop-proxy/src/index.js`
  already caches an OpenF1/Blacktop timetable and Jolpica calendar, classification and standings, behind the personal
  token. `src/F1App.App/MauiProgram.cs` wires that gateway only through the Blacktop client; the main data clients
  still call their providers directly. The second deployment would separate the anonymous cache from the Blacktop
  credential, not give Cloudflare-provider failover by itself.
- The [Jolpica-first pilot](../plan.md#g1-separate-cache-for-anonymous-data--planned-2026-12-06) calls for bounded,
  visibly stale last-known-good data and a direct/offline fallback. [Jolpica](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md) recommends caching but limits
  anonymous requests per IP; a shared cache must also pace cold fills. [Cloudflare KV](https://developers.cloudflare.com/kv/reference/faq/)
  is eventually consistent. [OpenF1](https://openf1.org/) documents a live-data access window; a keyless cache cannot
  supply data it has never fetched. Per `AGENTS.md`, keep Formula 1 artwork hotlinked, not rehosted.
- Owner selected all alpha users and approved the [design](../superpowers/specs/2026-12-06-jolpica-alpha-cache-design.md):
  scheduled refresh of a fixed set rather than letting public cache misses call upstream. The [implementation plan](../superpowers/plans/2026-12-06-jolpica-alpha-cache.md)
  caps normal hourly work at six Jolpica requests, treats the two standings bodies as one snapshot, and keeps Worker
  data out of existing durable local caches so stale data cannot become fresh on restart. The current
  [Jolpica terms](https://github.com/jolpica/jolpica-f1/blob/main/TERMS.md) (updated 2026-12-05) license data under
  CC BY-NC-SA 4.0 for non-commercial use; preserve attribution and keep the data terms separate from the app code
  license. No deployment was performed.

## 2026-12-06 — Jolpica pilot implemented locally

- Four real anonymous Jolpica probes at 1.1 s spacing returned the expected calendar, standings pair and classification
  for 2024. The default Node agent saw a 403 first; the configured project agent succeeded. See the
  [Worker README](../../tools/jolpica-cache/README.md) for bytes and IDs.
- Six Node tests verify zero public upstream fetches, staleness/expiry, no overwrite on invalid input, atomic standings,
  persisted retry delay and rollout boundaries. Wrangler’s loopback fixture returned 404 cold, filled on its local cron,
  and served 300/300 warm reads with zero public refresh calls while upstream returned 503. See the
  [runbook](../deploy/jolpica-cache.md) for p50/p95. Wrangler 4.169.0's development dependency audit was not clean;
  4.171.0 with the lock was audited at zero reported vulnerabilities. No Blacktop/package changes made by this pass.
- 355 telemetry tests, 13 visual tests and six Android Appium smoke tests passed. Windows and Android Release builds
  compiled with zero warnings/errors; four format checks, both workflow YAML checks and `git diff --check` passed.
  MSBuild item inspection proved the absent and present metadata cases; app tests pin invalid-origin rejection.
- Ruling: a configured miss leaves any usable direct SQLite payload in place; no Worker response is written to either
  durable cache. Optional race sections retain their direct calls and may delay classification display; staging must
  exercise a real throttle. A failed optional section does not erase the classification or become “not published.”
- No hosted resources, repository variables, release, or credentials were touched. Targeted stale-device and TalkBack
  behavior, iOS, hosted quota/reachability, and staging rollback are open.

## 2026-12-06 — Parallel Jolpica follow-up

- Three agents worked in parallel: one added `tools/jolpica-cache/test/outage-rehearsal.test.mjs`, one reviewed the
  Worker, and one mapped native acceptance. The normal `npm --prefix tools/jolpica-cache test` suite now runs the
  rehearsal: 7/7 passed, Node 26.14.0. It drives actual Worker handlers against fixture fetch and in-memory KV:
  calendar, standings and classification miss cold, fill on schedule, retain original timestamps through 503,
  and miss at hour 72. Each scheduled run made four fixture calls; public reads made none.
- Real-upstream cron is blocked. A local probe returned a fixture `429 Retry-After: 7200` with an injected KV write
  failure at tick zero; the Worker made another request at tick one hour. `tools/jolpica-cache/src/index.js` stores
  cooldown in eventually consistent KV; a failed write leaves no shared deadline. Keep snapshots in KV, but enforce
  the schedule against authoritative, fail-closed state before sending real requests. The runbook now requires a
  separately named, fixture-only staging Worker with cron disabled and explicit approval.
- Two additional local policy probes in `tools/jolpica-cache/src/policy.js`: ISO `2026-01-01` (not an HTTP date) yields a
  60 s cooldown instead of 1 h; a `RaceTable.season` of `2025` containing valid `2026` rows is accepted for `2026`,
  while the app requires the table season to match. Neither production behavior was changed in this follow-up.
- Native acceptance: reuse `SeasonYearPicker`, `more.facts`, `more.results`, `more.timing`, and the existing Android
  navigation helpers. The harness has no provider injection; use an isolated candidate with fixture HTTP handlers
  (including direct providers) or a trusted HTTPS fixture and controlled direct responses. Verify filled-to-unpublished
  selection, late-response isolation, stale timestamps and attribution, then empty GPS/car samples with a settled
  failure reason. `TimingTowerViewModel.Render` sets `HasFailed` before `StatusLine`; the page announces on the former,
  so prioritize the empty-replay TalkBack check. For iOS use a compatible Mac with matching Xcode/workload and a
  compile-only simulator build; the release workflow is not a compile-only test. No native or hosted checks ran here.

## 2026-12-06 — Worker policy corrections

- Calendar validation now checks `RaceTable.season` before caching, matching the app's acceptance rule. The regression
  asserts both the original payload and its timestamp survive a refresh where all individual race rows look valid but
  the enclosing season is missing or wrong. Local fixtures now include a table season.
- `Retry-After` now recognizes integer seconds and the three [RFC 9110 HTTP date forms](https://www.rfc-editor.org/rfc/rfc9110.html#section-5.6.7),
  interprets obsolete dates as UTC, and uses the existing 1 h fallback for invalid timestamps. All four focused tests
  showed the expected failures first. `TZ=America/Los_Angeles npm --prefix tools/jolpica-cache test` passed 10/10;
  the non-UTC timezone exercises the asctime case.
- This fixes parsing, not persistence. [Cloudflare's SQLite-backed Durable Object storage](https://developers.cloudflare.com/durable-objects/api/sqlite-storage-api/)
  is strongly consistent, unlike snapshot KV. Proposed: use a single internal refresh coordinator that persists an
  in-progress marker before any Jolpica call. If the run disappears or the completion write fails, the marker stays
  blocked pending operator recovery instead of allowing an early retry. No Durable Object binding, cloud resource,
  app change or device check in this pass.

## 2026-12-06 — Refresh gate implemented locally

- `tools/jolpica-cache/src/refresh-gate.js` commits a pending marker before upstream access; the SQLite-backed
  `RefreshGate` is bound in `tools/jolpica-cache/wrangler.toml` with `crons = []`. Public reads still use only snapshot
  KV. A write failure after a 429 leaves the marker pending across a fresh coordinator instance; an errored 429
  response body does not prevent saving its known deadline. Upstream budget and 72 h snapshot expiry are unchanged.
- The first implementation showed eight failing assertions before GREEN. After independent review the errored-body
  regression failed again before its fix. The follow-up review closed all three concerns (errored 429 body, truly
  asynchronous settlement rejection, and receipt-time calculation). Parent rerun: 17/17 with
  `TZ=America/Los_Angeles npm --prefix tools/jolpica-cache test`; Node syntax and `git diff --check` passed.
- The implementation agent's Wrangler 4.171.0 fixture smoke used isolated local KV and Durable Object state:
  calendar 404 → local `/__scheduled` RPC → calendar 200. It did not contact Jolpica; no hosted cron, provider quota,
  or rollback was verified. The [runbook](../deploy/jolpica-cache.md#pending-refresh-recovery) records the documented
  cron propagation delay, the limits of Data Studio for Durable Object KV data, and the still-unapproved private recovery.
- Timing failure identity: assignment order explains stale speech for the first failure, not a missed second failure.
  While Timing is hidden, the runner can clear failure A and fail B before the next render; `HasFailed` remains true
  in the view model and equal status text also gives no change. Next local work: publish one identifiable failure with
  its reason, show terminal text before dispatch, and verify one notification per distinct current failure (even with
  equal text), no repeat when reopening unchanged state, then verify actual speech with TalkBack. No app fix in that pass.

## 2026-12-12 — Timing announcement verification

- A fixture using the built Windows app assembly and an HTTP handler returning `[]` reproduced both bugs:
  the first notification carried `contacting OpenF1` and the second (same reason) never fired. No live service was used.
- `SessionRunner` now publishes one immutable failure with the label and reason. `TimingTowerViewModel.Render` returns
  a reason once per failure after updating the visible state, and the page passes it to the guarded announcer from
  its visible render timer. A local probe verified loading and unchanged ticks are silent, while A, B, and an
  identical retry of B each return precisely the reason shown. Rerun after building Windows Release x64:
  prepend its `win-x64` output directory to `PATH` and run `dotnet run --project .superpowers/debug/timing/TimingProbe.csproj`.
  The probe is local only; it does not drive MAUI controls or play speech. Windows Release and 355 telemetry tests passed.
- The first green probe exposed a separate teardown bug: `DisposeAsync` disposes `_switchLock` before releasing it
  in `finally`, throwing `ObjectDisposedException`. The probe originally left teardown out; the
  [shutdown follow-up](#2026-12-12--replay-shutdown) adds and verifies it.
- Android Release `--no-restore` compiled managed code but failed at ReadyToRun with `NETSDK1094` under SDK 11.0.101.
  A first restore rewrote three lockfiles' implicit SDK ILLink dependency; those generated changes were reverted.
  The subagent reproduced the failure: Android x64 and arm64 runtime packs resolve, but MSBuild requests host
  `Microsoft.NETCore.App.Crossgen2.win-x64` 11.0.1 and only 11.0.0 was cached. The assets have no Crossgen2 download
  entry. Next: restore with Release properties in an isolated copy, then rerun Release without disabling ReadyToRun.
- **Ailoha visual check passed for the no-samples state.** An isolated Debug build on native Windows x64 (dark)
  and a cloned Pixel 7 emulator (Android 16, light) intercepted exactly two empty GPS results per platform. The
  actual loader and Timing page showed the settled reason on A and B, and showed B on unchanged reopen, without
  fabricated rows or a stale loading label. Screenshot inspection showed one complete line on Windows (1424×745)
  and two unclipped lines on Android (411×913). Both Debug builds had zero warnings/errors. The CLI queried empty
  trees; the Ailoha agent's HTTP tree endpoint provided the assertions, and CLI navigation/taps/screenshots worked.
- Native TalkBack speech was **not heard** (service installed but disabled on the clone); the managed probe is not
  evidence of speech. Initial empty selection and iOS compile also remain open. No production app code, fixture
  behavior, provider configuration, or original AVD settings were changed during the visual check.
- Ailoha logs, screenshots (`windows-failure-{a,b}.png`, `android-failure-{a,b}.png`), fixture and build commands
  are in the Pi workflow `a3dc19cf-a337-4bd9-add2-660e88a253b6` output (`pending-checks.task-3.md`, `task3-evidence/`).
  Owner requires [two-platform Ailoha verification](../../AGENTS.md#required-ui-verification-with-ailoha) for
  user-visible changes. The parallel [dependency refresh findings](../research/2026-12-12-dependency-refresh.md)
  track the Worker and NuGet batches separately.

## 2026-12-12 — Full Windows and Android Ailoha walkthrough

- [Walkthrough report](../research/2026-12-12-windows-android-ailoha-review.md): 14 Windows and 15 Android shell
  screens plus Standings, Pit stops and Regulations per platform. Real recorded Yas Marina data populated Timing,
  Pit wall, Strategy and Compare. Detached Ailoha screenshots and native picker evidence are indexed in the report.
- The prior fixture established failure text and deduplication but started without timing rows. The live-provider
  walkthrough exposed a separate populated→failed switch defect: last Race rows survived under a Qualifying failure
  on both platforms. Also found mixed palettes after theme changes and a distinct Android font-scale relaunch crash
  (`Duplicated Route: "weekend"`). These are open, not regressions fixed by the prior announcement work.
- Android Release baseline is no longer blocked here. Matching Release/ReadyToRun NuGet restore resolved Crossgen2
  11.0.1 for SDK 11.0.101, with no tracked lock change. A separate `--no-restore` build passed with signed APK/AAB,
  0 warnings and 0 errors. The review report has commands and proof for both Android RIDs.

## 2026-12-12 — Ailoha regression recheck

Recheck of the [walkthrough](../research/2026-12-12-windows-android-ailoha-review.md) after the [corrective pass](../superpowers/plans/2026-12-12-ailoha-regression-fixes.md). Evidence is local at `%TEMP%\f1-ui-review.PAlkJSGL\evidence\fixes`; screenshots show actual recorded OpenF1 data, not a simulator feed. App source matched both isolated Debug copies. Windows x64 (1424×745 and 784×752) and Pixel 7 Android 16/API 36 emulator (411×913, including 1.3× text).

| Scenario | Windows | Android |
| --- | --- | --- |
| Shell recreation / Facts | `windows-final-facts.png`: title, Refresh and overflow affordance visible. | `android-font-scale-pids.log`: same PID 3567 at 1.0× and 1.3×; no new process exit recorded. `android-final-facts-menu.png` and its native XML show Facts/Refresh and three overflow actions. Opened Standings and backed out; its provider answered Forbidden. |
| Populated Race → unavailable Qualifying | `windows-final-results-qualifying-unavailable.png`, `windows-final-timing-qualifying-unavailable.png`: Results gives the incomplete GPS lap reason and Timing shows no old race rows. | Same with `android-final-results-qualifying-unavailable.png` and `android-final-timing-qualifying-unavailable.png`. Weather and race control for Qualifying can still be present without replay rows. |
| Usable Race on Track | `windows-track-race-{start,later}.png`: labeled car markers moved along the Yas Marina outline. | `android-final-track-moving-{1,2}.png`: car markers changed positions on the same recorded GPS circuit. |
| Theme and form | `windows-theme-verified-{settings,results}-{dark,light}.png`: Ailoha changed the Settings picker property and revisited the same Results state in both palettes. `windows-final-report-light.png` shows the Report form in Light. | Native Settings picker; `android-final-settings-{light,dark}.png`, `android-final-report-{light,dark}.png`, and `android-final-timing-{light,dark}.png`: sampled controls and backgrounds follow the selected theme. Report's historic crash text is not a new crash. |
| Clipped text and replay labeling | `windows-final-results-{light,narrow}.png`, `windows-final-{compare,strategy}.png`: picker selections visible; Results official details fit/wrap. `windows-final-pitwall.png` shows `RECORDED REPLAY`. | `android-final-results.png` and `android-final-weekend-large.png`: Results cells and Weekend timezone wrap. `android-final-pitwall.png` shows `RECORDED REPLAY`, not Live. |

- Debug builds exited 0 with zero warnings and errors (`windows-build.log`, `android-build.log`). Telemetry: 355 passed; Visuals: 13 passed; zero failed/skipped. The local `.superpowers/debug/timing/TimingProbe.csproj` seeds one previous row, then checks three terminal attempts (including an identical retry), zero retained rows, and one visible failure reason per attempt. It passed against the final Windows app assembly; it is not a CI test. The C# LSP probe was inconclusive on most sampled paths; compiler builds supplied the compilation check.
- Remaining evidence gaps: physical Android, native speech, iOS and Release UI, initial empty selection, System theme changes, populated Jolpica-dependent screens, and the full §T.8 Weekend/Season handoff and focus restoration. Windows theme interaction used property automation, not the native dropdown gesture. At 1.3× Android still split some tight Timing/Pit wall columns at the time of this recheck (fixed in the follow-up below). Track then still said `atlas geometry from recorded GPS` while replay markers were shown (fixed in the caption follow-up below). No new deployment or provider changes in this pass.

## 2026-12-12 — Android timing table text

At 1.3× text on the 411×913 Pixel 7 emulator, the original fixed columns were too narrow for Android's scaled monospace font. Ailoha captures of the real Yas Marina Race showed `DRIVER` split after `DRIVE`, the zero missing from position `10`, and Pit wall splitting gap/interval digits onto a second line. The Android-only layouts redistribute column widths and spacing, shorten Pit wall's position/driver headings, and give the tyre badge more room. System text scaling, full timing precision, all columns and the virtualized lists are unchanged.

- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\android-table-wrap`. Compare `android-before-{pit-wall,timing}-1.3.png` with `android-final-{pit-wall,timing}-{1.0,1.3}.png`: complete headings, Timing positions 10–12, and Pit wall examples `+15.802`, `+6.269` and `+50.671` remain readable on one line. Windows `windows-final-{pit-wall,timing}.png` show the original desktop columns with populated data.
- Both final Debug builds: zero warnings/errors. The telemetry and visuals suites passed 355 and 13 tests; the layout check itself was visual, not a unit-test assertion. No physical phone, narrower viewport, or higher text setting was checked. No Track, replay logic, or provider changes in this follow-up.

## 2026-12-12 — Track replay and atlas caption

The old Windows and Android screenshots showed replay cars next to the atlas success message. The view model reported the result of fetching atlas geometry, even though the canvas independently chose the matching replay outline. The visible caption and the canvas description now come from the same replay decision; atlas fetch failures still surface separately. Replay eligibility, GPS loading, and marker rendering did not change.

- Ailoha: Windows desktop (Light) and Pixel 7 emulator (Dark, 1.3×). On each, `*-replay.png` shows `Recorded replay: Yas Marina Circuit Race` and real car markers. Selecting Melbourne through the circuit picker's `SelectedIndex` shows `Circuit atlas · no replay cars` and only the red reference point in `*-atlas.png`. Returning to Yas Marina restored the replay caption in `*-replay-return.json`. On Windows, the tree also confirmed an exact match between the visible caption and the canvas accessibility name in both modes. Native screen-reader output was not checked.
- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\track-caption`. Early Debug commands hit their time limits; the completed runs (`windows-build-direct.log`, `android-build-direct.log`) both report zero warnings/errors. Telemetry: 355 passed; existing Visuals Release assembly: 13 passed. `git diff --check` passed. No provider, deployment, or broader navigation changes.

## 2026-12-12 — Replay shutdown

The Windows-assembly probe holds a replay's first HTTP response until cancellation has been observed, queues a switch and another disposal, then releases the response. Before the fix it failed with `ObjectDisposedException` in `SemaphoreSlim.Release` from `SessionRunner.DisposeAsync`. Moving `Dispose` after `Release` would still race the queued callers. Shutdown now marks the runner closed under its existing gate, drains the replay, and releases the gate so queued calls can observe closure. The private semaphore never exposes its native wait handle and lives with its owner; the replay cancellation source is still disposed. `Start` uses a nonblocking gate attempt so activity recreation cannot restart a closing runner.

- Probe: `.superpowers/debug/timing/TimingProbe.csproj` (`CheckShutdownAsync`), against the matching built Windows app assembly. `probe-red-runtime.log` captures the exception; `probe-green-runtime.log` confirms cancellation and draining, idempotent disposal, denial of the queued switch, no restart, disposal after a settled replay, and the original Timing status assertions. No network used by the probe; it is local, not CI.
- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\replay-shutdown`. Final Windows and Android Debug builds report 0 warnings/errors; 355 telemetry and 13 visuals tests passed. LSP returned a stale buffer (reported errors beyond current EOF); source copies were byte-identical and the actual builds supplied compilation evidence. Ailoha `windows-timing.png` and `android-timing.png` show startup replay populating Timing with 22 recorded Yas Marina cars (Pixel 7 emulator at 1.3×); this is a startup smoke, not a native lifecycle teardown test. No navigation, provider, or deployment changes.

## 2026-12-12 — Results selection acceptance

Ailoha exercised the existing Results screen on native WinUI Debug x64 (Light) and the Pixel 7 clone at 1.3× (Dark). The isolated Debug copies replayed recorded OpenF1 responses extracted from the clone's cache for the actual Abu Dhabi Race, and injected only the targeted empty and 404 responses. No mock results, synthetic telemetry, or fixture code entered the repo. Fixture networking was offline (uncaptured requests were refused); the Results and replay source was byte-identical to the worktree.

| Scenario | Observed on both platforms |
| --- | --- |
| Race | 22 drivers and visible classification rows (`*-race.png`). |
| Qualifying, HTTP 200 `[]` for laps | `no lap data published for that session`; neutral empty view, no old rows or spinner (`*-empty.png`). |
| Practice 1, HTTP 404 for laps | `results not found`, not an unpublished-data explanation; no rows or spinner (`*-not-found.png`). |
| Back to Race | 22 drivers again after both failures (`*-return.json`). |
| Cold launch, season sessions HTTP 200 `[]` | Empty picker, `no sessions published for that season`, no spinner or replay action (`*-cold.png` and Ailoha trees). |

- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\t1-selection`. Android took the More → Results path; both used Ailoha picker-property automation for switching. Screenshots were inspected. `android-requests.log` confirms the HTTP statuses/bodies. Both fixture and restored normal Debug builds reported zero warnings/errors; the normal APK was reinstalled on the clone.
- New follow-up: Android's native Reload tap did not change the cold state or make another request (`android-cold-after-reload.json`, identical `android-requests-after-reload.log`). `ResultsPage`'s toolbar requires a valid picker index and initial load is only kicked off once, so the control cannot recover the empty schedule. This was separate from correctly reporting absence; the subsequent [Reload recovery fix](#2026-12-12--results-reload-recovery) handles it.
- Native TalkBack speech was not verified; the emulator had the service installed but unbound. The iOS compile remains open: no local macOS/Xcode, and the checked-in CI note records an incompatible runner/workload pairing for the previously attempted lane. No workflow, deployment, or product changes.

## 2026-12-12 — Results Reload recovery

The prior Android acceptance supplied the red case: native Reload after a cold empty timetable made no request. The toolbar required a picker selection, and reusing only the first-load path would have read the cached HTTP 200 `[]` for another six hours. Now an explicit Reload without a selection requests fresh season sessions and meetings through the existing OpenF1 gate, resilience pipeline, and cache writer. Initial load and other consumers retain their cache-first behavior. A selected session still reloads only its classification. The picker event owns loading a newly selected default session, avoiding the previous duplicate classification load.

- `PayloadCacheTests.TimetableRefresh_ReplacesCachedAbsenceAndUsesCurrentMeetingMetadata` verifies that ordinary loads reuse the cached absence, explicit reload fetches both calendar endpoints through the real composer/client/SQLite path, and the next ordinary load reuses the successful response. No fallback calls. Telemetry: 356 passed; Visuals: 13 passed; non-MAUI format checks for the two changed projects and `git diff --check` passed.
- Ailoha evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\results-reload`. Native WinUI toolbar invocation and a native touch on the Pixel 7 clone at 1.3× both changed the settled empty Results screen (`*-before.png`) into the actual Abu Dhabi Race classification with 22 recorded drivers (`*-after.png`) without reopening. The Android request log shows the original `200 []`, one new populated sessions read after Reload, and no new timetable read on a subsequent selected-session Reload. On Windows the first recovered frame was scrolled just below the column headers; scrolling to the top restored them (`windows-after-scroll-top.png`).
- Both Debug fixture builds and the restored normal builds had 0 warnings and 0 errors; the normal APK was reinstalled. No replay, route, fallback-order, cache TTL or deployment changes. Native TalkBack was open at this checkpoint and was verified below; iOS still needs a compatible host.

## 2026-12-12 — Native TalkBack acceptance

Used the existing empty-location fixture rebuilt from current sources (Android Debug, zero warnings/errors) on the isolated Pixel 7 clone, Android 16, TalkBack 16.0.0. Ailoha opened Timing for failure A, left it to trigger distinct failure B with the same reason, opened B, and reopened B unchanged. The two `/v1/location` responses were intercepted empty arrays; no telemetry rows were generated or live requests made by the fixture.

| Visit | Native TalkBack speech overlay | Android TTS / audio |
| --- | --- | --- |
| Failure A | `Timing`, then `no GPS positions for that car in the outline window` | Two synthesis requests; one completed failure-length audio playback. |
| Failure B | Same title and exact reason, once again | Two synthesis requests; one completed failure-length playback. The recorded reason matches A (0.996 audio-envelope correlation). |
| Reopen B unchanged | `Timing` only; the failure reason stays visible in the app | One synthesis request; no failure-length playback and no matching phrase in recorded audio. |

- Evidence: `%TEMP%\f1-ui-review.PAlkJSGL\evidence\talkback`, including `timing-talkback.webm` (native emulator recording with audio), `failure-{a,b}-speech.png`, `reopen-title-only.png`, `tts-assertions.log` and `aligned-audio-check.log`. Ailoha trees and screenshots show the same settled reason on all three visits. This is native speech-output evidence, not a human listening or TalkBack gesture-navigation test. The raw continuous WAV collapses timestamp gaps; use `timing-talkback-aligned.wav` for comparisons against the video and device logs.
- Restored the clone's previous disabled TalkBack setting and turned its speech overlay back off, both checked afterward. Reinstalled the normal Debug APK. No product, provider, or workflow code changed. The previous Windows Ailoha visual result still applies; iOS compile remains blocked on a compatible Xcode/workload host.

## 2026-12-12 — T.8 baseline reconciliation

The approved [Weekend and Season plan](../superpowers/plans/2026-12-06-weekend-season-navigation.md) describes the pre-December baseline. The worktree at `94e6241` plus its local changes already has first-sample readiness, immutable failure notifications and drained shutdown in `SessionRunner`; stale-row clearing in Timing; real matching GPS geometry and replay/atlas captions in Track; and cold-retry recovery in standalone Results. Reuse those behaviors, not the older plan's starting assumptions. The §T.1 status contract is implemented and verified on the local targets; iOS still needs a compatible host and is not evidence for the desktop/mobile handoff.

| Approved task | What still needs work |
| --- | --- |
| 1 — replay identity | `SessionRunner` still publishes label, generation, loaded session, failure and snapshot separately. The switch currently resets the store before incrementing generation; Timing's context reads validate only the OpenF1 key, which can repeat. The final store snapshot exists but there is no explicit ended phase or generation-scoped read. Test the first-frame transition, same-key replacement, ended snapshot, failed replacement and shutdown against one coherent read. Keep existing Results/Season readiness semantics as callers move to the new state. |
| 2 — map | Standalone matching replay already draws its own GPS outline. `CircuitMapViewModel.SelectAsync` has no selection identity guarding later outline, winners or photo completions; a failed selection leaves old credits, and photo loading clears provider art set earlier in the same selection. Test the stale-art cases separately, then add a generation-scoped contextual map without an atlas fetch. |
| 3 — Weekend handoff | `SessionRow` carries display values, not the source schedule/slot. `AppShell`/`MauiProgram` currently resolve singleton Results/Timing/Track instances. Keep root state separate from pushed instances and make disposal ownership explicit for temporary pages. Existing Archive and Standings already use native Shell pushes. No reselect or replay request on Results entry. |
| 4 — Season actions | Keep the Jolpica race identity distinct from the OpenF1 key and do not implement this ahead of the Weekend return check. |

Workspace preflight: the current branch has unstaged product and evidence changes from §T.1 and the Ailoha fixes. A clean worktree at HEAD alone is not the verified baseline. Use the existing checkout explicitly, or isolate a copy of the current tracked delta without staging or committing it. No implementation or new native check in this reconciliation.

## 2026-12-13 — PR verification

Re-ran checks before publishing `feature/jolpica-cache-and-fetch-status` against `master`: 356 Telemetry,
13 Visuals, 17 Jolpica Worker and 13 Blacktop policy tests passed. Windows and Android Release builds each
reported zero warnings and errors. The four non-MAUI CI format checks and `git diff --check` passed.
The prior [Ailoha walkthrough](#2026-12-12--ailoha-regression-recheck) and
[TalkBack evidence](#2026-12-12--native-talkback-acceptance) cover the Debug UI; Appium and iOS were not rerun.
The Timing probe and screenshots remain local, as does the generated Wrangler cache. No hosted deployment or
§T.8 implementation in this batch.

## 2026-12-13 — Jolpica staging preflight

[PR #22](https://github.com/aeleftheriadis/F1MauiApp/pull/22) is open. The checked-in Worker config is local-only:
all-zero KV ID, no hostname, no cron. The test smoke entry is for loopback only; do not deploy it. The package
lock pins Wrangler 4.173.1, but this checkout's installed copy reports 4.171.0; use `npm ci` in the deployment
workflow. There is no Worker deployment workflow yet. A staging pipeline needs a separate Worker, KV namespace,
HTTPS hostname and Cloudflare credentials kept in a GitHub environment, never in the app. Keep scheduled upstream
refresh and `JOLPICA_CACHE_ORIGIN` off; follow the [staging and recovery gates](../deploy/jolpica-cache.md).
[Jolpica's terms](https://github.com/jolpica/jolpica-f1/blob/main/TERMS.md) and
[anonymous limits](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md) still specify non-commercial
CC BY-NC-SA 4.0, 4 req/s and 500 req/hour. No Cloudflare resources, secrets or GitHub settings changed.

## 2026-12-13 — Local Worker deploy preflight

Owner requested a first deployment from local Wrangler, with GitHub Actions to follow. Local Cloudflare auth is
active. The existing `blacktop-proxy` has both required secret names and its **current** deployment uses the
checked-in KV ID. The first read incorrectly inspected the oldest deployment; Wrangler returned the entries
oldest-first. Sorting by `created_on` verified the live binding and identified rollback version
`af03a336-2024-4772-96cc-54dab1971834`. For `f1app-jolpica-cache`, deployments returned script-not-found (10007)
and the selected account had no KV namespace with that exact title.

Fresh local check: 13 Blacktop and 17 Jolpica tests passed. Wrangler dry runs packaged both Workers, with
Blacktop at its locked 4.171.0 and an isolated install of Jolpica's locked 4.173.1. Jolpica's dry run confirms
the bundle and binding shape only; the bundled config still has the all-zero local KV placeholder. First hosted
deploy needs a real namespace and `workers.dev` enabled for that Worker, with cron off and the app disconnected.
No Cloudflare writes, CI changes or deployments during this preflight.

## 2026-12-13 — Local Worker deployment

After owner approval, deployed both Workers from the local Cloudflare login and read back 100% traffic on each
new version. The 13 Blacktop and 17 Jolpica local tests and both dry runs passed before deploy.

| Worker | Active version | Hosted verification |
| --- | --- | --- |
| [Blacktop](https://blacktop-proxy.f1mauiapp.workers.dev/health) | `9bbb858c-572f-4543-ae8a-198b5f5232a4` | `/health` → 200; valid timetable route without token → 401. Matching KV and both existing secret bindings verified on the uploaded version before activation. |
| [Jolpica](https://f1app-jolpica-cache.f1mauiapp.workers.dev/v1/2026/calendar) | `b4992281-c10c-47c9-899a-e91b75d1b5d8` | Cold calendar → 404 `cache miss`; POST → 405 with `Allow: GET`; real KV and SQLite Durable Object bound. |

Blacktop was promoted with `versions upload`/`versions deploy` without applying triggers or rotating secrets.
Its prior version `af03a336-2024-4772-96cc-54dab1971834` remains the rollback target. Jolpica's new namespace
is `f1app-jolpica-cache` (look up its ID with `wrangler kv namespace list`). The real deploy config is local in
`%TEMP%/f1-jolpica-wrangler.FjyEdhCY/wrangler.toml`, using the project source and Wrangler 4.173.1 with
`workers_dev = true`, `preview_urls = false`, and `crons = []`. The tracked config retains its local placeholder.
No live upstream check, cron activation, app origin, release, or GitHub Actions changes. Next: use the two
existing deployments in the [CI design](../superpowers/specs/2026-12-13-worker-ci-deployment-design.md).

Read-only recheck: Cloudflare lists exactly one namespace named `f1app-jolpica-cache`, and the active Worker
version above still binds that namespace as `JOLPICA_CACHE`. The public calendar still returns `404 cache miss`.
No duplicate namespace was created or bound.

## 2026-12-13 — Controlled real Jolpica refresh, local only

Ran the production `scheduled`, `runGatedRefresh`, `refreshSnapshots` and Worker read handlers in Node with
isolated in-memory KV and Durable Object adapters and the real anonymous Jolpica endpoint. One run made six
paced GETs with the app user agent: calendar, both standings and rounds 23, 22 and 21. All returned 200 and
the local claim settled with no throttle deadline. The local calendar changed from 404 to 200 (23 rounds);
standings returned 25 drivers and 11 constructors together; three classifications each returned 22 rows.
All five snapshots preserved the original bodies and included attribution headers; none of their public reads
made an upstream call. Snapshot timestamps span 08:35:30–08:35:37 UTC.

At the end of the local rehearsal the hosted calendar still returned `404 cache miss`. This did not prove
Cloudflare egress or hosted recovery.

## 2026-12-13 — Real Jolpica snapshots served from Cloudflare

Confirmed the existing Worker version `b4992281-c10c-47c9-899a-e91b75d1b5d8` was active at 100% and the dedicated
remote namespace was empty. Ran the production snapshot builder locally for one real batch (six GETs, all 200,
no throttle), validated all output using the Worker read handler, and used Wrangler `kv bulk put --remote` with the
existing `JOLPICA_CACHE` binding. Verified exactly five remote keys with original fetch time plus 72 h expiry.
The hosted calendar, standings and classifications for rounds 23, 22 and 21 all returned 200, with payloads matching
the uploaded data and the original attribution headers. POST still returns 405. The calendar expires at
approximately 2026-12-16 08:39 UTC absent a later refresh. Rechecked Jolpica's first-party terms (non-commercial,
CC BY-NC-SA 4.0) and rate limits (4/s, 500/hour anonymous).

This was a one-time seed, not a hosted scheduled run. The seed did not change the code version, cron, Durable
Object state, Blacktop, app or CI.

## 2026-12-13 — Hourly Jolpica cron enabled

Owner requested activation before completing the runbook's recovery rehearsal. Updated only the local deployment
config (`%TEMP%/f1-jolpica-wrangler.FjyEdhCY/wrangler.toml`) and used `wrangler triggers deploy --name f1app-jolpica-cache`.
The preflight diff showed only `0 * * * *` added, and the post-deploy dry run found no differences at 08:42 UTC.
Version `b4992281-c10c-47c9-899a-e91b75d1b5d8` remained at 100%; the public calendar still returned 200 with its
08:39 UTC seed timestamp. App, Blacktop, CI and tracked Wrangler config unchanged. The first expected tick is
09:00 UTC, subject to up to 15 minutes propagation. A tick has not been observed; compare hosted `fetchedAt` with the
seed, and check Cloudflare Cron Events if it does not advance. To pause, set `crons = []` in the same deployment
config and redeploy triggers only. A pause does not clear a pending Durable Object claim; follow the
[recovery runbook](../deploy/jolpica-cache.md#pending-refresh-recovery).

## 2026-12-13 — Worker access policy review

Source review only. Blacktop validates `x-proxy-token` before KV reads or upstream requests on valid data routes;
`/health` is public. The app already permits an operator-supplied gateway token in platform SecureStorage.
The upstream `BLACKTOP_KEY` stays in the Worker. Jolpica's anonymous fetch handler only reads snapshots from KV;
only the scheduled handler enters the refresh gate. The client exposes a build-time HTTPS origin, not a credential.

A key compiled into a distributed MAUI binary cannot prove app identity. A manually provisioned, revocable
credential can restrict the Worker to enrolled callers without shipping a credential. It authenticates possession,
not the app binary. Public anti-abuse limits can protect service capacity but do not deny anonymous access.
Cloudflare's [Worker rate-limiting binding](https://developers.cloudflare.com/workers/runtime-apis/bindings/rate-limit/)
is per location, not a hard global budget. Resolve private enrollment versus public use before modifying either
Worker or the app; do not reuse the upstream provider key or a Cloudflare deploy token for client authentication.

## 2026-12-13 — App identity is required

The owner clarified that both Workers must require proof of **app** identity, not just possession of an enrolled key.
This supersedes the earlier key-only private-alpha proposal. Neither deployment currently enforces app attestation.

- [Play Integrity verdicts](https://developer.android.com/google/play/integrity/verdicts) distinguish app/package and
  signing certificate recognition from Play entitlement. A Play testing track is the first rollout candidate if
  Play distribution is acceptable; validate the real signed alpha before relying on its verdicts.
- If Android must remain sideloaded, investigate hardware-backed [Android Key Attestation](https://developer.android.com/privacy-and-security/security-key-attestation)
  on supported physical devices. The [application ID field](https://source.android.com/docs/security/features/keystore/attestation#attestationapplicationid-schema)
  carries package and signer identity as reported by Android; the server must verify that evidence with trusted boot
  state, device support, certificate trust and revocation, then bind requests to proof of possession of the attested key.
- [Apple App Attest](https://developer.apple.com/documentation/devicecheck/validating-apps-that-connect-to-your-server)
  supports server-verified app identity and signed assertions on supported devices. Windows
  [Device Health Attestation](https://learn.microsoft.com/en-us/windows/security/operating-system-security/system-security/protect-high-value-assets-by-controlling-the-health-of-windows-10-based-devices)
  validates device and measured boot, not the identity of the calling MAUI app. No suitable Windows app-level proof
  is verified for the current desktop distribution.

Require verified, fresh, replay-resistant request evidence or an equivalent sender-bound session, deny by default, and
close alternate HTTP routes before declaring enforcement. Attestation is not a guarantee against automation of a genuine
app; retain abuse controls. The owner chose Google Play for future attestation and explicitly kept current HTTP access
while the design is prepared. The [access design](../superpowers/specs/2026-12-13-worker-access-design.md) separates an
interim Jolpica credential in SecureStorage from the eventual attestation gate. No code, secrets, Worker configuration,
or deployment changed in this review.

## 2026-12-13 — Jolpica private alpha access local implementation

Implemented the approved [private-alpha plan](../superpowers/plans/2026-12-13-jolpica-private-alpha-access.md)
inline in the existing feature checkout, as requested. The Worker checks a bearer key against the SHA-256 digest
allowlist before KV; absent/invalid config denies access. The app stores the operator-issued key in platform
SecureStorage, binds it to the build's HTTPS origin and resets to direct/local data when no Worker snapshot is usable.
The scheduled refresh, Blacktop, live Worker configuration, CI and release settings were not changed.

- RED: three Worker auth checks and two .NET transport regressions failed against the pre-change code. GREEN:
  20/20 Worker tests and 360/360 telemetry tests passed. Telemetry and its tests passed format verification.
- Isolated local Wrangler scheduled smoke: authorized calendar 404 → 200; no-key requests 401 before and after the
  scheduled fill. The fixture fetched no real upstream data. Builds of the Windows Debug and Android Debug test apps
  succeeded with 0 warnings and 0 errors. The C# design-time LSP misresolved debug Ailoha and the new type; the actual
  platform builds and running screens are the verification evidence.
- Windows desktop Ailoha: visited Settings, saved and cleared a dummy key. Inspected `windows-saved.png` and
  `windows-cleared.png` in `%TEMP%/f1-alpha-ui.hC9Wf0rf`. The field was blank after saving; status updated on both actions.
- Android emulator `emulator-5554` Ailoha: same Settings flow with a dummy key. Inspected `android-saved.png` and
  `android-cleared.png` in the same folder. The three controls and status fit without clipping.
- No production credentials were provisioned or used. The device UI runs exercised SecureStorage enrollment, not an
  end-to-end authorized HTTPS snapshot. Authorization/fallback was verified at the isolated Worker and transport layers;
  a private HTTPS candidate and hosted cutover remain open at this checkpoint. No peer agent was dispatched; review was inline.

## 2026-12-13 — Private-alpha HTTPS enrollment rehearsal

With owner approval for staging only, tested `f1app-jolpica-auth-check-3a11e2` on Cloudflare. It used a separate
KV (`e9d0f544004043a5ae547d1ee9b94573`) and Durable Object, `preview_urls = false`, and no cron or custom routes.
Its fixture entry cannot reach upstream. Seeded recorded real calendar, standings and round 23 classification from
read-only GETs to the existing public cache; kept the original response JSON, timestamps, license and 72 h expiry.
Rechecked the provider's noncommercial CC BY-NC-SA 4.0 terms and anonymous limits (4/s, 500/hour).

- Over HTTPS, both staged keys could read; the populated routes matched recorded snapshots and had source and license
  links. Anonymous returned 401; authorized unseeded round 22 returned 404. Wrangler's secret list confirmed
  `JOLPICA_ALPHA_KEY_DIGESTS` was `secret_text`. After removing one digest, that key returned 401 while the other still
  returned 200. No production key was issued or used.
- Windows desktop and Android emulator `emulator-5560`: Debug builds bound to the staging origin succeeded with zero
  warnings and errors. Ailoha inspected Settings and Standings: the accepted key loaded 25 drivers and 11 teams;
  absent, revoked and cleared keys all used the direct path, which displayed `standings unavailable: Forbidden`.
  A separate direct HTTP request with the app's user agent also returned 403. This proves fallback is attempted,
  not that the provider is available. The first emulator rejected installation for lack of space; the second had
  sufficient space and passed without clearing the first device's data.
- Inspected `windows-{no-key,authorized,revoked,cleared}.png` and `android-{no-key,authorized,revoked,cleared}.png`
  under `%TEMP%/f1-jolpica-https.pMGcSI8V`. No bearer values in screenshots. Calendar and classification were checked
  at the HTTP layer only; the staging device run did not cover their screens, stale-age/TalkBack, or Release builds.
- Cleared fixture enrollment on both devices, uploaded an empty allowlist (`e22e330d-c61e-4783-80c7-a62b28be3cd5`),
  and confirmed 503 with either former key or none. Disabled the staging route; its base and all three tested version
  URLs returned 404. Kept the isolated resources; seeded KV entries expire automatically. No live Worker, cron, CI,
  or release configuration changed.
- Read-only live checks: Blacktop health was 200; Jolpica calendar was 200, but at 09:53 UTC still carried the 08:39 UTC
  manual seed timestamp. That is not evidence that cron filled the cache. Investigate Cron Events and direct 403 before
  requesting production cutover. App identity remains out of scope for the API-key rehearsal.

## 2026-12-13 — PR readiness for private-alpha access

[PR #22](https://github.com/aeleftheriadis/F1MauiApp/pull/22) already targets `master`. Its eight successful checks
cover remote head `73e2cfc`, not the uncommitted enrollment change. Fresh local checks: 20 Worker tests and 360
telemetry tests passed; `git diff --check` was clean. Update the existing PR with a scoped commit if authorized;
exclude the local Blacktop observability config, live-probe lock churn and scratch directories. The Worker CI design
is a separate proposal. No commit, push or PR edit was made in this readiness check.

A merge into `master` triggers `release-alpha.yml`, but the repository has no `JOLPICA_CACHE_ORIGIN` variable and
there is no checked-in Worker deploy workflow. Keep the public builds direct-only and wait for CI on the updated
commit before merging. Treat hosted cutover as a separate approval, blocked on the direct 403 and hosted cron evidence.

## 2026-12-13 — Live Jolpica Wrangler config verified without deployment

Created `tools/jolpica-cache/wrangler.live.toml` from the last live config. Wrangler reported
`b4992281-c10c-47c9-899a-e91b75d1b5d8` still active at 100%; the active version's `JOLPICA_CACHE` and `JOLPICA_REFRESH`
bindings and compatibility date match. Wrangler 4.171.0 ran the bundle dry run with a disposable digest-only secrets
file. `triggers deploy --dry-run --show-diff` reported no differences; no cron, hostname or preview changes were made.
The [runbook](../deploy/jolpica-cache.md#private-alpha-access) now has copyable PowerShell issuance, dry-run, deploy,
verification and enrollment steps. The issuance snippet ran on PowerShell 5.1 and wrote only the digest JSON; the
raw test key did not leave that process. No production key, Cloudflare deploy, CI edit, release, commit, or push
was performed during that check. The owner subsequently reported deploying the protected Worker. That report
supersedes the pre-deploy status, but is not evidence of live 401/200 behavior or a scheduled cache fill.

**Post-deploy report:** The owner got `200` with no key, a wrong key, and the valid key on the calendar. Treat the
route as public until verified. The working-tree `src/worker.js` re-exports `src/index.js`, whose guard returns
`401` for missing or unrecognized keys and `503` for missing or invalid configuration before KV. The guard is
still uncommitted locally; deploying a clean checkout or only setting the secret does not deploy this code.
Compare the Cloudflare active version and traffic share with the version printed by the owner's deploy. The previous
anonymous version was `b4992281-c10c-47c9-899a-e91b75d1b5d8`. If a different version is active, inspect its deployed
bundle for `JOLPICA_ALPHA_KEY_DIGESTS` and check for caching if the bundle has the guard.

**Cloudflare deployment check:** Read-only Wrangler `deployments status` and `versions list` against
`tools/jolpica-cache/wrangler.live.toml` found only `b4992281-c10c-47c9-899a-e91b75d1b5d8`, serving 100% in
live deployment `85b46e7a-6b87-426a-9638-6973bbbce26d`. No newer version exists on this Worker to promote.
This accounts for anonymous `200` on the live target; it does not establish where the owner's command deployed.
No Cloudflare changes were made. To replace it, identify the intended newer version or deploy the guarded bundle
with the operator's intended digest allowlist; do not reuse the disposable dry-run digest.

The owner identified `f1app-jolpica-auth-check-3a11e2` as the newer deployment. Read-only Wrangler checks confirmed
its active version is still `e22e330d-c61e-4783-80c7-a62b28be3cd5`, the HTTPS rehearsal teardown version, with
separate staging KV and Durable Object bindings. Trigger comparison matched its disabled hostname, disabled previews,
and empty cron list. The equivalent check on `f1app-jolpica-cache` matched its live hostname and hourly cron.
The dashboard's `production` label refers to the staging Worker's default environment, not the live Jolpica service.
No Cloudflare changes were made. Consolidation needs the owner's choice of which Worker to keep; recommend deploying
the protected production bundle to the canonical hostname with a real allowlist before removing the staging Worker.

**Protected deploy blocked:** The owner chose the live hostname and supplied a digest-only file. The file shape and
bundle guard passed preflight, and the trigger diff was empty. Cloudflare rejected the version upload with `10041`
(`KV namespace not found`) for `d3ebaebfab774f918185a72b6cbda036`. The same account's namespace listing no longer
includes that ID; the only Jolpica-named namespace listed was the staging fixture namespace. Deployment status was
unchanged (`b4992281-c10c-47c9-899a-e91b75d1b5d8` at 100%), and an anonymous calendar GET still returned `200`.
The existing response does not prove that the old namespace can be rebound. No replacement namespace was created,
no staging data was promoted, and no Worker was removed during the failed attempt.

**Protected deploy completed after approval:** Created the dedicated `f1app-jolpica-cache` KV namespace
`eef150f806434773a47cc53fe93fb824`, updated the live config, and deployed the guarded bundle and owner-provided
allowlist. Cloudflare reports `3fe7877e-81cf-49b0-8c0e-7ad7fc03ceff` at 100% with the new KV binding, original
Durable Object namespace and secret binding. The post-deploy trigger diff was empty. Live calendar GETs with
no key and an unrecognized 43-character key both returned `401` with `WWW-Authenticate: Bearer`. The replacement
namespace listed zero keys. The raw key was not used by the agent; the owner still needs to verify it. Scheduled
fill and valid-key `200` are open. The old version is inactive in history; the disabled rehearsal Worker is intact.

The owner then reported `404` using the enrollment key on the calendar route. The guard precedes the snapshot lookup,
so this result is consistent with accepted authorization and a cache miss. The replacement production KV still listed
zero keys at 10:56 UTC, before the next hourly tick at 11:00 UTC. No manual refresh or staging removal was performed.

## 2026-12-13 — Jolpica Worker CI runtime compatibility

PR #22 [CI run 49101946436](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/49101946436) failed four
Worker tests with `Uint8Array.toHex is not a function` on Node 24.22.3. The pre-push suite ran on Node 26.15.0,
so the result was accurate for that runtime but missed CI compatibility. Reproduced all four failures locally on
Node 24.24.0, then replaced `.toHex()` with portable lowercase, zero-padded hex encoding of the same SHA-256
bytes. All 20 Worker tests passed on the exact CI version (24.22.3) and on 26.15.0. No workflow change or live redeploy.
GitHub reran the Worker suite successfully at `1ef071d`; PR #22 merged as `3463ad8`.

## 2026-12-13 — Worker CI branch and baseline

Created `feature/worker-ci-deploy` from merged `master` in the current checkout at the owner's request, leaving
unrelated local Blacktop config, lockfile, and scratch changes untouched. On Node 24.22.3, the Jolpica npm suite
passed 20/20. Blacktop's npm script `node --test test/` failed with `MODULE_NOT_FOUND` before running assertions;
`node --test tools/blacktop-proxy/test/policy.test.js` passed all 13. The existing suite is viable without a bump.
Wrangler's `versions upload` help confirms `--dry-run`, `--keep-vars`, and additive secrets behavior. The revised
[design](../superpowers/specs/2026-12-13-worker-ci-deployment-design.md) uses upload, binding inspection and version
promotion to preserve triggers. No workflow, runtime config, app, or hosted resource was changed in this step.

**Implementation:** Blacktop's npm script now discovers 13 tests on Node 24.22.3; its standalone PR workflow avoids
reformatting the unchanged `ci.yml`. Jolpica's 20 tests and 17 deployment fixtures pass on that runtime. Actionlint
1.7.12 passed on all three workflow files. Clean scratch installs resolved Wrangler 4.171.0 (Blacktop) and 4.173.1
(Jolpica); both `versions upload --dry-run` calls passed against the checked-in production configs. The deploy adapter
checks runtime binding names/types and production KV/DO identity before promotion. The owner reported adding two
runtime secrets to GitHub; none of the workflows reference them. Provider keys remain outside the app. No hosted
dispatch, GitHub environment or secret change, release, commit, or push was performed in that implementation step.

## 2026-12-13 — Android settings after reinstall

The checked-in Android manifest sets `allowBackup="true"` without custom backup rules. Ordinary MAUI preferences
(such as the Blacktop gateway URL and app toggles) may return if [Android Auto Backup](https://developer.android.com/guide/topics/data/autobackup)
restores an eligible backup. The Blacktop token and Jolpica enrollment key use [MAUI SecureStorage](https://learn.microsoft.com/dotnet/maui/platform-integration/storage/secure-storage?view=net-maui-10.0);
restored encrypted values cannot be relied on after uninstall, so keep the original credentials available for
re-entry. An in-place update with the same package ID and signing key avoids uninstalling. This is based on the
source and platform docs, not an uninstall test on the user's device.

## 2026-12-13 — Jolpica production refresh and observability

After the owner corrected the Cloudflare allowlist, the canonical Worker returned anonymous `401` and enrolled
`404 cache miss`; the new production KV still held no current-season keys. The 16:00 UTC cron tail reported a
successful invocation and three upstream fetch failures from the refresh handler. Direct Jolpica from this
machine returned `200` and passed the calendar validator. The upstream exception types were not captured; the
stored-logs API returned `403` with the available Wrangler session. Step 2 still requires an enrolled `200` with a
fresh scheduled `fetchedAt`.

The owner enabled Workers Logs in the dashboard. Read-only script settings confirmed persisted invocation logs
at 100% and tracing disabled. The local deployment config captured those log settings; the private build PR leaves
reader config unchanged. On Node
24.22.3, the lockfile's Wrangler 4.173.1 parsed the configuration and the CI version-upload dry run passed. An
upload payload check showed that observability is absent from version metadata; the same Wrangler's `versions
 deploy` syncs `config.observability` separately as non-versioned settings. No live promotion from this change.
The owner requested GitHub Actions for private packages, not local builds. `F1MauiApp` is public, so its workflow
logs and artifact metadata are not private. The separate workflow uploads only `age` ciphertext and never publishes
an alpha release. Its preflight receives one dedicated environment secret and exports a separate encrypted file;
neither publish job receives the key. Node 24.22.3 tests, actionlint 1.7.12 and an age 1.4.0 fixture round trip passed
locally. No real app package or enrollment-key artifact was built or uploaded.

At 17:33 UTC, the live calendar rejected anonymous access with `401`; enrolled calendar and standings both returned
`404 cache miss`. The key reached the authorized read path; no fresh scheduled data can be verified. The GitHub
repository's environment list had no `private-alpha` entry, and its repository variables had no age recipient.
At that checkpoint, Steps 2–5 remained open. No live deploy, manual refresh, GitHub dispatch, or device change.

## 2026-12-18 — Private alpha Release acceptance

The [scheduled Actions fill](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50185143173) was observed on
the protected reader. The [branch-scoped build](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50237431386)
passed with an acceptance-only freshness exception. Downloaded three ciphertext files and decrypted locally.

The approved allowlist update retained the Windows digest and added the Android digest. Cloudflare module hashes
and runtime settings matched across versions; triggers were unchanged. The live Standings endpoint returned `401`
anonymously and `200` for both device keys with `fetchedAt` `2026-12-18T08:23:05.038Z`.

Native Android UI Automator and Windows UI Automation showed 25 drivers and 11 teams. The acceptance operator
inspected `android-standings.png` and `windows-standings-recheck.png` from the local run folder. Release does not
include Ailoha. Android was an isolated API 36 emulator; the existing installation was not changed. Reinstall,
TalkBack and the other app screens were not exercised in this acceptance.

