Implementation/design update, 2026-11-01: selected future departures and spectator-only returns are captured in a data-only policy; 38 policy cases, build gates, compiled unchanged-code comparison and a two-peer smoke test pass. The v52 foundation separated participant identity, participation and admission. The v53 live integration uses those boundaries in the one-floor round. [Plan](ReconnectPlan.md).

2026-11-01: **JOURNEY-ROSTER-v52** separates original participant IDs/roles from current connection bindings and modes. The server commits the roster only after a successful reset, retains a closed result snapshot and clears it on despawn. Life remains separate from connection state. Implemented, compiled and automatically verified: 138 roster checks, normal/simulated 47-command roster runs, selected existing regressions and Editor four cycles / 108 assertions pass. Known simulated join stall and recorded Search errors remain separate. At v52 every disconnect ended the round. [Guide](JourneyRosterGuide.md), decision 080.

2026-11-01: LAN identity foundation **IDENTITY-v51** implemented; automatically verified: 116 identity checks, normal/simulated 28-command identity runs, selected gameplay/compatibility tests and Editor four cycles / 108 assertions pass. The retained simulated pre-approval stall remains unresolved. Persisted local profiles map to server session participant IDs, duplicate active claims are rejected, and the Editor launcher assigns distinct profiles. At v51 players rejoined through the lobby. LAN claims are not account authentication. Returning spectators may use future special rescues; promotion rules remain deferred. [Guide](LanIdentityGuide.md), decision 079.

Implementation update, 2026-11-01: floor progression now observes an explicitly bound puzzle source through a read-only completion contract. The existing code terminal remains the sole supported producer; reset/code UI/result compatibility aliases remain. Selected native verification passes; an initial simulated rejoin timeout remains unresolved despite the passing unchanged repeat. Bora selected permanent future completion within a floor. [Guide](PuzzleSourceGuide.md).

Implementation update, 2026-10-31: the current puzzle source now has a saved, explicitly owned slot inventory. Only the existing code terminal is supported; completion remains in its replicated state. World signs and CCTV mounts have also been corrected at Bora's request. Selected native verification passes; current sign/camera/feed renders were visually reviewed. [Guide](PuzzleSlotsAndMountsGuide.md).

Implementation update, 2026-10-31: current exit, countdown and outcome readiness now share one floor-progress projection. Accepted round results retain the starting puzzle ID if a live reference is later lost. The pure completion policy covers future three-puzzle count gates and all-solved countdown eligibility; the playable scene still has one puzzle and one exit. New sections, puzzles, gates and items remain deferred while foundation work continues. See [FloorProgressGuide.md](FloorProgressGuide.md).

Implementation update, 2026-10-30: explicit floor/layout identity is now bound to the current scene, with immutable accepted-round content and authoritative preflight guards. Current result tag and network shape are preserved; alternate IDs remain data only. Fixed journey/final escape and shared transition voice are selected future requirements, not a loader/phase implementation. See [FloorContentGuide.md](FloorContentGuide.md).

Implementation update, 2026-10-30: separate accepted-role PvP entry feet and a static geometry-derived Security map are saved/compiled/automatically verified, with unchanged admission/neutral positions and current one-floor rules. Authored layout variants are selected future direction; no variant loader or new floor is implemented. See [FloorEntryAndNavigationGuide.md](FloorEntryAndNavigationGuide.md).

# Game foundation review and migration plan

Current radio update, 2026-10-29: Bora selected same-sector-only radio for the current facility, superseding the historical adjacent chain. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md). The technical arena retains its legacy adapter.

Implementation update, 2026-10-29: the shared 90 m facility expansion is saved/compiled/automatically verified. CCTV/switch/fuse placements now use required owned scene anchors, and capture destinations use authored local bounds. This enables the agreed distributed stations and holding area. Generic spatial/acoustic regions, topology fences and other floor ownership remain future foundation. See [FacilityLevelGuide.md](FacilityLevelGuide.md).

Date: 2026-10-26 (source review began 2026-10-25). Status: **review complete; architecture recommended; future mechanic details remain open**. Baseline inspected: `2216de9`. Prepared from direct source/package inspection, three independent read-only reviews (structure, gameplay/lifecycle, networking/voice), and official documentation. No runtime refactor, package change, build or new gameplay test was performed for this review. Existing test records are historical evidence, not rerun results.

Implementation update,2026-10-28: after the important voice-code checkpoint, Bora selected and approved a30m-total-depth current-map expansion. Archives/Maintenance/Generator Gallery and a longer rear bypass are now saved/compiled/automatically verified with extended voice coverage and preserved front devices/rules. See [ServiceLoopGuide.md](ServiceLoopGuide.md). This expands the current floor; generic spatial regions, topology fences and other bindings remain future foundation.

Earlier implementation update, 2026-10-28: floor-aware voice-state parsing validates configured room/area pairs while retaining party independence and the legacy arena. Generic sparse/shared/partitioned decoder data passes351 checks; live topology capability remains guarded. See [VoiceProfileGuide.md](VoiceProfileGuide.md). Following this important coding block, Bora selected a30m-deep expansion of the current map; see [ServiceLoopPlan.md](ServiceLoopPlan.md).

