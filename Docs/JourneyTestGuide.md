# Test a two-floor journey

Use the Room Greybox scene and matching **NEW-FLOOR-NO-CARD-v75** Windows room clients. Each floor has its own symbol mapping and 120-second escape timer. Floor 1 uses radio sectors A–C. Floor 2 is a ventilation maze with radio sectors A–D. Backed signs mark the sectors at the main junctions. Radio reaches survivors in the same sector.

1. Open **Room Greybox**, enter Play mode and click **Host PvP**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Wait for **4/4**, then click **Start two-floor journey**. Use Alt+Tab and Esc to switch windows. [Local client setup](LocalPvpTestGuide.md)
3. Solve the code to open the elevator. Keep one free survivor outside, then bring them inside. The doors close and Floor 1 ends when the last free survivor boards. A prisoner or an eliminated player can stay behind.
4. In three windows, click **Ready for Floor 2**. Leave the fourth window at **3 / 4 ready**. Look through the gate and watch the shaft pass. Enable your microphone and hold **V** to talk with the group. Click **Ready for Floor 2** in the last window. Floor 2 starts for everyone. The monster and connected spectators each have a vote. A survivor who leaves loses their vote and must confirm again if they return during the ride.
5. On Floor 2, verify the same player is the monster, the former prisoner starts with the other survivors at full health and zero captures, and an eliminated or rejoined survivor still spectates. If a survivor carried the security card aboard, check that the same player can unlock a Floor 2 shortcut. If the card stayed behind, the Floor 2 stand is empty and all three shortcuts stay locked. Confirm the party conversation. has switched back to normal round routing.
6. Follow the loops to find the symbol board, translation key, and terminal. Use the fan bank as a landmark. Find the exit beyond the north turns. Solve the fresh code and gather the remaining free survivors on the landing. The survivor win now returns everyone to the lobby. Exit Play mode to stop the local clients.

**Start PvP test** still runs the one-floor test. A timeout or the loss of all free survivors ends either mode. A monster departure interrupts the journey without a winner, including during intermission. Returning survivors use their saved LAN profile and resume spectator-only access when gameplay resumes. [Spectator rejoin guide](SpectatorRejoinGuide.md)

The automated four-process fixture uses owner attack, rescue and code requests, synthetic voice, and controlled placement at the exit. It places two free survivors in the elevator while the third stays outside. Later, three players confirm Ready and the fourth, a survivor, disconnects. The remaining three must reach Floor 2 in the same journey. Run `Scripts/Test-CctvLifecycle.ps1 -JourneyProgression` or add `-NetworkConditions` to enable the transport preset. Physical microphone listening requires a human check.

## Use the handheld map

1. Start a PvP round. As a free survivor, visit Security. On Floor 1 the folded paper sits on a shelf at the former wall map. On Floor 2 the shelf is beside the CCTV station.
2. Aim at the paper and press **E**. Once one survivor takes it, the shelf is empty for everyone. Click in the game to capture the mouse. Hold **M** to raise the map and release **M** to lower it.
3. Read the map with north at the top. Dark lines are the fixed walls. Light paper is floor you can walk on, and the darker shade is solid ground. Doors are drawn as openings, so a locked shortcut door looks open. The blue ring marks the shifting wall. The sector letters sit on solid ground.
4. Find the red dot. It is the carrier, drawn at the same scale as the walls. Walk along a corridor and through a junction, and compare the dot with the walls around you. Use voice to tell a friend where you are. The sheet has no teammate markers.
5. If the carrier is captured, the map and any carried security card drop at the capture site. Another free survivor can aim at each item and press **E**. A carrier who disconnects also drops the map.
6. The map belongs to its floor. After the elevator ride, collect the next map at Floor 2 Security. A security card carried aboard still belongs to its survivor.

Views from the carrier's eyes: [Floor 1](Verification/HandheldPaperMap-floor-1.jpg) · [Floor 2](Verification/HandheldPaperMap-floor-2.jpg). Reading the map at normal size while standing and walking is a pending hands-on check.

