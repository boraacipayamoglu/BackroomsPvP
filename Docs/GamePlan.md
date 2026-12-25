# BackroomsPvP game plan

Bora approved this plan on 2026-12-14 (decision 093). It describes the game at build **NEW-FLOOR-LOOPS-v90**. When a rule changes, update this plan and add a numbered entry in [Decisions.md](Decisions.md).

This is the one document that says what the game is, what is built, what Bora chose for later and what is still open. Each kind of statement has its own section:

| Status | Meaning | Section |
| --- | --- | --- |
| **Built** | In the game today. It passes the automated tests. | 2 and 3 |
| **Chosen** | Bora chose the direction. It is not built. Details can still be open. | 4 |
| **Idea** | Discussed, not chosen. Nobody builds it without a decision. | 5 |
| **Open** | A question that needs Bora's decision. | 6 |

"Built" does not mean Bora tried it by hand. The [Checklist](Checklist.md) tracks that.

## 1. The game

BackroomsPvP is a first-person horror game for four friends on PC. Three friends are survivors. They explore a huge labyrinth, solve a code puzzle and escape, one floor after another. The fourth friend is the monster and hunts them. There are no AI monsters. Talking is the survivors' main tool and their main risk, because the monster overhears nearby voice and the radio only reaches one sector. Between floors, everyone rides the elevator together and can talk freely.

The game should feel tense while you play and funny when you talk about it afterwards. Five things carry that feeling:

| What the game is about | How today's build delivers it |
| --- | --- |
| **Communication** | The puzzle's clues sit at three separate stations. Today they travel on foot, not by voice. See open decision 2. |
| **Isolation** | The labyrinth is large. Radio and nearby voice stop at the sector line. |
| **Paranoia** | Nothing shows survivors where the monster is. A hit they do not see coming captures them at once. |
| **A human monster** | A friend chooses where to wait and when to strike. The same friend stays the monster for the whole journey. |
| **Risk that matters** | Speaking can give you away. A rescue can be a trap. Splitting up is faster and more dangerous. |

## 2. A round today

**Before the round.** One friend clicks **Host PvP**. Three friends join over the local network. Everyone can talk (hold **V**). At **4/4** the host clicks **Start PvP test** for one floor, or **Start two-floor journey**. The game picks the monster at random.

### As a survivor

1. You start at the entrance with the other two survivors. You have a flashlight (**F**).
2. You look for three stations. The symbol board shows four symbols. The translation key turns each symbol into a digit. The code terminal takes the four-digit code. The digits change every round and every floor. The symbols are always **+ X = +**.
3. You talk. Hold **V** for nearby voice. It gets quieter with the distance and ends at 8 m, and the monster can overhear and follow it. Hold **B** for radio. It reaches the survivors in your sector, and the monster cannot hear it.
4. You can use the helpers. Security has a station with ten cameras and the floor's paper map (hold **M**). A security card lies deeper in Sector A. A switch in Auxiliary Power slows the monster in one zone.
5. The monster hits you. If you could see it, you are injured, and the next hit captures you. If you could not see it, that one hit captures you.
6. Your first capture puts you in Holding. A free teammate releases you by holding **E** for 2 seconds. Your second capture eliminates you, and you watch the others as a spectator.
7. The correct code opens the exit and starts a 120-second countdown. Every survivor who is still free must reach the exit before it ends.
8. In a journey, the exit of Floor 1 is an elevator. Everyone talks during the ride and clicks **Ready for Floor 2**. Prisoners come back healthy. Eliminated players keep watching.

### As the monster

1. You start alone and out of sight. You have no flashlight and no voice during the round. You walk faster than the survivors, but you cannot sprint.
2. You find survivors by sight and by overhearing nearby voice within 8 m. You can also see which camera is in use, because it blinks, and you can see the yellow warning lamps.
3. You can wait at the places survivors must visit: the three stations, Security, Holding and the exit.
4. You attack with the **left mouse button**. The reach is 2 m and the cooldown is 1 second. You lunge with the **right mouse button**: a growl, then a short dash that strikes like an attack.
5. You can break the fuse in Maintenance. That switches off the survivors' electrical defense until one of them repairs it.
6. You win when no survivor is free. If the countdown runs out, nobody wins.

## 3. Rules and numbers

Everything in this section is **Built**. The numbers are prototype settings, not final balance. The chase numbers (walking, sprint, lunge, footsteps) are set in `ChaseSettings.asset` and are revisited after the four-friend playtest.

