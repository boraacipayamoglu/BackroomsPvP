# Current game rules

Reviewed 2026-10-29 against `bd55a1d` plus the facility expansion and Bora's decisions in this chat. This is the consolidated current reference. It separates the working prototype from approved future direction and unresolved choices; it does not claim future features are implemented. If an older passage in `Specification.md`, `Design.md` or an early decision conflicts with a later accepted rule below, use the later rule. New explicit user decisions take precedence and should update this file.

Bora selected floor-specific room counts/layouts and radio links on 2026-10-27. The current three-room chain remains the playable prototype while the definition foundation is migrated.

Working rhythm confirmed: continue resolved work without stopping at manual-test boundaries, keep pending checks explicit, and commit/push important verified changes. After important coding blocks, design the next expansion together. On 2026-10-29 Bora selected connected rooms/corridors, distributed existing stations and a dedicated holding area with two rescue approaches. Bora then requested a larger facility, approved **90 × 90 m** and a provisional **120-second escape countdown**. These supersede the earlier 30 m footprint and 60-second escape setting. Visual redesign is explicitly deferred while level design is developed. See [FacilityLevelPlan.md](FacilityLevelPlan.md) and [FacilityLevelGuide.md](FacilityLevelGuide.md); current verification is tracked in Checkpoint.md.

## Intended experience

- A Backrooms-inspired horror/puzzle game for friends using microphones, with a human monster creating pressure on survivor exploration, communication and rescue.
- Current supported gameplay: four participants, one random human monster and three survivors. No AI/PvE. Different player counts and a second monster need separate design and validation.
- PC/Steam is the intended destination. LAN is implemented; Steam is not installed or verified. Windows is the regular development target. Mac builds are made when a Mac test is planned; earlier Windows–Mac LAN/voice acceptance is not proof that every current feature has a matching Mac build.
- The initial performance target is **1440p / 120 FPS** on Bora's current Windows PC, with standalone host and client measured separately. It is not yet achieved/measured; see [PerformanceNotes.md](PerformanceNotes.md).
- RoomGreybox is one authored floor within a 90 × 90 m envelope: the southern entrance/service rooms connect to Records/Security, the Relay/Maintenance spine and Control/Loading. Existing puzzle/support stations are distributed through these spaces; Holding has two side approaches. Three sector/acoustic memberships and the 1↔2↔3 radio chain remain. See [FacilityLevelGuide.md](FacilityLevelGuide.md). Final art, human chase balance and further floors remain future work. General procedural generation is outside current scope.
- Bora selected **separate journeys, each containing several floors**, referencing SCP as inspiration. A new journey is distinct from advancing a floor within one journey. **The same player remains the monster throughout a journey.** Escape timeout or no free survivors ends the whole journey and returns everyone to the lobby; this future scope was selected on 2026-10-26. Exact floor count and final ending still need rules; do not import unspecified SCP mechanics.
- Bora selected **simultaneous actions at different stations for some puzzles**, with a **slower solo fallback route** if too few survivors remain free. This does not assign permanent rooms, replace every puzzle or implement simultaneous puzzles yet. Exact fallback interaction/timing remains to be designed.
- **Imprisoned teammates return on the next floor with full health and a fresh capture count (zero).** Bora confirmed this reset on 2026-10-26. Bora also confirmed that free survivors receive the same full-health/zero-capture reset. Eliminated survivors remain eliminated until a special rescue. These are future floor-entry rules; same-floor rescue remains unchanged. Bora initially requested a team loss, then suggested an optional reward when everyone survives, canceled if even one teammate is imprisoned. The reward is tentative; no item deduction, time penalty or concrete reward is selected. Its evaluation timing/eligibility and value remain unresolved. Any floor-arrival protection, reward details and special-rescue restoration still need separate rules.
- **Some floors will offer a way to rescue some eliminated survivors.** This is a selected future capability, not automatic revival on every floor or permanent elimination for the whole journey. Exact eligible players, limits, mechanism and restored state remain to be designed.
- Floor progression, prisoner return and new puzzle mechanics remain unimplemented. The present one-floor prototype keeps its accepted behavior during foundation refactoring.

## Implemented provisional rules

These rules are the baseline to preserve during refactoring. Numerical values are approved prototype settings, not final balance.

