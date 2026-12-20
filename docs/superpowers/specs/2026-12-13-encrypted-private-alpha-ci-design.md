# Encrypted private alpha builds in GitHub Actions

## Goal

Build the Android APK and Windows ZIP on GitHub Actions, not on the operator's machine. The repository and workflow run are public; only the ciphertext is downloadable by repository readers. Keep the existing public prerelease and installed app settings unchanged.

## Design

- Add a separate, manual-only workflow restricted to `master`. Reuse the public workflow's test, SDK, workload, and Release publish conventions. No release publishing, iOS job, or Cloudflare deployment in this workflow.
- Include only the canonical Jolpica HTTPS origin in the packages so enrollment appears in Settings. Do not set the public workflow's origin, and never provide a Jolpica enrollment key or allowlist to a build job. Testers enter device keys in Settings after download and decryption.
- Operators configure a dedicated `PRIVATE_ALPHA_AGE_RECIPIENT` Actions repository variable with an `age` public recipient. The private identity stays off GitHub. The operator adds one dedicated device key as the `JOLPICA_ALPHA_KEY` secret in the protected `private-alpha` environment. Only the preflight job reads it. After checking the live Worker, it pipes the key into `age` and uploads `jolpica-enrollment.txt.age` as a separate file. Other devices use their own keys; never bake a key into either installer.
- Fail if the recipient or key is missing or invalid. Each build job encrypts its package on the same runner before upload. Upload only the named `*.age` outputs with short retention; never upload, cache, or attach plaintext to a GitHub Release.
- Do not replace an existing APK as part of this work. An Android in-place update must match both its package ID and signing certificate. If the CI signer differs, verify on a separate emulator rather than uninstalling the user's copy. This design does not introduce a signing key or change Android application identity.

## Gates

1. Verify anonymous `401` and enrolled `200` with a fresh scheduled snapshot on the live Worker before dispatching. The protected preflight job repeats the check with the dedicated device key and rejects missing, future, or over-72-hour-old snapshots (corrected 2026-12-19 from 90 minutes). It does not trigger a refresh.
2. Verify workflow syntax and the fail-closed encryption path before dispatch. A successful hosted run must expose only encrypted APK and ZIP artifacts; decrypt privately to verify their contents.
3. Device acceptance is separate from build success. Verify enrollment and Standings on Windows and Android, and record what was actually observed. Release builds do not include Ailoha; do not claim Ailoha verification without an approved Debug verification path on both targets.
