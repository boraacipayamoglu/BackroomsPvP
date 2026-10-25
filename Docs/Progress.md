# Progress and acceptance status

Updated 2026-10-24. Current task: user-approved view-only CCTV; earlier human mic/defense checks and jumpscares remain deferred.

**Status: view-only CCTV is implemented, compiled and tested on actual networked players with rendered privacy comparisons. The user approved three fixed doorway views for eliminated survivors, with hidden puzzle displays and no normal voice/audio. Earlier mic/defense human checks, the Editor-menu walkthrough and the new CCTV human checks remain pending. Jumpscares, CCTV warning interactions and next-floor revival remain deferred.**

## What was implemented

- Existing Unity 6000.6.6f1 URP project reused; product named BackroomsPvP.
- NGO 2.13.3 and Unity Transport 2.6.0 pinned and resolved.
- Dedicated LAN test scene and player prefab; original sample scene retained.
- Host/join UI, IPv4/port validation, four total connection slots including the host, unique spawn positions and disconnect status.
- New Input System WASD/mouse movement, owner-only input/camera/audio listener, server-simulated CharacterController and transform replication.
- Owner-permitted input RPC with sender/finite-value checks, clamped axes, fixed-step movement, stale-input timeout and rejection of direct client transform requests.
- Editor menus to open/generate the scene and build a Windows player, with imported prefab-ID validation.
- Opt-in development smoke probe and English project documentation.

## Previously accepted movement-only compilation and test evidence

The installed Unity Editor resolved the packages, compiled the runtime and Editor scripts, generated the assets and produced a Windows x64 **development** build. The final build log reports `BUILD SUCCEEDED` and Unity exit code **0**. It contains no C# or Unity analyzer compiler warnings/errors. Earlier deprecation warnings were corrected before this handoff build.

Two standalone processes ran on this computer over `127.0.0.1:7777` with graphics disabled and synthetic input. Both returned **exit code 0** and logged `[BPVP-SMOKE] PASS`. Earlier local runs also passed; the final source and final player were tested again after the compilation-directive cleanup.

Final-run observations:

| Check | Observed result |
| --- | --- |
| Connection and spawning | Host and client both spawned two player objects |
| Host movement | Host measured 8.000 m; client observed 7.996 m |
| Inactive client during host movement | 0 m horizontal movement |
| Client movement | Host measured 7.920 m; client observed 7.916 m |
| Inactive host during client movement | 0 m horizontal movement |
| Oversized movement input | Clamped; displacement stayed within the configured 4 m/s test bounds |
| Remote-object input injection through the test entry point | Rejected by owner guard; inactive players stayed still |
| Camera/listener and controller ownership | Exactly one active camera/listener per process, including overview checks; CharacterControllers active only on server |
| Owner attempts direct NetworkTransform.SetState teleport | Server rejected the request; position remained unchanged |
| Host shutdown | Client disconnected and completed its check |

These checks establish a local integration result, not complete adversarial security validation or rendered gameplay acceptance. The small difference between server and observed displacement is within the smoke check's interpolation tolerance.

The handoff `BackroomsPvP_Data/Managed/Assembly-CSharp.dll` SHA-256 is:

`E5868B1DD5022E189926F0F089B2F8F940F1C0C4E5CCFF0B00E69A75C13CF08D`

## Requested acceptance criteria

### Apple Silicon handoff (2026-10-19)

The second test computer is an Apple Silicon Mac. Installed the exact Unity **6000.6.6f1 Mac Build Support (Mono)** module through Unity's official CLI and added `Assets/BackroomsPvP/Editor/LanMacBuilder.cs`. It builds only the existing LAN scene for **ARM64**, uses Mono, and restores prior backend/architecture values. The build serialized the previously implicit Standalone Mono default as an explicit `Standalone: 0`; no runtime networking or movement source changed.

The Windows Editor successfully compiled and produced `BackroomsPvP.app`; process exit code **0** and `[BPVP] MAC BUILD SUCCEEDED` were observed. Burst also compiled its macOS ARM library. No C# compiler warnings/errors were found. Unity reported a missing Cloud access token for optional native-symbol upload and a shutdown curl callback cancellation; these did not fail the local build.

Inspected all six native Mach-O binaries: the player, Unity runtime, Mono libraries and Burst bundle are ARM64. The app manifest declares macOS **12.0** minimum. Unity-generated signature records are present; signature validity was not independently checked on a Mac. The app is not notarized for public distribution. The generated plist has no custom local-network usage description. The user subsequently confirmed launching and joining from the Mac; the exact Gatekeeper/permission steps used were not reported.

The transfer ZIP excludes debug backup folders, includes both test guides, and sets native executable permissions to 0755. CRC checks and per-file SHA-256 comparison against the complete app passed. See `MacBuildEvidence.json` in the handoff outputs for the exact ZIP hash and native architecture inventory. The existing Windows build remains the matching host build.

**Physical connection confirmed (2026-10-19):** the user reported, "ok i can join the game with my mac". The Windows host log `work/mac-client/windows-host-for-mac.log` also contains `[BPVP] Connected client=1 local=0`, following the local host connection. Together these establish Mac launch and a second physical computer joining the Windows host. They do not establish movement visibility or input ownership.

**Physical acceptance confirmed (2026-10-19):** the user answered **"All checks passed"** when asked whether each computer controls only its own player, both see the other's movement, and disconnect/rejoin plus restarting the host works. These are user-performed test results, supported by the earlier automated local checks; the assistant did not independently operate the Mac. Mac hosting and a separate simultaneous-input scenario were not specifically reported and are not claimed as passed.

| Criterion | Result |
| --- | --- |
| Two separate computers join the same test scene | **Passed:** user confirmed Mac joins Windows host; host log records remote client 1 connecting |
| Each player controls only their own character | **Passed:** user confirmed independent controls on Windows and Mac; local automated ownership checks also passed |
| Players see each other's movement | **Passed:** user confirmed movement is visible both ways; local replication checks also passed |
| Test can be repeated using clear instructions | **Passed:** instructions supplied and user confirmed disconnect/rejoin and host restart/rejoin work |

The initial requested connection/movement target is **accepted**. This does not establish four-player gameplay or voice delivery.

## Voice policy slice

The user approved the provisional role/life/channel rules on 2026-10-19: living and imprisoned survivors use proximity and adjacent-room radio; the monster listens to nearby survivors but does not transmit or use radio; eliminated players have no normal voice access. The full permission table and provisional distance/acoustic-area interpretation are in `VoiceRouting.md`.

Implemented `VoiceRoutingPolicy.cs` and the Editor menu/batch runner `VoiceRoutingChecks.cs`. Unity **6000.6.6f1** compiled the project and ran the checks successfully on 2026-10-19: process exit code **0**, `[BPVP-VOICE-POLICY] PASS checks=165`, and no C# compiler warnings/errors in the check log. The checks cover the role/life permission matrix, all radio room pairs, acoustic separation, distance boundaries, self exclusion and invalid numerical/state inputs. They run against synthetic participant snapshots in the Editor.

That earlier policy-only step did not include audio. Its original execution record remains in `VoicePolicyEvidence.txt`. The following implementation now connects the same filter to network audio; the old movement ZIPs remain unchanged.

## Push-to-talk audio slice (2026-10-19)

Implemented Unity Microphone capture with explicit activation, device selection and V proximity / B radio push-to-talk; host-side recipient filtering from authenticated connection IDs, server positions and host-only diagnostic profiles; unreliable 16 kHz mono PCM16 frames; payload/sequence/revision/rate checks; bounded playback resampling at the output device rate; spatial proximity, nonspatial radio and per-player/all-listener mute. Capture stops on focus loss, disconnect, disable or a forbidden sender profile. State changes clear queued playback. The Mac build includes `NSMicrophoneUsageDescription`. No extra packages were added.

Runtime files: `LanVoice.cs`, `LanVoiceInput.cs`, `VoiceAudioBuffer.cs`, `VoicePlayback.cs` and the opt-in development `VoiceSmokeProbe.cs`. `LanSession.cs` attaches the voice components and uses the new matching-build protocol `BackroomsPvP-LAN-VOICE-v2`; `LanPlayer.cs` excludes the voice panel when capturing the mouse. `VoiceAudioChecks.cs` adds repeatable Editor checks. No Inspector edits are required.

The user's original Editor was open, so the source was copied to `work/voice-audio/BuildProject` for batch builds. The source project remains the editable source of truth. Packaging verifies all BackroomsPvP C# source hashes and the package manifest against that build copy. Both platforms use Unity 6000.6.6f1; final build and artifact details are in `VoiceBuildEvidence.json` and `VoiceTestEvidence.txt`.

Final **Windows x64 and macOS ARM64 Mono development builds both succeeded**, with Unity process exit code **0**. Both build runs passed the 165 policy and 7 audio checks. The Mac app's microphone purpose string and all six ARM64 native binaries were inspected. Physical voice testing was pending at the 2026-10-19 build handoff and was subsequently confirmed by the user on 2026-10-20.

The local Windows host/client voice run used port 7788 and synthetic tones only. Both processes returned **exit code 0** and `[BPVP-VOICE-SMOKE] PASS phases=12`. All twelve phases passed: proximity, adjacent radio, blocked 1-to-3 radio, acoustic separation, monster listening, blocked monster radio, imprisoned survivor radio, eliminated client, eliminated host, local listening mute, out-of-range proximity and restored proximity. Server distance was explicitly verified as 10 units when blocked and 4 units when restored. Allowed routes admitted about 25 packets per measurement window; blocked routes admitted zero. The muted client received 25 permitted packets but admitted zero to playback. The restored host admitted 31 packets despite an injected 100-packet burst. Malformed, replay and forged downstream packets were also injected during the run. This is limited validation, not a complete adversarial audit.

Permitted phases showed nonzero samples consumed by the real audio callback on both processes. This establishes the synthetic buffer/playback path, not audible quality, microphone operation or Mac runtime success. The Editor runner passed **165 policy checks plus 7 PCM/buffer/resampling checks**. Final Windows/Mac compilation and the separate movement regression are recorded in the evidence file.

The final Windows voice build also passed the existing two-process movement regression on port 7789: both processes exited **0**; host and client each moved approximately 8 m while the inactive player stayed at 0 m. Camera/listener ownership, server controller gates, direct client transform rejection and host-disconnect handling passed. This confirms a local regression result, not a fresh physical Windows/Mac movement test.

Two issues found during implementation were resolved before handoff: NGO named-message readers retain an already-read header, so payload checks now use unread bytes; the distance test now moves both the physics controller and authoritative network transform and asserts the actual distance. Earlier failed logs are retained in `work/voice-audio` for diagnosis.

| Voice acceptance criterion | Status |
| --- | --- |
| Microphone push-to-talk and permitted hearing | Passed in the user's physical voice checklist; device switching and permission-denial recovery not separately reported |
| Proximity distance and acoustic-area restrictions | Passed policy/local integration checks and user-reported physical checks |
| Radio chain and monster/imprisoned/eliminated restrictions | Passed policy/local integration checks and user-reported physical checks |
| Windows and Apple Silicon microphone conversation | Passed: user confirmed the physical voice checklist |
| Mute, profile changes and repeat/rejoin/rehost | Passed: user confirmed mute, role/life checks and the documented repeat step; focus-loss behavior not separately reported |
| Repeatable instructions | Passed: user completed the named checklist and repeat step |

The basic voice-routing milestone is **accepted on 2026-10-20** based on the user's results. See `VoiceAcceptance.md` for the exact report and its scope. No code, packages or builds changed during this acceptance update, and no automated checks were rerun. The ZIPs and original build evidence remain the 2026-10-19 snapshots; their embedded pending status describes the handoff time.

## Flashlight implementation and verification (2026-10-20)

Implemented F toggling, a server-owned persistent on/off value, validated replicated pitch, local immediate aim and smoothed remote aim. Each player creates a URP spotlight at runtime. New players start off; late joiners see existing light state; player despawn removes its light. No scene/Inspector setup or package changes are required. Default range is 18 units, intensity 60 and outer cone angle 50 degrees, all provisional prefab settings.

Changed `LanPlayer.cs`, added `LanPlayerFlashlight.cs`, saved the flashlight values in `Prefabs/LanPlayer.prefab`, added `FlashlightSmokeProbe.cs`, and updated the session controls/protocol plus the voice panel's build-version hint. Player input now includes finite/clamped pitch. Both local input ownership and server RPC sender checks protect toggling. This is a technical flashlight for neutral test avatars, with no battery or combat effects.

The initial Windows development build compiled successfully and passed the existing 165 policy plus 7 PCM/buffer checks. Two local standalone processes passed all **six flashlight phases**: late join with the host light already on; independent states and positive/negative aim; host-off; client-off/rendered beam; reconnect with a new client ID and a fresh off light; independent toggles after reconnect. Both processes verified cleanup after host shutdown and exited **0**. The test also attempted local toggles on non-owned objects and sent nonfinite pitch requests.

The same build passed the existing movement regression and all **12 synthetic voice phases**, with both host/client processes exiting **0** for each suite. These ran before the final intensity-only change from 12 to 60. Rendering verification found the initial illumination too faint against the bright test scene, so intensity was increased in the source default and prefab. Final-build flashlight and render results are recorded in `FlashlightTestEvidence.txt`; the movement/voice code was unchanged by that visual adjustment.

The final Windows build succeeded with Unity exit code **0**, no C# or Unity analyzer compiler warnings/errors, and the 172 existing Editor checks passing again. Its flashlight host/client run also passed all six phases with both exit codes **0**. The final 640x360 render comparison found **15,687 pixels** brightened above the test threshold, and the off/on pair was visually inspected: a clear illuminated patch is visible on the floor.

The off/on images are direct URP camera renders of the test scene, not desktop screenshots. Pixel comparisons establish that the spotlight illuminates surfaces; reviewing these images does not claim that a human pressed F, judged visual comfort, or tested a Mac. The test does not enable microphones.

