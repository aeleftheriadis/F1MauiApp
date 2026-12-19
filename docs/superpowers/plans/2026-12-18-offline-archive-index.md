# Offline Archive Index Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A clean install can browse historical race winners and win records with no network or private enrollment.

**Architecture:** A reproducible GitHub Actions refresh produces a reviewed, bundled F1DB index. Archive merges this local baseline with newer Jolpica results without changing SQLite. Seeded rows resolve Race Detail through a verified calendar date, not the F1DB round.

**Tech Stack:** Python standard library, GitHub Actions, .NET 11 source-generated JSON, MAUI, xUnit, Ailoha.

**Spec:** [Offline Archive index](../specs/2026-12-18-offline-archive-index-design.md).

**2026-12-19 extension (owner approved after direct Jolpica 403):** the same pinned generator now also emits
`f1db-archive-detail.json.gz` (classification, qualifying, pit stops for the same 1,161 races); `RaceDetailViewModel`
prefers it for covered season/date lookups and shows F1DB attribution. See
[findings](../../agent/findings.md#2026-12-19--f1db-offline-detail-and-weekend-source-label).

## Global Constraints

- Anonymous F1DB `v2026.23.0`, CC BY 4.0 with source, version, licence link and modification credit.
- 1,161 races and 77 seasons, including three shared victories, through 2026-12-06. Exclude 1950–1960 Indianapolis 500s under ADR-013.
- No schema migration, no new dependencies, no production Worker or six-hour workflow changes. No commit, push or hosted run without separate approval. Preserve existing Archive `403` working-tree changes and unrelated edits.
- Ailoha verification on Windows and Android, including a clean offline start. Report missing platform evidence explicitly.

## Review Focus

- A corrupted or incomplete release must not replace the known-good asset (Task 1).
- Shared wins must not double-count the race or its constructor, or drop the second driver (Task 2).
- A stale seed must not suppress a newer race or turn a blocked live refresh into an empty list (Task 2).
- A provider round mismatch, zero or two date matches, or a calendar failure must never open the wrong result (Task 3).
- Archive filtering and a failed refresh must not hide the credit or imply that seed-only Race Detail is offline (Task 3).

### Task 1: Versioned, reproducible bundled dataset

**Files:** `tools/archive-seed/generate.py`, `tools/archive-seed/test_generate.py`, `tools/archive-seed/f1db-release.json`, `.github/workflows/archive-seed.yml`, `src/F1App.Telemetry/Facts/Data/f1db-archive.json.gz`, `src/F1App.Telemetry/F1App.Telemetry.csproj`, and `README.md`.

**Produces:** `generate.project(archive, release)` yields `{ version, races }`. Each race carries season, round, UTC race date, canonical GP name, circuit ID/display name, country, race laps, winning time and `winners: [{ driver, constructor }]`. `python tools/archive-seed/generate.py --archive <local-file> --output <path>` writes a deterministic gzip file using the committed version and digest. Embed it with logical name `F1App.Facts.F1DbArchive`.

- [x] Add failing standard-library tests: two winners with the same race ID produce one race with two named winners; 1950 Indianapolis is excluded but 2000 US GP at Indianapolis is retained; missing race winner, duplicate identity, missing lookup or digest mismatch is rejected without replacing output. Run `python -m unittest discover -s tools/archive-seed` and verify red.
- [x] Implement the pinned projection using only named archive members; verify the SHA-256 before parsing; keep deterministic order and gzip timestamps, and publish the output only after validation. Generate the seed from the verified release. Assert real coverage (`1161` races, `77` seasons, `3` shared wins, latest `2026-12-06`) and two identical outputs. Embed the file in Telemetry so local builds and CI need no network to compile it.
- [x] Add a manual GitHub Actions job to download the versioned URL anonymously, cap the download time and bytes, run the tests and generator, and upload the candidate to a run artifact. No repo write permissions, no secrets and no production deployment. Document updating the pin and reviewing the asset in README. Run generator tests locally and validate workflow YAML with `actionlint`; do not dispatch without separate approval.

### Task 2: Offline runtime, race merge and shared-win counting

**Files:** `src/F1App.Domain/Facts.cs`, `src/F1App.Telemetry/Facts/RaceArchiveSeed.cs`, `src/F1App.Telemetry/Facts/RaceVaultService.cs`, `src/F1App.App/MauiProgram.cs`, `tests/F1App.Telemetry.Tests/RaceArchiveSeedTests.cs`, and existing `RaceVaultTests.cs`.

**Consumes:** embedded resource from Task 1. **Produces:** optional `RaceArchiveSeed` with `Version`, `Through`, and immutable `Races`; seed metadata on `RaceVaultSnapshot`; a trailing init-only `CoWinners` collection of `ArchiveWinner(Driver, Constructor)` and `IsSeeded` marker on `ArchivedRace` without changing legacy constructor call sites or SQLite. The main `Winner`/`Constructor` remain the first published winner, with the remaining entries in `CoWinners`.

- [x] Write failing tests, then run `dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --filter "FullyQualifiedName~RaceArchiveSeedTests|FullyQualifiedName~RaceVaultTests"`. Pin offline `LoadAsync` with throwing stub HTTP: 1,161 race rows, 77 seasons, real 1950 winner and attributed version. Test one synthetic shared race: both drivers earn one win, constructor earns one, race total remains one. For a seeded baseline with older and newer SQLite races, assert the newer date is appended and reading the raw SQLite rows still yields the pre-existing data. With fixed UTC dates, assert sync skips covered past seasons, still refreshes current stale season, and preserves the seed after a `403`. Add corrupt-resource/fallback coverage and keep the original no-seed `403` regression.
- [x] Add source-generated JSON reading of the embedded gzip, validate metadata and shape, register it only for Archive, and keep the existing no-seed path if the copy cannot be read. In `RaceVaultService`, use the seed through its last date and Jolpica rows strictly after that date without changing stored rows. Use the same covered-season predicate in `NeedsSyncAsync` and `MissingSeasonsAsync`; a covered current year remains refreshable under its existing TTL. Add `CoWinners` only to win computation; leave classification tables and their counts unchanged.
- [x] Rerun the focused tests and the whole Telemetry project. Measure one cold local load with and without the seed in an isolated cache; record observed time/allocations or report limitations, not a performance claim.

### Task 3: Visible attribution, search and safe detail links

**Files:** `src/F1App.App/Features/Archive/ArchiveViewModel.cs`, `src/F1App.App/Features/Archive/ArchivePage.cs`, `src/F1App.Telemetry/Facts/ArchiveRaceDetailResolver.cs`, and `tests/F1App.Telemetry.Tests/ArchiveRaceDetailResolverTests.cs`.

**Consumes:** `ArchivedRace.IsSeeded`, `CoWinners` and snapshot attribution from Task 2; `IRaceCalendarStore`. **Produces:** `ArchiveRaceDetailResolver.ResolveRoundAsync(int season, DateOnly raceDate, CancellationToken token)` returns a nullable Jolpica round only after a unique matching season and UTC race date. Each UI row carries the raw date and seed marker as well as the existing formatted values.

- [x] Add failing resolver tests for F1DB round 5 mapping to Jolpica round 6 via the date, two matches, zero matches, and unavailability. Run `dotnet test tests/F1App.Telemetry.Tests/F1App.Telemetry.Tests.csproj --filter FullyQualifiedName~ArchiveRaceDetailResolverTests` and verify red.
- [x] Use the existing cache-first calendar seam only when a seeded row is tapped. No unique match means stay on Archive and show “Jolpica race detail could not be verified.” Keep existing navigation for a Jolpica row. Bind persistent linked source/version/date/licence credit independently of transient status, and include both drivers in search, row text and accessibility text. Replace unconditional “a race opens” copy with the availability condition.
- [x] Rerun resolver and full Telemetry tests, check changed files with LSP, and build Windows and Android. In isolated clean app data, use Ailoha to inspect screenshots on both platforms: offline first open; search by the second shared winner; record table credit; seeded row with no calendar; credit and visible rows remain on a failed refresh. Exercise a seeded row with a verified date in a controlled calendar fixture or documented cached calendar and the unchanged cached Jolpica-row path. Record exact build/test results and screenshot locations in `docs/agent/findings.md`, update `docs/agent/tasks.md`, and run `git diff --check`.
