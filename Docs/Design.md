# BackroomsPvP design reference

Updated: 2026-10-25. Based on the supplied project specification. Labels below distinguish confirmed requirements, provisional settings, and decisions still needed.

Local controls now offer a saved 0.25x–3.00x mouse sensitivity multiplier and vertical inversion through the right-hand panel. Defaults preserve the current look. This is a local preference; it changes neither camera FOV nor the fixed attack visibility rule. See `MouseControlsGuide.md` and decision 030.

The Room 1–2 wall now responds to server-observed free-survivor crossings in either direction, with the existing occupied-area wait and a shared five-second cooldown after applying. Neutral Host supports solo checks; the host button remains diagnostic. See `AutomaticWallTestGuide.md` and decision 031.

## Confirmed scope

- Unity 3D/C#, Universal 3D/URP; target PC/Steam.
- Four total players: **one human-controlled monster and three survivors**. AI monsters and PvE are outside scope.
- Initial playable map: simple geometry and three fixed puzzle rooms. The current test adds one controlled doorway wall and a basic exit; further map changes and the elevator are later. General procedural map generation is outside the initial scope.
- Test whether survivors sharing incomplete information under pressure from a human monster creates enjoyable play.
- The first complete playable version needs lobby, role assignment, match start, victory/defeat, results and restart. The current prototype includes lobby, roles, capture/rescue, both team outcomes and connected restart. A complete four-human playtest and final escape presentation remain pending.

The current two-computer test is a technical milestone for connection, ownership and movement. It does not establish a two-player PvP mode. Later support for three to six total players needs separate validation; three total players would mean two survivors and a two-stage puzzle. A second monster is a separate experiment.

## Current implementation boundary

The accepted baseline is a Windows/Apple Silicon Mac, same-LAN host/client scene with basic local controls and server-simulated replicated movement. The user confirmed its connection, ownership, movement and repeatability checks passed on 2026-10-19. **AUTO-WALL-v22 now includes the attack/capture/rescue and team-outcome loop, timed electrical defense, a survivor CCTV station, warning lamps, first-person eliminated-player spectating, one controlled shifting wall and a timed visual escape with shared defeat on expiry. Earlier supplied tests are accepted; compilation and local automated finale results remain separate from new human finale acceptance.** The original Host mode remains the neutral three-room puzzle test.

The voice slice connects the approved recipient policy to microphone push-to-talk, host-filtered audio delivery and playback. The original LAN scene and ordinary Host technical mode retain diagnostic role/life profiles. Host PvP takes roles from the server's round assignment and disables diagnostic overrides; life follows the server-owned healthy, injured, imprisoned and eliminated states. Room Greybox derives room/area from server positions. The user confirmed the original physical Windows/Mac routing, mute and repeat checks passed on 2026-10-20. See `VoiceAcceptance.md`, `VoiceRouting.md` and `Progress.md` for the distinct historical and current evidence.

The flashlight slice adds owner-controlled F toggles and a spotlight following local/replicated aim. Its historical LIGHT-v3 build was Windows-only; the original arena now uses LIGHT-v8 after shared player state/RPC changes. The older Windows/Mac VOICE-v2 builds remain the accepted voice baseline. Every neutral test avatar can use the light. Gameplay role restrictions, batteries and attack effects are not defined by this technical test.

The user confirmed F toggling and deferred lighting changes until much later. The ROOMS-v4 baseline scene adds three fixed 10-by-10-unit rooms with open connecting doorways. All test avatars spawn in Room 1. Each room is one provisional acoustic area; the host updates room/area when the player's feet cross a doorway center plane. This blocks proximity between rooms while preserving adjacent-room radio. Out-of-map players have no voice area or valid radio room. That baseline had no ceiling, elevator, exit or puzzles; subsequent slices below add clues, code entry and a basic exit. The user reported functional room acceptance on 2026-10-21; a host smoothness observation remains unmeasured. The repeatable walkthrough remains in `RoomTestGuide.md`.