Earlier implementation update, 2026-10-28: the scene now binds a saved communication asset; cached immutable snapshots supply live profiles/routing, with explicit missing/unsupported capability denial and preserved party voice. Default topology and physical layout are unchanged. See [FloorCommunicationAssetGuide.md](FloorCommunicationAssetGuide.md).

Earlier implementation update, 2026-10-28: engine-independent immutable floor communication data now separates rooms, acoustic membership and direct radio links. Current adapters preserve exact routing; alternate data topologies are verified. Runtime floor selection/spatial coverage/wire limits remain separate. See [FloorCommunicationGuide.md](FloorCommunicationGuide.md).

Earlier implementation update, 2026-10-27: the shifting wall now has an explicit mesh/collider prefab and local owner, preserving both poses, sweep, queue/cooldown and trigger rules. Actual-prefab passages, exact full-noise-cycle rendered controls, normal/simulated owners and Editor cleanup are verified. Spatial wall bindings remain a separate step. See [WallPresentationGuide.md](WallPresentationGuide.md).

Earlier implementation update, 2026-10-27: live voice room assignment now uses a required authored footprint with exact default edge ownership and server-authoritative replicated profiles. Transformed definitions, invalid-set denial, unchanged party/round permissions and Editor/network lifecycle are verified. Other physical template validators remain fixed; this does not complete second-layout support. See [VoiceBoundsGuide.md](VoiceBoundsGuide.md).

Earlier implementation update, 2026-10-27: CCTV private-clue discovery now uses a required saved scene root rather than a global object name. Default surfaces, prepared layer/shadow lifecycle and viewer/voice permissions are preserved; rename/decoy, GPU redaction, rehost and Editor setup/lifetime are verified. See [PrivateClueBindingGuide.md](PrivateClueBindingGuide.md).

Earlier implementation update, 2026-10-27: three capture positions now use required scene anchors with whole-set guards and no unknown-player fallback. Actual normal/simulated owner capture/rescue/elimination, marker/cleanup and existing outcome regressions passed; original default behavior is retained. See [CaptureAnchorGuide.md](CaptureAnchorGuide.md). This does not add new cells or floors.

Earlier implementation update, 2026-10-27: opt-in development session tracing now records approval, pending state, scene synchronization and player/roster readiness, with per-instance ordering and owned scene subscriptions. It is off by default and absent from release IL; no gameplay, protocol or timeout change. Normal/simulated rehosts, voice/lobby/station and real Editor cleanup passed; the intermittent timeout did not recur and remains unresolved. See [SessionTraceGuide.md](SessionTraceGuide.md).

Earlier implementation update, 2026-10-27: lifecycle suites now preserve a schema-1 join snapshot on success/failure without masking the original coordinator error or changing process cleanup. Both shell parser/failure-path checks and an actual simulated rehost passed. This is the first small machine-readable report, not full CI/reporting or a fix for the earlier intermittent join timeout. See [JoinDiagnosticsGuide.md](JoinDiagnosticsGuide.md).

Earlier implementation update, 2026-10-27: shared PvP lobby/results voice is now implemented with explicit session/scope/run fencing in both audio directions, server filtering, normalized party participant contexts and retained round restrictions. Normal/simulated four-peer tests and actual Editor lifecycle pass; physical listening remains pending. See [LobbyVoiceGuide.md](LobbyVoiceGuide.md). No floor or general voice-service rewrite is implied.

Earlier implementation update, 2026-10-27: the three fixed CCTV poses now use explicitly bound scene anchors, preserving defaults and separating fixed-feed validity from spectator privacy readiness. Normal/simulated actual-owner views, rendered redaction and Editor lifecycle are verified; see [CctvAuthoringGuide.md](CctvAuthoringGuide.md). Other map bindings and ownership extractions remain pending. Shared lobby/results voice is selected next in decision 048, not implemented by this camera slice.

Earlier implementation update, 2026-10-26: InputSequenceGate and VoiceRevisionPolicy now live unchanged in an engine-independent rules assembly. Network types stay in their original assembly; schema-3 launcher receipts cover both gameplay DLLs. See [RulesAssemblyGuide.md](RulesAssemblyGuide.md). Bora selected a 1440p/120 FPS target, not a measured result; hiding other players' normal PvP diagnostics is now implemented as a separate presentation slice; see [PvpInformationGuide.md](PvpInformationGuide.md). Received profile data/voice permissions remain unchanged.

Earlier implementation update, 2026-10-26: real Editor Play-mode exit now has 108 project assertions across domain reload on/off and station/spectator state. Three Unity Search indexing exceptions remain recorded separately; this is not a clean engine-error result. Bora explicitly permits continuation across pending manual checks. See [EditorLifecycleGuide.md](EditorLifecycleGuide.md).

