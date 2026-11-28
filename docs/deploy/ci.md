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
| `core` | domain and telemetry restore, build in Release, the full test suite, and `dotnet format --verify-no-changes` on the two projects that can be format-verified without an Android SDK |
| `live-checks` | every `tools/*.cs` still compiles. Those are file-based C# apps that read the real providers; they need the network, so they are compiled here and run by hand |

The MAUI app is deliberately not in CI: its build needs the Android workload and a platform SDK, which is what
`release-alpha.yml` pays for. This matches `AGENTS.md` — the app project cannot be format-verified on a machine without
the Android SDK.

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
