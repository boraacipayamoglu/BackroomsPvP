# CLAUDE.md — BackroomsPvP

Guidance for Claude Code sessions in this repository. The project was developed with OpenAI Codex until 2026-12-10 and moved to Claude Code on 2026-12-14. The project owner is **Bora**. The docs refer to Bora by name.

## What this is

BackroomsPvP is a four-player LAN horror prototype in Unity. One human player is the monster and three survivors use push-to-talk proximity voice and same-sector radio to share clues, rescue captured teammates, and solve a code puzzle to escape. The lobby offers a one-floor match or a two-floor journey: the industrial labyrinth (Floor 1), an elevator ride with a Ready vote, then the ventilation maze (Floor 2). There are no AI monsters or PvE. That is out of scope.

- **Unity 6000.6.6f1** (`d20c9ac777da`), URP 17.6.0, Input System 1.20.0, Netcode for GameObjects 2.13.3. `manifest.json` requests Unity Transport 2.6.0, but the lockfile resolves the built-in **6.6.0**. Older prose that says "2.6.0 installed" is wrong. Don't change package versions unless Bora asks.
- Remote: `origin` = `github.com/boraacipayamoglu/BackroomsPvP`, branch `main`. Tag `layout-facility-rooms-2026-10-30` keeps the previous room-facility layout. `wip/capture-anchors-checkpoint` has already been merged.
- Platform: Windows is the daily target. Bora also tests on an Apple Silicon Mac for about a week from 2026-12-15 (decision 096). Performance target: 1440p / 120 FPS on Bora's PC, with host and client measured separately. It has not been measured yet.

## Working agreement with Bora

- **Keep going through steps that can be verified automatically.** If a hands-on check is needed, record it as *pending* and continue with independent work. A pending manual check does not block work, and permission to continue does **not** mark it as passed.
- **Ask before deciding consequential gameplay or design questions** that are still open, and when the next step depends on the result of a hands-on check. Don't invent rules, and don't import unspecified SCP mechanics.
- **An idea in the docs is not permission to build it.** When Bora defers a request, add it to section 5 (Ideas, not chosen) of `Docs/GamePlan.md`.
- Report evidence at separate levels: **written / compiled / automatically verified / user-accepted**. In the Checklist, "Done" means that Bora accepted it hands-on. "Implemented and automatically verified" means it did not get a human check.
- Work in small runnable slices that preserve behavior. Don't do a wholesale rewrite or add abstractions for deferred features (see `Docs/FoundationPlan.md`).
- Under Codex, Bora committed and pushed verified checkpoints. In Claude Code, **commit or push only when Bora asks**, and never discard uncommitted work without asking.
- Save new implementation plans in `Docs/` and link them from `Docs/Plan.md`.
- **Test on one PC where that is enough:** the Editor, one Windows client, or several local processes. Use two physical computers only for network or platform checks (Bora, 2026-10-20).
- **Keep the folder clean** (decision 094). Don't keep superseded documents, wrapper scripts or old output next to the current ones. Git history is the archive. Remove or replace a file when its content is replaced.

## Working on Mac

The project is used on two computers, and this file is shared by both. Check the platform at the start of a session: macOS is Bora's MacBook (Apple Silicon), and Windows is the desktop PC.

- **Start:** run `git pull` before any work. **End:** push, so that the other computer has the work. Claude still asks Bora before each commit and push.
- **Four-player PvP tests work on both computers** (decision 096). On the Mac, **BackroomsPvP > Build Mac Room Test** writes `Builds/RoomsMac/BackroomsPvP.app` and its receipt, and **Launch 3 Local Clients** opens that client. Build it on the Mac, not on Windows: builds are Git-ignored, and an app copied from Windows can be blocked by macOS.
- **Checks on the Mac** (close Unity first, run from the project folder, one at a time). The first builds the client with all the room checks. The second starts four hidden clients and expects `[BPVP-LOCAL-CLIENT-CHECKS] PASS` and 4x SMOKE PASS. The third runs the four-player chase test and expects `[BPVP-CHASE-FIXTURE] PASS commands=28`.

  ```bash
  UNITY=/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity
  mkdir -p TestResults
  "$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget OSXUniversal -executeMethod BackroomsPvP.Editor.RoomPrototypeBuilder.BuildMac -logFile TestResults/build-mac-Rooms.log
  "$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.LocalPvpClientChecks.RunSmoke -logFile TestResults/editor-clients.log
  "$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod BackroomsPvP.Editor.ChaseFixture.Run -logFile TestResults/chase-fixture.log
  ```
