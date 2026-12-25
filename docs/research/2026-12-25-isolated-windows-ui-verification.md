# Isolated Windows UI verification — 2026-12-25

## Read-only host preflight

Windows 11 Pro x64, build 26300, 12 logical processors and about 15.9 GB RAM. `HypervisorPresent=True`; the separate
firmware WMI flag returned `False`, so this does not certify Sandbox startup. The shell is not elevated.
`Win32_OptionalFeature` reports `Containers-DisposableClientVM` at `InstallState=2` ([disabled][wmi]). No Sandbox
launcher, current-user Sandbox package, `wsb`, or `winapp` was found. A narrow name scan found no enabled local test
account; this does not rule out an existing account with another name. No accounts, settings, privileges, or optional
features were changed. No app, probe, or Sandbox was launched.

## Recommended on this machine: a dedicated standard local account

Use an owner-designated existing test account, or have the owner create `F1UiTest` via **Settings → Accounts → Other
users → Add account → I don't have this person's sign-in information → Add a user without a Microsoft account**.
Keep it a **Standard User**. [Microsoft's account instructions][accounts] cover both choices. Switch to that account
and sign in interactively. Do not share the password and do not copy any owner AppData, registry, secrets, or preferences.
The profile separates the app's cache/settings but still shares the OS and network; use Sandbox for a stronger boundary.

1. Stage only the exact full `win-x64` app output and the portable Ailoha distribution (`ailoha.exe` and
   `libSkiaSharp.dll`) in a dedicated drop accessible to the test account. Read-only access for test inputs is enough;
   use a separate writable evidence folder. The integration build is under
   `src/F1App.App/bin/Debug/net11.0-windows10.0.19041.0/win-x64/`. Keep the separate Follow probe output in its own drop.
2. From the test account's active, unlocked desktop, use `whoami` and inspect the resolved known folder with
   `[Environment]::GetFolderPath('LocalApplicationData')`. Confirm both belong to the test account. Changing the
   `LOCALAPPDATA` environment variable does not change Windows identity or [known-folder resolution][knownfolder].
   Do not launch via an owner-profile terminal, a locked/background desktop, or by replacing the app identity.
3. Check dependencies **from the test account**. The app runtime config requests x64 `Microsoft.NETCore.App` 11.0.0;
   the host runtime list includes 11.0.1. The build references Windows App SDK 2.5.1 and carries the bootstrapper DLL;
   its presence alone does not establish a compatible x64 runtime package registration for the new user. Check the
   required release and architecture; use the [official unpackaged-runtime guidance][runtime] if missing. Do not
   run an elevated installer or alter host-wide dependencies as part of the test without approval.
4. Check for an existing listener on port 11233; do not attach to or stop an owner process. Launch the staged
   `F1App.App.exe` from its output directory, unelevated, in the test desktop. Verify the app window and its Ailoha
   agent. The existing [UI walkthrough](../deploy/ui-review-walkthrough.md) documents the guest-local/desktop-local
   Ailoha commands; e.g., `ailoha.exe --platform maui --agent-port 11233 ui screenshot --output <evidence-file>`.
   Exercise Track Atlas entry and a real circuit switch; exercise Archive entry, no-match filter and clear. Inspect
   screenshots and note provider interruptions, transient loading states missed and any accessibility limits.
5. Run the separate Windows Follow probe from the same authorized profile according to
   `D:/F1GatePrTest/backlog-93b9e15/track-follow-probe-evidence/HANDOFF.md`. It uses a test bootstrap, an in-memory
   transport, no Ailoha agent and no real providers. Capture the probe log and exit code; a startup failure is not
   a RED result, and a RED result does not count as UI acceptance for the product.

## Stronger isolation: Windows Sandbox

If the owner prefers not to keep a local test account, [enable Windows Sandbox][install] in **Turn Windows features
on or off** from an administrator session and restart if Windows asks. This is a host change and was not performed.
Use a fresh guest for each scenario. In a [.wsb configuration][config], map only staged binaries and approved
runtime installers read-only, plus a separate empty writable evidence folder; do not share the owner home, whole
checkout, or an entire drive. Disable clipboard and unnecessary device redirection. Explicitly disable guest
networking for the offline probe; use a separate authorized network-enabled product session only for authentic
provider data. Do not enable forwarding or expose Ailoha outside guest loopback. Install matching dependencies in
the guest or stop if unavailable; host registrations do not prove guest registration. Run both product and Ailoha
inside that guest. If the optional [Sandbox CLI][wsb] becomes available, `wsb connect` provides the active desktop;
`wsb exec --run-as ExistingLogin` can drive it and returns exit status but not stdout, so export evidence through the
dedicated folder. A responding agent or a visible window alone is not interaction evidence.

**Open:** owner sign-in to a designated test desktop or explicit Sandbox setup; exact candidate launch, probe result,
and Windows Ailoha evidence remain unverified. Android acceptance is separate.

[wmi]: https://learn.microsoft.com/windows/win32/cimwin32prov/win32-optionalfeature
[accounts]: https://support.microsoft.com/en-us/windows/manage-user-accounts-in-windows-104dc19f-6430-4b49-6a2b-e4dbd1dcdf32
[knownfolder]: https://learn.microsoft.com/windows/win32/api/shlobj_core/nf-shlobj_core-shgetknownfolderpath
[runtime]: https://learn.microsoft.com/windows/apps/windows-app-sdk/deploy-unpackaged-apps
[install]: https://learn.microsoft.com/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-install
[config]: https://learn.microsoft.com/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-configure-using-wsb-file
[wsb]: https://learn.microsoft.com/windows/security/application-security/application-isolation/windows-sandbox/windows-sandbox-cli