Earlier implementation update, 2026-10-26: a compiled build-flavor gate now validates functional diagnostic exclusion, unchanged network declarations and actual release/mixed joins. Existing probe guards remain; nondevelopment session startup avoids dynamically adding inert probes. See [BuildFlavorGuide.md](BuildFlavorGuide.md). This does not imply full release QA or completed assembly isolation.

Earlier implementation update, 2026-10-26: the electrical defense now also has authored local foot bounds tied to its marker and targets, verified at default and translated placement. See [DefenseZoneGuide.md](DefenseZoneGuide.md). Future timeout/no-free-survivors failure scope is selected as ending the journey/returning to lobby; it is not a floor implementation.

Earlier implementation update, 2026-10-26: electrical defense now has a checked prefab/presentation boundary, with default layout/appearance preserved. See [DefensePresentationGuide.md](DefensePresentationGuide.md). Live microphone acceptance remains pending; this independent slice does not mark it passed.

Earlier implementation update, 2026-10-26: scoped voice context/buffer continuity is implemented and automatically verified; a short actual microphone/listening check is now required. See [VoiceContinuityGuide.md](VoiceContinuityGuide.md).

Earlier implementation update, 2026-10-26: the first one-floor lifecycle/reset helpers and immutable result snapshot are verified. See [RoundLifecycleGuide.md](RoundLifecycleGuide.md). Session/journey/floor ownership is not implied complete.

Earlier implementation update, 2026-10-26: authored spawn references now share admission/reset lookup, with 48 checks and normal/simulated four-process verification. See [LevelAuthoringGuide.md](LevelAuthoringGuide.md).

Earlier implementation update, 2026-10-26: the first code slice now adds sequence protection to the existing continuous-input RPC. See [InputOrderingTestGuide.md](InputOrderingTestGuide.md) and the recorded verification. The review findings below retain their inspected baseline; the first authored exit-landing binding is now also implemented/verified (see [LevelAuthoringGuide.md](LevelAuthoringGuide.md)). Other spatial bindings and the remaining ownership extractions are still pending. No other proposed extraction is implied complete.

Selected direction, 2026-10-27: future floors have their own room count/layout and radio links. The three-room chain is the current prototype adapter. Start with validated immutable communication data, then migrate scene selection and spatial/wire limits in separate verified slices. See decision 056.

## Recommendation

Keep Unity/URP, NGO and the player-hosted authoritative model. Preserve the working greybox and its tests. Grow a small modular Unity game through behavior-preserving steps: explicit session/run/floor ownership, authored level bindings, focused gameplay components, separate local presentation, and independent voice/platform adapters. Do not attempt a wholesale rewrite or implement deferred features to justify abstractions.

The goal is a mic-centered game for four friends in which sharing incomplete information, rescuing teammates and escaping under a human monster's pressure creates meaningful decisions. A successful network test does not establish that this loop is fun. Four-friend playtests must guide pacing and balance alongside technical work.

## Verified baseline and important correction

| Item | Observed value / boundary |
| --- | --- |
| Unity | 6000.6.6f1, revision d20c9ac777da |
| NGO | 2.13.3 |
| Unity Transport | Manifest requests 2.6.0; `Packages/packages-lock.json` resolves **6.6.0**, source `builtin`; installed PackageCache metadata also reports **6.6.0** |
| URP / Input System | 17.6.0 / 1.20.0 |
| Network shape | One player hosts, authoritative CharacterController movement and gameplay; four participants |
| Input / simulation | Input sent at up to 30 Hz; configured 50 Hz physics; local look and rendered smoothing, no full owner prediction/reconciliation |
| Content | One fixed three-room greybox with gameplay coordinates spread through rule/feature files |
| Code boundaries | 13 `LanPlayer` partial files, 1,335 lines; eight `RoomTestRun` partial files, 780 lines; no project asmdefs/asmrefs found under Assets |
| Verification | Custom Editor rule checks, opt-in development probes, actual local multiprocess suites, simulation and matching-build receipts |
| Steam / Internet | No installed Steam integration or verified Steam/WAN play path |

Earlier prose often called Transport 2.6.0 installed; that is the requested version, not the resolved package in this checkout. Preserve historical logs, correct current descriptions, and record resolved packages in future receipts. Do not upgrade/downgrade packages during a structure change. A clean-clone build remains a future reproducibility check.

## Product direction and remaining decisions

Bora selected the following direction:

1. **Separate journeys with several floors**, referencing SCP. Treat a journey as one match/run and a floor as one encounter within it. An escape from a nonfinal floor must be distinguishable from overall survivor victory. **Keep the same monster throughout a journey.** Exact number of floors and final-ending condition are not selected.
2. **Some puzzles require simultaneous actions at different stations**, with a **slower solo fallback route** when too few survivors remain free. Retain free movement and takeover unless a later rule changes them. This selects a new puzzle capability, not permanently assigned rooms or simultaneous requirements for every puzzle.
3. **Prisoners return on the next floor.** Bora first described a team loss, then tentatively suggested a bonus when everyone survives, canceled if anyone is imprisoned. Record this as a possible missed reward rather than inventing item loss or a journey timer. No concrete penalty/reward policy is approved yet.
4. **Certain floors offer a way to rescue some eliminated survivors.** This rules out assuming elimination is always permanent until a new journey. It does not revive every eliminated player automatically. Eligibility, number, cost and mechanics remain future design work.

