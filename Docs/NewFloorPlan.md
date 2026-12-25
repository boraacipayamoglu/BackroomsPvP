# The new Floor 1 in the real game: plan

**Bora approved this plan on 2026-12-21 (decision 128).** The [build plan](NewFloorBuildPlan.md) lists the work of steps 0 and 1.

Claude wrote a draft. A council of five AI reviewers, each with a fixed role, attacked it in two rounds: a survivor player, a monster player, a network engineer, a builder and tester, and a scope keeper who defends Bora's time. They read the docs and the code and ran nothing in Unity. This is the plan after their changes.

## The way

The new floor stands **beside** today's Floor 1 in the same game, with its own button in the host's lobby. It is first played with today's code puzzle. The stone puzzle follows.

**Changed on 2026-12-22 (decision 130):** the security card, the card doors, the code terminal and the codes are not part of the new floor. The key and the gates replace the card and its doors. The stone puzzle replaces the terminal and the codes. Step 1c had placed them; Bora chose to take them out now, and build v75 has none of them on the new floor. Until the stone puzzle is in the game, nothing opens the exit there. Today's Floor 1 and its tests keep working until the last step.

All five voted for this way. The two others:

- **Puzzle first, no rounds before it works.** The most expensive part would come first, and nobody would know whether the hunt works on this map.
- **Replace Floor 1 now.** The game and its tests would stay broken until everything is moved.

The code puzzle on the new floor is temporary but cheap: the game already knows how to move it to another floor.

## The steps

| Step | What is built | What Bora tries |
| --- | --- | --- |
| **0. Choose a floor** | The game can start a round on a chosen floor and return from it. Tested with today's two floors. | Nothing to see |
| **1a. The saved floor** | The new floor is saved into the game from the same drawing and the same builder as the test floor | Nothing to see |
| **1b. Walk in** | Lobby button, starts, light, dark sight, voice areas, back to the lobby | A short walk as survivor and as monster: is it as dark as the test floor? Yes (Bora, 2026-12-21) |
| **1c. A full round** | Holding, card doors, paper map, code puzzle, exit. No shifting wall and no test panel (decision 129). The card, the card doors and the code puzzle were taken out again in build v75 (decision 130) | A round in four windows, then **the first evening with friends on the new floor**. Bora's round on 2026-12-22: the paper map is readable and the three doorways are plain. Holding, capture and rescue are not tried yet |
| **1d. Cameras and defense** | Ten camera places and the slow zone, which the drawing does not have yet | The Security seat. All good (Bora, 2026-12-22): the seat, the ten views and the lamps. The places of the switch, the slow zone and the fuse are good for now |
| **2 and 3. Gates and stone puzzle** | Two steps. The evening after 1c decides which comes first (see below) | Each one alone, then with friends |
| **4. The rest of moving** | The six locked gates with keys and breaking, jump, crouch, ducking under gates | Chases over desks and under gates. Built (2026-12-25), Bora's try is pending |
| **5. Things to find** | Bandage, door wedge, energy drink, stun gun, one at a time. Then a new look at the monster's speed (5.0 m/s) | Exploring for loot. Built (2026-12-25), Bora's try is pending |
| **6. The switch** | The new floor becomes Floor 1 of the journey. The old floor stays hidden until its tests are moved, then it goes | A two-floor journey |

**Small gates step:** the 20 unlocked gates, lifting and pulling down. Nothing else, because the lunge of that time went over a crouched survivor. **Built in build NEW-FLOOR-GATES-v76 (2026-12-22)** after the [gates build plan](NewFloorGatesBuildPlan.md). Bora's try is pending.

**Stone puzzle step, in three parts:**

1. Carrying, the stone wall, the curse with the trail, the key and the exit door. **Built in build NEW-FLOOR-STONES-v77 (2026-12-23)** after the [stones build plan](NewFloorStonesBuildPlan.md). Bora chose its three open rules the same day (decision 133). Bora's try is pending.
2. The fire room and the colour room. **Built in build NEW-FLOOR-CLUES-v78 (2026-12-24)** after the [clues build plan](NewFloorCluesBuildPlan.md). Bora chose its two open rules the same day (decision 134). Bora's try is pending.
3. The two voice pipes, with their own test, and knocking. **Built in build NEW-FLOOR-PIPES-v79 (2026-12-24)** after the [pipes build plan](NewFloorPipesBuildPlan.md). Bora chose its open rules the same day (decision 135). Bora's try is pending.