| Flashlight acceptance criterion | Status |
| --- | --- |
| Only the owner can request a toggle through the player control path | Passed local host/client ownership checks; server sender/permission checks implemented |
| Both peers observe independent on/off states and vertical/horizontal aim | Passed six-phase local integration check |
| Late join and reconnect receive correct current/fresh-player state | Passed local integration check; client ID changed from 1 to 2 |
| Player lights disappear after shutdown | Passed cleanup checks in both processes |
| Spotlight visibly illuminates scene geometry | Rendered off/on comparison; final artifact/evidence supplied |
| F input | Passed: user confirmed on 2026-10-20 that the F toggle works fine |
| Final lighting feel, appearance and behavior | Deferred until much later by the user; no final visual-design acceptance claimed |
| Mac or separate physical-computer flashlight test | Deferred unless needed/planned, per user preference |

Build/test preference recorded in `Specification.md`: local checks first; Mac builds only when a Mac test is planned; two physical computers only for relevant networking/platform behavior. The new Windows build uses LIGHT-v3 and cannot join the accepted VOICE-v2 Mac build. Historical movement/voice builds remain unchanged.

### User flashlight confirmation (2026-10-20)

The user reported completing the flashlight test and explicitly confirmed that **F toggling works fine**. They asked to defer changes to the light's behavior until much later. This confirms the manual toggle criterion; it does not claim a new manual multiplayer, focus/rehost, or final visual-comfort result. Networking behavior remains supported by the already-passed six-phase local host/client checks. The basic flashlight slice is sufficient to proceed with that scope; later lighting design is deferred.

The guide now explains host/client, the local address and port, what the other player should see, and optional two-window steps. No runtime code, packages or builds changed for this confirmation, and no Unity or multiplayer tests were rerun.

## Fixed-room layout and automatic voice locations (2026-10-20 to 2026-10-21)

Implemented a separate `RoomGreybox.unity` scene with three 10-by-10-unit rooms, two open doorways, solid boundary/partition walls, room signs and distinct floor colors. All four spawn slots are in Room 1. The current layout has no roof, exit/elevator, puzzles or role allocation. `RoomLayout.cs` defines the fixed world-space bounds; geometry and bounds must be edited together in this prototype.

`LanVoice` derives room/acoustic area from each server-simulated player's feet position in this scene, checks for changes before routing audio and every frame, and broadcasts a new revision only when assignments change. Each room has a distinct acoustic area. Crossing x=-5 or x=5 changes rooms without overlapping assignments. Invalid, unavailable or outside-map players have room 0/area -1 and no normal voice access. Room/area buttons are hidden and manual overrides ignored in this scene; role/life controls remain diagnostics. Existing proximity/adjacent-radio permissions are unchanged. Room transitions clear queued audio and may briefly interrupt speech.

The new scene uses **BackroomsPvP-LAN-ROOMS-v4** and is built through **Build Windows Room Test** or `Scripts/Build-Windows.ps1 -Scene Rooms`. The original arena remains LIGHT-v3 with its manual diagnostic profiles, and has separate build/regression commands. New runtime files are `RoomLayout.cs` and `RoomSmokeProbe.cs`; new Editor files are `RoomPrototypeBuilder.cs` and `RoomLayoutChecks.cs`. No package or flashlight-design changes were made. Unity reported a serialization warning for the existing runtime-only `VoicePlayback.Buffer`; marking it `[NonSerialized]` resolved it.

The first original-arena flashlight regression passed its six functional phases but reported an orphan light immediately after host shutdown. Inspection of NGO's installed source confirmed that despawn uses Unity's deferred `Object.Destroy`; the probe was checking for object removal before the frame ended. The probe now requires lights to be disabled immediately and then requires their objects to be absent on the next frame. It also stops requesting repeated shutdown after listening ends. No flashlight gameplay behavior changed. The initial failed logs are retained locally in `TestResults/first-room-regression-flashlight-*.log`.

The final Windows room build succeeded with Unity exit **0**, **34 layout/geometry checks**, **165 voice-policy checks**, and **7 PCM/buffer checks**. Its log contains no C# or Unity analyzer warnings/errors. Two local Windows processes then passed all **10 room phases**, with both processes exiting **0**: same-room proximity; blocked proximity across a doorway; 1-2 radio; blocked 1-3 radio; 2-3 radio; actual owner input walking through a doorway; collision against a partition plus ignored room overrides; invalid/outside map state; reconnect with a new client ID and current host location; restored proximity. Allowed phases admitted 20-21 packets per measurement window and blocked phases admitted zero. Both peers checked room/area values, client setters could not alter them, and shutdown cleared profiles. This test uses synthetic PCM, not microphones.

Direct URP renders of the overview and player view were inspected: the three labeled rooms, floor colors, partition walls and door openings are visible. The renders do not include the HUD and do not claim a human walkthrough. See `Verification/RoomTestEvidence.txt` for filtered build/integration/regression evidence and build hashes.

The rebuilt original arena passed the **six flashlight phases**, **movement/ownership/transform-rejection regression**, and **all twelve synthetic voice phases**, with host/client exit **0** in every suite. This includes the corrected end-of-frame cleanup check. Movement remained approximately 8 m for each active player while the inactive player stayed at 0 m; the voice distance fixtures remained 10 m blocked and 4 m allowed. The final original-scene build also passed all 172 voice Editor checks without C# or Unity analyzer warnings/errors. These are local regressions, not fresh physical Windows/Mac acceptance.

The packaged `BackroomsPvP-Rooms-Windows.zip` is 72,088,813 bytes; ZIP CRC and every packaged file's SHA-256 match the build/guide sources. It excludes the Unity debug backup directory. The room and original-scene builds contain the same runtime assembly SHA-256 (`7bdf9f503a30c67d77ab1a69480a46d5734b0cc7c00d8f3755345cb6d7d244e9`); the final room suite was rerun on that packaged build. Archive, scene and source hashes are in `Verification/RoomBuildEvidence.json`.

| Room acceptance criterion | Status |
| --- | --- |
| Three connected rooms, blocked solid walls, clear spawn locations | Passed Editor geometry checks and local movement/collision phases |
| Server assigns rooms/areas; both peers display the same values | Passed local host/client profile checks; user reports the room test works |
| Proximity separation and 1-2-3 radio follow physical location | Passed synthetic packet-routing checks; no new microphone test claimed |
| Reconnect and shutdown state | Passed: client ID changed from 1 to 2; new player in Room 1, host still in Room 3; profiles cleared on shutdown |
| Human navigation/label/rehost check | User-reported functional acceptance on 2026-10-21; individual checks were not separately enumerated |
| Mac or physical multi-computer room test | Not performed or required for this step; no Mac build produced |

### User room confirmation and host smoothness observation (2026-10-21)

The user reported, "ok everything works fine", then noted that FPS feels lower on the host than on the joining client. This records functional room acceptance based on the user's general report, not a measured performance result or a new microphone test. They clarified that both players were separate standalone game windows on this PC, with neither running inside the Unity Editor. They have not compared walking with stationary mouse-look yet.

Source inspection found that both host and join modes use the same development executable. `LanPlayer.FixedUpdate` simulates movement on the server at the configured 0.02-second fixed timestep (50 steps per second), and the host camera follows that position directly in `LateUpdate`. The prefab enables NetworkTransform interpolation; the installed NGO 2.13.3 source applies it on non-authoritative instances, so the joining client has positional smoothing that the host currently lacks. This is a plausible explanation for movement judder, not proof of lower rendering FPS. Both standalone instances also keep running in the background, with VSync disabled and no ordinary-play frame cap, so shared CPU/GPU load is another possible contributor. The host additionally simulates all players and routes voice.

No FPS/frame-time capture, performance fix, compilation, build or runtime test was performed during that initial read-only investigation. Its existing build/ZIP snapshots remain unchanged. The following implementation is a separate follow-up authorized by the user's request to continue.

## Host camera smoothing and diagnostics (2026-10-21)

Implemented `FixedStepViewPosition.cs` and integrated it into `LanPlayer`: only the local owning host interpolates its camera position between the two latest simulated positions. The camera is one fixed step (20 ms) behind; look rotation remains immediate. The authoritative player transform, CharacterController, 50 Hz physics, input/network cadence and server room/voice locations are unchanged. Clients retain their existing NGO smoothing. Spawn, external repositioning and large discontinuities reset the view. The local flashlight origin follows the rendered eye; light design remains deferred.

`LanSession` now shows a half-second FPS / average-ms / worst-ms panel, focus state and VIEW-v1 label. In development builds/Editor, F8 toggles the owning host's camera smoothing for comparison; each new player starts with it enabled. Normal-play frame caps, quality/VSync, packages and protocol are unchanged. The panel reports elapsed frame intervals, not CPU/GPU profiler timings or ping.

Both Windows room and original-arena builds compiled successfully with exit **0**, with no C# or Unity analyzer warnings/errors. Both passed `ViewPositionChecks` (50 Hz simulation sampled at 30/60/144 Hz, bounded positions, stop, spawn, teleport and clamped fractions), plus the 165 voice-policy and 7 audio checks; the room build also passed its 34 geometry checks. Build logs mention an unavailable optional access token but the local builds succeeded.

The final opt-in `ViewSmokeProbe` ran in one hidden standalone window at a requested 144 FPS and exited **0**. Each raw/smoothed measurement contained **216 frames at 144.0 measured frames/s**. In each mode, 141 frames occurred between physics steps: the raw camera moved on **0** of those frames; the smoothed camera moved on **141**. It also passed one-step lag bounds, stopping, immediate look input, same-frame teleport snap and fresh rehost state. This demonstrates the presentation difference at the same frame cadence; it does not measure GPU workload, establish the original two-window bottleneck, or confirm subjective comfort.

An initial view-probe assertion incorrectly demanded zero view lag throughout the fall after a teleport to y=0.1. It now checks the teleport frame itself; subsequent falling is ordinary interpolated motion. The initial failed log remains in ignored `TestResults/view-initial-teleport-check.log`. A hidden-window screenshot attempt failed; capture code was removed before the final build. The new HUD's appearance and physical F8 input are therefore still manual checks.

The final room build passed all **10 room phases** again with both process exits **0**, including owned doorway movement, blocked partitions, server room assignment, acoustic/radio routing, reconnect and shutdown. The rebuilt original arena also passed **six flashlight phases**, **movement/ownership/transform-rejection checks**, and **twelve voice phases**, with both process exits **0** in every suite. Active players moved approximately 8 m and inactive players stayed at 0 m. The flashlight render check found 15,697 brightened pixels. The checks use synthetic input/PCM, not microphones. The resumed regression run records all six original-arena process exits; an earlier interrupted run's partial result was not used as final evidence.

New verification/support files: `ViewPositionChecks.cs`, `ViewSmokeProbe.cs`, `Scripts/Test-HostView.ps1` and `HostViewTestGuide.md`. The existing Windows build menus now run the view checks automatically. No Inspector, scene or prefab changes are required. The separate `BackroomsPvP-View-Windows.zip` preserves earlier handoff ZIPs; hashes and filtered results are in `Verification/ViewBuildEvidence.json` and `Verification/ViewTestEvidence.txt`.

| View acceptance criterion | Status |
| --- | --- |
| Host camera advances between physics steps without moving the authoritative body | Passed numerical and runtime comparison checks |
| Camera remains bounded, stops, snaps on teleport and resets on rehost | Passed numerical/runtime checks |
| Immediate look, owned movement, collisions and automatic rooms | Passed view, room and original-arena regression checks |
| Readable FPS display, physical F8 control and perceived comfort | User accepted smoothing ON on 2026-10-21; numerical readings and individual HUD/input checks were not separately enumerated |
| Higher rendering FPS or confirmed original bottleneck | Not claimed; this is presentation smoothing with measurement tools |
| Mac/second physical computer | Not built or needed for this slice |

### User smoothing acceptance (2026-10-21)

The user reported, "i like on option", and authorized the next step. Record host smoothing ON as accepted and keep the existing default. No numerical FPS improvement is claimed. The earlier VIEW-v1 build/evidence files retain their original handoff status; they are not rewritten. This confirmation does not imply a new microphone, Mac or complete four-player test.

## E-operated wall-panel foundation (2026-10-21)

Added a blue test panel beside the first doorway, facing Room 1, using `RoomSwitch.cs` with a server-write NetworkVariable. E requests a toggle through the owning `LanPlayerInteraction.cs` RPC. The server checks sender ownership, finite/range-valid aim, a valid spawned target of the expected type, a 2.5-unit ray from its own player eye position, first-hit line of sight, and a per-player 0.35-second request interval. The local camera controls the crosshair/prompt; it never supplies the server's origin or writes indicator state. Every accepted request toggles once, including requests from different players. These are provisional interaction settings, not attack rules.

Both peers display the replicated OFF/ON text and red/green indicator. Late joining and reconnecting see current state; a fresh host session resets OFF. Role/life profiles are still voice diagnostics: all neutral avatars may operate this panel. No puzzle generation, role assignment, exit, reward, capture or match outcome was added. The room protocol is now **INTERACT-v5** because its scene contains a networked panel; older ROOMS-v4 / VIEW-v1 builds cannot join. The original arena remains LIGHT-v3.

`InteractionAssets.cs` adds the panel idempotently when opening/building the existing room scene, retaining geometry and existing panel edits. A rendered preview exposed an oversized label and default TextMesh labels visible through walls; the panel label was resized and `WorldLabel.cs` plus `WorldLabel.shader` now depth-test the room/panel labels. Shader references are saved in the scene, and font-atlas rebuilds update each label material. This changes text occlusion, not the deferred lighting design.

The Windows room build compiled and passed the panel wiring/front-ray/partition checks, 34 existing geometry checks, view interpolation checks, 165 voice-policy checks and 7 PCM/buffer checks. Initial Unity warnings about deprecated object search were corrected to `FindAnyObjectByType`; the subsequent build has no C# or Unity analyzer warnings/errors. Direct OFF/ON URP renders were inspected: text fits the panel, the state text/indicator changes, and the Room 2 sign no longer draws through the wall/panel. These renders do not include the on-screen E prompt or prove physical key input.

The local two-process interaction fixture passed all **10 phases** with both exits **0**: ON received by a late joiner; client OFF; distance rejection; looking-away rejection; partition obstruction; non-owner/invalid target/nonfinite requests; four rapid requests producing one toggle; reconnect retaining ON; host OFF; client ON. The client then observed host shutdown, and the host restarted with an OFF panel/label. The fixture uses synthetic requests and no microphones.

