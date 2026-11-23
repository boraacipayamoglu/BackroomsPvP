# Test a two-floor journey

Use the Room Greybox scene and matching **ELEVATOR-v63** Windows room clients. Each floor has its own symbol mapping and 120-second escape timer. Floor 1 uses radio sectors A–C. Floor 2 is a ventilation maze with radio sectors A–D. Backed signs mark the sectors at the main junctions. Radio reaches survivors in the same sector.

1. Open **Room Greybox**, enter Play mode and click **Host PvP**.
2. Choose **BackroomsPvP > Local PvP > Launch 3 Local Clients**. Wait for **4/4**, then click **Start two-floor journey**. Use Alt+Tab and Esc to switch windows. [Local client setup](LocalPvpTestGuide.md)
3. Solve the code to open the elevator. Keep one free survivor outside, then bring them inside. The doors close and Floor 1 ends when the last free survivor boards. A prisoner or an eliminated player can stay behind.
4. In three windows, click **Ready for Floor 2**. Leave the fourth window at **3 / 4 ready**. Look through the gate and watch the shaft pass. Enable your microphone and hold **V** to talk with the group. Click **Ready for Floor 2** in the last window. Floor 2 starts for everyone. The monster and connected spectators each have a vote. A survivor who leaves loses their vote and must confirm again if they return during the ride.
5. On Floor 2, verify the same player is the monster, the former prisoner starts with the other survivors at full health and zero captures, and an eliminated or rejoined survivor still spectates. Confirm the party conversation has switched back to normal round routing.
6. Follow the loops to find the symbol board, translation key, and terminal. Use the fan bank as a landmark. Find the exit beyond the north turns. Solve the fresh code and gather the remaining free survivors on the landing. The survivor win now returns everyone to the lobby. Exit Play mode to stop the local clients.

For the layout check, walk both rescue approaches on Floor 1. On Floor 2, have one survivor approach the fans from the south and another from the north. Put the monster at the fan junction and let the third survivor use an outer loop. Try the chase from both directions. Check whether the monster must move to keep track of both approaches. [Playable layouts](Verification/PlayableRouteLayouts.jpg)

**Start PvP test** still runs the one-floor test. A timeout or the loss of all free survivors ends either mode. A monster departure interrupts the journey without a winner, including during intermission. Returning survivors use their saved LAN profile and resume spectator-only access when gameplay resumes. [Spectator rejoin guide](SpectatorRejoinGuide.md)

The automated four-process fixture uses owner attack, rescue and code requests, synthetic voice, and controlled placement at the exit. It places two free survivors in the elevator while the third stays outside. Later, three players confirm Ready and the fourth, a survivor, disconnects. The remaining three must reach Floor 2 in the same journey. Run `Scripts/Test-CctvLifecycle.ps1 -JourneyProgression` or add `-NetworkConditions` to enable the transport preset. Physical microphone listening requires a human check.