### Players and movement

| Rule | Today |
| --- | --- |
| Players | Exactly four: three survivors and one monster. The host cannot start with fewer. |
| Monster choice | Random at the start. The same player stays the monster for the whole journey. |
| Walking | In a round, survivors walk at 4 m/s and the monster at 4.8 m/s. The host can choose 5.0 m/s for the monster in the lobby (decision 137). Everyone moves backwards at 60% speed. A seen hit that injures stops the monster for 2 seconds. Survivors sprint forward with **Shift** at 5.5 m/s for up to 3 seconds; the bar refills in 12 seconds after a 1-second pause (decision 097). On the new Floor 1 survivors also crouch, duck under gates, jump and climb (decision 136, see section 4). |
| Network | LAN only. The host's computer runs the game and decides every outcome. |
| Sound | Voice, the monster's growl before a lunge, and footsteps. A survivor steps every 1.6 m and the monster every 1.92 m (2.0 m when it walks at 5.0 m/s), so walking sounds the same for both: 2.5 steps a second. A sprint steps faster. Other players hear it through walls within 12 m, or 18 m while the walker sprints. A crouching survivor is heard within 6 m (decision 136). Eliminated players hear no steps and no growl (decision 097). |

### Voice

| Rule | Today |
| --- | --- |
| Nearby voice (**V**) | Push to talk. Full loudness up to 2 m, then quieter, silent at 8 m. It comes from a direction (decision 135). It stays inside the speaker's own sector. Free, injured and imprisoned survivors can use it. |
| Radio (**B**) | Push to talk. It reaches every survivor in the same sector at any distance. It does not cross into another sector. The new Floor 1 has no radio, only pipes (decision 135). |
| Pipes | On the new Floor 1 only. A survivor within 1 m of a pipe that takes a voice holds **V**, and the voice comes out loud at the other end. It goes one way: from the fire room to the colour room, and from the colour room to the stone wall. Everyone within 8 m of the open end hears it, the monster too. **E** knocks on any end, and the pipe rings at both. The monster can knock too. |
| Monster | Hears nearby voice within 8 m, fainter with the distance. Cannot speak and cannot hear the radio. |
| Eliminated players | No voice and no game sound during the round. |
| Shared voice | In the lobby, in the elevator and at the results, everyone hears everyone. This includes the monster and eliminated players. |
| Microphone | Each player switches the microphone on by choice and can mute other players. |

### Attack, capture and rescue

| Rule | Today |
| --- | --- |
| Attack | Left click. 2 m reach. 1 second cooldown, also after a miss. On the new Floor 1 the 2 m are measured across the floor for a survivor who crouches, jumps or stands on something (decision 136). |
| Lunge | Right click. Survivors within 12 m hear a growl. After 0.3 seconds the monster dashes about 4.8 m (0.44 seconds at 11 m/s, decision 098) and strikes along the way. A hit follows the attack rules and starts an 8-second cooldown. A miss, a wall or a protected survivor leaves the monster standing for 1.5 seconds. The electrical zone halves the dash. No attack during a lunge (decision 097). The stun gun ends a lunge, and the 8 seconds of rest begin (decision 137). |
| Seen or unseen | The host checks whether the monster is inside the survivor's fixed 100-degree view cone with a clear line of sight. The flashlight and the field-of-view setting do not matter. For a survivor who crouches, jumps or stands on something, any part of the monster's body in the view counts (decision 136). |
| Seen hit | A healthy survivor becomes injured. An injured survivor is captured. |
| Unseen hit | The survivor is captured at once. |
| Injury | It does not slow the survivor. It heals only with a bandage, which lies on the new Floor 1 (decision 137, see section 4). |
| First capture | The survivor goes to Holding. |
| Rescue | A free survivor holds **E** for 2 seconds within 2.5 m, with a clear line of sight. The rescued survivor is healthy and protected for 3 seconds. The capture count stays. |
| Second capture | The survivor is eliminated for the rest of the journey. |
| Spectating | Eliminated players watch the survivors and the monster in first person. Puzzle displays are hidden from them. |

### Puzzle and escape