Final regression results: the room build passed all **10 room phases**, and the host-view comparison passed at **144.0 measured frames/s** in both modes with 0 versus 141 between-step camera movements. The original arena was rebuilt from the same source and passed **six flashlight phases**, **movement/ownership/direct-transform-rejection checks**, and **twelve voice phases**. All eleven test processes exited **0**; both Unity build processes exited **0**. The arena and room runtime assembly hashes match. The flashlight render check found 15,689 brightened pixels; moving players traveled approximately 8 m while inactive players stayed at 0 m. These are local regressions, not new physical Windows/Mac or microphone acceptance. Results and artifact hashes are recorded in `Verification/InteractionTestEvidence.txt` and `Verification/InteractionBuildEvidence.json`.

| Interaction acceptance criterion | Status |
| --- | --- |
| Host and joining client can switch the same panel | Passed local request/replication phases |
| Range, first-hit visibility, ownership and rate checks | Passed targeted local rejection phases; not a complete hostile-client audit |
| Late join/reconnect gets current state; new session starts OFF | Passed both-peer integration and host restart |
| Readable world-space label and distinct OFF/ON indicator | Direct renders inspected after size/depth correction |
| Physical E, holding/releasing E and on-screen prompt | Pending short one-instance check in `InteractionTestGuide.md` |
| Mac, second physical PC or four-player gameplay | Not built/tested or required for this foundation |

The separate `BackroomsPvP-Interaction-Windows.zip` includes the manual guide and preserves older ZIPs. No Inspector setup is required. See `Scripts/Test-Prototype.ps1 -Suite Interaction` for reproduction.

## Not yet tested or implemented

Rendered visual quality beyond the functional movement report, Mac hosting, a separate simultaneous-input scenario, repeated Editor Play with domain reload disabled, simultaneous four-player admission and fifth-player rejection remain unverified. The present LAN configuration permits the Mac-to-Windows join; other networks and firewall configurations were not tested. Client movement is not predicted and includes network/interpolation delay.

Monster/survivor gameplay role assignment, life-state transitions, Steam, Internet relay, attacks, captures, final PvP victory/defeat and the rest of the roadmap are not implemented. Variable symbol-to-digit mappings and technical test completion/restart are covered by the later entries below. Role/life profiles are diagnostic inputs, not gameplay systems. Room/area assignment is automatic only in the Room Greybox scene. Four simultaneous voice participants/lights, Mac hosting, packet-loss/Internet conditions, measured audio quality/latency, device-switching/permission-denial recovery, focus-loss voice behavior, echo/noise processing and a microphone-free communication UI remain unverified or deferred. The relay trusts the host; it does not conceal packets from a modified host or network interception.

## Editor testing setup follow-up — 2026-10-21

The user requested Editor-first local gameplay testing. Updated the interaction guide accordingly, including the Netcode scene-registration popup. Unity has saved RoomGreybox in EditorBuildSettings and corrected the LAN scene GUID; both entries match their scene metadata. Preserve these Editor changes. No gameplay code changed, no new build was made, and the manual panel checks remain pending explicit results. Open room access with persistent station clues is proposed for the first puzzle, not yet confirmed.

## Panel acceptance and first clues — 2026-10-21

The user explicitly confirmed that E toggles, holding E does not repeat, and stopping/rehosting resets OFF. These are user-performed Editor results. They also approved provisional open access, no room assignments, station takeover and persistent clues/progress when survivors become unavailable.

Added an idempotent Editor setup for two static clue boards in the existing room scene. Symbols use basic font characters (+, X, =) to avoid missing decorative glyphs. The boards use the existing depth-tested world-label shader. No dynamic network state, role permissions, randomized puzzle, code submission or exit unlock was added. No Windows/Mac build is needed for the manual check.

Validation: Unity 6000.6.6f1 Editor batch execution of `PuzzleClueAssets.PrepareAndCheck` exited 0. Compilation completed; two-board setup, repeat/idempotent setup and the existing panel wiring/front-reach/partition checks passed. Log: ignored `TestResults/clue-editor.log`. No C# compiler warnings/errors were reported. In-game readability, visual occlusion and the human translation walkthrough remain unverified. These Editor checks do not constitute multiplayer or full puzzle acceptance.

## Room 3 code submission — 2026-10-21

The user confirmed both clue boards were checked and authorized proceeding. Recorded their acceptance; the provisional open-access/station-takeover rules remain unchanged.

Implemented a networked Room 3 terminal with local four-digit input, Backspace editing and E submission while aiming. The server checks owner, finite aim, target type, first-hit line of sight, 2.5-unit reach, the shared 0.35-second interaction limit, four ASCII digits and the fixed answer. Success latches a server-write solved state. Wrong/repeated submissions cannot clear it; reconnect preserves it, and a new hosted session resets it. The submitting owner alone receives feedback; unfinished digits remain local. Room protocol CODE-v6 rejects older room clients. Diagnostic voice role/life profiles do not restrict access. Exit unlocking and match rules remain future work.

Compilation and Editor validation: Unity 6000.6.6f1 Windows room build exited 0, without C# compiler/analyzer warnings or shader errors. Terminal wiring/front reach/wall checks, the existing panel checks, 34 layout checks, view-position checks, 165 voice-policy checks and 7 audio-buffer checks passed. A local Windows executable was built solely for automated networking checks; no downloadable package or Mac build was produced. Unity was closed by the user; no temporary project copy was created.

Runtime validation: both Code-suite processes exited 0. All 14 phases passed, including wrong/short/non-digit codes, distance, actual wall obstruction, look-away, non-owner local guard, wrong target, non-finite aim, rate limit, correct solution, preservation after wrong resubmission, new-ID reconnect and private replies. The host additionally restarted the session, verified unsolved reset and solved again through the normal RPC/feedback path. Both Interaction regression processes also exited 0 with all 10 panel phases passing after the shared reach-validation change. Filtered evidence and the tested runtime hash are in `Verification/CodeTestEvidence.txt`. This is targeted validation, not a complete hostile-client audit. Physical typing, held keys, Backspace, aim/focus clearing, prompt readability and visible indicator feedback remain pending the one-instance Editor check in `CodeTerminalTestGuide.md`.

## Terminal acceptance and basic exit — 2026-10-22

The user reported that everything in the supplied code-terminal test works and authorized proceeding. This records general functional acceptance; it does not invent separate measurements or four-player test results. The preceding CODE-v6 evidence remains a historical snapshot.

Implemented an exit gate in Room 3's east wall, driven directly by the accepted terminal's server-owned solved state. The correct code removes the blocking leaf on both peers; wrong codes preserve the locked state. Terminal spawn/state/despawn notifications update the door, label and status light, including late join/rejoin and new-host reset. The gate has no separate client command or second replicated state. All current neutral avatars can traverse it once open.

Added a continuous landing floor and enclosing side/end walls. The original east-wall object is retained inactive; its transform is checked before the setup replaces it. Unrelated room geometry is preserved. The landing is outside the existing room/voice map, so normal voice remains unavailable there until a later design step. No elevator, timer, victory trigger, individual escape state, role access or complete match is included. Protocol EXIT-v7 rejects older collision layouts. The new Editor guide is `ExitDoorTestGuide.md`.

Compilation: Unity 6000.6.6f1 Windows room build succeeded with exit 0 and no C# compiler/analyzer warnings or shader errors. Editor checks passed for exit wiring, closed/open obstruction, continuous floor and bounded landing, plus the existing terminal/panel checks, 34 layout checks, view checks, 165 voice-policy checks and 7 audio-buffer checks. The local Windows executable exists only for automated networking validation; no downloadable package or Mac build was produced.

Runtime: both Exit-suite processes exited 0 with all 8 phases passing. Server-driven movement stopped both players at x=14.57 while locked, crossed the open aperture onto the landing, and stopped at its end wall (x=18.87). Wrong code kept the gate closed; a correct client submission opened it on both peers. A rejoining client received the open state and could traverse it. Host restart reset the terminal/gate and blocked movement again. Human sign/readability, visual opening and ordinary keyboard passage/reset acceptance remain pending `ExitDoorTestGuide.md`. This is a physical gate check, not a completed escape/win condition.

Regression: both Code-suite processes also exited 0 with all 14 submission/feedback/reconnect/reset phases passing against EXIT-v7. Filtered build and runtime output plus the tested assembly hash are retained in `Verification/ExitTestEvidence.txt`. Structural scene comparison confirmed no original serialized objects were removed; only the old east wall's active flag and the root list changed, with the new exit objects added. Asset metadata and GUID uniqueness checks passed. Human exit acceptance remains pending.

## Shared test completion and host restart — 2026-10-22

The user explicitly deferred the exit walkthrough and authorized the next step before that manual check. They chose the proposed temporary rule: the first player reaching the exit finishes the test for everyone. Exit acceptance remains pending; this permission is not evidence that the exit was manually tested.

Implemented `RoomTestRun.cs` and `LanPlayerRun.cs`: the host checks authoritative landing positions after the terminal opens the gate, replicates TEST COMPLETE, and stops movement/look, panel/code actions and flashlight toggles. Only the host can restart. Restart uses the same connected player objects and reserved Room 1 spawn slots, resets the terminal/panel/door, clears movement/cooldown/local draft/feedback/look state and releases the cursor. Flashlight on/off choices, diagnostic voice profiles and mutes are retained. The run stamp changes on finish and restart; server gameplay RPCs and private feedback reject requests/replies belonging to a previous state. A reconnect into a completed test sees that result and waits for the host. No gameplay roles, survivor/monster victory rule, defeat, timer, elevator or lobby was added.

`TestRunAssets.cs` wires one additional in-scene NetworkObject and updates the unedited landing sign; existing geometry is retained. Room clients now use RUN-v8. The original arena uses LIGHT-v4 because the common player RPC signatures changed, rejecting older binaries there too. The original arena has no completion controller and keeps normal movement/flashlight behavior.

Compilation: both Windows room and original-arena builds succeeded with exit 0, without C# compiler/analyzer warnings or shader errors. The room build passed new completion wiring plus exit, terminal, panel, 34 layout, view-position, 165 voice-policy and 7 audio-buffer checks. The original arena passed its existing prefab, view, policy and buffer checks. Both runtime assembly hashes match. The logs include an unavailable optional licensing access-token message; compilation/builds succeeded. These local executables were used for automated networking checks. No downloadable ZIP or Mac build was made.

Runtime: all **12 Run phases passed on both peers**, with both processes exiting 0. Checks covered no finish while locked, a client finishing first, frozen gameplay, rejection of client restart, host restart preserving connection/object IDs and ownership, cleared puzzle/panel/door state and distinct spawn slots, rejection of stale movement/panel/code/light requests and old private feedback, fresh movement/interactions after restart, the host finishing the second run, a client reconnect receiving the completed state, and a second restart preserving the rejoined player. Flashlight choices persisted through restart. The actual first crossing stopped at x=16.54 on each tested finisher. These are synthetic inputs through real RPC/server movement paths, not physical keyboard/UI tests.

Regressions: **14 Code phases**, **8 Exit phases**, original-arena owned movement/direct-transform rejection, and **6 flashlight phases** passed, with all eight additional processes exiting 0. The Exit fixture deliberately suppresses automatic completion only when launched with `-exitSmoke` in an Editor/development build so it can still exercise end-wall containment and backtracking; the Run fixture above used real completion. The arena movement checks observed approximately 8 m for the active player and 0 m for the idle player; the flashlight render check found 15,683 brightened pixels. Final review corrected an outdated original-arena LIGHT-v3 display hint to LIGHT-v4; both scenes were rebuilt and the Run suite was repeated. The other regressions precede that display-text-only correction. Filtered output, process exits and both tested/final assembly hashes are retained in `Verification/TestRunEvidence.txt`. Voice routing itself was not changed; no new microphone or physical Windows/Mac acceptance is claimed.

| Acceptance criterion | Status |
| --- | --- |
| First avatar on the unlocked landing completes the test for everyone | Passed local host-first and client-first checks |
| Completed gameplay is frozen; only host can restart | Passed both-peer RPC and restart checks |
| Restart resets puzzle/panel/door and Room 1 positions without reconnecting or changing ownership | Passed two restarts, including after an intentional client rejoin |
| Delayed old-run actions/feedback cannot affect the restarted run | Passed targeted stale-message injection checks |
| Terminal, gate collision and original-arena owned movement/light behavior | Passed targeted regressions |
| Physical controls, readable result screen, clickable restart and cursor usability | Pending combined one-instance Editor check |
| Four-player gameplay, final victory/defeat, Internet conditions and Mac build | Not implemented/verified by this slice |

## Exit/completion acceptance and changing puzzle mappings — 2026-10-22

The user reported "everything works" after the combined RUN-v8 walkthrough and authorized continuing. Record general functional acceptance of the previously deferred exit gate and completion/restart flow. This is a user-performed result, not a new four-player, microphone or Mac test. Earlier evidence snapshots retain their original handoff status.

Implemented the next small Stage 3 slice: `PuzzleMapping.cs` enumerates 720 mappings of three distinct digits (0–9), keeping Room 1's + X = + sequence. The existing `RoomCodeTerminal` now replicates the mapping ID and solved flag together, updates the existing Room 2 label, and validates the corresponding four-digit answer. Leading zeros remain intact. An in-session restart chooses a different mapping/code; reconnect preserves the current mapping and solved state. Normal rehosting creates a new mapping; debug `-puzzleId N` reproduces a logged initial mapping. The room protocol is PUZZLE-v9; original-arena LIGHT-v4 and player RPC signatures are unchanged. No new network object, geometry, roles, combat, victory rule or microphone alternative was added.

Compilation: the Windows room build succeeded with exit 0, without C# compiler/analyzer warnings or shader errors. `PuzzleMappingChecks` independently decoded every displayed key and passed all 720 unique answers, including 72 leading-zero answers, seven known vectors, determinism and eight invalid-ID calls. Existing scene wiring, gate/terminal/panel/layout, view, voice-policy and audio-buffer checks also passed. The serialized scene changed only the terminal's translation-label reference and the Room 2 waiting text; no objects were added or removed. Metadata checks passed. The local Windows executable is for networking verification; no download package or Mac build was prepared.