The VIEW-v1 follow-up smooths only the owning host's camera between physics positions, with one step (20 ms) of visual delay and immediate mouse-look. Server movement, collisions and voice locations remain unchanged; clients keep their existing network interpolation. The local flashlight follows the displayed eye. The user accepted smoothing ON on 2026-10-21; it remains the default. This is not a physics-rate increase or a measured rendering-speed improvement.

The INTERACT-v5 room update adds one E-operated test panel beside Room 1's first doorway. The host validates ownership, 2.5-unit reach and line of sight and replicates its on/off indicator. Late join/rejoin retains state; a new hosted session starts OFF. All neutral test avatars can use it. This is an interaction foundation for future terminals, with no actual puzzle, gameplay role access, exit or match rules. See `InteractionTestGuide.md` and `Progress.md` for verification boundaries.

The original two-physical-computer movement acceptance has passed. Later tests should match the feature: use one instance for local behavior, local multiple instances for suitable networking checks, and physical computers only for relevant multiplayer/platform validation. Per the user's 2026-10-20 preference, do not build Mac unless a Mac test is planned. Consult `Progress.md` for actual results.

## Planned core loop and information flow

Survivors enter together through an elevator, explore and hide, exchange puzzle information, rescue teammates when possible, unlock the exit and escape. The monster chooses approach and attack timing, pressures communication and progress, and can later disable defensive systems.

The confirmed initial puzzle chain is:

1. Room 1 displays symbols.
2. Room 2 translates symbols into numbers using its terminal.
3. Room 3 enters the resulting code to unlock the exit.

Processing is `1 -> 2 -> 3`; radio conversation is bidirectional between adjacent rooms, `1 <-> 2 <-> 3`. Rooms 1 and 3 have no direct radio link. A strictly one-way chain is a later comparison, not the initial rule.

Provisional rules approved 2026-10-21: open access, no assigned rooms, survivors can take over another station, and clues and puzzle progress persist when someone is captured/eliminated. All avatars still spawn in Room 1. The user accepted the fixed Room 1 symbol board and Room 2 translation key. The CODE-v6 follow-up adds Room 3 digit entry: host-validated success sets a persistent solved state and client reconnect preserves it. Incorrect codes have no penalty and cannot undo a solution. Open access permits solo completion; enforced cooperation is not established by this fixture. The user accepted code entry on 2026-10-21. The EXIT-v7 follow-up connects SOLVED to an automatically opening physical gate and bounded landing at the east end of Room 3. The landing lies outside the current voice map. A new hosted session resets both terminal and gate. No randomized rounds, life states or elevator are included. Full-match victory/defeat/disconnect rules remain future work.

For RUN-v8, the user explicitly deferred manual exit acceptance and approved a temporary first-player finish on 2026-10-22. When the host observes the first neutral avatar on the landing beyond the open gate, everyone receives TEST COMPLETE. Movement/look, panel/code actions and flashlight toggles stop. Only the host can restart: existing players return to their Room 1 spawn slots, the terminal becomes unsolved, the gate locks and the panel resets OFF. Connections, ownership, flashlight on/off choices, diagnostic voice profiles and local mutes persist. The cursor is released; click the world to resume controls after restart. Rejoining a completed test receives the completed state. These are technical-test behaviors, not final survivor/monster win rules. Voice routing itself stays as before; the landing has no normal voice access, and returning players to Room 1 restores its normal area rules.

The user accepted the combined exit/completion/restart walkthrough on 2026-10-22. PUZZLE-v9 now varies the translation key: Room 1 keeps + X = +, and Room 2 maps those three symbols to distinct digits from 0 through 9. The terminal derives its four-digit answer from that same host-selected mapping, preserving leading zeros. Each in-session restart selects one of the other 719 mappings; reconnect preserves the active mapping and solved state. Normal rehosting generates a new key; a new application launch may randomly revisit an older key. A logged variant ID reproduces a particular mapping in a development host. The code still opens the accepted gate and uses the accepted test-completion rule.