**The rest of moving (step 4), in three parts,** after the [build plan](NewFloorMovingBuildPlan.md). Bora chose its four open rules on 2026-12-25 (decision 136). Bora's try is pending.

1. The six locked gates with four keys, breaking, and gate sounds. **Built in build NEW-FLOOR-KEYS-v80 (2026-12-25).**
2. Crouching and ducking under gates. **Built in build NEW-FLOOR-CROUCH-v81 (2026-12-25).**
3. Jumping and climbing. **Built in build NEW-FLOOR-JUMP-v82 (2026-12-25).** Desks, beds and counters became smaller, so that nobody can dodge the monster on them for ever.

**The things to find (step 5), in five parts,** after the [build plan](NewFloorFindsBuildPlan.md). Bora chose its four open rules on 2026-12-25 (decision 137). Bora's try is pending.

1. Finding, the belt and the energy drink. **Built in build NEW-FLOOR-DRINK-v83 (2026-12-25).**
2. The bandage. **Built in build NEW-FLOOR-BANDAGE-v84 (2026-12-25).**
3. The door wedge, which jams a closed gate. **Built in build NEW-FLOOR-WEDGE-v85 (2026-12-25).**
4. The stun gun. **Built in build NEW-FLOOR-STUN-v86 (2026-12-25).**
5. The monster's speed, 4.8 or 5.0 m/s, which the host chooses in the lobby. **Built in build NEW-FLOOR-SPEED-v87 (2026-12-25).**

**The bar and the thing in the hand, in three parts,** after the [build plan](InventoryBuildPlan.md). Bora asked for it and chose its open rules on 2026-12-25 (decision 138). Bora's try is pending.

1. The bar with what a survivor carries. **Built in build NEW-FLOOR-BAR-v88 (2026-12-25).**
2. The mouse wheel and the thing in the hand. **Built in build NEW-FLOOR-HAND-v89 (2026-12-25).**
3. A second find. **Built in build NEW-FLOOR-LOOPS-v90 (2026-12-25).**

Friends play the puzzle only when all three parts of it work. The fire room and the colour room are in different sectors, so without pipes nobody can talk between them. Without the trail the monster gets no signs.

## Evenings with friends

- **Today's Floor 1 first.** No full four-person round has been played yet. If the new floor feels bad, nobody could tell whether the map or the chase is to blame. Building goes on meanwhile. The evening must only come before friends play the new floor.
- **Keep one finished build for that evening.** Every new version refuses older clients.
- **Before friends play the new floor,** measure its frame rate on the Windows PC.

**The evening after 1c answers one question: does the hunt work on this map?** Everyone walks the floor together for five minutes. Then eight short rounds, each friend is the monster twice. The limits are the council's guesses, not measurements.

| | Good | Change the map or the speeds | Stop and rethink |
| --- | --- | --- | --- |
| The monster first sees or hears someone | under 60 s | 60 to 100 s | over 100 s |
| Longest time without contact | under 75 s | 75 to 120 s | over 120 s |
| Chases that end in a hit | 35 to 65% | outside that | under 15% or over 85% |
| "I would be the monster again" | all four | three | two or fewer |

The host writes the times down by itself. The simulation says 57 s for the first meeting and 87 s for the longest quiet stretch. It does not know about darkness, so the real times are probably longer.

## Where the council disagreed

| Question | The votes | The plan |
| --- | --- | --- |
| **Gates or puzzle first?** | Puzzle: survivor, network, scope. Gates: monster, builder. All five can live with a small gates step first. | The evening after 1c decides. Chases feel flat: gates first. Rounds feel pointless: puzzle first. Not clear: the small gates step. |
| **Six locked openings before step 4** | Closed: four. Monster: leave the three shortcuts open, because the simulation had them open. | Closed, as in the finished game. Each looks like a locked gate, so nobody runs into a hidden dead end. The detours are 50, 59 and 89 m. |
| **Cameras and defense** | After the first hunt: monster, scope, builder. Before friends come: survivor. Last piece of step 1: network. | After the first evening. The evening then tests only the hunt, and all three survivors are on the floor. |
| **Voice pipes** | Part of the puzzle step: four. Own step: builder. | Part of the step, with their own test. |
| **When do the 120 seconds start?** | When the stone comes out: monster, builder, scope. When the exit door opens: survivor, network. | Bora decides at the puzzle step. Proposal: the stone sets off an alarm that everyone hears, without telling where. The 120 seconds start when the door opens. Otherwise a monster at the door gets a free draw. **Bora chose the proposal (decision 133).** |

