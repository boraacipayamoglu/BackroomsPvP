# BackroomsPvP design reference

Updated: 2026-10-22. Based on the supplied project specification. Labels below distinguish confirmed requirements, provisional settings, and decisions still needed.

## Confirmed scope

- Unity 3D/C#, Universal 3D/URP; target PC/Steam.
- Four total players: **one human-controlled monster and three survivors**. AI monsters and PvE are outside scope.
- Initial playable map: simple geometry, three fixed puzzle rooms, an exit and an elevator. Shifting walls are a later feature; general procedural map generation is outside the initial scope.
- Test whether survivors sharing incomplete information under pressure from a human monster creates enjoyable play.
- The first complete playable version needs lobby, role assignment, match start, victory/defeat, results and restart. Those are future work, not capabilities of the current connection test.

The current two-computer test is a technical milestone for connection, ownership and movement. It does not establish a two-player PvP mode. Later support for three to six total players needs separate validation; three total players would mean two survivors and a two-stage puzzle. A second monster is a separate experiment.

## Current implementation boundary

The accepted baseline is a Windows/Apple Silicon Mac, same-LAN host/client scene with basic local controls and server-simulated replicated movement. The user confirmed its connection, ownership, movement and repeatability checks passed on 2026-10-19. **No monster/survivor gameplay role assignment, life-state transitions, attacks or complete PvP match loop are implemented.** A three-room symbol/translation/code-entry exercise is the current puzzle foundation; neutral test characters should not be described as a functioning PvP match.

The voice slice connects the approved recipient policy to microphone push-to-talk, host-filtered audio delivery and playback. Host-only diagnostic profiles supply role/life values; the original LAN scene also uses manual room/area values. The new Room Greybox scene derives room/area from server positions. Diagnostic roles/life are not a gameplay assignment system. The user confirmed the original physical Windows/Mac routing, mute and repeat checks passed on 2026-10-20. See `VoiceAcceptance.md` for that report, `VoiceRouting.md` for the permissions and provisional settings, and `Progress.md` for compilation and automated results.

The flashlight slice adds owner-controlled F toggles and a spotlight following local/replicated aim. Its historical LIGHT-v3 build was Windows-only; the original arena now uses LIGHT-v4 after shared RPC changes. The older Windows/Mac VOICE-v2 builds remain the accepted voice baseline. Every neutral test avatar can use the light. Gameplay role restrictions, batteries and attack effects are not defined by this technical test.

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

The user accepted the changing-key walkthrough on 2026-10-22. SYMBOLS-v10 adds the required microphone-free alternative: a manual pad for up to four characters from 0-9, +, X, = and ?. Nearby and Radio use the existing voice recipient policy and host positions; local mutes cover both voice and received symbols. A temporary four-entry feed expires after 12 seconds and clears on run/room/profile changes or disconnect. The host limits sends to one per second. The sender sees an acceptance echo without learning who heard it. The pad does not inspect clues, translate a key, fill the terminal or automatically relay information. Controls are used with Esc/cursor release and require no microphone. Manual usability acceptance is pending; see `SymbolMessageTestGuide.md`.

Every generated puzzle must be solvable and a problematic mapping reproducible. Random codes alone are not evidence of replayability; changing the symbol order or room layout remains separate work. The key is replicated to clients to render the Room 2 board, so a modified client can inspect it; this slice is not an anti-cheat secrecy mechanism. The current global voice revision clears all temporary symbol feeds/drafts when any player's room/profile changes; finer-grained continuity is deferred.

## Planned life states and combat

The model needs living/free, injured, imprisoned and permanently eliminated survivor states, plus an explicit match outcome. Exact state transitions are not implemented.

Confirmed attack direction: close-range attacks; an unseen successful attack can capture immediately, while a visible attack first injures and a second successful hit captures. Capture confirmation makes its jumpscare unavoidable. Range and cooldown must be configurable. Visibility must use explicit gameplay angle, line of sight and distance, independently of cosmetic camera FOV.

Provisional first-test capture rules from the specification: first capture sends the survivor to a cell after the jumpscare; rescue preserves capture count; second capture permanently eliminates them for that round. Keep these configurable. Injury duration, rescue interaction, post-rescue health and protection against immediate recapture are undecided.

## Progress and failure rules

Confirmed invariant: a valid match state must permit progress or rescue, or lead to an explicit defeat. If no free survivor remains and rescue is impossible, the match ends in defeat. The puzzle must not silently regenerate when player availability changes.

Before the first complete match, define outcomes for a captured sole room occupant, a dead/disconnected information holder, all survivors imprisoned, an inaccessible rescue route, and an unstaffed switch/terminal. Preserving terminal information or reopening access are possible approaches, not confirmed mechanics.

Proposed simplest initial disconnect policy: abort the round on any player disconnect and return remaining players to the lobby with a reason. This is **not implemented or confirmed gameplay**. The current technical test only ends the session when the host stops and allows clients to rejoin the test. Midmatch joining and seamless host migration are outside the initial requirements.

## Deferred systems and settings

These are design references, not work to perform during this task:

- **Voice follow-up:** basic routing is accepted following the user's physical test: living/imprisoned survivors use proximity and adjacent-room radio; the monster hears nearby survivors but cannot transmit or use radio; eliminated players have no normal voice access. Four simultaneous speakers and production audio quality remain later validation. External friend-group voice chat cannot be prevented by these rules.
- **Visibility:** detection angle, required visible duration, flashlight dependency and attack evaluation timing remain unresolved. Test camera turns and latency when implementing combat.
- **Barrier/fuse:** remote survivor switch protects a puzzle area; monster can disable its fuse. Area, effect, active duration, reuse/cooldown and fuse restoration remain unresolved. Test camping at barriers, switches and cells.
- **Shifting walls:** later use a few predefined configurations with occupancy handling and access checks. Preserve routes to required terminals, switches, cells and exits.
- **CCTV:** later eliminated players lose ordinary voice/radio access to the living. Limited warning-light or predefined-sound interactions may use a provisional shared **45-second** team cooldown. Avoid continuous monster tracking and hidden-puzzle disclosure.
- **Voice deception:** later optional replay of a captured player's recent transmitted speech. Require explicit preference, bounded temporary buffering, retention/deletion rules and respect for mute settings. Persistent voice storage is outside scope; a game sound can be a fallback. Basic hearing should start with in-game action sounds, not assumptions about microphone loudness.
- **Escape finale:** later the final code triggers alarms, open routes and faster monster movement. A **60-second** timer is only provisional. Imprisoned-player handling, elevator behavior, individual/team victory and simultaneous exit/timer outcomes remain unresolved. Build a basic exit/result before the enhanced finale.

The deferred visibility, fuse, rescue and exit questions do not block the present LAN movement test. Resolve each before implementing its system. The first complete playable match must not ship with unresolved unwinnable states.
