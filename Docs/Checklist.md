# Current prototype checklist

Updated 2026-12-20 for build **FOOTSTEPS-v71**. [Game plan](GamePlan.md) · [Current plan](Plan.md) · [Decisions](Decisions.md)

| State | Meaning |
| --- | --- |
| **Done** | Bora accepted it hands-on. |
| **Implemented and automatically verified** | It is built and the automatic checks pass. Bora has not accepted it hands-on. |
| **Pending** | It waits for a hands-on check or a playtest. |
| **Next** or **Later** | It is not built. |

## Current work

| State | Work | Evidence and open checks |
| --- | --- | --- |
| Implemented and automatically verified | **Step 1, walls.** **WALL-FIX-v66** rebuilds Floor 1 as 237 straight 0.42 m walls with square corners. Staircases, posts, slits and fins are gone, and every visible opening is at least 1.2 m wide. Stations, doors and Holding are unchanged, and some walks are up to 3 m shorter. On Floor 2, the fan approach screen ends flush with its wall. | The room build and the four-player fixtures passed. Bora's walkthrough is pending. [Plan](WallFixPlan.md) · [Before](Verification/WallFix-floor-1-plan-before.jpg) · [After](Verification/WallFix-floor-1-plan-after.jpg) · [Verification](Verification/WallFixEvidence.txt) |
| Done | **Step 2, flashlight.** The first **F** press lights the beam at once, and the screen stays clear. Each player's view prepares the soft-shadow shaders when it spawns. The monster still has no flashlight. | Bora checked it hands-on on 2026-12-14. The journey fixtures check the first press after round start, after a rescue and after the elevator ride. [Guide](FlashlightTestGuide.md) · [Before/after](Verification/FlashlightFirstPress.jpg) · [Verification](Verification/FlashlightFirstPressEvidence.txt) |
| Implemented and automatically verified | **Step 3, handheld map.** **PAPER-MAP-v67** prints one paper map per floor from the floor's wall collision. Fixed walls are dark ink, floor you can walk on is blank paper and solid ground is shaded. The carrier's red dot uses the same scale as the walls. The sheet keeps the sector letters and the north mark, and a blue ring marks the shifting wall. A later wall change only needs **BackroomsPvP > Level > Redraw Handheld Maps**. | The room build, the four-player map test, the two-floor journey test and the Editor launcher check passed. The map test stands the carrier on two corridor and two junction check points on each floor and measures the carrier's own frame. Bora's readability check is pending. [Plan](WallFlashlightMapPlan.md) · [Floor 1](Verification/HandheldPaperMap-floor-1.jpg) · [Floor 2](Verification/HandheldPaperMap-floor-2.jpg) · [Verification](Verification/HandheldPaperMapEvidence.txt) |

## Done

Bora checked these by hand. The dates come from the decision log and the earlier checklist. Most checks used the room layouts of that time, which the labyrinth has replaced. The rules are the same today unless the row says otherwise.