The 12-phase Run suite passed on both peers (exits 0): forced initial ID 0 decoded to 0120, restart changed to ID 488 / 6806 and then ID 345 / 4814, and both peers agreed at each phase. It independently read the displayed clues, verified the old answer gets Wrong feedback with the current run stamp, separately rejected a current correct answer sent with an old stamp, and retained the mapping through reconnect. The 14-phase Code suite also passed on both peers (exits 0), preserving ID 285 / 3963 through reconnect and generating ID 560 / 7807 on normal rehost. Previous range/line-of-sight/ownership/rate-limit/private-feedback validation still passed. The 8-phase Exit collision regression passed on both peers (exits 0), using ID 595 / 8248, preserving it through reconnect and restoring a locked gate on rehost. As previously documented, that fixture suppresses automatic completion; Run exercises the real result/restart path. All six process exits, filtered records and the runtime hash are in `Verification/PuzzleMappingEvidence.txt`.

Manual readability and the human read/translate/restart flow for changing keys remain pending. Automated solvability and synchronization do not establish challenge, cooperation or replayability. The displayed key is replicated to clients; this is not a secret protected against modified clients. Voice, movement and flashlight implementation were not changed, and unrelated physical tests were not repeated.

## Variable-mapping acceptance and microphone-free messages — 2026-10-22

The user reported **"nice job you can continue i tested everything"** after the changing-puzzle handoff. This records general acceptance of the supplied Editor walkthrough; it does not add independent platform, four-player or replayability measurements. `Verification/PuzzleMappingEvidence.txt` remains the unchanged historical handoff snapshot.

Implemented a manual symbol/number pad inside the existing right-hand voice panel. Esc releases the pointer; buttons compose one to four characters from `0123456789+X=?`, Erase/Clear edit the draft, and Nearby/Radio select the route. No microphone is needed. The pad never reads a clue, calculates an answer, fills the terminal or relays another message automatically. The host applies the existing voice policy and actual positions. Free/imprisoned diagnostic survivors can transmit; the monster only receives nearby survivors; eliminated/outside-map players have no access. Mutes suppress received voice and symbols together. Your own echo confirms acceptance without exposing recipients.

Runtime code is in `LanVoiceSymbols.cs` and `SymbolMessage.cs`; small lifecycle/UI hooks are in `LanVoice.cs`, `LanVoiceInput.cs` and `LanSession.cs`. New `SymbolMessageChecks.cs` validates the bounded wire format, `SymbolSmokeProbe.cs` provides the opt-in development fixture, and `Scripts/Test-Prototype.ps1 -Suite Symbols` runs it. No scene, prefab, Inspector or package changes are needed. Room protocol is SYMBOLS-v10; the original arena stays LIGHT-v4 and has no symbol pad or message handlers.

Messages carry the current run stamp, voice revision and sender sequence. The host validates the allowed characters/channel/context and limits each sender to one accepted message per second. Only the host authors downstream delivery. Temporary feeds retain up to four entries for 12 seconds each and have no replay/persistent history. Run state, disconnect, mute and any room/profile revision change clear draft/feed; global revision clearing may also clear an uninvolved player's draft. That conservative behavior is explicit prototype scope. A rejected request is not retried automatically.

Compilation: the Windows room development build succeeded with exit 0. All **1,051 symbol payload cases** passed, covering leading zeros/symbols/context, consumed headers, every malformed byte value for relevant fields, exact payload bounds and invalid drafts. Existing exhaustive 720-mapping, scene wiring, room/view, 165 voice-policy and 7 PCM/buffer checks also passed. No C# compiler/analyzer warnings or shader errors were found. The local executable is for multiplayer validation; no downloadable package or Mac build was prepared.

Both local Windows symbol-test processes exited 0 and passed **16 phases**: same-room Nearby, blocked doorway/distance, adjacent radio 1-2 and 2-3, blocked 1-3, monster listening/transmit limits, imprisoned radio, eliminated blocking, mute all, malformed/replayed/old-revision/forged/burst traffic, outside-map rejection, new-ID reconnect with individual mute, completion clearing and restart with stale-run rejection followed by fresh leading-zero messages. Muted recipients still received permitted packets but displayed none. No microphone was opened. This is targeted prototype validation, not a comprehensive security audit.

The first test run passed phases 0-14, then exposed a fixture timing race: one peer's fresh message could arrive while the other was still asserting that old-run messages had been rejected. The fixture now asserts rejection before a separate later send window; the rebuilt rerun passed. Failed logs remain locally in `TestResults/symbols-first-*.log`. No runtime permission was weakened to pass the check.

Regressions: the final room player passed all **12 Run phases** (real puzzle completion, two restarts, changing mapping, stale requests and reconnect) and all **10 Rooms phases** (authoritative areas, movement/collision and synthetic voice routing). Shared voice lifecycle hooks also prompted an original-arena rebuild, which compiled successfully with its existing policy/audio/view checks; all **12 Voice phases** passed there. Both processes in every suite exited 0: eight successful process exits across Symbols, Run, Rooms and Voice. The final build logs have no C# compiler/analyzer warnings or shader errors. Filtered records and both runtime hashes are saved in `Verification/SymbolMessageEvidence.txt`. No scene/prefab/package changes were produced by either build.

Manual button input, fifth-character limit, Erase/Clear, feed readability/expiry and cursor behavior remain pending the one-instance walkthrough in `SymbolMessageTestGuide.md`. Four human participants, real communication challenge, complete accessibility, Mac behavior and final PvP roles are not established by these automated checks.

## Deferred symbol check and four-player lobby — 2026-10-23

The user said they would test the symbol pad later and then authorized continuing. Its manual control/readability check remains deferred, not passed. When asked about provisional lobby rules, the user selected **"Choose the monster randomly instead"** of host selection. Exactly four players are required to start, and a disconnect during a role round ends it with a clear reason. This authorizes the next small foundation without claiming Stage 3 or a complete PvP match is accepted.

Implemented **Host PvP** beside the original Host/Join controls. It opens a waiting lobby with server-replicated roster, phase, round, random monster ID and end reason. The host starts only when exactly four unique players have completed scene synchronization and own spawned avatars. Each start selects one monster and three survivors; repeated selection is allowed. A fifth player is rejected when full, and all joins are rejected during the role round. Ordinary Host retains the existing solo technical test.

While waiting, movement, puzzle actions and normal in-game voice/symbols are blocked. A running role assignment drives the existing communication policy and survivor-only panel/code input, with host validation. Diagnostic setters cannot change a PvP role. Everyone is currently Free, and both roles retain the prototype flashlight and capsule/controller. The monster can move and hear nearby survivors but cannot transmit, radio, toggle the survivor panel or submit a puzzle code. Role names are visible in the prototype UI.

The host can end the role fixture and return everyone to the lobby. A non-host participant disconnect automatically does the same, showing the departed ID without declaring a winner. Existing players remain connected; rejoining in the lobby can restore 4/4 and permit a new start. Host loss ends the session and returns clients to the connection screen; no migration. Returning to the lobby preserves the puzzle until an explicit new start resets players/panel/puzzle/door. Run stamps and cleared communication buffers prevent prior-round activity leaking through stop/start. Landing completion remains enabled only in ordinary Host technical mode; PvP victory/defeat, attacks, capture/rescue and life-state transitions remain future work.

Files: new `PvpLobbyState.cs` and `RoomPvpLobby.cs` extend the existing RoomTestRun component without new scene objects; `LanSession.cs` handles mode selection/readiness/admission; player input and voice files enforce assigned roles. New `PvpLobbyChecks.cs`, `LobbySmokeProbe.cs` and `Scripts/Test-Lobby.ps1` provide repeatable validation. Room protocol is LOBBY-v11 because the run's network layout changed. Original-arena LIGHT-v4 and packages remain unchanged. No Inspector, prefab or scene edits are required.

Compilation: the Windows room build passed with all existing checks plus **34 lobby checks**, including all four possible monster indices, exact 1+3 membership, duplicate/incomplete/invalid roster rejection, network serialization and restart state. The first integration attempt exposed a timing gap: a player object could exist before the completed connection callback. Readiness now explicitly tracks those callbacks; the test's under-four check uses the authoritative connection count rather than a potentially one-frame-old replicated roster. The first failed host log remains locally in `TestResults/lobby-first-host.log`.

The rebuilt four-process test passed all **12 phases on all four peers**, across three starts. Every peer observed monster IDs **2, 2, 1**, demonstrating synchronized assignments and permitted repeats. It checked lobby freezes, host-only round control, owned movement, assigned-role Nearby/Radio audio and symbols, ignored diagnostic overrides, monster code rejection, survivor solving, host end, stale requests after reset, disconnect/rejoin and a third start. Client ID 3 left and returned as ID 6; everyone saw the lobby reason and unchanged waiting puzzle. Host-stop cleanup passed. Two additional processes verified explicit full-lobby and running-round rejection. All six processes exited 0. Synthetic PCM and strings were used; no microphone was opened.

The ordinary Host room mode also passed the **12-phase Run** regression and **16-phase Symbols** regression, with all four processes exiting 0. Its accepted puzzle completion/restart and diagnostic symbol permissions remain functional. These are automated local results, not a human four-player game session, audible microphone test or broad security audit.

The original LAN scene was rebuilt for shared player/voice changes. Its movement regression passed independent ownership, about 8 m of movement per active player, zero movement for the inactive peer, rejected direct client transforms and host-disconnect handling. Its **12-phase Voice** regression passed synthetic routing, role/life restrictions, mute, rate limits and audio-buffer consumption. Both processes in each suite exited 0. In total, all **14 test processes** passed across the four-player lobby/rejection probes and four regression suites. Both Windows builds exited 0 with no C# compiler/analyzer warnings or shader errors. No scene, prefab or package changed; no download package or Mac build was made. Filtered logs and runtime hashes are in `Verification/PvpLobbyEvidence.txt`.

## Lobby/symbol acceptance and revised communication direction — 2026-10-23

The user said **"everything works very nice, you can continue"** after the lobby handoff and then explicitly **"symbols work too"**. Record general acceptance of those supplied walkthroughs; this does not claim a new physical-platform test or a complete four-human match. These confirmations supersede the pending manual statuses in the historical entries and evidence snapshots above.

The user approved the proposed first attack rules: left click, 2 m reach, 1-second cooldown, a 100-degree viewing cone and clear line of sight at server processing, without a visibility hold or flashlight requirement. This is an outcome-only test before damage/cells/rescue. The user also proposed a later flashlight-only monster type; it is a design idea, not implemented rendering or attack behavior.

During implementation the user clarified that every player should use a microphone and that the game should be played with friends, referencing Big Walk as inspiration. This supersedes the original requirement for a production microphone-free alternative. Hide the symbol pad and feed in PvP, retaining the accepted technical tool in ordinary Host. Microphone hardware enforcement and friend invitations are not included. Decisions 016/017 and Specification.md record the change.

## Attack feedback implementation — 2026-10-23

New AttackGeometry and LanPlayerAttack files extend the existing player without a new scene component. Requests carry only aim and run stamp; the server validates sender ownership, monster role, active phase, finite aim, first-hit target, eye-to-eye range and cooldown. Misses consume cooldown. The survivor's latest accepted yaw/pitch, a fixed cone and an unobstructed sight ray determine seen/unseen. Camera FOV and flashlight status do not decide the result. Only attacker and target get temporary feedback; round changes clear it and reject stale requests/replies. Mouse capture and attack are separate clicks; holding the button does not repeat.

No health or capture state exists in this slice. Everyone stays Free, so repeated hits cannot immobilize or eliminate players. Puzzle and voice permissions retain the accepted role rules. The host-end/disconnect behavior remains the role fixture's finish. New serialized defaults on the existing player expose reach/cooldown/view angle for later tuning, with no required Inspector changes.

Room protocol is ATTACK-v12; original arena is LIGHT-v5 because the shared player RPC list changed. Matching builds are required. Packages and scenes remain unchanged. The existing player prefab records only the three approved attack defaults (2, 1, 100); no manual Inspector setup is needed. New AttackGeometryChecks, AttackSmokeProbe and Test-Attack.ps1 make the checks reproducible; the opt-in development fixture selects host and remote monster paths, while ordinary lobby starts stay random.

## Attack compilation and verification — 2026-10-23

The user's Unity Editor was open. A direct batch attempt exited before compilation because the project was already in use; testing moved to an isolated source copy without closing that Editor. The first compile of the new fixture found an int/ulong expression error and an obsolete FindObjectsByType overload; both were corrected. Final Windows room and original-arena builds succeeded with no C# compiler/analyzer warnings or shader errors. The source/configuration comparison in `Verification/AttackEvidence.txt` links the tested copy back to this checkout.

The room build passed **39 attack geometry checks** (horizontal/vertical 50-degree edges, exact 2 m reach, invalid/degenerate/finite inputs), plus the existing 720 puzzle mappings, 1,051 symbol cases, 34 lobby checks, layout/wiring/view and voice policy/audio-buffer checks. The attack network fixture passed **19 phases on four peers**, deliberately exercising both the host and a remote player as monster. Tests covered seen/unseen, lights off/on, 49/51-degree directions with 20/140-degree camera FOV, pitched look, near/out-of-range hits, wall obstruction, misses, rate-limited bursts and cooldown recovery, forbidden roles, malformed aim, lobby rejection, stale attacks/feedback and round reset. A fifth process confirmed ordinary Host rejects attacks and retains its technical symbol UI. No microphone was opened and these fixtures were silent.

The first existing lobby regression failed during radio phase 4. Its extra rejected client disconnected during transmission, exposing that LanVoice broadcast a new state even when that client had no profile. This invalidated in-flight packets despite no participant changing. The fix broadcasts only after an existing profile is removed; actual participant departures still update state. The fixture now explicitly asserts that an unknown disconnect leaves the voice revision unchanged. Its real full/running rejection probes and the entire 12-phase four-player lobby run subsequently passed, including assigned-role voice/symbol routing, disconnect/rejoin, reset and cleanup.

