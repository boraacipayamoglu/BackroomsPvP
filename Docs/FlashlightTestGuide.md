# Networked flashlight test

Updated 2026-10-20. This step targets Windows. A Mac build is deferred until a Mac test is planned.

## Quick check on one computer

1. Extract `BackroomsPvP-Flashlight-Windows.zip` and open `BackroomsPvP.exe`. Keep the complete extracted build folder.
2. Click **Host**. Click the world between the panels to capture the mouse. The upper-left panel should say **F: flashlight OFF**.
3. Press **F**. The indicator should say **ON**. Look down at the floor or stand a few steps from a wall to see the illuminated patch. Move the mouse horizontally and vertically; the light should follow your view.
4. Press **F** again. The extra illumination should disappear. Repeat a few times. Press **Esc**, then F: the released-pointer/menu state must not toggle the light. Click the world and test F again.
5. Stop the host and host again. Your new player should start with the flashlight off. Movement and V/B voice controls are unchanged.

Use this one-computer check for visual comfort and the keyboard interaction. A second physical computer is not required for this step.

## Optional local multiplayer check

1. Run a second copy of the same Windows executable. Enter **127.0.0.1** and the host's port, then **Join**. Focus each window in turn when controlling it.
2. Each window's F key must change only its own player's light. Aim one player's light at the floor or wall where the other player can observe it.
3. Keep the host light on, disconnect the client, then rejoin. The client must see the host's current light state, while its own new light starts off.
4. Stop the host. No player flashlight should remain in either disconnected scene.

The automated test already exercises two local processes for state, aim, late join, ownership guards, reconnect and cleanup. A physical-machine or Mac test can be added when cross-platform or network-specific behavior needs validation.

## Unity Editor

1. Open the existing project in **Unity 6000.6.6f1** and wait for compilation.
2. Choose **BackroomsPvP > Open LAN Test Scene** and enter Play mode.
3. Click Host and follow the one-computer steps above. No Inspector assignment is needed: each player creates its spotlight at runtime.
4. To rebuild Windows, exit Play mode and choose **BackroomsPvP > Build Windows LAN Test**. Do not build Mac unless a Mac test is planned.

The player component exposes prototype range, intensity and cone angle in the prefab Inspector. Defaults are 18 units, intensity 60 and a 50-degree outer cone. These are provisional visual settings. The spotlight illuminates surfaces; there is no volumetric fog cone, battery, attack effect or gameplay role restriction in this slice.

## Networking and repeatability

F sends an owner-permitted toggle request; the server owns the replicated boolean state. The existing movement input now includes validated vertical aim, clamped to -85 through 85 degrees. Horizontal aim follows the replicated player yaw. Remote pitch is smoothed, while the local light follows local view immediately. A joining client receives existing players' current flashlight state. A newly spawned player starts off.

The wire format changed to **BackroomsPvP-LAN-LIGHT-v3**. Use matching flashlight builds for both local instances. The older accepted Windows/Mac voice ZIPs use VOICE-v2 and cannot join this new build. They remain available for repeating the earlier voice test.

Opt-in automated checks are development-build only:

```powershell
.\BackroomsPvP.exe -batchmode -lanHost -flashlightSmoke -lanPort 7790 -logFile flashlight-host.log
# Start this in another terminal about six seconds after the host:
.\BackroomsPvP.exe -batchmode -lanJoin 127.0.0.1 -flashlightSmoke -lanPort 7790 -logFile flashlight-client.log
```

Both logs should contain `[BPVP-LIGHT-SMOKE] PASS phases=6`. The host turns on its light before the client joins. The probe drives synthetic input and disconnects/rejoins the client; never use that flag for normal manual play. The project-side `work/flashlight/Run-FlashlightTests.ps1` also runs the movement and synthetic voice regressions. It exports off/on scene renders via URP render requests when requested; it does not enable microphones.

See `Progress.md` and `FlashlightTestEvidence.txt` in the handoff folder for actual results. A successful synthetic test does not claim that a person pressed F or reviewed visual comfort.

Sources checked during implementation: [Unity Light API](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Light.html), [URP render requests](https://docs.unity3d.com/6000.6/Documentation/Manual/urp/User-Render-Requests.html), and the installed NGO 2.13.3 `Documentation~/basics/networkvariable.md` plus RPC implementation. Package versions were not changed.