| System | Current behavior |
| --- | --- |
| Session / lobby | A player hosts. Exactly four ready participants are required to start PvP. The host starts a fresh round and one participant is randomly assigned monster. Mid-round joins are rejected. |
| Disconnect | Any participant leaving an active PvP round interrupts it without a winner; remaining connected players return to the lobby. Host loss ends the connection. No seamless host migration or active-round reconnect recovery. |
| PvP voice-panel information | Other rows show player identity and local mute controls; their role/life/room/acoustic-area diagnostics are hidden. Own normal role/life remains, with no location numbers. Ordinary Host retains diagnostics; existing CCTV/spectator controls are preserved. |
| Voice context | Shared lobby/results voice for all joined players; active-round spatial/role/life restrictions retained. Session/scope/run identity fences both audio directions. Unrelated party movement/join changes preserve unaffected speech. Old/future contexts are rejected; opt-in/PTT/mute retained. Live listening acceptance pending. |
| Round result | One server-accepted result preserves the original participants/monster, reason, departure and round/content context independently of later lobby joins. New rounds retain the last result; rehosting clears it. No statistics, floors or recovery added. |
| Spawn content | Four authored Room 1 anchors serve both admission and round reset, with the original positions and east-facing heading. Invalid whole-set definitions block admission/reset before mutation; build checks validate clearance/support. Other map regions remain fixed prototype data. |
| Movement / actions | Clients request actions; the server validates and owns movement, damage/life, interactions and outcomes. Continuous input is sequenced so older/duplicate valid-context packets cannot overwrite accepted input or refresh its timeout. Camera smoothing is presentation, not movement prediction. |
| Puzzle | Room 1 symbols, Room 2 translation mapping, Room 3 code input. Open access, no assigned rooms; another free survivor may take over. Clues/progress persist after capture/elimination. Solo completion is possible. |
| Puzzle variation | A fresh round changes the mapping; reconnect does not regenerate the active puzzle. Wrong codes do not reset progress. The technical symbol-message UI is hidden in PvP. |
| Attack | Left click, 2 m reach, 1 s cooldown. Server evaluates the survivor's fixed 100-degree viewing cone and clear line of sight at processing time. No visibility hold or flashlight requirement. Camera FOV does not change this rule. |
| Injury / capture | A seen hit injures a healthy survivor; a further hit captures. An unseen hit captures immediately. Injury persists without automatic healing or a speed penalty. First capture imprisons; second capture eliminates for the round. |
| Capture content | Three explicit foot anchors in the dedicated Holding room preserve survivor roster order, skipping the monster. Their required local foot bounds move with the authored set; they are no longer confined to the original Room 1 rectangle. Invalid whole-set data blocks reset/capture before mutation; unknown players have no fallback destination. Owned holding visuals follow valid points and release on despawn. Capture/rescue life rules remain; multi-floor recovery stays deferred. |

| Rescue | A free teammate holds E for 2 s, within 2.5 m and with clear line of sight. Rescue restores full health, preserves capture count and grants 3 s protection. |
| Escape | Correct code opens the exit and starts a 120 s PvP countdown with flashing warnings. Every currently free survivor must be on the landing. Prisoners/eliminated teammates do not block victory. Capture/elimination recalculates that count. The landing grants no individual escape state or immunity. Its foot bounds now come from an authored exit volume, retaining the default region. |
| Outcomes | Before expiry, no free survivors means monster victory. All remaining free survivors on the unlocked landing at or before the deadline means survivor victory. Strictly after the deadline everyone is defeated, with no winner. There is no monster speed boost. Disconnect is an interruption, not an escape shortcut. |
| Restart | Current results return to the lobby. A new host-started round resets puzzle/world/life/captures and chooses roles again. This does not define future between-floor persistence. |
| Electrical defense | Auxiliary Power switch (sector 1) activates the original front Power zone (sector 3) for 8 s, halving monster speed inside. Activation cooldown is 20 s. Monster can hit the Maintenance fuse (sector 2); a survivor holds E for 2 s to repair it. Authored local foot bounds follow the same root as its marker/targets, retaining the default location. |
| CCTV | A free survivor uses a physical station; one operator at a time. Three fixed views use authored pose anchors and hide puzzle information gathered through an explicit saved clue-root reference, independent of its object name. Invalid fixed-feed bindings disable station use; first-person spectating retains its independent privacy checks. Operator voice/hearing follows their body, not the viewed room. No security card is currently required. |
| Warning lamps | Station operator uses R/button to flash the selected room's yellow lamp for 3 s. Everyone can see it. Shared 45 s team cooldown, reset each round. No sound or automatic monster tracking. |
| Eliminated spectating | During active rounds, eliminated survivors spectate survivors and the monster in first person. No normal voice/game audio, visible puzzle displays, CCTV-station access or warning control. After the round, shared lobby/results voice is available. |
| Wall | One wall at Room 1–2 has two layouts, each retaining a 1.5 m passage. A free survivor crossing either way queues the other layout. It waits for all bodies to clear the swept area, then applies and starts a shared 5 s cooldown. Busy/cooldown crossings are ignored; monsters do not trigger it. Reset to A each round. Host diagnostic button can bypass automatic cooldown but not occupancy checks. |
| Local presentation | F toggles the flashlight. Owning-host and spectator smoothing are enabled. Saved local sensitivity is 0.25x–3x; vertical inversion is optional. Final lighting, models, UI and sound remain later. |

