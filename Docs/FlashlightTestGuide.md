# Networked flashlight test

Updated 2026-12-14. This step targets Windows. A Mac build is deferred until a Mac test is planned.

## First press in the room build (2026-12-14)

**Problem:** In the Editor, the first **F** press in a PvP round turned the whole view cyan for about two seconds, and the beam appeared only after several presses. All authored lights are unshadowed. The flashlight is the first soft-shadowed light, so its first frame switches on URP's soft-shadow shader keyword for every lit surface. With asynchronous shader compilation on, the Editor draws those surfaces in its cyan placeholder until the new variants compile. Built players have no placeholder and load the variants on first use.

**Decision:** When a player's own view spawns, it renders every scene material once, offscreen, under a soft-shadowed spot light that matches the flashlight. The Editor compiles those variants at that moment. The beam's look is unchanged, and the monster still has no flashlight.

**How to verify:**

1. In the Editor, open **Room Greybox**, enter Play mode, click **Host PvP**, launch three local clients and start a round. Joining may pause the Editor for a few seconds while shaders compile.
2. On the host and on one local client, press **F** once. The beam must appear on that press, and the screen must stay clear. Press **F** again to turn it off.
3. Repeat the first press after a rescue and after the elevator ride to Floor 2. On the monster, **F** does nothing.

Automated checks:

```powershell
.\Scripts\Test-FlashlightShaders.ps1 -Control
```

```powershell
.\Scripts\Test-CctvLifecycle.ps1 -JourneyProgression
```

The first opens a windowed Editor with a cold shader cache (Unity must be closed). It counts placeholder pixels in the first beam frame at 13 views on both floors, with and without the warm-up. The second checks the first press in the built client after round start, after a rescue and after the elevator ride (`flashlight-first`). [Verification](Verification/FlashlightFirstPressEvidence.txt)

## Original F-toggle slice (2026-10-20)

The user confirmed that the F toggle works on 2026-10-20. Changes to how the light looks or behaves are deferred until much later. The networking checks below already passed in the automated two-instance test; manually repeating them is optional. No new build or Mac test is needed for this acceptance update.

## Quick check on one computer

1. Extract `BackroomsPvP-Flashlight-Windows.zip` and open `BackroomsPvP.exe`. Keep the complete extracted build folder.
2. Click **Host**. Click the world between the panels to capture the mouse. The upper-left panel should say **F: flashlight OFF**.
3. Press **F**. The indicator should say **ON**. Look down at the floor or stand a few steps from a wall to see the illuminated patch. Move the mouse horizontally and vertically; the light should follow your view.
4. Press **F** again. The extra illumination should disappear. Repeat a few times. Press **Esc**, then F: the released-pointer/menu state must not toggle the light. Click the world and test F again.
5. Stop the host and host again. Your new player should start with the flashlight off. Movement and V/B voice controls are unchanged.

Use this one-computer check for visual comfort and the keyboard interaction. A second physical computer is not required for this step.

## What the networking check means

Your F test checks that you can switch your own light on and off. The multiplayer check asks: **does the other player see that same light switch and point in the same direction, without their own light changing?**

The first game window is the **host**: it runs the shared session and one player. The second window is a **client**: another player joining that session. Both can run on the same PC. `127.0.0.1` means "this computer"; it lets the second copy find the first. **UDP port 7777** is the connection number used by the manual test, and it must match in both windows. Do not click Host in both windows, because that would try to start two separate sessions.

When a player presses F, their game asks the host to toggle that player's light. The host checks who sent the request, updates the on/off value, and shares it with everyone. Each game draws the light from that shared value and aim direction. The upper-left F indicator describes **your own player's light**, not every light in the scene.

The automated test already passed independent toggles, aim, joining after a light was turned on, reconnecting, and removing lights when players leave. It uses two real game processes on this PC with simulated input. It does not replace testing another machine or real network conditions when those become relevant, but another physical computer is not required for this step.

## Optional manual check with two windows on one PC

