# Native Android crash frames: what the scrubber sees, and what it should remove

**Question.** Plan §S.2 claims "paths are scrubbed" and admits that an Android *native* crash is a different payload
shape from a managed one. Which fields does that shape carry, do any of them identify the reader rather than the app,
and does `Diagnostics.ScrubPaths` need to walk them?

**Date.** 2026-11-29. **Method.** Measured against the packages the repo actually restores: Sentry 7.1.0
(`~/.nuget/packages/sentry/7.1.0`), `Sentry.Bindings.Android` 7.1.0 embedding sentry-java **8.65.1** and sentry-native
**0.17.6**, plus the .NET SDK property surface read by reflection on the `net10.0-android36.0` assembly. No device, no
emulator, no live DSN — that is the part that stays unverified and is listed with steps at the end.

## 1. What `CrashDigest.Scrub` recognises today

`src/F1App.Telemetry/Diagnostics/CrashDigest.cs` holds one regex, three alternatives, one replacement:

| Pattern | Example matched | Becomes |
| --- | --- | --- |
| `[A-Za-z]:\Users\<segment>` | `C:\Users\eleft\AppData\Local\f1\logs\app.log` | `%USERPROFILE%\AppData\Local\f1\logs\app.log` |
| `/Users/<segment>` | `/Users/ada/data/x` | `%USERPROFILE%/data/x` |
| `/home/<segment>` | `/home/ada/data/x` | `%USERPROFILE%/data/x` |

Only the account segment is replaced; the rest of the path stays so the frame still reads as a location inside the app's
own directory. The Android prefixes a native payload can contain match **none** of the three:

* `/data/user/0/<package>/…` — `data` is not one of the three anchors.
* `/data/app/~~<random>/<package>-<random>/…` — same.
* `/system/lib64/…`, `/apex/…` — same.

So the answer to "would the scrubber touch an Android path" is no, by construction, and the only open question is
whether that is the right outcome.

**App or person?** `/data/user/0/` is identical on every device that has the app installed, with `0` being Android's
primary user profile (a work profile would be `10`): it names the package. The `~~…` and `-…` segments in
`/data/app/~~<x>/<pkg>-<y>/` are regenerated per install, so they are a pseudonymous handle for *this installation* —
the same class of identifier as a session id, not a name, an account or a machine. Nothing in either path is derived
from the reader. That is the distinction the scrubber exists for: `AGENTS.md` and ADR-028 state it as "the account name
is the only part of a trace that identifies the person rather than the bug".

## 2. The two payload shapes, measured

| Shape | Frame identifier | Written by | Walked by `ScrubPaths` today |
| --- | --- | --- | --- |
| Managed exception | `SentryExceptions[].Stacktrace.Frames[].FileName` — `…/src/F1App.App/Services/Diagnostics.cs` | sentry-dotnet | yes |
| Android native (NDK) | `debug_meta.images[].code_file` — the absolute path from `/proc/self/maps` | sentry-native 0.17.6 | no |

Evidence for the native shape: `libsentry.so` inside `sentry-native-ndk-0.17.6.aar` carries the literals `code_file`,
`debug_meta` and `images`; the Java core AAR carries none of them, which is why a native event's paths are the native
SDK's business. On the .NET side the field is reachable — reflection on `Sentry.dll` 7.1.0 reports
`SentryEvent.DebugImages : List<Sentry.Protocol.DebugImage>` with `CodeFile`, `DebugFile`, `DebugId`, `CodeId`, `Type`,
`ImageAddress`, `ImageSize`, `DebugChecksum`.

**Correction to plan §S.2.** There is no `contexts.android` block. No class in `sentry-android-core-8.65.1` writes a
context key `android` (its processor sets `device`, `os`, `operating_system`, `app`, `runtime`, `user`, `threads`,
`tags`), sentry-native's libraries contain no such key, and the Sentry event-payload docs have no Android context. The
"app install path and activity name" the plan expected are not in a context at all: the install path is only ever
`debug_meta.images[].code_file`, and the activity appears as a breadcrumb/navigation detail (a class name), never as a
filesystem path.

## 3. The hook's reach — the bigger half of the gap

