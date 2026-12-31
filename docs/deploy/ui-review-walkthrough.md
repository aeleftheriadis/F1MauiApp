# Repeatable UI review walkthrough

Use this after any user-visible change. A build or one platform is not a UI gate.

## Capture roots

- Screenshots and trees: `%TEMP%\f1-review-current\` (latest evidence; earlier passes used `f1-design-review` / `f1-ux-2026-12-19`; not committed).
- Android emulator: AVD `pixel_7_-_api_36_0`, device `emulator-5562`.
- Windows Debug exe: `src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe`.

## Start

```bash
# Android: build/install Debug with the agent, then forward it
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -t:Install
adb -s emulator-5562 forward tcp:9233 tcp:9233

# Android screenshots (agent on 9233)
"$HOME/.ailoha/bin/ailoha.exe" --platform android --agent-port 9233 ui screenshot --output out.png

# Windows: launch Debug exe, then use its agent port (11233 when free, otherwise the log line says which)
src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe &
"$HOME/.ailoha/bin/ailoha.exe" --platform maui --agent-port 11233 ui screenshot --output out.png
```

## Screens to capture

Windows and Android, both themes:

1. Shell tabs: Season, Pit wall, Archive, Paddock, More.
2. More/desktop destinations: Weekend, Results, Strategy, Track, Compare, Timing, Facts, News, Settings,
   Report a problem; Race picker (**Change race**); Facts children (Standings, Pit stops, Regulations);
   Archive race detail.
3. States: loading, populated, empty/unavailable, replay ended/paused, and a race replacement.
4. Text/input: light and dark, 1.3× Android text, narrow phone width, Windows keyboard focus and held-pressed
   buttons where supported.

## Contextual replay and Back

- Capture the origin before opening a child: save the screenshot plus tree with the race/session action ID and
  whether it is visible or focused. After each Back, wait for the transition to settle and capture the parent again;
  the tree may still list the inactive page. On Android emulator, native Back is `adb -s <device> shell input keyevent 4`.
- From Weekend, open a completed session, request replay and visit Timing and Map separately. Confirm the
  recorded session matches on both; Back from each should return to Results, then Back again to the source row.
  Compare the viewport before and after. On Windows, Tab to `results.replay.map`, press Enter, then invoke native Back
  once. Read the UI Automation focused element and the link's `HasKeyboardFocus` without forcing focus. Compare the
  link bounds before and after. [Sample run](../agent/findings.md#2026-12-31--windows-results-replay-map-back-focus).
  Keyboard focus does not establish a Narrator or TalkBack announcement.
- From Season, open Race Detail, return, then replay two published rounds. Capture the `timing.session` label
  and visible rows; an unavailable recording must not keep the previous race’s rows. An HTTP 403 with no calendar
  is a blocked Season route, not a pass. Do not substitute atlas or invented data.
- To verify Windows Season Back with published 2026 calendar data, use Ailoha `ui navigate //season`,
  `ui focus season.details.R02`, and `ui prop get season.details.R02 IsFocused`. Tap that action, verify the
  Chinese GP detail, then `ui navigate --back`. After Season settles, require `IsFocused=True` on the same
  action and compare its `windowBounds` from `ui hittest` and the visible rows in the before/after screenshots.
  Switch to Pit wall and back to Season, then open a race from Archive, go Back to Archive and return to Season.
  Neither unrelated journey should refocus the Season action. This check is Windows keyboard focus, not speech.
  [Red/green and Android findings](../agent/findings.md#2026-12-22--windows-season-detail-back-keyboard-focus).
- With a contextual Replay Timing or Replay Map still open, use **Change race** and select another published
  race. The picker should return to that same child. Verify **Replay replaced** and no old rows or map outline/markers.
  Back to the old Results and open its other replay link; it must also reject the old generation. Back to Weekend
  should then show the newly selected race. If Android Season has no calendar, use Weekend and the shared race
  picker for the two-race scenario. Record the Season route as blocked separately.
- For a future Season round, capture the row and scope the network trace to its detail action. Check the visible
  reason and zero detail requests, not zero unrelated background traffic. If there are no published future rows,
  record the provider limitation; do not inject a calendar into the UI.
- If a Back action preserves the viewport but not keyboard focus, reselect the visible origin action to continue.
  That is a manual fallback, not an accessibility pass. Record native focus/speech separately.
- Example captures: [2026-12-21 Windows and Android evidence](../agent/findings.md#2026-12-21--contextual-navigation-residual-evidence).

## Review

Apply `frontend-design-review` Mode 1 (Frictionless, Quality Craft, Trustworthy). Record blocking/major/minor with
platform, scenario, screenshot path, file/line and fix. Fix blocking/major, then rerun the affected screens on both
platforms.

## Smoke and performance

```bash
# Smoke lanes use xUnit + Appium now
F1APP_UDID=emulator-5562 dotnet test tests/F1App.UITests.Android/F1App.UITests.Android.csproj --filter "FullyQualifiedName~SmokeTests"
F1APP_EXE=.../win-x64/F1App.App.exe dotnet test tests/F1App.UITests.Windows/F1App.UITests.Windows.csproj --filter "FullyQualifiedName~SmokeTests"

# Benchmarks (short job, never a wall-clock gate)
cd benchmarks/F1App.Benchmarks
dotnet run -c Release --filter '*' --job short --exporters markdown json
```

Compare the result with [BASELINE.md](../../benchmarks/F1App.Benchmarks/BASELINE.md); update the baseline when an
intentional change moves a number.

Record the exact command and `Passed/Failed/Skipped`; mark a lane blocked if the emulator, Appium server, unlocked
desktop or `F1APP_EXE` is missing. Never substitute a build for a UI pass.