The 37-step four-player Windows test covers competing owner pickup requests, the printed sheet, a moving private dot, capture with both items, recovery by a teammate, a fresh pickup on the next floor, and a live carrier disconnect. On each floor it also stands the carrier on four saved check points, two in corridors and two at junctions. There it measures the carrier's own frame: where the dot is drawn, and how far the printed walls are from the dot. As a control, it also compares the frame with places one metre off the dot in four directions. The same measurement must refuse at least two of them. To repeat, run `Scripts/Test-CctvLifecycle.ps1 -FieldMap` with the matching Windows room player. Evidence folder: `FieldMap/49af596f6f604a619578fc1cc4a4cb42`. [Verification](Verification/HandheldPaperMapEvidence.txt)

Both sheets are drawn from the wall collision. After a wall change, choose **BackroomsPvP > Level > Redraw Handheld Maps**, then build the room test again. **BackroomsPvP > Checks > Run Handheld Map Checks** compares the saved pictures with the walls. The room build runs the same check and stops when a sheet no longer matches.

## Playtest navigation and chases on the shared layout

1. Give each friend the same shared-layout Windows development build. Copy the entire player folder. On the same LAN, one person selects **Host PvP**. The other three enter the host's LAN address and select **Join**. For a setup check on one PC, use the shared scene in the Editor and **Launch 3 Local Clients**.
2. At **4/4**, the host selects **Navigation trials**. The monster button shows the assigned player's number. Keep the same monster for both runs of each trial. Each trial starts with a fresh puzzle and places all four players on the selected floor.
3. **Holding rescue.** Select **Holding rescue**, **West guard**, then **Start trial**. One survivor starts in Holding. Let the two rescuers walk both approaches once while the monster waits. Select **End test / return to lobby**, then **Start trial** to reset. Have the rescuers choose an approach from memory. The monster can move after it sees a rescuer. Repeat with **Shared turn guard**. Ask where the first sighting occurred and whether either rescuer completed the two-second E hold.
4. **Fan junction chase.** Select **Fan junction chase**, **Start south**, then **Start trial**. One survivor starts alone. This is the runner. The two other survivors wait at the far end. Let the runner walk the west loop once. Return to the lobby and start the trial again. The monster holds the fan junction until the runner leaves the starting corridor. Repeat with **Start north**. Ask the runner which turn they remembered. Record whether the monster left the junction and whether the runner reached the other two survivors.
5. To repeat, use **End test / return to lobby** and **Start trial**. The host's selections stay in place. To change roles, click the monster button before starting. **Back to lobby options** returns to the usual round choices. Keep the group connected throughout.

Use one line per run: **Guard position or direction | Landmark remembered | First sighting | Monster left position? | Sprint used? | Lunge hit or miss? | Rescue or arrival?** If two runners miss the same turn, inspect the view from that turn. If a stationary monster can cover both approaches in repeated runs, inspect that sightline. [Host's floor overview](Verification/PlayableRouteLayouts.jpg)

In the Editor's half-metre route sample, the two approaches to the Holding rescue position were 22 m and 23 m. Both pass through the same final approach, and the sampled monster positions can see the rescue spot. The route through the fan junction was 52.5 m. The west outer loop was 124.5 m, about 18 seconds longer at the base walking speed of 4 m/s. A stationary monster at the sampled fan-junction position had a clear line to 4 of 250 points on the west loop. The chase and landmark checks with friends are pending.

## Review the routes at eye height

[Eight views before the fan move](Verification/JourneyEyeHeightReview.jpg). The camera was 1.65 m above the floor. These are Editor views. A live chase is still needed to judge what players remember.

- **Holding.** The east approach has a narrow break between two pale walls. The west approach uses the same concrete and light fixtures. If both rescuers miss the east turn, try one recessed yellow maintenance box visible before the turn. Keep the rescue route itself open.
- **West loop.** Both ends look down a long, grey corridor toward a dark door. If runners confuse the ends when they reverse direction, try one short pipe crossing at the north return. One distinct feature gives them something specific to call out.
- **Fans and exit.** The twin yellow intakes face the south corridor. Around the corner, the single intake faces east. Ask the runner which set they passed before they turned. The locked exit label is legible on the final approach. [Current fan positions at eye height](Verification/FanCorner.jpg)
