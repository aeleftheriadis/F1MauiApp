# Spec: Session notifications

Status: implemented (Android code + automated checks); Android permission/status paths partially exercised 2026-12-25; device delivery/restore/exact-alarm and Windows Ailoha open
Owner: human
Created: 2026-12-19

## Decisions (2026-12-25)

- **Platform scope:** Android is the implemented platform. Windows desktop notifications are **unsupported** in this
  unpackaged build (`WindowsPackageType=None`); the Windows and other non-Android targets use
  `UnsupportedSessionNotificationScheduler`, which returns a plain unsupported status and keeps the Settings switch
  disabled. No iOS implementation was written on this host; iOS and other targets compile against the same
  unsupported fallback.
- **Opt-in placement:** Settings gets a **SESSION REMINDERS** section with an explicit switch, a plain status line and a
  screen-reader description that names the setting and its current state. It reads the shared loaded
  `RaceSelectionService` timetable (the same one the Weekend hub uses), so turning it on never fetches a timetable
  itself and never schedules anything not published there.
- **Scheduling rule:** a pure MAUI-free `SessionReminderCalculator` in `F1App.Domain` computes `Start - 15 minutes`,
  skips unknown start, cancelled, already-started and in-progress sessions, deduplicates by stable session identity,
  and diffs against the previously scheduled plan so changed timetables remove stale reminders. A reminder is only
  valid while `RemindAt > now`; a session exactly at the 15-minute boundary or inside it is skipped. All comparisons
  use absolute `DateTimeOffset` instants (the device timezone is used only to format the notification time).
- **Persistence and Android restore:** Android stores the applied plan in app-private shared preferences (no DB
  schema change, no network). A receiver restores future reminders after boot, manual clock changes and timezone
  changes, dropping reminders that have already passed. Alarms use `AlarmManager.SetExactAndAllowWhileIdle` when
  `SCHEDULE_EXACT_ALARM` is allowed and fall back to `SetAndAllowWhileIdle` with a plain status when it is not.
- **Permissions:** Android manifest adds `POST_NOTIFICATIONS`, `RECEIVE_BOOT_COMPLETED` and `SCHEDULE_EXACT_ALARM`.
  Enabling requests notification permission on API 33+; denial leaves the opt-in off with a plain status, later
  revocation or OS-level notification disablement leaves the app usable with a plain status, and opt-out cancels every
  scheduled reminder. No push server, background network fetch or simulated notification exists. When Settings
  appears, the coordinator re-reads `CheckPermission()` without prompting or scheduling, so a denial,
  OS-level disablement or a restored permission is reflected in the status without a timetable change.

## Problem

Weekend tools list local notifications 15 minutes before a session. The app has published session
times and platform permission plumbing exists, but no notification scheduling or opt-in. Source:
[`docs/plan.md` §5](../docs/plan.md).

## Goals

- Offer an explicit opt-in to notify 15 minutes before a published session.
- Schedule only from real cached/published timetable data and handle permission denial gracefully.
- Avoid duplicate, stale or cancelled-session notifications with no server component.

## Non-Goals

- No push server, account, analytics or background network fetch.
- No notification when the session time is unknown or cancelled.
- No change to replay, race selection or timetable source precedence.

## Current Behavior

Settings offers an opt-in for Android session reminders. The implemented scheduler is compiled and
unit-tested; device permission, delivery and restore paths remain unverified.

## Desired Behavior

Add a Settings/Weekend opt-in; on opt-in request the platform permission and schedule the next
published sessions from the selected timetable (Android `AlarmManager`, iOS
`UNUserNotificationCenter`, and a supported Windows path only if the app targets one). Reschedule
when the timetable changes and cancel removed/cancelled sessions. A denied permission leaves the app
fully usable and explains how to enable it later.

## Acceptance Criteria

- [x] A pure scheduling function calculates the 15-minute reminder time, skips unknown/cancelled
  sessions and respects the selected timezone. (Unit tests: 15-minute boundary, unknown/cancelled,
  offsets, deduplication, timetable conversion, stale reconciliation.)
- [ ] Opt-in requests permission; denial, revocation and unsupported platforms produce a plain
  status with no crash. (Implemented behind `ISessionNotificationScheduler`; on 2026-12-25 Android
  emulator-5554 exercised the permission prompt, denial, grant and post-revocation status after relaunch.
  Unsupported-platform UI was not rechecked on Windows, and OS-level notification disablement was not
  exercised.)