The essential ownership direction is now clear. Before implementing transitions/recovery, apply the selected full-health/zero-capture floor-entry reset for free/prisoner survivors; resolve special eliminated-player rescue restoration, arrival protection, final journey completion and intermission communication. Escape timeout or no free survivors will end the whole journey and return everyone to the lobby. Before implementing the possible reward, resolve whether it is wanted, which moment evaluates it and what it grants. Shared current PvP lobby/results voice is now implemented and synthetically verified; physical microphone/listening acceptance remains pending. Future between-floor intermission communication still needs its own rule. No further product answer is required merely to start the first behavior-preserving foundation slice.

Preserve the current one-floor prototype while extracting the architecture. Cross-session saves, item carryover, permanent progression and unspecified SCP rules must not be inferred. The unresolved details do not block input-ordering protection or extracting current level bindings.

Bora selected an initial 1440p/120 FPS target on the current Windows PC (nominal 8.33 ms), measuring standalone host/client separately. [PerformanceNotes.md](PerformanceNotes.md) records the read-only reference snapshot and unmeasured status; detailed percentile/load acceptance remains to be established. Windows remains the daily test target; shipping Mac support is a separate commitment from the earlier LAN acceptance.

## Findings and risks, in practical priority order

These are code/document findings and change risks. They are not claims of newly reproduced runtime failures.

| Priority / trigger | Evidence | Consequence and action |
| --- | --- | --- |
| Before more structural work | `Specification.md` and `Design.md` mix old eliminated-CCTV, future-only wall and wait-at-every-stage text with later amendments | Use [CurrentRules.md](CurrentRules.md) as the consolidated baseline. Keep chronological decisions/progress for history. |
| Early network correctness check | `LanPlayer.cs:153` sends unreliable input; its validation has run/life epochs but no within-epoch packet sequence | A delayed older packet can overwrite more recent axes/aim. Reproduce reversed/duplicate delivery and add a bounded sequence/freshness policy before implementing prediction. Do not make movement reliable merely to enforce order. |
| Before a larger or second map | `RoomLayout.cs:11`, `EscapeRules.cs:8`, `RoomCapture.cs:8`, `DefenseState.cs:36`, `CctvRules.cs:17`, `WallCrossingTracker.cs:8` encode locations/room counts | A moved visual room could retain old voice, capture or outcome bounds. Extract validated scene bindings, starting with one spatial rule. |
| Before floors/results | `RoomTestRun.cs:89` resets all feature and life state; `RoomPvpLobby.cs:93` returns directly to lobby and clears monster identity | Separate connection lifetime, a run's roster/roles/result, and floor-local objectives. Do not use the live lobby roster as a completed result record. |
| Before coordinator extraction | `LanPlayerLife.cs:84` checks outcomes immediately after capture; `RoomTestRun.cs:64` checks after finale update; decision 019 preserves server processing order | Characterize close capture/rescue/arrival/timeout cases before centralizing transitions. Preserve equality-at-deadline behavior and current priority unless a gameplay change is approved. |
| Before voice expansion | `LanVoice.cs:132–190` changes one global revision and clears all streams when a player's profile changes | Movement between rooms can interrupt unrelated speech. Measure this with moving/talking players. Scope invalidation to affected streams without allowing stale forbidden audio. Do not simply remove the current safety flush. |
| Before latency-sensitive content | `LanPlayer.cs:172–202` simulates only on server and smooths rendered pose | Smoothness does not remove input latency. Measure remote-owner movement and attack feel under delay before selecting prediction/rewind work or reconsidering the framework. |
| Before new devices/UI | `LanPlayerInteraction.cs:14–75` switches on concrete device types; `LanPlayer.cs:95–145` owns UI rectangles, keys, camera/input and RPC dispatch | Extract local action input and interaction dispatch while retaining server checks; avoid adding every new device to the player class. |
| Before art replacement | `CctvPrivacy.cs:16–22` requires a named object and exact renderer/text counts; device views are built as runtime primitives | Use explicit private-display markers and prefab/scene references, preserving fail-closed feeds. Separate rule transitions from visuals, including terminal solve notification currently issued through `Show`. |
| Before an information-hiding playtest | `LanVoiceInput.cs:206–210` shows participant role/life and, outside restricted camera UI, room/area diagnostics during PvP | This gives information the intended communication game should control. Implemented for normal PvP voice-panel labels in PVP-HUD-v30; neutral diagnostics remain. Received profiles are unchanged, so this addresses normal UI disclosure only. Do not change the approved voice permission rules to hide a debug display. |
| Before tuning / distribution | Settings are split across constants and prefab fields; diagnostics compile alongside runtime types | Introduce validated rules definitions and explicit diagnostic bootstrapping. Verify development and nondevelopment builds when isolating tests. Current guards are not evidence of an active release cheat path. |

