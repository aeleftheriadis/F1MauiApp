# CI and alpha releases

The workflows live in `.github/workflows/`. Pull-request checks, app releases, and Cloudflare Worker deployment are separate.

## Triggers

`master` is the default branch:

| Event | Workflow | What runs |
| --- | --- | --- |
| A pull request targeting `master`, or manual dispatch | `ci.yml`, `blacktop-tests.yml` | Build, test, format, compile live checks, run benchmarks, and run both Worker suites. No deployment credentials. |
| Manual run from `master` | `deploy-workers.yml` | Test and deploy one selected Cloudflare Worker on `ubuntu-latest`. Does not publish the app. |
| A push to `master` | `release-alpha.yml` | Telemetry tests, then Android + Windows builds and a prerelease with a run-number version. |
| A `v*` tag push | `release-alpha.yml` | Same release pipeline, using the pushed tag. |
| Manual dispatch | `release-alpha.yml` | Same pipeline; a branch ref uses a run-number version, a tag ref supplies the version for a `v`-prefixed release tag. Optional iOS simulator build. |

A red release test publishes nothing: `android`, `windows` and `ios` all `needs: [version, test]`.
`ci.yml` is not triggered by pushes to `master` and runs a broader set of checks than the release gate.

## `ci.yml` — the pull-request gate

| Job | Runner | What it proves |
| --- | --- | --- |
| `jolpica-cache` | `ubuntu-latest` | Jolpica Worker tests |
| `core` | `ubuntu-latest` | builds Domain, Telemetry, Visuals and both test projects in Release; runs the Telemetry suite and checks format on Telemetry, Visuals and their test projects |
| `winui` | `windows-latest` | Visuals suite: native Skia and the Windows font stack used to render the pixel goldens |
| `app-android` | `ubuntu-latest` | the MAUI app builds for `net11.0-android` |
| `app-windows` | `windows-latest` | the MAUI app builds for `net11.0-windows10.0.19041.0`, unpackaged |
| `benchmarks` | `ubuntu-latest` | benchmarks compile and complete; timing reports are uploaded, not held to a threshold |
| `live-checks` | `ubuntu-latest` | every `tools/*.cs` compiles; the provider checks themselves are run by hand |

`blacktop-tests.yml` separately runs `blacktop-proxy` on `ubuntu-latest`, covering the Blacktop Worker and the
Worker deployment helper tests.

**Corrected 2026-11-29.** This section used to say the MAUI app was deliberately not in CI. The two `app-*` jobs now
build it before merge, without release signing or artifact upload.

Two things that had to change for those jobs to exist at all, both found by their first run:

1. **`net11.0-ios` was listed unconditionally**, so *every* host restored an iOS framework and failed on a workload it
   could not have — the Android job asked for an iOS workload pack on Linux, the iOS job asked for the Android workload on
   macOS. `-f` cannot exclude a framework that restore has already failed on. Each framework is now listed only where its
   workload can exist: Android everywhere, Apple on macOS, Windows on Windows. `release-alpha.yml` had the same defect
   waiting for its first master push.
2. **A host-conditioned framework list means a host-conditioned dependency graph**, and a NuGet lock file is per project.
   One shared name would have every host rewriting the others' file — the churn this repository already paid for once.
   `F1App.App` therefore keeps **one lock file per host** (`packages.windows|macos|linux.lock.json`), named by
   `NuGetLockFilePath`; each is a reviewable diff of the graph its own host actually uses. Only the Windows one is
   committed today, because that is the host this was written on; the others appear the first time CI or a Mac restores,
   and until they exist NuGet simply writes them.

**No iOS job in the PR gate.** In the original attempt, .NET for iOS 27.2 required **Xcode 27.2**, while that
`macos-latest` image had Xcode 26.0 through 26.6, so the build failed in the SDK. `release-alpha.yml` retains an
opt-in iOS simulator job on `macos-latest`; the current hosted Xcode compatibility is not verified here.

The app project still cannot be format-verified on a machine without the Android SDK, per `AGENTS.md`.

## `deploy-workers.yml` — on-demand Cloudflare deploys