## Voice and information boundaries

- During active rounds (and ordinary Host technical mode), free/injured and imprisoned survivors transmit and hear proximity speech in the same acoustic area and within the provisional 8-unit range.
- Survivor radio connects adjacent rooms bidirectionally: 1 ↔ 2 ↔ 3. Same-room radio and direct 1 ↔ 3 radio are excluded. A Room 2 player relays information by speaking; packets are not automatically relayed onward.
- During active rounds, the monster hears nearby survivor proximity speech, but cannot transmit or use radio. Eliminated survivors neither send nor receive normal voice.
- Explicit microphone enable, push-to-talk and local mute are present. Microphone use is the intended social experience; a hard microphone admission gate is not implemented or newly approved.
- PvP lobby/results provide shared voice to all joined participants regardless of room, role or life state. Hold V with app focus, including with Esc/menu open; B is round radio only. Mic enable is explicit; focus loss or a forbidden round state can stop capture, and returning to the lobby does not restart it. Group playback is nonspatial and excludes self echo. See [LobbyVoiceGuide.md](LobbyVoiceGuide.md) and decisions 048–049.
- Camera position cannot grant voice or interaction permissions. Server-filtered voice must not be broadcast to forbidden recipients and merely muted at playback.
- Voice-panel information hiding is presentation only: received profiles still carry fields needed for unchanged permissions. It does not provide secrecy against modified clients or a trusted host.
- CCTV/spectator clue hiding is a normal-client presentation rule, not protection against modified clients or a trusted host inspecting data. External friend-group voice chat cannot be prevented by these rules.
- Voice recording/replay/deception is not implemented or approved for capture. It needs its own preference, retention and mute decisions.

## Status and working agreement

The earlier accepted tests remain accepted. Timed-escape UI, optional simulation-menu UI, Editor mouse feel/persistence, automatic-wall feel and four-friend full-round balance remain pending as listed in [Checklist.md](Checklist.md). Encouragement or permission to continue does not mark those checks as passed.

Use small runnable changes, preserve behavior during foundation refactors, report written/compiled/automated/manual evidence separately, and commit/push checked important changes. Bora explicitly directed on 2026-10-26 to continue even when a manual check is pending or needed. Keep those checks pending, continue resolved work, and ask about consequential unresolved gameplay; a pending human check alone is not a stop/approval gate. This overrides earlier wait-for-test wording without treating continuation as a pass. Use Editor/local Windows checks where suitable and build Mac only for a planned Mac test.

[DeferredFeatures.md](DeferredFeatures.md) retains later requests, including cards, remote doors/traps, flashlight redesign/monster variant, jumpscares, floors/revival, further wall layouts, elevator/siren and Steam. [FoundationPlan.md](FoundationPlan.md) is the architecture recommendation, not an implemented redesign. Historical reasoning remains in [Decisions.md](Decisions.md) and [Progress.md](Progress.md).

## Current communication authoring boundary

RoomLayout.VoiceBounds now owns the current three-room communication footprint. Server body feet determine replicated room/area profiles. The default outer faces remain inclusive; doorway planes −5 and 5 belong to the higher room. Outside/invalid data is unassigned and denies spatial voice; required invalid data blocks host/admission/reset before mutation. Existing shared PvP lobby/results voice remains independent of spatial bounds. Acoustic areas still match rooms and radio remains the adjacent 1↔2↔3 chain. This is not a second map, separate acoustic partitions or a graph editor; see [VoiceBoundsGuide.md](VoiceBoundsGuide.md).

## Current wall presentation boundary

RoomTestRun.WallPrefab now supplies the current wall mesh, renderer and solid collider, created/released once per run network lifetime. Required invalid data blocks round reset/start and shifts. Existing two poses, occupied sweep, automatic crossings/cooldown, cancellation and 1.5 m passages are preserved. Spatial coordinates still belong to the original wall/doorway rules; see [WallPresentationGuide.md](WallPresentationGuide.md).

## Current communication definition boundary

The current radio policy/default room-to-area lookup now use an immutable three-room definition. Rooms, acoustic memberships and direct radio edges are independent in the data model; this preserves the current chain and one-area-per-room behavior. Alternative graphs and partitioned/shared areas are data tests only. Runtime floor selection, arbitrary spatial coverage and wire-parser generalization remain future steps. See [FloorCommunicationGuide.md](FloorCommunicationGuide.md).

## Current saved communication binding

RoomLayout.Communication now supplies an explicit saved asset and cached immutable copy to live spatial profiles and routing. Missing/invalid/unsupported data blocks hosting, admission, reset and spatial voice; party voice remains available. Current capability requires the original three-room topology until spatial/packet integration expands. Arbitrary authored graphs remain data only. See [FloorCommunicationAssetGuide.md](FloorCommunicationAssetGuide.md).
