# Technical decisions

For the current rules, read the [game plan](GamePlan.md). Entries below preserve decisions at their recorded time; later accepted decisions supersede earlier conflicting proposals. Decision 032 records the foundation review and latest journey direction.

Older entries name documents, scripts and evidence files that were removed when the project folder was cleaned on 2026-12-14 (decision 094). Those files are in the Git history at commit `0636af9`.

Updated: 2026-10-20. Networking/Steam sources were checked during the 2026-10-18/19 implementation; flashlight API and installed-package checks are recorded under decision 006.

## 001 - First connection and movement slice

**Status: selected and implemented; Windows-Mac two-computer acceptance confirmed by the user on 2026-10-19.**

Use Unity **6000.6.6f1 (d20c9ac777da)**, URP **17.6.0**, Input System **1.20.0**, Netcode for GameObjects (NGO) **2.13.3**, and Unity Transport **2.6.0**. The project manifest pins the networking versions. Do not upgrade the Editor or unrelated packages for this slice.

The first Windows-Mac test uses two computers on the same LAN, with one player hosting. Clients send input requests; the host simulates movement and replicates transforms. Input and camera control belong only to the local player's object. There is no client prediction or reconciliation in this slice, so client movement includes network and interpolation delay. This is a technical connection test, not a complete two-player PvP mode.

NGO fits the existing GameObject/C# project, provides ownership, RPCs and transform synchronization, and has a Unity-supported transport suitable for the immediate LAN test. NGO 2.13.3 declares minimum Unity 6000.0 and a dependency on Transport 2.6.0. Unity's Editor package listing labels the 2.13 line **pre-release**, while its package manifest and release use the plain version **2.13.3**. This record does not treat that label as a verified-production stability guarantee. NGO 3.1.0 requires Unity 6000.7.0b1 and is unsuitable for the current Editor.