Room Greybox now assigns sector and acoustic labels from explicit server-side volumes. The current communication asset still limits the playable topology to its three sectors. Bora chose four sectors for the first distinct Floor 2, and its authoring fixture exercises four labels without enabling live admission. [Voice area guide](VoiceBoundsGuide.md)

Round voice now identifies the accepted floor/layout, the journey floor ordinal and the semantic communication graph. The journey fixture replays old uploads and forwarded frames with the current stamp and revision. The two-floor journey loads its own ventilation maze geometry, device poses, and four-sector coverage on Floor 2. [Floor voice evidence](Verification/VoiceFloorEvidence.txt)

## Proposed ownership and dependencies

These are responsibility boundaries, not a mandate to create an interface or assembly for each box immediately.

```mermaid
flowchart TD
    Platform[LAN or Steam session adapter] --> Session[Session and participant roster]
    Input[Local input and UI] --> Requests[NGO action validation]
    Session --> Coordinator[Authoritative run and floor coordinator]
    Requests --> Coordinator
    Requests --> Player[Player movement and life]
    Requests --> World[Puzzle and world devices]
    Coordinator --> Player
    Coordinator --> World
    Content[Authored level bindings and rules] --> Coordinator
    Content --> World
    Content --> Voice[Server voice routing]
    Player --> Voice
    Coordinator --> Voice
    Player --> State[Replicated current state]
    World --> State
    Coordinator --> State
    State --> Views[Local camera, models, UI and sound]
    Voice --> Playback[Permitted voice playback]
```

| Owner | Owns | Must not own |
| --- | --- | --- |
| Session | Connection lifecycle, ready roster, participant identity, admission/version check, host loss | Puzzle progress, camera or per-floor victory |
| Run/match coordinator | Run ID, original participants, role assignment, active phase, terminal result | Scene-specific coordinates, meshes, raw microphone capture |
| Floor encounter | Current content identity, puzzle instance, objectives, devices, timer, reset/cleanup | Steam account identity or saved player preferences |
| Player gameplay | Authoritative body/aim, life/captures/protection, validated action context | HUD layout, global device creation or connection transport choice |
| Local presentation | Input focus/cursor, own camera, spectator/station camera, HUD, sound, local settings | Permission to deal damage, rescue, unlock or finish a run |
| Voice | Explicit capture/codec, server recipient policy, bounded transport/playback | Gameplay role authority, saved speech by default, permissions derived from a remote camera |
| Content/configuration | Stable content IDs, reusable rules and scene references | Mutable live round state stored in shared project assets |

Prefer serialized scene references and explicit composition at a level root to broad singleton lookups. Small typed calls/events are sufficient; no universal event bus or dependency-injection framework is required. Keep existing NetworkBehaviours as adapters while helpers are extracted. Partial files cannot be split across assemblies as if they were separate components.

## Lifecycle and state contract

The one-floor test runs Lobby → Running → Lobby. The optional two-floor test runs Lobby → Floor 1 → elevator descent with a Ready vote from every connected player → Floor 2 → Lobby with a result. Both floors use the same authored scene. [Journey test guide](JourneyTestGuide.md)

`RoomJourneyProgression.cs` evaluates boarding, floor outcomes and elevator departure on the server. Capture and disconnect handlers request an immediate outcome check. The regular server update also checks for movement onto the landing and changes in the Ready count.

Proposed flow once distinct floor scenes are available:

```mermaid
flowchart LR
    Lobby --> PrepareJourney
    PrepareJourney --> LoadFloor
    LoadFloor --> Playing
    Playing --> Escape
    Escape --> FloorCleared
    FloorCleared --> Decide{Journey complete?}
    Decide -->|No| Transition
    Transition --> LoadFloor
    Decide -->|Yes| JourneyResults
    JourneyResults --> Lobby
```

In the current test, the host ends the journey on timeout or no free survivors. Monster departure interrupts without a winner. On entry to Floor 2, free and imprisoned survivors reset to full health and zero captures. The monster assignment and spectator access persist. A scene loader, special eliminated-player recovery and reward details remain open.