The rebuilt source also passed the **12-phase Run**, **16-phase Symbols**, and original-arena owned-movement regressions. All **17 final test processes exited 0** (five attack, six lobby/rejection, two Run, two Symbols, two Movement). The movement check covered each player's movement with the other idle, owner camera/controller gates, rejected direct transform requests and host disconnect. These results do not claim physical mouse acceptance, audible microphone quality, a Mac test, Internet latency fairness or a complete four-human match. No download ZIP or Mac build was created.

## Next step at the attack handoff (superseded below)

Use `AttackTestGuide.md` for the short Editor check and optional local four-window input/readability test. A second physical computer, Mac build or download package is not required. After accepting this feedback slice, define the injury lifetime and first capture/rescue behavior before adding life-state transitions. Keep the flashlight-only monster type for a later slice. Microphone setup and clarity should be a separate follow-up for the friend-group direction; Steam/invites and lighting redesign remain deferred.

## Capture/rescue decisions and implementation - 2026-10-23

The user authorized continuing and then chose persistent injury without auto-healing or a movement penalty, and a **two-second E hold** instead of instant rescue. The other proposed settings were retained: marked Room 1 holding spots, 2.5 m clear line of sight, full-health rescue with three seconds of protection, second-capture elimination and a monster win when nobody remains free. Jumpscare visuals/audio were explicitly deferred. This is permission to proceed; the earlier physical attack control/readability check remains pending.

Implemented `SurvivorState`, `LanPlayerLife`, `LanPlayerRescue` and `RoomCapture` within the existing player/run components. The server owns health condition, capture count, life epoch and protection expiry. Seen hits injure healthy survivors; another hit captures. Unseen hits capture immediately. First capture teleports to one of three Room 1 holding spots; second capture hides/disables the eliminated body and blocks normal input/voice. Prisoners can look, use their flashlight and communicate but cannot move, solve or rescue. Rescue requires continuous valid owner input, role, range and first-hit sight checks for two seconds; individual progress cannot be pooled. Release, invalid aim/range, input timeout or rescuer life change resets it. A new epoch rejects input queued before a life transition. Client query capsules support local rescue aiming while CharacterControllers remain server-only.

Runtime holding markers reuse existing materials and depth-tested labels; no scene, prefab, package or Inspector changes are required. Captures/rescues preserve the current puzzle and world progress. With no free survivors, everyone remains connected and returns to a monster-win lobby. Host restart clears life/captures/protection and resets the world. Disconnects remain no-winner interruptions. Voice now uses actual life states in PvP, while ordinary Host retains its diagnostic profiles. Survivor escape victory and CCTV remain unimplemented.

Room protocol is **CAPTURE-v13**; original arena is **LIGHT-v6** because shared player state/RPC signatures changed. Matching current builds are required. The earlier Windows/Mac human movement and voice acceptances are historical; no fresh physical-platform or microphone result is implied.

## Capture/rescue compilation and automated verification - 2026-10-23

Both Windows x64 Mono development builds succeeded in the isolated `work/attack-validation` project using Unity **6000.6.6f1**. Both Unity processes exited **0**. The **228** source/config/script files were byte-identical to the primary project after validation. No compiler/analyzer warnings, shader errors, managed exceptions or fixture FAIL markers were found in the selected final logs. This turn had no failed compilation or gameplay fixture runs; routine shell output collection corrections did not change gameplay code.

- **25 capture rule/snapshot checks:** seen injury, persistence, unseen capture, capture count, rescue health, exact protection expiry, elimination, reset, malformed time inputs, serialization and holding-spot separation. Existing **39** attack geometry, **720** puzzle variants, **1051** symbol cases, **34** lobby checks, **165** voice-policy and **7** audio checks also passed, along with scene wiring, layout and view checks.
- **Capture: 24 phases on four real processes.** Both host and client monster paths; a client rescuing the host; injury, first-capture teleport, blocked prisoner movement/puzzle input, monster/range/wall/stale-target rescue denial, release/re-hold reset, successful held rescue, protection, second-capture elimination, stale life/round movement rejection, captured-rescuer interruption, puzzle preservation, monster outcome and fresh-round reset. Silent PCM reached permitted listeners from a prisoner; an eliminated sender/recipient was blocked. The client aiming query hit the prisoner's query collider.
- **Attack: 19 phases on four peers plus one ordinary-Host rejection process.** The fixture explicitly resets life before each geometry phase to isolate visibility/range/cooldown coverage; capture persistence is covered by the separate capture fixture.
- **Lobby: 12 phases on four peers plus two rejected-connection probes.** Roles, communication permissions, restart, disconnect/rejoin and host-stop cleanup still passed.
- **Run: 12 phases on two peers; Symbols: 16 phases on two peers.** Existing neutral puzzle completion, resets, reconnect, stale requests, diagnostic routing and mutes still passed.
- **Original arena: two movement processes and two flashlight processes.** Ownership, controller/camera gates, replicated movement, rejected direct transforms, flashlight late join/aim/reconnect and rendered light/cleanup passed.

All **23 test player processes** exited **0**. No microphones were activated; capture voice packets were silent. No Mac build, ZIP or two-physical-computer test was performed. Selected evidence is committed in `Verification/CaptureEvidence.txt`; complete logs and built players remain ignored. The validated Windows room and original-arena output is copied to the primary project's usual `Builds/Rooms` and `Builds/Windows` paths for local use, with every copied file hash-checked.

## Next small step at the capture handoff (superseded below)

Use `CaptureTestGuide.md` for Editor checks and the optional Editor-plus-three-local-client walkthrough. Human E-hold behavior, marker/HUD readability, real microphone transitions, four-friend balance and latency fairness remain unverified. After that walkthrough, define the survivor escape victory rule for a small follow-up. Do not add the remaining roadmap, jumpscares, Steam or the flashlight-only monster in this slice.

## User gameplay report - 2026-10-23

The user reported attacking/killing one player with the monster, then solving the puzzle and taking the two remaining survivors to the exit without the game ending. Attacking/killing those two survivors then ended the game. This confirms the reported attack/puzzle/exit sequence and monster finish in manual play. It does not separately establish rescue-hold behavior, protection timing, exact capture-versus-elimination states, restart, microphone transitions or every earlier attack criterion.

Live source inspection confirms this is the current CAPTURE-v13 boundary: `RoomTestRun.Update` skips landing completion in PvP, while `CheckSurvivorDefeat` ends the round when no survivor is free. Survivor escape victory was deliberately deferred, so the missing exit finish is not a newly introduced regression. The next implementation needs a survivor win rule. Proposed choice: the first free survivor reaching the unlocked landing wins for the team; alternative: every remaining free survivor must reach it. Await the user's choice before changing gameplay. No new compilation or gameplay test is claimed for this report-only update.

## Survivor-team escape - completed 2026-10-24

The user chose **every remaining free survivor must reach the exit**, then clarified that a survivor dying en route must not stop the team from winning. Implemented the current-position rule: after solving the puzzle and opening the gate, all healthy/injured survivors must be together on the landing beyond it. Prisoners and eliminated players do not count. Capture/elimination immediately recalculates the requirement, so a traveller's loss can trigger victory for the remaining free teammates already waiting. Another free survivor outside still prevents victory. No free survivors produces a monster win. Leaving the landing removes that player's arrival; there is no persistent individual escape or landing immunity.

`EscapeRules` centralizes the existing landing bounds and team outcomes. `RoomCapture.CheckPvpOutcome` runs on the host each frame and after capture/elimination, requiring the full original connected/ready roster to avoid a disconnect shortcut. `RoomPvpLobby` displays the replicated survivor result and reuses the existing connected restart flow. The original neutral Host test still completes on first arrival. No network fields, RPC signatures, packages, scenes, prefabs or Inspector settings changed. Room protocol is **ESCAPE-v14** for matching behavior; the original arena remains **LIGHT-v6**.

### Compiled and automated results

Unity **6000.6.6f1** compiled the Windows room development build in the isolated validation project and exited **0**. All **235 source/config/script files** matched the primary project byte for byte. The selected final logs contain no C# or analyzer compiler warnings/errors, shader errors, managed exceptions or fixture FAIL markers. The original arena was not rebuilt for this room-only outcome change. No Mac build or ZIP was made.

- **154 escape rule/boundary checks passed**, plus the room builder's existing puzzle, symbol, lobby, attack, capture, scene, view, voice-policy and audio checks.
- **Escape: 26 phases on four actual local processes passed.** Locked exit, monster-only arrival, incomplete arrivals, leaving the landing, all-three arrival, host survivor/client monster, prisoners, injury, real held rescue, elimination en route, partial losses with someone still outside, zero-free monster victory, restart, stale input and disconnect interruption. Phase 14 eliminates the travelling survivor on their second capture while two free teammates wait on the landing; all four peers report `SurvivorsWon`.
- **Capture regression: 24 phases on four processes passed**, including held rescue, protection, elimination and silent-packet life-state voice filtering.
- **Lobby regression: 12 phases on four processes plus two rejected-join probes passed**, including disconnect/rejoin and restart.
- **Neutral Run regression: 12 phases on two processes passed**, preserving first-arrival completion, connected resets, stale request rejection and reconnect.

All **16 test player processes exited 0**. The escape fixture uses server placement and direct terminal setup to arrange scenarios; tested movement, attacks and held rescue use the actual owner/server paths. These results do not establish physical controls, UI readability, microphone quality, Internet latency fairness or a complete four-friend match. Filtered evidence is in `Verification/EscapeEvidence.txt`.

The matching tested room player is now in the primary project's `Builds/Rooms/BackroomsPvP.exe`: **312 files copied and SHA-256 verified** against the validated output. No download, new local build or second computer is needed for the supplied Editor-plus-three-client check. Generated binaries/logs remain outside Git.

### Next small step at the escape handoff (superseded below)

Use `EscapeTestGuide.md` to repeat the reported two-survivor exit scenario, the en-route elimination case and a connected restart. Human acceptance remains pending. The earlier report does not separately accept rescue/protection timing, microphone transitions or all controls/readability. After that check, choose the next small gameplay or microphone-clarity slice; no additional roadmap systems are included here.

## Escape acceptance and local microphone setup - 2026-10-24

The user reports that the escape test works and explicitly requires victory with one imprisoned survivor when the others reach the exit. No outcome-code change was needed: escape phase 10 already creates exactly that case, checks that the teammate remains imprisoned and verifies `SurvivorsWon` on all peers. The runtime instruction now explicitly says prisoners do not block victory. Possible next-floor revival remains a future idea; no next floor or revival was implemented.

The user also authorized continuing through checked checklist items without a pause after every manual check. Record acceptance precisely and continue within resolved rules. The next small completed item is local microphone setup: explicit enabling works in the PvP lobby, the local input meter updates without push-to-talk, refresh/input controls help select a device, and text distinguishes lobby-paused, idle and role-forbidden transmission. Lobby setup never transmits. Running monsters/eliminated players cannot capture; survivors/prisoners retain push-to-talk. No new network data, protocol version, package, prefab or Inspector setup was needed. Focus loss, disconnect and device change still stop capture.

Unity 6000.6.6f1 compiled the Windows room development build with exit **0** and the existing rule/wiring checks passed. All **235 source/config/script files** matched the isolated validation project. **20 synthetic-input checks** passed in real lobby/capture states, including a nonzero local meter with no voice send, a prisoner allowed to check input, and an eliminated player blocked. The **12-phase lobby** with two rejection probes, **24-phase capture** and **26-phase escape** suites passed; all **14 player processes exited 0**. Selected logs contain no compiler/analyzer warnings/errors, shader errors, managed exceptions or fixture FAIL markers. No microphone device was opened, and the fixtures were silent. The original arena was not rebuilt; ESCAPE-v14/LIGHT-v6 remain compatible. Evidence: `Verification/MicrophoneSetupEvidence.txt`.

Physical device selection, OS permission, live meter/UI readability and actual microphone transitions remain pending; use one Editor instance and `MicrophoneSetupGuide.md` for the local checks. No second computer is needed for that setup. This does not mark every earlier rescue/protection/latency criterion passed.

The user approved the next electrical-defense slice: a Room 1 switch activates a marked Room 3 terminal zone that halves monster movement speed for eight seconds, with a twenty-second cooldown. The monster can hit a Room 2 fuse to disable it; a survivor holds E for two seconds to repair. Implementation follows after this checked microphone step. `Checklist.md` summarizes current state.

## Electrical defense implementation and verification - 2026-10-24

Implemented `DefenseState`, `RoomDefense`, `DefenseTarget` and `LanPlayerDefense` plus small extensions to existing movement, interaction, attacks and held rescue. A separate Room 1 south-wall switch activates a marked area in front of Room 3's terminal for eight seconds. Only the monster's horizontal walking speed inside it is halved. Twenty seconds from activation must pass before reuse. The monster's existing validated attack can break the Room 2 south-wall fuse, immediately ending the effect and blocking activation. A free survivor can repair it with a continuous two-second E hold at 2.5 m with unobstructed sight. Repair does not auto-activate or clear cooldown.

The server writes one atomic fuse/timer/epoch snapshot on the existing run component and derives movement from role, position and server time. Existing owner requests carry round/life/fuse generations; a first-hit physics ray validates the actual switch or fuse. Held repair reuses the owner-only progress and input-timeout path while preserving rescue. Capture/life transitions cancel it. Multiple holders cannot pool time. A new round resets the fuse/timers; puzzle progress survives breaks, repairs and captures. Ended rounds have no slow effect. Runtime geometry reuses materials and labels; no scene, prefab, package or Inspector changes were required.

Room protocol is now **DEFENSE-v15** because the run's replicated layout changed. The original arena remains **LIGHT-v6**: no shared player network fields or RPC signatures changed, and that scene has no run component. It was not rebuilt. The current local room client must match the Editor; the older ESCAPE-v14 room client cannot join.

### Actual verification