- Every `Scripts/*.ps1` check is still for Windows. When work on the Mac needs one of them, record the check as *pending on Windows* and continue with independent work.
- The paths and tools in "Build and test" describe the Windows desktop. On the Mac, Unity is at `/Applications/Unity/Hub/Editor/6000.6.6f1/Unity.app/Contents/MacOS/Unity`.
- **Import noise:** the Editor empties `m_RuntimeSettings` in `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset` when it saves that file. Unity fills the list again during a player build. Don't commit this change on its own. The build receipt ignores this list, so it does not make the clients stale.
- **Material colors:** URP copies `_BaseColor` to a hidden `_Color`, and the last digit can differ between Windows and the Mac. Unity then saves the material again and the clients become stale. `InteractionPanel.mat` and `InteractionIndicator.mat` had this with a channel of 0.08, so they use 0.09. `LocalPvpClientChecks` names any material with this problem.

## Repository layout

```
Assets/BackroomsPvP/
  Runtime/    ~150 scripts, Assembly-CSharp (no asmdef). Gameplay, networking, voice, probes.
  Editor/     ~90 scripts, Assembly-CSharp-Editor. Scene builders (*Assets.cs), checks (*Checks.cs),
              build pipeline, local-client launcher.
  Rules/      BackroomsPvP.Rules.asmdef. Engine-free policy types (noEngineReferences: true):
              InputSequenceGate, VoiceRevisionPolicy, JourneyRoster, LanParticipantRegistry,
              LanJoinPayload, FloorCommunicationDefinition, FloorContentIdentity, FloorPuzzleProgress, …
  Prefabs/    LanPlayer, CctvHousing, DefensePresentation, ShiftingWallPresentation
  Scenes/     RoomGreybox.unity (the game, both floors, ~117k YAML lines), LanConnectionTest.unity (original diagnostic arena)
  Materials/IndustrialLabyrinth/  textures, materials, SurfaceMeshes.asset (generated tiled meshes)
Assets/Settings/, Assets/InputSystem_Actions.inputactions, Assets/DefaultNetworkPrefabs.asset
              Unity project assets. The Graphics, Quality and Input settings and both scenes reference them. Keep them.
Scripts/      18 PowerShell runners: Build-Windows.ps1, Test-CctvLifecycle.ps1 (every four-process fixture),
              Test-EditorClients.ps1, Test-Prototype.ps1 and single-purpose checks
Docs/         GamePlan.md, Decisions.md, Checklist.md, the plans, 14 feature guides, Verification/ evidence
Builds/, TestResults/, Library/, Logs/   Git-ignored outputs
```

`*.csproj` and `*.slnx` are generated by Unity and Git-ignored. Don't edit them. Don't add files under `Assets/` without their `.meta`.

## Architecture

**Network model.** NGO with a player-hosted, server-authoritative model and four participants (`LanSession.PlayerLimit`). Clients send requests and the host validates and owns movement, life/damage, interactions, puzzle state and outcomes. Movement uses a CharacterController that only the server simulates (50 Hz physics, NGO tick 30, input up to 30 Hz). There is no client prediction. Camera smoothing is presentation only.

