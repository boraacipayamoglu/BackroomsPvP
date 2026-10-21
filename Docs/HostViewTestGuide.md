# Host camera smoothness check

Updated 2026-10-21. Windows only; one PC is sufficient.

The user subsequently preferred smoothing ON and authorized the next step. ON remains the default. The steps below are retained for repeat testing; no numeric FPS result was supplied.

The room test's functional behavior was accepted. This small follow-up addresses the host's stepped camera movement and adds a frame-rate display so movement judder can be distinguished from slow rendering. The original report did not include measured FPS, so its exact cause is still unconfirmed.

## Quick comparison

1. Extract `BackroomsPvP-View-Windows.zip` into its own folder. Keep the EXE and all neighboring files together. Launch `BackroomsPvP.exe` and click **Host**. No Unity Editor setup is needed for this build.
2. Check the bottom-left panel: it should show **VIEW-v1**, FPS, average/worst frame time in milliseconds, and **host smoothing ON**. Click inside the world away from the panels to capture the mouse.
3. Stand still and turn the mouse. Then keep the mouse still and walk sideways beside a wall or through a doorway. Press **F8** to switch smoothing OFF, repeat, then press **F8** to restore ON. Compare the same movement with the same window size. F8 changes only this host's local view.
4. With smoothing ON, check that walls still block you and Room/Area labels still change at doorways. Toggle F and walk: the local beam should stay attached to the view. Press Esc, stop hosting, and host again; the new player should start in Room 1 with smoothing ON.
5. Report whether ON feels smoother than OFF, and the typical FPS / average ms / worst ms displayed in each mode. Note whether looking around while standing still also feels choppy. A lower ms value is better. The numbers refresh every half-second; loading/focus changes can briefly raise the worst value.

Only if needed to reproduce the original two-window situation, open a second copy of this same build and join `127.0.0.1:7777`. Compare each window while it is focused, at the same size. Both are development builds. They share this PC's CPU/GPU and both keep rendering in the background, so this comparison is not a two-computer performance benchmark. No Mac build is requested.

## What changed

- The local host camera interpolates between the two most recent server physics positions. Physics remains at 50 steps/second. The view trails simulation by one step (20 ms); mouse-look is not interpolated. The player's collision object, network position and voice room assignment remain authoritative.
- Joining clients keep their existing NGO interpolation; this change adds no second smoothing layer to them. There is still no client movement prediction.
- Large position discontinuities and external teleports reset the view history. The local flashlight uses the displayed eye position so its origin does not jitter against the smoothed view. Light appearance and behavior are otherwise unchanged.
- The panel measures elapsed frame intervals, not CPU/GPU work or network ping. Average FPS is frame count divided by elapsed time, not an average of instantaneous FPS readings. **50 physics steps/second is not a 50 FPS rendering cap.**
- F8 is a development/Editor diagnostic. The view defaults to ON for each newly spawned host player. No frame-rate limit, quality setting, network tick rate, package or protocol changes are included. Use matching new builds for comparison; older ROOMS-v4 builds remain wire-compatible but lack the view changes.

## Unity Editor and repeatable checks

1. Open this project in Unity **6000.6.6f1** and let scripts compile.
2. Choose **BackroomsPvP > Open Room Greybox**, then enter Play and click Host. No Inspector or scene edits are required; the runtime adds its diagnostics automatically.
3. Use **BackroomsPvP > Build Windows Room Test** for a standalone copy. Judge performance in that standalone build, because the Editor adds its own workload.

For automated reproduction from the repository root:

```powershell
./Scripts/Build-Windows.ps1 -Scene Rooms
./Scripts/Test-HostView.ps1
./Scripts/Test-Prototype.ps1 -Suite Rooms
```

The view probe requests 144 FPS and compares raw/smoothed walking, bounded camera lag, stopping, immediate look, teleport and rehost. It needs enough actual frames above 50 FPS to observe between-step motion; otherwise it reports a failed/insufficient sample rather than claiming success. It drives synthetic input, uses no microphones and does not establish subjective comfort or performance improvement on the user's manual run. Results go to ignored `TestResults/`; see `Progress.md` for completed checks and remaining acceptance.
