# Shared project checklist and deferred ideas

2026-11-09 — Current build: a continuous industrial labyrinth with three landmarks, textured CCTV housings and a scene-authored shifting doorway. The short two-floor journey is playable with the same map twice. Use [Checklist.md](Checklist.md) for the current state and [Checkpoint.md](Checkpoint.md) for verification.

2026-11-07 — A disconnected original survivor can rejoin an ongoing round as a spectator. They immediately follow a living teammate and can switch among living survivors. The server keeps the original roster, puzzle progress and escape deadline. Monster departure interrupts the round. [Spectator rejoin guide](SpectatorRejoinGuide.md)

2026-11-01: **JOURNEY-ROSTER-v52** separates original participant IDs/roles from current connection bindings and modes. The server commits the roster only after a successful reset, retains a closed result snapshot and clears it on despawn. Life remains separate from connection state. Implemented, compiled and automatically verified: 138 roster checks, normal/simulated 47-command roster runs, selected existing regressions and Editor four cycles / 108 assertions pass. Known simulated join stall and recorded Search errors remain separate. At v52 every disconnect ended the round. [Guide](JourneyRosterGuide.md), decision 080.

2026-11-01: LAN identity foundation **IDENTITY-v51** implemented; automatically verified: 116 identity checks, normal/simulated 28-command identity runs, selected gameplay/compatibility tests and Editor four cycles / 108 assertions pass. The retained simulated pre-approval stall remains unresolved. Persisted local profiles map to server session participant IDs, duplicate active claims are rejected, and the Editor launcher assigns distinct profiles. At v51 players rejoined through the lobby. LAN claims are not account authentication. Returning spectators may use future special rescues; promotion rules remain deferred. [Guide](LanIdentityGuide.md), decision 079.

The reconnect policy selected on 2026-11-01 is now playable over LAN. A returning survivor spectates living teammates, departing survivors leave the free count, and monster loss interrupts the journey without a winner. [Spectator rejoin guide](SpectatorRejoinGuide.md)

Latest foundation, 2026-11-01: read-only puzzle completion observation, with the existing code terminal as the only supported producer. Selected native verification passes; an initial simulated rejoin timeout remains unresolved despite the passing unchanged repeat. Future solved puzzles/gates stay solved/open for the rest of their floor, including teammate capture/elimination; unfinished simultaneous actions may reset. New content remains deferred. See [PuzzleSourceGuide.md](PuzzleSourceGuide.md), decisions 076–077.

Updated 2026-10-31. This is our shared record of completed work, checks still to do and features left for later. Keep this checklist current as work progresses. An idea here is not permission to implement it now. Add new deferred requests here and link the relevant decision when work begins.

Scope: four-player PvP with one human-controlled monster and three survivors. AI monsters and PvE are outside the current scope.

The current playable environment is the reversible continuous 90 m labyrinth trial in RoomGreybox; see [LabyrinthTrialGuide.md](LabyrinthTrialGuide.md). Existing gameplay is connected there, with session-owned devices appearing after hosting. The previous room facility is preserved at tag `layout-facility-rooms-2026-10-30` and documented in [FacilityLevelGuide.md](FacilityLevelGuide.md). This is a replacement blockout of the same floor. The deferred mechanics below remain deferred. Human layout/chase/rescue balance and the 1440p/120 FPS target remain unverified.

Current trial requested on 2026-10-30: replace square rooms/names with one large labyrinth, Sector A/B/C and Camera 01–10. Correct CCTV distance clipping and show active use with a red camera LED. This does not bring forward cards, remote doors/traps, floors or final art. Human layout preference remains pending.

Latest selected expansion, 2026-10-31: three puzzles available from the start; each new solve opens the next of three gates into substantial new labyrinth sections, and the countdown begins after all three solves. Items may defend, improve movement or grant special access, with exact rules undecided. Monster entry restrictions depend on type. Bora chose to keep visible features deferred and continue foundation work. See [FloorProgressGuide.md](FloorProgressGuide.md), decisions 072–073.

Latest foundation/presentation, 2026-10-31: one authored code-puzzle slot, compact backed sector signs and ten wall/ceiling CCTV mounts. Selected native verification passes; visible extra puzzles/gates/items remain deferred. See [PuzzleSlotsAndMountsGuide.md](PuzzleSlotsAndMountsGuide.md).

## Working rhythm and next expansion

On 2026-11-10 Bora confirmed that this chat should continue through automatically verifiable work and ask about consequential gameplay or layout decisions. Keep hands-on checks pending and work on independent items while they are outstanding. Pause for a hands-on check when its result is needed for the next dependent step.

