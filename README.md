# BackroomsPvP

Future journey departures: [spectator-only rejoining plan](Docs/ReconnectPlan.md), with 38 verified data-policy cases. Live admission/disconnect behavior remains unchanged.

> Current foundation: [original journey roster and connection modes](Docs/JourneyRosterGuide.md), backed by [persistent LAN profiles](Docs/LanIdentityGuide.md). Room **JOURNEY-ROSTER-v52** / arena **LIGHT-v12**. Current content remains one puzzle/exit; matching clients required. Live mid-round spectator rejoining remains unimplemented.

> Earlier foundation: [read-only puzzle progress sources](Docs/PuzzleSourceGuide.md), checkpoint room **PUZZLE-SOURCE-v50**. The existing code terminal remains the only supported puzzle producer.

> Earlier foundation/presentation: [authored puzzle slots and mounted signs/CCTV](Docs/PuzzleSlotsAndMountsGuide.md). Room **FLOOR-SLOTS-MOUNTS-v49**, arena **LIGHT-v12**; matching clients required. The current scene still has one puzzle and one exit.

> Earlier foundation: [coordinated floor progress](Docs/FloorProgressGuide.md) preserves the one-puzzle floor while preparing completed-count gates and all-solved eligibility. Checkpoint room **FLOOR-PROGRESS-v48** / arena **LIGHT-v12**; matching clients required. New puzzles/sections/items remain deferred.

> Latest level trial: a continuous 90 × 90 m labyrinth, Sector A/B/C and Camera 01–10, with corrected CCTV distance clipping and a shared active-camera blink. The previous layout is preserved for restoration. See [LabyrinthTrialGuide.md](Docs/LabyrinthTrialGuide.md) and [Checkpoint.md](Docs/Checkpoint.md). The labyrinth/CCTV checkpoint remains preserved.

Unity/URP prototype for a four-player asymmetric horror-puzzle game: **one human-controlled monster and three survivors**. AI monsters and PvE are outside the current scope.

The intended game is for friends communicating through microphones. The current scene is a 90 × 90 m facility blockout, with staggered partitions, loops and open pockets in a single continuous space. The implemented four-player PvP systems are integrated. Open Room Greybox in the Editor; see [the current level guide](Docs/FacilityLevelGuide.md). Multi-floor journeys and final art remain future work.

## Open the project

1. Clone this repository.
2. In Unity Hub, add the repository root (the folder containing `Assets`, `Packages` and `ProjectSettings`).
3. Open it with **Unity 6000.6.6f1** (`d20c9ac777da`) and let packages/imports finish.
4. Choose **BackroomsPvP > Open Room Greybox**, enter Play mode and click **Host** for the solo technical test, or **Host PvP** for the optional four-player lobby. Clients use **Join**. The older **Open LAN Test Scene** remains available for original diagnostic tests.
5. Click the world to capture the pointer. Use WASD/mouse, E for the Room 1 test panel, F for the flashlight, V for nearby voice during rounds or shared voice in the PvP lobby/results, B for same-sector round radio, and Esc to release the pointer. Voice additionally requires **Enable microphone**. In ordinary **Host** technical mode, Esc exposes the retained diagnostic symbol pad. It and its feed are hidden in **Host PvP**. During a PvP round, left-click attacks can injure, capture or eliminate survivors. Free teammates hold E for two seconds to rescue a prisoner. See `Docs/CaptureTestGuide.md`.

Resolved packages include URP **17.6.0**, Input System **1.20.0**, Netcode for GameObjects **2.13.3** and Unity Transport **6.6.0** (built in). The manifest requests Transport **2.6.0**, but the lockfile and installed package resolve **6.6.0**; older prose used the requested version. The manifest and lockfile are committed. Unity-generated caches and built players are not.

## Implemented and verified

