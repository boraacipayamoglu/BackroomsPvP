# BackroomsPvP - a brief for friends

Design snapshot: 31 October 2026. The PDF preserves the earlier friend-facing brief; subsequent technical decisions are tracked in [FloorProgressGuide.md](FloorProgressGuide.md). Companion source for [the two-page PDF](output/pdf/BackroomsPvP-Game-Overview.pdf).

This is a player-facing overview of the current prototype and intended direction. The three-puzzle expansion, items, monster variants, multi-floor journey and jumpscare presentation are planned; this document does not authorize or implement them. The story below is a working premise, not settled lore.

## The pitch and working story

A four-player horror puzzle game for friends: three survivors explore an enormous labyrinth while the fourth friend plays the monster. Talking, getting separated, rescuing each other and choosing when to take a risk are central to the experience.

The survivors are trapped in a maze of familiar-looking interiors that no longer make sense. Opening a barrier reveals more corridors, more uncertainty and another chance to find a way out. They must decipher the place together while a creature hunts them. The intended journey crosses several floors and ends in a final escape. Why the place exists, who the survivors are and the creature's origin remain open story decisions.

## Roles and general logic

- Three survivors explore, describe clues over microphones, solve puzzles, use defenses and rescue teammates. Some future puzzles require simultaneous actions, with a slower solo fallback when too few survivors remain free.
- One human-controlled monster stalks routes, listens for nearby speech and chooses attack timing. There are no AI monsters in the current scope. The same friend remains the monster through the intended multi-floor journey.
- Current attacks distinguish a seen hit from a surprise hit. A seen hit injures a healthy survivor; another hit captures them. An unseen successful hit captures immediately. First capture imprisons, a teammate can hold E for two seconds to rescue, and a second capture eliminates for the round.
- Survivors currently win when every remaining free survivor reaches the unlocked exit before the 120-second escape deadline. Imprisoned and eliminated teammates do not block that win. No free survivors means a monster win; an expired escape timer defeats everyone.
- Proximity voice lets nearby survivors talk and lets the monster overhear them. Current radio reaches the same sector only. Eliminated players spectate in first person without normal round voice. All four can talk in the lobby/results.

## Playable today

The prototype has a continuous 90 x 90 m labyrinth with Sector A/B/C signs, one symbol/translation/code puzzle and one gated exit. It includes owned multiplayer movement, flashlight use, voice/mute, injury/capture/rescue, electrical defense with fuse repair, a shifting wall, ten-camera survivor CCTV with active-camera blinking and warning lamps, first-person spectating and round restart. The artwork is a blockout.

## Planned floor structure - latest direction

Bora selected three puzzles per floor, all available to attempt from the start. Three exit doors stand in succession. Each opened door reveals a substantial new labyrinth section with exploration and possible progression items; the sequence ultimately reaches the exit room. These are large playable sections within a floor, not merely small supply closets or automatically separate true floors.

Concept path: initial maze and all three available puzzles -> door 1 -> new labyrinth section -> door 2 -> new labyrinth section -> door 3 -> new labyrinth section and exit.

Possible finds include defensive tools, movement/speed boosts and keys or security cards for special rooms. Exact effects, item limits and persistence remain undecided. Whether a monster can enter a particular section depends on its type: some special monsters can follow, others cannot. The roster and access rules remain to be designed. A flashlight-visible monster is another previously discussed future variant.

Later on 31 October, Bora selected opening the next gate by unique completed-puzzle count and beginning the countdown only after all three puzzles are solved. Puzzle placement, item dependencies and section connections remain open. The three required puzzles must remain available to attempt from the beginning; the gate layout still needs to be reconciled with that requirement.

## Longer journey

The intended game has a fixed sequence of several floors leading to a final escape. Free and imprisoned survivors begin the next floor healthy with a fresh capture count. Some later floors may offer a special way to rescue eliminated survivors. Shared voice during transitions is selected future direction. Floor count, transition details and revival mechanisms are not implemented.

## Scares and shareable moments

Bora's idea is to make the monster's jumpscare presentation a source of memorable clips: a well-timed ambush, a friend's scream over voice, panicked directions or a rescue that almost fails. A human monster chooses the moment, so friends create the setup and reaction together.

This is the proposed clip-making and player-discovery angle, not a measured growth result. Capture mechanics exist; jumpscare visuals/audio are still deferred. The aim is to make the full game enjoyable while giving players moments they want to share.

## Still to design

Detailed lore, the two additional puzzle mechanics, gate connections and monster access, item effects/carryover, special-room access, the three-puzzle escape duration, monster variants and jumpscare presentation/settings. No gameplay code or scene changes accompany this brief.