| Rule | Today |
| --- | --- |
| Puzzle | One per floor. Read four symbols at the symbol board, translate them at the translation key and enter the four digits at the code terminal. |
| Station places | On Floor 1 the three stations are in three different sectors: Records in A, Relay in B and Control in C. |
| Who can do it | Any free survivor, at any station. One survivor can finish it alone. |
| Mistakes and losses | A wrong code resets nothing. Progress survives capture, elimination and disconnects. |
| Time limit | There is none until the code is entered. |
| Escape | The correct code opens the exit and starts a 120-second countdown with flashing warnings. |
| Survivors win | Every survivor who is still free is at the exit before the countdown ends. Prisoners and eliminated players do not block the win. |
| Monster wins | No survivor is free. |
| Nobody wins | The countdown ends first, or the monster's player leaves. |

### Tools for survivors

| Tool | Today |
| --- | --- |
| Flashlight (**F**) | Survivors only. |
| Cameras | One free survivor at a time uses the station in Security. It has ten views (**1**–**9** and **0**), and each view can be turned by up to 5 degrees. The camera in use blinks. Puzzle displays are hidden on the views. |
| Warning lamp (**R**) | The camera operator flashes a yellow lamp at the selected camera for 3 seconds. Everyone sees it. The team shares a 45-second cooldown. |
| Security card | One card, deeper in Sector A. Its carrier opens three shortcut doors, which stay open for the floor. Its carrier can also speak through the selected camera (hold **T**), and survivors and the monster near that camera hear it. It gets quieter with the distance from the camera. |
| Handheld map (**M**) | One paper map per floor, at Security. Only its carrier sees it. It shows the floor's fixed walls in dark ink, the sector letters, a blue ring at the shifting wall (a provisional symbol) and the carrier's own position as a red dot, with north at the top. The walls and the dot use one scale. Doors are drawn as openings. It shows no other players. The sheets are drawn from the wall collision (decision 095). Implemented and automatically verified. Bora's readability check is pending. |
| Dropped items | A carrier who is captured or disconnects drops the map and the card on the spot. Another free survivor can pick them up. |
| Electrical defense | A switch in Auxiliary Power turns on one fixed zone for 8 seconds. The monster moves at half speed inside it and can still attack. The switch has a 20-second cooldown. |
| Fuse | The monster breaks the fuse in Maintenance with an attack, and the defense stops working. A survivor repairs it by holding **E** for 2 seconds. |
| Shifting wall | One doorway has a wall with two positions. Each position leaves a 1.5 m passage. When a free survivor walks through, the wall moves to its other position once everyone is clear. Then it rests for 5 seconds. The monster does not trigger it. |

### Floors and journeys

| Rule | Today |
| --- | --- |
| Floor 1 | Industrial labyrinth, about 90 × 90 m, sectors A, B and C. Named places: Security, Records, Relay, Control, Maintenance, Auxiliary Power, Holding and Loading. |
| Floor 2 | Ventilation maze, about 114 × 90 m, sectors A, B, C and D. Two long loops meet at several junctions. A bank of fans marks the central junction. The exit is hidden beyond the north junction. |
| Start positions | Survivors start together at the entrance. The monster starts out of their sight. |
| Journey | Floor 1, then the elevator, then Floor 2. Clearing Floor 2 ends the journey. |
| Elevator | Floor 1 ends when the last free survivor boards. Floor 2 starts when every connected player has clicked **Ready for Floor 2**. |
| Carried over | The monster stays the same. Free and imprisoned survivors start Floor 2 healthy with zero captures. Eliminated players stay spectators. A security card carried aboard stays with its carrier. A card left behind is lost. |
| New on each floor | The puzzle's digits, the map and the locked shortcut doors. |
| Leaving and rejoining | A survivor who disconnects is out. The same friend can come back as a spectator only. If the monster's player leaves, the journey ends with no winner. |

## 4. Chosen, not built

Bora chose these directions. None is built. Check the open details with Bora before building one.