1. Open the current flashlight `BackroomsPvP.exe`. Call this **window A**. Leave **UDP port** at **7777** and click **Host**.
2. Open the same executable again without closing A. Call this **window B**. Set **Host IPv4** to **127.0.0.1**, leave **UDP port** at **7777**, and click **Join**. A should show **total connected: 2** and B should say **Connected to host**.
3. Click inside the world to control that window's player. Press **Esc** to release the mouse, then use **Alt+Tab** to switch windows. Click inside the world again before using F or moving. Only the focused window receives your keyboard input.
4. Put the two players near the same wall or patch of floor. In A, turn on the light and aim at that surface. Switch to B: you should see A's illuminated patch even though B's own F indicator still says **OFF**. Change A's aim, then look from B again; the patch should have moved.
5. Turn B's light on. Switch to A and turn A's light off. B's light should remain on. This checks that each player controls only their own light and the other player can see it.
6. Turn A's light on again. In B, press Esc and click **Disconnect / Stop host**; because B is the client, this disconnects only B. Click **Join** again after the disconnected state appears. B should see A's light still on, while B's newly created player starts with its own light off. Reposition B if needed to see A's lit surface.
7. In A, press Esc and click **Disconnect / Stop host**. This ends the session for both players; their lights should disappear.

These steps are optional observation of checks already covered by automation. Do not rebuild for Mac or repeat the earlier voice checklist just to complete them. If using two physical computers in a future test, the client must use the host computer's LAN address instead of `127.0.0.1`, and both must run compatible flashlight builds.

## Unity Editor

1. Open the existing project in **Unity 6000.6.6f1** and wait for compilation.
2. Choose **BackroomsPvP > Open LAN Test Scene** and enter Play mode.
3. Click Host and follow the one-computer steps above. No Inspector assignment is needed: each player creates its spotlight at runtime.
4. To rebuild Windows, exit Play mode and choose **BackroomsPvP > Build Windows LAN Test**. Do not build Mac unless a Mac test is planned.

The player component exposes prototype range, intensity and cone angle in the prefab Inspector. Defaults are 18 units, intensity 60 and a 50-degree outer cone. These are provisional visual settings. The spotlight illuminates surfaces; there is no volumetric fog cone, battery, attack effect or gameplay role restriction in this slice.

## Technical details and automated repeatability (optional)

F sends an owner-permitted toggle request; the server owns the replicated boolean state. The existing movement input now includes validated vertical aim, clamped to -85 through 85 degrees. Horizontal aim follows the replicated player yaw. Remote pitch is smoothed, while the local light follows local view immediately. A joining client receives existing players' current flashlight state. A newly spawned player starts off.

The wire format changed to **BackroomsPvP-LAN-LIGHT-v3**. Use matching flashlight builds for both local instances. The older accepted Windows/Mac voice ZIPs use VOICE-v2 and cannot join this new build. They remain available for repeating the earlier voice test.

The commands below are developer checks; you do not need to run them to finish your manual F test. From the repository root, the portable helper starts both copies and checks their results:

```powershell
.\Scripts\Test-Prototype.ps1 -Suite Flashlight
```

By default it uses `Builds/Windows/BackroomsPvP.exe`; use `-PlayerPath` with the full executable path for an existing extracted build. It writes results to the Git-ignored `TestResults` folder. Its test port is 7790, separate from the manual default 7777.

For reference, the equivalent low-level commands below are development-build only and run from the folder containing the executable:

```powershell
.\BackroomsPvP.exe -batchmode -lanHost -flashlightSmoke -lanPort 7790 -logFile flashlight-host.log
# Start this in another terminal about six seconds after the host:
.\BackroomsPvP.exe -batchmode -lanJoin 127.0.0.1 -flashlightSmoke -lanPort 7790 -logFile flashlight-client.log
```

Both logs should contain `[BPVP-LIGHT-SMOKE] PASS phases=6`. The host turns on its light before the client joins. The probe drives synthetic input and disconnects/rejoins the client; never use that flag for normal manual play. The portable helper exports off/on scene renders via URP render requests for the flashlight suite; it does not enable microphones. Movement and synthetic voice regressions are available through `-Suite All` when relevant.

See [Progress.md](Progress.md), [the recorded build/test evidence](Verification/FlashlightTestEvidence.txt), and [the portable-script rerun](Verification/README.md) for actual results. The user's F-toggle confirmation is recorded separately from automated results; final lighting feel/design is deferred.

Sources checked during implementation: [Unity Light API](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Light.html), [URP render requests](https://docs.unity3d.com/6000.6/Documentation/Manual/urp/User-Render-Requests.html), and the installed NGO 2.13.3 `Documentation~/basics/networkvariable.md` plus RPC implementation. Package versions were not changed.