Sources: [NGO 2.13 manual](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/index.html), [2.13.3 manifest](https://raw.githubusercontent.com/Unity-Technologies/com.unity.netcode.gameobjects/v2.13.3/com.unity.netcode.gameobjects/package.json), [Unity 6000.6 package listing](https://docs.unity3d.com/6000.6/Documentation/Manual/com.unity.netcode.gameobjects.html), [NGO releases](https://github.com/Unity-Technologies/com.unity.netcode.gameobjects/releases), [3.1.0 manifest](https://raw.githubusercontent.com/Unity-Technologies/com.unity.netcode.gameobjects/NGOv3.1.0/com.unity.netcode.gameobjects/package.json).

### Authority constraints

- Gate local input by ownership, and validate the RPC sender against the object's owner on the server. Use the current `Rpc` attribute and explicit owner invocation permission.
- Treat movement input as a request. Clamp and validate it, then move at the server's simulation rate; extra packets must not grant extra movement.
- Keep NetworkTransform in server authority mode. Its owner `SetState()` request path also needs rejection/validation; choosing server authority alone does not disable that path.
- Future damage, captures, rescues, puzzle changes and match results require server validation and persistent synchronized state. These systems are not implemented by this slice.

Sources: [RPC permissions](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/message-system/rpc.html), [NetworkTransform](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/components/helper/networktransform.html), [2.13.3 NetworkTransform source](https://raw.githubusercontent.com/Unity-Technologies/com.unity.netcode.gameobjects/v2.13.3/com.unity.netcode.gameobjects/Runtime/Components/NetworkTransform.cs).

## 002 - Steam integration is a separate slice

**Status: proposed route; dependencies not installed; compatibility not verified in this project.**

Keep three responsibilities separate: Steam identity/lobbies/invitations, NGO game-state replication, and the transport carrying gameplay packets through Steam.

The proposed wrapper is **Steamworks.NET 2025.164.1**, the latest release found during research. Its maintainer provides Unity Package Manager installation with a pinned version. The proposed NGO adapter is the community **SteamNetworkingSockets transport 1.0.1**, which uses Steamworks.NET and Steam IDs to address peers. Steam must be initialized before that transport starts.

The adapter is community content, not an official Unity product, and its maintainers do not guarantee compatibility with future NGO releases. Its combination with NGO 2.13.3 and this Unity Editor has **not** been compiled or tested here. Before adopting it, pin an exact adapter commit and perform a separate two-account/two-computer Steam connection test. Steam App ID and test-account access can be resolved then; they do not block this LAN slice. Valve's modern networking APIs provide relay support, but a successful LAN test does not establish Steam or Internet connectivity.

Sources: [Steamworks.NET release](https://github.com/rlabrecque/Steamworks.NET/releases/tag/2025.164.1), [installation](https://steamworks.github.io/installation/), [adapter](https://github.com/Unity-Technologies/multiplayer-community-contributions/tree/main/Transports/com.community.netcode.transport.steamnetworkingsockets), [adapter manifest](https://raw.githubusercontent.com/Unity-Technologies/multiplayer-community-contributions/main/Transports/com.community.netcode.transport.steamnetworkingsockets/package.json), [community maintenance policy](https://github.com/Unity-Technologies/multiplayer-community-contributions#maintenance), [Valve networking](https://partner.steamgames.com/doc/features/multiplayer/networking).

## 003 - Alternative considered

**Status: FishNet considered; not installed.**

FishNet's current manifest reports **4.7.4** and minimum Unity 2021.3. Its documented client prediction and FishySteamworks transport are relevant if responsive Internet movement becomes a near-term requirement. FishySteamworks uses Steamworks.NET. This is a viable alternative, not a claim that its exact package combination has been tested on Unity 6000.6.6f1. The present LAN connection slice does not require a prediction system, so NGO remains the selected foundation.

Sources: [FishNet manifest](https://raw.githubusercontent.com/FirstGearGames/FishNet/main/Assets/FishNet/package.json), [features](https://fish-networking.gitbook.io/docs/overview/readme/features), [FishySteamworks](https://fish-networking.gitbook.io/docs/fishnet-building-blocks/transports/fishysteamworks).

## 004 - Voice follows connection acceptance

**Status: LAN gate passed; prototype permissions approved by the user on 2026-10-19. Recipient policy passed 165 Editor checks and is connected to the push-to-talk audio prototype. Basic physical voice routing accepted on 2026-10-20 following the user's Windows/Mac checklist report.**

The user confirmed that two separate computers connect, ownership is correct, movement is visible both ways and disconnect/rejoin/rehost works. The implemented voice slice uses the approved sender/receiver permission table by room, role and life state. Proximity and radio are separate channels; radio follows adjacent rooms `1 <-> 2 <-> 3`.

The approved prototype rules let living and imprisoned survivors speak/hear through proximity and adjacent-room radio. The monster hears nearby survivors but cannot transmit or use radio; eliminated survivors neither send nor receive normal speech. `VoiceRouting.md` contains the full table and test instructions. The configurable 8-unit proximity default is a provisional test value. The filter is wired into host-side audio forwarding, using server-owned diagnostic profiles and player positions. It does not implement gameplay roles, capture or room assignment.

Use Unity Microphone and uncompressed 16 kHz mono PCM16 over the existing NGO named-message transport for the first LAN audio test. This avoids a new service, account or native codec dependency while testing the approved permission table. Explicit enable plus V/B push-to-talk controls capture/transmission. Playback buffers, stale-revision rejection, sequence validation and a 50-frame/s limit keep the prototype bounded. The host is the trusted relay; this does not hide packets from a modified host. An Opus or Steam Voice codec, echo/noise processing and Internet performance remain separate future decisions. No new packages were added. Both new builds use protocol VOICE-v2 and are incompatible with the earlier movement-only ZIPs.

Steam Voice can capture, compress and decompress speech, but does not deliver it. A codec/capture choice does not solve routing. The application must send audio only to permitted recipients; broadcasting restricted speech and muting it on receiving clients does not enforce the information rule. Voice implementation, Steam integration and Internet transport should remain independently testable.

Source: [Valve Steam Voice documentation](https://partner.steamgames.com/doc/features/voice).

## 005 - Disconnect and unwinnable-state policy

**Current technical test:** host shutdown ends the session with a reason. Clients may reconnect to the test; this is not support for joining an ongoing gameplay match. No host migration is planned.

**Proposed first complete-match policy, not implemented or confirmed:** any player disconnect aborts the round and returns remaining players to the lobby with a clear reason. This deliberately simple proposal avoids inventing task reassignment before the puzzle/life-state rules exist. When the host is lost, each surviving client would return locally. Confirm the gameplay policy before implementing it.

**Confirmed design invariant, not implemented:** if no free survivor remains and rescue is impossible, the round must end in defeat. Every other player-loss state must preserve progress/rescue or produce an explicit result. Detailed triggers and task reassignment remain deferred. Do not silently regenerate an active puzzle.

## 006 - Small Windows flashlight slice

**Status: implemented; local Windows integration results in `Progress.md`; user confirmed F toggling on 2026-10-20 and deferred lighting redesign.**

Reuse the existing `LanPlayer` NetworkBehaviour through a partial class rather than adding another networked prefab component. F sends an owner-permitted reliable toggle RPC; the host owns the persistent boolean state so late joiners receive the current value. Add finite, clamped vertical aim to the existing movement input and replicate it with server write permission. The existing NetworkTransform supplies yaw. Local aim is immediate; remote pitch is smoothed. A new player starts off; another player's join does not reset existing lights.

Create a runtime URP spotlight per avatar. The existing PC render pipeline already supports additional per-pixel lights and shadows; no rendering package or pipeline setting changes are needed. Defaults are range 18, intensity 60 and 50-degree outer angle. The intensity was increased after inspecting an initial off/on render pair. These are provisional visual settings, not battery or combat rules. Neutral diagnostic avatars all receive a light; monster/survivor gameplay role restrictions remain separate.

Use protocol `BackroomsPvP-LAN-LIGHT-v3` because the player input and synchronized-state layout changed. Preserve the accepted VOICE-v2 builds; they are not compatible with the new build. Per the user's explicit preference, make only a Windows build now. Check local presentation in one instance and replication in local host/client processes. Do not require two physical computers for unrelated local behavior or produce Mac builds without a planned Mac test.

Sources checked 2026-10-20: [Unity Light API](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Light.html), [URP render requests](https://docs.unity3d.com/6000.6/Documentation/Manual/urp/User-Render-Requests.html), and the installed NGO 2.13.3 NetworkVariable documentation/RPC source and URP 17.6.0 render-request source. No version changes.

## 007 - Fixed rooms and automatic acoustic areas

**Status: implemented in a separate Room Greybox scene; user reported functional acceptance on 2026-10-21. Host smoothness is a separate open investigation.**

Use three connected 10-by-10-unit rooms as a small spatial test. Preserve the original LAN arena and its diagnostic voice fixtures. All neutral avatars initially spawn in Room 1; there is no gameplay role distribution yet. Doorways are 3 units wide and 2.5 units high. The map is an open-roof greybox, with no puzzles, elevator, exit logic or shifting walls.

The host derives room and acoustic area from the feet position of its server-simulated player. Use exactly one area per room for now, changing at the doorway center plane. At x=-5 a player enters Room 2; at x=5 they enter Room 3. Invalid/nonfinite/out-of-bounds positions and unavailable players use room 0/area -1 and cannot use ordinary voice. The room scene ignores manual room/area arguments, while role/life controls remain diagnostics. This does not change the approved speaking/hearing permissions or implement realistic sound propagation.

Refresh assignments before routing audio as well as each frame. Publish only changed room state, advance the voice-state revision and clear queued speech when an assignment changes. A transition can briefly interrupt voice; network transit still delays remote playback updates. Use ROOMS-v4 for this scene so older arena builds cannot accidentally join a different map. The original arena retains LIGHT-v3 and its existing packet format/diagnostic behavior. No package versions change.

Validate the layout with Editor boundary/geometry checks, a two-process room/routing/reconnect test, and the original-scene regressions for shared changes. Ask the user only for a one-instance navigation/label check at this step. No Mac build or new physical two-computer test is needed now. Keep the flashlight behavior unchanged; a runtime audio-buffer field is explicitly non-serialized to address the Unity analyzer warning found during compilation.

## 008 - Host camera interpolation and frame diagnostics

**Status: implemented and user accepted smoothing ON on 2026-10-21. Numerical FPS improvement is not claimed.**

The user reports that the standalone host feels less smooth than a joining standalone client on the same PC. Both use development builds. Inspection found the host camera following the unsmoothed 50 Hz authoritative position while joining clients already use NGO interpolation. This explains a possible motion-cadence difference; the user's original frame times were not measured.

Interpolate only the owning host's displayed camera position between its two latest physics positions, with one fixed step (20 ms) of presentation delay. Keep immediate mouse-look and authoritative movement, collisions and room/voice locations. Do not add a second interpolation layer to joining clients or increase the physics tick rate. Do not extrapolate beyond the latest simulated position. Reset history at spawn, external repositioning and discontinuities. Keep the local flashlight origin with the displayed camera; defer other lighting changes.

Add an elapsed-frame FPS/average/worst-ms panel and a development F8 comparison toggle. Do not change VSync, frame caps or quality settings in this slice: those would confound the comparison. The opt-in automated probe alone requests 144 FPS. The room protocol remains ROOMS-v4 because packet formats, simulation and geometry are unchanged; the presentation build is labeled VIEW-v1 in the panel. Test locally on Windows and request only a short single-instance comparison from the user.

Sources checked 2026-10-21: [Unity fixedTimeAsDouble](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Time-fixedTimeAsDouble.html), [Unity interpolation timing](https://docs.unity3d.com/6000.6/Documentation/Manual/rigidbody-interpolation.html), and the installed NGO 2.13.3 `NetworkTransform.OnUpdate` authority guard. The controller is a CharacterController; this implements camera presentation interpolation directly rather than enabling Rigidbody interpolation.

## 009 - A server-validated test panel before puzzle terminals

**Status: implemented as a small interaction foundation; manual E/prompt acceptance pending.**

Add one blue wall panel beside the first doorway, facing Room 1, without replacing the existing room geometry. E toggles a host-owned NetworkVariable; its text and colored indicator reflect that state. All current neutral test avatars may use it. Do not infer puzzle access permissions from the voice diagnostic role/life profiles or implement room allocation, codes, rewards or match outcomes yet.

Send an owner-permitted player RPC with a NetworkObjectReference and finite/clamped-range aim angles. The server derives the eye origin from its own player position and requires the first raycast hit within 2.5 units to be the requested panel. Reject wrong target types, invalid aim and non-owner senders; rate-limit each player's requests to one every 0.35 seconds. These are provisional interaction settings, not attack/visibility rules. A client cannot supply the authoritative origin or set the panel state directly.

Use a persistent replicated boolean so late join/rejoin sees current state; starting a new host session resets OFF. Simultaneous accepted presses are sequential toggles. The test panel is deliberately simple; the later communication puzzle still needs survivor distribution/access/player-loss decisions and a non-microphone alternative.

Bump the room protocol to INTERACT-v5 because the scene now includes a network object. Keep the original arena separate. Preserve the accepted host smoothing default and defer lighting redesign. Verify this step with local Windows processes and ask only for the one-instance E/prompt/indicator check. No Mac build is planned.

Sources checked 2026-10-21: [Unity Physics.Raycast](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.Raycast.html), [NGO 2.13 NetworkObjectReference](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkObjectReference.html), and the installed NGO RPC/NetworkVariable implementation. Scene-object restart and late-join behavior are runtime acceptance checks, not inferred from documentation alone.

## 010 - Fixed Room 3 code submission before exit unlocking

**Status: implemented; physical input acceptance pending.** The user accepted both clue boards and approved proceeding. Preserve their provisional open room access, no assigned stations and station takeover rules. Keep a fixed four-digit answer for this exercise, with no penalty for incorrect guesses. Do not implement randomized rounds, role/life access restrictions, exit unlocking or match outcomes yet.

Aim at the terminal to type four digits locally, use Backspace to edit and E to submit. Leaving the target/reach, Escape or losing focus clears only the unfinished local entry. The owner's player sends a bounded FixedString32Bytes and target reference through an owner-permitted RPC. Reuse the interaction's server-derived origin, first-hit raycast, finite aim checks and cooldown. The server validates the target type, four ASCII digits and fixed answer. A server-write NetworkVariable latches success until a new host session; wrong/repeated guesses cannot clear it. A server-only owner-targeted RPC returns private feedback. Late join/rejoin receives the solved state without any player's unfinished digits.

Room protocol CODE-v6 rejects older scene clients. Keep testing Editor-first for the user, and use a local Windows build only for the automated network fixture. No new downloadable package or Mac build is required. Acceptance still needs physical typing, Backspace, aim/cursor behavior and visible feedback.

Sources checked 2026-10-21: [NGO RpcAttribute](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.RpcAttribute.html) and [Input System ButtonControl](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/api/UnityEngine.InputSystem.Controls.ButtonControl.html). Verified the pinned NGO 2.13.3 permission enum and Input System 1.20.0 button implementation locally; the online Input System 1.20 docs currently serve 1.20.1. No package version was changed.

## 011 - An exit gate derived from the accepted terminal state

**Status: implemented; generally accepted in the combined walkthrough on 2026-10-22.** The user accepted the code-terminal test and authorized the next step. Add a simple gate in Room 3's east wall. The existing server-owned solved state opens it automatically on every peer. Do not add a second unlock state or a client unlock command. A small local state-change event also covers spawn/despawn, so join/rejoin and new-session reset can apply the same visuals and collider state. The leaf disappears instantly; animation/audio are deferred.

Replace only the original east wall with side sections and a lintel, retaining the original object inactive for reference. The setup refuses to replace a wall whose known transform was edited. Add a bounded floor/landing beyond the gate so walking through cannot fall out of the greybox. Do not rebuild unrelated room geometry. The landing remains outside the existing acoustic map; normal voice there is unavailable until a later decision. No victory trigger, role gate, timer or elevator is implied. Starting a new hosted session respawns players in Room 1 and restores a locked exit; no in-round closing is introduced.

Use protocol EXIT-v7 to reject peers with older collision geometry. Verify closed/open movement and reconnect/reset with local processes and give the user an Editor-first walkthrough. No Mac build or downloadable package is required.

Sources checked 2026-10-21: [Unity GameObject.SetActive](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/GameObject.SetActive.html) and [NGO 2.13 NetworkVariable](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkVariable-1.html). Runtime verification, rather than these API descriptions alone, establishes actual collision and join/reset behavior.

## 012 - Temporary shared completion and in-session restart

**Status: implemented; generally accepted on 2026-10-22.** The user initially deferred the manual exit check, explicitly authorized continuing, and chose the first player reaching the exit to finish this test. They subsequently reported that the combined walkthrough works. This is a neutral-avatar prototype rule, not a survivor/monster victory decision.

The host checks authoritative feet inside the bounded landing (x 16.5 to 19.3, |z| at most 1.5, y -0.15 to 0.5), only while the terminal is solved and its gate is open. A server-write run stamp encodes running (even) or completed (odd), advancing at both finish and restart. Every gameplay RPC carries the stamp; completion denies gameplay and a restart rejects delayed requests from the prior run. Private terminal feedback also carries a stamp to prevent an old reply appearing in the new run. Original-arena players use stamp zero because that scene has no run controller.

Host restart teleports the existing connected player objects to their reserved Room 1 slots before closing the gate, clears authoritative motion/interaction cooldown and local input/draft/feedback/look state, then resets the terminal and panel. The gate continues to derive its state from the terminal, without a second replicated unlock flag. Connections, ownership, light on/off choices, voice diagnostics and mutes are retained. Completion releases the cursor; both peers display the result, and only the host gets the restart control. Final victory, defeat, roles, timers, elevator and lobby remain later work.

Use room protocol RUN-v8 and original-arena protocol LIGHT-v4: the common player RPC signatures changed, so old binaries must be rejected in both scenes. Build Windows locally for networking checks; do not prepare a download or Mac build for this slice. The development-only Exit fixture suppresses automatic completion to retain its collision/end-wall regression; the separate Run fixture exercises real completion, two restarts, frozen and stale requests, reconnect and preserved identities. Its synthetic checks cannot establish button readability, cursor usability or physical keyboard acceptance.

Source checked 2026-10-22: [NGO 2.13 NetworkTransform.Teleport](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.Components.NetworkTransform.html), also inspected in the pinned local NGO 2.13.3 source. Use the authoritative teleport API so interpolation resets, rather than moving an owner client locally. Independent scene state and teleport messages can briefly arrive at different times on a client; server validation governs accepted actions throughout the reset.

## 013 - Vary the translation mapping while preserving the accepted puzzle loop

**Status: implemented; user accepted the supplied check on 2026-10-22.** After accepting the shared exit/restart test, the user authorized the next step. Variable mappings are already part of Stage 3. Keep Room 1's + X = + sequence and enumerate the 720 ordered selections of three distinct digits from 0 through 9. The variant ID deterministically yields both the Room 2 key and Room 3 answer. Leading zeros are valid, and 0000 is always wrong. This is a small mapping variation, not a new puzzle mechanic or demonstrated replayability.

Store the ID and solved flag together in a server-write ushort NetworkVariable on the existing terminal. One value prevents a new ID being paired with a previous puzzle's solved flag. Update the existing Room 2 TextMesh from that state on spawn/change; keep its depth shader and geometry. Clients submit through the existing owner/range/line-of-sight/cooldown/run-stamp validation. Reconnect reads the current mapping and progress; it never generates a puzzle. Host restart chooses a different ID and clears solved state, preserving the existing finish/reset ordering.

The host selects uniformly among variants except the immediately preceding ID, without resetting Unity's global random seed. A debug-only `-puzzleId N` argument fixes initial hosting to a reported ID for reproduction; restart still varies it. No puzzle ID or complete answer is added to ordinary player UI. Puzzle data is available to modified clients; server validation does not hide replicated clues. Protocol PUZZLE-v9 rejects old room terminal serialization. The original arena remains LIGHT-v4 because its networked layout and player RPC signatures are unchanged by this slice.

Verify all variants exhaustively against independently parsed clue text, then use the real networking fixtures to solve a leading-zero example, preserve mappings through reconnect, change them on restart/rehost, and reject both old answers and stale requests. Normal users test the changed clue flow in one Editor instance. No Mac/download package is needed.

Sources checked 2026-10-22: [NGO 2.13 NetworkVariable](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkVariable-1.html) and [Unity 6.6 Random.Range](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Random.Range.html). Package versions remain pinned; compilation and runtime tests are recorded separately in `Progress.md`.

## 014 - Manual symbol messages using the existing voice permissions

**Status: implemented; user confirmed it works on 2026-10-23. Later retained only as a technical tool; see decision 017.** The user accepted the variable-puzzle check and authorized continuing. Stage 3 already requires a microphone-free alternative. Add a button pad for one to four characters from `0123456789+X=?`, with a Nearby/Radio choice. The player must read, translate and enter information themselves. No board lookup, automatic answer assembly, terminal fill or room-to-room relay is included.

Reuse the approved voice policy and host-authoritative positions/profiles: Nearby within 8 units in the same acoustic area; Radio between adjacent rooms only; free/imprisoned survivors transmit; monsters only receive nearby survivors; eliminated/outside-map players have no access. Existing local mutes also suppress received symbols. Profiles remain diagnostics. This does not define real capture or role assignment.

Use separate NGO named messages with ReliableSequenced delivery because these are occasional deliberate inputs. The bounded 18-byte payload carries run stamp, voice revision, sender sequence, channel, length and four character bytes. Transport supplies sender identity; no claimed role/position is trusted. Only the host selects recipients and adds the sender ID to the downstream message. Permit at most one accepted message per sender per second, reject old sequence/stamp/revision, and admit downstream only from the server. Self echo confirms acceptance, without revealing listeners or delivery counts.

The temporary feed has at most four entries, each lasting 12 seconds; no history is replayed to newcomers or persisted. Clear feed/draft on run change, disconnect, mute change and any authoritative room/profile revision. This conservative global revision rule can clear another player's draft when someone crosses a doorway; per-listener continuity is deferred. Inputs are disabled after completion and for forbidden diagnostic profiles. A rejected request requires the player to recompose; there is no retry queue.

The room protocol becomes SYMBOLS-v10 to require matching messaging capabilities. No network object, prefab/scene geometry or package is added. The original arena remains LIGHT-v4 with no symbol UI/handlers. Verify bounded payloads and actual local host/client filtering, then ask for a short Editor control/readability check. No Mac build or downloadable package is needed.

Sources checked 2026-10-22: [NGO 2.13 CustomMessagingManager](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.CustomMessagingManager.html) and [NetworkDelivery](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkDelivery.html). Installed NGO remains 2.13.3; actual compile/runtime evidence is recorded separately.

## 015 - Optional four-player lobby with random roles

**User decision, 2026-10-23:** in the proposed exact-four/start and disconnect-to-lobby rules, the user chose **"Choose the monster randomly instead"** of host selection. Use one random connected player as monster and the other three as survivors on each host start. Repeats are valid. The user deferred symbol-pad manual acceptance and authorized continuing; it remains pending.

Keep the accepted neutral puzzle test behind Host and add Host PvP as a separate session mode in the same room scene. Clients adopt the host's replicated mode. The server writes one roster/phase/role/round/reason snapshot on the existing RoomTestRun NetworkBehaviour. Four unique ready players are required; readiness comes from completed connection callbacks and a spawned player, not merely an entry in ConnectedClients. The host alone starts/ends a role round, and connection approval rejects both capacity overflow and joins while running. State is current-state replication, so a lobby rejoin receives the roster/reason.

In the lobby, pause movement, puzzle input and normal in-game voice/symbols. During the role fixture, movement belongs to each player's owner; server roles drive voice/symbol recipients and survivor-only panel/code requests. Diagnostic role/life setters cannot override a PvP assignment. All players are Free until capture is implemented, and both retain the prototype flashlight. Clear queued communication on phase/role changes. Existing run stamps reject stale gameplay/symbol requests across stop/start.

A non-host participant disconnect ends the running role fixture without a winner and displays the departed player ID to the remaining lobby. Preserve puzzle state until an explicit new start, which resets the world and generates the new puzzle. Host loss ends the session with the existing connection explanation; no migration. The host-end button is the only deliberate completion for this slice. The existing neutral landing-completion rule remains in technical mode; final PvP victory is deferred.

Use room protocol LOBBY-v11 because RoomTestRun's network layout changed. No new scene, network object, Inspector setup or package is required. Original-arena LIGHT-v4 remains compatible. Validate all four possible monster selections in Editor checks and run four actual local processes, with extra clients for rejection checks. This does not establish human four-player playability or a complete match. Captured/eliminated-player progress and rescue outcomes still require their own implementation.

Sources checked 2026-10-23: [NGO 2.13 NetworkVariable](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkVariable-1.html) and [NetworkManager connection callbacks](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkManager.html). NGO remains 2.13.3. Existing callback hooks are retained; official documentation recommends OnConnectionEvent for future migration. Installed connection/scene synchronization code and runtime checks informed the readiness gate.

## Verification boundary

### Apple Silicon test client (2026-10-19)

**Selected by the user:** the available second computer is a Mac, and Apple Silicon support alone is sufficient. Add an ARM64 macOS development build of the existing LAN slice; do not add Intel/universal output or change gameplay scope. Use the matching Unity 6000.6.6f1 Mac Mono module and keep the existing Windows x64 host build. No Unity installation is required on the receiving Mac.

Unity documents building macOS players on Windows. Unity 6.6's Mac architecture setting is `UnityEditor.OSXStandalone.UserBuildSettings.architecture`; this build selects `OSArchitecture.ARM64`. `PlayerSettings.SetArchitecture` is not the current Mac API. The optional module is resolved when the build method runs so the project can still compile on Windows-only Editor installations. Preserve app contents and Unix executable permissions during transfer. Finder launch, per-app security prompts, local-network permission and cross-platform networking remain runtime acceptance checks.

Sources: [Unity macOS build workflow](https://docs.unity3d.com/6000.6/Documentation/Manual/macos-building.html), [Unity 6.6 architecture API](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/osxstandalone/userbuildsettings/architecture), [Unity CLI reference](https://docs.unity.com/en-us/unity-cli/unity-cli-reference).

Package metadata and documentation checks are separate from compilation and runtime testing. See `Progress.md`, `TestGuide.md`, `VoiceTestGuide.md` and `VoiceAcceptance.md` for evidence. The user confirmed physical Windows-Mac movement acceptance on 2026-10-19 and basic voice routing, mute and repeat acceptance on 2026-10-20. These user-performed results are distinct from local synthetic checks. Steam, four-player gameplay, Internet latency and security acceptance have not passed by implication.

## 016 - Validate attack outcomes before adding damage or capture

**User-approved provisional rules, 2026-10-23:** left click, 2 m reach, 1-second cooldown; a fixed 100-degree survivor viewing cone plus clear line of sight at server processing time, no hold time and no flashlight requirement. The user accepted an outcome-only slice before injury/cells/rescue. They also proposed a future monster visible only with a flashlight. Record that variant without implementing it or changing the current type.

Extend the existing LanPlayer partial class with an owner-permitted attack request. The client supplies yaw/pitch and run stamp only. Server role, ownership, active-round, finite-value, reach, first-hit collider and cooldown validation determine the target. Measure reach eye to eye so capsule radius does not extend the promised 2 m. Misses consume cooldown. A straight ray selects the first collider; there is no aim assist or sweep. Survivor visibility uses latest server-accepted yaw/pitch and an eye-to-eye ray, with a 50-degree half-angle independent of camera FOV. No duration threshold, client visibility claim, rewind or latency compensation is introduced.

Only the attacking owner and hit survivor receive temporary feedback; a miss is private to the attacker. Feedback and requests carry the run stamp, and local feedback/cooldowns reset on new rounds. A mouse-capture click cannot also swing; held buttons do not repeat. No replicated health/life state is added, and hits do not alter movement, puzzle or voice permissions. The host still ends the role test; damage/capture/rescue and final win rules remain later slices.

Use ATTACK-v12 in the room scene and LIGHT-v5 in the original arena because the shared player RPC list changed. No new scene component or package is needed. Serialize the three approved attack defaults on the existing player prefab; no manual Inspector action is required. Development-only fixture controls select host and remote monster paths reproducibly; the regular lobby still randomly selects exactly one of four ready players. Validate geometry boundaries and actual multi-process routing separately from human clicking/readability and latency fairness.

Sources checked 2026-10-23: [Unity 6.6 Physics.Raycast](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.Raycast.html) and [NGO 2.13 RpcAttribute](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.RpcAttribute.html). Physics and network integration results, not these references alone, establish the tested behavior.

## 017 - Friends using microphones; symbol pad retained only for technical testing

**User direction, 2026-10-23:** after confirming that symbols work, the user said they want every player to use a microphone and the game to be played with friends, referencing Big Walk. This supersedes the original production requirement for a microphone-free message interface. Do not claim that inspiration establishes any specific Big Walk mechanic.

Hide both the symbol pad and its recent-message feed throughout Host PvP, including its waiting lobby. Retain the tested tool in ordinary Host for diagnostic use. Existing internal routing/test hooks remain; normal PvP exposes no symbol-message interface. Keep the V nearby/B radio microphone flow. This is a UI/design-direction change, not microphone hardware enforcement, voice activation or a new Steam/friend-invitation feature. Microphone setup/availability and clarity need their own small follow-up; no silent microphone capture is introduced.

## 018 - Persistent injury and a two-second rescue hold

**User decisions, 2026-10-23:** accept injury persisting until capture/rescue or round restart, without automatic healing or movement-speed penalty. Select **"Use a 2-second E hold for rescue"** instead of the proposed instant press. Retain the proposed Room 1 holding spots, 2.5 m clear line of sight, full-health rescue with three seconds of protection, second-capture elimination and monster win when no survivor remains free. Defer jumpscare visuals/audio. Permission to continue does not mark the earlier physical attack walkthrough as passed.

Extend the existing player NetworkBehaviour with one server-written life snapshot (condition, capture count, epoch, protection expiry). Healthy and injured both count as free. A seen hit injures healthy survivors; a further hit or any unseen hit captures. Server time drives protection. Each life transition invalidates earlier input and pending code replies. Round stamps continue to reject earlier-round work. No new package, network prefab or scene component is required.

Rescue requests travel with the owner's existing 30 Hz input, carrying the observed prisoner's network ID and life epoch. Server physics validates free-survivor role, prisoner role/state, target epoch, eye distance, first-hit collider and continuously held input. A hold starts on the server and completes after two seconds; clients never supply elapsed time. Missing input for over the existing 0.25-second input timeout cancels it. Release, invalid aim/range or a life change also cancels. Each rescuer has independent progress; holds do not combine. An owner-readable start time supplies the HUD progress. A client query capsule enables local E aiming because its authoritative CharacterController remains disabled.

Three non-colliding floor markers and copied depth-tested labels are created at runtime in PvP, using existing scene materials. First capture teleports to the player's allocated spot, away from doors and puzzle boards. Prisoners retain look/flashlight/voice but lose movement and puzzle/rescue input. Rescue leaves them at that spot so they can walk out while protected. Eliminated bodies/colliders and flashlight are disabled; the owner has a stationary camera and no normal voice. This is not the planned CCTV spectator system. Voice profiles now follow real life states; ordinary Host's diagnostic profiles remain available.

When all three survivors are unavailable, return to the connected lobby with a monster-win reason. Preserve the puzzle on capture/rescue and on return to the lobby. A deliberate new start resets life, counts, immunity and world state. Disconnect remains a separate no-winner interruption; survivor escape victory is deferred. Use CAPTURE-v13 for rooms and LIGHT-v6 for the original arena, since shared player state and RPC signatures changed.

Official references verified 2026-10-23: [NGO 2.13 NetworkVariable](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkVariable-1.html) for read/write permissions and synchronized values, and [Unity 6.6 Physics.Raycast](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.Raycast.html) for first-hit physics queries. Actual compile/runtime evidence is recorded separately in `Progress.md` and `Verification/CaptureEvidence.txt`.

## 019 - All remaining free survivors gather at the exit

**User decision, 2026-10-23; clarified and implemented by 2026-10-24:** choose every remaining free survivor reaching the exit, rather than a first-arrival win. A survivor dying on the way must not block a win for the remaining free teammates already at the exit. Healthy and injured count as free; imprisoned/eliminated players do not. Require a solved terminal, open gate and all free survivors on the existing bounded landing together. There must be at least one free survivor; zero free survivors remains a monster win. Arrival does not bank an individual escape or grant immunity.

The server checks current positions each frame and immediately after a capture/elimination. It requires all four original round members to remain connected, ready and spawned, so a disconnect cannot reduce the count into an escape victory. The existing disconnect callback instead interrupts without a winner. Current server processing order determines close arrival/attack races; no latency rewind is introduced.

Add SurvivorsWon to the existing replicated lobby result and reuse the connected-lobby/host-start reset path. Keep neutral Host first-arrival completion unchanged. Extract the same landing bounds into EscapeRules for both paths. Use room protocol ESCAPE-v14 to reject older room behavior; the original arena stays LIGHT-v6 because no shared network fields or RPC signatures changed. No scene, prefab, package or Inspector edits are needed.

Validate landing boundaries and count outcomes, then exercise real four-process connections, owner movement, attack/capture/elimination, held rescue, reset and disconnect. Fixture teleports and direct terminal setup isolate scenarios; they do not establish human controls/readability or a full four-friend match. The elevator, timer, alarms, faster monster, CCTV and jumpscares remain outside this step.

## 020 - Local microphone preflight before random roles

The friends-using-microphones direction needs a simple local check before starting. Allow explicit capture in the PvP lobby for a live input meter, with all lobby transmission denied. During a round retain survivor/prisoner eligibility and monster/eliminated restrictions. Separate capture eligibility from transmit eligibility; use current replicated role/life for capture so delayed voice-profile updates do not unnecessarily stop lobby setup on role assignment. Device refresh/change stops capture, and focus loss/disconnect still require explicit re-enabling. No mic or readiness data is sent to other players and start is not gated.

Process input for the local meter even without push-to-talk, encoding/sending only for an allowed active channel. Channel transitions discard previously captured samples. Synthetic frame checks exercise the same processing path in the lobby, idle, imprisoned and eliminated conditions, without opening hardware. Existing four-player capture and escape tests cover the resulting state transitions. Room/original protocols remain ESCAPE-v14/LIGHT-v6 because no wire layout or networking capability changed.

Unity 6.6 references checked 2026-10-24: [Microphone.GetPosition](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Microphone.GetPosition.html) reports the recording position; [AudioClip.GetData](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AudioClip.GetData.html) reads interleaved samples using a frame offset. Hardware permission and audible delivery remain manual checks.

## 021 - Timed slow zone with a breakable and repairable fuse

**User approved 2026-10-24:** a marked Room 3 terminal zone halves monster speed for eight seconds, activated by a separate Room 1 switch with a twenty-second cooldown. The monster attacks a Room 2 fuse; a survivor holds E for two seconds to repair. Use a non-colliding floor mark, preserving routes and existing clue/test-panel positions. The cooldown starts at activation, persists across fuse break/repair and resets on a new round. Repair restores an intact idle fuse without auto-activation. These are provisional test settings centralized in DefenseState.

Store Broken, ActiveUntil, ReadyAt and Epoch in one server-written NetworkVariable on the existing RoomTestRun. Require a running PvP round. Server fixed-step movement derives the half-speed multiplier from role, feet inside the bounds and current server time; no client-selected speed or trigger-enter/exit message is trusted. Rendering derives from the same snapshot. Ended rounds have no effect even if an old timestamp remains.

Reuse existing owner input RPCs: E press targets the run NetworkObject but server first-hit physics must identify its actual switch; held repair uses the existing held-target ID/epoch and owner-only progress. An authenticated free survivor, current round/life/fuse epoch, range, sight and continuous input are required. Attack first-hit physics can break only the current run's fuse, using the same monster role, reach, aim and cooldown validation. Repair cannot combine between players. A life transition and new-round stamps invalidate pending holds/actions.

Use DEFENSE-v15 because RoomTestRun's replicated layout changes. Original-arena LIGHT-v6 stays unchanged: shared player fields/RPC signatures did not change, and that scene has no RoomTestRun. No package, network prefab, scene regeneration or Inspector action is required. Build and real-process tests are evidence; human readability and camping balance remain separate.

Official references checked 2026-10-24: [NGO 2.13 NetworkVariable](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkVariable-1.html) and [NetworkManager.ServerTime](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkManager.html#Unity_Netcode_NetworkManager_ServerTime). The project remains on NGO 2.13.3.

## 022 - Make deferred playtests easier to repeat in the Editor

The user deferred the microphone/defense human tests, authorized continuing and requested a reminder after completion. They explicitly chose to leave jumpscares for later. Add an Editor-only local-client launcher to support the pending playtests while retaining current gameplay rules and DEFENSE-v15/LIGHT-v6.

The user starts Host PvP in Play mode. At a ready 1/4 lobby, the menu launches three real Windows clients for localhost using the host transport's actual port. The host starts the round normally; random assignment remains unchanged. Track only child processes created by the launcher and close those on the Stop command, Play-mode exit, assembly reload or Editor exit. Do not terminate unrelated windows or the Editor. Refuse duplicate batches and nonempty/running lobbies.

Write a receipt alongside each room build with Unity/protocol, authoring source inputs and finished runtime assembly hash. Canonical project-relative paths and per-file hashes cover saved runtime/assets, pinned packages and relevant settings; Editor-only scripts are excluded. Check the receipt before launching, with an actionable rebuild message on mismatch. This detects ordinary stale local builds; it is not an anti-tamper guarantee or a check of unsaved live Inspector values.

During validation, a fresh session exposed that Input System temporarily adds `InputSystem_Actions` to PlayerSettings.preloadedAssets during the build and restores it afterward. Capture authoring inputs before BuildPlayer, then hash the finished assembly afterward. Verify the receipt in a fresh session after those callbacks restore settings. Keep settings checks rather than ignoring the entire PlayerSettings file. The pinned Input System 1.20.0 `Editor/Internal/BuildProviderHelpers.cs` confirms the add/remove behavior.

Ten receipt cases include a real temporary filesystem change and restored-state check. The process integration uses the same launcher for three actual clients plus a standalone test host, running the existing twelve-phase lobby fixture. A separate cleanup test starts two fixture-owned processes, verifies only the tracked one is stopped, then closes its sentinel explicitly. Clicking the menu with the Editor itself hosting remains a manual UI check. No additional gameplay, floor transition, jumpscare, package or Mac build is included.

## 023 - View-only CCTV after elimination

**User approved 2026-10-24:** three fixed doorway views selected with 1–3, normal voice/audio unavailable, and clue/terminal information hidden. Warning lights and other interactions come later. Preserve the explicit deferral of jumpscares and human mic/defense acceptance.

Derive eligibility locally from the existing server-owned phase, role and life snapshot; do not add a free-camera or spectator RPC. Reuse the owner camera and keep the networked body untouched. Camera poses, 50-degree field of view and 12 m clipping range are fixed. Select only indices 0–2. Hide the normal voice diagnostic location panel for this state. Existing gameplay/voice guards continue to reject dead-player requests.

Reserve previously empty project layer 30 as CCTVHidden. Gather the two existing clue boards and terminal renderers; assign their layer and disable private shadows while hosted, saving prior values for despawn. Live cameras retain that layer; the CCTV culling mask excludes it, without changing physics ray masks. Missing layer/clue wiring yields no feed. Normal-client rendering/UI is filtered; replicated clues remain inspectable by a modified client. No anti-cheat secrecy claim is made.

Preserve the prior master volume and camera settings before entering CCTV, mute local game audio, then restore at round end/reset or despawn/destruction. Keep the single owner listener enabled to avoid introducing extra/missing-listener behavior. No voice or physical microphone policy is relaxed. Original-arena LIGHT-v6 remains compatible because no shared network field or RPC changed; rooms move to CCTV-v16 for the new capability.

Validate the owner/life matrix and camera bounds, then use actual capture/rescue/elimination on client and host peers. Controlled render comparisons must prove each private display disappears as completely as disabling its renderers, while normal live rendering retains it. Menu readability, viewing feel, actual audible restoration and active-CCTV shutdown remain human checks.

Official Unity 6.6 references checked 2026-10-24: [Camera.cullingMask](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Camera-cullingMask.html) for selective layer rendering, and [AudioListener](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AudioListener.html) for the single-listener model and global volume. Actual compiler, network and rendered results are recorded separately.


## 024 - A manually triggered CCTV warning with a shared server cooldown

**User approved 2026-10-24:** eliminated survivors press R or a button to flash a yellow lamp in the selected camera's room for three seconds. Anyone, including the monster, can see it. Use one shared 45-second cooldown, reset each round, with no sound or automatic tracking. Two flashes per second and fixed doorway bulbs are presentation defaults for this prototype.

Reuse the owning LanPlayer for an owner-permitted RPC carrying camera index, round stamp and life epoch. The server validates sender ID, current generations, running round, survivor/eliminated life state, feed privacy readiness and camera bounds. One server-written CctvWarningState on the existing run owns destination, effect expiry, ready time and activation count. Server time decides both timers; local selection, repeat requests and other teammates cannot reset or extend them. Render from the shared snapshot, suppressing the effect outside running rounds. New-round/world reset clears it; despawn destroys the local lamps/material.

Three non-colliding emissive bulbs with yellow local point lights sit beside the corresponding room doorways. They add no AudioSource and do not relax normal CCTV microphone, radio, audio or puzzle-redaction restrictions. The CCTV panel offers a ready/remaining-time indication and a warning button. There is no recipient-specific monster notification, tracking marker, warning sound, fuse dependency or new win condition.

Bump the room protocol to WARNING-v17 for the new run layout and RPC. The player RPC also exists in the original arena assembly, so bump its compatibility to LIGHT-v7 and compile/check that Windows client too. No package, prefab or saved-scene change is needed. Verify malformed/stale requests while ready, duplicate triggers, two actual eliminated teammates, full cooldown waits, all three room lamps and connected/new-session reset. Preserve human controls/readability/usefulness as pending.

Official references checked 2026-10-24: [NGO 2.13.3 RpcAttribute](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.RpcAttribute.html) for invocation permissions and [Unity 6.6 Light](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Light.html) for local light presentation. Compilation and real network/render checks are separate evidence.


## 025 - World station for survivors; first-person spectating after elimination

**User direction, 2026-10-24:** after accepting the electrical defense, launcher, local mic test, CCTV and lamp, Bora moved CCTV to a survivor-operated world station and prohibited eliminated-player use. Security-card permissions to control doors or traps are deferred. They requested eliminated-player spectating of survivors and the monster, choosing first-person views. Keep the previous eliminated-player voice/game-audio restrictions and puzzle redaction. Maintain `DeferredFeatures.md` for later requests.

Provide a single Room 1 console with E entry, E/Esc/button exit and one free survivor at a time. Reuse the first-hit interaction RPC for server-validated role/life, 2.5 m reach and sight; snapshot the operator plus a lease epoch on the run. Freeze authoritative movement while occupied and reject puzzle/held-rescue input. A successful hit releases the operator before applying existing injury/capture. Align physical yaw/pitch with validated entry aim; the camera feed does not change the server's physical viewing-cone rule. Clear occupancy on invalid range/state, disconnect, ended/new rounds and despawn. Warning requests carry the lease epoch as well as existing round/life generations. No card/inventory/door/trap implementation is introduced.

Separate live station audio from the remote camera: disable its camera listener and enable one local anchor at the operator's physical eye position. Keep living voice permissions and explicit mic activation; allow focused V/B PTT while station GUI is open. Spectators retain the normal camera listener with saved master volume set to zero. A target's mesh is locally suppressed with forceRenderingOff, preserving enabled/life/collider state; restore the actual previous flag on target switch, exit, reset or destruction. Eye position and replicated yaw/pitch determine the first-person camera. Target selection is local and allowed only for an owning eliminated survivor in a running round.

The station and spectator views reuse the existing owner camera, apply the same clue/terminal culling, and hide diagnostic locations. Spectating a station operator follows the character's physical viewpoint; it grants no access to that operator's station UI. Automatic fallback skips unavailable targets. Preserve body ownership, life outcomes, rescue timing, warning duration/cooldown and puzzle progress.

Use STATION-v18 for the run layout and LIGHT-v8 for new/changed shared player RPCs. Validate actual station requests and geometry, exclusive ownership, listener position/volume, stale lease fences, damage release, physical-location synthetic voice, survivor/monster targets, mesh restoration, round/new-session cleanup and privacy renders. Old evidence stays historical and new human checks remain distinct from the user's reported acceptance.

Official Unity 6.6 references checked 2026-10-24: [Renderer.forceRenderingOff](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Renderer-forceRenderingOff.html) and [AudioListener](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/AudioListener.html). Implementation is verified by compiled/runtime results, not these references alone.

## 026 - Smooth spectator presentation and clear clue sightlines

**User request, 2026-10-25:** prioritize stuttering first-person spectating, using SCP:Secret Laboratory as the interaction reference; also move the CCTV console away from the symbols. General prior functionality is accepted, but subjective smoothness of this change remains a new check.

The host spectator previously followed raw 50 Hz transforms; owning-host smoothing did not cover remote targets. Pitch used discrete replicated aim. Target collection also allocated/sorted on every render update. Use the existing fixed-step camera buffer for all authoritative player positions and render-rate exponential look smoothing (24/s). On clients, retain NGO's existing interpolated translation/yaw and smooth pitch only. Snap on target/life changes, external repositioning and long frame gaps; never write presentation back to server body/aim. Cache the small sorted target list at 5 Hz, with immediate invalid-target fallback and forced refresh on selection.

Add left/right mouse cycling outside UI panels and a clickable target list, retaining arrows/buttons. Preserve target-mesh restoration, current privacy and disabled normal spectator voice/game audio. F9 in Editor/development players compares the same camera with smoothing off/on; it changes no gameplay state. The room protocol is SPECTATE-v19 to reject old clients with the previous station geometry; original arena LIGHT-v8 remains compatible.

The previous console centered at (-10, 1.45, -4.7), in front of the Room 1 symbol label at (-10, 1.55, -4.8). Put it on the west wall at (-14.7, 1.45, -1.5), rotate its screen/label toward the room, and centralize fixture approach coordinates. Check reading rays for all three private displays plus a real normal-camera Room 1 render and the existing station/voice/attack lifecycle suite.

Official references checked 2026-10-25: [SCP:SL Spectator](https://en.scpslgame.com/index.php/Spectator) documents first-person player views, left/right mouse cycling and the alive-player list. This is a behavior reference; no claim is made about that game's internal interpolation. [NGO 2.13 NetworkTransform](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.Components.NetworkTransform.html) documents client interpolation, which must not be doubled by the spectator camera.

Compare rendered host/client spectator walking, yaw and pitch before/after; report repeated-camera samples separately from render FPS and isolated whole-frame hitches. Validate cleanup and shared movement regressions. Synthetic local measurements do not establish four-friend hardware/network performance. No Mac build is needed.

## 027 - One queued, occupancy-safe doorway wall

**Provisional rules approved by Bora, 2026-10-25:** one Room 1–2 wall, a host-only button between two presets, at least 1.5 m passage in each, postpone while occupied, reset each round. Automatic triggers are later.

Put a 0.3 x 2.5 x 1.5 m solid runtime panel at x=-5, z=-0.75 (A) or +0.75 (B), below the existing lintel. The opposite half of the original 3 m aperture remains open; this preserves access to all three rooms, required terminals, defense controls, holding spots and exit. Check full body clearance against the existing fixed frame, plus actual owner-driven walks and collision in each layout. No procedural navigation system is introduced for these two predefined routes.

Replicate one server-write snapshot (layout, pending, epoch). The host-only local method queues one change during GameplayOpen, with no client request RPC. In FixedUpdate, immediately before applying a change, synchronize physics and test authoritative enabled CharacterController bounds for all non-eliminated connected players against the union of both poses with 0.1 m clearance. Missing/disabled bodies fail closed while pending. Waiting preserves the current route; neither pushing players nor timing out into a crush is allowed. Once clear, switch instantly and synchronize the collider pose on each peer. Visual sliding is outside this first slice.

Cancel pending work when a round ends or a participant leaves; keep the applied layout until explicit new start. Existing world reset first teleports every player to safe spawns, then resets wall A. Rehost recreates exactly one wall; lobby rejoin receives the retained snapshot. Neutral Host supports the same button for a solo Editor check, without four-player role admission. The button is a temporary host test tool, including when the host's character is a monster/eliminated; it is not a selected gameplay ability. New room protocol WALL-v20 rejects older geometry/state layouts. No shared player RPC or package change; original arena LIGHT-v8 remains unchanged.

Official references checked 2026-10-25: [Unity Bounds.Intersects](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Bounds.Intersects.html) includes touching bounds as occupied; [Physics.SyncTransforms](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.SyncTransforms.html) applies transform changes to physics; [NGO 2.13 NetworkVariable](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkVariable-1.html) supplies the replicated current value and change notifications. Verify the actual compiled/runtime result separately.

## 028 - Server deadline, visual escape and everyone defeat

**Approved with user corrections, 2026-10-25:** correct code starts sixty seconds and visual warnings. Timeout defeats everyone; no monster speed boost. Keep the all-free-survivors landing rule, prisoners/eliminated excluded, with server-observed arrival exactly at the deadline still winning. Siren audio/elevator/floors are later.

Add one server-write run snapshot containing start/deadline/epoch. Start from the terminal's solved event in a running PvP round, with a guarded update fallback; repeated submissions cannot change it. Wrong codes and neutral Host never start a clock. Derive peer countdowns and red exit beacons from synchronized ServerTime, clamping presentation to 0–60 to avoid a brief 61 from client clock buffering. Keep movement code unchanged. Two non-colliding, shadowless red beacons flash at one cycle per second, with no AudioSource.

Require the complete original ready roster before resolving an outcome. Validate counts first. For valid state after the deadline, select the new EveryoneDefeated stop reason before evaluating any arrival or no-free result. At equality use the accepted landing/no-free rules. This avoids a late arrival receiving victory and keeps pre-expiry no-free monster wins. This is server-observed timing without input rewind. Disconnect still interrupts without a winner. The existing lobby/round reset clears the timer after teleporting players; outside a running round, HUD and beacons are inactive even if a finished snapshot is retained for lobby rejoin.

Room protocol FINALE-v21 fences the extra run state and result enum. No shared player RPC/package change; original arena LIGHT-v8 is unchanged. The old defense regression solved its code over 70 seconds before finishing its round; move that fixture's solution to phase 15, test mapping/state preservation unsolved beforehand and solved afterward, and keep its real repair/cooldown waits. Do not disable or shorten the production timer for tests.

Official references checked 2026-10-25: [NGO 2.13 NetworkTime](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkTime.html) for shared server timestamps, and [Unity 6.6 Light](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Light.html) for local warning presentation. Compile, deadline-boundary checks and real process/render tests provide implementation evidence.

## 029 - Native optional transport conditions with measured delay

**Routine technical follow-up, 2026-10-25:** keep the newly implemented finale awaiting manual acceptance and advance the existing latency/validation roadmap. Use one opt-in development preset: 100 ms send delay, +/-20 ms send jitter, 1% send loss on every peer. Leave match/timeout/capture/voice rules and package versions unchanged. Existing normal launch remains default-off.

Installed NGO 2.13.3 marks SetDebugSimulatorParameters obsolete and says it has no effect. Use the supported INetworkStreamDriverConstructor hook, copy GetDefaultNetworkSettings, add UTP 2.6 WithNetworkSimulatorParameters, then create the direct UDP driver with the transport's existing default pipeline configurations. Assert the actual native parameter values; use GetCurrentRtt for delayed-client evidence. This avoids installing Multiplayer Tools or silently using the old no-op. Restrict the preset to direct UDP and reject a conflicting custom constructor. Release players ignore it. No production RPC/state format change, so retain FINALE-v21/LIGHT-v8.

Keep the Editor toggle disabled while listening/shutting down. SessionState carries an armed choice across Editor domain reload before host start; exiting Play mode clears it. Launch 3 Local Clients inherits -lanSim. Mark the active preset in the FPS panel. CLI fixtures add -lanSimCheck to produce aggregate RTT/configuration reports, with no packet contents or microphone capture. Configured loss is a probability; no observed drop count or deterministic random replay is claimed.

The initial simulated movement run passed motion/ownership but its client fixture hit the old 50-second total limit before the serialized 30-second disconnect timeout following host stop. A simulated sender's shutdown can discard a queued disconnect notice; this is consistent with the observed wait. Extend only that diagnostic's post-check allowance to the configured transport timeout plus margin, and the simulated script's process wait accordingly. Do not tune gameplay disconnect time merely to make a test pass. Correct the new menu's obsolete FindObjectsByType overload, rebuild and rerun.

A later transient Windows command-file sharing failure in the test coordinator was corrected with atomic replacement and bounded retries. PowerShell's explicit NullString preserves the optional null backup path. An independent lock/retry check and the final lifecycle/default fixtures validate that correction; it changes test coordination only.

Official references checked 2026-10-25: [NGO UnityTransport](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.Transports.UTP.UnityTransport.html), [INetworkStreamDriverConstructor](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.Transports.UTP.INetworkStreamDriverConstructor.html), and [UTP 2.6 simulator parameters](https://docs.unity3d.com/Packages/com.unity.transport@2.6/api/Unity.Networking.Transport.NetworkSimulatorParameterExtensions.html). The installed package sources were inspected as well. Measured RTT and real process fixtures remain separate implementation evidence.

## 030 - Local mouse preferences with explicit apply

**Routine settings follow-up, 2026-10-25:** advance the existing settings roadmap after the optional network preset. Add a bounded 0.25x–3.00x sensitivity multiplier (default 1.00x) and vertical inversion (default off). Apply to raw mouse delta only in the existing owning player's physical-input path. Keep the prefab baseline, look pitch clamp, camera FOV, fixed attack cone, movement, server validation and RPC layout unchanged; retain FINALE-v21/LIGHT-v8. No deferred gameplay feature is selected by this routine settings work.

Place an expandable Mouse controls section at the top of the existing right-hand panel, including before host/join and for station/spectator states. This reuses the panel's existing click exclusion and scrolling. A draft does not change controls until Apply; closing it discards an unapplied draft. Explicit Apply/Reset saves two namespaced local PlayerPrefs values. Reset changes only mouse preferences. Clamp invalid/out-of-range stored sensitivity, cache reads during play and reload on Play startup even when domain reload is disabled. No disk writes per mouse frame and no new network preference message. Existing microphone enabling stays explicit and unsaved.

Windows Editor and standalone stores differ. Concurrent standalone windows cache their own setting; the last Apply becomes the next standalone launch's defaults on this PC. This is not a per-client network profile or a cloud preference. Check UI persistence with one process and keep comfort/DPI and Editor physical-input acceptance distinct from automated movement/camera checks. No Mac build is needed.

The first camera regression's old central route encounters the added wall A during its smoothing-on window. Move only its initial diagnostic z coordinate to 0.75, through the existing north passage, preserving its timing and assertions. No production collision or smoothing change. The initial wrapper also misread a stale PowerShell LASTEXITCODE after a successful room build; use the helper's terminating errors and actual Unity exit/log result. Record failed diagnostic attempts separately from final passing runs.

Official Unity 6.6 references checked 2026-10-25: [PlayerPrefs](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/PlayerPrefs.html) for local persistence and separate Windows Editor/player stores, and [GUI.HorizontalSlider](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/GUI.HorizontalSlider.html) for the existing immediate-mode UI. Actual UI and runtime results are recorded separately.

## 031 - Automatic survivor doorway crossings

**Explicitly brought forward and prototype rules approved by Bora, 2026-10-25:** a free survivor crossing Room 1–2 in either direction queues the other existing layout. Wait for all non-eliminated authoritative bodies to clear the same swept volume. Start a shared five-second cooldown on application, not request. Consume and ignore crossings during pending/cooldown. Monsters cannot trigger. Reset A/history/cooldown each round. Retain ordinary Host for solo checks and the host's manual diagnostic control.

Observe server positions in FixedUpdate, with a per-player crossing tracker. A +/-0.25 m dead band around x=-5 suppresses plane jitter; require a continuous segment through the actual aperture at floor height, then reaching the opposite side of that band. Initial observations, invalid positions, jumps over 0.5 m between samples, life epoch changes and explicit reposition generations rebaseline without firing. Increment a server-local reposition generation in the existing reset/teleport method. This is not a client event, additional RPC or lag-compensated trigger. Neutral Host accepts its free technical avatars; running PvP accepts only free survivor bodies outside the station. Camera motion has no role.

Update every eligible tracker even when the wall is busy so ignored crossings cannot replay when ready. Remove ineligible/disconnected players and clear history on round end, reset and despawn. Keep existing body-bound occupancy checks immediately before applying the collider change. Add AutoReadyAt to the same server-write layout/pending/epoch snapshot for consistent late join and HUD countdown. Room protocol becomes AUTO-WALL-v22; the original arena stays LIGHT-v8 because its scene has no run wall state. Packages and other gameplay rules are unchanged.

The existing Shift wall button remains a host diagnostic override and can bypass the automatic cooldown; its tooltip identifies this. It still respects occupancy and active-session guards. It does not add a monster ability. Animated movement, more layouts and additional triggers remain in DeferredFeatures.md.

The historical manual wall fixture now uses a monster as its walking peer when isolating manual geometry/collision, so automatic survivor crossings do not invalidate its chosen layout. The new automatic fixture uses actual owner movement and explicit reset placements, with a slow analogue approach for stopping inside the narrow occupied band. Do not disable the production trigger or shorten the cooldown for tests.

Official sources checked 2026-10-25: [Unity FixedUpdate](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/MonoBehaviour.FixedUpdate.html), [NGO NetworkVariable](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/api/Unity.Netcode.NetworkVariable-1.html). The previous Physics.SyncTransforms and Bounds.Intersects references under 027 still apply. Actual movement/replication tests provide separate evidence.

## 032 - Journey structure and incremental foundation

**Product direction selected by Bora; technical migration recommended, not implemented. Recorded 2026-10-26.**

Bora requested a thorough structure review before building further. They selected separate journeys containing several floors, with the same monster for the whole journey. Some puzzles require simultaneous actions at different stations; when too few survivors remain free, provide a slower solo fallback route. Prisoners return on the next floor. Certain floors will provide a way to rescue some eliminated survivors. These choices do not define floor count, final completion, floor-failure scope, exact restored health/capture count, special-rescue eligibility/limits or fallback timing.

Bora initially described a team loss when prisoners return, then suggested an optional prize when everyone survives, canceled if even one teammate is imprisoned. Treat this as a **tentative reward idea**, not approval for item removal, a global timer or a particular reward. Its eligibility moment and value remain open. Do not automatically revive every eliminated player or assume elimination is permanent for the whole journey.

The current one-floor prototype remains the behavior baseline. Separate connected-session, journey and floor lifetimes; preserve role assignment and participant records across floors when those transitions are eventually implemented. Distinguish FloorCleared from JourneyWon. Use explicit recovery policies and one committed transition/result so scene-load retries cannot duplicate recovery/rewards. Some simultaneous puzzles need distinct server-validated participants and cancellation/fallback behavior; the current code terminal does not already implement that capability.

The recommendation is to retain Unity/URP, NGO and friend-hosted authority, then extract authored level bindings, lifecycle ownership, local input/presentation, voice and development tools in small verified slices. Alternatives considered: continuing to expand shared partial classes, a wholesale rewrite/framework replacement, or introducing a large generic inventory/ability/procedural framework. Incremental extraction preserves existing tests and limits migration risk; reconsider a framework only after measured responsiveness or platform requirements demonstrate a blocker. No package or runtime architecture was changed in this review.

The source review identified unsequenced movement input, broad voice-buffer invalidation, hardcoded level coordinates, shared lifecycle responsibilities, fragile puzzle-renderer discovery and player-visible room diagnostics as focused follow-up risks. These are source findings, not newly reproduced runtime failures. The first recommended code slice is deterministic old/duplicate-input coverage and sequence protection, preserving authority and run/life guards. See [FoundationPlan.md](FoundationPlan.md) for source evidence, alternatives, official references and verification gates.

Package correction: the manifest requests Unity Transport 2.6.0, while the tracked lockfile and installed package resolve 6.6.0 (`builtin`). The package inventory already reports 6.6.0. Earlier prose often used the request as the installed version. Correct the current description and future receipts without rewriting old test outputs or changing dependencies.

## 033 - Order continuous input within each player-object lifetime

**Implemented foundation slice, 2026-10-26; authorized by Bora's continuation after decision 032.**

Append one uint sequence to the existing unreliable movement/aim/rescue/repair RPC. The client increments it for each send; the server first checks owner, run/life context, station restriction and finite fields, then accepts only a strictly newer serial number. Use wrap-aware comparison and reject equal/older and the ambiguous half-range. A rejected request must not mutate movement/aim/held target or refresh lastServerInput. Keep the existing 250 ms timeout, clamping, server simulation and held-interaction validation.

Keep both outgoing sequence and accepted watermark across life changes, teleports and connected round restarts. Reset on NetworkSpawn/Despawn, when the stream's player-object lifetime changes. Do not reset only one end at a gameplay transition. Existing diagnostic callers use the same sequence-generating send path; only a development-only fixture can inject a chosen sequence through the actual owner RPC.

This gives newest-accepted ordering, not maximum packet age, full prediction or guaranteed delivery. Reliable delivery would unnecessarily queue old continuous input; transport delivery alone also would not characterize the application-level held-action/freshness contract. A small per-player serial gate preserves the existing transport and rule checks. No numerical gameplay tuning changed.

The payload changes both scene families: room INPUT-ORDER-v23 and original arena LIGHT-v9. Both Windows development players must be rebuilt/matched; old protocols are rejected. Mac builds remain on-demand. Existing launcher receipts prevent stale local clients.

Verification uses 26 deterministic serial/wrap checks plus a 46-command four-process fixture, repeated normally and with native delay/jitter/loss. It checks stop/aim/freshness replay, invalid-context/nonfinite watermark poisoning, a real held-rescue release followed by three seconds of old-hold replay, normal rescue/elimination and reset/rejoin/rehost. Related movement, flashlight, neutral run, escape, defense, station, camera and lobby checks are recorded separately in Progress.md and Verification/InputOrderingEvidence.txt.

References checked 2026-10-26: [NGO 2.13 reliability](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/message-system/reliability.html), installed NGO RPC/UTP delivery mapping, and [serial number arithmetic](https://www.rfc-editor.org/rfc/rfc1982.html). This implementation explicitly rejects the undefined half-range comparison.

## 034 - Bind the finish region to authored exit geometry

**Implemented foundation slice, 2026-10-26; Bora authorized continuing automatically when no manual check is needed.**

Move the landing's inclusive coordinate bounds from EscapeRules into an ExitLandingVolume referenced by RoomExitDoor. Transform authoritative world feet into that component's local space. Preserve the current exact default x/y/z boundaries and all team-count, locked-door, deadline and disconnect rules. Missing/inactive/disabled/reversed/nonfinite/degenerate definitions fail closed; invalid required data blocks start/reset before world mutation.

Use a passive MonoBehaviour data component and a selected-object gizmo, rather than a trigger collider or new NetworkBehaviour. No overlap-event ordering, physics trigger setup or replicated moving-exit feature is needed. The first migration adds one component/list entry/reference to the existing scene, preserving its geometry and placement. The builder preserves an existing configured binding; it creates default data only for recognized original geometry and refuses to guess for custom unbound geometry. Keep scene references and content identity explicit. Room protocol becomes EXIT-BINDING-v24; arena remains LIGHT-v9 because player RPC/state layout is unchanged.

The open/blocked/floor geometry checks now follow exit-local coordinates. The generated escape warning root is parented to the exit so its visual placement follows the same authored root. This is not a complete map-authoring system: acoustic areas, spawns, cells and other devices still need their own bindings and route verification.

Keep server boundary tests exact. The initial fixture incorrectly demanded that each client's interpolated visible feet lie exactly inside an edge immediately after the result arrived; a bounded wait alone did not remove the edge discrepancy. The corrected fixture records exact server winning poses and checks that every peer's definition accepts those poses, while client replicas settle within 1 cm. No production boundary/timing tolerance was widened. Failed fixture attempts are recorded separately.

See LevelAuthoringGuide.md and Verification/ExitBindingEvidence.txt for deterministic bounds/transform/invalid-data checks, normal/simulated four-peer relocation tests and completion/escape/finale regressions. Unity point conversion includes scale: [InverseTransformPoint](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Transform.InverseTransformPoint.html). The selected-object outline uses [Gizmos.matrix](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Gizmos-matrix.html).

## 035 — Author four shared player spawn anchors (2026-10-26)

Replace RoomLayout's hard-coded spawn coordinates with a RoomSpawnSet referenced from the scene. Keep four admission slots, current default positions and fixed east-facing heading. Both approval and connected round reset use this one validated definition. Validate the whole set before any slot is returned; a malformed set must not consume an admission slot or partly reset player/puzzle state. Hosting fails before network startup when the required definition is invalid. The original arena retains its existing LIGHT-v9 path.

Use four explicit active child references, finite Room 1 foot positions at y=0–0.5 and >=0.9 m horizontal separation. The build additionally checks capsule clearance/supporting floor. Runtime lookup does not infer alternative safe positions. Migrate only the recognized original room geometry; preserve existing authoring and reject malformed/unbound custom data. Room protocol becomes SPAWN-BINDING-v25 because matching content is required; player RPC/state layouts are unchanged.

The relocation fixture uses an atomic server allocation snapshot rather than assuming process launch order equals slot allocation during concurrent joins. This corrects a diagnostic assumption without changing admission ordering or gameplay tolerances. Earlier failed attempts remain recorded in SpawnBindingEvidence.txt. 48 Editor checks, normal/simulated 26-step four-process runs and relevant regression suites passed. No new manual checklist is required; existing human checks stay pending. Room/acoustic bindings and explicit lifecycle ownership remain future small slices.

Unity references checked: [hierarchy containment](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Transform.IsChildOf.html), [capsule clearance queries](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Physics.CheckCapsule.html).

## 036 — Own round transitions and preserve accepted results (2026-10-26)

Keep the current NetworkBehaviours and one-floor rules. Extract pure transition decisions, a preflighted once-applied player reset plan and a guarded server commit helper. Preflight every required reference/player/owner/spawn before mutating players; retain player-before-exit/world reset order. Block reentrant start/end/gameplay during synchronous transition callbacks. Stamp arithmetic and accepted outcome processing order remain unchanged.

Publish a server-written RoundResult value snapshot before mutating the lobby roster. Freeze original participants/monster, reason/departure, round/run stamp, puzzle and protocol/content identity. Retain the last result through later lobby edits/new start; clear it on a new session. The read-only API and value copy prevent subsequent lobby mutations from editing history. The snapshot is atomic internally; separate network variables are not declared atomic together, and permissions still use current authoritative state. No statistics database, journey/floor state, recovery or reward is added.

Room protocol becomes ROUND-STATE-v26 because a new replicated variable changes the room network schema; original arena stays LIGHT-v9. Scene/prefab layout and player payloads are unchanged. Baseline 30-command four-process characterization passed before extraction; 212 checks and final normal/simulated lifecycle plus broad regressions passed. Earlier fixture assertion failures/one intentionally aborted rerun are recorded separately. No new manual gate is introduced. Next risk-focused foundation work is scoped voice invalidation/continuity, with real microphone quality validation after an audible routing change.

## 037 — Scope voice invalidation without accepting former permission contexts (2026-10-26)

Keep the current PCM/capture/policy pipeline. Assign each server-owned participant a minimum revision whenever their role, life, room, acoustic area or PvP run stamp changes. Retain the global state revision for ordering/diagnostics. Upstream frames may use an older global revision only while it remains inside that sender's unchanged context and is not in the server's future; current policy, rate and sequence validation still apply. Invalidate only changed speakers, or all streams when the local recipient changes; full round/session/global-mute boundaries still clear audio. Speaker mute only clears that speaker.

Downstream requires the existing NGO server-origin check, known endpoints and both observed minima. A newer server frame can precede its separate reliable state message; rejecting it solely for a newer global revision would still interrupt unrelated conversations. The server has already evaluated current routing; after a changed endpoint snapshot arrives, older frames fail its minimum and its buffer is flushed. This preserves the trusted friend-host/server-processing model; it does not add cryptographic authentication, encryption, host secrecy or revocation of already played hardware audio.

Parse complete state replacements before mutating live profiles; reject malformed/duplicate/stale contexts. State message becomes version 2 (one minimum uint per profile). PCM upstream/downstream layouts are retained. Matching room VOICE-CONTEXT-v27 and arena LIGHT-v10 clients are required. A full per-route epoch header was considered; bounded serial minima preserve the existing audio headers while fencing both endpoints. A future floor/transport/codec change must revalidate this contract.

96 pure checks, 48-step normal/simulated four-process tests and existing voice/capture/lobby/station/lifecycle/room/arena regressions passed. First fixture attempt incorrectly used same-room radio; fixed test placement/channels, preserving adjacent-only radio. The final fixture includes atomic malformed-state rejection. Actual microphone/listening quality is now a required short hands-on check; it is not implied by silent PCM or earlier mic acceptance.

## 038 — Separate electrical defense presentation into an owned prefab (2026-10-26)

Retain DefenseState, server mutation/role checks and the current speed/zone rules. Replace runtime mesh/label creation with a required serialized DefensePresentation prefab. Instantiate one local nonnetworked view per owning run, bind its targets explicitly, feed it state/time snapshots and release its owner links/deactivate it before destruction. The view owns mesh/collider references, text, property-block colors and refresh cadence, without access to server mutation methods. Missing/invalid data blocks reset before player mutation and avoids invisible effects. Current root frame stays fixed until zone bounds have their own authored binding.

The room content capability becomes DEFENSE-VIEW-v28; original arena remains LIGHT-v10. Scene migration adds one prefab reference and no NetworkObject/RPC; other original YAML objects remain unchanged. Preserve authored assets; reject malformed/unrelated content instead of overwriting it. A clean procedural baseline and independent view contract checks verify exact geometry/style/labels; body images use a measured repeat-capture noise allowance. The 26-phase owner-input fixture now has a unique completion barrier to remove an end-of-test host-exit race. This does not change game disconnect behavior. Live microphone acceptance remains pending and separate.

## 039 — Reset free and imprisoned survivors on future floor entry (2026-10-26)

Bora selected full health and zero captures for returning prisoners, then explicitly selected the same reset for free survivors. This avoids returning prisoners starting a floor in better health/capture condition than escaped teammates. Eliminated survivors remain eliminated until an eligible special rescue; that rescue's restoration and any arrival protection still need rules. The optional survival prize stays tentative. Same-floor two-second rescue keeps its current health/capture/protection behavior. These are future policy decisions only: no floor transition, automatic revival or new reset call is implemented here.

## 040 — Future journey failure returns to the lobby (2026-10-26)

Bora selected that an escape timeout or loss of all free survivors ends the whole multi-floor journey and returns everyone to the lobby, rather than retrying the current floor. Preserve the existing timeout shared defeat versus pre-deadline no-free-survivors monster victory, and disconnect interruption. No multi-floor transition/retry/reward implementation is added here. Final successful journey completion and intermission communication remain future decisions.

## 041 — Bind defense membership to authored local bounds (2026-10-26)

Add a required DefenseZoneVolume to the defense prefab root and reference it explicitly from DefensePresentation. DefenseState consumes a membership result; it retains the same serialized fields, clocks, cooldown, fuse/repair epochs and monster-only half-speed policy. The run queries the bound instance's world-to-local membership on the server. Targets, marker and bounds share the authored frame; marker X/Z footprint must match. Invalid/foreign/disabled/singular data blocks start before reset mutation and disables the effect, without a fallback to old world coordinates.

The hidden neutral-mode view still has a valid definition, so reset can safely bring it into PvP. A one-time Editor migration only adds bounds to compatible existing content, preserving geometry/GUIDs; custom/malformed data must be bound explicitly. The supplied default prefab remains the regression reference. A shared +1 m Z fixture proves placement on four normal and four simulated peers, actual owner switch/attack/two-second repair, monster-only new-region slowing and normal speed at the former location. This is authored placement on each peer, not dynamic transform replication or general map relocation. Room capability becomes DEFENSE-ZONE-v29; arena remains LIGHT-v10. No new manual test or gameplay policy is introduced.

## 042 — Verify compiled build flavors before assembly isolation (2026-10-26)

Keep original UNITY_EDITOR || DEBUG guards, runtime Debug.isDebugBuild gates, packages/settings and protocol. Move the existing session guard above all dynamically added probes so the inspected nondevelopment player avoids inert component creation. Add an Editor-only dual build/metadata gate using installed Mono.Cecil, without loading duplicate runtime assemblies into Unity. Retain serialized inert shells for scene compatibility; only the exact LanSmokeProbe disable-only Awake stub is permitted beyond constructors.

Require positive development and negative release-classification controls, exclusion of functional probes/synthetic hooks/simulator constructor, no Editor/metadata-reader runtime reference, and matching declared network fields/RPC signatures. Check actual release/release and both mixed host directions using ordinary command-line admission; hostile fixture/simulator flags on release peers must have no effect. Keep full release round/UI/audio/performance acceptance separate. These are test-tool changes, not a shipping-release claim or an anti-cheat guarantee.

The first new validator mistook an inactive stub for functional probe code. The initial leak diagnosis was wrong. A trial switch to DEVELOPMENT_BUILD was reverted after inspecting the actual instruction body and Unity 6.6 documentation. The corrected checker validates that precise stub instead of skipping arbitrary Awake methods. An external live-log reader also needed Windows sharing; failed attempts remain in evidence. No gameplay fix was made for either fixture failure.

## 043 — Continue across pending manual checks; characterize Editor lifetime (2026-10-26)

Bora explicitly requested continued work even when a manual check is needed. Preserve pending/unverified acceptance and ask about consequential unresolved gameplay; a manual check alone is no longer a stop or approval gate. This overrides earlier listening/checkpoint wait wording, without selecting deferred mechanics or marking tests passed.

Before assembly separation, test real Editor Enter/Exit Play rather than infer it from standalone runs. A batch-only fixture in an isolated copy covers reload on/off and station/spectator views, shared launcher guards, process/static/view/audio cleanup and original settings restoration. A hidden-mode option reuses the normal launcher; its visible menu behavior remains the same. No production runtime source/package/settings/scene/prefab changes are needed. Permit only the exact observed engine Search indexing exception separately; other logged errors fail. Retain that engine limitation rather than reporting a clean Editor run. Server-side life setup is explicitly not owner combat/rescue acceptance.

## 044 — Enforce a small rules assembly and cover its binary dependency (2026-10-26)

Move only the existing InputSequenceGate and VoiceRevisionPolicy sources/metadata into BackroomsPvP.Rules, preserving bytes/GUIDs/names and policy behavior. Disable engine and implicit project/plugin references. Keep every NetworkBehaviour/RPC/network snapshot and serialized scene/prefab component in its existing assembly. Verify compiled dependency metadata and the exact baseline network declarations. Protocol stays DEFENSE-ZONE-v29 / LIGHT-v10 because no wire/content policy changes in this slice.

The new DLL is a required client dependency, so schema-3 launcher receipts hash both it and Assembly-CSharp.dll. Test actual rules corruption/removal/restoration on a receipt-only copy. Extend compiled flavor metadata/hashes and repeat normal/simulated input/voice, actual joins and Editor reload cleanup. The first architecture checker counted generated metadata as authored types and was corrected; this did not require a policy change. One final-stage wrapper call used the wrong invoking root and was safely refused, then rerun from the source wrapper. Known Unity Search errors stay separately reported. This is one enforced boundary, not a full assembly migration.

## 045 — Initial 1440p/120 FPS reference target (2026-10-26)

Bora selected 1440p at 120 FPS on the current Windows PC, measuring standalone host/client separately. Record the nominal 8.33 ms budget and read-only hardware snapshot; do not infer an achieved benchmark, final-art target or four-window performance acceptance. No graphics/OS/driver/tick/sensitivity changes are implied. Representative workload and detailed percentile acceptance still need an actual baseline. See PerformanceNotes.md.

## 046 — Hide normal PvP voice-panel diagnostics (2026-10-26)

Bora approved hiding other participants' role, life state, room and acoustic area while preserving own role/life, player mute controls and existing CCTV/spectator controls. Apply one common stateless label projection to the normal PvP header/list, including lobby/results. Keep ordinary Host's technical profiles and do not change permission routing, received data, microphone policy or camera controls. Treat this as presentation for trusted friend-group clients, not anti-cheat secrecy.

Advance only the room content capability to PVP-HUD-v30 so the old diagnostic-panel build cannot accidentally join the new playtest. Arena LIGHT-v10 stays unchanged. Verify labels across actual network life/role/location changes, old-version rejection/current admission and voice/station regressions. Preserve pending human listening/feel and the unmeasured 1440p/120 FPS target; no manual check alone is a stop gate.

## 047 — Author fixed CCTV poses without coupling survivor-follow spectating (2026-10-27)

Replace only the three camera-coordinate calculations with an explicit CctvCameraSet under RoomLayout. Preserve positions/orientations, viewing parameters and controls. Require the entire descendant set to be valid, reject missing/foreign/inactive/singular/nonfinite or out-of-envelope anchors, and add build checks for lens clearance and warning framing. Supply legacy defaults only for recognized unbound original geometry; preserve authored references and refuse malformed/existing unbound sets. Runtime has no old-coordinate fallback.

Keep prepared privacy readiness separate from fixed-feed readiness. Invalid fixed poses release/deny station use and warnings while eliminated first-person spectating continues under its original privacy/audio policy. Privacy failure still blanks remote views. This preserves independent capabilities instead of making survivor-follow views depend on unrelated fixed anchors. No gameplay timing or permission rule is changed for valid supplied content.

Advance room content capability to CCTV-POSE-v31 for the new saved binding; arena LIGHT-v10 and network declarations stay unchanged. Verify actual owner views and GPU redaction at default and translated/rotated/renamed placement, malformed-set denial, round/rejoin/rehost and real Editor reload cleanup. The first simulated run observed muted audio at an end-round assertion; the fixture now observes a full presentation frame after the lobby snapshot before checking cleanup. Game audio restoration logic remains unchanged; the earlier attempt is excluded from final acceptance.

## 048 — Shared lobby/results voice (2026-10-27)

Bora selected shared voice for everyone who has joined while in the PvP lobby and results screen, including monster and eliminated participants and regardless of room. During active rounds, retain current proximity/radio/role/life restrictions. Microphone opt-in, push-to-talk and local mute remain. This decision is approved for the next implementation slice; it is not implemented by the CCTV authoring change. Ordinary Host technical voice remains unchanged. No offline voice, automatic microphone enable, hard microphone admission or speech recording is implied.

Separate the session/intermission permission context from the active-round context, with server filtering and explicit old-context rejection across transitions. Lobby speech must not leak into a round through delayed packets or queued playback, and round-restricted speech must not be relabeled as current lobby speech. Keep normal PvP player diagnostics hidden. Treat physical listening acceptance separately from synthetic packet/playback verification; pending manual checks do not block resolved work.

## 049 — Fence shared speech by session and gameplay scope (2026-10-27)

Implement decision 048 with an explicit VoiceContext: a fresh nonzero ephemeral session identity, a scope (unavailable, technical Host, party, active round) and the current run stamp. Carry it on reliable State and both unreliable audio directions. Require accepted state and locally observed gameplay context to agree before transmission/playback; the server recomputes live permission before routing. Missing/unspawned room-run state is unavailable, not a permissive party fallback. Reject old/future contexts before sequence/rate consumption so delayed packets cannot poison the new stream. Clear playback and drain captured backlog at local permission boundaries without automatically enabling a microphone.

Use a distinct Party channel, nonspatial playback and server-validated joined/spawned participants. Normalize irrelevant role/life/room/area fields only in party permission keys so movement and unrelated membership changes do not interrupt speech. Retain spatial policy, endpoint revision minima, sequence/rate limits and affected-speaker invalidation in active rounds/technical Host. Normal PvP diagnostic details stay hidden. V works with menu/free pointer in focused party mode; B remains round radio. Do not add symbol chat, recording or a mandatory-mic gate.

Version named messages to Up.2/Down.2/State.3, room to PARTY-VOICE-v32 and arena to LIGHT-v11 because the shared payload changes. Preserve NetworkBehaviour identities, fields and RPC signatures. Session identity is public fencing, not authentication or protection against a modified trusted host. Actual start and stop counters advance by two and can wrap to zero; accept valid even stamps including zero under a nonzero session identity. Do not change lifecycle arithmetic to fit a voice assumption.

Verify both codecs/parser atomically, all participant/input cases, actual normal/simulated four-peer lifecycle including current-revision old/future contexts and same-stamp previous-session traffic, retained voice/station/lobby/arena behavior, release/mixed compatibility and real Editor cleanup. A version observer was corrected to handle an empty live log after reproducing its null pipeline result; game code did not change for that observer failure. Keep physical listening pending, known engine Search errors separate and the prior intermittent simulated join timeout unconfirmed. Pending manual checks do not block resolved work.

## 050 — Preserve lifecycle failure evidence without changing retries (2026-10-27)

Before attempting an intermittent rehost fix, save a compact schema-1 report from existing evidence on success and failure. Record the original coordinator error/outcome, final command/barriers, slot-scoped historical connection/driver/failure events with source line numbers, simulation summaries and raw log hashes. Client IDs remain exact strings and are distinct from process slots. Missing/empty/malformed evidence remains incomplete; failure evidence overrides a pass marker. Do not infer cause/current admission from historical connections or missing acknowledgements.

Collect after existing fixture cleanup. Report failure only warns; it must not replace the coordinator's original exception or prevent scoped process disposal. Default offline inspection reads without writing; optional output is explicit. Test empty evidence, UInt64/JSON shape, contradictory markers and the actual runner catch/finally using mock processes, including a blocked report destination. Verify one real simulated four-player rehost. Keep prior failure/passing runs and avoid retries, wider timeouts, transport changes or a claimed fix without a reproduced cause. This adds diagnostic tooling only, with no runtime/client/protocol change.

## 051 — Observe connection stages with an opt-in development partial (2026-10-27)

Before guessing at an intermittent timeout fix, add read-only stage logging to existing LanSession paths. Use classic private partial methods with their implementation/fields under UNITY_EDITOR || DEBUG: absent implementations remove call sites from release IL. Preserve the serialized component identity and all current networking methods/fields. Activate only with -lanTrace, passed by optional test switches; ordinary play stays off. No new component, package, payload, retry, timeout, connection-order or transport setting.

Record start attempts/results, approval acceptance/rejection, connected/disconnected/failure notifications, NGO scene events and sampled pending/spawned/ready/lobby state. Per-instance sequence, local start counter and uptime are diagnostic ordering, not shared session identity or synchronized clocks. Bound/escape details, never read transport payloads or microphones, and never mutate observed state. Replace/remove scene subscriptions as the manager changes or the owning component dies; observation errors disable further logging rather than throwing into network callbacks. Logging has overhead and is unsuitable for performance acceptance.

Extend schema-1 reports additively with parsed sessionEvents, preserving raw lines/unknown trace lines and exact ID strings. Verify opt-in argument forwarding, both PowerShell versions, compiled release exclusion including hostile flags, balanced subscriptions through actual normal/simulated rehosting and real Editor reload/view cleanup, plus retained lobby/voice/station/arena behavior. Keep the previous timeout unresolved unless a cause is reproduced; successful repeated runs alone do not fix it. Current slice leaves the architecture and remaining authored bindings otherwise unchanged.

## 052 — Bind capture feet before committing life state (2026-10-27)

Replace fixed holding coordinates with three explicit RoomCaptureSet foot anchors beneath RoomLayout. Validate the entire active descendant set, finite/nonsingular frame, current Room1/height bounds and separation before returning any point. Preserve survivor roster order while skipping the monster, default feet, fixed heading and existing capture/rescue/outcome rules. Unknown players/invalid rosters have no fallback slot. Only recognized original unbound geometry receives legacy defaults in the Editor; existing authored bindings are preserved and must be repaired explicitly. Build checks additionally verify capsule clearance/support.

Reset preflights capture content before world/player mutation. A hit computes copied next life, validates a required destination, then performs original station/life/teleport/outcome order. Return hit acceptance so invalid capture produces miss feedback without victim changes; existing cooldown/protection semantics remain. Owned marker/text views follow points, hide invalid data, release on despawn and cannot be recreated while unspawned. Do not treat authored local points as dynamically replicated moving cells.

Use room content CAPTURE-BINDING-v33; arena LIGHT-v11 and declared network payloads stay unchanged. Preserve WIP history from the PC-reset pause. Actual owner tests exposed a WIP null-target view read; corrected to candidate before final verification. Review added a missing spawn guard; offline assertions verify cleanup. A simulated eliminated-host departure exposed a fixture check before LateUpdate; observe one presentation frame as the existing end-round check does. No production audio, retry, timeout or transport change. Verify final normal/simulated capture/reset/lease/marker/rejoin/rehost and existing game flows, compiled flavors, old/current admission, receipts and real Editor cleanup before promoting the branch.

## 053 — Bind private-clue discovery without changing privacy lifecycle (2026-10-27)

Replace only CctvPrivacy.Gather's global clue-root lookup with RoomTestRun.PrivateClues, a saved scene reference. Require an active root/terminal in the run's scene, the existing two-text clue definition and the translation label beneath that root. Preserve the same descendant renderer gathering/minimum set, CctvPrivacy.Prepare/Release bodies and viewer/audio/voice/gameplay policies. Keep failure closed on missing/incomplete/foreign data; there is no runtime name fallback. This is normal-client clue hiding, not secrecy from modified clients or the trusted host.

Migrate only the recognized original unbound clue root. Existing authored references take precedence in Editor clue setup, survive root renaming and cannot create duplicate/replacement groups. Preserve old label-authoring contracts elsewhere instead of claiming all puzzle discovery is generalized. Add one serialized reference, with no new scene object or geometry. Room content becomes CLUE-BINDING-v34; arena LIGHT-v11 and network declarations remain unchanged.

Verify exact surfaces, rename/old-name decoy, failed preparation and layer/shadow restoration, same-scene ownership, repeated Editor setup, actual station/spectator lifecycle and GPU masked-versus-disabled-reference rendering before/after rename and after rehost. Keep harness mistakes separate: the first foreign-scene unit needed the Editor scene API; an initial disconnect scenario expected an active-round interruption after ending its round. Corrected the test setup without changing game behavior. Preserve known engine indexing errors and the independent intermittent rejoin uncertainty; do not add a manual stop gate or infer performance acceptance.

## 054 — Author the current voice footprint while preserving routing (2026-10-27)

Bind RoomLayout.VoiceBounds to one active child RoomVoiceBounds with local min/max and two ordered interior X splits. Default geometry and exact boundary ownership match the existing three-room lookup. Use server player feet transformed into that frame and replicate the resulting profiles through the unchanged voice state schema. Invalid/outside data produces room 0 / area −1; missing/invalid required data prevents host/admission/reset before mutation. Party voice continues to use its approved normalized session context.

Keep acoustic IDs equal to current room IDs and the 1↔2↔3 radio policy unchanged. No new occlusion rule, graph editor, microphone policy, movement authority or map is implied. Preserve the static physical-template lookup used by current spawn/capture/camera/wall validators; do not claim moving the voice frame moves the complete level. Migrate recognized original unbound geometry only, preserve existing author references and verify renamed/transformed setup idempotence.

Verify exact outer/doorway edges, differential default points, transformed/reflected frames and malformed sets; actual server-only translated assignment with client geometry unchanged; synthetic proximity/radio/mute/life/party permissions, invalid reset/host and reconnect/rehost. Room content becomes VOICE-BOUNDS-v35; arena LIGHT-v11 and declared network fields/RPCs stay unchanged. Preserve all pending human/performance acceptance and the independent unresolved intermittent simulated rejoin timeout.

## 055 — Separate the wall mesh/collider from its gameplay coordinator (2026-10-27)

RoomTestRun.WallPrefab supplies one local ShiftingWallPresentation child with explicit renderer, cube mesh and enabled solid box. Bind to the run and current panel style; release owner/collision before destruction. Preserve the existing ShiftingWallState/WallCrossingTracker and authoritative occupied-area/apply loop. The presenter receives a valid layout; it cannot request a shift or decide occupancy. Validate required data before round reset/start and shifts, and discard crossing history while a view is invalid. Pending geometry waits for valid data and the ordinary safety check.

Keep the existing poses, dimensions, 1.5 m passages, orange material property block, cooldown and triggers. This slice extracts presentation/collision ownership; spatial wall/device authoring remains separate. Scene changes add one prefab reference; declared network identities/fields/RPCs stay unchanged. Room content becomes WALL-VIEW-v36; arena remains LIGHT-v11. Use a reusable collider list for validation rather than allocating an array every physics update.

Verify the original cube mesh/render flags and exact collider model, both actual-prefab capsule routes, owner/release/invalid-reference behavior and native queues/triggers/rehost. Initial single-phase GPU comparison saw small floor noise differences. Installed URP source confirms blue-noise texture advancement on each camera render, so the development comparator reads the current checked cycle and compares exact integer RGB sums across every phase for each model, retaining the standard pipeline and an absent-wall positive control. No render setting, tolerance or game rule changed; unknown required reflection data fails the fixture. Keep the original failure and human/performance limitations explicit.

## 056 - Floor-specific room structure and radio links (2026-10-27)

Bora selected floor-specific room count, layout and radio links instead of making the prototype three-room chain permanent. Keep the current playable three-room layout, its acoustic mapping and direct bidirectional 1-2-3 links during foundation migration. This selects configurable floor definitions, not a new floor, procedural generation, automatic radio relaying or the previously deferred one-way radio variant.

Begin with an immutable standard-library-only communication definition: room IDs, acoustic-area membership and direct radio links are separate. A room may contain multiple acoustic areas, and an area may span multiple rooms. Validate unique bounded IDs, endpoints, duplicate/reversed pairs and self links; copy inputs into privately owned collections. A playable definition needs at least one room; an explicit empty link list allows a floor without radio. The current byte-based voice format reserves room 0 and area -1 for unassigned; the first definition format uses IDs up to 254, a versioned technical boundary rather than a permanent game-size promise.

The first code slice now routes current radio eligibility and default acoustic mapping through a named three-room prototype definition. Alternative definitions are validated/tested as data (554 cases plus native multiplayer regressions on 2026-10-28). Runtime scene selection, arbitrary spatial room volumes and wire-parser generalization remain separate work; do not imply that arbitrary room counts or graphs are already playable.

## 057 - Bind current floor communication data explicitly (2026-10-28)

Use a saved FloorCommunicationAsset referenced by RoomLayout. Private serialized arrays create cached immutable rules data; OnValidate/deserialization invalidates the cache. Live profile/radio/technical-symbol paths consume the explicit model. Preserve the original arena adapter. Missing data never selects an implicit room-scene default. Editor migration assigns the supplied default explicitly and preserves/rejects existing valid/malformed authoring without overwriting it.

Until spatial coverage and packet validation migrate, require semantic equality to the current three-room areas/links, independent of ordering or link orientation. Other generic definitions remain authoring data. Reject missing/unsupported data before host/admission/reset mutation and spatial routing, preserving party voice and existing stream fences. No live topology switching or new floor mechanic is selected. Keep the old voice-bounds-specific diagnostics and give communication-asset rejection its own reason/trace.

Verify serialized/cache/immutable-copy boundaries, actual invalid-data host/reset/admission, restored packets, party independence and default radio/symbol routing. Preserve initial fixture failures and the older independent unresolved timeout; do not change retries/timeouts/transport to obtain a passing run. New room marker COMM-ASSET-v38, original arena LIGHT-v11; declared network types/fields/RPCs unchanged.

## 058 - Integrate the playable systems into a designed blockout (2026-10-28)

Bora requested all existing features in a scene and a good level design. Audit RoomGreybox before adding actors: every implemented feature is already wired, and session-owned devices appear after hosting. Keep that ownership instead of adding duplicate permanent actors. Add a cohesive Records / Relay / Power environment to the same map, preserving three-room acoustic/radio assignments, stations/anchors, role rules and the safe automatic wall. Deferred features remain deferred.

Use sparse cover, two connected Relay paths and a central sightline break so players have pursuit/evasion choices. Add 3 m ceilings, fluorescent fixtures, tile seams and public wayfinding. Ceiling layer 29 is excluded only by the overview cutaway and remains separate from private CCTV layer 30. Only three unshadowed environment point lights are added; no FPS result is inferred.

Save geometry and explicit inspection paths in the scene. Paths are validation data, not AI or new gameplay authority. Builds check supported capsule paths and all objective standing locations. Real local clients must walk main/detour paths as survivor and monster, solve/open/cross the exit and retain CCTV privacy/reset behavior. Preserve failed traces; do not change transport/timeouts to make a layout pass. Room capability LEVEL-BLOCKOUT-v39 rejects older room geometry; original arena stays LIGHT-v11. See IntegratedLevelGuide.md and its evidence for completion status.

## 059 - Validate received spatial profiles using the bound floor definition (2026-10-28)

Replace fixed three-room decoder limits in room scenes with explicit configured room/acoustic membership. Room0/area-1 is outside; a known room may have area-1 for unassigned acoustic coverage, retaining possible radio routing. IDs fit existing bytes: rooms1-254, areas0-254, area255 decodes to-1, room255 reserved. Generic decoder support does not bypass the current playable-topology guard. Party/unavailable diagnostic snapshots remain bounded and independent of floor validity. Preserve original arena0-3/-1-3 contract. Keep exact wire shape, authenticated sender/context/revision/since gates and all-or-nothing snapshot commit.

Verify351 actual decoder/policy assertions and send five malformed location bodies during a real conversation, including after rehost. Preserve stream/reception/roster/revision rather than accepting a valid packet prefix. Normal/simulated continuity, bounds, party, legacy arena and existing lifecycle pass; current room becomes VOICE-PROFILES-v40, arenaLIGHT-v11. See VoiceProfileGuide.md and Verification/VoiceProfileEvidence.txt. No new manual gate or physical listening result.

## 060 - Expand the current floor together after the coding checkpoint (2026-10-28)

Bora requested game expansion after important coding blocks and selected more routes/distinct spaces. Approved a rear service loop bypassing the original shifting doorway, preserving the puzzle, exit, three voice zones and radio chain. The initial16m depth proposal is superseded by Bora's explicit allowance for30m depth. Use approximately30x30m with Archives, Maintenance and Generator Gallery; no new floors or deferred mechanics. ServiceLoopPlan.md records the approved scope. Implementation and verification remain separate from the voice-code commit.

## 061 - Author and verify the30x30m rear service loop (2026-10-28)

Implement decision060 after publishing the voice-code checkpoint. Preserve the front puzzle/interaction/defense/CCTV/capture/exit/spawn anchors and existing rules. Add Archives/Maintenance/Generator Gallery within the same three communication zones, full ceilings/portal walls, reconnecting cover routes and public wayfinding. Keep the original shifting-wall trigger local to its front doorway; rear crossings are an approved longer bypass. Extend the authored voice footprint to cover physical geometry and derive outside-test positions from its actual maximum.

Bind required service root/route arrays in PrototypeLevelLayout. Preserve existing bound authoring and reject malformed data; first migration recognizes the original north edge/voice frame before replacing its continuous obstruction. Keep old north-wall source object disabled. Offline checks sample all six supported capsule routes and connect objectives/waypoints on a bounded grid; real owners walk both roles and verify replicated profiles/voice plus old gameplay regressions. Use SERVICE-LOOP-v41 content marker, arenaLIGHT-v11. Build metadata/wire/rules guards and source receipts remain. No new floor or deferred mechanic. ServiceLoopGuide.md and evidence record verification; final art/balance/performance remain pending.

## 062 - Larger facility and distributed existing stations (2026-10-29)

Bora selected connected rooms/corridors with recognizable landmarks and loops, moving existing puzzle/support stations through the expanded map, and a dedicated holding area with two rescue approaches. Bora then requested a larger footprint inspired by the scale of Backrooms Together and SCP: Secret Laboratory, and explicitly selected **90 × 90 m**. This supersedes the earlier 30 m envelope. Final visual redesign remains deferred while level design is the focus.

Use an authored network of rooms, corridor junctions and asymmetric connections. Keep the southern entrance/service core, original shifting doorway and exit, distribute the boards/code/switch/fuse/CCTV, and give Holding west/east approaches that diverge outside it. Required world-device anchors keep spawned colliders/labels aligned; required local holding bounds replace the legacy Room-1-only destination assumption. Existing reach, held rescue, life/role, ownership and privacy rules remain. Keep the three communication sectors and adjacent radio chain; no implicit interior acoustic partitions. Current fixed CCTV feeds remain front-doorway views.

The 90 m size is our selected blockout target, not a reported measurement of either reference game. See FacilityLevelPlan.md. No copied assets, runtime procedural generation, AI/PvE, new floors or deferred mechanics are selected.

## 063 - Provisional larger-floor escape time (2026-10-29)

Bora explicitly selected **120 seconds** after a correct code, superseding the 60-second provisional setting. Preserve red warnings, all-remaining-free-survivors landing victory, prisoners/eliminated teammates not blocking victory, exactly-on-deadline survivor priority, everyone-defeated expiry and no monster speed boost. Use the actual production duration in native timeout verification; increase only that fixture's duration-specific observation windows. Ordinary Host remains untimed.


## 064 - Ten distributed fixed CCTV views (2026-10-29)

Bora answered the three-feed junction/puzzle coverage question with a request for approximately ten cameras across the whole map. Author ten views at Exit approach, Receiving, Security west/Holding approach, Holding east, Records, Auxiliary Power, Relay north, Maintenance, Control and Loading. These are useful local views with blind spots, not continuous map surveillance or tracking.

Separate feed identity/order from the existing three voice sectors. Bind a unique name, declared sector, pose and paired local warning anchor under one explicit scene owner. Keep one owner rendering camera/listener. Reuse the existing warning snapshot/RPC shape and shared three-second/45-second timing. Use numbered named buttons and keys 1-9/0. Preserve free-survivor station-only access, exposed stationary body, physical-location voice/hearing, eliminated first-person character spectating, clue redaction and all current life/outcome rules. Cards, doors and traps stay deferred.

Migrate only recognized original three-view authoring after the facility exists; preserve/reject custom or malformed bindings rather than regenerate. All ten pairs fail closed atomically, including a missing tenth signal, while spectator privacy remains independent. Check real lens/lamp/actor sightlines, actual player pixels and all ten redacted feeds on normal/delayed four-peer runs, camera 10 warning replication, lifecycle cleanup and build compatibility. Room capability CCTV-COVERAGE-v43 rejects older room layouts; arena LIGHT-v11 remains. Human usefulness/balance/listening/FPS are distinct pending checks. See CctvCoverageGuide.md and its evidence.


## 065 - Provisional same-sector-only radio (2026-10-29)

Bora answered the proposal to add same-sector radio while retaining adjacency with: “for now only allow same sector radio”. Use radio within the current sector only and remove current-floor cross-sector links, including 1↔2 and 2↔3. Preserve proximity, role/life/mute/PTT rules, shared lobby/results voice and physical station hearing/voice. This supersedes the previous current-floor chain; it is provisional rather than a permanent all-floor rule.

Represent this through explicit within-room graph links 1→1, 2→2, 3→3 in the saved floor asset. Allow known same-endpoint links in the generic immutable definition, preserving duplicate/unknown rejection and a bounded graph capacity including self-links. Keep the technical arena’s original graph/marker unchanged. Current live spatial capability still requires exactly three sectors/areas and exactly those three radio links; unsupported graphs do not partly run. No wire shape or automatic relay is added. Room capability SECTOR-RADIO-v44 prevents mixing old current-floor rules. Fresh normal/delayed packet, continuity, mute/life, party, station and lifecycle checks are required; no new human acceptance gate is introduced. Rules DLL bytes intentionally change and schema-3 handoffs must refresh. See SameSectorRadioGuide.md and its evidence.

## 066 - Separated floor entry and physical navigation (2026-10-29)

Bora selected survivors starting together at an entrance and the monster starting in a separate area with no direct sightline. Bora also requested a static floor map at Security plus some world signs and landmarks. These are selected next steps, not implemented by the radio change. Keep a static building map separate from player tracking, live objective arrows and puzzle answers. No new floor, spawn protection, countdown or random spawn policy is inferred. See FloorEntryAndNavigationPlan.md for the first authored placement, ownership and verification boundaries.

## 067 - Authored layout variants for future journeys (2026-10-30)

Bora selected a small pool of deliberately authored floor layouts, chosen when a journey starts, as the future replayability structure. This is future direction. The current facility remains one authored layout; no variant selection, generator or additional floor is implemented in the entry/map step. Future floor content needs explicit layout identities and validated bindings for each variant. Selection weights, repeats and any synchronization/loading details remain to be designed before that capability is implemented.

## 068 - Fixed journey ending in a final escape (2026-10-30)

Bora selected a fixed sequence of floors ending in a final escape, rather than endless descent. The floor count, sequence contents and detailed final-escape rules remain open. This selects future journey structure; the current one-floor result behavior remains. It does not implement floor transitions, additional floors or a permanent floor-count limit.

## 069 - Shared between-floor voice (2026-10-30)

Bora selected shared communication for all four joined friends during future floor transitions, including the monster and eliminated survivors, like current lobby/results voice. Active-floor proximity/radio/role/life restrictions resume on arrival. Microphone opt-in, push-to-talk and local mute remain. There is no transition phase or floor loader yet; preserve this requirement when that lifecycle is implemented.

## 070 - Reversible continuous labyrinth trial (2026-10-30)

Bora dislikes the facility's square rooms and names and requested one very big room with a labyrinth-like layout. Try it on the current 90 m floor; preserve the previous layout so it can be restored if the trial is not liked. This supersedes the current square-room blockout, not the agreed game rules or future authored-variant pool. No new floor, procedural runtime generator or final art is implied. The baseline is preserved at tag `layout-facility-rooms-2026-10-30` (`02864f5`). Human acceptance remains pending.

## 071 - Neutral signs and visible CCTV activity (2026-10-30)

Bora chose Sector A/B/C plus Camera 01–10 and requested cameras blinking when used by the CCTV operator. The prototype uses a red LED on the server-selected camera; the existing yellow warning remains independent. The 12 m feed clipping issue is addressed at floor scale. This deliberately adds selected-feed replication/validation; old clients must be rejected. Security-card doors/traps remain deferred.


## 072 - Three puzzles and expanding labyrinth sections (2026-10-31)

Bora selected three puzzles per floor, all available to attempt from the beginning, with three exit doors in succession. Each opened door reveals a substantial new labyrinth section with exploration and potential progression items. Defense tools, speed/movement boosts and keys/security cards are possibilities, not selected item effects. Monster access depends on type: some can enter particular sections and others cannot. Puzzle mechanics/placement, section geometry, item limits/carryover and exact monster restrictions remain to be designed. These features stay deferred while foundation work continues; the PDF brief is a design snapshot, not an implementation contract.

## 073 - Completion-count gates and final-stage escape clock (2026-10-31)

Bora selected opening the next gate by completed puzzle count, not assigning each puzzle to one particular gate. Any first unique solve opens gate 1, the next opens gate 2, and the last opens gate 3. The future three-puzzle escape countdown begins only after all three are solved. No new timer duration was selected. The current one-puzzle prototype retains its current one-solve exit and 120-second escape until the expanded content is implemented.


## 074 - Explicit current puzzle inventory (2026-10-31)

Bora requested the next foundation step. Save the existing code puzzle in a required, owned source inventory with a stable `symbol-code` ID. Retain one supported source and existing replicated completion; additional puzzles, gates, items and sections remain deferred. Runtime caches the accepted inventory/source/ID and rejects changed or missing bindings until restored. This is authoring/lifecycle structure, not a three-puzzle implementation.

## 075 - Backed sector signs and high CCTV mounts (2026-10-31)

Bora reported writing overlapping other walls and disliked floating camera placements. Move sector signs clear of perpendicular fins and contain them on compact physical plates. Interpret the requested upper 90-degree point as the wall/ceiling junction: all ten cameras receive wall and ceiling supports, with lenses at 2.75 m. Preserve observed locations, warning visibility, ten neutral feed labels, red active-use blinking, puzzle clues and the static map. Final visual preference remains Bora's; no final art style is selected.

## 076 - Completed puzzles remain completed within a floor (2026-11-01)

Bora selected permanent completion for the planned three-puzzle floor: a completed puzzle stays solved and its gate stays open for the rest of that floor, including when teammates are captured or eliminated. Unfinished simultaneous actions may still reset when interrupted. A new floor or explicit round restart has its own reset policy; this does not preserve completion across floors or implicitly implement new gates. The current one-puzzle prototype already preserves its solved state through life changes.

## 077 - Read-only puzzle progress source boundary (2026-11-01)

Continue foundation work by exposing completion observation through `IPuzzleProgressSource`, implemented by the existing code terminal. The coordinator validates the authored network behaviour and reads the contract; notification payloads only request a reread. Current content still accepts one `symbol-code` slot backed by the existing terminal. No generic puzzle activation, extra completion variable, new RPC or new puzzle mechanic is authorized by this extraction. Retain the accepted publisher for cleanup even if public authoring is changed.


## 078 - Survivor returns only as spectator; monster loss interrupts (2026-11-01)

Bora superseded the proposal to restore a returning friend's playable role. For future multi-floor journeys, a disconnected survivor is removed from the free/active survivor count immediately; remaining survivors may continue and the existing no-free defeat rule applies. A returning original participant receives spectator access only while that journey remains ongoing. Shared puzzle/floor progress is retained. A monster disconnect ends the journey as interrupted with no winner, and everyone disconnecting ends it. There is no automatic monster replacement or active-role recovery.

Current listen-server host loss still stops authority for everyone. Host/state migration, dedicated hosting, unrelated late guests, spectator-to-player promotion and special-rescue eligibility for departed players are separate decisions. The current one-floor prototype continues ending on any disconnect until identity, participation and admission integration are implemented. ReconnectPlan.md records the implementation order and data-only policy boundary.

## 079 - LAN profiles first; returning spectators may be specially rescued (2026-11-01)

Bora selected anonymous LAN prototype identities before Steam integration for the first spectator-rejoin foundation. Persist separate local profiles for same-PC tests and map them to host-assigned session participant numbers independently of connection IDs. This is not account authentication. Reject duplicate active claims; reset remembered mappings on host shutdown. Room capability becomes IDENTITY-v51; the existing arena retains LIGHT-v12. LanIdentityGuide.md.

Bora also selected future special-rescue eligibility for returning spectators. Rejoining alone still grants only spectator access; a later explicit rescue opportunity may restore play. This supersedes the previously open eligibility question, without adding a rescue location, cost, timing, life reset or floor transition. Those details remain to be designed. No live mid-round rejoining or rescue promotion is enabled in this identity checkpoint.

## 080 - Original roster, connection mode and life remain separate (2026-11-01)

Continue the approved rejoin foundation with a server-owned roster of four original participant IDs and one original monster. Connection bindings may depart or return in spectator mode without rewriting original facts. Life conditions stay independent: imprisonment/elimination is not a network disconnect, and a bound original player is not necessarily a free survivor. Closing a roster freezes it; lobby activity cannot resume an ended journey.

The current one-floor coordinator prepares this roster before reset and commits it only on a successful start. A missing trusted identity mapping blocks the reset atomically. Accepted results close the roster; despawn/rehost clears it. Current disconnect outcomes, replicated snapshots and late-join rejection remain unchanged. Room capability is JOURNEY-ROSTER-v52 for the accepted roster/start contract, with the existing payload format and network declarations retained. The future spectator-rebind primitive remains outside live admission until permissions, cleanup and outcomes are integrated together. JourneyRosterGuide.md.

## 081 - Returning survivors immediately watch living teammates (2026-11-07)

Bora selected immediate teammate-only spectating for original survivors who return during an ongoing round. Living teammates include prisoners. The saved LAN profile binds the new connection to the same participant. The host applies the selected departure outcomes and evaluates escape with the remaining free survivors. [Spectator rejoin guide](SpectatorRejoinGuide.md)

## 082 - First two-floor journey reuses the labyrinth (2026-11-07)

Bora selected a fresh puzzle in the same labyrinth for Floor 2 and an automatic 10-second intermission. All joined players can use shared voice during the break. The host retains the original roster and monster, and starts Floor 2 with a new gameplay generation. Free and imprisoned survivors return healthy with zero captures. Eliminated and rejoined survivors keep spectator access. Floor 2 clearance is the final escape for this test. [Journey test guide](JourneyTestGuide.md)

## 083 - Host controls intermission and survivors find one security card (2026-11-07)

Bora replaced the timer with a host button so groups can take the break they need. The monster has no flashlight. One card lies deeper in the labyrinth and drops where the carrier is captured, eliminated or disconnected. It opens three floor-local shortcuts and grants CCTV announcement access. Camera voice uses the selected camera as the source and can reach nearby survivors and the monster. CCTV has a five-degree aim limit. Texture and broader layout choices follow this gameplay pass. [Security access guide](SecurityAccessGuide.md)

## 084 - Industrial finish for the current labyrinth (2026-11-09)

Bora chose to polish the existing labyrinth with concrete, metal and yellow accents. The floor should feel like a maze with a few strong landmarks. Use a yellow entrance frame, steel Security frontage and three yellow risers. Keep the repeated corridor palette and neutral sector signs so players can get lost and then recognize a place. Distinct Floor 2 layout design stays open. [Labyrinth guide](LabyrinthTrialGuide.md)

## 085 - Author the shifting doorway as one frame (2026-11-09)

Use one saved, upright doorway anchor for the wall poses, crossing plane and safety sweep. The current labyrinth keeps its south junction. Bind the wall to the saved pose at session start so an accidental edit during play cannot move the solid wall. This lets later authored layouts position the same mechanic with their own doorway geometry. [Wall authoring guide](WallPresentationGuide.md)

## 086 - Author acoustic areas per floor (2026-11-10)

Bora chose authored acoustic areas for nearby voice in future labyrinths. Designers place volumes to follow the map's passages and decide which places share acoustic coverage. The first conversion gives Room Greybox explicit volumes with its existing sector and acoustic IDs. Same-sector radio continues to use the floor's radio links. [Voice area guide](VoiceBoundsGuide.md)

## 087 - Four sectors for the first distinct Floor 2 (2026-11-10)

Bora chose four radio sectors when the first distinct Floor 2 layout is authored. The existing two-floor test continues to reuse Room Greybox. The authoring fixture exercises four sector/area labels and uses one same-sector link per sector. The live room still requires the current three-sector graph. Before opening admission to the new topology, give floor voice permissions a topology identity and verify old audio is discarded at the transition. [Voice area guide](VoiceBoundsGuide.md)

## 088 - Bind round voice to the active floor

Round voice carries an identity derived from the floor number, layout identifier, sector IDs, acoustic memberships and radio links. Equivalent communication graphs produce the same graph identity. The host and each client check the floor identity before using a voice packet. Shared voice during intermission uses its own context. Four-player tests verify both directions of the transition with normal transport and with simulated delay and loss. [Test results](Verification/VoiceFloorEvidence.txt)

## 089 - Sign the Floor 2 radio boundary at main junctions

Bora approved physical sector signs at main junctions. The live test divides the eastern part of the current labyrinth at Z = 44 m to make sectors C and D on Floor 2. Put backed labels on the two main approaches on each side. The rest of the labyrinth uses its existing landmarks. The host selects the authored four-sector volumes and communication asset when it starts Floor 2. Radio operates within each sector. [Journey guide](JourneyTestGuide.md)

## 090 - Build the ventilation maze for Floor 2

Bora selected two long loops, ventilation fans as a replaceable landmark, and an exit that players discover while they explore. The exit sits beyond the north junction with approaches from the east and west. The host switches the authored layout and device positions inside Room Greybox. The floor has a distinct identity for results and voice. [Journey guide](JourneyTestGuide.md)

## 091 - Require a Ready vote from each connected player during descent

Floor 1 ends when all remaining free survivors board the open elevator. Everyone sees the descent and can use shared voice. The server starts Floor 2 when all connected players confirm Ready, including the monster, prisoners and spectators. A survivor who disconnects leaves the count. A spectator who reconnects during the ride must confirm again. [Journey guide](JourneyTestGuide.md)

## 092 - Use one straight 0.42 m wall for Floor 1 (2026-12-14)

Bora chose to close every gap that looks like a passage but is too narrow to use, to merge staggered fins into flat walls, and to use one wall thickness everywhere. Small route changes are allowed. Floor 1 walls are now an explicit list in the wall-fix builder. Each wall is 0.42 m thick and lies on a half-metre line, and the walls meet at square corners. Any opening that a player can see is at least 1.2 m wide. Security doors stay 0.45 m, and the moving shifting-wall panel keeps its tested size. [Wall fix plan](WallFixPlan.md) · [Verification](Verification/WallFixEvidence.txt)

## 093 - One game plan replaces the older overviews and rule documents (2026-12-14)

Bora approved GamePlan.md as the main reference for the game. It keeps four kinds of statement apart: what is built, what Bora chose for later, ideas that are not chosen, and open decisions. It replaces GameOverview.md, Design.md, Specification.md, DeferredFeatures.md and CurrentRules.md. Those files stay in the project as history. No game rule changed. A new decision updates the game plan and gets a numbered entry here. [Game plan](GamePlan.md)

## 094 - Clean the project folder and use Git history as the archive (2026-12-14)

Bora asked for the project folder to be as clean as possible, with no unneeded, confusing or old parts. These parts were removed:

- 68 documents, with one old route-study picture and the PDF copy of the overview: the five files that the game plan replaced, the progress logs, and the guides and plans for layouts and steps that the labyrinth replaced.
- 88 verification records and pictures from before the labyrinth layout of 2026-10-31.
- The Unity template leftovers: the readme asset, the tutorial scripts and the sample scene.
- 28 one-line test scripts. Each one only passed a switch to `Scripts/Test-CctvLifecycle.ps1`, which runs the same fixture.
- Old build archives and raw test output. Git does not track them, so they went to the Recycle Bin. The old Codex scratch folder beside the project went there too.

This changes decision 093, which kept the replaced files in the project as history. Git history is the archive now. Every removed tracked file is at commit `0636af9`. `git show 0636af9:Docs/CurrentRules.md` prints the old rules, and `git checkout 0636af9 -- Docs/CurrentRules.md` restores the file. The checklist is now a shorter table that keeps every state. No game rule, scene content or network protocol changed. After the removal, both Windows builds, the Editor launcher check, the four-player handheld-map fixture (`FieldMap/29f2bf8d5c3c427ba19667b86543ba9c`, 29 commands), the seven single-feature smoke scripts and the arena Flashlight and Movement suites passed. The voice suites were not run. [Checklist](Checklist.md) · [Game plan](GamePlan.md)

## 095 - Draw the handheld map from the fixed walls (2026-12-14)

Bora chose a paper map for each floor: the real walls in dark ink, the sector letters, a north mark, the carrier's dot at the same scale as the walls, and a provisional symbol at the shifting wall. Build **PAPER-MAP-v67** has it. Editor code draws each sheet from the floor's wall collision. After a wall change, **BackroomsPvP > Level > Redraw Handheld Maps** draws both sheets again, and the room build refuses a sheet that no longer matches the walls.

Claude chose these details while building. Bora has not reviewed them:

- A fixed wall is a full-height wall collider thinner than 0.8 m. Doors, the shifting wall and devices are not printed, so a door looks like an opening even when it is locked.
- Floor that a survivor can reach from the entry is blank paper. Everything else inside the frame is shaded as solid ground. Each sector letter sits on solid ground inside its sector, so the dot never covers it.
- The shifting wall is a blue ring with a dashed line along its doorway. A short legend names the dot and the ring.
- The raised sheet is larger than before and covers about two thirds of the screen height. The dot is 4.8 mm wide on the paper, with a dark edge.
- A round does not start when a floor's sheet is missing or invalid.

The map rules did not change. There is one map per floor at Security, only its carrier sees it, and a captured or disconnected carrier drops it. It still shows no other players and no facing direction. The result is implemented and automatically verified. Bora's readability check, standing and walking, is pending. [Plan](WallFlashlightMapPlan.md) · [Guide](JourneyTestGuide.md#use-the-handheld-map) · [Verification](Verification/HandheldPaperMapEvidence.txt)

## 096 - Four-player tests also run on the Mac (2026-12-15)

Bora works on an Apple Silicon Mac for about a week and wants to test the game there, with the same three extra windows as on Windows. **BackroomsPvP > Build Mac Room Test** builds the current game for the Mac with the same checks as the Windows build, and **Launch 3 Local Clients** opens the client for the computer it runs on. Windows stays the main platform, and the PowerShell checks stay on Windows.

The build receipt now ignores two kinds of change that are not edits to the game: Finder's `.DS_Store` files, and the render settings list that Unity fills during a build and empties again in the Editor. No game rule, scene content or network protocol changed. On the Windows PC, the Mac and Windows room builds each passed all 61 check lines, the receipt checks passed for both clients (21 checks), and the Windows launcher passed its four smoke runs. Later that day, on Bora's MacBook, the Mac room build passed the same 61 check lines, the receipt checks passed (21 checks), and four hidden Mac clients passed the lobby smoke runs. Bora then hosted in the Mac Editor, launched the three clients, started a round and accepted it. [Guide](LocalPvpTestGuide.md#on-a-mac) · [Verification](Verification/LocalPvpLauncherEvidence.txt)

## 097 - A faster monster, a survivor sprint, a monster lunge and footsteps (2026-12-15)

Everyone walked at 4 m/s, so a monster could not catch a survivor with a head start, and a survivor who turned to run was captured by one unseen hit. Bora chose to combine three changes: a faster monster, a survivor sprint and a monster lunge. Bora then approved Claude's rules and numbers, with footsteps:

- The monster walks at 4.8 m/s. Survivors still walk at 4 m/s. Everyone moves backwards at 60% speed.
- A survivor sprints with **Shift** at 5.5 m/s for up to 3 seconds. Stamina starts to refill 1 second after the sprint and fills in 12 seconds.
- The monster lunges with the right mouse button: a 0.3-second warning growl, then a straight dash of about 3.6 m. A miss stops the monster for 1.5 seconds. The cooldown is 8 seconds.
- A hit that injures stops the monster for 2 seconds.
- The electrical defense halves every monster speed, including the dash.
- Walking survivors and the monster sound the same, heard within 12 m. A sprint is heard within 18 m. Standing still is silent.
- Injury still does not slow a survivor ([decision 018](#018---persistent-injury-and-a-two-second-rescue-hold)).

The numbers are starting points. A simulation of straight chases at 4.8 m/s gave 17 seconds and 77 m for a 10 m lead. The first proposal's 4.6 m/s was too slow once the sprint was added. The four-friend playtest sets the final numbers. Footsteps soften the rule that nothing shows survivors where the monster is, and Bora accepted that. Nothing is built yet. [Chase plan](ChasePlan.md) · [Game plan](GamePlan.md)

## 098 - A faster and longer lunge (2026-12-16)

Bora likes the chase changes and asked for a lunge that is a bit faster and goes further. Claude chose the numbers: the dash is 11 m/s for 0.44 seconds, about 4.8 m. It was 9 m/s for 0.4 seconds, 3.6 m. The warning, the cooldown, the stop after a miss and every other chase number stay the same. In the simulated straight chase, a 10 m lead lasts 16.8 seconds. The four-friend playtest still sets the final numbers. [Chase plan](ChasePlan.md) · [Verification](Verification/ChaseEvidence.txt)

## 099 - A new, bigger Floor 1 with things to find (2026-12-18)

Bora chose a new layout for Floor 1: one labyrinth of about 100 x 90 m, made of areas that are different kinds of places, with smaller rooms and winding maze between them. SCP: Secret Laboratory's survivor floor is the inspiration; no names or rooms are copied. Most areas keep the cold fluorescent light, and two or three are almost black. Survivors can find bandages, door wedges, energy drinks and one stun gun per floor: one shot at close range that stops the monster for about 3 seconds. Bora approved five changes to the first drawing: Holding moves to the west, the loot moves away from the start, the stations get doors on opposite sides, each side of the pillar ring gets its own landmark, and Cell Row becomes the one long, risky hall. They are drawn. The current Floor 1 stays until Bora accepts the new one. [Floor 1 map plan](FloorOneMapPlan.md)

## 100 - Roads twice as long, and one light in the pillar ring (2026-12-18)

Bora walked the test floor of the new Floor 1 and liked the mood, the room sizes and most areas. Bora chose roads twice as long, with a bigger map to fit them: now about 135 x 120 m with 944 m of road. The extra length is a mix of longer straight runs, more bends and a few side loops, and it holds more nooks with items and small landmarks. The pillar ring keeps only its flickering light; the red lamp, the cables and the dripping water move to the laundry, the dark ward and the pump hall. Every room keeps its size. [Floor 1 map plan](FloorOneMapPlan.md)

## 101 - Higher ceilings, and halls higher than roads (2026-12-18)

Bora chose a ceiling of 3.6 m on the new Floor 1 (3 m before), with the walls. Roads keep 3.6 m everywhere. Bora agreed that some rooms get higher ceilings and left the choice to me: Boiler Plant 5.4 m, Pump Hall 5.0 m, Power, Shelves and Dock 4.8 m, Pillar Ring 4.6 m, Cages 4.4 m. Bora also left the heights of shelves, machines, pipes and rubble to me. Objects now differ by room, from 0.8 m desks to 4.6 m boilers. [Floor 1 map plan](FloorOneMapPlan.md)

## 102 - Iron-bar gates at the doorways, some locked, with keys (2026-12-18)

Bora chose gates of iron bars at every doorway. A player lifts a gate by hand. It stays open until someone pulls it down. The monster lifts an unlocked gate faster than a survivor. Some gates are locked. A survivor opens a locked gate with a key found on the floor. The monster breaks through a locked gate slowly and loudly. The times, the number of locked gates and keys, and whether their places change each round are open. The test floor uses first numbers. [Floor 1 map plan](FloorOneMapPlan.md)

## 103 - Jump and crouch (2026-12-18)

Bora chose to add jumping and crouching to the game. The test floor gets simple versions first, so that Bora can try the low objects. The heights, the speeds, who can do it and what it means for being seen are open. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 104 - Gates only at important places, and lifting that feels heavy (2026-12-19)

Bora walked the test floor with 81 gates and found it "too marathon like". Bora chose gates only at important places: the stations, Holding, Security, the exit and the six locked ones. Every other room entrance is an open doorway. The rooms keep all their entrances. Lifting is heavy: the gate breaks loose slowly, rises faster and clunks into a latch, and it falls back when the player lets go early. A crouching survivor lifts a gate halfway and ducks under it, and it falls shut behind them. This replaces "a gate at every doorway" in decision 102. [Floor 1 map plan](FloorOneMapPlan.md)

## 105 - The monster sees in the dark, and climbing stays (2026-12-19)

Bora tried the monster's dark sight on the test floor and chose it: the monster sees in the dark areas without a flashlight. Bora also chose to keep climbing from a low object onto a higher one next to it. How strong the dark sight is, and whether survivors can tell that the monster has it, are open. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 106 - The survivor pulls a gate up from below, and the monster only punches (2026-12-19)

Bora tried the heavy lift and rejected the view shake and tilt. Bora chose this instead: a survivor crouches down, takes the lower side of the gate and pulls it up hard. The monster opens gates only by punching. One punch slams an unlocked gate open into its latch, and the gate is not damaged. A locked gate takes three punches and is broken for good. Every punch is loud. The monster does not lift, pull down or duck under gates. Its view shake stays, but weaker. This replaces the monster's fast lift in decisions 102 and 104. [Floor 1 map plan](FloorOneMapPlan.md)

## 107 - The monster lifts an unlocked gate with one hand (2026-12-19)

Bora tried the monster's punch and rejected it for gates that are not locked. Bora chose this instead: the monster crouches and lifts an unlocked gate with one hand, a bit faster than a survivor. A locked gate still takes three punches and is broken for good. This replaces the single punch in decision 106. [Floor 1 map plan](FloorOneMapPlan.md)

## 108 - Gates at the Dark Ward and the Laundry, and plain open doorways (2026-12-19)

Bora wanted a few more gates and chose every entrance of the Dark Ward and the Laundry, two of the three dark areas. Bora also chose that an entrance without a gate shows no part of a gate: no frame and no corners, only the wall piece above it. [Floor 1 map plan](FloorOneMapPlan.md)

## 109 - Talking makes the first puzzle much faster (2026-12-20)

Today one survivor can solve the puzzle alone by remembering three digits, and voice does not cross the sector line between the stations. Bora chose that talking makes the first puzzle much faster: survivors at different stations solve it together. A lone survivor can still finish, but more slowly. How slow the solo route is stays open. The game plan also said that the symbols change every round. Only the digits do, and the plan now says so. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 110 - A loud intercom links the puzzle stations (2026-12-20)

The puzzle stations are in different sectors, and voice does not cross a sector line. Bora chose a loud intercom. A survivor next to it holds **V**. The voice plays out loud at the other end, and everyone within 8 m of it hears it, including the monster. Bora chose this over a quiet handset that only the person at the other end hears. Radio still works inside one sector only. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 111 - The first puzzle ends at a stone wall that hides a key piece (2026-12-20)

Bora described the first puzzle as three places. The first shows the order of the symbols. The second shows what the symbols mean, for example numbers. The third is a wall laid out like a chessboard. A survivor takes out the stone at the right coordinates and finds a piece of a key behind it. The key opens the exit door. The wall replaces the code terminal. Where the other pieces are, how big the wall is, what a wrong stone does and how the key is carried are open. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 112 - One key piece per puzzle (2026-12-20)

Bora chose that each of the three planned puzzles gives one piece of the key. The whole key opens the exit door. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 113 - A wrong stone curses the hand, and the monster can smell the survivor (2026-12-20)

Bora chose the price of a wrong stone. The survivor pulls, but the stone does not come out. The survivor's hand gets cursed and cannot be used for some time. The monster can smell a cursed survivor. How long the curse lasts, what a cursed hand cannot do and what the smell shows the monster are open. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 114 - Pipes carry the voice in one direction (2026-12-20)

Bora chose pipes instead of an intercom between the three puzzle rooms. The first room talks into a pipe and the second room hears it. The second room talks into another pipe and the third room hears it. This replaces the two-way intercom in decision 110. The voice still comes out loud, so a monster near the pipe's end hears it. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 115 - The curse lasts 20 seconds and leaves a trail (2026-12-20)

Bora chose that a cursed survivor leaves a trail that the monster can follow. Bora agreed to these rules: the curse lasts 20 seconds, as a first number. The cursed hand cannot pull stones, rescue, pick things up or hold the map. The flashlight stays in the other hand. A cursed survivor still lifts gates, at half speed, so that nobody is locked in at a station. How long the trail stays visible is open. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 116 - Three pairs of glasses complete the three puzzle rooms (2026-12-20)

With one stone to find, a lone survivor could remember two numbers and solve the puzzle in one walk. Bora's answer is three pairs of glasses scattered around the map, one for each room. Without its glasses a room is incomplete. A symbol shows only one of its lines, such as one side of a triangle. The numbers are unreadable. The stone wall shows no grid. How many pairs a survivor can carry and whether the glasses count as a puzzle with their own key piece are open. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 117 - A big gridded paper shows the right stone (2026-12-20)

Bora replaced the stone wall's glasses with a big gridded paper of about 2 x 2 m. The survivors lay it on the floor in the last room and cut out the right square. Then they put it up on the wall and pull the stone that shows through the hole. The other two rooms keep their glasses, so there are two pairs. This replaces the third pair in decision 116. Where the paper comes from, how long cutting and hanging take and what happens after a wrong cut are open. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 118 - A fire, two colours and no numbers (2026-12-20)

Bora changed the first two rooms and removed the numbers. The first room has a fire. A survivor puts papers with symbols on it, one symbol at a time. The symbols that do not burn are the right coordinates. The second room shows all symbols on a wall in white. Through the glasses, some are red and some are blue. One colour means columns and the other means rows, and this changes every game. The gridded paper in the third room has symbols instead of numbers and shows the colours. So the first room says the symbols, the second room says the symbols with their colours, and the third room cuts the right square and takes the stone. Only the second room needs glasses, so there is one pair. This replaces the symbol order and the numbers in decision 111 and the first two rooms' glasses in decision 116. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 119 - Eight symbols with two false ones, and where the things lie (2026-12-20)

With two symbols left by the fire, players could skip the colour room and guess between two squares. Bora chose false symbols: four symbols survive the fire, and two of them stay white through the glasses. Those two are false. Bora wanted more symbols and left the number to Claude: eight, so the wall has 8 x 8 stones like a chessboard. Through the glasses, three symbols are red, three are blue and the two false ones are white. Without the colour room 12 squares are possible, and without the fire room 9. Every symbol is on both edges of the sheet, and the colours say which edge to use. Bora also agreed to these rules: the glasses and the rolled-up sheet lie on the map in new places each round. The symbol papers lie next to the fire. A survivor carries one thing at a time and drops it on capture. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 120 - One big puzzle on the new Floor 1 (2026-12-20)

Bora chose that the new Floor 1 has only this one puzzle. The stone hides the whole key, and the key opens the exit door. For this floor, this replaces the three puzzles in decision 072, the gates that open by completed puzzles in decision 073 and the key pieces in decision 112. A second, smaller puzzle is possible if the four-friend playtest shows that the monster camps at the stone room or that rounds are too short. How many puzzles other floors have is open. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 121 - The stone place is hidden in one of five places (2026-12-20)

With one fixed stone room, the monster could wait there. Bora chose five possible places for the stones. Each game uses one of them. The floor's paper map, which survivors find, shows which one. The end of the pipe is hidden in the wall there, and a survivor takes it out when they find it. Until then the place looks like any other wall, so the monster does not know where to wait. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 122 - The puzzle is built on the test floor first (2026-12-20)

Bora chose to build the puzzle of the new Floor 1 on the test floor first, where one person tries it in the Editor. The pipes' voices and the monster's hunt need the real game and come later. The written design comes first, and Bora approves it before anything is built. [Test floor guide](FloorOneTestGuide.md)

## 123 - The paper map stays at Security (2026-12-20)

The paper map now shows where the stones are, so every team wants it. Bora chose that it always lies at Security, as today, and not in a new place each game. The monster can wait there. A team without the map can still find the place by checking all five walls. Nothing is built yet. [Game plan, section 4](GamePlan.md#4-chosen-not-built)

## 124 - The five stone places look like ordinary walls (2026-12-20)

Bora chose that nothing marks the five possible stone places. Each one looks like the other walls of its room until a survivor finds the pipe and takes it out. Stones on all five walls from the start would have shown the monster where to check. A team without the paper map has a hard time finding the place. Nothing is built yet. [Stone puzzle design](StonePuzzlePlan.md)

## 125 - The stone puzzle design is approved (2026-12-20)

Bora approved the design for the test floor, and agreed to these proposals by name: the fire is in Station 3 in the Dark Ward and the colours are in Station 1 in the Shelves. Carrying the glasses means wearing them, and **G** puts a thing down. The plaster falls off when the pipe comes out, and the stones appear. Only one square can be cut before the sheet is hung up. After a wrong stone the whole wall is stuck for 20 seconds, for everyone. The symbols come in four pairs that look alike. The other proposals in the design are first versions that Bora judges on the test floor. Nothing is built yet. [Stone puzzle design](StonePuzzlePlan.md)

## 126 - The stone place is tried, and its work gets animations (2026-12-20)

Bora tried the stone place on the test floor and likes how it feels. Bora thinks the symbols have to be described, which is what the talking needs, and can read the sheet with the flashlight. Cutting and hanging needed much better animations, so that they feel like waiting a bit. The times stay the same: the sheet now unrolls, a knife goes around the square, and the sheet is pulled up the wall and pinned. Bora said to continue, so the fire room, the colour room with the glasses, and the trail are built on the test floor too. Bora's try of those and of the animations is pending. [Stone puzzle design](StonePuzzlePlan.md) · [Test floor guide](FloorOneTestGuide.md#the-stone-puzzle)

## 127 - Papers go into the fire by hand, and the hand gets hot (2026-12-20)

Bora tried the whole stone puzzle on the test floor. It is clear what to do. Searching for the glasses and the sheet is not a chore, and other things to find, such as the stun gun, will make exploring more rewarding. Cutting and hanging feel better, and Bora wants them much better later. Bora did not measure how long a game takes and thinks it is fine.

Bora changed the fire room. A survivor takes a paper in the hand and puts it into the fire by hand. The wait between papers comes from the hand: it gets hot when it goes into the fire twice in a row. The papers burn faster. The numbers are first versions for Bora to judge: 0.7 seconds to put a paper in, 1.5 seconds to burn instead of 3, and a hand that is hot for 4 seconds after two papers within 4 seconds. Only the fire needs a cool hand. Each survivor has their own hand, so in the game two survivors can take turns. Replaces "one paper at a time". [Stone puzzle design](StonePuzzlePlan.md) · [Test floor guide](FloorOneTestGuide.md#the-stone-puzzle)

## 128 - The new Floor 1 goes into the game beside today's Floor 1 (2026-12-21)

Bora approved the plan for bringing the new Floor 1 into the real game for four players. It stands beside today's Floor 1, with its own button in the host's lobby, and is first played with today's code puzzle. Step 0 lets a round start on a chosen floor. Step 1 builds the floor with its light and the monster's dark sight, but without gates: the six locked openings stay closed and look like locked gates. Cameras and the electrical defense come after the first evening with friends on the new floor. That evening decides whether the gates or the stone puzzle come next. Friends play today's Floor 1 before they play the new one. Today's Floor 1 and its tests stay until the new floor replaces it. A council of five AI reviewers argued the plan before Bora approved it. [New floor plan](NewFloorPlan.md)

## 129 - The new Floor 1 has no shifting wall and no test panel; CCTV stays (2026-12-21)

Bora walked the new Floor 1 in the game as survivor and as monster. It is as dark as the test floor. Step 1b is accepted.

Bora chose to leave the shifting wall and the test panel out of the new Floor 1. Step 1c does not place them there, and nothing on the new floor waits for them. CCTV stays: step 1d still gives the new floor its camera places and the Security seat. Bora chose to keep the shifting wall on Floor 2. Today's Floor 1 keeps its shifting wall and test panel until the switch in step 6; after it, the shifting wall stays only on Floor 2.

[New floor plan](NewFloorPlan.md) · [Verification](Verification/NewFloorEvidence.txt)

## 130 - The new Floor 1 has no security card, no card doors, no code terminal and no codes (2026-12-22)

Bora looked at the new Floor 1 in the game after step 1d and said that four things are no longer part of the game and must not be added:

- The security card and the security doors. Bora chose the key and the gates in their place.
- The code terminal and the codes. Bora chose the stone puzzle in their place: the three rooms, the symbols, the pipes and the sheets (decisions 109 to 127).

Step 1c had placed the card, the three card doors, the terminal and the two clue walls on the new floor, so that a round could end before the puzzle was built. Bora chose to take them out now, and does not want to see corners of the old doors in the empty entrances. Build **NEW-FLOOR-NO-CARD-v75** has none of them on the new floor: the three card openings are plain doorways with nothing in them. The game's objects for them stay for the other floors and lie out of reach under the new floor. Nothing opens the exit on the new floor until the stone puzzle is in the game; the host ends a round there.

Claude reads the decision for the new Floor 1. Today's Floor 1 and Floor 2 still have the card, the card doors and the code puzzle. One rule depends on the card: only the card's carrier can speak through a camera (**T**). Bora chose that nobody speaks through a camera on the new floor for now.

Bora also asked for jumps for the host, like the test floor's, to check the game without walking. They are test keys and not part of the game.

[New floor plan](NewFloorPlan.md) · [Guide](FloorOneTestGuide.md#the-new-floor-in-the-game-steps-1b-to-3)

## 131 - Nothing reaches through closed bars, and the monster cannot attack while it lifts a gate (2026-12-22)

Bora chose the small gates step as the next step on the new Floor 1: the 20 unlocked gates, lifting and pulling down, in a four-player round. Bora chose its two open rules:

- Closed bars stop the monster's hit and lunge, a rescue and every **E** use. Players only see and shine through them. Under a half-lifted gate, the gap below the bars is open.
- While the monster holds **E** and lifts a gate, it cannot attack or lunge. It lets go first, and a gate that is not latched yet falls shut.

Bora also played a four-window round on the new Floor 1 the same day: the host's jump keys, the three plain doorways, the Security seat, the ten camera views, the warning lamps and the paper map are good, and the places of the switch, the slow zone and the fuse are good for now. Holding, capture and rescue are not tried yet.

[Gates build plan](NewFloorGatesBuildPlan.md) · [New floor plan](NewFloorPlan.md)

## 132 - The monster waits until a gate it let go is down (2026-12-22)

The review of the small gates step found that the monster could lift a gate part of the way, let go and swing under it while it fell, for about half a second. Bora chose that the monster must wait.

- When the monster lets a gate go before the latch, its hand stays on the gate while it falls. Until the gate is down, the monster cannot attack or lunge.
- The hand is free earlier when the gate stops over a body under its bars, or when someone takes the gate.
- A survivor's hands are free at once, as before.

The same review found three faults against decision 131, and they are fixed: a survivor who looks at the monster through the bars sees it, so a hit under a half-lifted gate is a seen hit; nobody takes a gate through a wall; one press of **E** is one lift or one tug.

[Gates build plan](NewFloorGatesBuildPlan.md) · [Verification](Verification/NewFloorEvidence.txt)

## 133 - The stone puzzle in the game: the countdown starts at the exit door, an alarm tells of the stone, and a carried thing drops where its carrier is (2026-12-23)

Bora tried the gates briefly and chose the stone puzzle as the next step on the new Floor 1 (step 3 of the new floor plan, part 1 first). Bora chose three rules that the design had left open:

- The 120 seconds start when the exit key opens the exit door. Before that no clock runs.
- When the right stone comes out, everyone hears an alarm, the monster too. It does not tell where the stone place is.
- The sheet or the exit key always drops on the spot: when its carrier is caught, is eliminated or leaves the game. The plan's council had proposed that it returns to where it was found when the carrier is gone; Bora chose the spot.

The other rules of part 1 are the test floor's (decisions 109 to 127). What cameras and spectators see of the puzzle stays open; for now they see what stands in the world, and only the monster's own view shows the trail.

Part 1 is built in build **NEW-FLOOR-STONES-v77** and automatically verified on the Mac. Bora's try is pending.

[Stone puzzle build plan, part 1](NewFloorStonesBuildPlan.md) · [Stone puzzle design](StonePuzzlePlan.md) · [Guide](FloorOneTestGuide.md#the-stone-puzzle-in-the-game-part-1) · [Verification](Verification/NewFloorEvidence.txt)

## 134 - Part 2 of the stone puzzle: who sees the glasses' colours, and everyone sees what a survivor carries (2026-12-24)

Bora chose part 2 of the stone puzzle as the next step: the fire room, the colour room and the glasses in a four-player round on the new Floor 1. Bora chose two rules that the design had left open:

- The wearer of the glasses sees the colours, and so does an eliminated friend who watches the wearer. The friend has no voice in the game and cannot tell anyone there. The Security screen always shows eight white symbols, also when the survivor at the seat wears the glasses.
- Everyone sees what a survivor carries, the monster too: the paper, the sheet or the exit key in the hand, and the glasses on the face. You see a friend put a paper into the fire. The monster can see who has the key and chase that one.

Claude reads the first rule for every spectator: a friend who left and came back as a spectator sees the colours in the same way.

The other rules of part 2 are the test floor's (decisions 109 to 127), and a carried thing always drops on the spot (decision 133). With full hands, **E** on another thing changes the two, as the design says; part 1 asked for **G** first.

[Clues build plan, part 2](NewFloorCluesBuildPlan.md) · [Stone puzzle design](StonePuzzlePlan.md) · [New floor plan](NewFloorPlan.md)

## 135 - Part 3 of the stone puzzle: only pipes on the new Floor 1, knocking, and a nearby voice that fades (2026-12-24)

Bora chose part 3 of the stone puzzle as the next step: the voice through the pipes. Bora chose three rules that were still open:

- No radio on the new Floor 1, only pipes. Friends talk there within 8 m and through the two pipes. Today's Floor 1 and Floor 2 keep the radio for now, because they have no pipes.
- Knocking: look at a pipe's end and press **E**. The fist knocks on the metal, and the pipe rings at both ends. Everyone within 8 m of either end hears it. The monster hears it too, and it can also knock, to fool or frighten the survivors at the other end.
- Nearby voice (**V**) gets quieter with the distance, on every floor: full loudness up to 2 m, then quieter, silent at 8 m, and it comes from a direction. Until now it was equally loud everywhere within 8 m and had no direction; Claude found that fault while planning the pipes. The monster can now follow a voice, but it hears survivors who are 6 to 8 m away much more faintly than before.

With decisions 110 and 114 the whole rule of the pipes is: a survivor next to the pipe in the fire room holds **V**, and the voice comes out loud in the colour room. A survivor next to the second pipe in the colour room holds **V**, and the voice comes out loud at the stone wall. It goes one way only. Everyone within 8 m of the open end hears it, the monster too.

Claude chose these details as first values, and Bora judges them in the try:

- Next to a pipe means within 1 m of its opening. Nobody has to look at it.
- The pipe at the stone wall stays silent until somebody has found it and it is out of the wall.
- The pipe's voice is full up to 4 m and silent at 8 m, and it sounds thin, like metal.
- One knock takes 0.35 seconds, the time the fist needs. A cursed hand cannot knock.

[Pipes build plan, part 3](NewFloorPipesBuildPlan.md) · [Stone puzzle design](StonePuzzlePlan.md) · [New floor plan](NewFloorPlan.md)

## 136 - The rest of moving on the new Floor 1: gate keys that fall, a monster that stays on the floor, quiet crouching and loud gates (2026-12-25)

Bora chose step 4 of the new floor plan as the next step, with all of its parts: the six locked gates with keys and breaking, crouching and ducking under gates, and jumping and climbing. Bora chose four rules that were still open:

- **Gate keys lie in new places each round, and they fall.** When a survivor is caught, is eliminated or leaves, their gate keys fall on the spot, and a friend can pick them up.
- **The monster neither jumps nor crouches.** It stays on the floor. So that nobody has a safe place, its hit reaches a survivor who stands on a desk or a bed.
- **A crouching survivor's steps are heard, but only close:** within 6 m. A walking survivor is heard within 12 m and a sprinting one within 18 m, as before.
- **Survivors are loud at a gate and the monster is quiet.** A survivor's gate clunks into its latch, and any gate that falls shut bangs. Everyone within 12 m hears it. The monster's lift with one hand stays quiet. Its three punches at a locked gate are heard within 25 m.

The other rules come from the test floor, which Bora has tried (decisions 102 to 108): a key opens one locked gate and is used up, the monster cannot take keys and breaks a locked gate with three punches in four seconds, a crouched survivor passes under a gate that is held at 1.55 m, and a jump lifts the feet one metre.

Claude chose the details that nobody had decided. The [build plan](NewFloorMovingBuildPlan.md) lists them under "Claude's rulings", and Bora judges them in the try. The largest one: the desks of Offices, the beds of the Dark Ward and the south counter of the Wash Block get narrower. As they were drawn, a survivor on them could stay out of the monster's reach for ever.

[Build plan](NewFloorMovingBuildPlan.md) · [New floor plan](NewFloorPlan.md) · [Map plan](FloorOneMapPlan.md)

## 137 - One find at the belt, a wedge for gates, a bandage by a friend, and two monster speeds (2026-12-25)

Bora chose the open rules of the things to find on the new Floor 1, step 5 of the new floor plan. **Carrying:** a survivor carries one find, a bandage, a wedge, an energy drink or the stun gun, at the belt, besides the one thing in the hands and the gate keys. Everyone sees it there, the monster too. To take another one the survivor swaps, and the old one stays on the floor. **Wedge:** the new floor has no doors, so the wedge jams a closed gate. A survivor pushes it into the gate's rail and knocks it in, and the monster can hear that. Nobody can lift the gate until a survivor pulls the wedge out. The monster breaks the wedge with three loud punches in 4 seconds, and the gate stays whole. This replaces "blocks a door" in decision 099. **Bandage:** a survivor winds it around their own arm in 5 seconds, or a friend does it in 2.5 seconds. Letting go early means starting again. **Monster speed:** it stays at 4.8 m/s, and the host can choose 5.0 m/s in the lobby before a round, so that friends can compare both on one evening. The seconds are first numbers. The energy drink and the stun gun keep the rules of decision 099.

Claude chose the details that nobody had decided. The [build plan](NewFloorFindsBuildPlan.md) lists them under "Claude's rulings", and Bora judges them in the try.

[Build plan](NewFloorFindsBuildPlan.md) · [New floor plan](NewFloorPlan.md) · [Map plan](FloorOneMapPlan.md)

## 138 - A bar with what the survivor carries, the mouse wheel, and the thing in the hand (2026-12-25)

Bora asked for an inventory for the survivor. A bar stays on the main screen and shows what the survivor carries. The mouse wheel chooses a thing, and the survivor then sees that thing in their hand. Bora chose the open rules:

- **Two finds.** A survivor carries up to two of the four finds (energy drink, bandage, wedge, stun gun). This replaces "one find at the belt" in decision 137.
- **A place of its own for the puzzle.** The rolled sheet, the exit key, the glasses or a paper never takes the place of a find. It is still one puzzle thing at a time (decision 119).
- **The same find twice is allowed,** for example two wedges.

The left mouse button now uses the find in the hand, and **G** lays down what is in the hand.

Claude chose the details that nobody had decided. The [build plan](InventoryBuildPlan.md) lists them under "Claude's rulings", and Bora judges them in the try.

[Build plan](InventoryBuildPlan.md) · [Things to find](NewFloorFindsBuildPlan.md) · [New floor plan](NewFloorPlan.md)