| What | Chosen direction | Still open |
| --- | --- | --- |
| Three puzzles per floor | Not on the new Floor 1, which has one big puzzle (decision 120). On other floors, all three can be attempted from the start. Each solved puzzle opens the next of three gates, and each gate reveals a large new maze section. The countdown starts only after all three are solved. A solved puzzle stays solved. | What the two new puzzles are. How the gates fit with "all three from the start". How long the escape lasts. |
| New Floor 1 | One labyrinth of about 135 x 120 m with areas that are different kinds of places, long roads, nooks with things to find and three dark areas (decisions 099 to 101). A test floor for one person exists. [Map plan](FloorOneMapPlan.md) | The floor is in the game as a third layout with cameras, paper map, voice areas and starts ([new floor plan](NewFloorPlan.md)). It has no security card, no card doors, no code terminal and no codes: the key and the gates and the stone puzzle replace them (decision 130). The stone puzzle's key opens its exit (part 1 of the puzzle step, decision 133). Nobody speaks through a camera there for now (Bora, 2026-12-22). |
| Things to find | Bandage, door wedge, energy drink, one stun gun per floor, and keys (decisions 099 and 102). The four gate keys lie in new places each round (decision 136). **In the game on the new Floor 1 since builds v83 to v87 (decision 137):** a survivor carries up to two finds, the same one twice too, besides one thing of the puzzle and the keys (decision 138, builds v88 to v90). A bar at the bottom of the screen shows them, the mouse wheel chooses the one in the hand, everyone sees it there, and the left mouse button uses it. **G** lays down what is in the hand. The **energy drink** fills the sprint bar in 1.5 seconds. The **bandage** heals an injury, 5 seconds around the own arm or 2.5 seconds around a friend's. The **wedge** is knocked into the rail of a closed gate in 1.5 seconds: nobody lifts it until a survivor pulls the wedge out or the monster breaks it with three punches in 4 seconds. The **stun gun** has one shot of 4 m and stops the monster for 3 seconds. | The numbers are first numbers for Bora's try: 4 drinks, 4 bandages, 3 wedges and 1 stun gun each round, in new places. The [build plan](NewFloorFindsBuildPlan.md) lists what Claude chose. |
| Iron-bar gates | Gates at the important places only: stations, Holding, Security, the exit, the Dark Ward, the Laundry and some locked ones (decisions 102, 104 and 108). A survivor crouches, takes the lower side and pulls it up into a latch. It stays open until a survivor pulls it down. A survivor who stays crouched lifts it halfway and ducks under. The monster lifts an unlocked gate with one hand, a bit faster than a survivor, and three loud punches break a locked one for good (decisions 106 and 107). A survivor opens a locked gate with a key. Nothing reaches through closed bars: the monster's hit and lunge, a rescue and every **E** use stop at them, and under a half-lifted gate the gap below is open. The monster cannot attack or lunge while it lifts a gate (decision 131), nor while a gate that it let go before the latch is still falling (decision 132). **In the game on the new Floor 1:** since build v76 the 20 unlocked gates, lifting and pulling down. Since v80 the six locked ones (decision 136): four keys lie in new places each round and fall where their carrier is caught, eliminated or leaves. A key opens one gate and is used up. The monster's three punches take 4 seconds, and a broken gate stays open for the round. A survivor's gate clunks into its latch and a gate that falls shut bangs, both heard within 12 m; the monster's lift is quiet; its punches are heard within 25 m. Since v81 a crouched survivor holds a gate at 1.55 m and ducks under. The monster takes such a gate over. Since v85 a survivor can jam a closed gate with a door wedge (decision 137), and the monster comes first when it and a survivor take a free gate in the same moment. | The numbers are first numbers for Bora's try. |
| Jump and crouch | Both come to the game (decision 103). Climbing from a low object onto a higher one stays (decision 105). The monster neither jumps nor crouches; its hit reaches a survivor on a desk or a bed, so nobody has a safe place (decision 136). **In the game on the new Floor 1 since builds v81 and v82:** hold **Ctrl** or **C** to crouch: 1.1 m high, 2 m/s, steps heard within 6 m. **Space** jumps 1.0 m high: onto desks, beds and counters, not onto things of 1.1 m or more. A landing sounds like a step of that moment. | The numbers are first numbers for Bora's try. When today's floors get both. |
| Monster dark sight | The monster sees in the dark areas without a flashlight (decision 105). | How strong it is. Whether survivors can tell. |
| The puzzle of the new Floor 1 | The floor's only puzzle. Three rooms that find one stone in a wall (decisions 109 to 127). It is built on the test floor first. [Design](StonePuzzlePlan.md) **Fire room:** eight symbol papers lie next to the fire. A survivor takes them in the hand and puts them into the fire. Two in a row make the hand too hot for a moment, so two survivors are faster (decision 127). Four do not burn: the two right symbols and two false ones. **Colour room:** all symbols are on the wall in white. Through the glasses three are red, three are blue and the two false ones stay white. One colour means columns and the other rows, and this changes every game. **Stone place:** one of five possible places, new each game. The paper map, always at Security, shows which one. It looks like any other wall until a survivor finds the hidden end of the pipe and takes it out. A gridded paper of about 2 x 2 m has all eight symbols on both edges, one edge in red and one in blue. The wall has 8 x 8 stones. The survivors lay it on the floor, cut out the right square, put it up on the wall and pull the stone behind the hole. It hides the key to the exit door. **Wrong stone:** it does not come out. The survivor's hand is cursed for 20 seconds, and the monster can follow the survivor's trail. The cursed hand cannot pull stones, rescue, pick things up or hold the map. The flashlight still works, and gates lift at half speed. **Things to carry:** the glasses and the rolled-up paper lie on the map in new places each round. A survivor carries one thing at a time and drops it on capture. **Pipes** carry the voice one way, from the first room to the second and from the second to the third. It comes out loud, and the monster hears it too. Talking makes the puzzle much faster, and a lone survivor can still finish it. **In the game (decisions 133 to 135):** part 1 is built on the new Floor 1: the sheet, the five walls, the curse with its trail, the key and the exit door. The 120 seconds start when the exit door opens. When the right stone comes out, everyone hears an alarm that does not say where. A carried thing always drops where its carrier is caught, eliminated or leaves. Part 2 is built too: the fire room, the glasses and the colour room. The colours show for the wearer of the glasses and for a friend who watches the wearer; everyone else and the Security screen see white symbols. Everyone sees what a survivor carries, the monster too. Part 3 is built too (decision 135): the voice and the knocks go through the two pipes, and the new floor has no radio. | Much better animations for cutting and hanging (Bora, decision 127). Where the five places are. How long cutting and hanging take, and what happens after a wrong cut. How long the trail stays visible. How the key is carried. |
| Puzzles for two | Some puzzles need actions at different stations at the same time. A slower solo route exists when too few survivors are free. | The actions, the timing and the solo route. |
| Longer journeys | A fixed sequence of several floors that ends in a final escape. | How many floors. What the final escape is. |
| Bringing back eliminated players | Some floors offer a way to rescue some eliminated survivors. | Who, how, how often and in what state they return. |
| Layout variants | A small pool of handmade layouts, picked when a journey starts. | Everything. Each floor has one layout today. |
| Look and sound | Both floors keep the same cold, moderately lit fluorescent look with pockets of shadow. A fan hum near the intakes is the first sound to try. | Whether speech stays clear near the fans. |
| Steam | PC and Steam are the destination. | Everything. Nothing for Steam is installed or tested. |
| Performance | 1440p at 120 FPS on Bora's PC, measured separately for the host and a client. | It is not measured yet. |

