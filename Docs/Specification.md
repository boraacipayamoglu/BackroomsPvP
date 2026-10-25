# ROLE AND WORKING AGREEMENT

Current-reference note, 2026-10-26: this document retains the supplied specification and chronological amendments. Read [CurrentRules.md](CurrentRules.md) for the consolidated current rules and [FoundationPlan.md](FoundationPlan.md) for the architecture proposal. Later accepted amendments supersede earlier conflicting passages here, including eliminated-player CCTV, pauses after every stage and automatic-wall status. The new direction is separate multi-floor journeys with the same monster throughout, some simultaneous station puzzles with a slower solo fallback, prisoner return next floor and special rescue of some eliminated survivors on selected floors. An optional survival reward is tentative. Those future mechanics are not implemented by this documentation update.

You are an experienced Unity 3D/C# game developer and multiplayer systems architect. We are building a PC/Steam PvP horror-puzzle game focused on communication, paranoia, and a Backrooms-inspired atmosphere.

Communicate with me and maintain project documentation in English.

Work in small, runnable, verifiable steps. For each step, explain its purpose, the files involved, the required Unity scene/Inspector setup, and how to test it. Inspect the existing project before assuming files, classes, interfaces, or dependencies.

Distinguish between code that has been written, compiled, and tested in the game. Never report an unperformed check as successful. Do not move to the next stage until the current acceptance criteria have been verified. If something fails, resolve the relevant issue before changing unrelated systems.

Explicitly identify significant decisions that change gameplay. Handle routine implementation details independently. If later testing invalidates an earlier decision, propose the necessary revision.

Keep concise project documents for the current game design, development plan, decisions, and progress. Do not rely on remembering the entire conversation. Clearly distinguish confirmed requirements, provisional test settings, and unresolved questions.

Testing/build preference confirmed 2026-10-20: build Mac versions only when a Mac test is planned. Test local behavior in the Editor or a single Windows instance. Use local multiple-instance checks for networking where sufficient; request two physical computers only for relevant multiplayer or cross-platform validation, not for every feature.

Editor-first preference confirmed 2026-10-21: provide Unity Play mode instructions for local gameplay tests. Do not prepare downloadable Windows builds for every test. Build when standalone performance, packaging, platform or appropriate multiplayer validation needs it.

Version-control preference confirmed 2026-10-20: commit meaningful project changes after the relevant checks and report the commit hash, clearly noting anything still unverified. Keep generated caches, logs and builds out of Git.

GitHub follow-up 2026-10-21: the user expects these commits to be visible in the existing GitHub repository. Publish checked project changes to its existing main branch and verify the remote; distinguish local commit status from successful push status.

Design updates confirmed 2026-10-23: the user accepted the lobby and symbol controls, then clarified that the intended game is for friends using microphones, referencing Big Walk as inspiration. The symbol pad is retained only as a technical test tool and hidden in PvP. This supersedes the original requirement for a microphone-free gameplay alternative. Microphone availability is an intended play requirement, not yet a lobby admission check. A future monster type may require flashlight illumination to be seen; the current attack test does not.

# 1. CONFIRMED PRODUCT DIRECTION

Capture prototype decisions confirmed 2026-10-23: persistent injury with no automatic healing or speed penalty; first capture to a marked Room 1 holding spot; a free teammate aims within 2.5 m with clear line of sight and holds E for two seconds to rescue; rescue restores full health, preserves the capture count and grants three seconds of protection; second capture eliminates for the round. No free survivors remaining produces a monster win and return to the lobby. Jumpscare visuals/audio are deferred for this mechanical slice. These provisional choices resolve the corresponding open questions below; later balance remains separate work.

- Engine: Unity 3D, C#.
- Initial rendering setup: Universal 3D/URP.
- Target platform: PC/Steam.
- The game is asymmetric PvP. A real player controls the monster.
- AI monsters and PvE are outside the current scope.
- Initial prototype: four total players—one monster and three survivors.
- Initial map: a small environment built from simple geometry, with three puzzle rooms and an exit.
- The first objective is to test whether sharing information and escaping under pressure from a human-controlled monster is enjoyable.

After the initial prototype works, evaluate support for three to six total players. Always distinguish total participants from survivors. Three total players means one monster and two survivors, requiring a two-stage puzzle chain.

A two-player PvP match leaves only one survivor and does not provide the same cooperative communication experience. Do not claim two-player support until that mode has been designed separately. A second monster is also a separate balancing experiment.

# 2. CORE GAME LOOP

Players join a lobby, receive their roles, and start the match. Survivors enter the environment together through an elevator.

Survivors:
- Explore the map and hide from the monster.
- Exchange information between rooms.
- Solve the puzzle while rescuing teammates when necessary.
- Unlock the exit and attempt to reach the elevator.