- `LanSession` (partial MonoBehaviour on the NetworkManager) handles connection approval and the session. `LanJoinPayload` carries the protocol string plus a persisted LAN profile GUID. Approval rejects version mismatches, full sessions (4), invalid authored data, and mid-round joins other than an original survivor who is rejoining as a spectator.
- **Protocol stamp:** `LanSession.RoomProtocol = "BackroomsPvP-LAN-FOOTSTEPS-v71"` (room scene) and `ArenaProtocol = "BackroomsPvP-LAN-LIGHT-v14"` (arena). Each checkpoint bumps it as `<NAME>-v<N+1>`, and the docs refer to builds by that name. Bump it whenever the scene, wire format or gameplay changes in a way that old clients can't play. Then update the guides that name the version.
- `LanPlayer` is one `NetworkBehaviour` split into feature partials named `LanPlayer<Feature>.cs` (Attack, Cctv, CctvStation, CctvWarning, CodeInput, Defense, Elevator, FieldMap, Flashlight, Interaction, Life, Rescue, Run, Spectator, …).
- `RoomTestRun` is the round/journey coordinator. It is one `NetworkBehaviour` split into partials named `Room<Feature>.cs` (PvpLobby, RoundLifecycle, JourneyProgression, JourneyRoster, FloorProgression, FloorMap, SecurityAccess, CctvStation, Defense, EscapeFinale, ShiftingWall, NavigationTrials, …). `RoomTestRun.Active` is the live instance.
- RPC pattern: `[Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]`, then re-check `rpcParams.Receive.SenderClientId == OwnerClientId`, then `AcceptPlayerInput(stamp, epoch)`. Continuous input is sequenced (`InputSequenceGate`), so reordered or duplicate packets can't overwrite newer input. Replicated state uses `NetworkVariable`s that only the server writes.
- **Voice** is custom PTT audio that the host routes (`LanVoice*`, `VoiceWire`, `VoiceRoutingPolicy`, `VoiceCommunicationPolicy`, `VoiceContext`). The server filters recipients; never broadcast and then mute on playback. Round voice covers proximity within an acoustic area (8-unit range) and same-sector radio (Floor 1: sectors A–C, Floor 2: A–D). Session, scope, run and floor-topology identity fence the audio in both directions. Lobby, intermission and results use shared "party" voice for everyone. The monster hears nearby survivors but can't transmit. Eliminated players get no round voice.
- **Journey:** `JourneyRoster` keeps the original participants and roles separate from connection state and life state. The same monster stays for the whole journey. On Floor 2, survivors who were free or imprisoned arrive healthy with zero captures. Survivors who leave lose free participation and may return only as spectators. If the monster leaves, the journey ends with no winner.
- **Authored content and bindings:** the scene holds explicit authored data: spawn and PvP entry sets, capture anchors, exit landing volume, ten CCTV pose/warning anchors, voice bound volumes per floor, the communication asset, the floor content identity asset, puzzle slots, the shifting-wall doorway anchor and the defense zone. Missing or invalid data **blocks host, admission and reset before any state changes**. Keep that fail-closed behavior.
- **Probes:** `*Probe.cs` MonoBehaviours are added only under `#if UNITY_EDITOR || DEBUG` (see `LanSession.Awake`) and are activated by command-line flags. Most four-process fixtures are partials of `CctvLifecycleProbe` (`JourneyProgressionProbe.cs`, `FieldMapProbe.cs`, …). They run a command list from `Scripts/Test-CctvLifecycle.ps1` and coordinate through file barriers in a per-run `TestResults/<Kind>/<guid>/` folder. Probes log `[BPVP-<AREA>] PASS|FAIL`. Release builds exclude diagnostics; `BuildFlavorChecks` verifies this.
- Useful player flags: `-lanHost`, `-lanJoin <ip>`, `-lanPort <n>`, `-pvpLobby`, `-lanSim` (100 ms delay, ±20 ms jitter, 1% loss), `-lanTrace` (connection-stage trace).

**The scene is generated and maintained by Editor code.** The `Editor/*Assets.cs` classes (`LabyrinthLevelAssets`, `VentilationFloorAssets`, `LabyrinthFitAssets`, `IndustrialLabyrinthAssets`, `SecurityMapAssets`, `HandheldMapAssets`, `CctvCameraAssets`, …) have `Ensure()`/`Apply()` methods that build or adjust objects in `RoomGreybox.unity` and save it, and `CheckWiring()` methods that validate it. Prefer changing level content through these builders, or update them along with any manual scene edit, so the checks still agree with the scene.