| Feature | State |
| --- | --- |
| Floor/layout identity | Saved current identity, immutable accepted-round snapshot and host/admission/reset guards; existing result tag and wire retained. [Guide](Docs/FloorContentGuide.md); no extra floor or loader |
| Role starts and physical navigation | Separate validated PvP entries, static Security map, world signs/landmarks and current radio sectors. [Guide](Docs/FloorEntryAndNavigationGuide.md); human readability/chase balance pending |
| 90 m facility level | Connected rooms/corridors, distributed stations, two holding approaches and provisional 120-second escape. [Current walkthrough](Docs/FacilityLevelGuide.md); human balance/readability remain pending |
| Authored communication asset | Explicit saved reference and cached immutable copy; missing/unsupported-data denial and restored packet routing verified. Current three-room capability retained. See [guide](Docs/FloorCommunicationAssetGuide.md) |
| Floor communication definition | Immutable room/area/link data; current routing preserved and verified. Custom graphs remain data only. See [guide](Docs/FloorCommunicationGuide.md) |
| Wall mesh/collider prefab | Explicit local owner and teardown; original geometry, rendered model, both passages, occupied queue and automatic triggers verified. See [guide](Docs/WallPresentationGuide.md) |
| Authored voice room bounds | Saved communication footprint, exact default edges, server-only relocation and replicated profiles; routing, life/mute and lifecycle regressions passed. See [guide](Docs/VoiceBoundsGuide.md) |
| Explicit private-clue root | No runtime object-name dependency; renamed-root setup, identical private surfaces, rendered redaction and layer/shadow cleanup verified. See [guide](Docs/PrivateClueBindingGuide.md) |
| Authored capture positions | Three validated scene foot anchors, preserved pads/capture/rescue rules, rejected invalid capture/reset and verified relocation/cleanup. See [guide](Docs/CaptureAnchorGuide.md) |
| Authored exit landing | Scene volume owns the finish region; exact legacy bounds preserved, relocation/invalid-data checks and four-peer owner-walk victory verified. See `Docs/LevelAuthoringGuide.md` |
| Ordered continuous input | Newer valid movement/aim/held-action packets supersede older input; duplicate/reordered input cannot refresh freshness or restore a canceled hold. See `Docs/InputOrderingTestGuide.md` |
| LAN host/join and server-simulated owned movement | User accepted Windows–Apple Silicon Mac connection, movement and repeat tests |
| Proximity/radio voice with server-filtered recipients | Earlier voice behavior was accepted. Current floor radio is same-sector-only, with no cross-sector links; new live listening remains pending. [Current guide](Docs/SameSectorRadioGuide.md) |
| Shared PvP lobby/results voice | All joined participants use opt-in V regardless role/life/room; round restrictions retained. Normal/simulated 51-command tests pass; live listening pending. See [guide](Docs/LobbyVoiceGuide.md) |
| Networked flashlight | Windows build and six local host/client phases passed; user confirmed F toggle; later lighting design/behavior deferred |
| Fixed three-room layout and automatic acoustic areas | Local checks passed; user reports the room test works; see `Docs/Progress.md` for acceptance scope |
| Host camera smoothing and FPS display | User accepted smoothing ON; no numerical FPS improvement claimed |
| E-operated test panel | Server-validated interaction and replicated indicator; see `Docs/InteractionTestGuide.md` and `Docs/Progress.md` for results and manual acceptance |
| Fixed symbol board and changing translation key | User accepted changing mappings and restart flow; 720 mappings with leading-zero support |
| Technical symbol messages | User confirmed they work; pad/feed retained in ordinary Host and hidden in PvP following the microphone-focused direction |
| Room 3 code terminal | User accepted the code-entry check; host-validated submissions and shared solved state |
| Terminal-controlled exit | User accepted the gate and landing walkthrough |
| Shared test completion and host restart | User accepted completion/restart; first avatar on the unlocked landing finishes for everyone; resets players/puzzle/panel/door |
| Four-player lobby and random roles | Implemented and locally tested: exactly four ready players, one random monster, three survivors, role permissions and disconnect-to-lobby; user accepted the lobby walkthrough |
| Monster attack | Server validates aim, reach, walls, roles and cooldown; seen/unseen determines injury/capture |
| Injury, capture and held rescue | User reports all supplied tests working on 2026-10-25; compile/network evidence in `Docs/Progress.md`; balance remains separate |
| Monster outcome and restart | No free survivors returns everyone to the lobby with a monster win; new start resets life and puzzle |
| Survivor-team escape victory | Implemented: every currently free survivor must gather on the unlocked landing; imprisoned/eliminated teammates do not block the win. User generally accepted the escape walkthrough; prisoner case also automated |
| Timed escape | Correct code starts 120 seconds and red warnings; no speed boost; expiry defeats both teams; new manual check pending |
| Electrical defense | User accepted functionality on 2026-10-24; relocated Auxiliary Power switch, original front Power slow zone and Maintenance fuse/repair; group balance remains separate |
| Survivor CCTV station | Free survivors use the Security console with E; one operator, physical-location voice, fixed private-filtered feeds; generally accepted; west-wall relocation checked |
| CCTV warning lamps | The station operator uses R/button for a three-second room signal with a shared 45-second cooldown; previous lamp behavior accepted |
| Eliminated-player spectating | First-person survivor/monster views with host smoothing, mouse/arrows/buttons and player list; normal voice/audio off during rounds; smoothness accepted by the user on 2026-10-25 |
| Controlled shifting wall | Host switches two doorway layouts; 1.5 m passage, occupied-area wait, round reset; accepted by the user on 2026-10-25 |
| Automatic shifting wall | Free survivor crossings queue the other layout; occupancy wait and shared five-second cooldown. See `Docs/AutomaticWallTestGuide.md` |
| Optional development network simulation | Editor toggle and CLI preset: 100 ms send delay, +/-20 ms jitter, 1% configured send loss; measured RTT and local regression fixtures; off by default |
| Local mouse settings | Sensitivity multiplier and vertical inversion, saved locally with Apply; Reset restores mouse defaults. See `Docs/MouseControlsGuide.md` |
| Complete four-human match acceptance | Pending; the basic monster/survivor outcomes and connected restart are implemented |
| Steam identity/lobbies/transport | Proposed integration; not installed or verified |