After important verified coding blocks, expand the game together with Bora. Continue resolved work with pending manual checks recorded. Bora selected connected rooms/corridors, distributed stations and a two-approach holding room, then approved a **90 × 90 m** envelope and provisional **120-second escape countdown** on 2026-10-29. This supersedes the previous 30 m expansion limit. [FacilityLevelPlan.md](FacilityLevelPlan.md) records the choices; [FacilityLevelGuide.md](FacilityLevelGuide.md) records the current layout. Ten distributed CCTV feeds were then implemented and automatically verified at Bora’s request; see [CctvCoverageGuide.md](CctvCoverageGuide.md). Bora then selected survivors starting together, a separate monster start without direct sightlines, and a static floor map at Security plus world signs and landmarks. These are now implemented and automatically verified in the following entry/map checkpoint; human readability and chase balance remain pending. See [FloorEntryAndNavigationGuide.md](FloorEntryAndNavigationGuide.md). Visual redesign stays deferred while level design is the focus. Another floor and the deferred mechanics below remain separate.

Journey structure selected on 2026-10-30: a fixed sequence ending in a final escape, with shared transition voice. The two-floor test implements this sequence in one scene. The final game's floor count, distinct layouts and ending presentation remain open. See decisions 068–069 and 082.

Future replayability direction selected on 2026-10-30: a small pool of authored layout variants, chosen at journey start. This remains unimplemented; the current facility is one layout. See decision 067.

Latest foundation, 2026-10-30: the current floor now has an explicit immutable floor/layout identity and an accepted-round content snapshot, automatically verified. This prepares authored variants while the current scene remains the only playable layout. See [FloorContentGuide.md](FloorContentGuide.md).

## Foundation review and selected direction

Current verified checkpoint: [Checkpoint.md](Checkpoint.md). Bora explicitly requests continuation even when a manual check is needed or pending. Preserve its unverified status, continue resolved work, and ask about consequential unresolved decisions.

The saved PC-reset work has resumed and the capture-anchor slice is now verified. The historical checkpoint is retained in [CaptureBindingWorkInProgress.md](CaptureBindingWorkInProgress.md). Pending physical listening/feel checks remain pending and do not stop resolved work.

- [x] Inspect the current structure and record the foundation proposal: [FoundationPlan.md](FoundationPlan.md). This is a completed design review, not an implemented refactor.
- [x] Consolidate existing rules and later decisions in [CurrentRules.md](CurrentRules.md).
- [x] Protect movement/aim/held input against old/duplicate packet arrival; first foundation code slice implemented and verified. See [InputOrderingTestGuide.md](InputOrderingTestGuide.md).
- [x] Extract the first authored spatial binding: exit landing, with warning placement and preserved default geometry. See [LevelAuthoringGuide.md](LevelAuthoringGuide.md).
- [x] Extract four authored spawn anchors shared by admission and round reset, with invalid-data guards and relocation/rejoin/rehost verification. See [LevelAuthoringGuide.md](LevelAuthoringGuide.md).
- [x] Extract the first one-floor transition/reset helpers and immutable accepted result, with baseline and normal/simulated lifecycle verification. See [RoundLifecycleGuide.md](RoundLifecycleGuide.md).
- [x] Expand the original three fixed CCTV views to ten distributed facility views with paired scene warning anchors, independent declared voice sectors and named 1-9/0 selection. Preserve independent spectator privacy. Final normal/simulated four-peer, actor/privacy render, warning and Editor checks pass; human coverage usefulness remains pending. See [CctvCoverageGuide.md](CctvCoverageGuide.md) and [CctvAuthoringGuide.md](CctvAuthoringGuide.md).
- [x] Bind three capture foot points explicitly, preserving default pads/labels and capture/rescue rules. Validate before reset/life mutation, reject unknown-player fallback and verify actual moved capture/rescue/elimination and cleanup. See [CaptureAnchorGuide.md](CaptureAnchorGuide.md).

- [x] Replace CCTV private-clue global name lookup with a validated saved scene root. Preserve hidden surface ownership, renamed-root setup and GPU redaction. See [PrivateClueBindingGuide.md](PrivateClueBindingGuide.md).

- [x] Extract the three-room voice footprint into a required scene binding. Default edges/routing preserved; server-only relocation, invalid data, existing permission/lifecycle and Editor checks passed. See [VoiceBoundsGuide.md](VoiceBoundsGuide.md). Separate acoustic partitions and a radio graph editor remain future work.