- [ ] Enabling schedules upcoming sessions once; disabling cancels them; a changed timetable
  removes stale reminders. (Implemented and unit-tested at the pure reconcile seam; on 2026-12-25 Android
  emulator-5554 observed enable/disable status and an empty app alarm list, but the loaded timetable had no
  upcoming session, so no alarm was scheduled and delivery was not observed.)
- [x] Only published session names/times are shown; no simulated notification or invented time.
- [x] Unit tests cover the 15-minute boundary, past sessions, cancelled sessions, timezone and
  deduplication; Windows/Android builds pass. The device permission path remains open and unverified.
- [x] Screen-reader text identifies the notification setting and its current state.
  (Bound switch description and announced status line; on-device screen-reader pass not run.)
- [ ] Android device permission/notification-delivery checks and Windows/Android Ailoha UI
  verification with screenshot evidence pass on both platforms (see Testing Plan; not run in this
  offline implementation environment). Android 2026-12-25 observed Settings SESSION REMINDERS off/on/off,
  the system permission prompt, denial, grant, post-revocation relaunch status and empty app alarms; future-session
  alarm delivery, OS-level disabled notifications, exact-alarm fallback, reboot/timezone restore and Windows
  Ailoha remain open.

## Edge Cases

- Session exactly at the 15-minute boundary or already started: `RemindAt > now` is strict, so both
  are skipped rather than firing immediately.
- Device clock/timezone changes, reboots and exact-alarm restrictions on Android: the persisted
  plan is restored by the boot/time/timezone receiver; absolute instants are preserved; exact-alarm
  denial falls back to an inexact alarm with a plain status. These paths are compile-checked, not
  yet device-verified.
- Cancelled rounds (OpenF1 `is_cancelled`), timetable-only Blacktop sessions and failed loads:
  OpenF1 cancelled meetings are already filtered by `OpenF1WeekendLoader`; the candidate API still
  skips a cancelled flag; Blacktop rows get stable meeting/type/name/start identities; a failed or
  missing resolved timetable applies an empty plan and reports plain status instead of keeping stale
  reminders.
- Permission granted but notifications disabled at OS level: the status states that notifications
  are turned off for the app and how many reminders are scheduled; nothing crashes and nothing is
  claimed to have been delivered.

## Suggested Approach

Keep the schedule calculator in `F1App.Domain`/telemetry and platform notification adapters behind
an interface in the app. Reuse the existing timetable cache, do not add a background worker unless
the selected platform requires one for rescheduling.

Implemented as `SessionReminderCalculator` in `F1App.Domain`, `ISessionNotificationScheduler`,
`SessionNotificationCoordinator`, `UnsupportedSessionNotificationScheduler` in
`F1App.App/Services`, and `AndroidSessionNotificationScheduler` plus its notification/restore receiver
in `F1App.App/Platforms/Android/SessionNotifications.cs`. `MauiProgram` registers the Android adapter
on Android and the unsupported fallback elsewhere; the coordinator is resolved at app start so an
opt-in restored from the previous run is re-applied to the first loaded timetable. The Settings
section binds the switch, status and accessible description; no Weekend layout or loading feedback
changed. Windows notifications are documented as unsupported rather than faked.

