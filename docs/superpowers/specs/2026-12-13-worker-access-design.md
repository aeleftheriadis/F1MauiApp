# Worker access: private alpha and Play attestation

**Decision (2026-12-13):** Use a private-alpha credential now to reduce anonymous access, not as evidence of app identity. Plan server-verified app identity for both Workers after Google Play distribution. Keep the existing endpoints unchanged while the alpha is developed and verified; schedule any cutover separately.

## Phase 1 — private alpha, not app attestation

- Leave Blacktop's existing token and upstream key separate and unchanged. Add one independently revocable Jolpica read key per enrolled installation. Generate 32 random bytes, encode as unpadded base64url, and provision it out of band to the tester. Store a SHA-256 digest allowlist in the Worker secret `JOLPICA_ALPHA_KEY_DIGESTS`; never distribute a Cloudflare deploy credential, Blacktop provider key, or a compiled client secret.
- The private build gets only the existing HTTPS origin at build time. Settings exposes a masked write-only key entry, a saved/not-saved status, and a clear action. Platform `SecureStorage` holds the provisioned key and associates it with that exact configured origin. Never prefill it or expose it in logs, diagnostics, screenshots, telemetry, redirects, or fallback requests.
- Require `Authorization: Bearer <key>` for HTTP access to Jolpica before any KV read. Missing or invalid keys must not read KV or access upstream; absent or invalid server configuration must deny access. HTTP must not trigger refresh. For missing/rejected enrollment, the app uses the existing direct/local Jolpica path and preserves its pacing and status handling. Cron and cache format stay unchanged.
- Verify locally and in a private Windows/Android candidate before asking to change the live Worker. Once strict access is enabled, rollback may disable the HTTP ingress or restore a known authenticated version, never silently reopen anonymous reads.

## Phase 2 — app identity after Play distribution

- Start with a Google Play internal test track. Confirm production application ID, Play App Signing certificate, minimum approved release, API enablement, tester entitlement, and quota on a real Play-installed build. Use [Google Play Integrity](https://developer.android.com/google/play/integrity/standard); decode the verdict server-side. The Android app never receives provider or Google server credentials.
- Require the expected package, Play signing certificate, approved version, `PLAY_RECOGNIZED`, acceptable device integrity and `LICENSED` for this Play-only rollout. Check freshness and bind proof to the intended request, including the target Worker, method and normalized route, and use a server-issued one-time challenge. Consume the challenge atomically before accessing protected data. Start with per-request proofs; any future session optimization must be sender-bound and preserve replay resistance and revocation.
- Put one verifier in front of both Workers. Make upstream Workers reachable only via private service bindings, with public/custom/preview routes disabled and token-only access retired. Keep operator deploy and scheduled execution independent of user access. Rate-limit the public verification entry and protect provider quotas; genuine apps can still be automated.
- When identity is mandatory, unsupported platforms, older clients and unavailable/failed verdicts do not get Worker access. Windows can continue with direct public data; this plan makes no Windows attestation claim. Keep the existing open-provider policy for direct data. If a separate Android store is intended, it must have its own verified attestation path; do not extend Play verdicts to a different store.
- Define the phase-2 implementation and deployment only once the real Play candidate can produce the required verdict and we know the operational limits. Require real-device evidence for valid requests and rejection of missing, stale, reused, wrong-app and wrong-route proof; verify that no alternate route bypasses the verifier.

## Alternatives

A compiled key would be recoverable from the shipped app. An operator-provisioned key reduces current exposure without pretending to attest the binary. Play Integrity provides the app-identity signal after the signing and distribution prerequisites are in place. We deliberately do not use Windows device health or an API key as substitutes for app attestation.
