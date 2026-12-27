# Tasks: Device fixture unblock

**Input**: `specs/004-device-fixture-unblock/spec.md` and `plan.md`

- [x] T001 `DeviceUiFixture` Debug switch, package id `org.f1telemetry.devicefixture`, Windows guard and
  `DeviceHttpFixture` handler (rules file, hold/reply, passthrough).
- [x] T002 `tests/F1App.UITests.Windows/PositionChartFixtureChecks.py` harness (uiautomator dump, adb taps, fixture
  replies).
- [x] T003 Android fixture build and run on `emulator-5554`: pre-2023, 401, 500, empty, mid-load switch, 429 all pass.
- [x] T004 Found and fixed a real bug: `OpenF1Client` re-sent one `HttpRequestMessage` across Polly retries, so a 5xx
  threw `InvalidOperationException`; a fresh request per attempt now; two unit tests fail first and pass.
- [x] T005 Reconcile stale checkboxes in `docs/superpowers/plans` (worker-ci-deploy, jolpica-alpha-cache,
  loading-feedback notes).
- [x] T006 Normal Windows/Android Debug builds, Telemetry 533, Visuals 27, managed 39, format and diff checks.