The final Windows room development build compiled under Unity **6000.6.6f1** and exited **0**. All **248 source/config/script files** were byte-identical to the isolated validation project. Selected final logs contain no compiler/analyzer warnings/errors, shader errors, managed exceptions or fixture FAIL markers. Both build attempts in this slice succeeded; the fixture was tightened before the final build/test run, without a failed gameplay run.

- **29 defense rule/snapshot checks passed:** exact eight-second expiry and twenty-second readiness, fuse break/repair and stale epochs, cooldown preservation, reset, finite inputs, floor-zone boundaries and serialization. All existing room-builder rule/wiring checks also passed.
- **Defense: 26 phases on four actual peers passed.** Actual owner switch requests, measured monster-only slowdown, normal survivor/outside/expired movement, breaking while active, twenty-second cooldown, release/retry of held repair, range/wall/role denial, capture interrupting repair, a prisoner unable to repair, another survivor taking over, puzzle preservation, stale round/fuse input rejection, restart, client monster, host repairer and disconnect cancelling a live effect. The test uses actual 8/20-second server timing. Teleports and direct terminal setup arrange the scenarios; actions use the gameplay input paths.
- **Capture: 24 phases on four peers; Escape: 26 phases on four peers passed.** Existing injury/rescue/protection/elimination, life-state communication and team outcomes remain correct. Escape phase 10 again leaves one teammate imprisoned while the other two reach the landing and all peers receive `SurvivorsWon`.
- **Lobby: 12 phases on four peers plus two rejection probes; Attack: 19 phases on four peers plus ordinary-Host rejection; neutral Run: 12 phases on two peers passed.** Existing roles, permissions, reconnect, attack reach/visibility/cooldown, panel/code use, completion and reset remain intact. The synthetic local-mic checks also remain in the lobby/capture fixtures.

All **25 player processes exited 0**. No microphone device was opened; the fixtures used synthetic/silent inputs. No Mac build, download ZIP, Internet or complete four-human test was performed. Filtered evidence is retained in `Verification/DefenseEvidence.txt`. The current tested client is copied to the primary `Builds/Rooms/BackroomsPvP.exe`, with all **312 build files SHA-256 verified** against the validated output.

### Remaining checks and next small step

Use `DefenseTestGuide.md` for the numbered Editor-plus-three-local-clients check; use `MicrophoneSetupGuide.md` for the single-Editor local mic check. Human controls, label/zone readability, hardware permission/device choice and camping/usefulness remain unverified. The next practical step is a short defense playtest around the terminal, fuse, switch and holding spots, then tune the provisional values from observations. Possible next-floor prisoner revival remains recorded only as a future idea. The current host new-round start still restores everyone; no floor transition is included.

## Editor local-client launcher - 2026-10-24

The user deferred the microphone and electrical-defense human checks, authorized continuing and requested a completion reminder. They chose **Leave jumpscares for later** when asked about the next capture-feedback slice. Preserve those choices and improve repeatability of the pending tests.

Implemented **BackroomsPvP > Local PvP > Launch 3 Local Clients**. With the Editor hosting PvP at 1/4, it checks the local room client then launches three real Windows processes. They join localhost using the host's current transport port, leaving the host to start the round normally at 4/4. Duplicate batches, nonempty/running lobbies, other platforms and stale/missing builds are rejected with a Console explanation. The Stop command, Play-mode exit, script reload and Editor exit close only the processes this helper launched. Manually opened games and the Editor are not part of its cleanup list.

The room builder writes a receipt alongside the executable containing Unity/protocol, canonical relative source inputs and the finished runtime assembly hash. The checks cover saved runtime/assets, pinned packages and relevant settings, excluding Editor-only scripts. This detects ordinary stale clients, not unsaved live Inspector changes or adversarial modifications. Room protocol remains **DEFENSE-v15** and original arena **LIGHT-v6**; the only runtime-source change exposes the existing protocol string as a constant. No gameplay, RPC, replicated field, package or scene changes were made.

### Verification and issue resolved

Initial separate-session checks rejected a newly built receipt before any clients started. Per-file diagnostics identified `ProjectSettings.asset`: Input System temporarily inserted the input-actions asset into `preloadedAssets` during build, then restored it. Three preflight checks exited 1 while diagnosing this; no gameplay process had failed. The fix records the authoring input fingerprint **before BuildPlayer** and the finished assembly hash afterward, preserving full settings checks. The pinned package's build helper confirms the temporary add/remove behavior. A subsequent fresh-session check passed; final tests also include an actual temporary filesystem change to verify the guard detects changes and returns to matching after removal.

The final Windows room build and the final fresh-session Unity Editor check both exited **0** under Unity **6000.6.6f1**. All **253 source/config/script files** match the isolated validation project. Editor-only cleanup/check refinements after the player build were compiled and executed in that final fresh-session check; runtime/assets were unchanged. No compiler/analyzer warnings/errors, shader errors, managed exceptions or fixture FAIL markers appear in the selected final logs.

- **Ten receipt cases passed:** current binary/settings, incompatible schema/protocol/Unity version, changed source fingerprint/runtime hash, damaged receipt, missing executable, actual file change and restored matching state.
- **Four actual player processes passed** the existing twelve-phase lobby fixture and exited **0**, using the same process/argument launcher as the menu: roles, owned movement, communication permissions, puzzle access, restart, reconnect and host-stop cleanup.
- **Scoped cleanup passed:** two additional fixture-owned game processes verified that Stop removes the tracked client and leaves an untracked sentinel alive. The fixture then closed its sentinel. These deliberate cleanup terminations are not reported as normal exit-code-zero gameplay runs.

The tested client and receipt are copied to the primary `Builds/Rooms`: **313 files SHA-256 verified**. All **178 receipt inputs** were additionally checked against the primary project's saved files, establishing that the copied receipt matches this workspace. No Mac build, download ZIP, microphone capture or AI was used. Earlier gameplay evidence remains historical; the previous twenty-five-process defense suite was not rerun for this Editor-tool change.

Clicking the menu with the Editor itself hosting, visible window behavior, real microphone hardware, defense controls/labels and camping/balance remain manual checks. The automated host was a standalone player; do not describe it as a human Editor-host playtest. See `Verification/LocalPvpLauncherEvidence.txt` and `LocalPvpTestGuide.md`.

### Completion reminder and next step

A single completion follow-up is configured in this chat to remind the user about **MicrophoneSetupGuide.md** and **DefenseTestGuide.md**, using the new **LocalPvpTestGuide.md** launcher instructions. It stays quiet while work is ongoing and is instructed to pause after one reminder. These human tests remain pending. Jumpscares, next-floor revival and the other later systems remain deferred. The next practical step is the requested local mic/defense walkthrough; no new balance result is inferred from automation.

## First view-only CCTV - 2026-10-24

The user authorized continuing while deferring the manual checks, then approved **three fixed doorway views selected with 1–3, normal voice/audio unavailable, and puzzle/terminal information hidden**. Warning lights and other interactions remain later. The previous one-time mic/defense reminder was delivered and deleted; it is not an ongoing repeated reminder or evidence that the user tested those features.

Implemented `CctvRules`, `CctvPrivacy` and the `LanPlayerCctv` partial. Eligibility uses the existing authoritative round/role/life state and local ownership. Only an eliminated survivor in a running round can select indices 0–2. Reuse the existing owner camera with fixed poses, 50-degree vertical field of view and 12 m far plane. The player's networked transform remains unchanged. The left panel supplies camera buttons and the 1–3 keyboard controls; the voice panel suppresses diagnostic locations. Normal gameplay input/voice permissions remain unchanged.

Reserved previously empty project layer **30, CCTVHidden**, in `ProjectSettings/TagManager.asset`. Seven existing clue/terminal renderers are assigned to it at session spawn, with private shadows disabled; their previous layer/shadow settings return on despawn. Live cameras retain the layer and CCTV excludes it. Physics ray masks still include it. A missing privacy setup fails closed to no scene. This is normal-client render/UI redaction, not network secrecy. No scene/prefab geometry or package change was needed; there is no manual Inspector setup.

Local game audio volume is zero while viewing CCTV. The actual prior value, camera culling mask, field of view and clipping settings are restored when leaving the state, resetting the round or despawning/destroying the player. The existing owner listener remains enabled, so there is still exactly one active camera/listener. No extra camera or render texture is used for ordinary gameplay; test-only render requests create the evidence images.

### Compiled, networked and rendered verification

Both Windows room and original-arena development builds compiled under Unity **6000.6.6f1** and exited **0**. All **264 source/config/script files** were byte-identical to the isolated validation project. The final selected logs contain no C# or analyzer compiler warnings/errors, shader errors, managed exceptions or fixture FAIL markers. This slice had no failed compilation or gameplay run.

- **109 CCTV checks passed**, covering owner/round/role/life combinations, fixed poses, bounds, camera mask and physics/layer separation; the scene wiring check covers all **seven private renderers**. Existing room-builder puzzle, symbol, capture, escape, defense, voice/audio and geometry checks also passed.
- **Four-player CCTV plus capture: 24 phases on each peer passed.** Actual owner attacks/rescue create client and host elimination. Checks cover healthy/injured/prisoner/monster denial, local and remote selection guards, all three camera indices, fixed transforms, stationary networked body, one active camera/listener, zero local volume during viewing, restored 0.37 prior volume, hidden location UI and camera settings after round end/reset. Existing capture/rescue/protection/voice tests run alongside these observations.
- **Three render comparisons passed:** the Room 1 symbols, Room 2 translation and code terminal changed **63,989**, **63,995** and **49,976** pixels respectively between live and filtered frames. Each filtered image matched its renderer-disabled reference with **zero mismatched pixels**. Three actual feed images and nine comparison images were generated. The three feed images and a live/hidden translation comparison were also visually inspected; they show doorway views and successful clue redaction.
- **Defense: four peers / 26 phases; Escape: four peers / 26 phases; neutral Run: two peers / 12 phases passed.** Existing interaction, physics, outcomes, prisoner exclusion, connected reset and ordinary live views remain intact.
- **Editor launcher: ten receipt cases and four real lobby peers passed**, including roles, movement, communication, reconnect and reset. Its two additional fixture-owned cleanup probes passed expected scoped termination.
- **Original arena: two movement peers passed**, including owner camera/listener gates, visible movement, rejected direct transform requests and host disconnect. Its protocol remains LIGHT-v6.

All **20 normal game processes exited 0**, plus the two deliberate cleanup probes. Both build processes and the fresh-session launcher Editor check exited **0**. No microphone device was opened; the test voice frames were synthetic/silent. No Mac build, ZIP, Internet or full four-human playtest was performed. Evidence is in `Verification/CctvEvidence.txt`; images are in ignored `TestResults/CCTV`.

The current room protocol is **CCTV-v16**, requiring matching room capabilities. The original arena remains **LIGHT-v6** because no player network field or RPC signature changed. The tested local room and arena builds were copied back with all files hash verified, including the room build receipt, which was also checked against this workspace. The normal Editor launcher can use these current local clients without a download or rebuild for this handoff.

### Remaining human checks and next small step

Use `CctvTestGuide.md` later for 1–3/button usability, framing, audible restoration and active-CCTV shutdown/rehost. Earlier mic hardware, defense controls and camping/balance checks remain deferred. The automated CCTV run checks round-end/reset restoration; the specific active-CCTV disconnect/shutdown case remains a manual check. This step adds no warning interaction, camera tracking, jumpscare or next floor. Continue in small resolved slices without claiming pending human checks passed.

## CCTV disconnect and host-loss follow-up - 2026-10-24

The user said they still cannot check the prototype and authorized continuing. Keep all human checks pending. This follow-up closes the automated active-CCTV shutdown coverage gap recorded above, without introducing a new gameplay rule.

Added the opt-in development-only `CctvLifecycleProbe` and `Scripts/Test-CctvLifecycle.ps1`. Four actual Windows players coordinate through a unique local control folder, so the test can continue while peers are disconnected and server time resets. Real owner attack requests and held rescue input produce three capture/rescue/elimination sequences. The host-only fixture chooses deterministic roles and places actors; it never directly assigns an eliminated life state. Normal sessions do not run the fixture. A development hook calls the same start/join method as the session UI.

The **34-step lifecycle test passed**. It checks an eliminated client disconnecting/rejoining with a new identity, the remaining roster returning to `PlayerLeft` without awarding a win, an eliminated host stopping and hosting again in the same process, all clients joining again and starting a fresh round, then abrupt termination of the fixture-owned host while a remote survivor is viewing CCTV. The three remaining clients detect the lost host and return to the overview. Deliberate host termination is expected; those three clients exited **0** with PASS markers.

Each process starts with a different non-default volume (0.37–0.67). Checks cover restoration of that exact prior volume and camera settings, one active camera/listener, cleared voice/diagnostic state, removed player objects, retained scene objects, and restoration of all seven private renderers' original layer/shadow settings. This covers normal-client cleanup on the local transport, not Internet reliability or physical audible output.

The first lifecycle attempt passed the 33 setup/lifecycle barriers, then its final finish check rejected its own newly reset half-second settling delay. This was a **test fixture timing error**; the logs already showed restored audio after host loss. The finish step now waits for the same offline predicate before reporting completion. The full fixture was rebuilt and rerun successfully. No gameplay fix was needed.

The final Windows room build and fresh Editor receipt check exited **0**. The room builder's existing rule/wiring checks passed, including 109 CCTV cases and seven private renderers. The receipt check passed all ten current/stale/malformed cases. The existing four-player capture/CCTV regression also passed with the new fixture inactive, including all three redaction comparisons. Final gameplay runs have **seven normal player exits 0 plus one expected fixture-host force termination**. Final selected logs have no C# or analyzer warnings/errors, shader errors, managed exceptions or fixture FAIL markers. Details, source equivalence and local build hashes are recorded in `Verification/CctvLifecycleEvidence.txt`.

Room protocol stays **CCTV-v16**: this change adds opt-in test code, not a gameplay/network contract. The tested room client and matching receipt are updated locally for the Editor launcher. No Mac build, original-arena rebuild or download ZIP was made. Manual Editor controls, CCTV framing/audible restoration, microphone hardware and electrical-defense usefulness remain deferred. Jumpscares and next floors remain later. The next gameplay candidate is a limited CCTV warning interaction; its cue, duration and shared cooldown still require a user decision.