- A connection ID identifies a network connection, not a permanent Steam player or saved-run participant. Keep platform identity mapped at the session boundary. Persistent account identity is not needed for the current LAN refactor.
- Each action carries the necessary run/floor/life generation. Derive the sender from the validated connection/NGO RPC receive context and a server-owned participant mapping, never trust a player identity claimed in a client payload. Continuous inputs also need monotonic ordering; one-shot actions need duplicate/rate handling appropriate to their effect. Reject old actions rather than applying them to a new floor or rescued body.
- One authority accepts an irreversible outcome once and captures an immutable result snapshot: participant IDs, assigned roles, outcome, reason, run/floor ID and relevant content/rules version. Results must survive later lobby roster changes. This is not a statistics database.
- A floor-clear snapshot records which survivors were free, imprisoned and eliminated at the accepted transition. Prisoner return is a distinct transition policy; a possible reward policy can later inspect the agreed snapshot/time without rewriting the transition itself. Apply any future reward/cost once on the server, never once per client or load retry. A failed load/retry must not duplicate rewards, apply a cost twice or silently heal everyone. Do not implement a currency/inventory to fill an undecided reward.
- Keep participant/life records across floors even when their physical avatar is absent or spectating. An eliminated survivor may return only through an explicitly authorized recovery mechanism on an eligible floor. That transition advances life generation, cancels stale requests and rebinds camera/body/voice permissions. Capture-count/protection restoration needs a selected policy. Do not make the ordinary prisoner transition silently revive eliminated players; do not assume every eliminated survivor is eligible for a special rescue.
- Reset preflights required references/spawns, closes gameplay input, invalidates old requests, cancels held interactions and leases, moves players safely, resets feature state, validates readiness and then reopens gameplay. Explicitly stop on missing required state; do not partially continue with a silent success. Preserve current order until characterization tests justify an equivalent extraction.
- Feature cleanup is idempotent on end, disconnect, unload and rehost. Timers and delayed callbacks must carry their generation. Every listener/stream/camera registration has an owner and a matching teardown path.
- Feature snapshots carry enough run/floor/version context that a client cannot combine a new-floor life state with an old-floor device or camera state. Atomicity inside one NetworkVariable does not make several independent snapshots atomic together; presentation/input readiness must account for their arrival order.
- Use authoritative time for gameplay deadlines and a local monotonic clock for local presentation/device work. A paused frame or time-scale change must not silently rewrite a game rule. Consolidating existing clocks is a separate tested step.
- A round starts with a complete roster. Monster departure interrupts an ongoing round. Survivor departures remove those players from the outcome counts. A strictly expired finale defeats everyone. Otherwise the host evaluates zero free survivors or all free survivors at the exit.
- Preserve stock neutral Host as a separate diagnostic mode. Do not let diagnostic role overrides or a solo rule leak into PvP.

For future scene changes, use NGO's integrated `NetworkSceneManager`, track the full expected roster through scene completion and player readiness, and handle timeout/failure explicitly. Server scene-loaded alone is not proof every client is ready. Keep a persistent session root and one active gameplay floor initially; additive streaming of many floors is unnecessary. Loading choices do not implement floor revival or progress carryover. See [official scene management](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/basics/scenemanagement/using-networkscenemanager.html).

## Content and gameplay extensibility