The user accepted the changing-key walkthrough on 2026-10-22. SYMBOLS-v10 originally added a microphone-free alternative: a manual pad for up to four characters from 0-9, +, X, = and ?. Nearby and Radio use the existing voice recipient policy and host positions; local mutes cover both voice and received symbols. A temporary four-entry feed expires after 12 seconds and clears on run/room/profile changes or disconnect. The host limits sends to one per second. The sender sees an acceptance echo without learning who heard it. The pad does not inspect clues, translate a key, fill the terminal or automatically relay information. Controls are used with Esc/cursor release and require no microphone. The user confirmed that symbols work on 2026-10-23. They then changed the intended play direction to friends using microphones, referencing Big Walk. The pad and its feed are hidden in Host PvP and retained in ordinary Host solely as a technical tool. The internal messaging test hooks remain; there is no normal PvP symbol interface. Microphone hardware checks/admission are not implemented. See `SymbolMessageTestGuide.md`.

Every generated puzzle must be solvable and a problematic mapping reproducible. Random codes alone are not evidence of replayability; changing the symbol order or room layout remains separate work. The key is replicated to clients to render the Room 2 board, so a modified client can inspect it; this slice is not an anti-cheat secrecy mechanism. The current global voice revision clears all temporary symbol feeds/drafts when any player's room/profile changes; finer-grained continuity is deferred.

## Prototype life states and combat

CAPTURE-v13 implements healthy/free, injured/free, imprisoned and permanently eliminated survivors. The server owns the state, capture count and rescue protection. No free survivor remaining causes a monster win and return to the connected lobby. ESCAPE-v14 adds the survivor-team outcome described below.

Confirmed attack direction: close-range attacks; an unseen successful attack can capture immediately, while a visible attack first injures and a second successful hit captures. Capture confirmation makes its jumpscare unavoidable. Range and cooldown must be configurable. Visibility must use explicit gameplay angle, line of sight and distance, independently of cosmetic camera FOV.

Provisional rules approved 2026-10-23: injury persists until capture/rescue or new round, without auto-healing or a speed penalty. First capture teleports to a marked Room 1 holding spot. A free survivor aims within 2.5 m and holds E for two seconds, with continuous server range/line-of-sight checks. Release, invalid aim/range, stale input or rescuer life change cancels progress. Rescue restores health, preserves capture count and protects against hits for three seconds. Second capture eliminates for the round. Imprisoned players retain look, flashlight and normal permitted voice; eliminated players now spectate survivor/monster first-person viewpoints with no normal gameplay input/voice/audio; free survivors use a world CCTV station. Jumpscare visuals/audio remain deferred.

## Progress and failure rules

Confirmed invariant: a valid match state must permit progress or rescue, or lead to an explicit defeat. If no free survivor remains and rescue is impossible, the match ends in defeat. The puzzle must not silently regenerate when player availability changes.

The provisional open-access rule lets another free survivor use any station. Clues and puzzle progress persist through capture/elimination. No free survivors causes defeat; a participant disconnect interrupts the round without a winner. Future barriers or changing geometry must preserve access or define an explicit outcome.

Provisional lobby rules approved on 2026-10-23: start only with four fully synchronized players; select the monster randomly on the host each start; assign the other three survivors. A repeat monster is allowed. If a non-host participant disconnects during the role round, end it without a winner, clear roles and return remaining peers to the lobby with a reason. If the host disconnects, the whole session ends and clients return to the connection screen. There is no migration or mid-round joining. Rejoining in the lobby permits a fresh start once four players are ready. Puzzle state is preserved while waiting; only an explicit start resets it. The original neutral technical mode retains its accepted rejoin/progress behavior.