## Shared CCTV warning lamps - 2026-10-24

The user approved a three-second yellow warning lamp in the selected camera's room, triggered with R or a button by an eliminated survivor, visible to everyone including the monster, with one shared 45-second team cooldown and round reset. There is no warning sound or automatic monster tracking. Earlier manual checks remain deferred.

Implemented `CctvWarningState`, `RoomCctvWarning` and `LanPlayerCctvWarning`. The existing owner player submits camera index, round stamp and life epoch through an owner-permitted RPC. The server checks sender identity, current generations, running round, survivor/eliminated state, privacy readiness and index before applying the shared server-time cooldown. The existing run owns one atomic destination/expiry/ready-time/count snapshot. Duplicate requests cannot queue, extend or reset it; a different eliminated teammate shares the same timer. New-round reset clears it.

Runtime presentation creates one non-colliding yellow bulb beside each room doorway, with a local point light and two flashes per second during the three-second window. All peers render from the shared snapshot. The lamps have no AudioSource, do not change normal voice/audio permissions, and remain outside the private puzzle layer. They are dark outside running rounds; session despawn destroys their objects and material. No package, saved scene, prefab or Inspector edit was needed. The CCTV panel now includes R/button activation and shared remaining time, with enough space allocated for those controls.

Both Windows development builds compiled under Unity **6000.6.6f1**, exit **0**. The build passed **23 warning timing/geometry/snapshot checks**, the existing 109 CCTV checks and other room rule/wiring checks. The shared player RPC addition changes original-arena compatibility too: current protocols are **WARNING-v17** for rooms and **LIGHT-v7** for the original arena. No Mac build or download ZIP was made.

The **44-step warning fixture passed on four actual Windows players**, all exiting **0**. Actual owner attacks and two-second held rescue create an eliminated host and an eliminated remote teammate while another survivor remains free. It covers lobby/living/prisoner/monster denial, remote-object guards, malformed/stale requests while ready, repeated requests, both eliminated players sharing real 45-second cooldown waits, all three destination lamps, normal CCTV/audio restrictions, connected new-round reset and stop/rehost cleanup. This is a local transport test, not a human group acceptance or an AI game mode. No microphone device was opened.

Three on/off feed image pairs were generated. The three lit views and Room 2's off frame were visually inspected: the selected bulb and yellow glow are visible, then dark after expiry. An attempted batch HUD screenshot path produced black images, so it was removed and actual button/key readability remains a manual Editor check. The first warning fixture attempt reached the third lamp but used exact double subtraction for its timestamp-gap assertion; the corrected test allows a 1e-7 tolerance without changing gameplay timers, and the full final run passed.

The final capture/CCTV regression passed 24 phases on four peers, including all three private-display redactions with zero hidden/reference mismatches. Escape and defense each passed 26 phases on four peers; the original arena's two-player movement/ownership/camera/host-disconnect regression passed too. All **18 final normal player processes exited 0**. The fresh Editor receipt check passed ten cases and exited 0. Final selected logs contain no compiler/analyzer warnings/errors, shader errors, managed exceptions or fixture FAIL markers. All **277 source/config/script files** matched the isolated validation copy; the local handoff verified 313 room-build files, 312 arena-build files and all 196 room-receipt inputs against this workspace. Details are in `Verification/CctvWarningEvidence.txt`.

See `CctvWarningTestGuide.md` for numbered Editor/local-client instructions. The current local client and matching receipt are updated after validation. Human warning readability/usefulness, earlier CCTV controls/audible restoration, microphone hardware and electrical-defense balance remain pending. Jumpscares and next floors remain deferred. Further gameplay work needs its own resolved small rule set; do not treat this signal as a completed escape finale or shifting-wall system.

## Reported acceptance and survivor station / first-person spectator revision - 2026-10-24

Bora reported that electrical defense works, the Launch 3 Local Clients Editor button works, the local microphone test works, CCTV works and the lamp works. Record these as general functional acceptance of those earlier supplied checks, without inventing a four-friend balance/camping report or separately enumerated lifecycle observations. The current revision is new and has its own pending manual check.

Bora moved CCTV access to a world station for survivors and explicitly removed eliminated-player use. They then requested that eliminated players can spectate survivors and the monster, choosing first-person views. Security-card permissions for remote door control or traps are later ideas. Created `DeferredFeatures.md` for those and the previously deferred flashlight redesign, flashlight-only monster, jumpscares, next floors/possible prisoner revival and other clearly labeled roadmap ideas. README, plan and specification point to that file and instruct future work to keep it updated.

Implemented one runtime console on Room 1's south wall. Healthy/injured survivors aim within 2.5 m and press E. The existing owner interaction route validates first-hit reach/sight and role/life on the host; one atomic operator/lease-epoch snapshot controls exclusive use. E/Esc/button releases it. Authoritative movement, puzzle and rescue requests stop while the physical body remains visible and vulnerable. Any successful hit releases use before applying existing injury/capture rules. Invalid state/range, round end, disconnect, new round and despawn clear occupancy. Warning requests now carry the station lease as well as round/life generations; the shared three-second/45-second warning behavior is retained across operators.

Station operators keep living voice/radio permissions and game audio at their physical body. Focused V/B input works while the GUI pointer is released. A local listener anchor stays at the physical eyes while the existing owner camera renders remote feeds; only one listener is active. Microphones still require explicit enabling and still stop on focus loss. Voice-panel room/area diagnostics remain hidden while viewing.

Eliminated owners receive first-person spectator targets rather than fixed CCTV views. Left/right or buttons select connected survivors (including imprisoned ones) and the monster, excluding eliminated players and self. Camera position uses the target's physical eyes and replicated yaw/pitch, independently of the station UI. A watched capsule is locally suppressed with `forceRenderingOff`, preserving its collider and authoritative life state; prior flags restore on switch/exit/despawn. Normal voice/game audio remain unavailable, puzzle displays stay hidden, and no station/warning controls are granted. Targets becoming invalid fall back to another valid character. Normal camera/mask/clips/volume/listener/renderer state restores on exit or new round.

No package, saved scene or prefab change was needed. Room protocol is **STATION-v18** for the station snapshot and player RPC revisions; original arena is **LIGHT-v8**. Both Windows clients are compiled; no Mac build, download ZIP, card inventory, door control, trap or AI behavior is added. Human station controls/PTT and spectator usability remain pending; use `CctvStationTestGuide.md`.

### Automated and rendered verification

The build passed **305 station/spectator policy, lease, pose and layer checks**, plus the existing **23 warning checks** and other room rule/wiring checks. The four-process station suite uses actual owner interactions/attacks and held rescue; it checks exclusive use, distance/obstruction, immobile body, physical listener, warning sharing, seen injury/capture release, survivor/monster/operator first-person targets, synthetic physical-location voice, stale same-life/round lease rejection and reset/rehost. No microphone device is opened.

The first station redaction attempt compared an obstructed clue close-up containing live actors and the new console, producing 82 low-intensity hidden/reference differences around incidental geometry. The controlled comparison now temporarily hides those incidental renderers and restores their exact enabled flags in `finally`; actual feed renders retain the full scene. All three private display comparisons then passed with **zero hidden/reference mismatches**. Three actual station feeds, nine private-display comparison frames and three spectator frames were generated. The spectator images and a real feed were visually inspected: first-person views are not obstructed by the watched capsule, and watching an operator shows the physical console viewpoint.

The station suite was additionally refined so its sight-blocking case places an authoritative occluder **within** the interaction reach, rather than relying on an out-of-room request. Both clients and the full station suite are checked again after this test-only change; gameplay code is unchanged from the capture/spectator, lifecycle, escape, defense and movement regression revision. Filtered results and local build/source hashes are recorded in `Verification/CctvStationEvidence.txt`.

Final results: both Windows builds and the fresh Editor's ten-case receipt check exited **0**; the **55-step station suite passed on all four peers**. The 34-step spectator lifecycle suite passed client/host elimination, disconnect/rejoin, stop/rehost and abrupt host loss. Capture/spectator passed 24 phases per peer, escape and defense each passed 26 phases per peer, and the original arena movement check passed both peers. There were **21 normal player exits 0 plus one intentional fixture-host termination**. Final selected logs contain no compiler/analyzer warnings/errors, shader errors, managed exceptions or fixture FAIL markers.

All **288 source/config/script files** matched the isolated copy. The handoff copied and hash-verified 313 room-build files and 312 arena-build files; all 206 room receipt inputs match this workspace. The current local clients are ready for the Editor launcher. Fifteen station/redaction/spectator images are retained in ignored `TestResults/CctvStation`. New manual checks are limited to the station E/Esc/PTT experience and first-person spectator usability; the earlier accepted tests are not reset to pending.

## Spectator smoothness and console relocation - 2026-10-25

Bora reports that the station/first-person spectator functionality works, but observes lag or low FPS when spectating and requests behavior like SCP:Secret Laboratory. They also report the CCTV console obstructing the symbols. General functionality is accepted; the new smoothing feel and layout readability remain a new human check, rather than repeating the already accepted mic/launcher/defense/lamp tests.

The host spectator was following raw 50 Hz player transforms, unlike the owning host camera. Replicated pitch and host yaw also stepped between updates. Target collection allocated and sorted every render frame. The fix records fixed-step presentation positions for every authoritative player, interpolates the host spectator position, smooths host yaw and spectator pitch at render rate, and retains existing NGO position/yaw interpolation on clients. Target/life changes, teleports and long frame gaps reset presentation. The camera never writes back to authoritative movement, aim, attacks or voice routing. Cached targets/labels replace per-frame collection allocations.

Added left/right mouse cycling outside UI panels and a selectable current-player list, retaining arrows/buttons. F9 in Editor/development players compares spectator smoothing off/on. This follows SCP:SL's documented first-person/mouse/list interaction; no claim is made about its internal smoothing implementation. Existing eliminated-player audio/voice restrictions, clue redaction, target-mesh restoration and lack of station/warning controls remain in force. See decision 026.

Moved the runtime CCTV console from directly in front of the south-wall Room 1 symbols to the west wall, facing into Room 1. No saved scene regeneration, Inspector change or package change is needed. The new normal-camera render visibly shows the full symbol sequence and reading instructions; fixture reading rays for all three displays are clear of the station. The station operator render also confirms the monitor label faces the player.

### Compilation and validation

Both Windows scenes compiled with room **SPECTATE-v19** and original arena **LIGHT-v8**. The room build passed **248 spectator presentation checks**, **305 station/spectator policy checks**, **23 warning checks** and the existing gameplay/voice/wiring checks. A fresh Editor passed all **10 matching-build receipt checks**.

Before/after measurements used four actual rendered local players, with eliminated host/client spectators watching survivor/monster translation, yaw and pitch. The original host repeated camera positions on roughly 65% of walking frames; pitch repeated on roughly 85-88% of turning frames on both spectators. A common saved-CSV metric reports **0% repeated samples in all twelve final camera phases**. The final run stayed **143.61-143.97 FPS** with worst measured frame **10.81 ms**, and the steady spectator camera update measured **0 allocated bytes per frame**. These show smoother presentation under this fixture, not a guaranteed rendering-speed increase or removal of network/OS/GPU stalls. An isolated baseline hitch and a roughly 525 ms shared hitch in an intermediate fixed run are retained as limitations in the evidence. The initial small-angle metric was corrected from rounded Quaternion.Angle to a stable atan2 measurement; baseline and final angular repetition were also recomputed consistently from their saved pose rows.

The relocated station passed **56 acknowledged steps on four peers**, including ordinary owner requests, distance/sight, exclusive use, physical-location synthetic voice, warning sharing, seen injury/capture release, spectator selection, stale lease rejection and reset/rehost. Capture/CCTV passed 24 phases on each of four peers. The 34-step lifecycle fixture passed client leave/rejoin, eliminated-host stop/rehost and abrupt host loss. Original-arena movement/ownership and six-phase flashlight regressions passed. Final selected suites produced **19 normal player exits 0** plus the deliberate fixture-host termination; the four baseline player exits are separate. No microphone device was opened.

All **297 source/config/script files** matched the isolated validation copy. Both tested Windows builds were copied back and hash verified, and all current room receipt inputs match this workspace for the Editor launcher. Sixteen station/private-display/spectator images and the baseline/final camera CSV files are retained under ignored `TestResults`. No Mac build or ZIP was produced.

See `SpectatorViewTestGuide.md` for numbered Editor steps and `Verification/SpectatorViewEvidence.txt` for actual metrics, source/build hashes and filtered results. New subjective smoothness, mouse/list usability, relocated-console readability, exact live station PTT and full four-human performance/balance remain separate checks. Security cards/doors/traps, jumpscares and next-floor revival stay in `DeferredFeatures.md`. The next gameplay item is a small shifting-wall prototype; resolve its trigger, occupancy and route rules before implementation.

## First controlled shifting wall - 2026-10-25

Bora approved one wall near the Room 1–2 doorway, a host-only button switching two layouts, at least 1.5 m passage in both, postponing changes while a player occupies the moving area, and reset each round. Automatic triggers remain later. Implemented only that prototype slice; the enhanced escape finale, more configurations and visual sliding are separate work.

The orange panel fills one half of the existing three-metre aperture below the lintel. A leaves the north/ROOM-sign half open; B leaves the south/symbol-board half open. The host's Shift wall button is in the connection panel and works in ordinary neutral Host for solo Editor checks, or during a running PvP round. It is a temporary host test control independent of their character's role/life. Other clients see current state and cannot request changes.

A server-write atomic layout/pending/epoch snapshot synchronizes the geometry. Pending changes preserve the current passage and wait until every non-eliminated authoritative body clears the full swept volume, including a 0.1 m margin. The fixed-step server checks actual body bounds immediately before changing the solid panel. It switches instantly once clear; no pushing or timed crush is used. Duplicate pending requests are rejected. Round end/disconnect cancels the queue without moving; applied state stays available to lobby rejoin. Explicit start first teleports players to their existing safe spawns, then resets A. Neutral restart and rehost also reset A. Existing puzzle, life, voice-area boundaries and station permissions are unchanged.

### Actual verification and handoff