A native crash is captured by the **embedded Android SDK**, not by sentry-dotnet, and `BeforeSend` is not applied to
events that originate there unless it is asked for:

> `Native.EnableBeforeSend` — "When enabled, the `BeforeSend` callback configured on `SentryOptions` will also be
> invoked for events that originate from the embedded Android SDK." Default: **false**. Marked experimental.
> — `docs/platforms/dotnet/guides/android/configuration/native-options/` (sentry-docs, `native-options.mdx` §"Before Send")

The property exists in the restored assembly as `SentryOptions+NativeOptions.EnableBeforeSend` (`bool`), alongside
`EnableNdk`, `TombstoneEnabled` and `AttachScreenshot`. `Diagnostics.StartSentry` sets none of them.

And such an event is possible in a DSN build, because NDK crash handling is **on by default**:
`sentry-android-core-8.65.1`'s `SentryAndroidOptions` initialises `enableNdk = true`
(sentry-java `release/8.65.1`, `SentryAndroidOptions.java:188`), the same page gives `Native.EnableNdk` a default of
`true`, and the `sentry-android-ndk` + `sentry-native-ndk` AARs are part of the package that is restored.

So "paths are scrubbed before they leave the process" is currently false for a native crash **twice over**: the hook is
never called for that payload, and if it were, it walks exception frames only.

## 4. Per-field decision

| Field | What a native/embedded-Android event puts there | Names | Verdict |
| --- | --- | --- | --- |
| `debug_meta.images[].code_file` | absolute path from `/proc/self/maps`: `/data/app/~~<x>/<pkg>-<y>/base.apk`, `…/lib/arm64/libmonosgen-2.0.so`, `/system/lib64/libc.so`, `/apex/com.android.runtime/lib64/bionic/libc.so` | the app, plus one random per-install segment | **leave** — no home directory, and the path is the frame's only handle back to a symbol file; rewriting it would trade a symbolicated frame for nothing |
| `debug_meta.images[].debug_file`, `debug_id`, `code_id` | symbol file name/id; on Android native these are names (`libmonosgen-2.0.so`, a build id), not paths | the build, not the reader | **leave** (see the open item about managed PE images below) |
| `contexts.device` | model, brand, family, screen density/dpi, boot time, orientation, emulator flag | the device family — fingerprint material, but no filesystem path and no name | **leave** (not a path question; nothing this scrubber could do) |
| `contexts.os`, `contexts.runtime` | `os.name`/`os.version` (`Android`/API level), runtime `.NET` version | the platform | **leave** |
| `contexts.app` | app version/build, `app_start_time`, `in_foreground` | the build of this app | **leave** |
| `tags` | `device.brand`, `device.family`, `device.model`, `os.name`, `os.version`; `isSideLoaded`, `installerStore` when sideloaded; `user` on the managed path only when PII is on | installer package names the store, not the person | **leave** — the app sets no tag of its own (`SetTag`/`Scope` appear nowhere in `src/`) |
| `extra` | nothing: `SetExtra`/scope extras are used nowhere in `src/`, and the native SDK writes no path there | — | **leave** |
| `server_name` | the device's hostname, which on a laptop is often the person's name | the person | **already removed** (`sentryEvent.ServerName = null`) — but only when the hook runs |
| `user` | none: `SendDefaultPii = false` and the app never sets a user | — | **leave** |

**Decision.** Nothing in the native shape is a home directory, so `ScrubPaths` gains no walking of `DebugImages`, and
`Native.EnableBeforeSend` stays off. Pinned by
`CrashDigestTests.Scrub_KeepsAndroidInstallPathsAndStillTakesOutAHomeDirectory` (an NDK-shaped `debug_meta` fixture that
must come through unchanged, plus a control showing the rule is the path *shape*, not the payload key) and by the
remark on `Diagnostics.ScrubPaths`.

**Why not flip `Native.EnableBeforeSend` anyway.** It is the switch that would let the existing hook see native events,
but it buys no removal here (§4), it is marked experimental with a documented risk of losing optional properties in the
.NET↔Java round trip, and this lane may not build the app project, so the change could not be verified. If a future
field turns out to carry a home directory, that switch is the first thing to turn on, then walk `DebugImages`.