- [x] Extract shifting-wall mesh/collider ownership into a required prefab. Preserve current poses, sweep and triggers; verify actual prefab passages, full-cycle GPU comparison and network/Editor cleanup. See [WallPresentationGuide.md](WallPresentationGuide.md). Spatial wall/device bindings remain separate work.

- [x] Bind a saved floor communication asset to the current scene. Cache immutable copies; deny missing/unsupported topology before host/admission/reset and spatial voice. Verify restored packets, party independence and actual rejected admission. [FloorCommunicationAssetGuide.md](FloorCommunicationAssetGuide.md).

- [x] Add immutable floor communication data and route current default radio/area lookup through it; 554 checks plus real multiplayer/Editor regressions. [FloorCommunicationGuide.md](FloorCommunicationGuide.md). Custom scene selection, spatial regions and wire limits still need integration.

- [x] Save explicit voice volumes for the current labyrinth and verify irregular and radio-only areas with server-owned classification. Alternate live floor graphs still need a topology permission context. [Voice area guide](VoiceBoundsGuide.md)

- [x] Centralize current floor progress and preserve the accepted starting puzzle ID. 355 policy/binding checks, normal/simulated 35-command progress fixtures and selected regressions pass. Three-puzzle gates and countdown eligibility are data policies only; new world content stays deferred. See [FloorProgressGuide.md](FloorProgressGuide.md).

- [ ] Extract remaining authored level bindings and explicit session/journey/floor ownership in small behavior-preserving changes.
- [x] Implement scoped voice invalidation and verify unchanged proximity/radio streams plus former-context rejection.
- [ ] Required short live mic/listening check for the new voice context format: [VoiceContinuityGuide.md](VoiceContinuityGuide.md). One Editor and one local Windows client suffice.
- [x] Separate electrical defense presentation into an explicitly bound prefab, preserving its existing state/authority and verified appearance.
- [x] Extract the defense slow-zone spatial binding; default boundary/appearance preserved and translated switch/fuse/zone verified with normal/simulated peers. See [DefenseZoneGuide.md](DefenseZoneGuide.md).
- [x] Verify current development/nondevelopment helper exclusion, network signatures and release/mixed admission; guard dynamic probe installation. See [BuildFlavorGuide.md](BuildFlavorGuide.md). Full release QA remains separate.
- [x] Check real Editor Play-mode cleanup with domain reload on/off; retain separate Unity Search engine-error limitation. See [EditorLifecycleGuide.md](EditorLifecycleGuide.md).
- [x] Enforce the first engine-independent rules assembly and hash both gameplay DLLs in schema-3 launcher receipts. See [RulesAssemblyGuide.md](RulesAssemblyGuide.md).
- [x] Hide other players' normal PvP voice-panel role/life/location diagnostics; retain own status, mute and existing station/spectator controls. Presentation-only; see [PvpInformationGuide.md](PvpInformationGuide.md).
- [x] Add the first machine-readable lifecycle join snapshot: original runner outcome, barriers, historical events and log hashes on success/failure. [JoinDiagnosticsGuide.md](JoinDiagnosticsGuide.md). This is partial reporting; full suite reports/CI and the earlier intermittent timeout cause remain pending.

- [x] Add opt-in development admission/scene/readiness traces to existing session paths and reports, without changing retry/timeout/transport policy. [SessionTraceGuide.md](SessionTraceGuide.md). The old intermittent timeout remains unconfirmed/unfixed; this records stages for a recurrence.

- [ ] Further feature/assembly boundaries, machine-readable test reporting and a second authored layout remain pending.
- [x] Implement shared PvP lobby/results voice: opt-in V for all joined participants, retained round restrictions and explicit session/phase fences. 2,995 checks, normal/simulated 51-command tests and regressions pass. [LobbyVoiceGuide.md](LobbyVoiceGuide.md).
- [ ] Physical listening/UI check for the new shared lobby/results voice, including return after monster/eliminated states. Automated delivery is verified; no microphone was opened by tools.

Bora selected separate journeys, the same monster throughout and a healthy, zero-capture return for free or imprisoned survivors. These rules are playable in the two-floor test. Simultaneous station puzzles with a slower solo fallback, special rescue for eliminated or rejoined survivors, and the possible team reward remain deferred. [Journey test guide](JourneyTestGuide.md)

## Completed and functionally accepted

Checked items below have been implemented and accepted in the supplied user checks. This does not imply final art, balance or a complete four-friend playtest. Detailed evidence stays in [Checklist.md](Checklist.md) and [Progress.md](Progress.md).

