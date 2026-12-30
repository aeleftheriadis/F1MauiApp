# Quickstart: Track stale-guard runtime acceptance

## Prepare

1. Start from the revision under test. Record `git rev-parse HEAD`, target OS/device and fixture inputs.
2. Use the existing [device fixture](../004-device-fixture-unblock/plan.md) and
   [Ailoha runbook](../../docs/deploy/ui-review-walkthrough.md). Build into an isolated artifacts folder,
   never the normal app output. Run the fixture package only.

   ```bash
   dotnet build src/F1App.App/F1App.App.csproj -c Debug -f net11.0-windows10.0.19041.0 \
     -p:WindowsPackageType=None -p:DeviceUiFixture=true --artifacts-path "$WIN_FIXTURE_ARTIFACTS"
   dotnet build src/F1App.App/F1App.App.csproj -c Debug -f net11.0-android \
     -p:DeviceUiFixture=true -p:EmbedAssembliesIntoApk=true --artifacts-path "$ANDROID_FIXTURE_ARTIFACTS"
   ```

3. Set both artifact variables to distinct absolute paths before building. Use a fresh `F1APP_DATA_DIR` for
   Windows; target an explicitly selected emulator and `org.f1telemetry.devicefixture` on Android. Confirm a
   published race and distinct atlas circuit can both load recorded geometry in that isolated environment.
4. Wire the two barriers and checkpoint trace per [research](research.md). Coordinate or outline data must
   come from recorded provider samples. No claim is made by completing setup alone.

## Exercise on each platform

1. Release a current Follow load without switching. Confirm the probe sees the completion and its outline/redraw.
2. Start a new Follow load, wait for the **Follow pending** checkpoint, then tap **Circuit atlas**. Choose the
   distinct circuit if needed, wait for its **Atlas pending** checkpoint, and capture an Ailoha screenshot.
3. While atlas is held, release Follow with the planned fault. Require the page catch checkpoint and compare the
   atlas state with step 2. Repeat as a separate clean attempt with a successful Follow completion.
4. In each overlap, release atlas and confirm the atlas circuit's recorded outline and settled status.
   Inspect an Ailoha screenshot of the settled state. Keep traces and captures under a run-specific local folder.
5. Record each row in `docs/agent/findings.md`: platform, fault/success/control, revision, scenario ordering,
   result and evidence paths. Record unavailable legs as unverified. Stop only the fixture processes you started.