Ordinary Host mode retains diagnostic role/life controls. Host PvP uses server-assigned roles and actual life states, and disables diagnostic overrides. Other players' voice-panel role/life/room/area diagnostics are hidden; own role/life and local mute controls remain. Ordinary Host retains location diagnostics. See [PvP information display](Docs/PvpInformationGuide.md). The product scope is four participants; the new lobby test uses four local processes, while earlier connection tests used two.

The latest room scene uses **BackroomsPvP-LAN-FLOOR-PROGRESS-v48**. Older room builds cannot join. Host PvP requires four ready players and supports injury, holding spots, a two-second rescue hold, second-capture elimination and a no-free-survivors monster win. The survivor team wins when all remaining free survivors are together on the unlocked landing, including when a travelling teammate is captured/eliminated and only survivors at the exit remain free. Prisoners can stay behind. See `Docs/EscapeTestGuide.md`. The Sector A switch activates the existing Sector C slow zone for eight seconds; the Sector B fuse can be broken and repaired. See `Docs/DefenseTestGuide.md`. Ordinary Host retains the accepted solo puzzle/landing completion and restart. The original arena now uses **LIGHT-v12** for the shared voice schema; its technical routing remains unchanged. Physically accepted VOICE-v2 builds remain historical evidence; use matching current builds for multiplayer.

## Build and test

Start local gameplay checks in Editor Play mode; no download or standalone build is needed. No custom Inspector setup is required. The scene and prefab are included. Build only for standalone performance, packaging, platform or appropriate multiplayer validation.

For four-player checks, enter Play mode, click **Host PvP**, then choose **BackroomsPvP > Local PvP > Launch 3 Local Clients** at 1/4. The clients automatically join this Editor host. A build receipt prevents launching an outdated local client; rebuild only when it reports a saved runtime/asset change. See [local Editor PvP setup](Docs/LocalPvpTestGuide.md).