- [x] Windows–Mac LAN joining, independent player control, replicated movement, disconnect/rejoin and host restart.
- [x] Proximity voice, acoustic separation, role/life restrictions and mute. The original adjacent-room radio rule is superseded by provisional same-sector-only radio; automated verification is complete; physical listening remains pending. See [SameSectorRadioGuide.md](SameSectorRadioGuide.md).
- [x] Local microphone setup and input meter; launch three local Windows clients from Unity.
- [x] Flashlight F toggle, three-room greybox, host camera smoothing and E-operated test panel.
- [x] In-world symbol clues, changing symbol-to-number mapping, code terminal and exit gate. Microphone communication remains the PvP direction.
- [x] Four-player lobby with a randomly selected monster.
- [x] Monster attacks, seen/unseen hit rules, injury, capture, two-second held rescue, protection and second-capture elimination.
- [x] Survivor victory when every remaining free survivor reaches the exit; prisoners and eliminated players do not block it. Monster victory when none remain free; connected round restart.
- [x] Electrical defense switch, slowing zone, monster-disabled fuse and held repair.
- [x] Survivor CCTV station and room warning lamps; eliminated players cannot use CCTV or warning controls.
- [x] Smooth first-person spectating of survivors and the monster for eliminated players.
- [x] Manual two-layout doorway wall with an open passage, occupancy-safe waiting and round reset.

## Implemented, with human checks still to do

These features have compilation and automated verification recorded. The unchecked boxes mean the user check is still pending, not that implementation is missing. Permission to continue or praise alone does not mark a test as passed.

- [ ] **Industrial labyrinth and camera finish:** judge how the concrete, steel and yellow accents read while walking, whether the landmarks help after a wrong turn, and how the cameras look at normal distance. [Labyrinth guide](LabyrinthTrialGuide.md)
- [ ] **Code terminal window:** check the look, keypad and keyboard controls in one Editor. [Code terminal guide](CodeTerminalTestGuide.md)
- [ ] **Security access and current voice:** listen to a camera announcement nearby and check five-degree aiming feel. Verify physical listening with the updated floor and party voice rules, including intermission. [Security access](SecurityAccessGuide.md) · [Journey](JourneyTestGuide.md)
- [ ] **Performance:** measure host and client separately at 1440p against the 120 FPS target. [Performance notes](PerformanceNotes.md)
- [ ] **Timed escape:** check the 120-second countdown, flashing exit warnings and everyone-defeated timeout. No monster speed boost. Use the Editor plus local clients for the PvP round: [EscapeFinaleTestGuide.md](EscapeFinaleTestGuide.md).
- [ ] **Optional network simulation menu:** check enabling the preset, the visible indicator and clearing it when leaving Play mode. Automated delayed-network runs already passed: [NetworkConditionsTestGuide.md](NetworkConditionsTestGuide.md).
- [ ] **Mouse controls:** choose comfortable sensitivity, check vertical inversion and confirm saving across Editor Play restarts. One Editor is enough: [MouseControlsGuide.md](MouseControlsGuide.md).
- [ ] **Automatic doorway wall:** in ordinary Host, cross the Room 1–2 opening, step clear, wait five seconds and return through the other opening. Check the feel in one Editor. Both directions, occupied waiting, cooldown, monster exclusion and resets already have automated coverage: [AutomaticWallTestGuide.md](AutomaticWallTestGuide.md).

## Next shared playtest

- [ ] Play a complete round with four friends and record communication, pacing, camping, combat/rescue and defense balance findings before choosing tuning changes.

Use the Unity Editor for local checks and local Windows clients where multiplayer behavior matters. Build for Mac only when a Mac test is planned. The deferred features below remain possible later steps, not a fixed implementation order.

## Ideas explicitly left for later by Bora