LOBBY-v11 implements those lobby/role rules through an optional Host PvP button. The lobby pauses movement, puzzle input, normal voice and symbol transmission. During the role fixture, survivors can use the puzzle and existing communication routes; the monster can move and hear nearby survivors, but cannot send voice/symbols or operate survivor puzzle controls. Both roles retain the prototype flashlight. The host can deliberately end a round without a winner; the later capture and escape slices also return the team to this lobby with an outcome. All avatars remain test capsules and roles are visible in the prototype UI. Complete four-human match acceptance remains pending. The user generally accepted the lobby walkthrough and separately confirmed that symbols work on 2026-10-23. This does not establish a complete match or new physical-platform testing.

## Deferred systems and settings

These are design references, not work to perform during this task:

- **Voice follow-up:** basic routing is accepted following the user's physical test: living/imprisoned survivors use proximity and adjacent-room radio; the monster hears nearby survivors but cannot transmit or use radio; eliminated players have no normal voice access. Four simultaneous speakers and production audio quality remain later validation. External friend-group voice chat cannot be prevented by these rules.
- **Visibility, provisional rules approved 2026-10-23:** left click, 2 m eye-to-eye reach, 1-second cooldown including misses; first collider along the monster aim selects a target and walls block the hit. The target sees the monster inside a fixed 100-degree full 3D cone (50 degrees either side), with unobstructed eye-to-eye line of sight, using the latest look accepted by the server when it processes the attack. No hold time or flashlight requirement. Cosmetic camera FOV does not affect this cone. The original feedback slice displayed Miss/Seen/Unseen; CAPTURE-v13 now applies injury/capture from the same server result and displays blocked rescue protection. Internet latency and rapid-turn fairness remain unverified; no rewind/lag compensation is included.
- **Future monster variant:** the user proposed a monster that can only be seen by flashlight. Preserve this as a later type-specific idea; illumination rules, visual rendering and selection are not implemented and do not change the current type.
- **Electrical defense:** the user approved the first slow-zone/fuse rules on 2026-10-24; see the implemented slice below. Blindness and hard blocking barriers remain separate possible variants. Human usefulness and camping at the switch, fuse, terminal and holding spots require testing.
- **Shifting walls:** the first host-controlled two-preset doorway wall is implemented below. Further configurations and automatic triggers remain later, with occupancy handling and access checks. Preserve routes to required terminals, switches, cells and exits.
- **CCTV:** fixed views and the first warning-light interaction are approved and implemented below. The three-second light and shared **45-second** cooldown are provisional test settings. Sound interactions remain later. Avoid continuous monster tracking and hidden-puzzle disclosure.
- **Voice deception:** later optional replay of a captured player's recent transmitted speech. Require explicit preference, bounded temporary buffering, retention/deletion rules and respect for mute settings. Persistent voice storage is outside scope; a game sound can be a fallback. Basic hearing should start with in-game action sounds, not assumptions about microphone loudness.
- **Escape finale:** the first approved slice below starts 60 seconds and red warnings after the correct code. No speed boost. Expiry defeats everyone; all currently free survivors reaching the landing at or before the deadline wins for survivors, excluding imprisoned/eliminated teammates. Sirens, elevator and next-floor behavior remain later.

The remaining fuse, rescue and final-exit questions are deferred to their own implementation steps. Resolve each before implementing its system. The first complete playable match must not ship with unresolved unwinnable states.

## Current survivor-team escape rule

The user selected every remaining free survivor reaching the exit, then clarified that a survivor dying en route must not prevent the others from winning. ESCAPE-v14 requires the puzzle solved, the gate open, and every currently free survivor together on the landing beyond the gate. Healthy and injured both count as free. Imprisoned/eliminated teammates are excluded. If the last traveller is captured or eliminated while all other free survivors wait at the exit, the team wins immediately. If another free survivor remains outside, play continues. With no free survivor anywhere, the monster wins.

