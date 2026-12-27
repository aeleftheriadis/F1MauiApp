# Implementation Plan: Device fixture unblock

**Branch**: `004-device-fixture-unblock` | **Spec**: [spec.md](spec.md) | **Date**: 2026-12-26

## Summary

Add a Debug-only OpenF1 HTTP fixture (rule file → hold → reply) beside the Facts loading fixture, use it to drive
the Position changes edge states on the Android emulator, and reconcile stale plan checkboxes.

## Technical Context

- `MauiProgram` builds one shared `HttpClient` (`Timeout = 20 s`) used by `OpenF1Client` (positions, outlines,
  sessions, drivers) and Jolpica clients. In fixture mode the shared client gets `DeviceHttpFixture`; non-matching
  URLs pass through to a real `HttpClientHandler`.
- Position chart load order: `/v1/sessions?year=<year>` → `/v1/position?session_key=<n>` →
  `/v1/drivers?session_key=<n>`. Only `/v1/position` is held by the rule.
- `OpenF1Resilience` retries 5xx up to 3 times and never 429; 401 fails immediately. The harness answers every new
  held attempt.
- Fixture directory: `AppDataDirectory.Current/device-fixture` (same pattern as `facts-loading-fixture`), reached
  on Android via `adb shell run-as <package>`.
- Fixture build: `-p:DeviceUiFixture=true` (Debug only) defines `DEVICE_UI_FIXTURE` and sets package id
  `org.f1telemetry.devicefixture`; the Windows AppInfo isolation target also covers it.

## Constitution Check

- Principle II: only real states; refusals are supplied by the fixture, never shown in the normal app.
- Principle V: the fixture is a test seam; it cannot exist outside the fixture build.

## Project Structure

- `src/F1App.App/Services/DeviceHttpFixture.cs` (new, `#if DEBUG && DEVICE_UI_FIXTURE`)
- `src/F1App.App/MauiProgram.cs`: fixture HttpClient registration and Windows package guard
- `src/F1App.App/F1App.App.csproj`: `DeviceUiFixture` property group and storage isolation target
- `tests/F1App.UITests.Windows/PositionChartFixtureChecks.py`: harness (stdlib + ailoha + adb), like
  `FactsLoadingUiChecks.py`
- docs: findings, tasks, plans reconciliation

## Tasks

1. csproj switch + package id; guard in `MauiProgram`.
2. `DeviceHttpFixture` handler: rules.txt, hold/request/reply files, JSON reply (`status`, `body`,
   `retryAfterSeconds`, `networkError`), passthrough otherwise.
3. Harness script: navigate Archive → race → Race Detail; tap the Build position changes button; answer held
   requests for 401, 429, empty, 500; pre-2023 race; mid-load switch.
4. Emulator: restart, build fixture APK, install, run harness; capture status texts and screenshots.
5. Normal Windows/Android Debug builds, suites, format; reconcile plan checkboxes; commit, bump, PR.

## Complexity Tracking

One new Debug-only type and one property switch; no production behaviour change.