## Testing Plan

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Domain/F1App.Domain.csproj --verify-no-changes
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
dotnet format src/F1App.Visuals/F1App.Visuals.csproj --verify-no-changes
dotnet format tests/F1App.Visuals.Tests/F1App.Visuals.Tests.csproj --verify-no-changes
git diff --check
```

Recorded in the task report: `F1App.Telemetry.Tests` Release 495/495 passed (8 new
`SessionReminderCalculatorTests`), Windows and Android Release builds 0 errors / 0 warnings, all five
format checks clean, `git diff --check` clean. **Not run:** any Android emulator/device permission,
delivery, reboot or exact-alarm check; Windows/Android Ailoha screenshot pass. The brief prohibits
claiming the device permission path until it is run on an emulator/device.

Follow-up recorded 2026-12-25: `SessionNotificationCoordinator.RefreshStatus()` is called from
`SettingsPage.OnAppearing()` (via `SettingsViewModel.RefreshSessionNotificationsStatus()`); it calls
`ISessionNotificationScheduler.CheckPermission()` and updates the displayed status without requesting
permission, scheduling alarms or fetching data. Automated validation after this follow-up:
`F1App.Telemetry.Tests` Release 525/525 passed; Windows and Android Release builds 0 errors / 0 warnings;
the five format checks and `git diff --check` were clean. No coordinator test was added: the coordinator
constructs against MAUI-bound `AppSettings` (`Preferences`/`SecureStorage`) and `RaceSelectionService`,
and the MAUI-free test project links individual pure service files only; no new test project or package
was added. Device permission, revocation, restore and Ailoha checks remain unchecked below.

### Android device permission and delivery checks (manual, emulator/device required)

Use a real published timetable with future sessions (never invent a session or time). Build/install the
Debug APK with `-p:EmbedAssembliesIntoApk=true` so fast deployment does not break startup, then:

1. Open **Settings** and confirm **SESSION REMINDERS** shows the switch enabled, status
   "Session reminders are off." and the accessible description names the setting and off state.
   Capture a screenshot.
2. With a fresh install or `adb shell pm revoke org.f1telemetry.companion android.permission.POST_NOTIFICATIONS`
   on API 33+, toggle on. Confirm the Android permission prompt appears; deny it and confirm the switch
   returns off with the plain "Notification permission is not granted…" status, no crash and no alarms
   (`adb shell dumpsys alarm | grep org.f1telemetry.companion` empty).
3. Grant the permission and toggle on. Confirm the status reports the count of upcoming sessions
   (or "No upcoming session…" when none is inside the 15-minute boundary). Check
   `adb shell dumpsys alarm | grep org.f1telemetry.companion` lists one alarm per upcoming session at
   its `Start - 15 minutes` absolute time; verify no duplicate alarm for the same session after
   reloading the timetable. Capture a screenshot.
4. With notifications granted, turn the app's notifications off at OS level (Settings → Apps → F1
   Telemetry → Notifications) and reload/toggle. Confirm the status says notifications are turned off
   for the app, no crash, and no false delivery claim. Revoke the runtime permission while enabled and
   confirm the next refresh (including returning to Settings) reports the denial; the manual check still
   needs to confirm the later timetable refresh removes the scheduled alarms.
5. Deny the exact-alarm special access (Settings → Special app access → Alarms & reminders, or the
   platform equivalent for `SCHEDULE_EXACT_ALARM`), then schedule. Confirm the app does not crash, the
   status names the inexact fallback, and alarms exist in `dumpsys alarm`; note that inexact delivery
   timing is unverified until observed.
6. Toggle off and confirm the status says reminders were cancelled and `dumpsys alarm` has no app
   alarms. Switch race on the Weekend screen / race picker and confirm reminders move to the new
   published timetable with stale sessions removed.
7. Reboot the emulator/device with future reminders scheduled, unlock it and wait for boot completion;
   confirm `dumpsys alarm` shows the future reminders restored once and no past reminder returns.
   Change the device timezone (and, if practical, the clock) and confirm the absolute reminder instants
   are restored without duplicates.
8. Wait for a real scheduled reminder (or set the emulator clock near a real published session) and
   confirm the notification text contains the published session name and start time in device local
   time, that tapping it opens the app, and that screen-reader text announces the same. Capture the
   notification shade screenshot. Do not mark this passed from a build alone.

### Android evidence (2026-12-25)

Debug APK built/installed with `-p:EmbedAssembliesIntoApk=true -t:Install` on `emulator-5554`; Ailoha agent
on `tcp:9233`; evidence in `%TEMP%/f1-android-evidence/`.

- Initial Settings **SESSION REMINDERS**: switch off, description `Session reminders, off. Session reminders are
off.`, status `Session reminders are off.` (`settings-entry.png`).
- POST_NOTIFICATIONS was `granted=false`. Toggling on raised the system dialog `Allow F1MauiApp to send you
notifications?` (`notifications-permission-prompt-adb.png`; Ailoha's app-window screenshot did not include the
system dialog, and `notifications-prompt-dump.txt` holds the uiautomator dump). Denying left the switch off with
`Notification permission is not granted. Allow notifications for this app in Android settings, then turn session
reminders on again.`, app alive, no app alarms (`notifications-denied.png`).
- `pm grant ... POST_NOTIFICATIONS`, then toggling on gave switch on and `Enabled, but no upcoming session in the
loaded timetable has a reminder time still in the future.`; `dumpsys alarm | grep org.f1telemetry` was empty
(`notifications-granted-toggle-on.png`). Toggling off gave `Session reminders are off. Scheduled reminders were
cancelled.` and no app alarms (`notifications-disabled.png`).
- `pm revoke ... POST_NOTIFICATIONS` while enabled made Android kill the app process (`Killing 8004 ... permissions
revoked` in logcat); after relaunch Settings showed the persisted switch **on** with status `Notification
permission is not granted. ...` (`notifications-revoked-relaunch.png`). A later prompt/deny left the switch off;
`notifications-denied-second.png`.

Not observed: a future-session alarm, notification delivery/shade, OS-level notification disablement, exact-alarm
fallback, reboot/timezone restore, changed-timetable stale-reminder removal, or screen-reader announcement of a
notification. The loaded timetable was a completed Abu Dhabi 2026 weekend; no time was faked. Windows Ailoha
remains open.

### Ailoha UI verification (Windows and Android, screenshot evidence required)

Follow [`docs/deploy/ui-review-walkthrough.md`](../docs/deploy/ui-review-walkthrough.md). Both platforms
are required; a build alone is not a UI pass. Record platform, scenario, screenshot path and finding in
the task report/findings, or document the blocked platform and leave the UI acceptance note open.

1. **Android emulator** (device/emulator available in the environment): install a Debug build with the dev
   agent, forward the agent port, then capture the Settings **SESSION REMINDERS** section:
   ```bash
