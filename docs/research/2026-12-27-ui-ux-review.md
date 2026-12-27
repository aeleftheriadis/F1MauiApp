# UI/UX review and research — 2026-12-27

**Feature**: Spec Kit 005 (`specs/005-ui-ux-review/`). Research and findings only; no product code changed.

## Method

- **Android:** Debug APK (`org.f1telemetry.companion`, master at `0.4.6` build) on `emulator-5554`, 1080×2400 at
  420 dpi (2.625× density), current cached data (2026 season, Abu Dhabi R23, 1161 archive races, 60 news
  headlines once loaded on Windows). Captured light and dark themes (`Settings → App theme`), system
  permission dialog dismissed. Navigation driven with `uiautomator dump` + `adb input tap`; captures with
  `adb exec-out screencap`. Loading/error states captured where the network produced them.
- **Windows:** Debug exe (`net11.0-windows10.0.19041.0/win-x64`, `F1APP_DATA_DIR` temp isolation), window
  1424×745 at 96 dpi, dark system theme (the only theme captured on Windows this pass). Navigation via the
  Shell flyout + group tabs with UI Automation (`Open Navigation` → group → tab); captures via Ailoha agent
  (`ui screenshot --agent-port 11233`).
- **Evidence:** screenshots in `%TEMP%\f1-review-2026-12-27\` (not committed, per the walkthrough convention):
  `android-01-season.png` … `android-20-racepicker.png`, `win-01-launch.png` … `win-21-settings.png`, plus
  `android-12-facts-populated.png` (error state), `android-12c-standings.png`, `android-12d-pitstops.png`,
  `android-12e-regulations.png`, `android-14b-theme-picker.png`, `android-15-settings-dark.png`,
  `android-17-season-dark.png`, `android-18-pitwall-dark.png`, `android-19-racedetail.png`.
- **Not verified this pass:** native TalkBack/Narrator speech (linked open item), Gate B comprehension, Android
  1.3× text scale, Windows light theme, iOS (blocked without macOS), Android News populated (network refused
  during the walk; loading capture only). Windows Shell tab bar went out of sync after Ailoha direct route
  navigation (`//settings` then flyout); not reproduced from a clean normal navigation, logged as a possible
  follow-up, not counted as a confirmed defect.
- **Heuristics:** frictionless insight-to-action, quality craft, trustworthy building (existing walkthrough),
  plus hierarchy, reading order, typography, contrast, target size, state feedback, density, copy and
  cross-platform parity. Measurements: Android touch targets from `uiautomator` bounds; Windows element
  rectangles and text heights from UI Automation; palette contrast contract from `Palette.cs` (documented
  ≥4.5:1 text contrast in both themes).

## Research summary (cited)

