# Things in `dotnet/maui-labs` worth adopting when they stop moving

**Question.** The `dotnet/maui-labs` repository hosts experimental MAUI packages and, separately, a marketplace of agent
skills. Which of it would measurably improve *this* project, and what signal says it is safe to take?

**Date.** 2026-11-29. **Method.** Read the repository's own README and product list, then compared each item against what
this app already has — `Ailoha.Agent.Maui` for the in-app agent, `benchmarks/` for measurement, `.claude/skills/` for the
four `ailoha-*` skills, and the two UI-test suites. No package was installed and nothing in the app changed. Everything
below is a reading of documentation, not a measurement, which is exactly why it is filed as "revisit", not "adopt".

**The repository's own warning, quoted because it is the whole reason for this file:** *"These packages are experimental.
APIs may change between releases. These packages are not covered by the .NET MAUI Support Policy and are provided as-is."*

## Verdict, in one table

| Item | Adopt? | Why | What it would replace |
| --- | --- | --- | --- |
| `plugins/dotnet-maui` — **accessibility** skill | **Yes, when it settles** | The one capability this project has no skill for, and it meets a live open item: the Settings switch exposes no `checkable` node and nobody has answered whether TalkBack can reach it (`docs/agent/findings.md`) | — |
| `plugins/dotnet-maui` — **platform-bindings**, **diagnostics**, **profiling** skills | Maybe | Overlap with the installed crash/tombstone skills; worth reading before writing another one | — |
| `plugins/dotnet-maui` — DevFlow skills | **No** | The same job as the four `ailoha-*` skills already in the repository | — |
| `Microsoft.Maui.Build.AppProjectReference` | **Yes, when stable** | Kills a defect class already paid for twice: the Windows UI test hardcoded `win10-x64` while the build writes `win-x64`, and `release-alpha.yml` hand-writes an absolute `PublishDir` and globs for the `.apk`. This exposes `@(MauiAppArtifact)` with `ArtifactType`, `Installable`, `Launchable` metadata | `tests/F1App.UITests.Windows/AppiumSession.cs` probing folders; the `upload-artifact` path globs |
| `Microsoft.Maui.Testing` (`dotnet new mauitest`, MTP) | **Evaluate when stable** | The Appium suites are the project's flakiest surface, and the flake is structural: an external Appium server, a driver, and a hardcoded executable path (`docs/deploy/ui-tests.md`). In-process instrumentation removes all three. Android instrumentation and native Apple status UI are the parts that matter here | `tests/F1App.UITests.Android`, `tests/F1App.UITests.Windows` |
| `Microsoft.Maui.Cli` (`maui doctor`, `maui android emulator`, `device list`) | Maybe | `android emulator` would automate the AVD poking done by hand today, and `--json` makes it scriptable in CI. `maui doctor` overlaps the installed `dotnet-maui-doctor` skill | ad-hoc `emulator`/`adb` invocations |
| **DevFlow** (in-app agent + MCP) | **No** | `Ailoha.Agent.Maui` is already the in-app agent, Debug-only and `ExcludeAssets` in Release. A second agent package is duplicate surface in one app | — |
| Comet, Go, Comet.Layout | No | A different UI model (MVU, single-file prototypes); this app is XAML-free code-behind by design | — |
| Linux GTK4, macOS AppKit, WPF backends | No | Experimental platform heads for platforms this app does not ship. The GTK4 one is the only way to run the app on the Linux runner — interesting, not requested | — |
| Essentials.AI, AI Extensions, `[ExportAIFunction]` | No | No AI feature exists in this app, and adding an on-device model surface to a data-verification app is a different product | — |

## The overlap finding, stated plainly

The repository already contains four skills — `ailoha-cli`, `ailoha-maui-devflow`, `ailoha-recording-devflow`,
`ailoha-session-review-devflow` — that cover the same ground as maui-labs' DevFlow skills, and already depend on
`Ailoha.Agent.Maui`. Adding maui-labs' DevFlow alongside them would mean **two in-app agents in one app**. The useful
part of maui-labs for this project is therefore the *skills* (accessibility especially) and two *build/test* packages,
not its runtime agent.

Side note, unrelated to maui-labs but noticed while looking: those four skills live in `.claude/skills/`, **inside the
repository**, which contradicts the stated preference that skills live in the global user folder. Moving them needs an
explicit decision because the paths in their own cross-references would have to move with them.

## What "settled" means, checked before adopting anything

All four conditions, not one:

1. **Out of prerelease on NuGet.** A stable (non-`-preview`/`-alpha`) version of the specific package, not of the
   repository as a whole — they release independently.
2. **Inside the .NET MAUI Support Policy.** The README says today that they are outside it; that sentence changing is the
   signal.
3. **An API surface that has stopped moving.** Two consecutive stable releases without a breaking change to what this
   project would actually call (`@(MauiAppArtifact)` metadata names; the test-lifecycle entry points).
4. **A measured win, not a documented one.** For `AppProjectReference` that is concrete and cheap: the two path-hunting
   sites above disappear. For `Maui.Testing` it must beat the current 6 Android flows *including* the cold-install flake
   recorded in `docs/deploy/ui-tests.md` — if the new suite has the same flake, the migration bought nothing.

## If adopted, the rules already in force apply

- **Pin exact versions** in `Directory.Packages.props`; never a floating or wildcard version. This repository keeps a
  lock file per host for exactly this reason (`docs/deploy/ci.md`), and a floating experimental package would churn them.
- **Measure before believing the changelog.** The README's claims are unverified here; the first step of any adoption is
  a benchmark or a device run in this repository, recorded in `docs/agent/findings.md`.
- **Skills go to the global user folder**, not into the repository.

## Revisit trigger

Read this file again when any of the following is true: a pull request touches the UI-test harness or the release
workflow's artifact paths; the TalkBack question is reopened; or a `.NET MAUI` release note mentions these packages
leaving preview. Until then, doing nothing is the correct action — this file exists so that "we looked once" is not
lost.