Reaching the landing does not bank an individual escape, grant protection or prevent leaving; anyone who walks away must return. The server evaluates current positions and life states. A disconnect remains an interruption without a winner. Both team outcomes preserve connections and show a lobby result; the next host start resets players, life, puzzle and door. This small rule does not add the elevator, timer, alarms, speed changes or spectator systems.

## Latest acceptance and microphone setup - 2026-10-24

The user reports the escape test works and confirms prisoners may stay behind while the remaining free survivors win. The existing phase-10 network regression already exercises this exact state. Revival on a later floor is only a possible future direction; no multi-floor transition or carry-over life rules are implemented.

The local mic preflight now works in the PvP lobby after explicit enabling. Its live level can be checked without push-to-talk, while lobby transmission remains blocked. Device refresh/selection and status text help diagnose an off/unavailable mic. Monster/eliminated states cannot capture during the round. No admission requirement, open-mic mode, loopback playback or change to server recipient rules is introduced. Physical device and UI checks remain separate from synthetic input tests.

## Electrical defense - approved 2026-10-24

A separate Room 1 south-wall switch activates a marked 5-by-4-unit floor zone in front of Room 3's terminal. During its eight-second window, only the monster inside that zone moves at half walking speed. Survivors, gravity, attacks and vision are unchanged. The shared twenty-second cooldown starts on activation. A one-hit Room 2 south-wall fuse cancels the effect immediately and prevents activation until repaired. A free survivor holds E for two seconds with 2.5 m reach and unobstructed sight. Each holder has separate progress; release, invalid sight/range, missing input or a life transition cancels it. Repair does not activate the effect or clear cooldown.

The server owns one atomic defense snapshot and derives movement from current position and server time. New rounds reset the system, while puzzle and life outcomes retain their existing rules. Runtime objects reuse scene materials and depth-tested labels under the existing run NetworkObject. There are no new network prefabs or scene edits. Room protocol becomes DEFENSE-v15; original LIGHT-v6 remains compatible because player network fields and RPC signatures are unchanged. Human usefulness, readability and camping balance remain unverified. This slice does not implement a blocking barrier or blindness.

The user explicitly deferred jumpscares again on 2026-10-24, including the proposed placeholder close-up. Microphone and defense human checks are also deferred with a requested completion reminder. The next technical follow-up provides an Editor launcher for the three local clients; it adds no gameplay rule and retains DEFENSE-v15/LIGHT-v6.

## First view-only CCTV - 2026-10-24

Only the owning eliminated survivor in a running PvP round can select three fixed doorway views. Use the existing local camera, fixed 50-degree vertical field of view and 12 m far plane; no pan, zoom, follow or networked body movement. Healthy, injured, imprisoned and monster players are excluded. Hide both clue boards and the terminal renderers with the reserved CCTVHidden layer 30, excluding their shadows too. Suppress voice-panel room/area diagnostics while viewing. These controls do not provide a map or tracking marker.

Normal voice remains blocked by the existing authoritative life routing. Local game volume is zero during CCTV; preserve and restore the actual prior volume, camera mask, field of view and clipping planes at exit/despawn. All clients retain one active owner camera/listener. A missing privacy setup fails closed to no scene. This is normal-client visual/UI filtering, not network secrecy. Room protocol becomes CCTV-v16 for matching capability; original arena stays LIGHT-v6 because player network fields and RPCs are unchanged. Warning interactions, jumpscares and next floors remain outside this slice.


## CCTV warning lamps - approved 2026-10-24

An eliminated survivor selects a camera and presses R or its warning button. The corresponding room's doorway lamp flashes yellow twice per second for three seconds, visible to anyone with sight of it, including the monster. All eliminated teammates share a 45-second cooldown from accepted activation. Changing cameras, repeating a request or using a different teammate cannot bypass it. New rounds reset both effect and cooldown; ended/disconnected rounds show no active warning.