The monster:
- Locates survivors.
- Pressures their communication and puzzle progress.
- Chooses its approach angle and attack timing.
- Disables defensive systems when necessary.

Match start, victory, defeat, results, and restarting must exist in the first complete playable version.

# 3. GAMEPLAY SYSTEMS

## A. Room Layout and Shifting Walls

Rooms remain fixed in the initial prototype. Once the core experience works, add walls that shift as players pass through designated corridors, separating the group between puzzle rooms.

Start with a few predefined, verifiable wall configurations. General-purpose procedural map generation is outside the initial scope.

Automatic trigger slice approved 2026-10-25: a free survivor crossing the Room 1–2 doorway in either direction queues the other existing layout; apply after the moving area is clear, then begin one shared five-second cooldown. Crossings while waiting/cooling down are ignored. Monsters do not trigger. Reset to A each round, retain the host diagnostic button, and support ordinary Host for a solo Editor check. Further layouts and animated movement remain later. See decision 031 and `AutomaticWallTestGuide.md`.

Wall transitions must:
- Avoid trapping players inside geometry.
- Preserve the routes required to reach terminals, switches, cells, and exits.
- Produce consistent gameplay states for every connected player.
- Have defined behavior when a player occupies the transition area.

## B. Communication Chain and Variable Puzzles

In the standard three-survivor puzzle:
- Room 1 sees the symbols.
- Room 2 uses its terminal to translate those symbols into numbers.
- Room 3 enters the resulting code to unlock the exit.

The information-processing sequence is 1 → 2 → 3.

For the initial communication test, radios connect adjacent rooms: 1 ↔ 2 ↔ 3. Players can request clarification, but Rooms 1 and 3 cannot communicate directly. A strictly one-way radio chain remains a separate design variant to compare later.

Symbols, mappings, or codes may change between rounds. Generated puzzles must be solvable, and a problematic round must be reproducible for debugging.

Current user direction (2026-10-23): design normal friend-group play around microphones. Do not expose the symbol/message pad in PvP. Keep the existing pad in technical Host mode for testing; its implementation is not a commitment to a production non-microphone mode.

Do not treat randomized codes as proof of replayability. Test whether repeated rounds still create meaningful communication and decisions.

## C. Visibility-Based Attacks and Jumpscares

The monster attacks at close range.

- If the target does not see the monster under the defined visibility rules, a successful attack can immediately capture the survivor and trigger a jumpscare.
- If the target sees the monster, the first normal hit injures them; a second successful hit captures them.
- Once capture is confirmed, the jumpscare cannot be escaped.
- Attack range and cooldown must be configurable.

“Seeing” must be an explicit gameplay rule rather than an attempt to infer whether the player mentally noticed the monster. Use the target’s own viewing direction, unobstructed line of sight, and distance.

Before implementing this system, define the detection angle, required visibility duration, flashlight requirement, and the moment at which an attack is evaluated. Changing the visual camera FOV must not silently change defensive effectiveness.

Test attack fairness during rapid camera turns and network latency.

## D. Electrical Barriers and Fuse Boxes

Survivors can activate a barrier protecting a puzzle area from a switch elsewhere in the environment.

- The barrier has a defined active duration and reuse rule.
- Entering it can temporarily blind or slow the monster.
- The monster can attack a fuse box at another location to disable the protection.

Before testing this feature, define its effective area, duration, cooldown, and whether disabled fuses can be restored during the round.

Test whether the monster can reproduce the same camping problem outside the barrier, beside a cell, or at the switch. The defense must create a genuine opportunity for survivors to make progress.

## E. Capture, Imprisonment, and Rescue

Use these provisional rules for the first test:
- First capture: play the jumpscare and send the survivor to a cell.
- Rescue: return the survivor to play while preserving their capture count.
- Second capture: permanent death for the remainder of the round.

These values may change through testing and must not be scattered throughout the code as hardcoded constants.

Define injury duration, the rescue interaction, health after rescue, and a brief protection rule against immediate recapture.

If no free survivors remain and rescue is impossible, end the match in defeat.

## F. CCTV for Eliminated Players

Permanently eliminated survivors can later use a CCTV system.

- They cannot communicate with living survivors through their normal microphone or radio channels.
- They can trigger a warning light or a predefined in-world radio sound.
- An initial test may use a shared team cooldown of 45 seconds for these interactions. This value is provisional.
- CCTV must not continuously reveal every monster position or disclose hidden puzzle information.

Add this system after the core PvP loop works.

## G. Proximity Voice and Voice Playback Deception

The monster can hear nearby survivor speech within the designed acoustic boundaries.

Treat proximity voice and radios as separate channels. Create a sender/receiver permission table covering living survivors, imprisoned survivors, eliminated players, and the monster.

