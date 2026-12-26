# F1 Telemetry Companion Constitution

## Core Principles

### I. Keyless, Anonymous Public Data Only

Every data source MUST be public, free and anonymous: no API key, no OAuth, no account, no payment.
A credential MUST NOT be shipped in the client. Each provider MUST sit behind its own `RequestGate`,
because free-tier limits are per source. An endpoint's base URL, auth need, rate limit and licence MUST be
measured with one real request and recorded before an adapter is written for it.
Rationale: a sideloaded open-source app cannot keep a secret (ADR-001).

### II. Nothing on Screen Is Generated

A coordinate, speed, time or classification that is not in a provider payload MUST NOT be drawn. A failed
load MUST state the reason. Any simulated view MUST be labelled as simulated in the visible text and in the
accessibility text.
Rationale: a mock that can be mistaken for real timing misleads the reader (ADR-002).

### III. Measured, Not Assumed

A claim about a provider, a rate limit, a payload shape or a performance cost MUST cite a measurement
stored under `docs/`. Performance-critical code MUST carry a BenchmarkDotNet measurement before and after
a change. "It worked in a blog post" is not evidence.
Rationale: this repository's history is a list of corrections of things that were assumed.

### IV. Current Work Wins; Stale Work Never Lands

Every load MUST carry a generation. A completion from an older generation MUST NOT change state, notify the
UI or write an error. A usable earlier result MAY stay visible after a failure, and then MUST be named
separately from the failure in the status text. A refresh that is only partly answered MUST NOT shrink a
fuller cache; it keeps the earlier rows and the age of the oldest row.
Rationale: the Track, Results and Facts defects fixed on 2026-12-25/26 were all stale or partial writes.

### V. A Fix Ships With a Check That Failed First

A behaviour change MUST come with a deterministic test or managed check that fails without the change and
passes with it. Tests MUST NOT depend on a live provider, the real clock or the network. Mock only external
boundaries; never mock domain logic.
Rationale: the reviewer regressions of 2026-12-26 were confirmed by a red run before any code changed.

### VI. Licences Are Stated on Screen

Freely licensed media MUST carry author and licence beside it. Formula 1's own artwork MAY be hotlinked as
the provider publishes it, MUST NOT be copied, cropped or stored, and MUST be credited on screen. Map tiles
MUST show their attribution. An image with no usable licence or credit MUST NOT be shown.
Rationale: ADR-010, ADR-016, ADR-019.

## Technology Constraints

- .NET MAUI app in C# only: no XAML (ADR-004), nullable reference types, file-scoped namespaces.
- Drawing in `F1App.Visuals` on a software `SKCanvasView`, pre-rendered geometry (ADR-005, ADR-029).
- Persistence is hand-written SQL on `Microsoft.Data.Sqlite`; no ORM (ADR-006).
- Central Package Management: versions live in `Directory.Packages.props`, no `Version` attribute in a csproj.
- `System.Text.Json` for payloads; no third-party JSON library.
- No new dependency unless the need cannot be met by the .NET BCL or a package already referenced.
- `ILiveTelemetrySource` is the only seam between ingest and state; one replay at a time (ADR-007).

## Delivery and Review Workflow

- Work lands on `master` only through a pull request; `master` builds the alpha release (ADR-026).
- Every PR to `master` bumps the app version in the csproj and both alpha workflows; current-version
  references in `README.md` and `docs/deploy/ci.md` move with it.
- Commits follow Conventional Commits. No manual deployment.
- Before a PR claims a state works: the unit tests, `dotnet format --verify-no-changes` on the non-MAUI
  projects, and a Debug build for Windows and Android.
- A user-visible change MUST be exercised on the Windows desktop app and on Android with the Ailoha agent,
  with a screenshot per platform. If a state cannot be produced, the PR MUST say so and leave it unverified;
  it MUST NOT be simulated.
- An item blocked on an owner decision, a live session, a physical device or a human check MUST be recorded
  as blocked with the reason. It MUST NOT be marked done, and it MUST NOT be worked around.

## Governance

This constitution restates the rules of `AGENTS.md` and `docs/adr.md` for Spec Kit specs. Where it and
`AGENTS.md` differ, `AGENTS.md` wins and this file is amended to match.

- Amendments MUST record the date and increment the version: MAJOR for a removed or redefined principle,
  MINOR for a new principle or section, PATCH for wording.
- A spec, plan or task list MUST be checked against these principles before implementation; a conflict
  MUST be raised with the owner, not resolved silently.
- A principle that proves wrong MUST be corrected in this file and in the ADRs in the same change, with
  the correction recorded in `docs/agent/findings.md`.

**Version**: 1.0.0 | **Ratified**: 2026-12-26 | **Last Amended**: 2026-12-26