The owner submits camera index and round/life generation. The server validates sender ownership, running round, survivor/eliminated state, privacy readiness, index and shared server-time cooldown before changing an atomic run snapshot. Presentation creates three non-colliding bulbs and local point lights, with no sound or microphone changes. Puzzle redaction and the static CCTV views remain in force. Room protocol becomes WARNING-v17; the shared player RPC addition also requires LIGHT-v7 for the original arena. No package, network-prefab or saved-scene edit is needed. Human warning readability and usefulness remain pending.


## Survivor CCTV station and first-person spectating - 2026-10-24

Bora accepted electrical defense, the Editor launcher, local microphone setup, the CCTV views and warning lamp. They moved CCTV to a world station for free survivors and explicitly removed eliminated-player access. They then requested survivor/monster spectating for eliminated players, selecting first-person views. Security-card door/trap permissions are recorded in `DeferredFeatures.md` for later; there is no card gate in the basic station.

Use one Room 1 console (relocated to the west wall on 2026-10-25). A healthy/injured survivor aims within 2.5 m and presses E. The host validates role/life, first-hit reach/sight and exclusive occupancy. A server-owned operator/epoch snapshot grants use; E/Esc/button leaves. The body stays at the station and can be attacked. Movement, puzzle, flashlight and rescue input are unavailable while viewing. Any successful hit releases use under existing injury/capture rules. Round/life/lease generations reject stale leave/warning requests. New rounds, loss of range, disconnect and round end clear occupancy. Warning cooldown remains shared across operators until a new round.

A living station operator keeps normal voice/radio at their physical position. An owner-only listener anchor stays at their body while the camera shows a remote feed; exactly one listener is active. Station PTT accepts V/B with the GUI pointer released. No mic starts automatically. Eliminated players instead use left/right/buttons to follow a survivor's or monster's physical eyes/replicated aim. Imprisoned survivors remain selectable; eliminated/disconnected targets do not. The watched capsule is locally suppressed and restored on switch/exit. Spectating provides no station/warning control, normal voice or game audio. Both modes retain puzzle redaction and suppress location diagnostics. Camera/volume/renderer/listener state restores at exit/reset/despawn.

The station began with STATION-v18; the spectator presentation/layout follow-up used SPECTATE-v19 and the first wall used WALL-v20. The current room is FINALE-v21 after the timed escape below. The original arena stays LIGHT-v8. Runtime geometry uses current scene templates; no package, saved scene or prefab edit is required. General functionality and the new spectator smoothness were accepted on 2026-10-25; no new quantitative physical audio measurements or four-human balance result is implied.

## Spectator presentation and station placement - 2026-10-25

Bora generally accepted the station/spectating functionality, reported stutter, and requested SCP:SL-like spectating. Use first-person views, left/right mouse cycling and a selectable list of current survivor/monster targets. Keep arrows/buttons. No spectator voice/game audio, inventory disclosure, station/warning access or puzzle disclosure is added.

On the host, interpolate the watched body's 50 Hz physics positions using the existing fixed-step presentation buffer. Smooth replicated host yaw and spectator pitch at render rate with an exponential response (24/s). Clients retain NGO's existing position/yaw interpolation and smooth only pitch. Cut immediately on selection/life changes, teleports or long frame gaps. These are local camera changes; authoritative body/aim and attack/voice rules stay the same. Cache target lists/labels instead of allocating and sorting each render frame.

Move the runtime CCTV console from the south-wall clue board to the west wall at (-14.7, 1.45, -1.5), facing east. Its normal approach is from inside Room 1 facing west. Verify readable clue sightlines and ordinary range/LOS entry. See `SpectatorViewTestGuide.md` and `Verification/SpectatorViewEvidence.txt`. The user subsequently accepted subjective smoothness on 2026-10-25. Four-friend performance remains separate; measured camera pacing is distinct from total FPS.

## Controlled shifting-wall prototype - approved 2026-10-25