## Rules only Bora can decide, at their step

**Before step 1: none.** Approving this plan is enough.

| Step | Question | The council's pick |
| --- | --- | --- |
| Gates | Can anyone hit, rescue or take things through closed bars? | No. You only see through them. **Bora chose no (decision 131).** Bora also chose that the monster cannot attack or lunge while it lifts a gate |
| Puzzle | When do the 120 seconds start? | See above. **Bora chose: when the exit door opens, and an alarm for everyone when the stone comes out (decision 133).** |
| Puzzle | What happens to the key, the sheet and the glasses when their carrier is caught or leaves? | Caught: they drop on the spot. Eliminated or gone: they return to where they were found. **Bora chose: they always drop on the spot (decision 133).** |
| Puzzle | Does the radio work in the colour room? It is in the same sector as two of the five stone places, so there the silent radio would replace the loud pipe. | No. **Bora chose: no radio on the whole new floor, only pipes (decision 135).** |
| Puzzle | Can a listener knock on the pipe, so that the speaker knows someone is there? | Yes, and the monster near the pipe hears it too. **Bora chose yes, and the monster can knock too (decision 135).** |
| Puzzle | What do cameras and spectators see of the symbols? | Open. They see what stands in the world: the papers, the white symbols, the sheet, the stones and the key. Only the monster's own view shows the trail. **Bora chose for the colours (decision 134): a spectator sees them while watching the wearer of the glasses. The Security screen always shows white.** |
| 4 | Can the monster jump and crouch? | Not at first. **Bora chose: neither. Its hit reaches a survivor on the desks, so that nobody has a safe place (decision 136).** |
| 4 | Where do the gate keys lie, and what happens to them? | Not asked. **Bora chose: new places each round, and they fall where their carrier is caught, eliminated or leaves (decision 136).** |
| 4 | Who hears a crouching survivor and a gate? | Not asked. **Bora chose: crouched steps within 6 m; survivors are loud at a gate and the monster is quiet (decision 136).** |
| 5 | The numbers of every item | Open |

## What the code check found (for the builder)

Claude checked the first six in the code. The others are the council's reading.

1. **A round cannot start on another floor.** The reset runs before the floor is set (`RoomPvpLobby.StartPvpRound`), the start places come from today's Floor 1 (`RoomResetPlan`), and players are moved back only from Floor 2 (`RoomRoundLifecycle`). Step 0 adds a separate layout value. `Floor` keeps its meaning: the step of the journey.
2. **The darkness is not part of the floor.** The game's scene light is 0.5 and the test floor's is 0.14. Each floor needs its own light, set on every computer and put back afterwards. Dark sight is one local light value, so it moves into step 1b.
3. **The paper map finds only walls that are exactly 3 m high** (`FloorMapSheet.IsFixedWall`). The new walls are 3.6 m and higher.
4. **Hits and the E key pass through gate bars.** They test only the default layers, and the bars are on **Ignore Raycast**.
5. **Sector lines cut ten rooms,** and the Pillar Ring lies in three sectors. Two players next to each other could not hear each other. Voice areas must follow the rooms. Proposal: the whole Pillar Ring belongs to sector A.
6. **The lunge strikes level at standing eye height.** It needs a change before crouch and jump. (The slow zone needs none: it slows only the monster, which stays on the floor.)
7. Card doors and the cameras are made for 3 m ceilings and narrower openings. They need side pieces, pieces above, and lower camera mounts. This is probably the longest hidden work in step 1.
8. The exit needs about 4.6 m of floor behind its door. The drawing has nothing there.
9. Geometry is saved as a prefab with its meshes. Places and references stay in the scene, because a prefab cannot point at scene objects.
10. A floor must be hidden before another one is shown. Otherwise today's floors remember wrong places.

## How each step is proven

- **Step 0:** every existing four-player test still passes. A new test plays Floor 2 alone, Floor 1, the journey and Floor 1 again, and every object is back in its place each time.
- **Step 1:** the room build rebuilds the floor in memory and compares it with the saved one. It also fails when a shared object still stands at its old place, because the game would start the round anyway. One four-player test starts the new floor, compares floor, light and sector on all four, opens a card door, captures, rescues, solves the code and escapes. Then it plays a round on today's floor.
- **Each step** gets a new version name. The Windows checks stay pending until they run on the Windows PC.

[Map plan](FloorOneMapPlan.md) · [Stone puzzle](StonePuzzlePlan.md) · [Game plan](GamePlan.md)