- **Windows room scene:** exit Play mode and choose **BackroomsPvP > Build Windows Room Test**.
- **Original Windows arena:** use **Build Windows LAN Test** for its diagnostic/regression scene.
- **Mac only when a Mac test is planned:** the existing **Build Apple Silicon LAN Test** builds the original arena, not Room Greybox. A matching Mac room build is deferred.
- **Editor voice checks:** **Run Voice Audio Checks** covers the retained 165 routing and 7 PCM/buffer checks; **Run Voice Scope Checks** covers 2,995 party/context/input/codec/parser cases. [Shared voice guide](Docs/LobbyVoiceGuide.md) includes numbered Editor listening steps.
- **Puzzle checks:** choose **Run Puzzle Mapping Checks** to verify all 720 variants, including leading-zero answers. The room build also validates the scene's board references.
- **Symbol checks:** choose **Run Symbol Message Checks** for bounded wire-format validation. Actual recipient filtering is checked by the two-process Symbols suite.
- **CCTV checks:** choose **Run CCTV Checks** for 305 station/spectator policy, lease, pose and layer checks; `Test-Cctv.ps1` checks capture and spectator cleanup; `Test-CctvLifecycle.ps1` checks disconnect/rejoin, eliminated-host restart and abrupt host loss with four real players. See `Docs/CctvTestGuide.md`.
- **Network-condition tests:** see [the optional Editor preset](Docs/NetworkConditionsTestGuide.md). `Scripts/Test-NetworkConditions.ps1` repeats movement, life/rehost and timed escape under native transport simulation on one PC.
- **Timed escape:** use [the Editor/local-client guide](Docs/EscapeFinaleTestGuide.md). `Run Escape Finale Checks` tests deadline boundaries; `Scripts/Test-EscapeFinale.ps1` waits a real full 120-second timeout.
- **Level authoring:** [authored exit and spawn bindings](Docs/LevelAuthoringGuide.md). Existing scene wiring is supplied; `Test-ExitBinding.ps1` and `Test-SpawnBinding.ps1` verify relocation and preserved behavior.
- **Input ordering:** [guide and repeatable packet/lifecycle checks](Docs/InputOrderingTestGuide.md). `Run Input Sequence Checks` covers serial arithmetic; `Test-InputOrdering.ps1` uses four real local owners and can repeat with `-NetworkConditions`.
- **Automatic wall:** see [the solo Editor crossing check](Docs/AutomaticWallTestGuide.md). The host button remains a diagnostic override.
- **Manual wall diagnostic:** ordinary Host supports a solo Editor check. Press Esc and use **Shift wall** in the connection panel. See [the wall test guide](Docs/ShiftingWallTestGuide.md).
- **Spectator view:** see [the short Editor check](Docs/SpectatorViewTestGuide.md). `Run Spectator View Checks` verifies smoothing/reset; `Scripts/Test-SpectatorView.ps1` records rendered host/client camera movement.
- **CCTV warning checks:** choose **Run CCTV Warning Checks**, or run `Test-CctvStation.ps1` for real station access, audio, warning, first-person spectator and reset checks. See `Docs/CctvWarningTestGuide.md`.
- **Defense checks:** choose **Run Defense Checks** for 29 rule/serialization cases; `Test-Defense.ps1` runs four actual local players. See `Docs/DefenseTestGuide.md`.
- **Escape checks:** choose **Run Escape Checks** for 154 rule/boundary cases; `Test-Escape.ps1` runs 26 phases on four actual local players. See `Docs/EscapeTestGuide.md`.
- **Capture checks:** choose **Run Capture Checks**; `Test-Capture.ps1` runs four local players through the capture/rescue loop with silent voice packets. See `Docs/CaptureTestGuide.md`.
- **Attack checks:** choose **Run Attack Geometry Checks**, or run `Test-Attack.ps1` for four real network players plus an ordinary-Host rejection check. See `Docs/AttackTestGuide.md`.
- **Lobby checks:** choose **Run PvP Lobby Checks** for roster, assignment and serialization checks. `Test-Lobby.ps1` exercises four real players and rejected extra connections.