The Windows room build compiled as **WALL-v20**. **57 Editor checks** passed for queue/apply/reset, invalid state, atomic serialization, both complete swept endpoints/middle, body overlap and full-capsule passage against the existing partition/lintel. **248 spectator checks**, **305 station checks**, **23 warning checks** and the existing gameplay/voice checks also passed during the build. A fresh isolated Editor passed **10 receipt checks** afterward.

The new four-process wall fixture passed **34 acknowledged steps on every peer**: actual owner-driven movement through A/B, collision with both solid halves, client/lobby denial, occupied survivor and host queues, duplicate rejection, clear-area application, round cancellation/reset, disconnect cancellation, current B snapshot on lobby rejoin and clean rehost. The two-process neutral Rooms suite passed ten phases while actually requesting a wall change in ordinary Host and walking through the current gap; room/proximity/radio/rejoin behavior remains correct. The twelve-phase neutral Run test and 26-phase four-player escape regression passed. The 56-step station/capture/spectator/physical-location synthetic-voice regression passed on four peers, including clue visibility, hit release and reset. All **16 selected player processes exited normally with code 0**. No live microphone was opened.

The rendered normal room view was inspected: the orange B panel occupies half the first doorway and the other half is visibly open; a test peer appears in the foreground. This scene render does not verify the host button's UI placement/usability or four-human balance. Actual manual feel/readability remains pending.

All **306 source/config/script files** match the isolated validation copy. The tested local room client was copied back: **313 files hash verified**, with all **218 receipt inputs** matching this workspace. The Editor launcher can use these clients. Original arena LIGHT-v8 was unchanged and not rebuilt or retested for this room-only slice. No Mac build, ZIP, AI, automatic wall trigger, additional layout or enhanced finale was produced.

See `ShiftingWallTestGuide.md` for numbered solo Editor and optional local multiplayer steps, decision 027 for the approved boundary/references, and `Verification/ShiftingWallEvidence.txt` for filtered results and hashes. Keep earlier spectator feel and exact live station PTT checks pending. The next gameplay item is defining a small enhanced-escape slice; its alarms/timer/speed/elevator rules are still unresolved and must be selected before implementation.

## User acceptance of current tests - 2026-10-25

After commit 5c72e0b, Bora reports: "tested everything, also walls and spectator smoothness everything is pretty good" and authorizes proceeding. Record general functional acceptance of the supplied current checks, explicitly including the controlled wall and spectator smoothness. Update the current checklist, plan, README and repeat-test guides accordingly; keep original build/test evidence snapshots historical.

This report resolves the pending wall and spectator feel checks. It does not provide new numerical FPS/latency data, new physical microphone/platform measurements, or a four-human camping/balance result. Earlier accepted mic setup, launcher, electrical defense and warning lamps remain accepted and need no repeated reminder. Broad supplied-test acceptance is distinct from separately enumerating every hardware or edge-case observation.

The next roadmap item is enhanced escape. Asked for the provisional timer/speed/deadline rules, offering a visual-warning-only alternative. No new gameplay behavior is implemented while that required choice is pending. This update changes documentation only; no new Unity compilation, build or runtime test is required or claimed.

## Timed visual escape with shared defeat - 2026-10-25

Bora accepted the first sixty-second visual escape proposal with two explicit corrections: timeout must defeat everyone, and there must be no monster speed boost. Implemented that corrected slice. Correct code in a running PvP round starts one server-owned start/deadline/epoch snapshot. Wrong or repeated code cannot start/extend it; neutral Host remains untimed. All peers show the countdown in the connection panel and two non-colliding red exit beacons flash once per second. No siren audio, elevator or next-floor behavior is added.

Existing all-currently-free-survivor landing victory remains, excluding imprisoned/eliminated teammates. The complete original ready roster must still be present. At or before the server deadline, normal survivor/no-free outcomes apply. Strictly after it, EveryoneDefeated takes priority, including over late arrival; the lobby shows EVERYONE DEFEATED rather than awarding a monster win. Disconnect still interrupts without a winner. Outside a running round the countdown and beacons stop; next start resets the clock with the existing world/life/door/wall/defense reset. Rejoin receives the retained inactive deadline; rehost creates clean state. Base movement source is unchanged, and existing electrical slowing still applies.

### Actual compilation, test results and handoff

The Windows room build compiled as **FINALE-v21** and passed **87 new finale checks**, plus the existing 154 escape, 57 wall, 248 spectator, 305 station, 23 warning and other rule/wiring checks. New tests cover exact equality and just-late arrival, all-free team counts, shared defeat priority, bounded display time, flashing, serialization and fresh reset. These are deterministic rule checks; no claim is made of hitting an exact server frame manually. A fresh isolated Editor passed all **10 matching-build receipt checks**.

The four-process finale fixture passed **35 acknowledged steps per peer** with actual owner code requests. It waited the real production sixty seconds: the final host observed start 11.3222, deadline 71.3222 and expiry result at 71.3682, approximately **60.046 seconds** after starting. All four peers received shared defeat. Wrong and already-solved owner replies, unchanged deadline, on-time victory in a new round, fresh reset, disconnect interruption, exact retained deadline on lobby rejoin and shutdown/rehost cleanup passed. The final before/after monster input windows both moved **3.20 m**, with base WalkSpeed still 4; no speed boost was introduced. On/off renders visibly show red glowing/dark beacons beside the open gate without blocking the landing. HUD usability remains a new manual check.

The first full-minute fixture also passed. Its ordinary render/physics-quantized movement windows measured 2.96 and 3.20 m. The diagnostic comparison allowance was widened from 0.25 to 0.4 m while preserving the absolute no-boost movement bound, and exact retained-deadline checks were added. The room build and full-minute fixture were rerun on that final test revision. The other regressions ran on the identical gameplay revision before this inactive test-only refinement; no production behavior changed afterward.

The original 26-phase escape, 26-phase defense, twelve-phase neutral completion/restart, 34-step wall and 56-step station/capture/spectator/physical-location synthetic-voice regressions passed. The defense fixture now solves at phase 15 instead of 0 so its long real cooldown/repair sequence remains within the new escape deadline; preservation is checked unsolved beforehand and solved afterward. The production timer is never shortened or disabled for tests. The selected final runs total **22 normal player exits 0**, plus four earlier successful full-minute fixture exits. No live microphone was opened.

All **315 source/config/script files** match the isolated validation copy. The tested room build was copied back and **313 files hash verified**; all **224 receipt inputs** match this workspace for the Editor launcher. The original LIGHT-v8 arena is unchanged and was not rebuilt. No Mac build or ZIP was produced.

Earlier wall/spectator/supplied-test acceptance remains recorded. Only the new timer/warning/result experience and full-group balance remain separate checks. See `EscapeFinaleTestGuide.md`, decision 028 and `Verification/EscapeFinaleEvidence.txt`. Further presentation, siren audio, elevator/floors, cards/doors/traps, jumpscares and automatic wall triggers remain in `DeferredFeatures.md`. The next small step is the new Editor/local-client escape walkthrough, followed by a four-friend full-round playtest before further balance decisions.

## Optional development network conditions - 2026-10-25

Bora authorized the next step without reporting the new timed-escape manual check. Keep it pending. Most remaining gameplay additions are explicitly later, so this slice advances the existing technical latency/validation roadmap on one PC. It adds an optional development preset of **100 ms outbound delay, +/-20 ms jitter and 1% configured outbound loss** on host and clients. Normal launch remains off. No game rule, role count, movement rate, voice permission, package version or wire layout changes; room FINALE-v21 and arena LIGHT-v8 remain compatible.

Installed NGO 2.13.3 marks the former SetDebugSimulatorParameters method obsolete/inactive. The implementation instead uses its supported custom driver constructor, retains default transport settings/pipelines and adds native UTP 2.6 simulation parameters. It asserts those values before creating each UDP driver. An opt-in diagnostic reports the native transport RTT estimator; individual dropped-packet counts and deterministic random replay are not claimed. Source movement, capture, finale and result rules match revision 047a403.

The Editor's Local PvP menu gains a checked simulation toggle before hosting. Launch 3 Local Clients inherits the flag. A NET SIM label marks the active preset in the FPS panel. Toggling is blocked while listening/shutting down and leaving Play mode clears the armed choice. This menu/domain-reload interaction is compiled but remains an optional manual UI check; the automated runs activate the same driver through command-line flags. Release behavior is guarded off in source; no release or Mac player was built.

### Actual failures, corrections and verification

The first simulated movement run passed both movement and ownership guards, then its client reached the old 50-second diagnostic limit while waiting for host loss. The existing transport disconnect timeout is 30 seconds, and a simulated sender can discard a queued disconnect notice on shutdown. The test now allows the configured disconnect timeout plus margin after its gameplay checks, with a longer simulated process wait. Production disconnect settings were not changed. A new Editor FindObjectsByType sort-overload warning was corrected and both Windows builds recompiled cleanly.

A subsequent lifecycle run reached step 28 before a transient Windows command-file replacement failure stopped the coordinator. The writer now atomically replaces the command file and retries brief sharing violations every 20 ms for up to five seconds. The first replacement attempt exposed PowerShell's null backup-path conversion; NullString corrected it. An independent file check passed replacement, catching an actual reader lock, and retry after the reader closed. Stopped harness attempts are not counted as passing gameplay runs.

Final simulated two-player movement/ownership passed. The four-peer **34-step life/lifecycle fixture** passed real attacks, two-second held rescue, protection, elimination, client rejoin, eliminated-host stop/rehost and abrupt host loss. Client transport RTT reports averaged **243.8–288.7 ms** in that run, with driver counters proving the preset was recreated across reconnect/rehost. The four-peer **35-step finale fixture** passed wrong/repeated code replies, the real sixty-second everyone-defeat timeout, unchanged monster speed, on-time victory, reset, exact retained deadline, disconnect and rehost. Client reported RTT means were **248.3–269.1 ms** in that run. These are samples of the transport estimator, not independent per-packet latency measurements or a guaranteed internet profile.

The full **35-step finale and two-player movement tests also passed with simulation off**, with no simulated-driver construction marker. Final selected runs total **15 normal player exits 0 plus the intentional fixture-host termination**. No microphone device was opened. Both Windows scenes compiled with their existing rule/wiring checks; a fresh isolated Editor passed **10 build-receipt checks**.

All **322 source/config/script files** match the validation copy. Handoff copied and hash-verified **313 room** and **312 original-arena** build files; all **228 room receipt inputs** match this workspace. These matching local clients are ready for the Editor launcher. See `NetworkConditionsTestGuide.md`, decision 029 and `Verification/NetworkConditionsEvidence.txt`. The new simulation-menu UI experience and earlier timed-escape UI acceptance remain pending; existing accepted checks are preserved. This test does not verify physical WAN/Steam behavior, internet fairness, audible voice quality or four-human camping/balance.

## Local mouse settings - 2026-10-25

Bora authorized the next step after the network-simulation explanation, without reporting the pending finale/menu checks. Advance the existing settings roadmap with a small local-control slice: a 0.25x–3.00x mouse sensitivity multiplier (default 1.00x) and optional vertical inversion (default off). An expandable Mouse controls section sits at the top of the existing right-hand panel, before its voice controls and restricted spectator text. No scene/Inspector setup is required. It is available before connection and while connected.

The slider/toggle are a draft until Apply. Closing the section discards the draft; Reset immediately saves mouse defaults. Two namespaced PlayerPrefs values persist locally, with bounded finite sensitivity and cached reads. Play startup reloads preferences even without domain reload. Windows Editor and standalone stores differ; each running process keeps its own loaded/applied setting, while a later standalone launch on this PC uses the most recently saved standalone defaults. No preference RPC or microphone activation is added. The existing prefab sensitivity remains the 1x baseline. Only owning-player physical mouse delta is scaled; FOV, attack cone, pitch clamp, movement/collision, server validation and gameplay outcomes are unchanged. Protocols remain FINALE-v21/LIGHT-v8.

### Actual verification and limits

Both Windows scenes compiled cleanly with the existing rule/wiring checks. In an actual isolated standalone window, native UI automation expanded the panel, dragged sensitivity to 1.97x, selected inversion, observed Unsaved, applied and observed Saved. After closing/reopening the whole application, both values persisted. Reset restored 1.00x/inversion off; those defaults were left in place. Ordinary Host rendered the section above the existing scrollable controls. A normal-look pointer gesture moved the camera. In-session automated Escape/captured-pointer interactions did not establish a reliable inversion/direction comparison; do not count those actions as physical-input or released-pointer acceptance. Editor Play restart/domain-reload behavior, preferred sensitivity/DPI and in-game control feel remain a short manual check. No live microphone was enabled.

The initial wrapper wrongly treated stale PowerShell LASTEXITCODE as failure after an actually successful room build. A separate initial host-view regression exited 2: the historical centre-line route now meets wall A before its smoothing-on movement window. Move only the diagnostic start z to 0.75, through the existing north passage, retaining the timing/assertions; no production collision/smoothing behavior changed. Rebuild both scenes and rerun on this final source. Stopped/failed attempts are not counted as passing runs.

The final single-host camera test passed at 144 sampled FPS in both windows: **216 samples each**, **141 between-step camera movements with smoothing on versus 0 with smoothing off**. Bounds, stop, immediate look-equivalent input, teleport and rehost checks passed. This is a diagnostic, not a performance benchmark or physical mouse test. The final two-process movement/ownership test passed host/client movement, idle-peer independence, rejected direct transform changes and host disconnect. These **three selected runtime processes exited 0**. A fresh isolated Editor passed **10 build-receipt checks**.

All **324 source/config/script files** match the isolated validation copy. Both tested Windows builds were copied back: **313 room files**, **312 original-arena files**, all hash verified; **230 room receipt inputs** match the workspace. Matching clients are ready for the usual Editor launcher. No Mac build, ZIP, new package or further deferred gameplay feature was added. See `MouseControlsGuide.md`, decision 030 and `Verification/MouseControlsEvidence.txt`. Earlier manual checks remain pending as recorded. The next small check is a solo Editor comparison of the preferred sensitivity/inversion and saving; a four-friend full-round/balance playtest remains the larger acceptance task.
