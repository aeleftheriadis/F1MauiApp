# Spec: Session notifications

Status: ready
Owner: human
Created: 2026-12-19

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

Weekend shows session states from the selected timetable. No notification permission or scheduling
code exists.

## Desired Behavior

Add a Settings/Weekend opt-in; on opt-in request the platform permission and schedule the next
published sessions from the selected timetable (Android `AlarmManager`, iOS
`UNUserNotificationCenter`, and a supported Windows path only if the app targets one). Reschedule
when the timetable changes and cancel removed/cancelled sessions. A denied permission leaves the app
fully usable and explains how to enable it later.

## Acceptance Criteria

- [ ] A pure scheduling function calculates the 15-minute reminder time, skips unknown/cancelled
  sessions and respects the selected timezone.
- [ ] Opt-in requests permission; denial, revocation and unsupported platforms produce a plain
  status with no crash.
- [ ] Enabling schedules upcoming sessions once; disabling cancels them; a changed timetable
  removes stale reminders.
- [ ] Only published session names/times are shown; no simulated notification or invented time.
- [ ] Unit tests cover the 15-minute boundary, past sessions, cancelled sessions, timezone and
  deduplication; Windows/Android builds pass and the device permission path is recorded.
- [ ] Screen-reader text identifies the notification setting and its current state.

## Edge Cases

- Session exactly at the 15-minute boundary or already started.
- Device clock/timezone changes, reboots and exact-alarm restrictions on Android.
- Cancelled rounds (OpenF1 `is_cancelled`), timetable-only Blacktop sessions and failed loads.
- Permission granted but notifications disabled at OS level.

## Suggested Approach

Keep the schedule calculator in `F1App.Domain`/telemetry and platform notification adapters behind
an interface in the app. Reuse the existing timetable cache, do not add a background worker unless
the selected platform requires one for rescheduling.

## Testing Plan

```bash
dotnet restore tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj
dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj -c Release --logger "console;verbosity=normal"
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-windows10.0.19041.0 -c Release -p:WindowsPackageType=None
dotnet build src/F1App.App/F1App.App.csproj -f net11.0-android -c Release
dotnet format src/F1App.Telemetry/F1App.Telemetry.csproj --verify-no-changes
dotnet format tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --verify-no-changes
```

## Documentation Updates

Update `docs/plan.md` §5 and any Settings/device permission documentation. Record the exact
platform-specific verification performed and any unavailable platform.

## Risks / Open Questions

- Android exact-alarm and notification permission rules vary by API level; verify on the target
  emulator/device before claiming support.
- Windows notification support is not yet specified in the plan; confirm whether it is in scope or
  document it as unsupported on Windows.