Do not assume that in-game communication restrictions can prevent external friend-group voice chat.

Voice playback deception is a later feature:
- After capturing a survivor, the monster can replay a short excerpt of that player’s recently transmitted speech through another radio.
- Use a bounded, temporary audio buffer enabled through an explicit player preference.
- Define retention and deletion conditions. Persistent voice storage is outside the initial design.
- Respect microphone and mute preferences during playback.
- If no usable recording is available, a prerecorded game sound may be used instead.

Do not treat microphone levels as device-independent measurements of physical sound pressure. Build the monster’s basic hearing around in-game action sounds, then test microphone-based detection separately.

## H. Final Escape

First prototype rules approved with corrections on 2026-10-25:
- A correct code starts a 60-second server-owned escape countdown and flashing visual exit warnings.
- The monster receives **no speed boost**.
- All remaining free survivors must be on the existing landing at or before the deadline. Imprisoned/eliminated teammates do not block victory.
- Expiry gives **everyone defeat**, with no winning team. Late arrival cannot reverse expiry; arrival exactly at the deadline wins for survivors.
- Normal no-free-survivor monster victory before expiry and disconnect interruption stay as before.
- Wrong/repeated codes do not extend the timer. New round/rehost resets it. Neutral Host remains the untimed technical test.

Siren audio, elevator behavior, next floors and possible prisoner revival are later work. Resolve their rules before implementation. The original faster-monster suggestion is superseded by the explicit no-boost choice.

# 4. RULES THAT PREVENT UNWINNABLE STALLS

Every valid gameplay state must allow progress or rescue, or lead to an explicit defeat. Players must not remain indefinitely in a match that can no longer be completed.

Design and test these cases:
- The only survivor in a room is captured.
- A player holding necessary information dies or disconnects.
- Every survivor is imprisoned.
- A rescue route becomes inaccessible.
- A switch or terminal task loses its assigned player.

Possible solutions include preserving information at terminals, reassigning responsibilities, or opening access for another survivor. Choose the simplest consistent solution for the current prototype. Do not silently regenerate an active puzzle when player availability changes.

# 5. TECHNICAL FOUNDATION

Separate the responsibilities of:
- Steam lobby, invitations, and identity.
- The networking framework that synchronizes game objects and state.
- The transport that carries data through Steam.

Recommend NGO or FishNet based on the actual Unity version, maintenance status, Steam integration, and voice-routing requirements. Verify current official documentation and record the selected versions.

The initial architecture may use a player-hosted server that makes the final decisions about critical gameplay rules.

- Clients submit action requests rather than directly determining damage, death, rescue, or match results.
- The server validates role, distance, current state, cooldown, and other relevant conditions.
- Walls, terminals, and player states must have synchronizable current state, rather than relying solely on one-time messages.
- Voice recipients are determined by room, role, and life state.
- Joining an ongoing match is not a required feature of the initial version.
- If the host disconnects, the match may end with a clear explanation. Seamless host migration is outside the initial scope.
- When another player disconnects, apply the defined task reassignment or match-ending rule.

# 6. DEVELOPMENT ROADMAP

## Stage 1 — Project and Rules

Inspect the existing project. Document the PvP scope, role/room distribution, player life states, and technical options.

Acceptance:
The initial experiment has a clear scope, and critical failure scenarios have defined outcomes.

## Stage 2 — Connection and Basic Controls

Implement host/client connectivity, first-person movement, flashlight controls, and a small voice-routing experiment.

Acceptance:
Separate computers can connect, players control only their own characters, and voice reaches the intended recipients.

## Stage 3 — Communication Puzzle in Fixed Rooms

Implement three rooms, variable symbol mappings and the radio chain. The earlier microphone alternative was tested and then retained only in technical mode following the 2026-10-23 direction change.

Acceptance:
The puzzle can be completed, and player loss produces a defined continuation or match-ending outcome.

## Stage 4 — First Complete PvP Match

Implement the human-controlled monster, basic attacks and capture, minimal rescue, an exit, victory/defeat, and restarting.

Acceptance:
Four players can play a complete match from beginning to end.

## Stage 5 — Attack and Defense

Develop the detailed visibility rules, injuries, jumpscares, rescue balance, and barrier/fuse system.

Acceptance:
Attack outcomes are understandable, defenses create opportunities for progress, and camping scenarios have been tested.

## Stage 6 — Map Changes and Final Escape

Implement controlled shifting walls, access checks, and the enhanced escape sequence.

Acceptance:
Wall changes do not make the match impossible, and the finale can be completed from supported starting positions.

## Stage 7 — Selected Additional Features

Develop CCTV and voice playback deception as separate small tasks.

Acceptance:
Each feature contributes to the core experience without breaking existing rules. Features may be postponed if their value is not demonstrated.