One orange wall occupies half the three-metre Room 1–2 aperture. A blocks the south half and leaves the north 1.5 m open; B blocks the north half and leaves the south 1.5 m open. Its height is 2.5 m beneath the existing lintel. Static geometry, rooms, acoustic-area boundaries, clues, station and exits are preserved.

The host's **Shift wall** button is a prototype test control, independent of role, available during ordinary neutral Host or a running PvP round. Clients can see the layout/pending status but cannot request changes. A queued change waits while any non-eliminated player's authoritative body intersects the entire swept area plus a small clearance margin. The old layout and its open passage remain usable. Once clear, the server changes an atomic snapshot and all peers reposition the solid wall. This slice switches instantly; animation and automatic triggers are later. Duplicate requests while queued are rejected.

Round end/disconnect cancels a pending change without moving the wall. The next explicit start teleports players to their normal spawn positions before resetting to A. A neutral test restart and rehost also reset A. Rejoining the lobby receives the current retained layout. Resetting a wall never regenerates the puzzle on its own. Both paths are checked against full player capsules and actual networked movement. Four-human camping/balance and the new button's usability remain separate checks. The room protocol is WALL-v20; original arena LIGHT-v8 is unchanged.

## Reported functional acceptance - 2026-10-25

After the WALL-v20 handoff, Bora reports: "tested everything, also walls and spectator smoothness everything is pretty good" and authorizes the next step. Record all supplied checks as generally functionally accepted, with explicit acceptance of the wall prototype and spectator feel. Do not reinterpret this as a measured FPS improvement, a new physical Windows/Mac/hardware test, or a complete four-human camping/balance playtest. Earlier verification snapshots retain their original pending-at-handoff wording. The next enhanced escape changes remain proposed until their timer/speed/outcome rules are chosen.

## Timed visual escape - approved with corrections 2026-10-25

Bora accepted the proposed first escape slice with two corrections: timeout gives everyone defeat, and there is no monster speed boost. Correct code in a running PvP round starts a server-owned sixty-second deadline once. Wrong codes and repeated correct submissions do not start/extend it. Every peer derives the top-left countdown and two red exit beacons from the replicated server timestamps; the beacons flash one cycle per second. No sound, elevator, next floor or movement-speed change is added. Neutral Host remains untimed.

Use the existing all-currently-free-survivors landing rule. Server-observed arrival at or before the deadline wins; after it, even late arrival cannot override everyone defeat. With no free survivor before expiry, the existing monster win still applies. A disconnect remains an interruption, with no timeout/escape shortcut. Timeout uses its own result reason and connected lobby message, rather than a monster victory. Round end hides the countdown and turns off beacons; next explicit start resets the clock with puzzle, life, door, wall and defense. Lobby rejoin receives the inactive retained snapshot; rehost recreates clean state. Human UI readability and group balance remain separate from automated checks.

## Optional development network conditions - 2026-10-25

The core loop is implemented and most remaining gameplay additions are explicitly deferred. The next technical slice tests one selected adverse network preset on one PC: 100 ms added outbound delay, +/-20 ms jitter and 1% configured outbound packet loss on host and clients. It is optional, development-only and off by default. The Editor toggle is chosen before hosting, copied into launched clients and reset on leaving Play mode. It changes delivery timing, not gameplay rules, authority, voice permissions or movement rates. No package upgrade, simulated AI, Steam transport or new Mac build is introduced.

Use UnityTransport's supported custom driver hook and preserve its default settings/pipelines. The old SetDebugSimulatorParameters call is obsolete and inactive in this installed NGO version. Native UTP NetworkSimulatorParameter enables the actual simulation layer. A driver-settings assertion and measured client transport RTT prevent a no-op simulation from being reported as tested. Individual dropped-packet counts are not exposed/claimed; 1% is the configured native simulator probability. Timing and randomized loss/jitter do not constitute a deterministic session replay. Gameplay remains FINALE-v21 and the original arena remains LIGHT-v8 because the wire state/RPC layout is unchanged.