| Feature | What was requested | Status / choices still needed |
| --- | --- | --- |
| Further texture and layout work | Refine the industrial labyrinth and design distinct floors together | The current labyrinth has concrete, brushed steel, yellow accents, three landmarks and ten textured cameras. Navigation feel and the visual palette need player feedback. The first distinct Floor 2 will have four radio sectors. Its route layout is open. [Labyrinth guide](LabyrinthTrialGuide.md) |
| Additional security-card permissions | Consider more actions for a carrier at the CCTV station | The card currently opens three shortcuts in person and unlocks CCTV camera speech. Remote door control and traps remain separate. [Guide](SecurityAccessGuide.md) |
| Remote door control | A suitably authorized station user could open/close doors | Later. Decide which doors, safety against trapping players, cooldowns and monster interactions. The current puzzle exit still follows the solved terminal. |
| Station-controlled traps | A suitably authorized station user might set up or activate traps | Optional later idea. Trap type, placement, targets, limits, counters and cost are unresolved. |
| Flashlight redesign | Change how the light works much later | Deferred after the accepted F-toggle prototype. Appearance, beam behavior and any batteries/visibility rules need a separate decision. |
| Flashlight-visible monster type | One monster type can only be seen using the flashlight | Later variant idea. Define illumination/visibility rules, feedback and type selection before implementation. It does not change the current monster. |
| Capture jumpscares | Final capture visuals/audio; even a placeholder close-up was explicitly deferred | Later. Define presentation and settings separately from the already implemented capture/rescue timing. |
| Multi-floor journeys | Separate journeys, each with several floors and the same monster throughout | Two-floor test playable. Distinct authored floors, the final game's floor count, item persistence and ending presentation remain open. |
| Return of imprisoned teammates | Prisoners return on the next floor | Playable in the two-floor test. Free and imprisoned survivors enter Floor 2 at full health with zero captures. Arrival protection and optional reward remain unresolved. |
| Rescue of eliminated teammates | Some floors provide a way to rescue some eliminated survivors | Direction selected 2026-10-26; not implemented. Eligible players, mechanism, limits and restored state remain open; no automatic revival on every floor. |
| Optional team survival reward | Bora suggested a prize if everyone survives, canceled even if one teammate is imprisoned | Tentative idea. Decide whether to use it, when to evaluate it, exact eligibility and reward. No item deduction or time penalty selected. |
| Simultaneous station puzzles | Some puzzles need simultaneous actions at different stations, with a slower solo fallback when too few survivors remain free | Direction selected 2026-10-26; not implemented. Actions, duration, fallback entry conditions and balance need a small design/test slice. |

## Other existing roadmap entries

These come from the design reference, rather than a new request to implement them:

| Item | Boundary before starting |
| --- | --- |
| Further shifting-wall work | Bora brought forward the first automatic Room 1–2 crossing trigger on 2026-10-25: free survivors, both directions, body-clearance wait and shared five-second cooldown. This slice is implemented; see AutomaticWallTestGuide.md. Additional triggers/layouts, visual sliding and larger map changes remain later and need access checks. |
| Further escape/elevator presentation | Each prototype floor uses the approved 120-second escape with no speed boost. Expiry defeats everyone. Siren audio and a physical elevator remain deferred. |
| Further CCTV signals | Additional sounds or interactions need their own rules. The current yellow lamp uses a shared 45-second cooldown and three-second duration. |
| Voice replay/deception | Optional design idea, not approved speech buffering. Requires explicit preferences and bounded capture, deletion and mute behavior. |
| Steam identity/lobbies/transport | Separate compatibility spike, pinned dependencies, App ID and test-account access; LAN results do not verify Steam. |
| More players or a second monster | Separate experiments after the four-player, one-human-monster prototype. AI/PvE remain outside the current scope. |
| Final art/audio/UI and combat/defense tuning | Use playtest findings; prototype geometry and settings are not final balance. |

## Current boundary

The current foundation includes continuous input ordering and authored exit-landing and spawn bindings, initial lifecycle helpers, immutable round results and automatically verified scoped voice continuity (live listening pending), a first engine-independent rules assembly and PvP voice-panel information hiding. The approved automatic crossing trigger remains part of the existing two-layout doorway wall. Its host button remains a diagnostic override; additional triggers/layouts and animated movement remain later. Eliminated players have no station/CCTV or warning control. Security cards, remote doors and traps are recorded above for later. See `Checklist.md` for implementation/acceptance status and `Progress.md` for verification.

Current acceptance update: Bora accepted the earlier manual wall and spectator tests. Timed escape, optional network menu, mouse and automatic-wall feel checks retain their pending manual status. The 2026-10-26 foundation choices above establish future direction, not runtime implementation or new playtest acceptance. Additional layouts, cards, remote doors/traps, jumpscares and next-floor work remain outside the implemented scope.

- [ ] Selected future foundation: each floor may define its own room count/layout and radio links. Preserve the current prototype during migration; selecting this does not implement additional floors or one-way radio. See decision 056.

Atmosphere and UI polish direction (December 2026): use the same moderately lit, cold fluorescent facility appearance on both floors with local pockets of shadow. Players should use signs or the held map to identify a floor. Prototype a localized fan hum near the intakes and check speech intelligibility there. Review the normal HUD and test controls separately.