Author a level in Unity using a root binding component: room/acoustic volumes, radio links, spawn/holding transforms, exit volume, clue displays, cameras, devices and wall presets. Keep scene Transforms/colliders in those bindings. Use ScriptableObject assets for reusable rules/content definitions; copy validated values into runtime state, rather than mutating an asset during a round. Unity documents ScriptableObjects as data assets: [manual](https://docs.unity3d.com/6000.6/Documentation/Manual/class-ScriptableObject.html).

Room identity, acoustic area and radio adjacency are distinct concepts. The existing room chain is the first authored graph, with current exact boundary behavior preserved. It must remain possible to add an acoustic partition without renumbering every room. Unknown/out-of-map areas continue to deny voice.

Validation checks unique IDs, required references, expected player spawns, access to clues/cells/exit and every approved wall layout. Graph connectivity is only one check; actual body clearance, collider motion and doorway traversal must also pass. An unoccupied sweep must still be required immediately before a wall changes. Do not relocate authored scene objects unexpectedly from a builder; preserve the current builders' existing-asset behavior.

Keep the communication puzzle specific at first: a seeded/configured puzzle instance owns its answer and preserved progress; each board presents the information intended for that station. Record the server-selected puzzle variant and content/rules version for reproduction; do not rely on every client consuming Unity's global random stream identically. Add a second puzzle type before introducing a general puzzle framework.

For the selected simultaneous capability, propose distinct server-validated station participants and a shared completion condition. One survivor must not count twice by rapidly switching stations or replaying requests. The server evaluates overlapping valid participation, not client wall clocks. Releasing E, leaving reach, capture, elimination, disconnect or a floor change cancels the affected participation; old holds cannot complete a new puzzle. Exact hold duration and grace interval are not yet approved. A completed puzzle remains completed; losing a player must not silently regenerate its answer. Validate each puzzle's required participant count against the supported roster and selected recovery rule before starting it.

The approved slower solo route must be an authored alternative with its own actions/progress, not a silent instant completion or newly generated easier answer. Its activation conditions and duration are still design work. Preserve information already learned when switching routes. Test capture/rescue while a station is held, loss of the second operator, a remaining survivor using the fallback, and restoration of a teammate without duplicate progress. Playtest whether groups deliberately abandon teammates because the fallback or recovery/reward rules make that optimal; adjust through an explicit balance decision. Future special rescue opportunities do not automatically cancel the current no-free-survivor defeat rule.

Interaction should identify actor, target/device, action and current generation, then validate phase, role/life, distance, line of sight, cooldown and access policy on the server. This provides a narrow future place for a security-card permission without implementing inventory, doors or traps now. Holding an interaction needs explicit start/continue/cancel behavior; capture, leaving reach, releasing E or changing floor cancels it.

A future flashlight-visible monster should extend a defined visibility/attack policy, separate from visual effects. Seeing a model, being audible, and satisfying attack defense are different rules. Do not infer them from camera render results or silently modify the accepted fixed viewing cone.

## Networking, voice and trust

Retain NGO for the current foundation. Changing frameworks before measuring a concrete blocker discards verified integration and introduces migration risk. Keep the network-facing boundary narrow enough to evaluate a different movement/transport solution if the measurements require it.

Keep immediate local look and current host/spectator smoothing. Investigate owner movement prediction/reconciliation only against an explicit latency target and actual collision/door/wall behavior. Client anticipation alone must not be described as full rollback/replay prediction; [Unity distinguishes the two](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/advanced-topics/client-anticipation.html). Preserve server-authoritative capture/rescue/outcomes; attack rewind would require a separate fairness decision and bounded historical state, not an unreviewed timestamp supplied by a client.

Voice currently sends 16 kHz mono PCM16 in 320-sample frames at up to 50 frames/s. That is **32,000 bytes/s (256 kbit/s) per continuously speaking source before overhead**, per network copy. Host fan-out adds copies according to permitted recipients; a four-player limit does not eliminate the need to measure traffic and audio quality. This is arithmetic from `VoiceAudioBuffer`, not a bandwidth benchmark.

Keep capture, codec, recipient policy and delivery separable. Preserve sequence/size/rate checks, bounded buffers, explicit microphone enable and mute. Test route changes without muting unaffected conversations. Before Internet voice adoption, compare a maintained codec solution and Steam Voice on actual audio quality, latency, platform support and integration effort. Steam Voice compresses/decompresses audio but does not deliver it: [Valve documentation](https://partner.steamgames.com/doc/features/voice). Recording/replay remains deferred.

Steam identity/lobby/invites, NGO replication and the Steam transport are distinct responsibilities. Keep direct LAN as a diagnostic adapter. Before adopting an adapter, pin a tested revision and prove connection, host loss, matching content, voice and scene lifecycle using two Steam accounts. No Steam App ID or SDK dependency is needed for this document/refactor stage. [Valve networking documentation](https://partner.steamgames.com/doc/features/multiplayer/networking) describes transport options; it does not certify our package combination.

The current protocol string is compatibility checking, not authentication. A future Steam adapter must validate the mapping between platform identity, lobby admission and transport peer. Do not put credentials in the present approval payload: [NGO documents that approval data is not inherently encrypted/authenticated](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@2.13/manual/basics/connection-approval.html). Private friend sessions remain the planning context; public browsing/matchmaking would require a separate product decision.

This is initially a trusted friend-host model. Server validation restricts ordinary clients but cannot make a malicious host impartial. Do not promise anti-cheat secrecy from camera masks or a client-side puzzle mapping. Public matchmaking, competitive integrity, dedicated hosting, moderation and stronger information minimization would need their own threat model and scope decision.

## Practical project organization

Use a few boundaries first: Rules, Runtime, Editor and optional development diagnostics/tests. Runtime can use feature folders for Session, Players, World, Voice and Presentation without immediately creating an assembly for every feature. Extract pure rules from NGO serialization only when doing so gives meaningful independent tests; retain network structs/adapters until wire migration is deliberate.

Assembly definitions can enforce dependencies once they are acyclic. Preserve `.meta` GUIDs, scene/prefab links, NetworkBehaviour ordering, generated RPC/serialization compatibility and the launcher receipt. Moving a network type between assemblies may require a protocol bump and matching clients even when gameplay is unchanged. Do not combine that with a rules change. [Unity assembly guidance](https://docs.unity3d.com/6000.6/Documentation/Manual/assembly-definition-files.html).

The existing custom checks remain valuable. Add standard machine-readable test reporting and small conventional test assemblies incrementally; do not replace the whole suite to change its framework. A future CI build requires a suitable Unity runner/license and secured credentials, not an assumed free service. Record Unity/resolved packages, content/rules identity and source revision with each build.

Separate production UI from debug controls. Use Input System actions and one local mode owner for gameplay, menu, terminal, station and spectating; maintain current keys initially. Keep local sensitivity/mute settings outside server state. Add remapping, audio controls and accessibility presentation in explicit later slices without overriding gameplay information restrictions.

## Validation gates

| Scenario | Required evidence before calling the relevant change complete |
| --- | --- |
| Existing game survives refactor | Relevant current Editor checks and real local-process suites pass; manual checks still pending remain pending; original arena checked when shared code changes |
| Out-of-order/duplicate input | A newer stop/aim command cannot be replaced by an older packet; wraparound, rehost, capture/rescue and input timeout cases covered |
| Reset / result lifecycle | Repeated start/end/rehost, disconnect, capture during rescue/station use, stale commands and exact timeout equality produce one valid result with no surviving lease/callback |
| Simultaneous participation | Distinct eligible survivors occupy required stations concurrently on the server; duplicate/stale holds and one-player multi-station attempts fail; interrupted participation cancels; approved reduced-team fallback prevents a stalled floor |
| Future floor recovery | Only approved prisoners/special-rescue targets return, monster identity persists, old life/floor input is rejected, camera/voice permissions are rebound, and retries cannot duplicate recovery or a future reward |
| New content binding | Relocate the same test content and prove spawn, voice area, interaction, wall, capture and exit follow it; required routes physically traversable |
| Voice route transition | Affected forbidden speech is rejected/flushed; unaffected conversation continues; mute and camera/body separation preserved; synthetic routing and actual mic quality tested separately |
| Editor iteration | Enter/exit Play repeatedly with domain reload on and off; no duplicate callbacks, devices, camera/audio listener or stale static state |
| Assembly / diagnostics isolation | Development fixture remains runnable, nondevelopment build excludes functional test hooks, references/receipts and protocol mismatch rejection work |
| Network feel | Measure remote-owner action-to-visible-movement, correction behavior, attack feedback and speech under documented RTT/jitter/loss; report frame-time versus network delay separately |
| Performance | Profile representative standalone host and client separately on agreed hardware; record CPU/GPU frame time, percentiles, GC allocations and memory over repeated rounds. Four windows on one PC are a functional fixture, not four-machine FPS evidence |
| Gameplay value | Four friends complete repeated rounds; record whether communication mattered, solo solving, prisoner/eliminated waiting, role enjoyment, camping and fairness. Do not invent balance thresholds before the playtest |

Domain-reload-off needs deliberate static/event cleanup; this is particularly relevant to our Editor-first workflow. [Unity lifecycle documentation](https://docs.unity3d.com/6000.6/Documentation/Manual/domain-reloading.html).

## Small implementation sequence

Each row is a separate reviewable slice with its own checks and commit. These are proposed work items, not completed implementation.

1. **Record the contract:** consolidate current rules, correct resolved-version reporting and record multi-floor journeys with one monster throughout, some simultaneous puzzles with a slower solo route, prisoner return and special eliminated-player rescue on selected floors. Keep the optional survival reward tentative and preserve unsettled recovery/failure details. This review supplies the documentation portion only.
2. **Close the input-ordering gap:** first demonstrate reverse/duplicate arrival, then add sequence/freshness protection while preserving speed, collision, RPC authority and life/run fences. Update protocol/clients if the payload changes. This is the recommended first code slice and does not depend on floor choices.
3. **Extract one authored spatial binding:** start with room/acoustic lookup or exit bounds; the same greybox must behave identically. Prove relocation before moving the next spatial subsystem. Do not implement all level authoring at once.
4. **Make lifecycle ownership explicit:** characterize current races/reset order, extract coordinator helpers and an immutable result snapshot, retaining existing network adapters and one-floor behavior. Implement the selected journey design only after its recovery/failure rules are resolved in a separate floor slice.
5. **Separate one feature's state and presentation:** move its references into a prefab/binding and keep cleanup explicit. Extend the pattern to interaction dispatch, rules settings and local input/camera only after the first feature passes.
6. **Validate voice continuity and Internet feel early:** investigate scoped routing invalidation and run measured latency/voice checks before committing to large content production. Decide prediction/codec/Steam spikes from evidence; they may run before further component extraction when playtests identify a blocker.
7. **Enforce ready boundaries:** isolate diagnostics, introduce minimal asmdefs/test reporting and check release builds/receipts. Add a second small authored test layout to prove reuse, not a full new floor progression system.

Do not begin cards/traps, new monster types, jumpscares, permanent progression or general map generation as part of this foundation work. Their approved future seams are described above; their gameplay remains in [DeferredFeatures.md](DeferredFeatures.md).

## Alternatives and revisit conditions

| Choice | Recommendation now | Revisit when |
| --- | --- | --- |
| Keep growing partial classes vs incremental extraction vs rewrite | Incremental extraction preserves the verified game and exposes ownership | A specific extracted boundary demonstrably cannot support selected content |
| NGO vs a different framework | Retain installed NGO; measure input latency and prediction effort | A measured target cannot be met at acceptable complexity; compare alternatives in an isolated spike first |
| Player-hosted vs dedicated server | Retain friend-hosted authority; no migration | Public/competitive play, host reliability or moderation requirements justify operational cost |
| Authored floors vs procedural generation | Authored bindings and verified wall layouts | Playtests establish sufficient content/replay needs and a solvability-validation approach |
| Full inventory/ability platform vs narrow extensions | Only explicit interaction/access and visibility policy boundaries | A real second item/monster/mechanic requires shared behavior |
| Broad rewrite vs risk-first stabilization | Input ordering, map bindings and lifecycle characterization first | Evidence shows a cheaper verified path; do not use a line count alone to justify replacement |

The design remains reviewable, not certified mistake-free. The protection against mistakes is explicit ownership, recorded decisions, small changes, adversarial boundary checks and honest playtest evidence.

The round voice context now fences topology changes even when participants reuse room and area IDs. The existing graph guard limits play to the current topology until an alternate live graph has its own tests.