## Stage 8 — Expansion and Validation

Evaluate supported player counts, disconnects, latency, settings, performance, and Steam test distribution.

Acceptance:
Every supported player/role configuration has been verified, and known critical issues have been resolved.

Treat a second monster as a separate experiment. Do not implement the entire roadmap in one task.

## Basic escape amendment - 2026-10-24

The user selected: every remaining free survivor must reach the exit. They clarified that if a survivor dies on the way, the survivors at the exit can still win. For the current prototype, all healthy/injured survivors must be together on the unlocked landing; imprisoned/eliminated teammates do not count. Capture/elimination recalculates the requirement immediately. Another free survivor outside still prevents victory, and zero free survivors is a monster win. The landing grants no individual escape state or immunity. A disconnect remains a no-winner interruption. Both team results return connected players to the lobby for a fresh host start. These rules govern the basic landing prototype; the enhanced elevator/timer finale remains deferred.

## Continuing through the checklist - 2026-10-24

The user accepted the escape behavior generally and explicitly confirmed that one imprisoned survivor must not block the others winning at the exit. This rule was already implemented and covered by the real four-process escape fixture. Possible revival on a later floor is a future idea; no floor transition or revival rules are selected or implemented. The current connected new-round start resets everyone as before.

The user authorized continuing through small checked checklist items without stopping for acceptance after every item. This supersedes the earlier blanket instruction to wait before every subsequent stage: continue within resolved rules, preserve pending human checks as pending, and ask when a consequential gameplay choice is unresolved. Meaningful changes still need appropriate validation, commits and GitHub push.

The user approved the next defense prototype: a separate Room 1 switch activates a marked zone around Room 3's terminal for 8 seconds; it halves monster movement speed inside the zone. Activation has a 20-second cooldown. The monster can hit a Room 2 fuse to disable it; a survivor holds E for 2 seconds to repair it. This is the next small gameplay implementation, not the enhanced escape or next-floor system.

Follow-up on 2026-10-24: the user deferred the local microphone and electrical-defense human checks and authorized continuing. Keep those tests pending and remind the user after this implementation step finishes. They selected **Leave jumpscares for later** when asked about the proposed capture close-up. No capture visual/audio effect is approved in this step. Prepare repeatable Editor/local-client playtests while preserving the current gameplay rules.

CCTV decision, 2026-10-24: the user selected the first view-only CCTV step for eliminated survivors. Use three fixed doorway views selected with 1–3, normal voice/audio unavailable, and puzzle boards/terminal information hidden from the feeds. Warning lights and other CCTV interactions remain later. Microphone and defense human checks remain deferred, and jumpscares remain explicitly deferred. This does not select a next-floor revival or enhanced escape rule.


CCTV warning amendment, 2026-10-24: the user approved R/button activation of a three-second yellow warning lamp in the selected camera's room, visible to everyone including the monster. Use one shared 45-second team cooldown, reset each round. There is no sound or automatic monster tracking. This supersedes the earlier view-only boundary only for this limited warning interaction; other CCTV interactions, jumpscares and next floors remain deferred.


CCTV station/spectating amendment, 2026-10-24: Bora accepted electrical defense, the Editor local-client launcher, local microphone setup, CCTV and the lamp. They replaced eliminated-player CCTV with a world station usable by free survivors. Eliminated players may instead spectate survivors and the monster, selecting first-person views when asked. Their normal voice/game audio restrictions and hidden puzzle displays remain in place. Station voice/hearing follows the living user's physical position. Security cards granting door/trap permissions are deferred; implement only the basic station now. Maintain `DeferredFeatures.md` for requests left for later.

Spectator/layout amendment, 2026-10-25: Bora generally accepted first-person spectating but reported lag or low FPS and requested behavior like SCP:Secret Laboratory. Prioritize smooth rendered movement/look, mouse target cycling and a player list, preserving the accepted no-audio/no-puzzle/no-station limits. The CCTV console must not obstruct the symbols; relocate it to Room 1's west wall. Verify this follow-up before advancing to the next gameplay item.

Shifting-wall prototype amendment, 2026-10-25: Bora approved one wall near the Room 1–2 doorway, a host-only button selecting two layouts, a passage at least 1.5 m wide in both, postponing changes while a player occupies the swept area, and resetting each round. Automatic triggers are later. Use ordinary Host for solo Editor checks and matching local clients for replicated geometry/reset checks. This does not approve the full map-changing system or enhanced escape finale.

Timed escape amendment, 2026-10-25: Bora accepted the first 60-second visual escape proposal but explicitly changed timeout to defeat for everyone and removed the monster speed boost. Keep the accepted landing/free-survivor rule and exact-deadline survivor priority. Siren audio, elevator and floors remain later. See the current section H and `EscapeFinaleTestGuide.md`.