- **Floor 1 walls are an explicit list** in `LabyrinthWallFixAssets` (237 straight 0.42 m walls; decision 092). Change Floor 1 walls by editing that list and re-running `BackroomsPvP.Editor.LabyrinthWallFixAssets.Apply` in batch mode. It replaces the colliders, re-seats mounted items, re-bakes both joined meshes, regenerates walks, the Security map and both handheld maps, then runs the level checks. `LabyrinthWallViews.Capture` renders matching before/after views (needs graphics, so don't pass `-nographics`).
- Visible labyrinth walls are **baked "Joined wall surfaces" meshes** (`LabyrinthWallSurfaces.Bake`). The individual wall objects keep their BoxColliders, which provide the collision, but their MeshRenderers are **disabled**. If you move walls, re-bake the joined surfaces and check that they still match the colliders. Then regenerate the derived map art and re-run the level checks: `SecurityMapAssets` for the Security wall map, and `BackroomsPvP.Editor.HandheldMapAssets.Apply` (**BackroomsPvP > Level > Redraw Handheld Maps**) for the handheld paper maps.
- `IndustrialLabyrinthAssets.CheckWiring` checks only that a surface mesh comes from `SurfaceMeshes.asset`, not that its tiling matches the surface's size.
- **The handheld paper maps are generated** (decision 095). `HandheldMapAssets` draws one `FloorMapSheet` per floor from the fixed wall colliders: `Settings/FloorOneMapSheet.asset` and `FloorTwoMapSheet.asset`, with the pictures `Materials/FloorOneMap.png` and `FloorTwoMap.png`. `LanPlayerFieldMap` shows the sheet and places the dot with `FloorMapSheet.OnPaper`, the same frame that the walls are drawn in. Don't edit the pictures or the sheets by hand. `HandheldMapAssets.CheckWiring` is a room-build check. It fails when a sheet no longer matches the walls, the sector regions or the shifting-wall anchor. A round does not start when a sheet is missing or invalid.
- Floor 2 is a second layout authored **inside the same scene**. The host switches layout, devices and voice bounds when Floor 2 starts.

## Build and test

There's no .NET SDK on this machine. **Compile and validate through Unity.** The Unity executable is at `C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe`. Pass `-UnityPath` to a script if Unity is installed elsewhere.

**Batch scripts need Unity closed** (or an isolated copy of the project). If Bora has the Editor open, ask before running them, or tell Bora which menu item to run.

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms        # room client -> Builds\Rooms\BackroomsPvP.exe (+ build receipt)
.\Scripts\Test-EditorClients.ps1                 # receipt checks + Editor launcher smoke (expects [BPVP-LOCAL-CLIENT-CHECKS] PASS and 4x SMOKE PASS)
.\Scripts\Test-CctvLifecycle.ps1 -JourneyProgression            # four-process fixtures; add -NetworkConditions for the sim preset
.\Scripts\Test-CctvLifecycle.ps1 -FieldMap | -JourneyCard | -SecurityAccess | -LevelLayout | -NavigationTrials | -Station | ...
.\Scripts\Test-Prototype.ps1 -Suite Run|Exit|Code|Interaction|Symbols   # two-process smoke on the room build (-Suite Rooms plays a tone)
.\Scripts\Build-Windows.ps1 -Scene Lan; .\Scripts\Test-Prototype.ps1 -Suite Flashlight|Movement  # original arena regressions after shared-code changes (-Suite Voice and -Suite All play a tone)
```

- **The room build is the main compile and validation gate.** `RoomPrototypeBuilder.BuildWindows` runs about 60 rule and wiring checks before `BuildPlayer`, and any failure aborts the build. The log is `TestResults/build-windows-Rooms.log`. Grep it for `[BPVP`, `error CS` and `Aborting batchmode`.
- **One script runs every four-process fixture.** `Test-CctvLifecycle.ps1` takes one switch per fixture: `-Station`, `-Wall`, `-AutomaticWall`, `-WallPresentation`, `-Finale`, `-InputOrdering`, `-RoundLifecycle`, `-ExitBinding`, `-SpawnBinding`, `-CaptureBinding`, `-ClueBinding`, `-DefenseBinding`, `-DefensePresentation`, `-CctvPoseBinding`, `-PvpPanel`, `-PvpEntry`, `-FloorContent`, `-FloorProgress`, `-ParticipantIdentity`, `-JourneyRoster`, `-SpectatorRejoin`, `-JourneyProgression`, `-SecurityAccess`, `-JourneyCard`, `-FieldMap`, `-NavigationTrials`, `-LevelLayout`, `-SpectatorPerformance`, `-RehostCycles <n>`, `-Chase` (the chase, also **BackroomsPvP > Local PvP > Run Chase Test** and `ChaseFixture.Run` on the Mac), and the voice fixtures `-VoiceBounds`, `-SameSectorRadio`, `-PartyVoice` and `-VoiceContinuity`. `-NetworkConditions` adds the simulated-network preset and `-SessionTrace` adds the connection trace. The one-line `Test-<Fixture>.ps1` wrappers were removed on 2026-12-14.
- Run test scripts **one at a time**, because they share ports and result files. Each four-process run writes `peer-0..3.log` under `TestResults/<Kind>/<guid>/`.
- **Build receipt:** `Builds/Rooms/BackroomsPvP.build.json` (schema 3) records the Unity version, room protocol, SHA-256 hashes of the saved project inputs (including the scene and `SurfaceMeshes.asset`) and both gameplay DLLs. **Any saved change to the scene or assets makes the local clients stale.** The launcher then refuses them and offers "Stop Play and build".
- In the Editor: **BackroomsPvP > Open Room Greybox**; **BackroomsPvP > Checks > Run … Checks** (about 50 rule checks); **BackroomsPvP > Local PvP > Launch 3 Local Clients / Stop Launched Clients / Simulate Network**. For a four-player test on one PC: build the room test, enter Play mode, click **Host PvP**, launch 3 local clients, and at 4/4 click **Start PvP test** or **Start two-floor journey**. **Navigation trials** in the host lobby repeats the Holding rescue and fan-junction chase setups.
- Record results as filtered evidence in `Docs/Verification/<Feature>Evidence.txt`, with a short step count and the evidence folder GUID. Commit evidence summaries, not raw logs or builds (`*.log` and `*.zip` are ignored).
- **Known issues that are not regressions. Don't claim they are fixed:** three Unity Search indexing exceptions during Editor Play-lifecycle runs ("Editor 4/108, known 3 Search errors"), and an intermittent simulated join/pre-approval stall that is still unresolved.
- **Test tones:** `Test-Prototype.ps1 -Suite Rooms`, `-Suite Voice` and `-Suite All` play an audible 400 Hz tone. Bora dislikes it. Run those suites only when voice code changed, and tell Bora first. `Test-EditorClients.ps1` and the non-voice fixtures are silent. Voice fixtures use synthetic packets. Physical microphone listening always needs a human check.
- Seven single-feature scripts (`Test-Attack.ps1`, `Test-Capture.ps1`, `Test-Cctv.ps1`, `Test-Defense.ps1`, `Test-Escape.ps1`, `Test-Lobby.ps1`, `Test-HostView.ps1`) each run one smoke test on the room build. They are silent and take one to two minutes each. All seven passed on WALL-FIX-v66 on 2026-12-14.

## Documentation map and conventions

- **Order of authority:** `Docs/GamePlan.md` (the game plan, approved by Bora on 2026-12-14: what the game is, the built rules and numbers, what Bora chose for later, ideas that are not chosen, and open decisions) > `Docs/Decisions.md` (numbered history; the latest is **106**, so the next is **107**). Bora's new explicit decisions take precedence: update `GamePlan.md` and add a numbered decision.
- **Status:** `Docs/Checklist.md` is the status table: current work, what Bora accepted hands-on, what is only automatically verified, the pending hands-on checks, and what is next.
- **Plans:** `Docs/Plan.md` points to the active plan (`Docs/WallFlashlightMapPlan.md`). `Docs/WallFixPlan.md` describes the Floor 1 wall list. `Docs/FoundationPlan.md` describes how the code should be organized. Later directions and ideas are in sections 4 and 5 of `Docs/GamePlan.md`.
- **Guides (16):** `FloorOneTestGuide.md` (walk alone through the new Floor 1), `LocalPvpTestGuide.md` (four players on one PC), `ChaseTestGuide.md` (speeds, sprint, lunge, footsteps), `JourneyTestGuide.md` (two floors, handheld map, playtest table), `SecurityAccessGuide.md`, `FlashlightTestGuide.md`, `SpectatorRejoinGuide.md`, `CodeTerminalTestGuide.md`, `PuzzleMappingTestGuide.md`, `AutomaticWallTestGuide.md`, `WallPresentationGuide.md`, `MouseControlsGuide.md`, `VoiceBoundsGuide.md`, `LobbyVoiceGuide.md`, `EscapeFinaleTestGuide.md`, `LabyrinthTrialGuide.md`. Also `MacTestGuide.md` and `PerformanceNotes.md`. A guide says how to test by hand and gives the automated command.
- **Evidence:** `Docs/Verification/<Feature>Evidence.txt` and pictures, indexed in `Docs/Verification/README.md`. Only records from the labyrinth layout onward (2026-10-31) and records that a guide cites are kept.
- **Removed on 2026-12-14 (decision 094):** the older overviews, rule documents, progress logs, guides for replaced layouts and their evidence. Don't recreate them. They are in the Git history at commit `54850b5`: `git show 54850b5:Docs/CurrentRules.md` prints one, and `git checkout 54850b5 -- <path>` restores one. Older entries in `Docs/Decisions.md` still name those files.
- **Style of recent docs (follow it):** short, plain sentences in the present tense. Write decisions as "Bora chose/selected …". Use bold **UI labels** and keys. End with link pairs like `[Guide](X.md) · [Verification](Verification/X.txt)`. The README rewrite uses **Problem / Decision / How to verify**. Keep pending human checks explicit.
- **Encoding:** every `.md` file is UTF-8 with LF line endings. `.gitattributes` sets LF for `*.md`, `*.cs`, `*.unity` and `*.asset`, and CRLF for `*.ps1`.

## Working with Unity YAML

- `RoomGreybox.unity` diffs are huge. Unity re-serialization reorders documents and adds trailing spaces after empty `m_Name:` lines. Don't review raw `git diff` line counts. Compare YAML documents by `&fileID` (Python is available at `python`) to find the real changes, such as transforms, references or enabled flags.
- Don't hand-edit scene YAML for structural changes. Use Editor builder code run in batch mode (`-executeMethod`), or ask Bora to run a menu item.
- Fixture targets must avoid the shifting wall's swept path. A past northbound fixture stalled at the runtime wall.

## Current state (2026-12-14)

- **New Floor 1 (decision 099, branch `floor-1-map`, 2026-12-18):** a test floor that one person walks through in the Editor: **BackroomsPvP > Level > Open New Floor 1 Test**. Editor code builds it in memory from `Docs/FloorOneMap.json` and never saves it as a scene. Since decision 100 the map is about 135 x 120 m with roads twice as long. Since decisions 101 to 106 it has higher halls, 20 iron-bar gates at important places with a heavy lift and keys, simple jump and crouch, and dark sight for the monster, all with first numbers at the top of `FloorDraftWalker.cs`. `FloorOneMap.cs` and its checks stay for the real floor; `FloorOneDraft*.cs` and `FloorDraftWalker.cs` are temporary. The game's Floor 1 is unchanged. Bora's walk is pending. See `Docs/FloorOneBuildPlan.md`.
- **The chase (2026-12-15, decision 097) is merged into `main` (2026-12-18).** It follows `Docs/ChaseBuildPlan.md`. Slice 1 is **CHASE-SPEED-v68**: a 4.8 m/s monster, 60% backwards speed and a 2-second monster stop after an injury, from `Settings/ChaseSettings.asset`. Slice 2 is **SPRINT-v69**: a **Shift** sprint for survivors with a host-side stamina bar. Slice 3 is **LUNGE-v70**: the monster's right-click lunge (growl, dash, hit or miss stop; 11 m/s for 0.44 s since decision 098); the attack and the dash share `StrikeOnServer`. Slice 4 is **FOOTSTEPS-v71**: each client plays steps from replicated positions (`LanPlayerFootsteps.cs`). The four-player test windows set `ChaseSounds.Silent`, so the chase test makes no sound. **BackroomsPvP > Local PvP > Run Chase Test** runs the four-player chase test from the Editor on the Mac and on Windows. The Windows checks (including `-InputOrdering`, whose packet changed, and `Test-Attack.ps1`, `Test-Capture.ps1` and `Test-Defense.ps1`, because the strike code moved) and Bora's tries are pending. The shifting wall crosses the start room's south strip at x = -5.6, so long fixture runs there go in a circle. See `Docs/Verification/ChaseEvidence.txt`.
- **The latest commit is PAPER-MAP-v67, the handheld paper maps** (decision 095). Each floor has a generated paper map with the fixed walls in dark ink, and the carrier's dot is placed in the same frame as the walls. It is implemented and automatically verified, and Bora's readability check is pending. It was not pushed when this was written, so check `git status`. On that build (2026-12-14) the room build passed all 61 check lines, `Test-EditorClients.ps1` accepted its receipt (18 checks, 4 smoke runs), `Test-CctvLifecycle.ps1 -FieldMap` passed 37 commands, `-JourneyProgression` passed 69 commands, and the arena build with its Flashlight and Movement suites passed. The seven single-feature scripts, the simulated-network variants and the voice suites were not run on it. See `Docs/Verification/HandheldPaperMapEvidence.txt`.
- **Before it: the game plan and the folder cleanup** (decisions 093 and 094, commit `7fc4fcf`), pushed to `origin/main`. `Docs/GamePlan.md` is new. 207 tracked files are removed: 68 documents with one old picture and one PDF, 88 verification files, the Unity template leftovers (`Assets/Readme.asset`, `Assets/TutorialInfo/`, `Assets/Scenes/SampleScene.unity` and its entry in the build scene list) and 28 wrapper scripts. `Docs/Checklist.md`, `Docs/Plan.md`, `Docs/FoundationPlan.md` and the guides are trimmed to current content. No game rule, scene content or protocol changed.
- **Before that:** WALL-FIX-v66 (`e522080`, Floor 1 rebuilt as 237 straight 0.42 m walls from `LabyrinthWallFixAssets`, decision 092; see `Docs/WallFixPlan.md`), the flashlight first-press fix (`69730f8`) and Bora's hands-on acceptance of it (`54850b5`, the last commit that holds the removed files). Earlier: FIELD-MAP-v65 (one collectible handheld sector map per floor, hold **M**), JOURNEY-CARD-v64, fan intakes on Floor 2 and repeatable Navigation trials.
- **Builds after the cleanup (2026-12-14):** the room build passed all 60 check lines, and `Test-EditorClients.ps1` accepted its receipt (18 checks, 4 smoke runs). `Test-CctvLifecycle.ps1 -FieldMap` passed 29 commands. The seven single-feature scripts passed. The arena build and its Flashlight and Movement suites passed. The voice suites were not run.
- **Local output:** old build archives and raw test output went to the Recycle Bin. `TestResults/` keeps the raw runs that the current evidence records cite, plus the latest runs. The old Codex scratch folder beside the project (`..\work`, 7.6 GB) went to the Recycle Bin too, on Bora's word.

## What comes next

Follow `Docs/WallFlashlightMapPlan.md` **in order** and record checks and results for each step in `Docs/Checklist.md`:

1. **Correct the walls on both floors.** Implemented and automatically verified as WALL-FIX-v66. Bora's walkthrough is pending.
2. **Fix the cyan screen on the first flashlight press.** Done: Bora accepted it hands-on on 2026-12-14 (commit 69730f8). The cyan was the Editor's async shader-compilation placeholder for the first `_SHADOWS_SOFT` frame. `FlashlightShaderWarmup` now prepares those shaders when a local player spawns. Checks: `Scripts/Test-FlashlightShaders.ps1` and the `flashlight-first` steps in the JourneyProgression fixture. See `Docs/Verification/FlashlightFirstPressEvidence.txt`.
3. **Improve the handheld map.** Implemented and automatically verified as PAPER-MAP-v67 (decision 095). Bora's readability check is pending. Each floor has a paper map drawn from the wall collision: fixed walls in dark ink, sector letters, a north mark, a provisional blue ring at the shifting wall, and the carrier's dot at the same scale as the walls. Code: `FloorMapSheet.cs`, `LanPlayerFieldMap.cs`, `RoomFloorMap.cs`, `Editor/HandheldMapAssets.cs`, `FieldMapProbe.cs`. Checks: the room build and `Scripts/Test-CctvLifecycle.ps1 -FieldMap`. See `Docs/Verification/HandheldPaperMapEvidence.txt`.

After that, in the order Bora chose on 2026-12-15 (section 8 of `Docs/GamePlan.md`): build the chase that Bora chose in decision 097 (`Docs/ChasePlan.md`: faster monster, survivor sprint, monster lunge, footsteps; four slices), then run a four-friend hands-on playtest (Holding east approach, west loop around the fans; see the JourneyTestGuide playtest table). The next foundation step is to continue separating session, journey and floor ownership. Designed for later: three puzzles per floor with gates that open by completed-puzzle count, and simultaneous-station puzzles with a slower solo fallback. The open decisions in section 6 of `Docs/GamePlan.md` are being discussed with Bora one at a time. The chase (item 1) is decided; the puzzle question (item 2) is next. Record each decision as a numbered entry and update the game plan.

**Pending human checks (keep listed, never mark passed without Bora):** the Floor 1 wall walkthrough, the handheld map's readability on both floors (standing and walking), solo maze and camera appearance, live CCTV camera voice (T) and right-drag aim feel, physical listening for the newer voice rules (party, floor-fenced, same-sector), elevator ride and Ready button, timed-escape UI, mouse and automatic-wall feel, code-terminal appearance and mouse keypad, lighting acceptance, Bora's try of each chase slice (speeds first), four-friend chase balance, and separate host and client 1440p/120 FPS measurements.
