# Domain Docs

How the engineering skills should consume this repo's domain documentation when exploring the codebase.

**Layout: single-context.** One vocabulary for the whole repo, one place for decisions.

## Before exploring, read these

- **`docs/adr.md`** — every architecture decision this project has taken, in one numbered file (ADR-010 images, ADR-017
  responsive layout, and so on). Read the decisions that touch the area you are about to work in. **This repo keeps ADRs
  in a single file rather than a `docs/adr/` directory**; read the file and find the ADR by its number.
- **`AGENTS.md`** at the root — the project's own rules, which override anything here: open APIs only, no simulated data,
  era labels wherever coverage is partial, central package management, and no commits without an explicit instruction.
- **`docs/plan.md`** — the measured record of what is built, what is priced but not built, and why. Sections §A–§M carry
  the evidence, including the numbers that were measured from the providers.
- **`docs/research/`** — one file per measured question (endpoint audits, identity sources). If a claim about a provider
  is not in here or in §plan, it has not been verified.
- **`GLOSSARY.md`** at the root, if it exists. It does not yet: the shared vocabulary currently lives in `AGENTS.md`
  (data sources, replay, provider seams) and in `docs/plan.md` (§K for endpoints). `/domain-modeling` creates the glossary
  lazily, the first time a term actually needs pinning down — do not create it speculatively.

If any of these files don't exist, **proceed silently**. Don't flag their absence; don't suggest creating them upfront.

## File structure

```
/
├── AGENTS.md                 ← project rules, the closest thing to a glossary today
├── docs/
│   ├── adr.md                ← every ADR, numbered, one file
│   ├── plan.md               ← what is built, measured, and priced
│   ├── research/             ← one file per measured question
│   └── agent/                ← context.md, tasks.md, findings.md, delegation.md
└── src/
    ├── F1App.Domain/         ← records and pure rules
    ├── F1App.Telemetry/      ← providers, clients, caches
    └── F1App.App/            ← MAUI screens
```

## Use the project's vocabulary

When your output names a domain concept (in an issue title, a refactor proposal, a hypothesis, a test name), use the
term this project already uses. The ones that have caused drift before:

- **provider seam**, not "adapter": `ILiveTelemetrySource` is the only seam between ingest and state.
- **replay**, not "live": the app replays a recorded session; only the Pit wall's opt-in observes real timing.
- **era label**: a count that starts late says where it starts ("since 1994", "since 2011", "since 2023") — never
  "all time".
- **no data, no screen**: a field with no citable source loses its screen rather than getting a placeholder.

If the concept you need isn't established anywhere, that's a signal: either you're inventing language the project
doesn't use (reconsider) or there's a real gap (note it for `/domain-modeling`).

## Flag ADR conflicts

If your output contradicts an existing ADR, surface it explicitly rather than silently overriding:

> _Contradicts ADR-017 (two arrangements, never a separate desktop build), but worth reopening because…_
