# CI and alpha releases

Two workflows, both in `.github/workflows/`.

## Triggers

`master` is the default branch. Two workflows, two triggers, and no commit is gated twice:

| Event | Workflow | What runs |
| --- | --- | --- |
| A pull request targeting `master` | `ci.yml` | build · the full test suite · format · live checks compile. Nothing is published |
| A push to `master` | `release-alpha.yml` | the same tests, then Android + Windows builds, then a prerelease |
| A `v*` tag, or a manual run | `release-alpha.yml` | as above, but the version is the tag's own name |

A red test on `master` publishes nothing: `android`, `windows` and `ios` all `needs: [version, test]`. That is the reason
`ci.yml` does not also run on `master` — one commit, one gate.

## `ci.yml` — the pull-request gate

| Job | What it proves |
| --- | --- |
| `core` | domain and telemetry restore, build in Release, the telemetry suite, and `dotnet format --verify-no-changes` on the four projects that can be format-verified without an Android SDK |
| `winui` | the renderer's 13 golden-image tests, on Windows. Not on Linux: `libSkiaSharp` is not on the image, and the goldens are pixel comparisons rendered on Windows, so a Linux font stack could not match them honestly |
| `app-android` | the MAUI app compiled for `net11.0-android` on Linux |
| `app-windows` | the MAUI app compiled for `net11.0-windows10.0.19041.0`, unpackaged, on Windows |
| `live-checks` | every `tools/*.cs` still compiles. Those are file-based C# apps that read the real providers; they need the network, so they are compiled here and run by hand |

**Corrected 2026-11-29.** This section used to say the MAUI app was *deliberately* not in CI, and that was true of the
workflow but wrong as a policy: the app is 79 of the files in a typical branch, and `release-alpha.yml` only compiled it
*after* the merge. The three `app-*` jobs compile it before. They compile rather than package — no signing, no keystore,
no artifact — which is enough for an `#if WINDOWS` that does not compile or an Android-only API used elsewhere.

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

**No iOS job, and that is a third finding, measured the same way.** The iOS compile was written and run: the workload
band .NET for iOS 27.2 requires **Xcode 27.2**, and `macos-latest` ships Xcode 26.0 through 26.6 — every version below
the requirement, so `xcode-select` cannot close the gap and the build fails inside the SDK before compiling a line. A
check that can never pass is worse than no check, so the job is gone from the gate rather than left red; the reason is
written where the job was. `release-alpha.yml` keeps its iOS build, opt-in, on the same image — it will fail for the same
reason the first time the box is ticked, loudly, which is the correct place for that discovery. Bringing iOS into this
gate needs either a pinned workload band whose Xcode requirement the image satisfies (compiling against an older iOS SDK
than the app ships with), or a runner image with Xcode 27.2.

The app project still cannot be format-verified on a machine without the Android SDK, per `AGENTS.md`.

## `release-alpha.yml` — an alpha prerelease

Triggers: a push to `master`, a tag push (`v*`), or a manual run. It publishes the app and creates a **prerelease**,
never a stable one. Every merge to `master` therefore publishes an alpha — that is the intended cost of having a release
pipeline instead of hand-cut builds: the newest APK always matches the tip of `master`.

| Job | Artifact | Notes |
| --- | --- | --- |
| `test` | — | `dotnet test` over Domain + Telemetry: the gate every build job needs |
| `android` | `*.apk` | signed with the **debug** key on purpose: an alpha with a release keystore in CI would be worse than an unsigned-for-production build, and the artifact name says which it is |
| `windows` | `F1App-<version>-win-x64.zip` | `WindowsPackageType=None`, so it runs from a folder without an MSIX or a trusted certificate |
| `ios` | `F1App-<version>-iossimulator.zip` | manual opt-in (`build_ios`): macOS minutes cost ten times Linux on a private repo, and an unsigned simulator build serves few people |
| `release` | — | `gh release create --prerelease --generate-notes`, attaching what the three builds produced |

### The version

`0.1.0-alpha.<run number>`, derived and never hand-edited:

* a tag push keeps its own name — `v0.1.0-alpha.7` releases `0.1.0-alpha.7`;
* anything else derives from the run number, so two manual runs cannot claim the same version and overwrite a release.

The base `0.1.0` is `env.BASE_VERSION` in the workflow and `ApplicationDisplayVersion` in the csproj; those two must be
changed together if the minor ever moves.

### What is not proven yet

The workflows have never run: no runner has executed them, and `dotnet workload install maui-android` against a **preview**
.NET 11 SDK is the step most likely to need adjustment on the first run (workload bands move with the SDK). If the
Android job fails at that step, the fix belongs in that step alone — the versioning, artifact paths and release creation
are independent of it.
