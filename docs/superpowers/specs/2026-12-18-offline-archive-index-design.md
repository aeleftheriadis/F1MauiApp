# Offline Archive index

**Approved approach:** the owner approved proceeding after the [source evaluation](../../research/2026-12-18-archive-history-sources.md) recommended an attributed offline F1DB index. The details below keep production unchanged and define how Archive handles shared wins and provider identities.

> **2026-12-19 update:** [Bundled F1DB detail](../../agent/findings.md#2026-12-19--f1db-offline-detail-and-weekend-source-label) superseded the calendar-only opening rule below. Covered races open classification, qualifying and pit stops offline; no offline lap-chart claim.

## What the user gets

On a clean offline install, Archive opens with searchable race winners and win records, starting in 1950. It displays the embedded release and its last race date with a persistent `F1DB · CC BY 4.0` credit, link and adaptation notice. Previously saved data stays in SQLite. Current and future race winners can still refresh through Jolpica; an HTTP failure remains visible without hiding the already-loaded list or the credit. If the embedded data is unavailable, the existing Jolpica-only path still works as before.

A shared win appears as one race with both drivers named. The driver's table credits each winner once; the constructor table credits a constructor only once for that race. Pole, podium and fastest-lap coverage stays tied to the existing locally saved tables, not inferred from the index.

Tapping a seeded race opens the existing Race Detail only when Jolpica's season calendar has exactly one published race on that UTC race date. Use the matched Jolpica round, never the seed round as a fallback. With no unique match or no available calendar, keep Archive visible and explain that the race detail could not be verified. No promise of offline classification, qualifying, pit stops or lap charts. A Jolpica-origin row still opens detail as it does today.

## Approaches considered

- **Bundle the compact F1DB index:** the selected approach. An exact release and SHA-256 pin make generation reproducible. A committed, attributed artifact lets local and release builds use the last reviewed seed even if upstream is down. GitHub Actions regenerates a candidate only on a deliberate refresh, not on normal builds or the six-hour Jolpica schedule.
- **Fetch Jolpica's delayed dump or extend the scheduled historical scan:** not selected. The documented dump endpoints were challenged too, and the production writer has narrow current-season quotas and contracts. Keep it unchanged.
- **Download F1DB directly from the phone:** not selected. A 5.9 MB upstream archive and first-launch network dependency are unnecessary for a roughly 27 KB compressed projection.

## Boundaries

- Source: anonymous, free F1DB public release, CC BY 4.0 with source, version, licence link and modification credit.
- First asset: `v2026.23.0`; exclude 1950–1960 Indianapolis 500s under ADR-013. The measured result is 1,161 races and 77 seasons, including three shared victories, through 2026-12-06. Never turn unpublished or missing values into invented data.
- Use the embedded index for its covered history. Keep Jolpica SQLite rows untouched, append published rows after the seed's last UTC race date, and do not request the seed's covered historical seasons on every device. Retain the current-season TTL and follow-on season behavior. No schema migration.
- Keep existing Jolpica race-detail, classification and record-backfill routes, auth, cache contracts and six-hour workflow unchanged. No new dependencies, credentials, hosts, commits, pushes or hosted runs without separate authorization.
- Verify the user-visible change on Windows and Android through Ailoha, including a clean offline start. Verify the generator independently from the app build.