1. In the Cloudflare dashboard, select the account that owns the Worker. From **Account Home**, press
   **Ctrl/Cmd + K** and choose [Copy account ID](https://developers.cloudflare.com/fundamentals/account/find-account-and-zone-ids/)
   for `CLOUDFLARE_ACCOUNT_ID`. This is not a Zone ID.
2. In [Cloudflare Account API tokens](https://dash.cloudflare.com/?to=/:account/api-tokens), select **Create Token**
   and use the [Edit Cloudflare Workers template](https://developers.cloudflare.com/workers/ci-cd/external-cicd/github-actions/#api-token).
   Review the permissions, scope the token to the intended account, and copy the generated `CLOUDFLARE_API_TOKEN`
   when shown; Cloudflare only shows it once.
3. In GitHub **Settings → Environments**, create `blacktop-proxy` and `f1app-jolpica-cache`. On both, restrict
   deployment branches to `master`; use reviewer approval if your GitHub plan supports it. Add both values under
   **Environment secrets** in each environment. Do not put the token in repository-level secrets or in the app.
4. Leave `BLACKTOP_KEY`, `PROXY_TOKEN`, and `JOLPICA_ALPHA_KEY_DIGESTS` as Cloudflare Worker secrets. This workflow
   does not use GitHub copies of those values. If you already added them to GitHub and no other workflow consumes
   them, remove the GitHub copies; do not remove or rotate the Cloudflare secrets as part of CI setup.
5. Once the workflow is on `master`, go to **Actions → Deploy Cloudflare Worker → Run workflow** on `master`
   and select one Worker. It installs the locked Wrangler version, tests the selected Worker, checks live and
   candidate bindings, and promotes only the inspected version. It doesn't reconcile routes, cron, or previews.
   Do not rotate secrets or deploy manually while a CI rollout is in progress.
6. Check the run's smoke result: Blacktop `/health` is 200 and an anonymous timetable request is 401; Jolpica's
   anonymous calendar request is 401. This doesn't prove authenticated upstream access or a fresh Jolpica fill.
   If promotion succeeds but the smoke fails, investigate before retrying. Do not automatically roll back to the
   old anonymous Jolpica version or to a version with a revoked allowlist; see the [Jolpica runbook](jolpica-cache.md#rollback).

## `release-alpha.yml` — an alpha prerelease

Triggers: a push to `master`, a tag push (`v*`), or a manual run. A successful run publishes the app and creates a
**prerelease**, never a stable release. A merge to `master` starts this pipeline without a separate release step.

| Job | Runner | Artifact | Notes |
| --- | --- | --- | --- |
| `version` | `ubuntu-latest` | — | derives the version from the ref or run number |
| `test` | `ubuntu-latest` | — | runs `F1App.Telemetry.Tests` in Release; required by every app build |
| `android` | `ubuntu-latest` | `org.f1telemetry.companion-Signed.apk` | only signed APKs are uploaded; version code = run number; fails if the signing secrets or signed APK are absent |
| `windows` | `windows-latest` | `F1App-<version>-win-x64.zip` | `WindowsPackageType=None`, so it runs from a folder without an MSIX or a trusted certificate |
| `ios` | `macos-latest` | `F1App-<version>-iossimulator.zip` | manual opt-in (`build_ios`); unsigned simulator artifact, not a prerelease attachment |
| `release` | `ubuntu-latest` | — | waits for `version`, `android` and `windows`, then creates the prerelease with the Android APK and Windows ZIP |

### The version

Every PR we open to `master` bumps the base version first (patch for fixes/chores, minor for user-facing features).
The `version` job branches on `GITHUB_REF_TYPE`, not the event name:

* a tag ref (tag push or manual dispatch on a tag) supplies the build version after stripping a leading `v`, if
  present. The release step then adds `v` back: `v0.1.1-alpha.7` keeps its release tag, while a manual dispatch on
  `0.1.1-alpha.7` also releases under `v0.1.1-alpha.7`;
* a branch ref (`master` push or manual dispatch on a branch) builds with `0.4.10-alpha.<run number>`
  and releases under `v0.4.10-alpha.<run number>`.

Keep the base version in sync in `env.BASE_VERSION` in both `release-alpha.yml` and `private-alpha.yml`, and in
`ApplicationDisplayVersion` in the csproj. The rule is in `AGENTS.md`.

### Hosted verification

[Hosted run 19](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50639014421) passed the tests and published the
Android APK and Windows ZIP. The released `org.f1telemetry.companion-Signed.apk` matched the expected signing certificate.
That historical release also contains a separate unsigned APK; use the `-Signed.apk` attachment. iOS was not enabled in
that run.