| State | Feature | Accepted |
| --- | --- | --- |
| Done | LAN play: joining, each player's own movement, and what the other players see | Windows and Mac test, 2026-10-19 |
| Done | Push-to-talk voice: nearby voice, radio, role and life restrictions, mute | Physical Windows and Mac check, 2026-10-20. Radio changed to same-sector later, and shared lobby voice was added. Listening for those rules is pending. |
| Done | Flashlight **F** toggle, host camera smoothing and **E** interaction | Bora accepted the supplied checks: the **F** toggle on 2026-10-20 and host smoothing on 2026-10-21. |
| Done | Changing symbol key, code terminal, exit gate and landing | Combined walkthrough, 2026-10-22. [Guide](PuzzleMappingTestGuide.md) |
| Done | Four-player lobby with a random monster | Accepted. The date is not recorded. |
| Done | Survivor-team escape, including with an imprisoned teammate | Generally accepted. The date is not recorded. |
| Done | Microphone setup in the lobby, with a live input meter | 2026-10-24 |
| Done | Electrical defense | 2026-10-24. Camping and balance with a group are a separate check. |
| Done | **Launch 3 Local Clients** in the Editor | 2026-10-24. [Guide](LocalPvpTestGuide.md) |
| Done | CCTV views and warning lamps | 2026-10-24 |
| Done | Attack, injury, capture, held rescue and elimination | 2026-10-25. Balance with a group is a separate check. |
| Done | Monster win when no survivor is free, and restart without reconnecting | 2026-10-25 |
| Done | Survivor CCTV station | 2026-10-25 |
| Done | Smooth first-person spectating for eliminated players | 2026-10-25 |
| Done | One shifting wall with two positions | 2026-10-25 |
| Done | Four players on one Mac: host in the Editor, **Launch 3 Local Clients** and start a round at 4/4 | 2026-12-15. [Guide](LocalPvpTestGuide.md#on-a-mac) |

## Implemented and automatically verified

Bora has not accepted these hands-on. Where a hands-on check is open, the row names it.

| State | Feature | Evidence and open checks |
| --- | --- | --- |
| Implemented and automatically verified | **Floor 1.** Industrial labyrinth, about 90 × 90 m, with concrete and steel, yellow accents, three landmarks and signs for sectors A to C. | Player feedback on navigation and visual feel is pending. [Guide](LabyrinthTrialGuide.md) · [Verification](Verification/IndustrialLabyrinthEvidence.txt) |
| Implemented and automatically verified | **Floor 2.** Ventilation maze, about 114 × 90 m, with two long loops, a fan bank at the central junction, a concealed exit and signs for sectors A to D. | Navigation and chase balance need players. [Journey guide](JourneyTestGuide.md) · [Layouts](Verification/PlayableRouteLayouts.jpg) · [Verification](Verification/VentilationFloorEvidence.txt) · [Route measurements](Verification/RouteStudyEvidence.txt) |
| Implemented | Two recessed fan intakes face south at the central Floor 2 junction, and a single intake faces east around the corner. | [Both approaches](Verification/FanCorner.jpg) |
| Reviewed at eye height | Eight views cover Holding, the fans, both west-loop returns and the final exit. | Landmark recognition during a chase is pending. [Route pictures](Verification/JourneyEyeHeightReview.jpg) |
| Implemented and automatically verified | Aligned ceiling lights on both floors, and corrected floor and ceiling texture scale on Floor 2. | Bora's review of the lighting is pending. [Compare views](Verification/LightingAlignment.jpg) |
| Implemented and automatically verified | Repaired overlapping wall faces, divided light fixtures and model mounts on both floors. | Player walkthrough is open. [Verification](Verification/FloorFitEvidence.txt) · [Before and after](Verification/FloorFitViews.jpg) |
| Implemented and automatically verified | **Two-floor journey.** A fresh puzzle on each floor, an elevator ride with shared voice, a **Ready** vote from every connected player, the same monster, returning prisoners and a final escape. | The elevator ride, the **Ready** button and live listening are pending. [Guide](JourneyTestGuide.md) · [Verification](Verification/JourneyEvidence.txt) · [Elevator](Verification/ElevatorCabin.jpg) |
| Implemented and automatically verified | **Security card.** One card opens three shortcut doors and lets its carrier speak through the selected camera. A card carried into the elevator reaches Floor 2. The flashlight is for survivors only. | Live camera voice (**T**) and the feel of right-drag aiming are pending. [Guide](SecurityAccessGuide.md) · [Verification](Verification/SecurityAccessEvidence.txt) |
| Implemented and automatically verified | **Handheld map.** One collectible paper map per floor. Its carrier raises it with **M**. It shows the fixed walls, the sector letters, north, the shifting wall and the carrier's own position. Capture drops carried items. | Reading it at normal size, standing and walking, is pending. [Guide](JourneyTestGuide.md#use-the-handheld-map) · [Floor 1](Verification/HandheldPaperMap-floor-1.jpg) · [Floor 2](Verification/HandheldPaperMap-floor-2.jpg) · [Verification](Verification/HandheldPaperMapEvidence.txt) |
| Implemented and automatically verified | **Cameras.** Ten CCTV cameras with worn steel housings. The operator picks a view with **1**–**9** and **0** and can turn it by five degrees. The camera in use blinks. | Camera appearance and the usefulness of the ten views are pending. [Guide](SecurityAccessGuide.md) · [Verification](Verification/CctvFinishEvidence.txt) |
| Implemented and automatically verified | **Code terminal window.** Four digit slots, a keypad, keyboard shortcuts and result messages. | In-game appearance and the mouse keypad are pending. [Guide](CodeTerminalTestGuide.md) · [Verification](Verification/CodeWindowEvidence.txt) |
| Implemented and automatically verified | **Timed escape.** The correct code starts a 120-second countdown with red beacons. There is no speed boost. Expiry defeats everyone. | The timer, warning and result screens are pending. [Guide](EscapeFinaleTestGuide.md) · [Verification](Verification/LabyrinthTrialEvidence.txt) |
| Implemented and automatically verified | **Automatic shifting wall.** A free survivor who walks through the doorway moves the wall, with an occupancy wait and a five-second cooldown. A saved doorway anchor places the wall, the crossing plane and the safety sweep. | The feel of the automatic wall is pending. [Guide](AutomaticWallTestGuide.md) · [Wall authoring](WallPresentationGuide.md) · [Verification](Verification/WallAnchorEvidence.txt) |
| Implemented and automatically verified | **Round voice.** Radio works inside one sector on both floors. Explicit volumes define the radio sectors and acoustic areas. Voice from the previous floor is rejected after the elevator ride. | Physical listening is pending. [Voice areas](VoiceBoundsGuide.md) · [Areas](Verification/VoiceAreasEvidence.txt) · [Floor 2 radio](Verification/FloorTwoRadioEvidence.txt) · [Floor change](Verification/VoiceFloorEvidence.txt) |
| Implemented and automatically verified | **Shared voice** in the lobby, in the elevator and at the results, for every joined player. | Physical listening is pending. [Guide](LobbyVoiceGuide.md) · [Verification](Verification/PartyVoiceEvidence.txt) |
| Implemented and automatically verified | **Returning as a spectator.** A survivor who disconnects can rejoin the same round and watch a teammate. The host keeps the puzzle, the deadline and the roles. | [Guide](SpectatorRejoinGuide.md) · [Verification](Verification/SpectatorRejoinEvidence.txt) |
| Implemented and automatically verified | **Journey roster and saved LAN profiles.** The host keeps the original players and roles apart from who is connected. Duplicate claims are rejected. A survivor who leaves loses free participation. | [Roster](Verification/JourneyRosterEvidence.txt) · [Identity](Verification/LanIdentityEvidence.txt) · [Departure policy](Verification/JourneyDisconnectPolicyEvidence.txt) |
| Implemented and automatically verified | **Navigation trials.** The host starts **Holding rescue** or **Fan junction chase** directly, changes the guard position or direction, switches the monster and repeats with the same group. | The four-friend playtest uses them. [Playtest guide](JourneyTestGuide.md#playtest-navigation-and-chases-on-the-shared-layout) |
| Implemented and automatically verified | **Mouse controls.** Saved sensitivity from 0.25x to 3.00x and optional vertical inversion. | Editor persistence and the preferred feel are pending. [Guide](MouseControlsGuide.md) |
| Implemented and automatically verified | **Local test tools.** The Editor launcher refuses stale clients by their build receipt. A network preset adds 100 ms delay, 20 ms jitter and 1% loss. The Mac has its own room build and uses the same launcher. | The Mac room build and four hidden Mac clients passed on Bora's MacBook on 2026-12-15. Bora accepted the launcher hands-on on the Mac the same day. A hands-on check of the network menu is optional. [Guide](LocalPvpTestGuide.md) · [Verification](Verification/LocalPvpLauncherEvidence.txt) |
| Implemented and automatically verified | **Code foundations.** Ordered player input. Round lifecycle with a fixed result. An engine-free rules assembly. A check of development and release builds. Saved scene data for spawns, capture spots, the exit, cameras, clues, the defense zone, voice areas and floor identity, which blocks a start when it is missing. Floor progress and the puzzle source. Connection tracing and join snapshots. | The room build runs these rule checks on every build. No hands-on check is needed. [Foundation plan](FoundationPlan.md) |

The latest full run is in [WallFixEvidence.txt](Verification/WallFixEvidence.txt) and [FlashlightFirstPressEvidence.txt](Verification/FlashlightFirstPressEvidence.txt). It covers the room build, the level walks, the two-floor journey with and without simulated network conditions, the navigation trials, the security card and the handheld map. The runs on **PAPER-MAP-v67** are in [HandheldPaperMapEvidence.txt](Verification/HandheldPaperMapEvidence.txt).

Two known issues are not regressions and are not fixed. Three Unity Search indexing exceptions appear during Editor Play-lifecycle runs. A join under simulated network conditions sometimes stalls before approval.

## Pending hands-on checks

| State | Check | Where |
| --- | --- | --- |
| Pending | Walk Floor 1 after the wall correction. | [Wall fix plan](WallFixPlan.md) |
| Pending | Read the handheld map on both floors at normal size, standing and walking. Judge the wall lines, the letters, the dot and the shifting-wall symbol. Compare the dot with the walls around you in a corridor and at a junction. | [Journey guide](JourneyTestGuide.md#use-the-handheld-map) |
| Pending | Look at the maze and the cameras alone. Judge navigation, landmarks and visual feel. | [Labyrinth guide](LabyrinthTrialGuide.md) |
| Pending | Speak through a camera with **T** and try right-drag aiming. | [Security access guide](SecurityAccessGuide.md) |
| Pending | Listen with real microphones: shared lobby, elevator and results voice, same-sector radio and voice after a floor change. | [Lobby voice guide](LobbyVoiceGuide.md) · [Journey guide](JourneyTestGuide.md) |
| Pending | Ride the elevator and use the **Ready** button. | [Journey guide](JourneyTestGuide.md) |
| Pending | Watch the escape countdown, the red beacons and both results. | [Timed escape guide](EscapeFinaleTestGuide.md) |
| Pending | Judge the code terminal's look and its mouse keypad. | [Code terminal guide](CodeTerminalTestGuide.md) |
| Pending | Judge mouse feel and check that the setting survives an Editor restart. | [Mouse controls guide](MouseControlsGuide.md) |
| Pending | Judge the feel of the automatic wall. | [Automatic wall guide](AutomaticWallTestGuide.md) |
| Pending | Accept the lighting on both floors. | [Compare views](Verification/LightingAlignment.jpg) |
| Pending | Try the chase speeds: walk as the monster and as a survivor, walk backwards, and injure a survivor to feel the 2-second stop. |
| Pending | Listen to the footsteps and the growl through speakers: is a walking survivor audible at the right distance, is a sprint louder and further, can you tell the direction, and is the growl clear? | [Chase plan](ChasePlan.md) |
| Pending | Try the longer lunge (decision 098). Bora likes the chase changes and asked for a faster, longer lunge on 2026-12-16. As the monster: hit a survivor from behind and from the front, miss in the open and into a wall, and lunge inside the electrical zone. As a survivor, judge whether the growl warns you in time. | [Chase plan](ChasePlan.md) |
| Pending | Try the sprint: hold **Shift** as a survivor, run the bar out, and check that the bar is easy to read. Outrun the monster from a short head start. | [Chase plan](ChasePlan.md) | [Chase plan](ChasePlan.md) |
| Pending | Play a full round with four friends. Judge chase balance and camping. Test the east approach to Holding and the west route around the fans. Record the landmark each runner remembers and whether the monster has to move to intercept them. No complete four-human round has been accepted. | [Playtest guide](JourneyTestGuide.md#playtest-navigation-and-chases-on-the-shared-layout) |
| Pending | Measure 1440p / 120 FPS on the host and on a client separately. The target is selected and not measured. | [Performance notes](PerformanceNotes.md) |

## Next and later

| State | Work |
| --- | --- |
| Implemented and automatically verified | **Chase slice 1, speeds.** **CHASE-SPEED-v68**. In a round the monster walks at 4.8 m/s and survivors at 4 m/s. Everyone moves backwards at 60% speed. A seen hit that injures stops the monster for 2 seconds. The numbers are in `Settings/ChaseSettings.asset`. | The Mac room build, the four-player chase test and the Editor launcher check passed. The Windows checks are pending. Bora's try is pending. [Plan](ChasePlan.md) · [Verification](Verification/ChaseEvidence.txt) |
| Implemented and automatically verified | **Chase slice 2, sprint.** **SPRINT-v69**. A survivor holds **Shift** to sprint forward at 5.5 m/s for up to 3 seconds. The bar refills in 12 seconds after a 1-second pause, and an empty bar needs 1 second back before the next sprint. Survivors see the bar above the life box. The monster cannot sprint. | The Mac room build, the four-player chase test and the Editor launcher check passed. The Windows checks are pending, including the input-ordering test, because the input packet changed. Bora's try is pending. [Plan](ChasePlan.md) · [Verification](Verification/ChaseEvidence.txt) |
| Implemented and automatically verified | **Chase slice 3, lunge.** **LUNGE-v70**. The monster presses the **right mouse button**: a growl that survivors within 12 m hear, then after 0.3 s a dash of about 4.8 m (0.44 s at 11 m/s since decision 098) that strikes like an attack. A hit starts an 8-second cooldown. A miss, a wall or a protected survivor leaves the monster standing for 1.5 seconds. The electrical zone halves the dash. | The Mac room build, the four-player chase test and the Editor launcher check passed. The Windows checks are pending, including the attack, capture and defense smoke tests, because the strike code moved. Bora's try is pending. [Plan](ChasePlan.md) · [Verification](Verification/ChaseEvidence.txt) |
| Implemented and automatically verified | **Chase slice 4, footsteps.** **FOOTSTEPS-v71**. A survivor steps every 1.6 m and the monster every 1.92 m, so walking sounds the same for both: 2.5 steps a second. A sprint steps faster. Other players hear it through walls within 12 m, or 18 m while the walker sprints. You hear your own steps at half volume. Eliminated players hear no steps and no growl. | The Mac room build, the four-player chase test and the Editor launcher check passed. The test windows are silent. The Windows checks are pending. Bora's listening check is pending. [Plan](ChasePlan.md) · [Verification](Verification/ChaseEvidence.txt) |
| Implemented and automatically verified | **New Floor 1, test floor.** One person walks through the new map in the Editor, with the real body, camera and speeds. Bora walked the first version on 2026-12-18 and liked the mood and the room sizes. The second version has roads twice as long (decision 100). The third has 3.6 m ceilings with seven higher halls, objects of different heights, iron-bar gates with keys, and simple jump and crouch (decisions 101 to 103). Bora walked it on 2026-12-19, kept the climbing and chose the monster's dark sight. The fourth has 20 gates at important places instead of 81 and a duck-under (decisions 104 and 105). Bora tried it and reported that the duck-under got stuck. The fifth fixes that, lets the survivor pull a gate up from below without view shake, and gave the monster a punch as its only way through a gate (decision 106). Bora rejected the punch for unlocked gates, so the monster now lifts those with one hand (decision 107). The Dark Ward and the Laundry have gates too, 26 in all, and open doorways show no gate frame (decision 108). The game is unchanged. | The map, scene, picture and test-walk checks, the Mac room build and the client check passed. **Bora's try of the fifth version is pending.** [Guide](FloorOneTestGuide.md) · [Map plan](FloorOneMapPlan.md) · [Verification](Verification/FloorOneDraftEvidence.txt) |
| Implemented and automatically verified | **Stone puzzle.** On the test floor only, for one player (decisions 109 to 127). The fire room with papers that go in by hand and a hand that gets hot, the colour room with the glasses, the paper map, five ordinary walls of which one hides the stones, the sheet to cut and hang with its animations, the curse and its trail, the exit key and the exit door. The game is unchanged. | Bora tried the whole puzzle on 2026-12-20: it is clear what to do, and searching is not a chore. Bora wants much better animations for cutting and hanging later. The rule, map, scene, picture and test-walk checks, the Mac room build and the client check passed. **Bora's try of the new fire room is pending, and Bora has not said yet how the colours and the trail are.** [Guide](FloorOneTestGuide.md#the-stone-puzzle) · [Design](StonePuzzlePlan.md) · [Verification](Verification/StonePuzzleEvidence.txt) · [Stones](Verification/StonePuzzle-stone-place.jpg) · [Work](Verification/StonePuzzle-work.jpg) · [Rooms](Verification/StonePuzzle-rooms.jpg) |
| Next | Bora tries the chase ([chase guide](ChaseTestGuide.md)) and the Windows checks run, then the four-friend playtest. [Game plan, section 8](GamePlan.md#8-what-happens-next) |
| Next | Foundation: continue separating session, journey and floor ownership. [Foundation plan](FoundationPlan.md) |
| Later | Designed, not built: three puzzles available from the start. Each completed puzzle opens the next gate into another labyrinth section, and all three are required to start the timer. Some puzzles need simultaneous stations with a slower solo fallback. The playable floor still has one puzzle. [Game plan, section 4](GamePlan.md#4-chosen-not-built) |
| Later | Ideas that are not chosen, such as progression items, jumpscares, remote doors and traps, and a survival reward. [Game plan, section 5](GamePlan.md#5-ideas-not-chosen) |

Bora confirmed the workflow on 2026-11-10. Continue through steps that can be verified automatically. Record hands-on checks as pending and continue independent work. Ask when a consequential design decision is open, or when the result of a hands-on check is needed for the next dependent step.

The older, longer version of this checklist listed every checkpoint since October. It is in the Git history at commit `0636af9`.
