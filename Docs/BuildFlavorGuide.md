# Development and nondevelopment build validation

Current room: **SERVICE-LOOP-v41**; original arena: **LIGHT-v11**. Normal iteration remains in the Unity Editor and supplied development clients. This engineering gate adds no required player test, Mac build or shipping release.

The Editor-only validator builds the current room twice: the regular development client in `Builds/Rooms`, and a separate nondevelopment artifact in `Builds/BuildFlavorValidation/Rooms`. Mono.Cecil 0.11.5 is already installed as an Editor package dependency; no package/version was added. The current gate also inspects and hashes the engine-independent rules DLL in both flavors. The validator reads built metadata without loading a duplicate game assembly into Unity's app domain.

It verifies that executable probe bodies, synthetic player/voice/start hooks and the simulated transport constructor are excluded from the inspected nondevelopment DLL. An existing serialized LanSmokeProbe can remain as an inert shell: its only permitted Awake body exactly sets `enabled=false`. The validator rejects other behavior. The development binary is a positive control and is deliberately rejected as a release binary. Fourteen declared network fields and nine gameplay RPC signatures match across the checked flavors. Ordinary Host's legacy profile controls (`TestProfile`/`SetTestProfile`) remain part of that technical mode; this gate does not claim every diagnostic UI is removed.

The only runtime change moves the existing `UNITY_EDITOR || DEBUG` guard above all dynamically added probes. Editor/development startup is unchanged; the inspected nondevelopment startup no longer adds those inert components. All original guard symbols remain. Unity 6.6 exposes [managed code variants](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/ManagedCodeVariant.html) for C# compilation; a native Development Build checkbox alone is not treated as proof of which helper methods a DLL contains. This check inspects the actual output and does not change the saved variant/settings.

To repeat this engineering check when needed:

1. Exit Play mode and choose **BackroomsPvP > Checks > Validate Windows Build Flavors**. Wait for both builds and the 84-check PASS in the Console.
2. From the project folder, run `.\Scripts\Test-BuildFlavors.ps1` in PowerShell. It requires hashes matching the inspected DLLs.
3. Continue normal game iteration in the Editor. **Launch 3 Local Clients** continues to use the matching development build, not the separate nondevelopment artifact.

The external script tests release/release and both development/release host directions. Release peers receive deliberately invalid probe commands and simulation flags, which remain inactive. It observes accepted connection logs for four seconds, rejects disconnect/probe/failure logs, then deliberately terminates only its own fixture processes. This proves basic admission and ignored flags; it is not a full nondevelopment round, human input, UI, microphone or FPS test. Script processes are not counted as clean exit-0 regressions.

The first checker falsely rejected the harmless disable-only Awake stub. A temporary guard-symbol change was reverted; it was not a fix. The first external runner also needed Windows ReadWrite/Delete sharing for live logs. Those failed attempts and corrections are retained in [BuildFlavorEvidence.txt](Verification/BuildFlavorEvidence.txt). Older microphone/listening and other pending human checks remain pending.