export ANDROID_HOME="C:/Program Files (x86)/Android/android-sdk"
cd C:/projects/F1MauiApp
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Debug -t:Install -p:EmbedAssembliesIntoApk=true
adb devices
adb -s <device> forward tcp:9233 tcp:9233
"$HOME/.ailoha/bin/ailoha.exe" --platform android --agent-port 9233 ui screenshot --output %TEMP%/f1-notifications-android-off.png
   ```
   Exercise the switch off/on, capture the permission prompt (API 33+), the scheduled-count status and
   the denied/OS-disabled statuses; save each screenshot under `%TEMP%` and record path, platform,
   scenario and finding in the task report.
2. **Windows desktop**: build and launch the Debug Windows executable, then use the agent port it logs
   (11233 when free):
   ```bash
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Debug -p:WindowsPackageType=None
src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/F1App.App.exe &
"$HOME/.ailoha/bin/ailoha.exe" --platform maui --agent-port 11233 ui screenshot --output %TEMP%/f1-notifications-windows.png
   ```
   Confirm **SESSION REMINDERS** shows the switch disabled, the plain unsupported status and the
   accessible description; confirm no crash and no notification is attempted. Windows notifications
   are **unsupported** in this unpackaged build; the pass records the honest unsupported state, not
   delivery.
3. Record that Windows/Android Ailoha verification was not run in this offline implementation
   environment (no connected device/agent session); that evidence remains required and open.

## Documentation Updates

Update `docs/plan.md` §5 and any Settings/device permission documentation. Record the exact
platform-specific verification performed and any unavailable platform. The Settings copy states that
Android is the supported platform, Windows desktop notifications are unsupported in this build, no
server/background fetch is used, and unknown or cancelled sessions are skipped.

## Risks / Open Questions

- **Resolved 2026-12-25:** Windows notifications are unsupported in this unpackaged build; the adapter
  returns a plain unsupported status and the Settings switch is disabled there.
- **Resolved 2026-12-25:** Android exact-alarm and notification permission rules vary by API level; the
  scheduler checks `CanScheduleExactAlarms()` and permission state, falls back to inexact alarms where
  needed, and reports status without crashing. Device verification of every API level remains open.
- **Open:** Android emulator/device checks for permission prompt, denial, revocation, OS-level disabled
  notifications, exact-alarm denial, reboot/timezone restore and notification delivery have not been run
  on a device. Boot/timezone/time-set receiver and `PendingIntent` exported/inexact behaviour are
  compile-verified only until that pass runs.
- **Open:** Windows/Android Ailoha UI verification and screenshots have not been captured; the builds and
  managed tests pass but are not a substitute for the two-platform UI check.
- **Open:** iOS is not implemented (unsupported fallback); no Mac/iOS build was run on this host.
