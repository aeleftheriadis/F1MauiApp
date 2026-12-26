# Spec: Session notifications

Status: implemented (Android code + automated checks); Android permission/delivery/restore paths verified 2026-12-25; Windows unsupported UI verified 2026-12-25; OS-disabled branch and notification speech open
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

Settings offers an opt-in for Android session reminders. The scheduler is compiled and unit-tested; on
2026-12-25 the Android emulator exercised permission, scheduling, exact-alarm fallback, delivery, cancellation,
reboot/timezone restore and timetable-change reconciliation. Windows notifications are unsupported in this
unpackaged build; Windows Ailoha confirmed the disabled switch and explanation (`f1-win-verify/settings-00.png`).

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
  Windows isolated-lane Ailoha captured the disabled unsupported state and status `Session reminders are not
  supported on this platform build. They are implemented for Android; Windows desktop notifications are not
  available in this unpackaged build.` (`f1-win-verify/settings-00.png`). The OS-level notifications-disabled
  branch with permission granted was not observed: Android 16 Settings revoked `POST_NOTIFICATIONS`, and AppOps
  UID ignore did not flip `AreNotificationsEnabled()`.)
- [x] Enabling schedules upcoming sessions once; disabling cancels them; a changed timetable
  removes stale reminders. (Verified on 2026-12-25 Android emulator-5554 with a real future timetable: exact-alarm
  allowed produced 3 alarms with `window=0`; exact-alarm denied produced 3 `RTC_WAKEUP` alarms with the inexact
  window and status note; disabling cancelled alarms; switching to a past timetable removed all 3; switching
  back restored them.)
- [x] Only published session names/times are shown; no simulated notification or invented time.
- [x] Unit tests cover the 15-minute boundary, past sessions, cancelled sessions, timezone and
  deduplication; Windows/Android builds pass. Device scheduling/delivery/restore is verified on Android
  emulator-5554 2026-12-25; OS-level notification disablement remains open.
- [x] Screen-reader text identifies the notification setting and its current state.
  (Bound switch description and status text only; no native speech result.)
- [ ] Android device permission/notification-delivery checks and Windows/Android Ailoha UI
  verification with screenshot evidence pass on both platforms (see Testing Plan). Android 2026-12-25 verified:
  permission prompt/denial/grant/revocation, 3 real alarms, exact and inexact fallback, notification delivery at
  the scheduled time, cancellation, changed-timetable removal, reboot restore and timezone restore; active alarms
  ended at 0 after cleanup. Windows Ailoha 2026-12-25 captured the disabled unsupported SESSION REMINDERS state
  (`settings-00.png`). Still open: OS-level notifications-disabled-with-permission branch and notification-shade
  screen-reader announcement.

## Edge Cases

- Session exactly at the 15-minute boundary or already started: `RemindAt > now` is strict, so both
  are skipped rather than firing immediately.
- Device clock/timezone changes, reboots and exact-alarm restrictions on Android: the persisted
  plan is restored by the boot/time/timezone receiver; absolute instants are preserved; exact-alarm
  denial falls back to an inexact alarm with a plain status. Verified on Android emulator-5554 2026-12-25:
  reboot and Asia/Tokyo timezone restored identical absolute epochs with no duplicates; inexact fallback showed
  a 54m37s/1h/1h window and the fallback status. The OS-disabled-with-permission branch remains unverified.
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
format checks clean, `git diff --check` clean. **Not run at that initial checkpoint:** any Android emulator/device permission,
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
was added. See the later device and Windows observations below.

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

Not observed in the first wave: a future-session alarm, notification delivery/shade, OS-level notification
disablement, exact-alarm fallback, reboot/timezone restore, changed-timetable stale-reminder removal, or
screen-reader announcement of a notification. The loaded timetable was a completed Abu Dhabi 2026 weekend.

Unblock evidence later on 2026-12-25 (same emulator-5554, Debug APK with honest HTTP User-Agent; timetables loaded
from real OpenF1/Jolpica data; emulator clock temporarily moved to 2026-12-05 then restored to host time):
- Exact-alarm **allowed**: 3 `RTC_WAKEUP` alarms with `window=0`, status 3 upcoming sessions; **denied**
  (`appops ... SCHEDULE_EXACT_ALARM deny`): 3 alarms with window +54m37s/+1h/+1h and fallback status note.
- **Delivery**: at 10:15Z the notification posted with title `Session reminder: Practice 3` and body
  `Abu Dhabi Grand Prix · Practice 3 starts at Sat 05 Dec · 12:30 in your timezone.`
  (`notification-after-delivery.txt`, `unblock-29-notification-shade.png/.xml`); remaining alarms dropped to 2.
- **Disable/cancel**: turning off cleared all active alarms (remaining entries were `Reason=alarm_cancelled`).
- **Changed timetable**: selecting past Qatar 2026 removed all 3 alarms and showed no-upcoming-session status;
  returning to Abu Dhabi restored 3.
- **Reboot**: `BOOT_COMPLETED` reached `SessionReminderReceiver` (~+1m6s) and 3 alarms were restored with identical
  absolute epochs, `window=0`, prefs intact and no duplicates (`alarm-after-reboot2.txt`).
- **Timezone**: Asia/Tokyo restored the same 3 absolute epochs in JST with no duplicates, then restored
  Europe/Bucharest (`alarm-after-tz2.txt`).
- **OS-disabled branch not observed**: Android 16 Settings “All F1MauiApp notifications” revoked
  `POST_NOTIFICATIONS`, killed/relaunched the app and showed the permission-not-granted status; AppOps UID ignore
  while permission remained granted did not flip `AreNotificationsEnabled()`. App-specific TalkBack speech for a
  notification was not captured (TalkBack UI blocked by its own permission dialog; see findings).
- Cleanup restored real host time, timezone Europe/Bucharest, accessibility off, POST_NOTIFICATIONS denied, exact
  alarm default, reminder prefs removed and 0 active app alarms.
- **Windows Ailoha 2026-12-25 (isolated lane):** SESSION REMINDERS section visible with
  `SessionNotificationsToggle` disabled/off and status `Session reminders are not supported on this platform build.
  They are implemented for Android; Windows desktop notifications are not available in this unpackaged build.`
  (`f1-win-verify/settings-00.png`); no Preferences toggle performed.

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
3. Record Settings screenshots separately from [Android delivery evidence](../docs/agent/findings.md#android-session-notifications-verified).
   Neither the notification shade nor TalkBack system-dialog speech verifies app-specific announcements.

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
- **Resolved 2026-12-25 on Android emulator:** permission prompt/denial/grant/revocation, 3 real alarms,
  exact-alarm allowed and denied fallback, scheduled notification delivery, disable/cancel, changed-timetable
  removal, reboot restore and timezone restore were verified on emulator-5554. Windows isolated Ailoha captured the
  disabled unsupported state (`settings-00.png`).
- **Open:** OS-level notification disablement with runtime permission still granted was not observable on the
  Android 16 image (Settings toggle revokes `POST_NOTIFICATIONS`); AppOps UID ignore did not flip
  `AreNotificationsEnabled()`. App-specific TalkBack notification speech was not captured.
- **Open:** iOS is not implemented (unsupported fallback); no Mac/iOS build was run on this host.