Portable Windows helpers:

```powershell
.\Scripts\Build-Windows.ps1 -Scene Rooms
.\Scripts\Test-Lobby.ps1
.\Scripts\Test-Attack.ps1
.\Scripts\Test-InputOrdering.ps1
.\Scripts\Test-Capture.ps1
.\Scripts\Test-CaptureBinding.ps1
.\Scripts\Test-ClueBinding.ps1
.\Scripts\Test-VoiceBounds.ps1
.\Scripts\Test-WallPresentation.ps1
.\Scripts\Test-Escape.ps1
.\Scripts\Test-Defense.ps1
.\Scripts\Test-Cctv.ps1
.\Scripts\Test-CctvLifecycle.ps1
.\Scripts\Test-CctvStation.ps1
.\Scripts\Test-PartyVoice.ps1
.\Scripts\Test-PartyVoice.ps1 -NetworkConditions
.\Scripts\Test-Prototype.ps1 -Suite Symbols
.\Scripts\Test-Prototype.ps1 -Suite Run
.\Scripts\Test-Prototype.ps1 -Suite Exit
.\Scripts\Test-Prototype.ps1 -Suite Code
.\Scripts\Test-Prototype.ps1 -Suite Interaction
.\Scripts\Test-HostView.ps1
.\Scripts\Test-Prototype.ps1 -Suite Rooms
# Original-scene regressions when shared code changes:
.\Scripts\Build-Windows.ps1 -Scene Lan
.\Scripts\Test-Prototype.ps1 -Suite All
```

The build helper expects the standard Unity Hub path; pass `-UnityPath` if yours differs. Close the Editor before using the batch helper. It writes to `Builds/Rooms` or `Builds/Windows`, plus `TestResults`; these folders are ignored by Git. Symbols, Run, Exit, Code, Interaction and Rooms target the room build. Run tests actual completion and restart; Exit deliberately disables automatic completion in a development build to isolate collision/landing checks. The All suite targets the original arena's flashlight, movement and voice fixtures. Run these scripts sequentially: each overwrites `TestResults/process-results.txt`.

Use one instance for local controls and visual checks. Use two local instances for appropriate networking checks. Two physical computers are only needed for relevant multiplayer/network/platform validation; Mac builds are made only when the user plans a Mac test.

The lobby suite uses four local player processes and two rejection probes. Voice-based smoke suites can play synthetic test tones through the current audio output; they do not capture the microphone.

## Project documentation

- [Current game rules](Docs/CurrentRules.md) — consolidated accepted prototype rules and selected future direction; read this before chronological design notes.
- [Journey roster](Docs/JourneyRosterGuide.md) and [LAN profiles](Docs/LanIdentityGuide.md) — verified identity/connection foundations; current disconnects still end rounds.
- [Foundation review and plan](Docs/FoundationPlan.md) — source-backed architecture findings, proposed boundaries, migration steps and unresolved decisions; no refactor claimed.

- [Deferred features and ideas](Docs/DeferredFeatures.md) — update this whenever a requested feature is left for later.
- [Specification](Docs/Specification.md), [design](Docs/Design.md), [plan](Docs/Plan.md), [decisions](Docs/Decisions.md)
- [Shared lobby/results voice](Docs/LobbyVoiceGuide.md) — current opt-in V behavior, repeatable tests and pending physical listening.
- [Authored floor communication](Docs/FloorCommunicationAssetGuide.md) - saved binding, current capability guard and repeatable checks.

- [Floor communication definition](Docs/FloorCommunicationGuide.md) - selected per-floor data foundation and current integration limits.

