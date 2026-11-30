# Research: why switching the theme kills the process on a real phone but survives on the emulator

Date: 2026-11-29 · Repo: `C:/projects/F1MauiApp` · Read-only pass; no code changed, no build, no device.

**Method / limits.** Every repo claim below was read from the file named, at the line named. I could not
build or run Android here (`docs/plan.md` §7: no SDK build-tools on this machine), I had no shell, so no
repo-wide grep — "no other caller exists" claims are marked unverified. MAUI internal behaviour is read from
`dotnet/maui` `main` (fetched today), while this repo pins `Microsoft.Maui.Controls` **11.0.10**
(`Directory.Packages.props`); a servicing release of the same line, but the exact handler source in 11.0.10 was
not readable from here.

---

## Summary

The most likely cause is not the theme change and not activity recreation: it is a **rebuild of Settings'
content that runs synchronously inside the open Android `Picker` dialog's own click listener**, disposing the
native picker (and the dialog's host view) while MAUI's listener still has code to run on them — an
unhandled managed exception on the main looper, which Android turns into process death. The dispatcher
deferral in `Themes.Apply` already prevents that for Light↔Dark, but **not** for a switch to
"Follow system": `Application.UserAppTheme` raises `RequestedThemeChanged` synchronously, and
`Themes.Initialize`'s handler calls `Changed` inline from it (`Themes.cs:68-74`), so that one path rebuilds
under the picker exactly as before. The claim that `ConfigChanges.UiMode` rules out activity recreation is
**supported**, not wrong — with two caveats recorded below.

---

## 1. The claim in the brief, checked

**"`MainActivity` declares `ConfigChanges.UiMode`, so an activity recreation on UI-mode change should not be
the trigger." — Supported.**

Direct evidence:

- `src/F1App.App/Platforms/Android/MainActivity.cs:6` is a single-line `[Activity(...)]` attribute whose
  `ConfigurationChanges` includes `ConfigChanges.UiMode` (alongside `ScreenSize | Orientation |
  ScreenLayout | SmallestScreenSize | Density`), with `LaunchMode = LaunchMode.SingleTop`. Verified by reading
  the file.
- Microsoft's own documentation states the flag is **required** for theme changes to be observed in-process
  on Android ("To respond to theme changes on Android your `MainActivity` class must include the
  `ConfigChanges.UiMode` flag"), and MAUI's project template ships it.
- `Application.UserAppTheme` on Android does **not** touch `AppCompatDelegate`. In `dotnet/maui`
  `src/Controls/src/Core/Application/Application.cs`, the setter only calls `TriggerThemeChangedActual()`, and
  that method's only platform hook is `#if WINDOWS OnRequestedThemeChangedPlatform(newTheme)`. There is no
  Android branch. So the app itself never asks AppCompat to change night mode, and therefore never triggers
  AppCompat's "recreate the activity" path (which it skips anyway for activities that declare `uiMode`).
- A community PR that *would* have made MAUI recreate the activity on every dark-mode change
  (dotnet/maui #15449) was **closed unmerged** with the maintainer's reason: "Recreating the activity when the
  theme changes is not what we want to do."
- Behavioural corroboration: dotnet/maui #8437 (verified by the team on Android 12) shows that a
  `Picker`'s *native* dialog background does not update when the theme is changed through the API — because
  MAUI changes no native theme at all. The cost of that is cosmetic here (every colour is set in C#), and it
  means there is nothing on the native side that needs a recreation to take effect.

Caveats I could not close:

1. `ConfigChanges.UiMode` only covers an OS-initiated `uiMode` change. A device/OEM could still restart the
   activity or the process for its own reasons (theme overlay, memory, "Don't keep activities"). Nothing in
   the code would show that; only logcat would.
2. `ConfigChanges` here omits `Locale`, `LayoutDirection` and `FontScale`. A theme change does not change
   those, so this is a note, not a suspect.

---

## 2. Ranked candidate causes

Ranking is by "how much of the observed evidence it explains with the least unverified assumption".

### #1 (most likely) — the rebuild runs inside the Picker dialog's click listener, and MAUI then touches the
picker it just disposed

**(a) Exact code path.**

1. Tapping the theme `Picker` opens a Material `AlertDialog` with a single-choice list — `dotnet/maui`
   `src/Core/src/Handlers/Picker/PickerHandler.Android.cs`, `OnClick` → `new MaterialAlertDialogBuilder(Context)`
   → `SetSingleChoiceItems(...)` → `_dialog.Show()`.
2. The item click runs MAUI's listener, whose order is exactly (same file, `OnClick`):
   ```csharp
   var selectedIndex = e.Which;
   VirtualView.SelectedIndex = selectedIndex;        // (i) the binding fires here
   base.PlatformView?.UpdatePicker(VirtualView);      // (iii) after the rebuild
   _dialog?.Dismiss();                               // (iv)
   ```
3. (i) writes `Picker.SelectedIndex`, which is bound two-way to `SettingsViewModel.ThemeIndex`
   (`SettingsPage.cs:51` binds `Picker.SelectedIndexProperty` to `nameof(SettingsViewModel.ThemeIndex)`,
   `BindingMode.TwoWay`; the picker itself is created at `SettingsPage.cs:42-50`).
4. `SettingsViewModel.ThemeIndex` setter (`SettingsViewModel.cs:109-122`) validates and calls
   `Themes.Apply((ThemeMode)value)` at `SettingsViewModel.cs:119` — i.e. **inside** the dialog listener.
5. `Themes.Apply` (`Themes.cs:115`) sets `_mode` (119), persists (121), then assigns
   `application.UserAppTheme` (126). MAUI's `UserAppTheme` setter immediately calls
   `TriggerThemeChangedActual()`, which raises `Application.RequestedThemeChanged` **synchronously**.
6. `Themes.Initialize` subscribed to that event at `Themes.cs:68-74`, and its body calls
   `Changed?.Invoke(null, EventArgs.Empty)` **inline** at `Themes.cs:72` whenever `IsOverridden` is false
   (`Themes.cs:49`). So for a switch whose new mode is **System**, the rebuild happens right here — still
   inside the dialog listener, one call frame below step 2.
7. Every page that is subscribed rebuilds: `Themes.RebuildOnChange` registers
   `EventHandler onChanged = (_, _) => page.Content = build();` (`Themes.cs:93`), subscribed on `Loaded`
   (`Themes.cs:96`) and removed on `Unloaded` (`Themes.cs:107`). Settings subscribes at `SettingsPage.cs:23`.
   Assigning `Content` discards the whole old tree — including the `Picker` whose dialog is open and whose
   listener is on the stack.
8. Control returns to step 2's line (iii) and (iv). Whatever is left of the old picker is now used from a
   callback that MAUI considers finished with: `UpdatePicker` on the removed native view, and a
   `_dialog?.Dismiss()` whose window host has been detached. Both are documented crash shapes:
   * a disposed .NET-for-Android peer → `ObjectDisposedException` / `System.ArgumentException: 'jobject' must
     not be IntPtr.Zero`; there is a published stack of exactly this shape ending in
     `IDialogInterfaceOnClickListenerImplementor.OnClick` → `Dialog.Dismiss()`;
   * a dialog dismissed after its host view was removed → `IllegalArgumentException: View=… not attached to
     window manager` (thrown from `WindowManagerGlobal.findViewLocked`).
9. An exception thrown inside a Java callback on the main looper becomes an *Android* throwable; .NET for
   Android raises `AndroidEnvironment.UnhandledExceptionRaiser` — which this repo now hooks at
   `Diagnostics.cs:57-60` (writes `CRASH … android main thread`). The handler does not set `Handled`, so the
   process still dies; Android's documented behaviour is to terminate the process and show the "keeps
   stopping" dialog. That is "the app closes".

**Why it is device-specific.** Not because the code differs but because the *window* differs:

- **The deferral only covers part of the switch set.** Light↔Dark sets `_mode` to Light/Dark first, so
  `IsOverridden` is true (`Themes.cs:49`) and the nested handler at `Themes.cs:70` does nothing; only the
  deferred invoke at `Themes.cs:140-142` fires — after the dialog listener has returned, so the rebuild is
  safe. Switching to **System** is the one path that still rebuilds inline (step 6). Whether the user's phone
  crashed therefore depends on **which option was tapped and what the phone's OS theme was**:
  `RequestedThemeChanged` only fires if the effective theme actually changes (MAUI guards on
  `newTheme == _lastAppTheme` in `TriggerThemeChangedActual`), i.e. the inline path fires only when
  "Follow system" resolves to a theme different from the one currently forced. If the emulator's system theme
  happened to match the previous pick every time, the emulator never took the inline path — the same code,
  different state.
- **Timing.** Steps 7-8 are a race. On a fast emulator the rebuild may land far enough from the listener, or
  the exception may surface as the picker getting wedged instead of fatal — which is precisely the emulator
  symptom the code comment records at `Themes.cs:136-137` ("a picker that no longer opens after two
  switches").
- **Debug vs Release.** The emulator run is almost certainly the Debug build (the dev agent is `#if DEBUG`,
  `MauiProgram.cs`), while a phone install may be Release — different JIT/AOT timing, different trim, and a
  debugger that can absorb what would otherwise be fatal.
- **API level / picker implementation.** This repo targets `net11.0-android` with MAUI 11, which has a
  separate **Material 3** Picker handler (dotnet/maui #33668, merged 2026-02-28, "net11"). Two handler
  implementations exist depending on theme/API, so dialog creation and dismissal ordering can differ between
  an Android 16 emulator and an older phone. Unverified from here.

**(b) Smallest experiment that distinguishes it.**

> On the **emulator**: set the emulator's system theme to the *opposite* of the mode currently forced in the
> app (e.g. app forced Dark, emulator set to Light), then pick **"Follow system"** in Settings.

Prediction if #1 is right: the emulator now fails too (crash or a wedged picker), and repeatedly picking
Light↔Dark never fails. Second half of the same experiment: with the app open on Settings, change the
*phone's/emulator's* system theme from quick settings (**no picker open**) — if that survives every time, the
dialog callback, not the rebuild itself, is the differentiator.

A second, cheaper discriminator needing no debugger: **after the crash, does the app come back in the new
theme?** `Preferences.Set` runs at `Themes.cs:121`, before any rebuild, so a new-theme relaunch means the crash
was after `Apply` (this candidate); an old-theme relaunch means it died earlier, inside the picker binding.

### #2 — two rebuilds per switch, the second on a tree that is already torn down

**(a) Code path.** `Themes.Apply` can raise `Changed` twice for one tap: once inline (step 6 above) and once
from `MainThread.BeginInvokeOnMainThread` (`Themes.cs:140-142`). The second rebuild builds a *fresh* tree while
the first tree's handlers may still be mid-teardown, and it also rebuilds pages that the first rebuild already
replaced. Note also the `else` branch at `Themes.cs:144-147`, which invokes `Changed` inline from a non-main
thread — not today's path (the picker is on the main thread) but the same hazard if `Apply` is ever called from
`Task.Run`.

**(b) Why device-specific.** Second-order version of #1: identical code, different interleaving; a slow device
makes the double rebuild overlap teardown more often.

**(c) Experiment.** Temporarily log one line at the top of `Themes.Apply` and one at the top of
`Themes.cs:93`'s handler (`Diagnostics.Write("THEME", null, $"apply {mode}")` /
`$"rebuild {page.GetType().Name}"`), then read `files/logs/app.log` with
`adb shell run-as org.f1telemetry.companion cat files/logs/app.log`. One "apply" with two "rebuild" lines
confirms the double raise; the crash should fall between the two.

### #3 — a stale subscription rebuilds a page whose native peers are gone

**(a) Code path.** `RebuildOnChange` subscribes on `Loaded` and unsubscribes on `Unloaded`
(`Themes.cs:96`, `Themes.cs:107`); the remarks at `Themes.cs:78-90` name this exact failure family ("touch a
view whose native peer is gone"). If Android does not raise `Unloaded` for a page that was navigated away from
or popped, that page keeps rebuilding forever — a `Transient` page such as `PaddockPage`
(`MauiProgram.cs` registers `AddTransient<PaddockPage>()` and `AddTransient<PaddockViewModel>()`) creates a
**new** subscription per instance, and `A11y.WatchStatus` adds another one that is never removed
(`PaddockPage.cs:50`, `A11y.cs:34`).

**(b) Why device-specific.** Whether `Shell` raises `Unloaded` on tab switch/pop is platform- and
version-dependent; on the emulator the page set visited may differ from the phone's.

**(c) Experiment.** Same log line as #2, printing `page.GetType().Name`; if a page other than `SettingsPage`
rebuilds (or rebuilds after it was left), this is live. Independent check: visit Paddock → back → Settings →
switch theme.

### #4 — an OS/OEM-initiated activity restart (the recreation hypothesis, kept alive only by what I cannot see)

**(a) Code path.** None in this repo — this is the absence of one: `MainActivity.cs:6` declares `UiMode`, and
MAUI never calls `AppCompatDelegate` (see §1). A restart here would have to come from the platform.

**(b) Why device-specific.** This is *the* device-specific hypothesis: OEM skins (theme overlays), "Don't keep
activities" in Developer options, or a low-memory restart of a backgrounded app would all look like "the app
closes or restarts", with the theme persisted (`Themes.cs:121`) and re-applied on the next start
(`App.cs:19` → `Themes.Initialize` → `Themes.cs:64`).

**(c) Experiment.** `adb logcat -v time | grep -E "ActivityTaskManager|ActivityManager|MainActivity|Displayed"`
while reproducing. A second `Displayed org.f1telemetry.companion/…MainActivity` line — or an
`ActivityTaskManager: … relaunch`/`onCreate` after the tap — points here. No such line, plus a
`FATAL EXCEPTION: main` in the same window, points at #1.

### #5 — `Surfaces.Detach` and re-parented controls during a rebuild

**(a) Code path.** `SettingsPage.BuildContent` (`SettingsPage.cs:27`) creates **every** control fresh — the
picker at `SettingsPage.cs:42`, the switches, the entries — and keeps no view fields, so nothing is
re-parented: for the Settings page **ruled out**. `PaddockPage` is the page that does reuse views
(`_portrait`, `_noPhoto`, `_carCard` at `PaddockPage.cs:10-12`), and it detaches all three at the top of
`BuildContent` (`PaddockPage.cs:187`, using `Surfaces.Detach`, `Surfaces.cs:139`). `ArchivePage` has no reused
view fields. So the *known* offenders are guarded; `Surfaces.cs:130-138` records why the guard exists (WinUI
`COMException 0x800F1000`, and "on the paths that do not catch it the process dies with no managed trace").

**(b) Why device-specific.** Not really — this family is layout/handler corruption that reproduces on any
platform, which is why it was caught on WinUI first. Low likelihood for this bug.

**(c) Experiment.** If it were this, a Light↔Dark switch would also crash (no dialog involvement). #1's
experiment already answers it. Cannot exclude repo-wide that some page has a fourth reused control I did not
read — no grep on this machine.

### #6 — `Handler` disposal while other native views are still dispatching (the general family)

**(a) Code path.** `page.Content = build()` (`Themes.cs:93`) tears down and re-creates the whole tree of
whichever pages are subscribed. The picker (above) is one instance. Others: `ArchivePage` holds a
`CollectionView` + `RefreshView` and two `Picker`s (`ArchivePage.cs:72` `BuildContent`, decade picker at
`ArchivePage.cs:87`); `TrackMapPage` draws through SkiaSharp (`MauiProgram.cs` `UseSkiaSharp()` +
`PackageReference SkiaSharp.Views.Maui.Controls`). A rebuild that disconnects an `SKCanvasView` handler
mid-draw or a `CollectionView` adapter mid-scroll is the same "native peer gone while dispatching" shape.

**(b) Why device-specific.** For SkiaSharp it genuinely would be: GPU/driver and draw timing differ per
device, and a native crash there leaves a tombstone rather than a managed stack.

**(c) Experiment.** `adb logcat` distinguishes them: a `FATAL EXCEPTION: main` with managed frames naming
`MauiPicker`/`PickerHandler` = #1; a `SIGSEGV`/`SIGABRT` with `libmonosgen-2.0.so`/`libSkiaSharp.so` in a
tombstone = this family. Also `adb logcat -b crash` shows the raw Java/Kotlin fatal block either way.

### #7 — `A11y.WatchStatus` subscriptions doubling per rebuild — **ruled out**

**(a) Code path.** `A11y.WatchStatus` is called once per page **instance**, from the constructor, never from
`BuildContent`: `SettingsPage.cs:24`, `PaddockPage.cs:50`, `ArchivePage.cs:35`. `BuildContent` does not touch
it, so a theme rebuild adds no subscriber. `A11y.cs:34` subscribes to the view model's `PropertyChanged`, and
`A11y.cs:23` is the signature. The announce itself is wrapped in `try/catch` and logged
(`A11y.cs`, the `Diagnostics.Write("A11Y", …)` call), so it cannot kill the process even on failure. The
residual is not doubling but accumulation across *transient page instances* (see #3).

**(b)** Not device-specific in the way that matters: it would produce a slow leak, not an instant crash.

**(c) Experiment.** Not needed; if you want the number, count `SettingsViewModel` `PropertyChanged` handlers
via a log line in `WatchStatus`.

### #8 — MAUI's known `UserAppTheme` behaviour on Android

Direct evidence, from `dotnet/maui` `Application.cs` (fetched today):

- `UserAppTheme` setter → `TriggerThemeChangedActual()` only. No native call on Android (the only platform
  hook is `#if WINDOWS`).
- `TriggerThemeChangedActual` raises the event **synchronously** on the calling thread, guarded by
  `_themeChangedFiring` and by `newTheme == _lastAppTheme`.
- `RequestedTheme` returns `UserAppTheme` when set, else `PlatformAppTheme`; `PlatformAppTheme` is set from
  `AppInfo.RequestedTheme` in the constructor and on `IApplication.ThemeChanged()`.

Two known-framework issues were considered and are **not** this app's situation:

- dotnet/maui #5848 ("App Crash From Multiple Theme Switches", fixed in 6.0.300-rc3) was a global
  `WeakEventManager` in **`AppThemeBinding`**, crashing on repeated switches. This app has no XAML resource
  dictionary to swap (`Themes.cs:21-24` says so) and I found `App.cs` with no `App.xaml` beside it, so
  `AppThemeBinding` is not in play. (Unverified repo-wide — no grep.)
- dotnet/maui #15723 (Android platform theme not updating automatically) is about *system* theme changes
  reaching MAUI; the `ConfigChanges.UiMode` declaration here is the documented remedy, and the emulator
  behaviour (theme applies, page rebuilds) says it works.

What *is* the app's situation is the synchronous raise: it converts "a control's own event" into "page
rebuild" through a path the deferral at `Themes.cs:134-142` does not cover. That is finding #1, and it is the
one MAUI behaviour that matters here.

---

## 3. What I could rule out from code, and what I could not

**Ruled out (code-level):**

- `A11y.WatchStatus` doubling on rebuild (#7): subscription is per page instance, in the constructor, and the
  announce is exception-guarded.
- Re-parenting of reused controls **on the Settings page**: it reuses no view.
- MAUI initiating an activity recreation on `UserAppTheme`: no Android branch exists in
  `TriggerThemeChangedActual`, and the PR that would have added one was rejected.
- A crash *before* `Apply` runs: nothing between the picker's binding and `Themes.Apply` can throw —
  the setter is three lines (`SettingsViewModel.cs:112-122`).

**Not ruled out:**

- OEM/OS-initiated activity restart (#4). Needs logcat.
- Which `Picker` handler runs on the phone (legacy vs Material 3) and how 11.0.10's
  `PickerHandler.Android.cs` orders `UpdatePicker` against `Dismiss` — I read `main`, not 11.0.10.
- Whether the phone build is Debug or Release.
- Whether `Unloaded` reliably fires on Android Shell tab switches/pops (#3).
- Any `Themes.Apply` caller other than `SettingsViewModel.ThemeIndex` (no grep). `Themes.Initialize`
  (`Themes.cs:64`) also calls it, at start-up, before the `RequestedThemeChanged` subscription exists
  (`Themes.cs:68`) — so start-up cannot take the inline path.

---

## 4. Safest fix for the most likely cause

**One change, three lines, in `Themes.Initialize`:** send the `RequestedThemeChanged` rebuild through the same
dispatcher deferral that `Apply` already uses, so `Changed` can never be raised synchronously from a control's
own callback:

```csharp
// Themes.cs:68-74 — same reason as Apply's deferral: this fires synchronously from the UserAppTheme
// assignment inside the Picker's own SelectedIndexChanged, so an inline rebuild disposes the picker
// while its dialog listener is still running.
application.RequestedThemeChanged += (_, _) =>
{
    if (IsOverridden)
    {
        return;
    }

    MainThread.BeginInvokeOnMainThread(() => Changed?.Invoke(null, EventArgs.Empty));
};
```

Why this is the safe one, not just the small one: it removes the *only* remaining path where `page.Content` is
assigned from inside a native control callback, and it does not change what the user sees (one rebuild, same
turn). It also fixes the system-theme-change-while-a-picker-is-open case for free.

**Structure fix, if you want the class of bug gone:** replace the theme `Picker` with three segment buttons —
the app already has that idiom (`ArchivePage.Segment()`), it removes the dialog, and it removes the
rebuild-under-a-dialog race entirely. Bigger diff; do it second, or instead if the picker→button change is
acceptable for a 3-way choice.

**Do not** "fix" this by making `Changed` fire once and inline, or by rebuilding only the colours: both
re-introduce the crash.

**Regression check (the "one small test"):** the honest check for this is #1's experiment, not a unit test —
`Themes` lives in the MAUI head (`src/F1App.App`) and `MainThread.BeginInvokeOnMainThread` needs a dispatcher.
If a test project does reference the app head (I could not list the test projects from this machine), the
assertion to add is: *`Apply` returns without `Changed` having been invoked, for all three modes, with
`RequestedThemeChanged` replayed synchronously mid-call.*

---

## 5. Verifying it on a device

1. **Reproduce with the state that matters.** Set the phone's system theme opposite to the forced mode, then
   pick "Follow system". Then repeat with Light↔Dark ten times. This is the discriminator, and it is the
   experiment that should be run on the emulator first (§2 #1) because it is free.
2. **Read the app's own log.** `Diagnostics.Initialize` writes to `<AppDataDirectory>/logs/app.log`
   (`Diagnostics.cs:43-45`); on Android that is
   `/data/user/0/org.f1telemetry.companion/files/logs/app.log` (`ApplicationId` in `src/F1App.App/F1App.App.csproj`).
   With a debuggable build:
   `adb shell run-as org.f1telemetry.companion cat files/logs/app.log`. The Android hook at
   `Diagnostics.cs:57-60` writes `CRASH … android main thread` with the exception — that line is the whole
   point of the hook, and it was added because the `AppDomain` hook (`Diagnostics.cs:50-51`) does not fire for
   a UI-event exception. Look for `ObjectDisposedException`, `jobject must not be IntPtr.Zero`, or
   `View=… not attached to window manager` with `MauiPicker`/`PickerHandler` frames.
3. **Read logcat for the shape, not just the message.**
   `adb logcat -b crash -v time` and `adb logcat -v time | grep -E "FATAL EXCEPTION|AndroidRuntime|MonoDroid|DOTNET"`.
   Managed fatal with picker frames → #1. Native tombstone (`SIGSEGV`, `libSkiaSharp`, `libmonosgen`) → #6.
   A second `Displayed …/MainActivity` with no `FATAL EXCEPTION` → #4 (a restart, not a crash).
4. **Note the hook does not swallow the crash.** The `UnhandledExceptionRaiser` handler
   (`Diagnostics.cs:57-60`) writes the file but never sets `args.Handled`, so the process still dies. That is
   deliberate — the log is the artefact, not a rescue — but it means "app closed" is expected even when the
   log is complete.
5. **Sentry is almost certainly off** on a local build (no `SentryDsn` injected, `MauiProgram.cs`
   `BuildMetadata.Read("SentryDsn", …)`), so `app.log` is the only trace. Do not wait for a dashboard event.
6. **Two facts that cost the user nothing to report** and narrow the list immediately: which of the three
   options was tapped when it died; and whether the app comes back in the new theme or the old one (§2 #1).

---

## Contradictions

- **The code comment vs the code.** `Themes.cs:134-139` says the dispatcher deferral "is the fix for a crash"
  and that inline raising "takes the process down". The deferral is real, but the inline raise still exists at
  `Themes.cs:72` (via `RequestedThemeChanged`), so the comment overstates the fix's coverage. This is the
  single most useful contradiction in the tree.
- **The brief vs the code.** The brief says `Apply` "raises `Changed`" synchronously from the setter. As of
  this file, it does not — except through the `RequestedThemeChanged` path above and the off-main-thread
  `else` branch (`Themes.cs:144-147`).
- **The repo's own note vs reproducibility.** `Diagnostics.cs:54-56` records that the theme-switch crash of
  2026-11-29 "became unreproducible anywhere except the phone it happened on". I found no second, independent
  statement of the emulator behaviour: `Themes.cs:136-137` claims "a picker that no longer opens after two
  switches" on the emulator, which is an observation I cannot check from here and which no code explains.

## Missing evidence

- The Android version and OEM of the phone, and whether the phone build was Debug or Release.
- The stack trace. Everything above ranks mechanisms; only `app.log`/logcat can name one.
- Which option (Light / Dark / Follow system) was tapped when the process died.
- Whether `Shell` raises `Unloaded` on Android tab switch/pop in MAUI 11.0.10 (needed for #3).
- The exact `PickerHandler.Android.cs` in 11.0.10 (I read `main`). Check
  `~/.nuget/packages/microsoft.maui.core/11.0.10` — not readable from this machine.
- Whether any other code calls `Themes.Apply` (no grep available).
- Which test projects exist and whether any references the MAUI head.

## Sources

- Kept: `dotnet/maui` `src/Controls/src/Core/Application/Application.cs` (raw `main`) — the `UserAppTheme`
  setter, `TriggerThemeChangedActual`, and the absence of an Android platform hook. Primary evidence for §1
  and #8.
- Kept: `dotnet/maui` `src/Core/src/Handlers/Picker/PickerHandler.Android.cs` (raw `main`) — the exact listener
  order `SelectedIndex → UpdatePicker → Dialog.Dismiss`, plus `DisconnectHandler` dismissing `_dialog`.
  Primary evidence for #1.
- Kept: `dotnet/maui` PR #15449 (closed unmerged) — maintainer: "Recreating the activity when the theme
  changes is not what we want to do."
- Kept: Microsoft Learn, *Respond to system theme changes* — `ConfigChanges.UiMode` is required on Android.
- Kept: `dotnet/maui` #8437 — verified: a Picker's native dialog background does not update on an API-driven
  theme change, i.e. MAUI changes no native theme on Android.
- Kept: Android Developers, *Crashes* — an unhandled exception terminates the process and shows the
  "app has stopped" dialog.
- Kept: Microsoft Learn, `AndroidEnvironment.UnhandledExceptionRaiser` — "Occurs when translating a managed
  exception into an Android throwable" (why the repo's hook catches what `AppDomain.UnhandledException`
  missed).
- Kept: Stack Overflow, `System.ArgumentException: 'jobject' must not be IntPtr.Zero` with
  `IDialogInterfaceOnClickListenerImplementor.OnClick` → `Dialog.Dismiss()` — a real stack of the exact
  shape #1 predicts.
- Kept: Android source `WindowManagerGlobal.findViewLocked` — source of "View=… not attached to window
  manager", the second failure shape inside the same listener.
- Kept: `dotnet/maui` #5848 "App Crash From Multiple Theme Switches" (fixed 6.0.300-rc3) — checked and
  excluded: it is an `AppThemeBinding`/`WeakEventManager` issue and this app binds no theme resources.
- Kept: `dotnet/maui` PR #33668 (Material 3 Picker handler, net11, merged 2026-02-28) — evidence that two
  picker handler implementations exist for this target, i.e. a plausible API-level difference between
  emulator and phone.
- Deprioritized: dotnet/maui discussion #28432 ("Setting UserAppTheme leads to crash") — a freeze while
  swapping `MergedDictionaries`, a different mechanism, no repro details.
- Deprioritized: dotnet/maui #15723, #21503, #34911 — theme/status-bar/`SetAppThemeColor` issues in other
  code paths than this app's.
- Deprioritized: generic "View not attached to window manager" Q&As — kept only as corroboration, the
  Android source is the citation.

## Next steps

1. Run the §2-#1 experiment on the emulator (opposite system theme, then "Follow system"). It costs minutes
   and either localises the bug or kills the leading hypothesis.
2. Apply the three-line deferral in `Themes.Initialize`; re-run the same experiment.
3. If the phone still dies, take `app.log` and `logcat -b crash` off it — with the hook already in place, one
   reproduction should name the mechanism.

---

# Outcome, 2026-11-29: the ranking above was wrong, and measurement said so

The pass above ranked "the rebuild runs inside the Picker dialog's click listener" first. **That was not the cause.**
It was a good hypothesis — the stack that reproduced it (`PickerHandler.OnClick` → `Picker.set_SelectedIndex` →
`BindingExpression.ApplyCore` → `TargetInvocationException`) is real and reproducible — but it describes *where the
exception surfaced*, not what threw.

## What actually happened

Reproduced on the emulator by forcing the app to Dark, setting the OS theme to Light, and then picking "Follow system"
(a switch that must resolve to a different theme, which is why Light↔Dark never failed for anyone). With a logcat line
added to `AndroidEnvironment.UnhandledExceptionRaiser` — a Java proxy hides everything under a
`TargetInvocationException` — the managed exception appeared at once:

```
Java.Lang.IllegalStateException: The specified child already has a parent. You must call removeView() on the child's parent first.
  at Android.Views.ViewGroup.AddView(View)
  at Microsoft.Maui.Handlers.LayoutHandler.SetVirtualView(IView)
  at Microsoft.Maui.Handlers.BorderHandler.UpdateContent(IBorderHandler)
  ...
```

**The Season hub re-parented its hero image on every rebuild.** `_heroArt` was a field, and each `BuildContent` put it
inside a *new* `Border` without detaching it from the old one. A theme change rebuilds every page that is loaded, so if
Season had been visited (it is the first tab — the user had certainly visited it) the rebuild threw, the throw came out
through the binding, and Android killed the process. It looked device-specific because it depended on which pages had
been visited and on whether the switch resolved to a different theme at all.

The fix is one line of the rule this codebase already uses everywhere else: `Surfaces.Detach(_heroArtFrame)` before the
frame is rebuilt, exactly as `PitWallPage` does with `_heroArt`.

Verified afterwards: three consecutive switches (Light → Dark → Follow system) with the OS theme opposite, no crash,
same process id, and the app comes back in the new theme with Season rendering correctly
(`docs/deploy/phone-pass/107-theme-light.jpg`, `108-season-after-theme.jpg`).

## What survived from the pass, and what did not

| Claim | Verdict |
| --- | --- |
| `ConfigChanges.UiMode` rules out activity recreation | **Holds.** No recreation was observed; the process died from a managed exception. |
| The rebuild runs inside the dialog listener | **True but not causal.** `Themes.RaiseChanged` now defers through `DispatchDelayed` for safety; the crash survived that change twice. |
| `Application.UserAppTheme` raises `RequestedThemeChanged` synchronously, so `Themes.Apply`'s deferral missed one path | **Holds, and was real**: that path now defers too. It made no difference to the crash. |
| A disposed peer / "not attached to window manager" from the dialog | **Did not occur.** |
| Device-specific timing or OEM skin | **Not the explanation.** The difference was state: which page was loaded, and whether "Follow system" resolved to a different theme. |

## The durable lesson

The pass's value was not its top-ranked hypothesis; it was the one-line experiment that discriminated between
hypotheses, and the logcat hook that turned a `JavaProxyThrowable` into a readable managed exception. **A crash whose
stack says `BindingExpression.ApplyCore` is telling you a setter threw — the bug is in the setter's callee, not in the
binding.**