## 5. Ideas, not chosen

These came up in discussion. None is approved. Each needs a decision from Bora before anyone designs or builds it.

| Idea | What it needs first |
| --- | --- |
| The monster replays a captured survivor's recorded voice | Consent, storage, deletion and mute rules. |
| A jumpscare when a survivor is captured | The look, the sound and a player setting. |
| Monster types, such as one that is visible only in a flashlight beam | The list of types, each type's rules and how a type is picked. |
| A monster with clones that can swap places with one of them. Bora leans towards this one (2026-12-18). Bora wants each monster to have several mechanics of its own, so that it feels unique. | How many clones, what they do, how survivors can tell them apart, and the swap's cooldown and warning. |
| Items found in new maze sections: defensive tools, speed boosts, keys | Effects, limits and whether they carry to the next floor. |
| More uses for the security card, remote door control, traps set from the camera station | Which doors, the limits, the counters and safety against trapping players. |
| A reward when the whole team survives a floor | Whether to have one, and what it is. |
| More shifting walls and wall positions | Checks that every route and station stays reachable. |
| A siren and a fuller elevator scene | Presentation choices. |
| More players, or a second monster | A separate design and test. |
| A new flashlight look, or batteries | A separate decision. |
| Story: where the place comes from and who everyone is | Not decided. |

## 6. Open decisions

Suggested order. Items 1 to 3 come from reading the rules and numbers together. No full four-person round has been played yet to confirm them.