| Topic | Finding used here | Source |
| --- | --- | --- |
| Contrast | Text must meet 4.5:1 (3:1 large); the app's palettes already document 4.5:1 compliance, so contrast is not the primary gap | [WCAG 2.2 SC 1.4.3](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) |
| Colour alone | Colour must not be the only means of distinguishing information; use shape/text/pattern too | [WCAG 2.2 SC 1.4.1](https://www.w3.org/WAI/WCAG22/Understanding/use-of-color.html) |
| Target size | AA minimum is 24×24 CSS px; Material's default target is 48×48 dp; Windows/tablet pointers benefit from 44–48 px | [WCAG 2.5.8](https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum), [Material 3 structure](https://m3.material.io/foundations/designing/structure), [Material 3 density](https://m3.material.io/foundations/layout/grids-spacing/density) |
| Windows type | Minimum 14 px semibold / 12 px regular; caption 12/16, body 14/20, body large 18/24; sentence case for UI text | [Microsoft Learn: Typography in Windows](https://learn.microsoft.com/en-us/windows/apps/design/style/typography) |
| Response times | >1 s needs visible progress; >10 s needs a percent-done/absolute-work indicator and a way to interrupt | [NN/g: Response Times](https://www.nngroup.com/articles/response-times-3-important-limits/) |
| Mobile tables | Columns must stay legible; sticky headers, locked left column, horizontal-scroll cues, subset controls and accordions make wide tables usable on phones | [NN/g: Mobile Tables](https://www.nngroup.com/articles/mobile-tables/) |
| Progressive disclosure | Defer secondary options/explanations so the primary task stays visible by default | [NN/g: Progressive Disclosure](https://www.nngroup.com/articles/progressive-disclosure/) |
| Material type roles | Use a clear display/headline/title/body/label hierarchy instead of ad-hoc sizes | [Material 3: Typography](https://m3.material.io/styles/typography/applying-type) |

## Per-screen findings

Severity: **P0** = blocks the main task or misleads; **P1** = clear usability/accessibility cost; **P2** = polish.

| Screen | Android observations | Windows observations | Severity | Evidence |
| --- | --- | --- | --- | --- |
| **Season** | Hero photo takes ~30% of the viewport before the calendar; `2026` picker is a full-width bordered box with no chevron/label (looks like an editable field); "SEASON COMPLETE" in red reads as an error; every row repeats two equal-weight buttons; ghost "no further rounds scheduled" sits under the tab bar; status/meta in 11–13 sp monospace; rows ~150 px tall | Two-column calendar + selected-race card works well and uses the width; year dropdown is still 1400 px wide; metadata ~10–11 px; R04 clipped at the window bottom; tab bar only shows the group's tabs (Live: Pit wall/Season) | P1 | `android-01-season.png`, `android-17-season-dark.png`, `win-12-season.png` |
| **Pit wall** | 360 px hero image + repeated race title ("Yas Marina Circuit Race" twice) + weather + long truncated flag lines before the table; bottom section chips (TIMING/FOCUS/NEWS/MEDIA) overlay the fifth table row; compact table is actually good, but team stripes have no legend; `DRS` empty and `THR 0% BRK` cryptic | Hero stretched to 1424×96 strip; table occupies ~400 px of 1424; four section buttons stretched to 349 px each; tiny 10–11 px text; `Replay ended` red | P1 | `android-02-pitwall.png`, `android-18-pitwall-dark.png`, `win-11-pitwall.png` |
| **Archive** | Large vertical gap (~100 px) between the count and first row; `2026` repeated on every row; search placeholder truncated (`winner…`); `ALL` dropdown squeezed beside search; good readable list rows otherwise; F1DB attribution visible | Two-column layout (race list left, records right) is the best adaptive example in the app; search is 1300 px wide with `ALL` far right; metadata ~10 px; records panel lacks a divider/heading separation; winner red | P1/P2 | `android-03-archive.png`, `win-flyout2.png` |
| **Paddock** | **Correction 2026-12-27:** there was one dossier and a roster list below it, not 22 stacked dossiers; the defect is that the dossier came first on phone, so the driver picker/roster sat below a full dossier, 3-line methodology paragraphs and a large portrait; prose in 11–12 sp; bottom content cut by tab bar | Master-detail: driver list left, one dossier right — much better; selected driver had no obvious highlight; portrait area was a large empty block; methodology text ~9 px; footer tiny | P0 (Android) / P1 (Windows) | `android-04-paddock.png`, `win-19-paddock.png` |
| **More (phone only)** | Clean grouped list (`THIS RACE / THE LAP / RECORDS / ELSEWHERE`), rows 48 dp (meets target), good hierarchy; group vocabulary differs from Windows flyout (`Live / Championship / Circuit / People / Media`) | Desktop uses the flyout groups instead of More; same destinations under different names/order → two mental models | P1 | `android-05-more.png`, `win-flyout.png` |
| **Weekend** | Giant lowercase "weekend complete" (~44 sp) acts as page title, with a large empty gap below; each session card repeats a full-width "View session results" button; sticky "Refresh timetable" bar overlaps/cuts the next card; 3 sessions visible per screen | Cards stretched to 1400 px with the button at the left; same giant lowercase heading; Refresh full-width 1400 px; 10–11 px meta | P1 | `android-06-weekend.png`, `win-13-weekend.png` |
| **Results** | Rank clipped for two-digit positions: rows 10/11 render as `0 BEA` / `1 COL` behind the colour stripe; OFFICIAL wraps to 2 lines (points + places jargon unexplained); phone shows only P/DRV/BEST LAP/GAP/OFFICIAL, omitting S1–S3, TYRE, PIT that Windows shows, with no cue/expansion; toolbar back + title + Change race + Reload crowded | Rich compact table with S1/S2/S3, TYRE, PIT (better data parity with desktop); table uses ~half the window; 11 px text; Session picker and Replay button 1400 px wide; title repeated below app bar | P0 | `android-07-results.png`, `win-14-results.png` |
| **Strategy** | Good stint-bar concept; bars have no lap axis/ticks and no x-scale; labels below each bar repeat the same data and often wrap to 2 lines; adjacent same-compound segments are ambiguous; session picker looks like a text field | Bars occupy only the left third of 1424 px, 9–10 px labels; session dropdown 1400 px; row height 44 px | P1 | `android-08-strategy.png`, `win-15-strategy.png` |
| **Track** | Circuit outline clear; all car markers are clustered at the start/finish and their 3-letter labels overlap into an unreadable blob; no position numbers/leader lines/collision avoidance; "Circuit atlas" button between header and map; large empty canvas | Wider map with an info card on the right (good adaptation); same marker/label collision and tiny markers; status `Replay ended` duplicated | P0 (marker legibility) | `android-09-track.png`, `win-16-track.png` |
| **Compare** | Clear speed traces; driver pickers are unlabeled bordered boxes (no Left/Right labels, no chevrons/swatch); colour mapping (red/green) only in a tiny footer; no y-axis speed labels, x-axis only `0` and `30s`; red/green pair fails colour-only distinction | `Left car`/`Right car` labels present (parity gap); same missing y-axis values; legend only in 10 px footer; pickers and chart stretch full width; red/green only | P0 (accessibility) / P1 | `android-10-compare.png`, `win-17-compare.png` |
| **Timing** | Readable table; `#` column is car ID (explained only in a 12 sp subtitle) while Results `P` is position; status box + title + helper + weather + truncated flag lines consume the top third; `THR 100%` green/`0% BRK` red needs legend; DRS mostly empty | Table confined to ~350 px of 1424 px, massive empty right side; separators under only the first column; 10–11 px; same verbose header | P1 | `android-11-timing.png`, `win-18-timing.png` |
| **Facts** (+ Standings, Pit stops, Regulations) | Champions loading skeleton is good (shows progress card). Error state shows raw `facts unreachable: HttpRequestException` with no reason/retry button on the empty page. Standings is the cleanest phone screen (readable rows ~44 dp, good hierarchy) though `STANDINGS` duplicates the title and "What if? (simulated)" is as prominent as the main content. Pit stops / Regulations loading are a blank page with a tiny bottom-left `· reading race 3 of 23` / `· reading the FIA regulations library` | Populated champions list reads well; rows very wide with tiny 10 px metadata; same verbose methodology-free layout; toolbar has Change race + Refresh + overflow; Windows Facts loads cached data where Android failed | P0 (raw exception) / P1 | `android-12-facts.png`, `android-12-facts-populated.png`, `android-12b-facts-menu.png`, `android-12c-standings.png`, `android-12d-pitstops.png`, `android-12e-regulations.png`, `win-10-facts.png` |
| **News** | Loading state is a blank screen with `· fetching feeds` bottom-left; headline list not reached on Android (network); `Change race` in toolbar has no relation to news | Populated 60-headline list is clean and scannable; rows stretch 1400 px (long lines, far right ages); source/age 9–10 px; Change race unrelated | P1 (loading + scope) | `android-13-news.png`, `win-20-news.png` |
| **Settings** | Theme picker is a full-width box; switches are red when ON (red reads destructive) and reminders show ON while permission is not granted (contradictory state); three long explanatory paragraphs (developer prose) dominate; Gateway field clipped under tab bar; `Change race` in toolbar | Theme dropdown + labelled sections work; toggles 40×40 px (<44 px touch guidance); copy stretches 1400 px lines; same irrelevant Change race; `Test live feed` 1392 px wide | P1 | `android-14-settings.png`, `android-15-settings-dark.png`, `win-21-settings.png` |
| **Race detail** | Title `Race` in app bar + race name H1; row meta wraps to 2–3 lines (team · status · laps · points) making rows tall; toolbar back/title/Change race/Circuit crowded; footer 10 px | Not captured in this pass (same page exists on Windows) | P2 | `android-19-racedetail.png` |

## Cross-cutting findings

1. **Two typography scales, neither enforced.** Android mixes 11–13 sp monospace for metadata/captions with
   15–18 sp sans titles; Windows renders many labels at ~10–11 px, below Microsoft's 14 px semibold / 12 px
   regular minimum and the 14/20 body ramp. Monospace is also used for long sentences, not just numbers.
2. **Desktop adaptation is partial.** Paddock, Season, Archive and Track use the width well (two columns);
   Results, Timing, Strategy, Weekend, News, Settings and the shared pickers/buttons stay phone-stretched to
   1392 px, often leaving half the window empty or stretching a control across it. No content max-width or
   desktop density step exists.
3. **Colour does too much alone.** Compare traces are distinguished only by red vs green (a poor pair for
   common colour-vision deficiencies); team stripes and tyre chips lack a legend; ON switches are red; status
   colours (red "SEASON COMPLETE", yellow "DONE" in dark, orange in light) change meaning across themes.
   The palette's contrast contract itself is documented and met (`Palette.cs`).
4. **Hierarchy and copy are inverted.** Status lines become giant headings ("weekend complete"), page titles
   are duplicated by uppercase eyebrows, and methodology definitions sit in the primary reading flow instead of
   behind a disclosure. Developer-facing prose appears in Settings and Paddock.
5. **Loading and error feedback is inconsistent.** Facts has a good skeleton; Pit stops/Regulations/News show
   an empty page with a tiny bottom-left progress string for 10–30 s of work; Facts surfaces a raw exception
   type. No `retry` button is adjacent to the error.
6. **Selectors do not look selectable.** Year, session, theme and driver pickers are full-width bordered boxes
   with no chevron or label on Android; Compare on Android drops the `Left car`/`Right car` labels Windows has.
7. **Context bleeds across screens.** `Change race` appears on Archive, Facts, News and Settings where the
   screen is not race-scoped; on Android it competes with Refresh and overflow in a 5-item toolbar.
8. **Phone vs desktop mental models differ.** Phone More groups are `This race / The lap / Records / Elsewhere`;
   Windows flyout groups are `Live / Championship / Circuit / People / Media`, even though `AppShell.Secondary`
   documents one grouped list. The screens themselves are mostly the same, so the difference is needless.
9. **Touch targets are mostly good.** Android buttons/rows measured 126 px = 48 dp and bottom tabs 147 px =
   56 dp (meets Material 48 dp and WCAG 2.5.8); Windows tabs are 44 px and toggles 40 px (below 44–48 px for
   touch use). No keyboard/automation check of focus order was done here; Windows keyboard focus has open
   evidence in `docs/agent/tasks.md`.
10. **Data parity gaps.** Desktop Results shows S1–S3/TYRE/PIT that Android omits without a cue; Compare loses
    Left/Right labels on Android; Paddock loses the master-detail selector on Android.

## Prioritised recommendations (no code changed)

Ordered by user impact; each can become its own Spec Kit feature. Estimated effort: S (<1 day), M (1–3 days), L (>3 days).

| # | Priority | Recommendation | Evidence & sources | Effort / impact |
| --- | --- | --- | --- | --- |
| R1 | P0 | **Fix data-loss defects in tables:** reserve width for two-digit ranks so `10`/`11` never clip in Results; give phone Results a deliberate column strategy (row expand or horizontal-scroll cue with locked first column) and show the missing S1–S3/TYRE/PIT data | `android-07-results.png`, `win-14-results.png`; NN/g Mobile Tables (sticky/left column, scroll cues, subset controls); WCAG 1.4.1 if colour is the only cue | S–M / high |
| R2 | P0 | **Map provider failures to readable reasons** everywhere (replace `facts unreachable: HttpRequestException` with the provider/HTTP reason and a retry action) | `android-12-facts-populated.png`; same class fixed for OpenF1 in PR #64 | S / high (trust) |
| R3 | P0 | **Make Compare/Track/Strategy readable for everyone:** give Compare traces distinct patterns/markers plus colour and move the legend next to the pickers; add y-axis speed values and x-axis ticks; cluster/offset Track markers with numbers/leader lines; add a lap axis/ticks to Strategy bars; label `Left car`/`Right car` on Android | `android-10-compare.png`, `win-17-compare.png`, `android-09-track.png`, `android-08-strategy.png`; WCAG 1.4.1 use of colour; WCAG 1.4.3 contrast | M / high |
| R4 | P0 | **Paddock master-detail on Android**: put a compact driver selector above the dossier (the roster list remains below), highlight the selected row on desktop, and put the calculation definitions behind a disclosure ("How this is calculated") — corrected: the screen already had one dossier + roster, the selector was just below the fold | `android-04-paddock.png`, `win-19-paddock.png`; NN/g progressive disclosure | M / high |
| R5 | P1 | **Define type and density tokens per platform:** enforce a 12 px/12 sp caption floor and 14 px/14–16 sp body minimum (Windows ramp 12/16, 14/20, 18/24); use monospace only for numeric data; cap reading width and stop stretching single controls to 1392 px; give tables/charts multi-column or max-width desktop layouts | `win-11/13/14/15/18/21`, `android-03/06/07/11`; Microsoft typography; Material 3 typography; NN/g Response Times for density trade-offs | M–L / high |
| R6 | P1 | **Unify loading and empty/error states:** replace blank-screen bottom status strings in Pit stops, Regulations and News with a visible in-card progress indicator + absolute progress (`reading race 3 of 23` kept, moved into view), skeleton rows where the shape is known, and a retry button beside errors | `android-12d`, `android-12e`, `android-13`, `android-12-facts-populated`; NN/g 1 s/10 s rule and progress indicators | S–M / high |
| R7 | P1 | **Reduce hierarchy noise and context bleed:** one page heading (drop duplicate uppercase eyebrows), demote status text (`weekend complete`, `SEASON COMPLETE`) to a chip/badge and sentence case, show `Change race` only on race-scoped screens or rename it as the global selected race, move secondary toolbar actions into overflow, remove repeated `Replay ended · <session>` blocks | `android-01/02/05/06/12c/14`, `win-12/13/14/21`; Microsoft sentence-case guidance; NN/g progressive disclosure | M / medium |
| R8 | P1 | **Unify navigation vocabulary and labels across phone and desktop:** one set of group names for More and flyout (`This race / The lap / Records / Elsewhere`), consistent `Left car`/`Right car` labels, `CAR` instead of `#` where it is a car ID, clear selectors with labels, chevrons and 48 dp/44 px minimum targets | `AppShell.cs` comment vs flyout labels; `android-05-more.png` vs `win-flyout.png`; Material 48 dp; WCAG 2.5.8 | S–M / medium |
| R9 | P2 | **Tighten screen-specific layouts:** Season hero smaller on phone so the calendar is primary; Archive remove the count gap and drop repeated year; Weekend session cards as compact two-column grid on desktop; Settings switches use neutral ON colour and disable reminders clearly when permission is missing; Race Detail meta in one line or a compact grid | `android-01/03/06/14/19`, `win-12/13/21` | S–M / medium |
| R10 | P2 | **Close the verification gaps found here:** re-check Windows Shell tab sync after direct route/navigation; capture Windows light theme and Android 1.3× text scale; verify Android News populated; native speech stays linked, not blocking | limitations above; `docs/deploy/ui-review-walkthrough.md` | S / quality |

## Suggested follow-up split

- **Spec 006 — Table correctness & mobile data parity** (R1, R2, R6 parts touching tables).
- **Spec 007 — Chart & colour accessibility** (R3, colour semantics part of R9).
- **Spec 008 — Progressive disclosure & copy diet** (R4, R7).
- **Spec 009 — Design tokens & desktop density** (R5, R8).
- **Spec 010 — Loading/error state consistency** (R6, R2).


## Fixes applied — 2026-12-27 (owner request "Fix everything")

All R1–R10 items were implemented on branch `005-ui-ux-review`; evidence screenshots in
`%TEMP%\f1-review-2026-12-27-fixed\`.

| Item | Implemented | Verification |
| --- | --- | --- |
| R1 | Results rank now has its own column after a separate 4dp team-rule column (two-digit ranks no longer clip); phone rows show S1–S3, tyre, pit and official result on a labelled second line, main columns stay single-line; desktop header controls capped to 520dp left-aligned and Reload moved to overflow | `android-fix-02-results.png`, `android-fix-02b-results-lower.png` (ranks 16–22 fully visible), `win-fix-03-results.png`; managed check `ResultsPhoneDetailKeepsSectorTyrePitColumns` 40/40 |
| R2 | New `FetchStatus.DescribeException` maps network failures to plain reasons (`request timed out`, `provider returned HTTP n`, `provider unreachable (network error)`, `unexpected failure`); all 45 App exception-type statuses replaced | `FetchStatusTests` 13/13; Telemetry 534/534 |
| R3 | Compare: explicit Left/Right labels on both platforms, legend beside pickers (solid red / dashed cyan), y-axis 0–360 speed labels, mid x tick, dashed right trace, density-scaled margins, duplicate footer removed; Track: labels drawn after all markers, 42-slot collision spiral with leader lines, label pills, larger text; Strategy: compound legend, lap axis (Lap 1 / mid / Lap 29), full-width bars on desktop | `android-fix-04-compare.png`, `win-fix-04-compare.png`, `android-fix-06-track.png`, `android-fix-05-strategy.png`, `win-fix-05-strategy.png`; Visuals 27/27 (compare golden updated) |
| R4 | Paddock: phone driver picker above the dossier (#1 · NOR shown), desktop selected-row highlight, calculation definitions behind "How this is calculated" toggle, portrait 150→120dp phone; corrected report claim | `android-fix-03-paddock.png`, `win-fix-06-paddock.png` |
| R5 | Raw 9/10px labels replaced with caption token; desktop pickers/buttons capped left instead of stretched/centred; Settings column capped to 760dp left-aligned; Strategy bars use full desktop width; Paddock/Results/Compare/Strategy/Season selectors capped | `win-fix-03/04/05/08`, `win-fix-11-season-light.png` |
| R6 | News, Pit stops and Regulations show a card loading placeholder with the live progress text (no more blank bottom-status page); News has an explicit empty state; Pit stops gained a Refresh toolbar item; raw error mapping (R2) | placeholders compiled/verified by build; Android News loaded populated this run (`android-fix-09-news-loading.png` was populated rather than loading), so a fresh post-fix blank-state capture remains open |
| R7 | Weekend status is a sentence-case badge, race title is the H1; neutral `SEASON COMPLETE`; duplicate uppercase headings removed from Standings/Pit stops/Regulations; `Change race` only on race-scoped screens (absent on Archive, Facts, Standings, Pit stops, Regulations, News, Settings, Report, Facts detail pages) | `android-fix-01-season.png`, `win-fix-08-settings.png`, `win-fix-09-archive.png`; Windows UIA shows no Change race on Settings/Archive/Facts |
| R8 | Windows flyout groups now match phone vocabulary: Live (primary four) + This race / The lap / Records / Elsewhere; Compare labels on both platforms; Results/Strategy/Season selectors compact; Race Detail Circuit moved to overflow | `win-fix-02-flyout.png`, UIA list shows Live / This race / The lap / Records / Elsewhere |
| R9 | Season phone hero 118→84dp; year picker compact; Archive empty on-this-day header removed and repeated year hidden for consecutive rows; Settings switches use teal ON, reminders switch reflects permission off while status explains; Race Detail name column auto width | `android-fix-01-season.png`, `win-fix-11-season-light.png`, `android-fix-07-settings.png` |
| R10 | Windows light theme captured (Season, Settings); Android 1.3× text scale smoke-checked on Season/Results; Android News populated; Windows flyout navigation re-tested across groups; Windows Shell tab sync remained consistent in the clean flyout run | `win-fix-10-settings-light.png`, `win-fix-11-season-light.png`, `android-fix-10-season-13x.png`, `android-fix-11-results-13x.png` |

Remaining unverified: native TalkBack/Narrator speech, Gate B, iOS (still blocked), and whether 1.3× text scale clips any other
screen not smoke-checked (Season/Results checked; detail line reaches the edge but wraps).