**Out of this lane, noted while reading the SDK.** sentry-dotnet fills `debug_meta.images[].debug_file` for *managed*
assemblies from the PE debug directory (`Sentry.Internal.Extensions.PEDebugImageData` has `DebugFile`), which is the
**build machine's** path — a CI or developer directory, not the reader's. It is not touched by this scrubber today and
is not part of plan §S.2; it belongs in a separate check.

## 5. What a device check would still add

* The real inventory of a native payload: which fields sentry-native 0.17.6 actually emits on this app's ABI, and
  whether `debug_meta.images[].code_file` is the string shape assumed in §4 (`/data/app/~~…`, `/data/user/0/…`) or
  something else on the target API level.
* Whether an out-of-process native crash reaches `BeforeSend` at all, i.e. whether `Native.EnableBeforeSend = true`
  has any effect on the NDK path in .NET 7.1.0 — the docs sentence is about "events that originate from the embedded
  Android SDK", which the NDK outbox arguably is, and this has never been observed in this project.
* Whether a per-install `distinct_id` or any `user` block appears despite `SendDefaultPii = false`. Sentry's Android
  SDK does generate an installation id (`AndroidOptionsInitializer` → `Installation.id`), but where it is serialised
  when PII is off was not established here.
* A tombstone-shaped payload (`Native.TombstoneEnabled`, default **false**, Android 12+) — a different producer again
  (`ApplicationExitInfo`), never seen from this project.

### Steps for that check later

1. Build an Android package with a DSN and a debug config (the app is `org.f1telemetry.companion`;
   `SentryDsn` is injected from `$(SentryDsn)`, see `src/F1App.App/F1App.App.csproj`).
2. Install and launch on the emulator used by the Android lane; confirm the SDK started:
   `adb logcat -d -s Sentry:* | tail -40`.
3. Crash it natively: `adb shell pidof org.f1telemetry.companion` → `adb shell kill -11 <pid>`. The process dies with
   SIGSEGV; sentry-native writes the crash envelope to the app's outbox.
4. Relaunch, wait for the send, then read the envelope instead of the wire (there is no relay):
   `adb shell run-as org.f1telemetry.companion ls cache/sentry/outbox` (debuggable build) and
   `adb shell run-as org.f1telemetry.companion cat cache/sentry/outbox/<file>` — the envelope body is the event JSON.
   If the file is already gone, `adb logcat -s Sentry:*` shows what was sent and when.
5. Read the event JSON against §4: `debug_meta.images[].code_file`, `contexts.*` keys, `tags`, `extra`, `user`. Add a row
   for anything new; if a row contains a home-directory shape, that is the moment to extend the scrubber.
6. Repeat with `options.Native.EnableBeforeSend = true` plus one log line at the top of `ScrubPaths` printing
   `DebugImages`/`Contexts`, and confirm the hook is entered for the native event. Remove the log line afterwards.
7. Record the tombstone path (`adb shell ls /data/tombstones`) in `docs/agent/findings.md`; this lane may not edit that
   file, so the entry is left to the parent.

## 6. Sources

* `src/F1App.Telemetry/Diagnostics/CrashDigest.cs` — the three path rules and the `%USERPROFILE%` replacement.
* `src/F1App.App/Services/Diagnostics.cs` — `StartSentry` and the `BeforeSend` hook.
* `~/.nuget/packages/sentry/7.1.0/lib/net10.0-android36.0/Sentry.dll` — reflection: `SentryEvent.DebugImages`,
  `DebugImage.CodeFile`/`DebugFile`, `SentryOptions.Native.EnableBeforeSend`.
* `~/.nuget/packages/sentry.bindings.android/7.1.0/lib/net10.0-android36.0/` — `sentry-android-core-8.65.1.aar`,
  `sentry-android-ndk-8.65.1.aar`, `sentry-native-ndk-0.17.6.aar`.
* sentry-java `release/8.65.1`: `SentryAndroidOptions.java:188` (`enableNdk = true`),
  `AndroidOptionsInitializer.java:546` (`Installation.id` → distinct id).
* sentry-docs `docs/platforms/dotnet/guides/android/configuration/native-options.mdx` — `Native.EnableNdk` (default
  true), `Native.EnableBeforeSend` (default false, experimental), `Native.TombstoneEnabled` (default false).
