# Jolpica cache pilot runbook

**Status (2026-12-18):** `f1app-jolpica-cache` is the protected Cloudflare reader. GitHub Actions publishes to its
production KV through a separate writer every six hours (`17 2,8,14,20 * * *`, UTC); the reader's Cloudflare cron
is off. The [first hosted fill](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50185143173) and
[private Release enrollment](#acceptance-record) passed. Public builds remain unconnected. Snapshots expire 72
hours from fetch. Blacktop is separate. This pilot never serves OpenF1 or Formula 1 artwork.

## Staging checks before activation

1. Recheck the [Jolpica terms](https://github.com/jolpica/jolpica-f1/blob/main/TERMS.md) and [limits](https://github.com/jolpica/jolpica-f1/blob/main/docs/rate_limits.md). The pilot is anonymous and non-commercial; preserve the CC BY-NC-SA 4.0 data credit. See the [provider probe and Worker contract](../../tools/jolpica-cache/README.md).
2. With approval, use a distinct staging Worker name, HTTPS hostname, KV namespace bound as `JOLPICA_CACHE`, and SQLite-backed `JOLPICA_REFRESH` binding. Use a separate staging configuration with `crons = []` and fixture responses, not the all-zero local namespace. Verify status codes, age, attribution, KV convergence and refresh gate behavior in staging. Do not enable a real-upstream schedule until the owner approves recovery and separate real-upstream verification; enabling it sends upstream requests even with no alpha clients. Measure the Cloudflare budget and Jolpica reachability only after that approval.
3. Build a private verification candidate with `-p:JolpicaCacheOrigin=https://<staging-host>/`. The origin is public, not a secret. The URL must be bare HTTPS; HTTP, paths, query strings, and credentials are rejected. An omitted or invalid value uses the direct/local paths. Do not set `JOLPICA_CACHE_ORIGIN` in the repository until activation is approved.
4. Walk Season, Standings, and Archive → Race on Android and Windows. Use a cache-aware staging fixture for the cases below. Verify iOS separately on macOS CI; a successful Windows/Android build is not iOS evidence.

| Staging case | Acceptance |
| --- | --- |
| Fresh and 2 h stale snapshot | Rows match the corresponding Jolpica fixture; stale status is visible without horizontal clipping and TalkBack announces the same age once. Tap both attribution links. Fixture data is for private verification, not an alpha release. |
| Superseded selection | Change from a filled current season to a season with no rows. The new selection owns all rows and status, and a delayed old snapshot cannot restore the old age or rows. A direct success clears prior snapshot status. |
| Worker down, cache miss or expired | Try the direct path once per needed endpoint, within the Worker transport’s 2 s budget plus the existing direct gate. Keep usable SQLite data; a Worker miss is never reported as “not published.” |
| Direct provider 429 | Preserve the direct rate-limit status if no local calendar is available. If an optional race section fails, keep the classification and report that section as unavailable. |
| §T.1 acceptance | Empty required results and an empty replay input end with a readable terminal reason, not a spinner; a real failure is distinct and the screen reader announces the same status. |

## Private-alpha access

The live Worker requires an enrollment key for HTTP reads. Anonymous and wrong-key requests return `401`;
accepted keys can read published snapshots. Enrollment mitigates anonymous abuse; it does not prove app identity.
Use a Release private build and keep `JOLPICA_CACHE_ORIGIN` unset for public builds. See the
[Play attestation design](../superpowers/specs/2026-12-13-worker-access-design.md). The earlier
[HTTPS enrollment rehearsal](../agent/findings.md#2026-12-13--private-alpha-https-enrollment-rehearsal) verified
Standings on both Debug clients. Direct fallback returned `403` in that rehearsal; snapshot acceptance does not
verify direct fallback availability.

### 1. Issue one key per device

Use PowerShell in a private local session. The raw key stays in `$key`; the temporary Wrangler file contains only
its SHA-256 digest. The example initializes a one-device allowlist. When adding a device, keep the digests of all
other devices that should retain access; deploying this example unchanged replaces the previous allowlist.

```powershell
$bytes = New-Object byte[] 32
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
$key = [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')

$sha = [Security.Cryptography.SHA256]::Create()
try { $hash = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($key)) } finally { $sha.Dispose() }
$digest = [BitConverter]::ToString($hash).Replace('-', '').ToLowerInvariant()

$secretsFile = Join-Path $env:TEMP "jolpica-worker-secrets-$([guid]::NewGuid()).json"
@{ JOLPICA_ALPHA_KEY_DIGESTS = (ConvertTo-Json -InputObject @($digest) -Compress) } |
    ConvertTo-Json -Compress |
    Set-Content -LiteralPath $secretsFile -Encoding Ascii
```

Keep a private operator record of each device label and digest. Deliver the raw `$key` privately to its tester.
Never put the bearer key in shell history, screenshots, debug UI agents, tickets, the repository, or build metadata.
Do not use a Cloudflare deploy credential, `BLACKTOP_KEY`, or `PROXY_TOKEN` in place of the enrollment key.

### 2. Dry-run the live config, then deploy after approval

For a digest-only update to the existing protected reader, confirm the complete current allowlist and explicit
approval first. Append the new digest in memory and pipe the complete JSON array to `wrangler versions secret put
JOLPICA_ALPHA_KEY_DIGESTS`. Confirm the latest uploaded version is also the active one before patching it. Compare
candidate and active module bytes, runtime settings and bindings, then dry-run and promote the candidate using
`wrangler versions deploy`. The ETag can change on a secret-only update; it is not a code-only checksum. Recheck
that anonymous requests are denied, existing keys still work and the new key is accepted. Do not deploy from the
worktree just to update the allowlist. Update the operator's private allowlist record before the next change.

For **initial deployment or a reviewed code rollout**, use [the live config](../../tools/jolpica-cache/wrangler.live.toml).
It preserves the production KV, SQLite Durable Object and `workers.dev` route. Leave the reader's Cloudflare cron
empty and preview URLs disabled. A dry run alone does not prove Cloudflare accepts a KV ID. Do not deploy the
local-only `wrangler.toml` or the rehearsal fixture namespace to the live Worker.

```powershell
$wrangler = './tools/jolpica-cache/node_modules/wrangler/bin/wrangler.js'
$liveConfig = './tools/jolpica-cache/wrangler.live.toml'
node $wrangler deploy --dry-run --config $liveConfig --secrets-file $secretsFile
node $wrangler triggers deploy --dry-run --show-diff --config $liveConfig
```

Stop if either command fails, the target bindings differ, or the trigger diff reports a change. Check Cloudflare's
Domains & Routes for unexpected ingress before proceeding. After explicit live cutover approval, deploy the reviewed
code and the secret together. Adding the secret to the currently deployed anonymous code is not enough.

```powershell
node $wrangler deploy --config $liveConfig --secrets-file $secretsFile
```

### 3. Verify and enroll

Probe a populated snapshot over HTTPS. This example keeps the raw key out of `curl.exe` arguments by passing the
header over standard input. Expect **401** from the first request and **200** from the second once a snapshot exists.
With a valid key and an empty or expired cache, expect **404** instead. Recheck a revoked key
for **401**, verify a fresh scheduled `fetchedAt`, and confirm no alternate URL bypasses authorization.

```powershell
$year = [DateTime]::UtcNow.Year
$url = "https://f1app-jolpica-cache.f1mauiapp.workers.dev/v1/$year/calendar"
curl.exe -sS -o NUL -w '%{http_code}\n' $url
"Authorization: Bearer $key" | curl.exe -sS --header '@-' -o NUL -w '%{http_code}\n' $url
```

On an approved private build configured for that HTTPS origin, open **More → Settings → Jolpica private alpha** on
Android, paste the raw key, and select **Save key**. A missing or rejected key uses the normal direct/local path;
HTTP reads cannot trigger refresh. **Clear key** removes the device copy but does not revoke a copied key. Revoke
one key by removing its digest and promoting the updated allowlist. An empty allowlist denies all HTTP reads.
Roll back only to a reviewed authenticated version with the current allowlist, or disable HTTP ingress. Do not restore
anonymous reads, re-enable old keys, or stop cron merely to change access.

### 4. Build and download the encrypted private alpha

**Encrypted private alpha** is a manual workflow on `master`. It uploads only encrypted Actions artifacts, not a
GitHub Release. The public Releases APK, including `v0.1.0-alpha.6`, does not have the private cache origin and
cannot enroll. A `403 Forbidden` in that APK is not a rejection of a private enrollment key. On an enrolled private
build, verify 2026 Standings shows the **Jolpica snapshot** label; screens not served by the cache can still use
Jolpica directly. Before dispatch:

1. Generate a dedicated X25519 `age` identity with `age-keygen -o <private-path>/private-alpha.agekey`. Store the
   identity outside the repository and GitHub. Set the Actions **repository variable** `PRIVATE_ALPHA_AGE_RECIPIENT`
   to its public `age1…` recipient (`age-keygen -y <private-path>/private-alpha.agekey`).
2. Create the Actions environment **`private-alpha`**, restrict deployment branches to `master`, and require an
   approval if the repository permits it. Put one dedicated raw device key in the **environment secret**
   `JOLPICA_ALPHA_KEY`. The key must already be enrolled on the live Worker; never use a deploy credential or the
   digest allowlist. Keep separate keys for any other devices.
3. Verify anonymous `401` and enrolled `200` with a fresh scheduled `fetchedAt` using the probe above. In **Actions →
   Encrypted private alpha → Run workflow**, select `master`. The preflight makes the same requests, requires a
   snapshot no more than 90 minutes old, and encrypts the key before either build starts. Start the build shortly
   after a successful scheduled run; the refresh interval is longer than the preflight freshness window. The key is not available
   to the publish jobs or embedded in either package.
4. From the successful run's **Artifacts** section, download and extract the three outer artifact archives. They
   must contain only `F1App-private.apk.age`, `F1App-private-win-x64.zip.age`, and `jolpica-enrollment.txt.age`,
   respectively. GitHub retains the ciphertext for seven days. Decrypt on the recipient's machine with `age -d -i
   <private-path>/private-alpha.agekey -o <destination> <input.age>`. Keep the decrypted key outside the repo, logs,
   screenshots and clipboard history.
5. Enroll via **Settings → Jolpica private alpha → Save key** and check Standings against the Worker on Windows and
   Android. Use the key from the encrypted artifact on its assigned device and a separately enrolled key on the
   other device. Verify Android on a separate emulator; leave the installed APK and its settings untouched.
   Android builds use the stable repository signing keystore (`ANDROID_KEYSTORE_BASE64`,
   `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`); the package is
   `org.f1telemetry.companion` and the version code is the Actions run number. The first build signed by this key
   cannot update an older `com.companyname.f1mauiapp` or runner-debug install: uninstall that old app once, then
   install the new APK. Future private and public alpha builds share the signer and update in place. Record the
   Actions run, authenticated snapshot, and observations
   on both platforms.
   The Release packages do not ship Ailoha; use an approved Debug verification path on each platform or report
   the Ailoha check as unavailable.

If a recipient or device key is compromised, remove its digest in Cloudflare and rotate the recipient before
another dispatch. Artifact expiration does not revoke a downloaded device key.

### Acceptance record

- **Build:** [run 50237431386](https://github.com/aeleftheriadis/F1MauiApp/actions/runs/50237431386) passed on
  the branch-restricted acceptance environment at `556a122`. Downloaded three age-encrypted artifacts only:
  Android APK, Windows ZIP and the assigned Windows enrollment key. Decrypted locally; no plaintext upload.
  The one-off 12-hour freshness allowance was not carried into that historical run; the normal preflight window is now 72 hours (corrected 2026-12-19 to match the Worker snapshot expiry).
- **Windows:** Media → Settings → Jolpica private alpha → Save key; People → Facts → More options → Standings.
  Reopened after the allowlist update and verified 25 drivers and 11 teams with the Jolpica snapshot label.
- **Android:** installed on an isolated API 36 emulator. More → Settings → Jolpica private alpha → Save key;
  More → Facts → More options → Standings. Used a separate Android key from the operator's Windows DPAPI store
  and verified the same 25 drivers and 11 teams. The owner's Android installation was not changed.
- **Worker and evidence:** anonymous `401`; both keys `200` on the same 2026 snapshot fetched at
  `2026-12-18T08:23:05.038Z`. The only version change was the approved digest addition. Release does not include
  Ailoha; see the [native UI checks and screenshot names](../agent/findings.md#2026-12-18--private-alpha-release-acceptance).

## Pending refresh recovery

Repeated `Jolpica refresh blocked: pending claim` warnings on later ticks signal a refresh whose outcome cannot be confirmed. A warning during an overlapping run can also mean the first run is still active. Check for a preceding scheduled exception and `Jolpica refresh throttled until <UTC timestamp>` in the affected environment. KV reads are independent of the gate and continue until the snapshots reach their normal expiry.

1. With approval, remove the affected environment's trigger explicitly with `crons = []`. [Cloudflare Cron Trigger changes](https://developers.cloudflare.com/workers/configuration/cron-triggers/) can take up to 15 minutes to propagate. Separately verify that no refresh is still running; trigger removal alone does not establish that the coordinator is idle.
2. Establish the earliest safe retry from the available throttle record and provider guidance. If the safe time is unknown, leave the trigger paused; do not assume waiting one hour or even until KV expiry is sufficient. Deploying with the same Durable Object identity does not reset a pending claim.
3. Before any hosted unblock, the owner must approve a private, audited way to update the existing coordinator state to a verified safe deadline, plus the time and conditions for resuming the trigger. The coordinator stores its marker through Durable Object KV methods; [Data Studio's documented SQL-only view](https://developers.cloudflare.com/durable-objects/observability/data-studio/) does not confirm that the marker can be inspected directly. No private reset code is implemented and no hosted operation is authorized here. Never expose a public unlock, rotate `jolpica-refresh`, or clear storage to resume.

## Rollback

- **New clients:** Remove the public `JOLPICA_CACHE_ORIGIN` workflow variable and rebuild. Verify the build has no matching `AssemblyMetadata` and that the three screens use their direct/local paths. Do not change Sentry or Blacktop.
- **Installed clients:** With approval, withdraw or disable the Worker route and its cron; installed clients cannot lose their compiled origin, but will do bounded direct fallback. Exercise it with a staging candidate first: confirm the HTTPS snapshot endpoint is no longer served, clients fall back within budget, and no refresh runs at the next former cron tick. Verify direct-provider request headroom before activating or rolling back broadly.
- Do not publish an alpha until staged measurements, device and rollback evidence are recorded, and the owner explicitly approves activation.

## Local evidence and limits

Run `npm --prefix tools/jolpica-cache test` from the repo root. The fixture-only suite verifies fail-closed admission and failed throttle settlement across a coordinator restart. The outage rehearsal calls the actual Worker handlers and checks cold miss, scheduled fill, preservation through upstream 503, and a miss at exactly 72 h. It makes no network requests and does not verify installed-client fallback or hosted KV behavior.

**403 handling (2026-12-19):** an upstream `403` (for example a Cloudflare challenge) stops the batch and persists the same cooldown path as `429`; existing snapshots remain served. It never bypasses the challenge and never forwards challenge HTML. Public builds remain direct-only; see [handling Jolpica 403](../research/2026-12-19-jolpica-403-handling.md).

**Refresh gate locally verified (2026-12-06):** With Wrangler 4.171.0 on loopback and isolated local KV and Durable Object storage, the fixture's `/__scheduled` event resolved the `jolpica-refresh` RPC and filled the calendar. The public route, wired only to KV, went from 404 to 200. This is a synthetic development event, not an enabled cron or real provider request. It does not verify hosted outages, quotas, or rollback.

In the earlier pilot rehearsal on Windows with Wrangler 4.171.0 on loopback, a fixture-only scheduled run filled local KV, and a second run with upstream 503 preserved all snapshots. Each row below is 100 sequential reads; times are application-request p50/p95 in milliseconds. “Cold” is a **KV miss**, not a Cloudflare cold start. The direct standings fixture is two requests; both tables come in one Worker response.

| Route | Direct fixture p50/p95 (ms) | Cold KV miss p50/p95 (ms) | Warm Worker during outage p50/p95 (ms) |
| --- | ---: | ---: | ---: |
| Calendar | 5.39 / 6.91 | 7.12 / 12.55 | 6.60 / 9.17 |
| Standings pair | 10.77 / 16.16 | 6.38 / 8.70 | 6.83 / 10.39 |
| Classification | 5.66 / 7.68 | 6.11 / 8.51 | 7.87 / 11.66 |

**300/300 warm reads succeeded while the direct fixture returned 503.** The fixture counted four upstream calls in each scheduled run and zero from any public read. This demonstrates local outage behavior, not hosted latency, capacity, availability, or provider acceptance from a Cloudflare IP.