- [Wall presentation](Docs/WallPresentationGuide.md) — mesh/collider ownership, retained spatial rules and rendered original-model controls.

- [Voice room bounds](Docs/VoiceBoundsGuide.md) — current footprint, server profile ownership and invalid-data behavior.

- [Private-clue binding](Docs/PrivateClueBindingGuide.md) — saved scene reference, unchanged permissions and rendered privacy checks.

- [Capture anchors](Docs/CaptureAnchorGuide.md) — explicit foot positions, unchanged gameplay and repeatable owner-input checks.

- [Connection-stage trace](Docs/SessionTraceGuide.md) — optional development approval/scene/readiness events, off by default and excluded from release.

- [Join/rehost diagnostics](Docs/JoinDiagnosticsGuide.md) — automatic outcome/barrier/event snapshots, with the intermittent failure still unresolved.

- [Progress and verification boundaries](Docs/Progress.md)
- [Flashlight test](Docs/FlashlightTestGuide.md), [voice routing](Docs/VoiceRouting.md), [voice acceptance](Docs/VoiceAcceptance.md)
- [Room walkthrough and automatic voice locations](Docs/RoomTestGuide.md)
- [Host smoothness and FPS comparison](Docs/HostViewTestGuide.md)
- [E-operated panel test](Docs/InteractionTestGuide.md)
- [Current exit, completion and restart check](Docs/TestRunGuide.md)
- [Changing puzzle key and code check](Docs/PuzzleMappingTestGuide.md)
- [Microphone-free symbol message check](Docs/SymbolMessageTestGuide.md)
- [Four-player lobby and random roles](Docs/PvpLobbyTestGuide.md)
- [Monster attack feedback](Docs/AttackTestGuide.md), [capture and rescue](Docs/CaptureTestGuide.md)
- [Survivor-team escape check](Docs/EscapeTestGuide.md)
- [Electrical-defense test](Docs/DefenseTestGuide.md), [CCTV station and spectating](Docs/CctvStationTestGuide.md), [CCTV warning lights](Docs/CctvWarningTestGuide.md)
- [Current checklist](Docs/Checklist.md), [local microphone setup](Docs/MicrophoneSetupGuide.md)
- [Editor local-client launcher](Docs/LocalPvpTestGuide.md)
- [LAN test](Docs/TestGuide.md), [voice test](Docs/VoiceTestGuide.md), [Mac test](Docs/MacTestGuide.md)
- [Filtered test evidence](Docs/Verification/README.md)

Some historical documents reference local handoff folders from development. Those machine-specific folders and ZIPs are not required to open or build this repository. Use the menus or portable scripts above on a fresh clone.

Round transition/reset ownership and immutable accepted results are described in [RoundLifecycleGuide.md](Docs/RoundLifecycleGuide.md).

Scoped voice context and the required short local listening check are in [VoiceContinuityGuide.md](Docs/VoiceContinuityGuide.md).

Electrical defense now uses an explicit local prefab/view boundary: [DefensePresentationGuide.md](Docs/DefensePresentationGuide.md).

The defense zone now follows its authored root alongside the targets and marker: [DefenseZoneGuide.md](Docs/DefenseZoneGuide.md).

Build engineering now includes compiled development/nondevelopment diagnostic checks and mixed-flavor admission: [BuildFlavorGuide.md](Docs/BuildFlavorGuide.md). Regular Editor iteration is unchanged.

The first engine-independent policy assembly and two-library client receipt are described in [RulesAssemblyGuide.md](Docs/RulesAssemblyGuide.md). The selected, unmeasured 1440p/120 FPS target is recorded in [PerformanceNotes.md](Docs/PerformanceNotes.md).

PvP information display now hides other players' diagnostic details while preserving voice permissions and mute controls: [PvpInformationGuide.md](Docs/PvpInformationGuide.md).

The ten distributed CCTV views use paired scene pose/warning anchors and named 1-9/0 selection: [CctvAuthoringGuide.md](Docs/CctvAuthoringGuide.md).