1. **How should a chase work?** Decided on 2026-12-15 (decision 097): a faster monster, a survivor sprint, a monster lunge and footsteps. Built as FOOTSTEPS-v71: see the walking, sound and lunge rows in section 3, the [chase plan](ChasePlan.md) and the [chase guide](ChaseTestGuide.md).
2. **Should the puzzle need talking?** Decided in part on 2026-12-20 (decisions 109 to 124): the new Floor 1 has one big puzzle. Talking makes it much faster, pipes carry the voice between its rooms, and it ends at a hidden stone wall that holds the key. See section 4 for what is still open.
3. **What do silent players do?** The monster cannot speak for a whole floor. An eliminated player watches without voice until the journey ends. In a game for friends, that is a lot of quiet time.
4. **How long should a floor and a journey take?** There is no target. A floor has no time limit until the code is entered.
5. **Is it always exactly four players?** The host cannot start with three or five.
6. **When does Steam work start?** Over the internet, each player's own movement would wait for the host's answer, and voice would be sent uncompressed. Both need work first.

Smaller open points are in the "Still open" column of section 4.

## 7. Not doing

- AI monsters and PvE.
- Procedurally generated mazes. Floors are handmade.
- SCP mechanics that Bora has not chosen. SCP is an inspiration only.
- Stopping friends from using an outside voice chat. The game cannot enforce that.
- Protection against modified game clients. Hidden clues are hidden for normal play only.
- A Mac release. Bora tests on an Apple Silicon Mac for about a week from 2026-12-15, and Windows stays the main platform.

## 8. What happens next

Bora chose this order on 2026-12-15. The chase comes before the playtest, because the rules already show that a monster cannot catch a survivor who has a head start.

1. Bora walks both floors alone with the local clients. This covers the walls, the handheld map, the lighting, the code terminal, the shifting wall, the elevator and the escape countdown. It does not depend on step 2. [Pending checks](Checklist.md#pending-hands-on-checks)
2. Decide how a chase works (open decision 1 in section 6). Done on 2026-12-15: decision 097 and the [chase plan](ChasePlan.md).
3. Build the chase in four slices with adjustable numbers and automatic checks: speeds, sprint, lunge and footsteps. Built and automatically verified (FOOTSTEPS-v71). Bora tries each slice. [Chase guide](ChaseTestGuide.md)
4. Play one full round with four friends. Note how long it took, where the chases happened and what the monster's player did. [Playtest steps](JourneyTestGuide.md#playtest-navigation-and-chases-on-the-shared-layout)
5. Decide the other open decisions in section 6, in order. Record each one the same way.
6. Build the puzzle of the new Floor 1 from section 4 (decision 120). It is built on the test floor (decisions 125 to 127).
7. Bring the new Floor 1 into the game in the steps of the [new floor plan](NewFloorPlan.md) (decision 128). Steps 0 to 1d, the small gates step, all three parts of the stone puzzle step and the rest of moving (step 4, decision 136) are built. Bora accepted the darkness on 2026-12-21, played a four-window round on 2026-12-22 and tried the gates briefly on 2026-12-23; Holding, capture and rescue are not tried there yet, and neither are the stone puzzle, the locked gates, the crouch and the jump. Bora's try comes next, then the things to find (step 5). The new floor has no shifting wall and no test panel; CCTV stays. The shifting wall stays on Floor 2 (decision 129). The new floor has no security card, no card doors, no code terminal and no codes; the key and the gates and the stone puzzle replace them (decision 130). Friends play today's Floor 1 before they play the new one.

## Where things live

| Document | What it holds |
| --- | --- |
| This plan | What the game is, what is built, what is chosen and what is open. |
| [Checklist.md](Checklist.md) | What has been tested and what Bora has accepted by hand. |
| [Decisions.md](Decisions.md) | The numbered history of decisions. |
| [Plan.md](Plan.md) | The work in progress. |
| [FoundationPlan.md](FoundationPlan.md) | How the code should be organized. |
| The guides | How to test a feature by hand, and the command that checks it automatically. |
| [Verification](Verification/README.md) | The recorded results of the automatic checks. |

This plan replaces GameOverview.md, Design.md, Specification.md, DeferredFeatures.md and CurrentRules.md. Bora had the project folder cleaned on 2026-12-14 (decision 094), and those files were removed with the other old documents. They are in the Git history at commit `0636af9`. For example, `git show 0636af9:Docs/CurrentRules.md` prints the detailed rule wording as it stood that day.

[Checklist](Checklist.md) · [Decisions](Decisions.md)
